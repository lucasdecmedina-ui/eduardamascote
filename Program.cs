using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using QRCoder;
using WinForms = System.Windows.Forms;

namespace EduardaMascote;

internal enum Mood { Idle, Walk, Smile, Laugh, Grumpy, Sit, Sleep, Drag, Kiss, Dog, Pet }

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Contains("--self-test"))
        {
            try
            {
                if (!MascotWindow.TestMoodFrames()) return 1;
                if (!MascotWindow.TestDesktop()) return 2;
                return System.Threading.Tasks.Task.Run(PhoneServer.TestAsync).GetAwaiter().GetResult() ? 0 : 3;
            }
            catch (Exception ex)
            {
                File.WriteAllText("test-failure.txt", ex.ToString());
                return 4;
            }
        }
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        var mascot = new MascotWindow();
        app.MainWindow = mascot;
        return app.Run(mascot);
    }
}

internal sealed class MascotWindow : Window
{
    private readonly Grid root = new();
    private readonly Border balloon = new();
    private readonly TextBlock speech = new();
    private readonly Image sprite = new();
    private readonly Border placeholder = new();
    private readonly DispatcherTimer clock = new() { Interval = TimeSpan.FromMilliseconds(50) };
    private readonly Random random = new();
    private readonly Queue<DateTime> clicks = new();
    private readonly ScaleTransform spriteScale = new(1, 1);
    private readonly string dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EduardaMascote");
    private WinForms.NotifyIcon? tray;
    private PhoneServer? phone;
    private ImageSource[] frames = Array.Empty<ImageSource>();
    private Mood mood = Mood.Idle;
    private DateTime until = DateTime.MaxValue, nextActivity = DateTime.UtcNow.AddSeconds(3), speechUntil;
    private DateTime entered = DateTime.UtcNow;
    private bool auto = true, pressed, dragging, angryExit;
    private Point pressScreen, origin;
    private double targetX, facing = 1, factor = 1;
    private int shownFrame = -1;

    public MascotWindow()
    {
        Title = "Eduarda Mascote";
        Width = 252; Height = 252;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.Manual;
        var area = SystemParameters.WorkArea;
        Left = area.Right - Width - 45;
        Top = area.Bottom - Height + 2;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;

        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(65) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.Background = Brushes.Transparent;
        Content = root;

        speech.FontSize = 14;
        speech.FontWeight = FontWeights.SemiBold;
        speech.Foreground = Brushes.White;
        speech.TextWrapping = TextWrapping.Wrap;
        speech.TextAlignment = TextAlignment.Center;
        balloon.Child = speech;
        balloon.Background = new SolidColorBrush(Color.FromArgb(245, 36, 29, 40));
        balloon.BorderBrush = new SolidColorBrush(Color.FromRgb(210, 138, 167));
        balloon.BorderThickness = new Thickness(1.5);
        balloon.CornerRadius = new CornerRadius(13);
        balloon.Padding = new Thickness(10, 7, 10, 7);
        balloon.Margin = new Thickness(5, 6, 5, 2);
        balloon.HorizontalAlignment = HorizontalAlignment.Center;
        balloon.VerticalAlignment = VerticalAlignment.Bottom;
        balloon.MaxWidth = 242;
        balloon.Visibility = Visibility.Hidden;
        root.Children.Add(balloon);

        sprite.Stretch = Stretch.Uniform;
        sprite.RenderTransformOrigin = new Point(.5, .92);
        sprite.RenderTransform = spriteScale;
        sprite.Cursor = Cursors.Hand;
        RenderOptions.SetBitmapScalingMode(sprite, BitmapScalingMode.NearestNeighbor);
        Grid.SetRow(sprite, 1);
        root.Children.Add(sprite);
        sprite.MouseLeftButtonDown += Press;
        sprite.MouseMove += Move;
        sprite.MouseLeftButtonUp += Release;
        sprite.LostMouseCapture += (_, _) => { if (pressed) { pressed = false; dragging = false; Change(Mood.Idle, 0); } };
        sprite.ContextMenu = MakeMenu();

        var label = new TextBlock { Text = "♡\nClique para importar\nseu sprite PNG", Foreground = Brushes.White,
            TextAlignment = TextAlignment.Center, FontSize = 14, VerticalAlignment = VerticalAlignment.Center };
        placeholder.Child = label;
        placeholder.Background = new SolidColorBrush(Color.FromRgb(48, 36, 49));
        placeholder.BorderBrush = new SolidColorBrush(Color.FromRgb(210, 138, 167));
        placeholder.BorderThickness = new Thickness(2);
        placeholder.CornerRadius = new CornerRadius(18);
        placeholder.Margin = new Thickness(45, 18, 45, 18);
        placeholder.Cursor = Cursors.Hand;
        Grid.SetRow(placeholder, 1);
        root.Children.Add(placeholder);
        placeholder.MouseLeftButtonUp += (_, _) => ImportSprite();
        placeholder.ContextMenu = MakeMenu();

        Loaded += (_, _) =>
        {
            LoadExistingSprite();
            if (frames.Length == 0) ImportSprite();
            clock.Tick += (_, _) => Tick();
            clock.Start();
            MakeTray();
            Say(frames.Length > 0 ? "Oi, amor ♡" : "Escolha a cartela PNG!", 3500);
        };
        Closed += (_, _) =>
        {
            clock.Stop();
            phone?.Dispose();
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
        };
    }

