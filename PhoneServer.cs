using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace EduardaMascote;

internal sealed class PhoneServer : IDisposable
{
    private readonly TcpListener listener;
    private readonly CancellationTokenSource cancellation = new();
    private readonly string key = Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
    private readonly Action<string, string> onMessage;
    private DateTime lastMessage = DateTime.MinValue;
    private bool disposed;
    public string Link { get; }

    private PhoneServer(IPAddress address, int port, Action<string, string> onMessage)
    {
        this.onMessage = onMessage;
        listener = new TcpListener(address, port);
        listener.Start(8);
        Link = $"http://{address}:{((IPEndPoint)listener.LocalEndpoint).Port}/#key={key}";
        _ = Listen(cancellation.Token);
    }

    public static PhoneServer Start(Action<string, string> onMessage)
    {
        var nic = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == OperationalStatus.Up
                && n.NetworkInterfaceType != NetworkInterfaceType.Loopback
                && n.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses
                .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork && IsPrivate(a.Address))
                .Select(a => new { a.Address, Priority = (n.GetIPProperties().GatewayAddresses.Count > 0 ? 2 : 0)
                    + (n.NetworkInterfaceType == NetworkInterfaceType.Wireless80211 ? 3 : 0)
                    + (n.NetworkInterfaceType == NetworkInterfaceType.Ethernet ? 1 : 0) }))
            .OrderByDescending(a => a.Priority)
            .FirstOrDefault();
        if (nic == null) throw new InvalidOperationException("Conecte o computador a uma rede Wi-Fi ou Ethernet privada primeiro.");
        return new PhoneServer(nic.Address, 0, onMessage);
    }

    private static bool IsPrivate(IPAddress ip)
    {
        if (ip.AddressFamily != AddressFamily.InterNetwork) return false;
        var b = ip.GetAddressBytes();
        return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) ||
            (b[0] == 192 && b[1] == 168);
    }

    internal static async Task<bool> TestAsync()
    {
        string received = "", pose = "";
        using var server = new PhoneServer(IPAddress.Loopback, 0, (message, mood) => { received = message; pose = mood; });
        using var http = new HttpClient(new HttpClientHandler { UseProxy = false }) { Timeout = TimeSpan.FromSeconds(8) };
        var page = new Uri(server.Link);
        if (!(await http.GetStringAsync(page)).Contains("Enviar recado")) return false;
        var endpoint = new Uri(page, "/message");
        async Task<int> Post(string secret, string text, string mood)
        {
            using var json = new StringContent(JsonSerializer.Serialize(new { key = secret, message = text, mood }), Encoding.UTF8, "application/json");
            using var reply = await http.PostAsync(endpoint, json);
            return (int)reply.StatusCode;
        }
        if (await Post("invalid", "teste", "dog") != 403) return false;
        if (await Post(server.key, "teste", "unknown") != 400) return false;
        if (await Post(server.key, new string('x', 241), "kiss") != 400) return false;
        if (received != "") return false;
        if (await Post(server.key, "Oi, amor! 🐾", "dog") != 200) return false;
        return received == "Oi, amor! 🐾" && pose == "dog";
    }

    private async Task Listen(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var client = await listener.AcceptTcpClientAsync(ct);
                if (client.Client.RemoteEndPoint is not IPEndPoint peer || (!IsPrivate(peer.Address) && !IPAddress.IsLoopback(peer.Address))) continue;
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(TimeSpan.FromSeconds(6));
                await Handle(client.GetStream(), timeout.Token);
            }
            catch (OperationCanceledException) { if (ct.IsCancellationRequested) return; }
            catch (ObjectDisposedException) { return; }
            catch (IOException) { }
            catch (SocketException) { if (ct.IsCancellationRequested) return; }
            catch (JsonException) { }
            catch (Exception) { if (ct.IsCancellationRequested) return; }
        }
    }

    private async Task Handle(NetworkStream stream, CancellationToken ct)
    {
        var header = new List<byte>();
        byte[] one = new byte[1];
        while (header.Count < 12000)
        {
            if (await stream.ReadAsync(one.AsMemory(), ct) == 0) return;
            header.Add(one[0]);
            int n = header.Count;
            if (n >= 4 && header[n-4] == 13 && header[n-3] == 10 && header[n-2] == 13 && header[n-1] == 10) break;
        }
        if (header.Count >= 12000) { await Reply(stream, 400, "text/plain", "Invalid request", ct); return; }
        var lines = Encoding.ASCII.GetString(header.ToArray()).Split("\r\n");
        var parts = lines[0].Split(' ');
        if (parts.Length < 2) return;
        string method = parts[0], path = parts[1].Split('?')[0];
        if (method == "GET" && path == "/")
        {
            await Reply(stream, 200, "text/html; charset=utf-8", Panel, ct); return;
        }
        if (method != "POST" || path != "/message")
        { await Reply(stream, 404, "text/plain", "Not found", ct); return; }
        string lengthHeader = lines.FirstOrDefault(l => l.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase)) ?? "";
        if (lengthHeader.Length < 15 || !int.TryParse(lengthHeader[15..].Trim(), out int length) || length <= 0 || length > 4096)
        { await Reply(stream, 400, "text/plain", "Invalid request size", ct); return; }
        byte[] body = new byte[length];
        int offset = 0;
        while (offset < length)
        {
            int read = await stream.ReadAsync(body.AsMemory(offset), ct);
            if (read == 0) return;
            offset += read;
        }
        using var doc = JsonDocument.Parse(body);
        if (doc.RootElement.ValueKind != JsonValueKind.Object) { await Reply(stream, 400, "text/plain", "Invalid request", ct); return; }
        string Read(string n) => doc.RootElement.TryGetProperty(n, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";
        var provided = Read("key");
        if (provided.Length != key.Length || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(provided), Encoding.UTF8.GetBytes(key)))
        { await Reply(stream, 403, "text/plain", "Link invalido: copie novamente o link no PC.", ct); return; }
        string text = Read("message").Trim(), mood = Read("mood");
        if (text.Length > 240)
        { await Reply(stream, 400, "text/plain", "Maximo de 240 caracteres.", ct); return; }
        if (!new[] { "smile", "laugh", "angry", "kiss", "dog", "pet", "sleep", "dance", "candy", "wave", "watch", "fetch", "rope", "flex", "cola", "offer", "doll", "stroke" }.Contains(mood))
        { await Reply(stream, 400, "text/plain", "Invalid reaction", ct); return; }
        if (DateTime.UtcNow - lastMessage < TimeSpan.FromMilliseconds(1000))
        { await Reply(stream, 429, "text/plain", "Espere um segundo.", ct); return; }
        lastMessage = DateTime.UtcNow;
        onMessage(text, mood);
        await Reply(stream, 200, "application/json", "{\"ok\":true}", ct);
    }

    private static async Task Reply(NetworkStream stream, int code, string type, string content, CancellationToken ct)
    {
        byte[] body = Encoding.UTF8.GetBytes(content);
        string status = code switch { 200 => "OK", 400 => "Bad Request", 403 => "Forbidden", 404 => "Not Found", 429 => "Too Many Requests", _ => "Error" };
        string header = $"HTTP/1.1 {code} {status}\r\nContent-Type: {type}\r\nContent-Length: {body.Length}\r\nConnection: close\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nX-Content-Type-Options: nosniff\r\nContent-Security-Policy: default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; connect-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(header).AsMemory(), ct);
        await stream.WriteAsync(body.AsMemory(), ct);
        await stream.FlushAsync(ct);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true; cancellation.Cancel(); listener.Stop();
    }

    private const string Panel = """
<!doctype html>
<html lang="pt-BR">
<head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>Eduarda • recadinhos</title>
<style>
:root{color-scheme:light;--bg:#f8eff3;--card:#fffafc;--text:#3f2434;--pink:#ad4773;--edge:#ecd2df}
*{box-sizing:border-box}body{margin:0;background:var(--bg);font:16px system-ui,sans-serif;color:var(--text);min-height:100dvh;display:flex;justify-content:center;padding:24px 16px}
main{width:100%;max-width:420px;align-self:flex-start;background:var(--card);border:1px solid var(--edge);border-radius:25px;padding:25px;box-shadow:0 8px 30px #68224512}
h1{font-size:27px;letter-spacing:-1px;margin:0 0 4px}.heart{font-size:40px;color:var(--pink);margin-bottom:10px}p{line-height:1.5;color:#805b6e;margin:0 0 24px}
label{font-size:12px;font-weight:700;letter-spacing:.07em;text-transform:uppercase;display:block;margin-bottom:8px}
textarea{font:inherit;resize:vertical;width:100%;min-height:80px;border:1px solid var(--edge);background:white;border-radius:14px;padding:13px;color:var(--text)}textarea:focus{outline:2px solid #d28bad}
.reactions{display:grid;grid-template-columns:repeat(2,1fr);gap:8px;margin:0 0 22px}
.reaction{font:inherit;font-size:13px;color:var(--text);background:#f9edf3;border:1px solid transparent;border-radius:12px;padding:11px 6px;cursor:pointer}
.reaction.active{border-color:#c36c98;background:#eed2e2;font-weight:700}.count{text-align:right;font-size:12px;color:#96748a;margin-bottom:18px}
#send{font:inherit;font-weight:700;color:white;background:var(--pink);border:0;border-radius:14px;width:100%;padding:15px;cursor:pointer;position:sticky;bottom:10px;box-shadow:0 4px 16px #7c325130}#send:disabled{opacity:.55}
#status{font-size:13px;margin:14px 0 0;min-height:19px;text-align:center}small{display:block;text-align:center;font-size:12px;color:#907181;margin-top:15px}
</style></head>
<body><main><div class="heart" aria-hidden="true">♡</div><h1>Oi, Eduarda!</h1><p>Envia um recadinho pro Lucas.</p>
<label for="message">Mensagem</label><textarea id="message" maxlength="240" placeholder="Escreva ou envie só a animação"></textarea><div class="count" id="count">0 / 240</div>
<label>Expressão da bonequinha</label><div class="reactions" id="reactions">
<button class="reaction active" data-mood="smile">😊 Sorriso</button><button class="reaction" data-mood="laugh">😂 Risada</button>
<button class="reaction" data-mood="angry">😠 Brava</button><button class="reaction" data-mood="kiss">💋 Beijinho</button>
<button class="reaction" data-mood="dog">🐶 Chanel no colo</button><button class="reaction" data-mood="pet">🐾 Carinho na Chanel</button>
<button class="reaction" data-mood="sleep">💤 Soneca</button><button class="reaction" data-mood="wave">👋 Acenar</button>
<button class="reaction" data-mood="stroke">🫳 Carinho</button><button class="reaction" data-mood="candy">🍬 Docinho</button>
<button class="reaction" data-mood="dance">🎵 Dança</button><button class="reaction" data-mood="fetch">🎾 Bolinha</button>
<button class="reaction" data-mood="watch">👀 Apontar</button><button class="reaction" data-mood="doll">🎀 Boneca</button>
<button class="reaction" data-mood="rope">🪢 Corda</button><button class="reaction" data-mood="flex">💪 Muque</button>
<button class="reaction" data-mood="cola">🥤 Coca Zero</button><button class="reaction" data-mood="offer">🤍 Monster</button></div>
<button id="send">Enviar recado ♡</button><div id="status" role="status"></div><small>Use o Wi-Fi de casa. O recado vai direto para o PC.</small>
</main><script>
const q=new URLSearchParams(location.hash.slice(1)),key=q.get('key')||'',text=document.getElementById('message'),status=document.getElementById('status'),send=document.getElementById('send');let mood='smile';
if(!key){status.textContent='Abra o link completo copiado no PC.';send.disabled=true}
text.addEventListener('input',()=>document.getElementById('count').textContent=text.value.length+' / 240');
document.querySelectorAll('[data-mood]').forEach(btn=>btn.addEventListener('click',()=>{document.querySelectorAll('[data-mood]').forEach(b=>b.classList.remove('active'));btn.classList.add('active');mood=btn.dataset.mood}));
send.addEventListener('click',async()=>{send.disabled=true;status.textContent='Enviando...';try{let r=await fetch('/message',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({key,message:text.value,mood})});if(r.status===403){status.textContent='Link vencido. Leia o novo QR Code no PC.';return}if(r.status===429){status.textContent='Aguarde um segundo para reenviar.';return}if(!r.ok)throw Error(await r.text());status.textContent='Entregue com amor ♡';text.value='';document.getElementById('count').textContent='0 / 240'}catch(e){status.textContent='Não foi possível enviar. Confira o Wi-Fi e o link.'}finally{setTimeout(()=>send.disabled=false,1200)}});
</script></body></html>
""";
}
