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
    private Func<string,int[]?,Task<string>>? wardrobe;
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

    public static PhoneServer Start(Action<string, string> onMessage,Func<string,int[]?,Task<string>> onLook)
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
        var instance=new PhoneServer(nic.Address, 0, onMessage);
        instance.wardrobe=onLook;return instance;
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
        string requested="";
        server.wardrobe=(path,look)=>{requested=path;return Task.FromResult("{\"ok\":true}");};
        foreach(string catalogVersion in new[]{"","33"})
        {
            using var cur=new StringContent(JsonSerializer.Serialize(new {key=server.key,catalog=catalogVersion}),Encoding.UTF8,"application/json");
            using var res=await http.PostAsync(new Uri(page,"/current"),cur);
            if(!res.IsSuccessStatusCode||requested!=(catalogVersion=="33"?"/catalog":"/current"))return false;
        }
        foreach(string previewPose in new[]{"walk","sit","dance","chanel","wave","folha","unknown"})
        {
            using var data=new StringContent(JsonSerializer.Serialize(new {key=server.key,look=new[]{16,2,12,0,10,3,0,0,1,5,2,15},pose=previewPose}),Encoding.UTF8,"application/json");
            using var preview=await http.PostAsync(new Uri(page,"/preview"),data);
            if(!preview.IsSuccessStatusCode || requested!=(previewPose=="unknown"?"/preview":"/"+previewPose))return false;
        }
        async Task<int> Dress(string secret,int[] look)
        {
            using var json=new StringContent(JsonSerializer.Serialize(new { key=secret,look }), Encoding.UTF8,"application/json");
            using var result=await http.PostAsync(new Uri(page,"/dress"),json);
            return (int)result.StatusCode;
        }
        if(await Dress("wrong",new int[10])!=403||await Dress(server.key,new[]{999})!=400||
            await Dress(server.key,Enumerable.Repeat(-1,10).ToArray())!=400 ||await Dress(server.key,new int[10])!=200||await Dress(server.key,new int[12])!=200||await Dress(server.key,new int[11])!=400)return false;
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
        if (method != "POST" || (path!="/message" && path!="/current" && path!="/preview" && path!="/dress"))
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
        if(path!="/message")
        {
            if(wardrobe==null){ await Reply(stream,503,"text/plain","Unavailable",ct);return; }
            int[]? values=null;
            if(path!="/current")
            {
                if(!doc.RootElement.TryGetProperty("look",out var array)||array.ValueKind!=JsonValueKind.Array||array.GetArrayLength() is not (10 or 12))
                {await Reply(stream,400,"text/plain","Invalid outfit",ct);return;}
                values=array.EnumerateArray().Select(x=>x.ValueKind==JsonValueKind.Number&&x.TryGetInt32(out int n)?n:-1).ToArray();
                if(!Wardrobe.Valid(values)){await Reply(stream,400,"text/plain","Invalid outfit",ct);return;}
            }
            try
            {
                if(path=="/preview" && Read("pose") is "walk" or "sit" or "dance" or "chanel" or "wave" or "folha")
                    path="/"+Read("pose");
                if(path=="/current"&&Read("catalog")=="33")path="/catalog";
                var result=await wardrobe(path,values);
                await Reply(stream,200,"application/json",result,ct);
            }
            catch(Exception){await Reply(stream,503,"text/plain","Sem cartela ou pasta indisponível",ct);}
            return;
        }
        string text = Read("message").Trim(), mood = Read("mood");
        if (text.Length > 240)
        { await Reply(stream, 400, "text/plain", "Maximo de 240 caracteres.", ct); return; }
        if (!new[] { "smile", "laugh", "angry", "kiss", "dog", "pet", "sleep", "dance", "candy", "wave", "watch", "fetch", "rope", "flex", "cola", "offer", "doll", "stroke", "rescue", "whatsapp", "noodles", "cry", "makeup", "boss", "scroll", "selfie", "stretch" }.Contains(mood))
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
        string header = $"HTTP/1.1 {code} {status}\r\nContent-Type: {type}\r\nContent-Length: {body.Length}\r\nConnection: close\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nX-Content-Type-Options: nosniff\r\nContent-Security-Policy: default-src 'none'; img-src data:; style-src 'unsafe-inline'; script-src 'unsafe-inline'; connect-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'\r\n\r\n";
        await stream.WriteAsync(Encoding.ASCII.GetBytes(header).AsMemory(), ct);
        await stream.WriteAsync(body.AsMemory(), ct);
        await stream.FlushAsync(ct);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true; cancellation.Cancel(); listener.Stop();
    }

    private static readonly string Panel=ReadPanel();
    private static string ReadPanel()
    {
        using var stream=typeof(PhoneServer).Assembly.GetManifestResourceStream("Painel.html")!;
        using var reader=new StreamReader(stream,Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