    private ContextMenu MakeMenu()
    {
        var menu = new ContextMenu();
        void Item(string title, Action act) {
            var item = new MenuItem { Header = title };
            item.Click += (_, _) => act(); menu.Items.Add(item);
        }
        Item("Andar", () => StartWalk(false));
        Item("Ficar com a salsichinha", () => Change(Mood.Dog, 7500, "Minha bebê ♡"));
        Item("Sentar com a salsichinha", () => Change(Mood.Pet, 7500));
        Item("Beijinho", () => Change(Mood.Kiss, 2800, "Mwah! ♡"));
        Item("Risadinha", () => Change(Mood.Laugh, 2600, "KKKKKK"));
        Item("Soneca", () => Change(Mood.Sleep, 15000, "Zzz..."));
        menu.Items.Add(new Separator());
        Item("Ativar / pausar movimentos automáticos", () => { auto = !auto; Change(Mood.Idle, 0); Say(auto ? "Bora!" : "Modo quietinha", 1800); });
        Item("Tamanho pequeno", () => ResizeMascot(.75));
        Item("Tamanho normal", () => ResizeMascot(1));
        Item("Tamanho grande", () => ResizeMascot(1.3));
        menu.Items.Add(new Separator());
        Item("Conectar celular (mesmo Wi-Fi)", ConnectPhone);
        Item("Desconectar celular", () => { phone?.Dispose(); phone = null; Say("Celular desconectado.", 2300); });
        Item("Trocar sprite PNG", ImportSprite);
        Item("Fechar mascote", Close);
        return menu;
    }

    private void MakeTray()
    {
        tray = new WinForms.NotifyIcon { Icon = System.Drawing.SystemIcons.Application, Text = "Eduarda Mascote", Visible = true };
        var menu = new WinForms.ContextMenuStrip();
        void Item(string text, Action action) => menu.Items.Add(text, null, (_, _) => Dispatcher.Invoke(action));
        Item("Conectar celular", ConnectPhone);
        Item("Importar sprite", ImportSprite);
        Item("Mostrar mascote", () => { Show(); Activate(); });
        Item("Sair", Close);
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += (_, _) => Dispatcher.Invoke(() => { Show(); Activate(); });
    }

    private void ResizeMascot(double newFactor)
    {
        double bottom = Top + Height;
        factor = newFactor;
        Width = 252 * factor;
        speech.FontSize = 14 * factor;
        balloon.MaxWidth = 242 * factor;
        PositionBubble(bottom);
        Clamp();
    }

    private void Clamp()
    {
        var a = SystemParameters.WorkArea;
        Left = Math.Clamp(Left, a.Left, Math.Max(a.Left, a.Right - Width));
        Top = Math.Clamp(Top, a.Top, Math.Max(a.Top, a.Bottom - Height + 2));
    }

    private void LoadExistingSprite()
    {
        var paths = new[] { Path.Combine(dataDir, "Sprites.png"), Path.Combine(AppContext.BaseDirectory, "Sprites.png") };
        foreach (var path in paths)
            if (File.Exists(path))
                try { LoadSprite(path); return; } catch { /* allow reimport */ }
    }

    private void ImportSprite()
    {
        auto = false;
        var picker = new OpenFileDialog { Title = "Selecione a cartela 4 × 3 da mascote", Filter = "Imagem PNG (*.png)|*.png", CheckFileExists = true };
        if (picker.ShowDialog(this) == true)
        {
            try
            {
                LoadSprite(picker.FileName);
                Directory.CreateDirectory(dataDir);
                var destination = Path.Combine(dataDir, "Sprites.png");
                if (!string.Equals(Path.GetFullPath(destination), Path.GetFullPath(picker.FileName), StringComparison.OrdinalIgnoreCase))
                    File.Copy(picker.FileName, destination, true);
                auto = true;
                Say("Oi, amor ♡", 3000);
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Não foi possível importar", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }
        if (frames.Length > 0) auto = true;
    }

    private void LoadSprite(string filename)
    {
        var sheet = new BitmapImage();
        using (var stream = File.OpenRead(filename))
        {
            sheet.BeginInit();
            sheet.CacheOption = BitmapCacheOption.OnLoad;
            sheet.StreamSource = stream;
            sheet.EndInit();
        }
        sheet.Freeze();
        if (sheet.PixelWidth % 4 != 0 || sheet.PixelHeight % 3 != 0 || sheet.PixelWidth < 400 || sheet.PixelHeight < 300)
            throw new InvalidDataException("Use a cartela de 4 colunas por 3 linhas da Eduarda.");
        var extracted = new ImageSource[12];
        for (int i = 0; i < 12; i++)
        {
            extracted[i] = ExtractPose(sheet, i);
        }
        frames = extracted; shownFrame = -1;
        placeholder.Visibility = Visibility.Collapsed;
        Change(Mood.Idle, 0);
        RenderFrame();
    }

    // The approved atlas is staggered. Keep every whole pose, including
    // the hand, floating heart and dog's tail. Feet share a common baseline.
    internal static ImageSource ExtractPose(BitmapSource sheet, int i)
    {
        int w = sheet.PixelWidth / 4, h = sheet.PixelHeight / 3;
        if (sheet.PixelWidth != 1448 || sheet.PixelHeight != 1086)
        {
            var plain = new CroppedBitmap(sheet, new Int32Rect(i % 4 * w, i / 4 * h, w, h));
            plain.Freeze();
            return plain;
        }
        var bounds = Poses[i];
        var rect = new Int32Rect(bounds.Left, bounds.Top, bounds.Right - bounds.Left, bounds.Bottom - bounds.Top);
        var source = new CroppedBitmap(sheet, rect);
        source.Freeze();
        var drawing = new DrawingGroup();
        using (var dc = drawing.Open())
        {
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 392, 368));
            dc.DrawImage(source, new Rect((392 - rect.Width) / 2.0, 360 - rect.Height, rect.Width, rect.Height));
        }
        var pose = new DrawingImage(drawing);
        pose.Freeze();
        return pose;
    }

    // Exclusive right and bottom bounds, in source pixels.
    private static readonly (int Left, int Top, int Right, int Bottom)[] Poses = {
        (91,0,333,346), (420,0,664,346), (754,0,999,346), (1101,0,1341,346),
        (87,358,326,695), (410,358,655,695), (753,381,1001,695), (1101,384,1366,695),
        (82,700,303,1060), (391,715,668,1073), (693,719,969,1073), (1017,730,1407,1066)
    };

    private void Press(object sender, MouseButtonEventArgs e)
    {
        if (frames.Length == 0) return;
        pressed = true; dragging = false;
        pressScreen = PointToScreen(e.GetPosition(this));
        origin = new Point(Left, Top);
        sprite.CaptureMouse();
        e.Handled = true;
    }

    private void Move(object sender, MouseEventArgs e)
    {
        if (!pressed || e.LeftButton != MouseButtonState.Pressed) return;
        var p = PointToScreen(e.GetPosition(this));
        var dpi = VisualTreeHelper.GetDpi(this);
        var dx = (p.X - pressScreen.X) / dpi.DpiScaleX;
        var dy = (p.Y - pressScreen.Y) / dpi.DpiScaleY;
        if (!dragging && Math.Abs(dx) + Math.Abs(dy) > 7)
        { dragging = true; Change(Mood.Drag, 0); Say("Eita!", 1500); }
        if (dragging)
        {
            Left = origin.X + dx; Top = origin.Y + dy; Clamp();
        }
    }

    private void Release(object sender, MouseButtonEventArgs e)
    {
        if (!pressed) return;
        bool moved = dragging;
        pressed = false; dragging = false;
        sprite.ReleaseMouseCapture();
        if (moved) { Change(Mood.Idle, 0); Say("Me põe no chão!", 2000); }
        else HandleClick();
        e.Handled = true;
    }

    private void HandleClick()
    {
        var now = DateTime.UtcNow;
        clicks.Enqueue(now);
        while (clicks.Count > 0 && now - clicks.Peek() > TimeSpan.FromSeconds(3.2)) clicks.Dequeue();
        int count = clicks.Count;
        if (count >= 8)
        {
            angryExit = true; clicks.Clear();
            Change(Mood.Grumpy, 850, "#@$%! PARA!!");
        }
        else if (count >= 5)
            Change(Mood.Grumpy, 2300, new[] { "@!#@$%!!", "&%$#@!!", "#@$%! 😠" }[random.Next(3)]);
        else if (count >= 3)
            Change(Mood.Grumpy, 1800, "Ei! Para de cutucar!");
        else
            Change(count == 2 ? Mood.Laugh : Mood.Smile, 1500, count == 2 ? "KKKKK" : "Oi!");
    }

    private void Change(Mood next, int ms, string? words = null)
    {
        mood = next; entered = DateTime.UtcNow;
        until = ms == 0 ? DateTime.MaxValue : entered.AddMilliseconds(ms);
        if (next == Mood.Idle) nextActivity = entered.AddMilliseconds(random.Next(4500, 10000));
        if (next != Mood.Walk) facing = 1;
        if (next != Mood.Grumpy && next != Mood.Walk) angryExit = false;
        if (words != null) Say(words, Math.Max(1800, ms));
        RenderFrame();
    }

    private void Say(string words, int ms)
    {
        speech.Text = words;
        balloon.Visibility = Visibility.Visible;
        PositionBubble(Top + Height);
        speechUntil = DateTime.UtcNow.AddMilliseconds(ms);
    }

    private void PositionBubble(double bottom)
    {
        double available = Math.Max(70, balloon.MaxWidth - 26);
        speech.Measure(new Size(available, double.PositiveInfinity));
        double header = Math.Max(65 * factor, speech.DesiredSize.Height + 32);
        root.RowDefinitions[0].Height = new GridLength(header);
        Height = 187 * factor + header;
        Top = Math.Max(SystemParameters.WorkArea.Top, bottom - Height);
    }

    private void StartWalk(bool fleeing)
    {
        var area = SystemParameters.WorkArea;
        double min = area.Left, max = Math.Max(min, area.Right - Width);
        double step = fleeing ? 460 : random.Next(100, 320);
        var direction = fleeing ? (Left > (min + max) / 2 ? -1 : 1) : (random.Next(2) == 0 ? -1 : 1);
        targetX = Math.Clamp(Left + direction * step, min, max);
        if (Math.Abs(targetX - Left) < 15) targetX = Math.Clamp(Left - direction * step, min, max);
        Change(Mood.Walk, 0);
        facing = targetX < Left ? -1 : 1;
    }

    private void Tick()
    {
        var now = DateTime.UtcNow;
        if (now >= speechUntil && balloon.Visibility == Visibility.Visible && !pressed)
        {
            balloon.Visibility = Visibility.Hidden;
            speech.Text = "";
            PositionBubble(Top + Height);
        }
        if (frames.Length == 0) return;
        if (!pressed)
        {
            if (mood == Mood.Walk)
            {
                double distance = targetX - Left;
                double speed = (angryExit ? 5.5 : 3) * factor;
                Left += Math.Sign(distance) * Math.Min(Math.Abs(distance), speed);
                if (Math.Abs(targetX - Left) < 1) { angryExit = false; Change(Mood.Idle, 0); }
            }
            else if (now >= until)
            {
                if (angryExit) StartWalk(true);
                else Change(Mood.Idle, 0);
            }
            else if (auto && mood == Mood.Idle && now >= nextActivity)
            {
                switch (random.Next(10))
                {
                    case 0: Change(Mood.Dog, 4500); break;
                    case 1: Change(Mood.Pet, 5000); break;
                    case 2: Change(Mood.Sit, 6500); break;
                    case 3: Change(Mood.Sleep, 8000); break;
                    case 4: Change(Mood.Kiss, 1800, "♡"); break;
                    case 5: Change(Mood.Laugh, 1500); break;
                    default: StartWalk(false); break;
                }
            }
        }
        RenderFrame();
    }

    internal static int Frame(Mood state, int tick) => state switch
    {
        Mood.Idle => 0, Mood.Walk => tick % 2 == 0 ? 1 : 2, Mood.Smile => 3,
        Mood.Grumpy => 4, Mood.Laugh => tick % 2 == 0 ? 5 : 3,
        Mood.Sit => 6, Mood.Sleep => 7, Mood.Drag => 8,
        Mood.Kiss => 9, Mood.Dog => 10, Mood.Pet => 11, _ => 0
    };

    internal static bool TestMoodFrames()
    {
        return Enum.GetValues<Mood>().All(m => Enumerable.Range(0, 12).All(t => Frame(m, t) >= 0 && Frame(m, t) < 12))
            && Frame(Mood.Grumpy, 0) == 4 && Frame(Mood.Dog, 0) == 10 && Frame(Mood.Walk, 0) != Frame(Mood.Walk, 1);
    }

    internal static bool TestDesktop()
    {
        var window = new MascotWindow();
        var blank = BitmapSource.Create(1448, 1086, 96, 96, PixelFormats.Bgra32, null, new byte[1448 * 1086 * 4], 1448 * 4);
        window.frames = Enumerable.Range(0, 12).Select(i => ExtractPose(blank, i)).ToArray();
        if (window.frames.Any(p => p.Width < 1 || p.Height < 1)) return false;
        window.HandleClick();
        if (window.mood != Mood.Smile) return false;
        for (int i = 1; i < 5; i++) window.HandleClick();
        if (window.mood != Mood.Grumpy || !window.speech.Text.Contains('@')) return false;
        for (int i = 5; i < 8; i++) window.HandleClick();
        if (!window.angryExit) return false;
        window.ReceiveMessage(new string('x', 240), "dog");
        if (window.mood != Mood.Dog || window.Height <= 252 || window.angryExit) return false;
        window.Close();
        return MakeQr("http://127.0.0.1:12345/#key=test").PixelWidth > 0;
    }

    private void RenderFrame()
    {
        if (frames.Length == 0) return;
        double seconds = (DateTime.UtcNow - entered).TotalSeconds;
        int index = Frame(mood, (int)(seconds * 6.5));
        if (mood == Mood.Dog && seconds < 1.15) index = 11;
        if (index != shownFrame) { sprite.Source = frames[index]; shownFrame = index; }
        double sy = mood switch
        {
            Mood.Walk => 1 + Math.Sin(seconds * 18) * .015,
            Mood.Laugh => 1 + Math.Sin(seconds * 16) * .025,
            Mood.Sleep => 1 + Math.Sin(seconds * 2.4) * .018,
            Mood.Dog or Mood.Pet => 1 + Math.Sin(seconds * 3) * .012,
            _ => 1 + Math.Sin(seconds * 3) * .008
        };
        spriteScale.ScaleX = facing;
        spriteScale.ScaleY = sy;
    }

    private void ConnectPhone()
    {
        if (phone == null)
        {
            try { phone = PhoneServer.Start((message, reaction) => Dispatcher.BeginInvoke(new Action(() => ReceiveMessage(message, reaction)))); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Conexão pelo celular", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        }

        var dialog = new Window { Title = "Controle pelo celular", Width = 440, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen, Topmost = true, Background = new SolidColorBrush(Color.FromRgb(250, 245, 248)) };
        var panel = new StackPanel { Margin = new Thickness(22) };
        panel.Children.Add(new TextBlock { Text = "Conecte a Eduarda", FontSize = 21, FontWeight = FontWeights.Bold, Margin = new Thickness(0,0,0,12) });
        panel.Children.Add(new TextBlock { Text = "No mesmo Wi-Fi, aponte a câmera para o QR Code. Quem tiver o link poderá enviar recados até você desconectar.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,0,0,12) });
        string link = phone.Link;
        var qr = new Image { Source = MakeQr(link), Width = 212, Height = 212, Margin = new Thickness(0, 0, 0, 12) };
        RenderOptions.SetBitmapScalingMode(qr, BitmapScalingMode.NearestNeighbor);
        panel.Children.Add(qr);
        var box = new TextBox { Text = link, IsReadOnly = true, TextWrapping = TextWrapping.Wrap, Padding = new Thickness(8) };
        panel.Children.Add(box);
        var copy = new Button { Content = "Copiar link privado", Margin = new Thickness(0,12,0,0), Padding = new Thickness(6) };
        copy.Click += (_, _) => { try { Clipboard.SetText(link); copy.Content = "Copiado!"; } catch (System.Runtime.InteropServices.COMException) { box.SelectAll(); box.Focus(); copy.Content = "Pressione Ctrl+C"; } };
        panel.Children.Add(copy);
        panel.Children.Add(new TextBlock { Text = "Se o Firewall perguntar, permita somente redes privadas. Não encaminhe portas no roteador.", TextWrapping = TextWrapping.Wrap, Foreground = Brushes.DimGray, Margin = new Thickness(0,10,0,0) });
        dialog.Content = panel;
        dialog.ShowDialog();
    }

    internal static BitmapImage MakeQr(string link)
    {
        using var png = new MemoryStream(PngByteQRCodeHelper.GetQRCode(link, QRCodeGenerator.ECCLevel.M, 6));
        var qr = new BitmapImage();
        qr.BeginInit();
        qr.CacheOption = BitmapCacheOption.OnLoad;
        qr.StreamSource = png;
        qr.EndInit();
        qr.Freeze();
        return qr;
    }

    private void ReceiveMessage(string text, string reaction)
    {
        var next = reaction switch { "laugh" => Mood.Laugh, "angry" => Mood.Grumpy, "kiss" => Mood.Kiss,
            "dog" => Mood.Dog, "pet" => Mood.Pet, "sleep" => Mood.Sleep, _ => Mood.Smile };
        angryExit = false;
        Change(next, Math.Clamp(4500 + text.Length * 70, 8000, 21500), text.Length == 0 ? "♡" : text);
    }
}
