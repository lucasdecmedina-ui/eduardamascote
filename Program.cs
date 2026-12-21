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


internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if(Update.IsInstaller)return Update.Run();
        Extras.Load();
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
    private readonly SideStage stage = new();
    private readonly Music spotify = new();
    private readonly Wardrobe closet = new();
    private Shake shaking = new();
    private double cooldown, lastClickTime=-10, lastIrritation=-10, nextRescue, nextCry;
    private bool rude, sick, musicDance, rescueEnabled=true;
    private bool DanceAllowed => spotify.Enabled && spotify.Playing && auto && funArt!=null && touch==Touch.Normal;
    private readonly Grid root = new();
    private readonly Border balloon = new();
    private readonly TextBlock speech = new();
    private readonly Image sprite = new();
    private readonly Border placeholder = new();
    private readonly DispatcherTimer clock = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly System.Diagnostics.Stopwatch time = System.Diagnostics.Stopwatch.StartNew();
    private readonly RotateTransform tilt = new();
    private readonly TranslateTransform offset = new();
    private readonly Effects fx = new();
    private readonly Flight flight = new();
    private ImageSource[]? classic, mainArt, funArt;
    private Touch touch;
    private double releaseSpeed,lastMoveTime,lastMoveX;
    private bool byRender;
    private Armario? armario;
    private double modeUntil, petUntil, strokeStart, prevTick, peak, swing, spin, stretch, sampledX, sampledY, dropX, walkSpeed;
    private double lastKiss = -10, lastPop, lastGaze;
    private int kisses;
    private bool menuOpen, retiringLeaf, holdingPet, phoneSpeech, uiBusy;
    private (string Text,string Mood)? pending;
    private double Now => time.Elapsed.TotalSeconds;
    private double Floor => Math.Max(SystemParameters.WorkArea.Top,SystemParameters.WorkArea.Bottom - Height + 2);
    private bool Airborne => mood is Mood.Fall or Mood.Land or Mood.Drag or Mood.Rainbow;
    private readonly Random random = new();
    private readonly Queue<DateTime> clicks = new();
    private readonly ScaleTransform spriteScale = new(1, 1);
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
        var transform = new TransformGroup();
        transform.Children.Add(spriteScale); transform.Children.Add(tilt); transform.Children.Add(offset);
        sprite.RenderTransform = transform;
        sprite.Cursor = Cursors.Hand;
        RenderOptions.SetBitmapScalingMode(sprite, BitmapScalingMode.HighQuality);
        Grid.SetRow(sprite, 1);
        Grid.SetRowSpan(fx.Canopy,2);
        fx.Canopy.VerticalAlignment=VerticalAlignment.Bottom;fx.Canopy.Height=252;
        root.Children.Add(fx.Canopy);
        root.Children.Add(sprite);
        Grid.SetRowSpan(fx,2);
        fx.VerticalAlignment=VerticalAlignment.Bottom;
        fx.Height=252;
        root.Children.Add(fx);
        Panel.SetZIndex(balloon,3);
        AllowDrop=true;
        DragOver+=(_,e)=> { e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None; e.Handled=true; };
        Drop+=(_,e)=> { if(e.Data.GetData(DataFormats.FileDrop) is string[] files) ImportPaths(files); };
        PreviewKeyDown+=(_,e)=> {
            if (e.Key==Key.Escape) ResetTouch();
            if (e.Key==Key.V && (Keyboard.Modifiers & ModifierKeys.Control)!=0) Paste();
        };
        sprite.MouseLeftButtonDown += Press;
        sprite.MouseMove += Move;
        sprite.MouseLeftButtonUp += Release;
        sprite.LostMouseCapture += (_,_)=> { if(!pressed)return; bool dropped=dragging; pressed=dragging=holdingPet=false; if(dropped) BeginDrop(); };
        sprite.ContextMenu = MakeMenu();

        var label = new TextBlock { Text = "♡\nImportar cartelas\nPNG", Foreground = Brushes.White,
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
            closet.Load();
            nextRescue=Now+random.Next(72,151);
            nextCry=Now+random.Next(165,320);
            BuiltIn();
            Extras.Organize();
            if (frames.Length == 0) ImportSprite();
            clock.Tick += (_, _) => { if(!byRender)Tick(); };
            clock.Start();
            MakeTray();
            prevTick=Now;
        };
        Closed += (_, _) =>
        {
            CompositionTarget.Rendering-=RenderTick;
            clock.Stop(); stage.Close();
            phone?.Dispose();
            if (tray != null) { tray.Visible = false; tray.Dispose(); }
        };
    }


    private ContextMenu MakeMenu()
    {
        var menu = new ContextMenu();
        menu.Opened += (_,_) => { menuOpen=true; };
        menu.Closed += (_,_) => { menuOpen=false; };
        void Item(string title, Action act,ItemsControl? parent=null)
        {
            var item = new MenuItem { Header = title, Padding = new Thickness(6,4,10,4) };
            item.Click += (_, _) => act(); (parent??menu).Items.Add(item);
        }
        MenuItem Group(string title)
        {
            var group=new MenuItem{Header=title}; menu.Items.Add(group); return group;
        }
        Item("Armário…", OpenCloset);
        Item("Tirar óculos",RemoveGlasses);
        menu.Items.Add(new Separator());
        Item("Beijinho",()=>SelectTouch(Touch.Kisses));
        Item("Carinho",()=>SelectTouch(Touch.Strokes));
        Item("Dar docinho",()=>Play(Mood.Candy,4760));
        Item("Voltar ao clique normal",ResetTouch);
        menu.Items.Add(new Separator());
        var pets=Group("Chanel");
        Item("Jogar bolinha",()=>Play(Mood.Fetch,6760),pets);
        Item("Resgatar a Chanel",()=>Play(Mood.Rescue,7900),pets);
        Item("Pegar no colo",()=>Play(Mood.Dog,7300),pets);
        Item("Fazer carinho na Chanel",()=>Play(Mood.Pet,5600),pets);
        Item("Me responde • WhatsApp",()=>Play(Mood.Reply,4570));
        var life=Group("Dia a dia");
        Item("Comer Cup Noodles",()=>Play(Mood.Noodles,6900),life);
        Item("Mexer no TikTok",()=>Play(Mood.Scroll,10800),life);
        Item("Retocar maquiagem",()=>Play(Mood.Makeup,5620),life);
        Item("Óculos • Like a boss",()=>Play(Mood.Boss,4470),life);
        Item("Tirar selfies",()=>Play(Mood.Selfie,5440),life);
        Item("Chorinho",()=>Play(Mood.Cry,4590),life);
        Item("Sorrir e acenar",()=>Play(Mood.Wave,2770),life);
        Item("Espreguiçar",()=>Play(Mood.Stretch,2970),life);
        var play=Group("Brincadeiras");
        Item("Olhar e apontar",()=>Play(Mood.Watch,4750),play);
        Item("Brincar de boneca",()=>Play(Mood.Doll,8500),play);
        Item("Pular corda",()=>Play(Mood.Rope,5100),play);
        Item("Dançar",()=>Play(Mood.Dance,5100),play);
        Item("Tomar Coca-Cola Zero",()=>Play(Mood.Cola,3300),play);
        Item("Oferecer Monster branco",()=>Play(Mood.Offer,3650),play);
        Item("Fazer muque",()=>Play(Mood.Flex,3800),play);
        var gestures=Group("Outras animações");
        Item("Acenar",()=>Play(Mood.Wave,2150),gestures);
        Item("Mandar beijo",()=>Play(Mood.Kiss,2480),gestures);
        Item("Rir",()=>Play(Mood.Laugh,2080),gestures);
        Item("Pular",()=>Play(Mood.Jump,980),gestures);
        Item("Andar",()=>{ if(!Airborne){ResetTouch();StartWalk(false);} },gestures);
        Item("Correr",()=>{ if(!Airborne){ResetTouch();StartWalk(false,true);} },gestures);
        Item("Sentar",()=>Play(Mood.Sit,6250),gestures);
        Item("Dormir",()=>Play(Mood.Sleep,14000),gestures);
        menu.Items.Add(new Separator());
        Item("Conectar celular (mesmo Wi-Fi)", ConnectPhone);
        Item("Desconectar celular", () => { phone?.Dispose(); phone=null; pending=null; });
        var art=Group("Cartelas");
        Item("Usar cartelas 3.6 • Chibi original", ()=>{BuiltIn();SelectModel(false,true);},art);
        Item("Importar cartelas antigas nesta sessão…", ImportSprite,art);
        Item("Colar imagem da área de transferência", Paste,art);
        Item("Abrir pasta das cartelas", OpenAlbum,art);
        var options=Group("Preferências");
        void Toggle(string title,Func<bool> read,Action<bool> set)
        {
            var choice=new MenuItem{Header=title,IsCheckable=true};
            choice.Click+=(_,_)=>set(choice.IsChecked);
            menu.Opened+=(_,_)=>choice.IsChecked=read();
            options.Items.Add(choice);
        }
        Toggle("Usar estilo 3.4 nesta sessão",()=>Doll.Articulated,v=>SelectModel(v));
        Toggle("Dançar com Spotify",()=>spotify.Enabled,v=>spotify.Enabled=v);
        Toggle("Resgate aleatório",()=>rescueEnabled,v=>rescueEnabled=v);
        Item("Restaurar roupa original",()=>{try{Wear(new int[12]);armario?.SelectLook(closet.Current);}catch(Exception ex){Error(ex);}},options);
        var check=new MenuItem{Header="Movimentos automáticos",IsCheckable=true,IsChecked=true};
        options.Items.Add(check); menu.Opened+=(_,_)=>check.IsChecked=auto;
        check.Click+=(_,_)=>{auto=check.IsChecked;if(!Airborne){ResetTouch();Change(Mood.Idle,0);}};
        Item("Pequena",()=>ResizeMascot(.75),options);
        Item("Normal",()=>ResizeMascot(1),options);
        Item("Grande",()=>ResizeMascot(1.3),options);
        Item("Fechar mascote", Close);
        return menu;
    }

    private void OpenAlbum()
    {
        try
        {
            Directory.CreateDirectory(Extras.Folder);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Extras.Folder){UseShellExecute=true});
        }
        catch(Exception ex){ Error(ex); }
    }

    private void Error(Exception ex) => MessageBox.Show(this,ex.Message,"Eduarda Mascote",MessageBoxButton.OK,MessageBoxImage.Warning);

    private void MakeTray()
    {
        tray = new WinForms.NotifyIcon { Icon = System.Drawing.SystemIcons.Application, Text = "Eduarda Mascote", Visible = true };
        var menu = new WinForms.ContextMenuStrip();
        void Item(string text, Action action) => menu.Items.Add(text, null, (_, _) => Dispatcher.Invoke(action));
        Item("Armário…",OpenCloset);
        Item("Tirar óculos",RemoveGlasses);
        Item("Conectar celular", ConnectPhone);
        Item("Importar cartelas", ImportSprite);
        Item("Abrir pasta das cartelas",OpenAlbum);
        Item("Voltar ao clique normal",ResetTouch);
        Item("Mostrar mascote", () => { Show(); Activate(); });
        Item("Sair", Close);
        tray.ContextMenuStrip = menu;
        tray.DoubleClick += (_, _) => Dispatcher.Invoke(() => { Show(); Activate(); });
    }

    private void ResizeMascot(double newFactor)
    {
        double bottom = Top + Height;
        if(Airborne)return;
        factor = newFactor;shownFrame=-1;
        fx.Canopy.Height=fx.Height=252*factor;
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


    private void BuiltIn()
    {
        mainArt=Extras.Base.Take(48).ToArray();
        funArt=Extras.Base.Skip(48).ToArray();
        RefreshArt();
    }

    private int Use(BitmapSource sheet)
    {
        if(Extras.IsEmbeddedArt(sheet))
            throw new InvalidDataException("Essa cartela já vem na versão 3.6. Para recuperar as poses da 2.0, selecione Eduarda-96.png ou os dois arquivos Movimentos e Brincadeiras.");
        int kind=Atlas.Identify(sheet);
        var contents=Atlas.Slice(sheet,kind);
        switch(kind)
        {
            case 12: classic=contents; break;
            case 1: mainArt=contents; break;
            case 2: funArt=contents; break;
            case 96: mainArt=contents.Take(48).ToArray(); funArt=contents.Skip(48).ToArray(); break;
        }
        return kind;
    }

    private void RefreshArt()
    {
        if(mainArt==null && classic==null && funArt==null)return;
        closet.Clear();frames=new ImageSource[96];
        for(int i=0;i<48;i++)
        {
            int backup=i switch { 6 or 7 or 8 or 9 or 10 or 11=>25,12 or 13 or 14 or 15 or 16 or 17=>29,
                26 or 27 or 28 or 29=>36, 30 or 32 or 33 or 34=>45, 31=>46, >=36 and <=41=>6, >=42=>17, 19 or 20 or 35=>5, _=>0 };
            frames[i]=mainArt?[i] ?? classic?[Clips.Fallback(i)] ?? funArt![backup];
        }
        for(int i=48;i<96;i++)frames[i]=funArt?[i-48]??frames[Clips.Basic(i)];
        shownFrame=-1;
        placeholder.Visibility=Visibility.Collapsed;
        if(!Airborne) Change(Mood.Idle,0);
    }

    private void ImportSprite()
    {
        uiBusy=true;
        try
        {
            var picker=new OpenFileDialog {Title="Selecione os dois PNGs da Eduarda • Movimentos e Brincadeiras",Filter="Cartelas PNG (*.png)|*.png",CheckFileExists=true,Multiselect=true};
            if(picker.ShowDialog(this)==true) ImportPaths(picker.FileNames);
        }
        finally {uiBusy=false;}
    }

    private void ImportPaths(string[] paths)
    {
        bool imported=false,embedded=false;
        foreach(var file in paths.Where(x=>x.EndsWith(".png",StringComparison.OrdinalIgnoreCase)).Take(5))
        {
            try
            {
                using var stream=File.OpenRead(file);
                var sheet=Atlas.Read(stream);
                if(Extras.IsEmbeddedArt(sheet)){embedded=true;continue;}
                int k=Use(sheet);
                imported=true;
                Album.Keep(sheet,k,file);
            }
            catch(Exception ex){Error(ex);}
        }
        if(imported) FinishImport();
        else if(embedded) BuiltIn();
    }

    private void Paste()
    {
        try
        {
            BitmapSource? source=null;
            if (Clipboard.GetData("PNG") is Stream png)
            {
                if(png.CanSeek)png.Position=0;
                source=Atlas.Read(png);
            }
            if(source==null && Clipboard.ContainsImage())source=Clipboard.GetImage();
            if(source==null)throw new InvalidDataException("Copie o PNG original ou arraste os dois arquivos para a mascote.");
            var pixel=new byte[4];
            new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0).CopyPixels(new Int32Rect(0,0,1,1),pixel,4,0);
            if(pixel[3]>128)throw new InvalidDataException("A imagem copiada perdeu a transparência. Use Importar cartelas PNG.");
            int k=Use(source);
            Album.Keep(source,k,null);
            FinishImport();
        }
        catch(Exception ex){ Error(ex); }
    }

    private void FinishImport()
    {
        RefreshArt();
        if(mainArt!=null && funArt!=null)
        {
            try { Album.Export(frames);Extras.Organize(); } catch(Exception ex){ Error(ex); }
        }
        if(!Airborne)Play(Mood.Wave,2000);
    }

    private void Press(object sender, MouseButtonEventArgs e)
    {
        if (frames.Length==0) return;
        pressed=true; dragging=false;
        pressScreen=PointToScreen(e.GetPosition(this));
        origin=new Point(Left,Top);
        releaseSpeed=0;lastMoveTime=Now;lastMoveX=Left;
        sampledX=Left; sampledY=Top;
        sprite.CaptureMouse();
        if(touch==Touch.Strokes && !Airborne)
        {
            holdingPet=true; BeginStroke();
        }
        e.Handled=true;
    }

    private void Move(object sender, MouseEventArgs e)
    {
        if (!pressed || e.LeftButton!=MouseButtonState.Pressed) return;
        var p=PointToScreen(e.GetPosition(this));
        var dpi=VisualTreeHelper.GetDpi(this);
        double dx=(p.X-pressScreen.X)/dpi.DpiScaleX,dy=(p.Y-pressScreen.Y)/dpi.DpiScaleY;
        if(!dragging && Math.Abs(dx)+Math.Abs(dy)>(holdingPet?35:6))
        {
            ResetTouch(); dragging=true; holdingPet=false; retiringLeaf=false;
            shaking=new Shake();sick=false;
            clicks.Clear();
            Change(Mood.Drag,0);
        }
        if(dragging)
        {
            shaking.Sample(dx,dy,Now,factor); sick=shaking.Dizzy; Left=origin.X+dx; Top=origin.Y+dy; Clamp();
            double elapsed=Now-lastMoveTime;
            if(elapsed>=.008)
            {
                releaseSpeed=.55*releaseSpeed+.45*(Left-lastMoveX)/elapsed;
                lastMoveTime=Now;lastMoveX=Left;
            }
        }
    }

    private void Release(object sender,MouseButtonEventArgs e)
    {
        if (!pressed) return;
        var tapped=e.GetPosition(fx);
        bool moved=dragging, stroked=holdingPet;
        pressed=dragging=holdingPet=false;
        sprite.ReleaseMouseCapture();
        if(moved) BeginDrop();
        else if(stroked) { petUntil=Now+1; modeUntil=Now+7; }
        else if(!Airborne)
        {
            if(touch==Touch.Kisses) GiveKiss(tapped.X/factor,tapped.Y/factor);
            else HandleClick();
        }
        e.Handled=true;
    }

    private void ResetTouch()
    {
        touch=Touch.Normal; modeUntil=0; holdingPet=false; petUntil=0; kisses=0;
        clicks.Clear(); cooldown=0;lastIrritation=-10;rude=false; angryExit=false;sprite.Cursor=Cursors.Hand;
        if(mood==Mood.Cuddle)Change(Mood.Idle,0);
    }
    private void SelectTouch(Touch selected)
    {
        if(Airborne || frames.Length==0)return;
        ResetTouch();
        touch=selected; modeUntil=Now+7;
        if(selected==Touch.Kisses) GiveKiss(147,145);
        else BeginStroke();
    }
    private void BeginStroke()
    {
        if(mood!=Mood.Cuddle){strokeStart=Now;Change(Mood.Cuddle,0);}
        petUntil=Now+1.55; modeUntil=Now+7;
        fx.Pop(166,120,Now);
        lastPop=Now;
    }

    private void GiveKiss(double x,double y)
    {
        if(Now-lastKiss>3.4)kisses=0;
        ++kisses;lastKiss=Now;modeUntil=Now+7;
        fx.Pop(Math.Clamp(x,64,188),Math.Clamp(y,105,198),Now,kisses>=5?3:1);
        var reaction=kisses>=5 ? Mood.Laugh : kisses>=3 ? Mood.Bashful : Mood.Smile;
        if(mood==reaction)until=DateTime.UtcNow.AddSeconds(2.3);
        else Change(reaction,2300);
    }

    private void HandleClick()
    {
        var now=DateTime.UtcNow;double stamp=Now;
        if(stamp-lastClickTime>3.2){clicks.Clear();cooldown=0;rude=false;}
        lastClickTime=stamp;
        if(angryExit || (mood==Mood.Run && stamp<cooldown))
        {
            cooldown=stamp+3.2;
            if(!phoneSpeech)Bubble("@!#@$%",1450,false);
            return;
        }
        clicks.Enqueue(now);
        while(clicks.Count>0 && now-clicks.Peek()>TimeSpan.FromSeconds(3.2))clicks.Dequeue();
        int count=clicks.Count;
        if(stamp<cooldown)count=Math.Max(5,count);
        else if(stamp-lastIrritation<3.2)count=Math.Max(3,count);
        if(count>=3)lastIrritation=stamp;
        if(count>=5)cooldown=stamp+3.2;
        rude=count>=7;
        if(count>=8) {angryExit=true;Change(Mood.Grumpy,1030);}
        else if(count>=3)Change(Mood.Grumpy,1950);
        else Change(count==2?Mood.Laugh:Mood.Smile,1430);
        if(count>=5 && !phoneSpeech) Bubble(new[]{"@!#@$%!!","&%$#@!!","#@$%!","@!#@$"}[random.Next(4)],1900,false);
    }
    private void Play(Mood m,int duration)
    {
        if(Airborne || frames.Length==0)return;
        ResetTouch();
        angryExit=false;
        if(funArt==null && (m is Mood.Watch or Mood.Doll or Mood.Fetch or Mood.Rope or Mood.Dance or Mood.Cola or Mood.Offer or Mood.Flex))
        {
            var answer=MessageBox.Show(this,"Esta animação usa a cartela de brincadeiras. Importar os PNGs agora?","Cartelas da Eduarda",MessageBoxButton.YesNo,MessageBoxImage.Information);
            if(answer==MessageBoxResult.Yes)ImportSprite();
            if(funArt==null)return;
        }
        Change(m,duration);
    }

    private void Change(Mood next,int ms)
    {
        if(mood is Mood.Fetch or Mood.Rescue)stage.Close();
        bool useRender=IsVisible && (next is Mood.Fall or Mood.Land);
        if(useRender!=byRender)
        {
            byRender=useRender;prevTick=Now;
            if(byRender)CompositionTarget.Rendering+=RenderTick;
            else CompositionTarget.Rendering-=RenderTick;
        }
        musicDance=false;
        if(next!=Mood.Grumpy)rude=false;
        mood=next; entered=DateTime.UtcNow;
        until=ms==0 ? DateTime.MaxValue:entered.AddMilliseconds(ms);
        if(next==Mood.Idle)nextActivity=entered.AddMilliseconds(random.Next(3100,7200));
        if(next is not (Mood.Walk or Mood.Run))facing=1;
        if(next is not (Mood.Grumpy or Mood.Run or Mood.Walk))angryExit=false;
        if(next==Mood.Watch)lastGaze=-1;
        if(next==Mood.Rescue)nextRescue=Now+random.Next(200,435);
        if(next==Mood.Cry)nextCry=Now+random.Next(290,560);
        if(next is Mood.Fetch or Mood.Rescue)
        {
            var work=SystemParameters.WorkArea; facing=Left+Width/2<work.Left+work.Width/2?1:-1;
            if(IsVisible)stage.Open(this,next,factor,(int)facing);
        }
        if(next is Mood.Kiss or Mood.Candy)lastPop=Now;
        RenderFrame();
    }

    private void Bubble(string words,int milliseconds,bool fromPhone)
    {
        if(string.IsNullOrWhiteSpace(words))return;
        phoneSpeech=fromPhone;
        speech.Text=words;
        balloon.Visibility=Visibility.Visible;
        PositionBubble(Top+Height);
        speechUntil=DateTime.UtcNow.AddMilliseconds(milliseconds);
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



    private void BeginDrop()
    {
        if (Floor-Top<1) { Top=Floor;Change(Mood.Land,530);return; }
        dropX=Left;
        var area=SystemParameters.WorkArea;
        flight.Begin(Floor-Top,factor,Now-lastMoveTime>.1?0:releaseSpeed,Left-area.Left,area.Right-Width-Left);
        Change(Mood.Fall,0);
    }

    private void StartWalk(bool fleeing,bool run=false)
    {
        var area=SystemParameters.WorkArea;
        double min=area.Left,max=Math.Max(min,area.Right-Width);
        double step=(fleeing ? 440:run ? 365:random.Next(140,310))*factor;
        int direction=fleeing ? (Left>(min+max)/2?-1:1) : (random.Next(2)==0?-1:1);
        targetX=Math.Clamp(Left+direction*step,min,max);
        if(Math.Abs(targetX-Left)<90)targetX=Math.Clamp(Left-direction*step,min,max);
        walkSpeed=0;
        Change(fleeing||run ? Mood.Run : Mood.Walk,0);
        facing=targetX<Left?-1:1;
    }

    private static readonly (Mood Mood,int Ms)[] Actions={
        (Mood.Walk,0),(Mood.Walk,0),(Mood.Run,0),(Mood.Sit,5500),(Mood.Wave,1900),
        (Mood.Pet,4300),(Mood.Dog,6300),(Mood.Sleep,12200),(Mood.Kiss,2300),
        (Mood.Laugh,1850),(Mood.Jump,960),(Mood.Walk,0),
        (Mood.Watch,4670),(Mood.Watch,4670),(Mood.Doll,8430),(Mood.Rope,5100),
        (Mood.Fetch,6760),(Mood.Dance,5020),(Mood.Cola,3200),(Mood.Offer,3650),
        (Mood.Flex,3800),(Mood.Walk,0),(Mood.Walk,0),(Mood.Watch,4670)
    };
    private Mood previous=Mood.Idle;
    private void NextActivity()
    {
        switch(random.Next(14))
        {
            case 0: case 1: Change(Mood.Scroll,random.Next(7300,13800));return;
            case 2: Change(Mood.Noodles,6900);return;
            case 3: Change(Mood.Selfie,5440);return;
            case 4: Change(Mood.Boss,4470);return;
            case 5: Change(Mood.Makeup,5620);return;
            case 6: Change(Mood.Stretch,2970);return;
        }
        int limit=funArt==null?12:Actions.Length;
        var action=Actions[random.Next(limit)];
        if(action.Mood==previous) action=Actions[random.Next(limit)];
        previous=action.Mood;
        if(action.Mood is Mood.Walk or Mood.Run)StartWalk(false,action.Mood==Mood.Run);
        else Change(action.Mood,action.Ms);
    }

    private void RenderTick(object? sender,EventArgs e){if(byRender)Tick();}

    private void Tick()
    {
        var now=DateTime.UtcNow;
        double stamp=Now,dt=Math.Clamp(stamp-prevTick,.001,.045);prevTick=stamp;
        if(now>=speechUntil && balloon.Visibility==Visibility.Visible && !pressed)
        {
            balloon.Visibility=Visibility.Hidden; speech.Text=""; phoneSpeech=false;
            PositionBubble(Top+Height);
        }
        if (frames.Length==0 || uiBusy)return;
        if(IsVisible) _=spotify.Poll(stamp);
        if(musicDance&&!DanceAllowed)Change(Mood.Idle,0);
        if(!menuOpen && !pressed && !phoneSpeech && touch==Touch.Normal && stamp>=cooldown && auto && pending==null &&
           (mood==Mood.Idle || musicDance || mood==Mood.Scroll || mood==Mood.Sleep || (mood==Mood.Walk && !angryExit)))
        {
            if(rescueEnabled && stamp>=nextRescue)Change(Mood.Rescue,7900);
            else if(stamp>=nextCry)Change(Mood.Cry,4590);
            else if(!musicDance && DanceAllowed)
            {
                Change(Mood.Dance,0);musicDance=true;
            }
        }
        if(!pressed && touch!=Touch.Normal && stamp>modeUntil)ResetTouch();
        if(dragging)
        {
            double dx=(Left-sampledX)/factor,dy=(Top-sampledY)/factor;
            // Impulses follow the pointer. A damped pendulum keeps swinging after it stops.
            spin+=Math.Clamp(dx*1.95,-96,96);
            stretch=Math.Clamp(stretch+dy*.0016,-.07,.07);
            peak=Math.Min(1,peak+(Math.Abs(dx)+Math.Abs(dy))*.012);
            sampledX=Left; sampledY=Top;
        }
        spin+=(-swing*100-spin*9)*dt;
        swing=Math.Clamp(swing+spin*dt,-27,27);
        stretch*=Math.Exp(-dt*11);
        peak*=Math.Exp(-dt*3.8);

        if(!pressed && !menuOpen)
        {
            if(mood==Mood.Fall)
            {
                bool landed=flight.Step(dt,factor);
                var area=SystemParameters.WorkArea;
                Left=Math.Clamp(dropX+flight.Sway,area.Left,Math.Max(area.Left,area.Right-Width));
                Top=Math.Max(area.Top,Floor-flight.HeightLeft);
                if(landed)
                {
                    retiringLeaf=flight.Opening>.1;
                    Top=Floor;
                    Change(Mood.Land,retiringLeaf?770:530);
                }
            }
            else if(mood is Mood.Walk or Mood.Run)
            {
                double left=targetX-Left;
                double vmax=(mood==Mood.Run ? 235 : 90)*factor;
                double speed=Math.Min(vmax,Math.Sqrt(2*850*factor*Math.Abs(left)));
                walkSpeed=Math.Min(speed,walkSpeed+870*factor*dt);
                Left+=Math.Sign(left)*Math.Min(Math.Abs(left),walkSpeed*dt);
                if(Math.Abs(targetX-Left)<.6){Left=targetX;Change(Mood.Idle,0);}
            }
            else if(mood==Mood.Cuddle && stamp>=petUntil)Change(Mood.Smile,1000);
            else if(now>=until)
            {
                if(mood==Mood.Land)retiringLeaf=false;
                if(mood==Mood.Land && sick){sick=false;Change(Mood.Rainbow,3370);}
                else if(angryExit)StartWalk(true);
                else Change(Mood.Idle,0);
            }
            else if(auto && touch==Touch.Normal && mood==Mood.Idle && now>=nextActivity && !phoneSpeech && stamp>=cooldown)NextActivity();
            if(!Airborne && pending is { } msg)
            {
                pending=null;
                ReceiveMessage(msg.Text,msg.Mood);
            }
        }
        RenderFrame();
    }

    private static double Hop(double x) => x<=0 || x>=1 ? 0 : 4*x*(1-x);

    private void RenderFrame()
    {
        if(frames.Length==0)return;
        var now=DateTime.UtcNow;
        double t=Math.Max(0,(now-entered).TotalSeconds);
        double remaining=(until-now).TotalSeconds, at=Now;
        int frame=Clips.Frame(mood,t,remaining,flight.Opening>.25);
        double roll=0,bob=0,dx=0,scale=1+.007*Math.Sin(3*t),sx=1;
        sprite.RenderTransformOrigin=Airborne && mood!=Mood.Land ? new Point(.5,.22) : new Point(.5,.97);
        fx.CanopyBob=fx.CanopyFlex=fx.CanopyOffset=fx.Release=0;
        fx.Opening=0;fx.Tilt=0;fx.Petting=false;fx.Blush=0;fx.Throw=-1;fx.Pulse=0;
        switch(mood)
        {
            case Mood.Drag:
                roll=swing+Math.Sin(t*4.7)*2.1;
                bob=-2+2*Math.Sin(t*5.8);
                scale=1-stretch; sx=1+stretch*.55;
                if(peak>.25)frame=Math.Abs(swing)>7?33:32;
                if(frame==33)facing=swing>=0?-1:1;
                else facing=1;
                break;
            case Mood.Fall:
            {
                frame=flight.Frame;
                fx.Opening=flight.Opening;
                fx.Tilt=flight.Tilt;
                fx.CanopyFlex=flight.Flex;
                fx.CanopyOffset=-flight.Swing*.86;
                fx.CanopyBob=flight.Float*.4;
                roll=swing*.55+flight.Swing;
                bob=flight.Float;
                dx=flight.Swing*.7;
                break;
            }
            case Mood.Land:
            {
                if(retiringLeaf)
                {
                    double u=Math.Clamp(t/.61,0,1);
                    fx.Release=u*u*(3-2*u);
                    fx.Opening=flight.Opening*(1-.19*fx.Release);
                    if(t>=.61)fx.Opening=0;
                    fx.Tilt=flight.Tilt*(1-fx.Release);
                    fx.CanopyFlex=flight.Flex*(1-fx.Release);
                    frame=t<.075?211:t<.152?212:t<.266?213:t<.37?214:215;
                    bob=-3.0*Hop((t-.23)/.22);
                    roll=-1.7*Hop(t/.21)+1.2*Hop((t-.21)/.23);
                }
                double press=Hop(t/.205),rebound=Hop((t-.205)/.245);
                scale=1-(retiringLeaf ? .065 : .11)*press+.032*rebound;
                sx=1+.06*press-.021*rebound;
                break;
            }
            case Mood.Walk: bob=-2.2*Math.Abs(Math.Sin(t*Math.PI/.312)); break;
            case Mood.Run: bob=-4*Math.Abs(Math.Sin(t*Math.PI/.216)); break;
            case Mood.Watch:
                if(at-lastGaze>.24 && IsVisible)
                {
                    var pt=PointFromScreen(new Point(WinForms.Cursor.Position.X,WinForms.Cursor.Position.Y));
                    if(Math.Abs(pt.X-Width/2)>35)facing=pt.X<Width*.5?-1:1;
                    lastGaze=at;
                }
                roll=facing*2.4*Math.Sin(Math.Min(1,t/2.3)*Math.PI);
                break;
            case Mood.Jump: bob=-38*Hop((t-.16)/.41); break;
            case Mood.Rope: bob=-30*Hop((t%.636-.219)/.31); break;
            case Mood.Dance:
                roll=5.1*Math.Sin(t*Math.PI/.41);
                dx=7.2*Math.Sin(t*Math.PI/.82);
                bob=-6*Math.Abs(Math.Sin(t*Math.PI/.41)); break;
            case Mood.Sleep: scale=1+Math.Sin(t*2.1)*.019;break;
            case Mood.Laugh:
                bob=-5*Math.Abs(Math.Sin(t*10));
                scale=1+Math.Sin(t*20)*.022;roll=2*Math.Sin(t*5);
                if(kisses>=5)fx.Pulse=Math.Clamp(2.2-t,0,1);
                break;
            case Mood.Bashful:
                roll=3.4*Math.Sin(t*4);
                if(frame==18 && mainArt!=null)fx.Blush=Math.Min(1,t*7);
                break;
            case Mood.Cuddle:
                fx.Petting=true;fx.Stroke=(at-strokeStart)*5.5;
                roll=Math.Sin(fx.Stroke)*2.4;
                scale=.99-.018*Math.Cos(2*fx.Stroke);
                if(at-lastPop>.64){fx.Pop(174,124,at);lastPop=at;}
                break;
            case Mood.Kiss:
                if(frame==23 && at-lastPop>1.2){fx.Pop(183,142,at);lastPop=at;}
                break;
            case Mood.Grumpy: dx=t<.5 ? 3*Math.Sin(t*44)*(1-t*2):0; break;
            case Mood.Dog: roll=t>1.35 ? 2.4*Math.Sin(3.5*t):0; break;
            case Mood.Doll: roll=Math.Sin(5*t)*1.8; break;
            case Mood.Fetch:
            case Mood.Rescue:
                stage.Update(t);
                break;
            case Mood.Rainbow:
                roll=t<.68?Math.Sin(t*15)*6:Math.Sin(t*12)*.8;
                break;
            case Mood.Reply:
                dx=t>1.3&&t<4.25 ? Math.Sin(t*24)*1.75 : 0;
                break;
            case Mood.Cry: scale=1+Math.Sin(t*17)*.012;break;
            case Mood.Scroll: roll=Math.Sin(t*2.5)*1.7;break;
            case Mood.Wave: dx=2.5*Math.Sin(7*t);break;
            case Mood.Selfie: roll=2.25*Math.Sin(4.2*t);break;
            case Mood.Boss: bob=-2*Hop((t-1)/.6);
                break;
            case Mood.Offer: sx=1+.022*Hop((t-.7)/1.8);break;
            case Mood.Candy:
                if(t>=1.66 && t<3.58)
                {
                    double loop=(t-1.66)%.64;
                    bob=-44*Hop((loop-.16)/.48);
                    if(loop<.16){scale=1-.08*Hop(loop/.16);sx=1+.07*Hop(loop/.16);}
                    roll=3*Math.Sin((t-1.66)*Math.PI/.64);
                }
                fx.Pulse=Math.Clamp((t-1.01)*3,0,1)*Math.Clamp(4.55-t,0,1);
                if(t>1 && at-lastPop>.48 && t<4.2){fx.Pop(random.Next(70,174),135,at,2);lastPop=at;}
                break;
        }
        frame=Extras.Pick(mood,t,frame,rude,sick);
        fx.Dizzy=(mood==Mood.Drag && sick) || (mood==Mood.Rainbow && t<.8);
        fx.Elapsed=t;
        fx.Action=mood is Mood.Rainbow or Mood.Reply or Mood.Scroll or Mood.Selfie or Mood.Boss ? mood:Mood.Idle;
        if(mood==Mood.Drag && sick)roll+=Math.Sin(8*t)*5;
        if(fx.Opening>0)(fx.LeftHand,fx.RightHand)=Glide.Hands(frame,dx,bob,roll,sx,scale,true,mood==Mood.Land);
        if(frame!=shownFrame)
        {
            var src=OutfitSource(frame);
            sprite.Margin=new Thickness(0,closet.Plain&&!Doll.BuiltIn(src,frame)?0:-31.5*factor,0,0);
            sprite.Source=closet.Frame(src,frame);shownFrame=frame;
        }
        spriteScale.ScaleX=facing*sx; spriteScale.ScaleY=scale;
        tilt.Angle=roll; offset.X=dx*factor;offset.Y=bob*factor;
        fx.Advance(at);
        clock.Interval=TimeSpan.FromMilliseconds(mood==Mood.Idle && at-lastPop>1.2 && !pressed ? 48:16);
    }


    internal static bool TestMoodFrames()
    {
        var found=new HashSet<int>();
        foreach(var m in Enum.GetValues<Mood>())
        {
            for(int i=0;i<850;i++)
            {
                int frame=Clips.Frame(m,i*.01,8.5-i*.01);
                if(frame<0||frame>=96||Clips.Fallback(Clips.Basic(frame)) is <0 or >=12) return false;
                found.Add(frame);
            }
        }
        if(found.Count!=96)throw new InvalidDataException("Unreachable sprite indices: "+string.Join(",",Enumerable.Range(0,96).Except(found)));
        var extra=new HashSet<int>();
        foreach(var m in Enum.GetValues<Mood>())
        for(int i=0;i<810;i++)
        {
            extra.Add(Extras.Pick(m,i*.01,0,false,false));
            extra.Add(Extras.Pick(m,i*.01,0,true,true));
        }
        if(Enumerable.Range(96,96).Where(i=>i<120||i>=132).Except(extra).Any())
            throw new InvalidDataException("Unreachable extra pose");
        var f=new Flight();
        f.Begin(610,1);
        for(int i=0;i<60;i++)f.Step(1.0/60,1);
        if(f.HeightLeft<380 || !f.Leaf || f.Opening<.95 || Math.Abs(f.Sway)<1)return false;
        for(int i=0;i<500;i++)f.Step(1.0/60,1);
        if(f.HeightLeft>0)return false;
        f.Begin(40,1);
        for(int i=0;i<30;i++)f.Step(1.0/60,1);
        return !f.Leaf && f.Opening==0 && f.HeightLeft==0;
    }

    internal static bool TestDesktop()
    {
        void Require(bool ok,string label)
        {
            if(!ok)throw new InvalidOperationException(label);
        }
        var w=new MascotWindow();
        var basic=BitmapSource.Create(1448,1086,96,96,PixelFormats.Bgra32,null,new byte[1448*1086*4],1448*4);
        var large=BitmapSource.Create(1086,1448,96,96,PixelFormats.Bgra32,null,new byte[1086*1448*4],1086*4);
        w.Use(basic); w.RefreshArt();
        Require(w.classic?.Length==12 && w.frames.Length==96,"legacy");
        w.mainArt=Atlas.Slice(large,1);
        w.funArt=Atlas.Slice(large,2);
        w.RefreshArt();
        for (int index=0;index<w.frames.Length;index++)
        {
            var f=w.frames[index];
            Require(f.Width==240 && f.Height==190,$"render alignment {index}: {f.Width} x {f.Height}");
        }
        var folder=Path.Combine(Path.GetTempPath(),"eduarda-tests-"+Guid.NewGuid().ToString("N"));
        var first=Album.Keep(large,1,null,folder);
        var second=Album.Keep(large,1,null,folder);
        Require(first!=second && File.Exists(first) && File.Exists(second),"keep originals");
        var full=Album.Export(w.frames,folder);
        using(var file=File.OpenRead(full))
        {
            var sheet=Atlas.Read(file);
            Require(Atlas.Identify(sheet)==96 && Atlas.Slice(sheet,96).Length==96,"album roundtrip");
        }
        File.Delete(first); File.Delete(second); File.Delete(full); Directory.Delete(folder);
        foreach(var m in Enum.GetValues<Mood>())w.Change(m,1900);
        w.Change(Mood.Idle,0);
        Require(w.balloon.Visibility==Visibility.Hidden,"automatic dialogue");
        w.HandleClick();w.HandleClick();w.HandleClick();w.HandleClick();
        Require(w.speech.Text=="" && w.mood==Mood.Grumpy,"silent reactions");
        w.HandleClick();
        Require(w.speech.Text.Contains('@') && !w.speech.Text.Any(char.IsLetter),"censored click");
        for(int i=0;i<3;i++)w.HandleClick();
        Require(w.angryExit && w.rude,"angry exit");
        for(int repeated=0;repeated<35;repeated++) w.HandleClick();
        Require(w.mood==Mood.Grumpy && w.angryExit,"never smile on repeated clicks");
        w.StartWalk(true);w.HandleClick();
        Require(w.mood==Mood.Run,"escape immune to clicks");
        w.Change(Mood.Idle,0);w.clicks.Clear();w.HandleClick();
        Require(w.mood==Mood.Grumpy && w.speech.Text.Contains('@'),"no smile after escape");
        w.ResetTouch();w.HandleClick();
        Require(w.mood==Mood.Smile,"normal clicks recover");
        foreach(var file in Extras.Sheets)
        {
            using var png=typeof(Extras).Assembly.GetManifestResourceStream(file)!;
            Require(Extras.IsEmbeddedArt(Atlas.Read(png)),"guard against overwriting the base");
        }
        Require(!Extras.IsEmbeddedArt(large),"base remains importable");
        var motion=new Shake();
        for(int n=0;n<6;n++)motion.Sample(46*n,0,.09*n,1);
        Require(!motion.Dizzy,"normal drag");
        for(int n=0;n<7;n++)motion.Sample(n%2==0?65:-65,10,.7+.12*n,1);
        Require(motion.Dizzy,"quick reversals");
        Require(Extras.Frames.All(img=>img!=null && img.Width==240 && img.Height==190),"bonus frames");
        Require(SideStage.Fetch(2.92,400).Back && SideStage.Fetch(4.41,400).Dog<100,"Chanel comes back");
        var drawing=new DrawingVisual();
        using(var dc=drawing.RenderOpen())
        {
            for(double beat=0;beat<7.9;beat+=.12)
            {
                SideStage.Paint(dc,Mood.Fetch,beat,400); SideStage.Paint(dc,Mood.Rescue,beat,400);
                Reactions.Draw(dc,Mood.Scroll,beat,false); Reactions.Draw(dc,Mood.Rainbow,beat,true);
            }
        }
        for(int n=0;n<8;n++)
        {
            int[] look={n%6,2,n%6,4,n%5,6,n,13,n%6,n%6};
            Require(Wardrobe.Preview(Extras.Frames[84],look,180).Length>400,"outfit image");
            w.closet.Set(look,false);
            foreach(var i in new[]{0,11,26,39,63,72,93,103,155,188}) w.closet.Frame(i>=96 ? Extras.Frames[i-96]:w.frames[i],i);
        }
        w.closet.Set(new int[10],false);
        Require(Music.Matches("Spotify.exe",Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing)
            && !Music.Matches("Spotify.exe",Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Paused)
            && !Music.Matches("Browser",Windows.Media.Control.GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing),"Spotify filter");
        w.ReceiveMessage("","wave");
        Require(w.speech.Text=="" && w.balloon.Visibility==Visibility.Hidden,"no accidental empty message");
        w.SelectTouch(Touch.Kisses);
        for(int i=0;i<2;i++)w.GiveKiss(120,142);
        Require(w.mood==Mood.Bashful,"blush");
        w.GiveKiss(120,142);w.GiveKiss(120,142);
        Require(w.mood==Mood.Laugh && w.clicks.Count==0,"happy kisses");
        w.SelectTouch(Touch.Strokes);w.RenderFrame();
        Require(w.fx.Petting && w.mood==Mood.Cuddle,"hand");
        w.Play(Mood.Candy,4700);
        Require(w.mood==Mood.Candy && w.touch==Touch.Normal,"candy");
        w.Top=w.Floor-355;w.BeginDrop();
        w.ReceiveMessage("🐾","dog");
        Require(w.mood==Mood.Fall && w.pending!=null && w.flight.Leaf,"message during flight");
        w.flight.Step(.56,1);w.RenderFrame();
        Require(w.fx.Opening>.9,"leaf opening");
        w.Change(Mood.Idle,0);w.Tick();
        Require(w.speech.Text=="🐾" && w.mood==Mood.Dog,"queued message");
        w.ReceiveMessage(new string('x',240),"dog");
        Require(w.Height>252 && w.mood==Mood.Dog && !w.angryExit,"phone speech");
        w.CheckGlide();
        w.Close();
        LookTests.Check();
        MotionChecks.Check();
        return MakeQr("http://127.0.0.1:12345/#key=test").PixelWidth>0;
    }


    private System.Threading.Tasks.Task<string> LookRequest(string path,int[]? values)
        => Dispatcher.InvokeAsync(()=>
        {
            if(phone==null||frames.Length==0)throw new InvalidOperationException();
            int pose=path switch{"/walk"=>7,"/sit"=>37,"/dance"=>77,"/chanel"=>47,"/folha"=>201,"/wave"=>183,_=>0};
            var outfit=values==null?closet.Current:Wardrobe.Normalize(values);
            if(path=="/dress")
            {
                Wear(outfit);
                armario?.SelectLook(outfit);
            }
            var avatar=Convert.ToBase64String(Wardrobe.Preview(OutfitSource(pose),outfit,pose,2));
            var pieces=path=="/catalog"?Catalog.Miniatures():null;
            if(path=="/current"&&(outfit[0]>=19||outfit[2]>=13))
            {
                outfit=outfit.ToArray();if(outfit[0]>=19)outfit[0]=7;if(outfit[2]>=13)outfit[2]=outfit[2]==13?3:8;
            }
            return System.Text.Json.JsonSerializer.Serialize(new {look=outfit,avatar,pieces,wardrobeVersion=33,modular=true,full=mainArt!=null&&funArt!=null});
        }).Task;

    private void CheckGlide()
    {
        // Expire the particles from the preceding kiss tests.
        fx.Advance(Now+10);
        BuiltIn();speech.Text="";balloon.Visibility=Visibility.Hidden;
        phoneSpeech=false;PositionBubble(Floor+Height);
        closet.Set(new[]{6,7,6,6,3,2,0,0,0,0,0,0},false);
        var visual=new DrawingVisual();
        using(var stage=visual.RenderOpen())
        {
            stage.DrawRectangle(Px.Ink("ede6f5"),null,new Rect(0,0,1080,810));
            flight.Begin(490,1);Change(Mood.Fall,0);
            int n=0;
            foreach(double at in new[]{.04,.23,.41,.68,1.07,1.56,2.3,3.2,4.1,5.15,6.0,6.4})
            {
                while(flight.Age+.001<at&&flight.HeightLeft>0)flight.Step(Math.Min(.016,at-flight.Age),1);
                if(flight.HeightLeft<=0)
                {
                    if(mood!=Mood.Land){retiringLeaf=true;Change(Mood.Land,770);}
                    entered=DateTime.UtcNow.AddMilliseconds(n<10?-52:n==10?-165:-435);
                }
                RenderFrame();
                root.Measure(new Size(252,252));root.Arrange(new Rect(0,0,252,252));root.UpdateLayout();
                var image=new RenderTargetBitmap(252,252,96,96,PixelFormats.Pbgra32);
                image.Render(root);image.Freeze();
                stage.DrawImage(image,new Rect(9+270*(n%4),9+270*(n/4),252,252));n++;
            }
        }
        var bitmap=new RenderTargetBitmap(1080,810,96,96,PixelFormats.Pbgra32);bitmap.Render(visual);
        MotionChecks.Save(bitmap,"queda.jpg");
        if(Environment.GetEnvironmentVariable("EDUARDA_CAPTURE")=="1")CaptureChibi();
    }

    // Capture a short, repeatable sample of the actual window for visual
    // regression checks. Only runs on a test build with the flag enabled.
    private void CaptureChibi()
    {
        var gif=new GifBitmapEncoder();
        void Record(Mood scene,int length,int[] look)
        {
            closet.Set(look,false);shownFrame=-1;
            if(scene==Mood.Fall)flight.Begin(450,1);
            Change(scene,6000);
            for(int n=0;n<length;n++)
            {
                double t=n*.08;
                if(scene==Mood.Fall)flight.Step(.08,1);
                entered=DateTime.UtcNow.AddSeconds(-t);
                until=entered.AddSeconds(5.8);
                RenderFrame();
                root.Measure(new Size(252,252));root.Arrange(new Rect(0,0,252,252));root.UpdateLayout();
                var snap=new RenderTargetBitmap(252,252,96,96,PixelFormats.Pbgra32);
                var bg=new DrawingVisual();
                using(var dc=bg.RenderOpen())dc.DrawRectangle(Px.Ink("f5eafb"),null,new Rect(0,0,252,252));
                snap.Render(bg);snap.Render(root);
                // Don't dither the solid backdrop or the fine lines between the eyes.
                var palette=new BitmapPalette(snap,256);
                var bgra=new byte[252*252*4];snap.CopyPixels(bgra,252*4,0);
                var indices=new byte[252*252];
                var nearest=new int[32768];var colors=palette.Colors.ToArray();
                for(int k=0;k<indices.Length;k++)
                {
                    int b=bgra[4*k],g=bgra[4*k+1],r=bgra[4*k+2];
                    int bucket=(r>>3)*1024+(g>>3)*32+(b>>3);
                    if(nearest[bucket]==0)
                    {
                        int best=int.MaxValue;
                        for(int m=0;m<colors.Length;m++)
                        {
                            int dr=colors[m].R-r,dg=colors[m].G-g,db=colors[m].B-b;
                            int distance=dr*dr+2*dg*dg+db*db;
                            if(distance<best){best=distance;nearest[bucket]=m+1;if(best==0)break;}
                        }
                    }
                    indices[k]=(byte)(nearest[bucket]-1);
                }
                var frame=BitmapSource.Create(252,252,96,96,PixelFormats.Indexed8,palette,indices,252);
                gif.Frames.Add(BitmapFrame.Create(frame));
            }
        }
        Record(Mood.Wave,18,new int[12]);
        var star=(int[])Catalog.Featured[0].Clone();star[8]=0;
        Record(Mood.Walk,16,star);
        Record(Mood.Dance,20,Catalog.Featured[3]);
        Record(Mood.Dog,30,Catalog.Featured[1]);
        Record(Mood.Fall,34,new[]{6,7,6,6,3,2,0,0,0,0,0,0});
        using var stream=new MemoryStream();
        gif.Save(stream);var bytes=stream.ToArray();
        int offset=13+((bytes[10]&128)==0?0:3*(2<<(bytes[10]&7)));
        using(var dest=File.Create("chibi.gif"))
        {
            dest.Write(bytes,0,offset);
            dest.Write(new byte[]{33,255,11});
            dest.Write(System.Text.Encoding.ASCII.GetBytes("NETSCAPE2.0"));
            dest.Write(new byte[]{3,1,0,0,0});
            // WPF may drop frame delays. Write an explicit 80 ms before each full frame.
            while(offset<bytes.Length&&bytes[offset]!=0x3b)
            {
                int start=offset;
                int block=bytes[offset++];
                if(block==0x21)offset++;
                else if(block==0x2c)
                {
                    int packed=bytes[offset+8];
                    offset+=10+((packed&128)!=0?3*(2<<(packed&7)):0);
                }
                else throw new InvalidDataException("GIF block");
                while(bytes[offset]!=0)offset+=1+bytes[offset];
                offset++;
                if(block==0x2c)
                {
                    dest.Write(new byte[]{33,249,4,4,8,0,0,0});
                    dest.Write(bytes,start,offset-start);
                }
            }
            dest.WriteByte(0x3b);
        }
        using var src=File.OpenRead("chibi.gif");
        var decoded=new GifBitmapDecoder(src,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
        if(decoded.Frames.Count!=118)throw new InvalidDataException("GIF frames");
    }

    private ImageSource OutfitSource(int i)=>i<96?frames[i]:i<192?Extras.Frames[i-96]:Glide.Frames[i-192];

    private void Wear(int[] outfit)
    {
        closet.Set(outfit);shownFrame=-1;
        if(!Airborne && !pressed && !angryExit && Now>cooldown)Change(Mood.Wave,1800);
        else RenderFrame();
    }

    private void RemoveGlasses()
    {
        try
        {
            var next=closet.Current.ToArray();next[8]=0;
            Wear(next);armario?.SelectLook(next);
        }
        catch(Exception ex){Error(ex);}
    }
    private void SelectModel(bool articulated,bool refresh=false)
    {
        if(Doll.Articulated==articulated&&!refresh)return;
        Doll.Articulated=articulated;closet.Clear();shownFrame=-1;
        if(armario!=null)
        {
            var draft=armario.Draft;
            armario.Close();OpenCloset();armario?.SelectLook(draft);
        }
        RenderFrame();
    }

    private void OpenCloset()
    {
        if(armario!=null)
        {
            armario.WindowState=WindowState.Normal;armario.Activate();return;
        }
        armario=new Armario(closet.Current,OutfitSource,Wear){Owner=this};
        armario.Closed+=(_,_)=>armario=null;
        armario.Show();
    }

    private void ConnectPhone()
    {
        if (phone == null)
        {
            try { phone = PhoneServer.Start((message, reaction) => Dispatcher.BeginInvoke(new Action(() => ReceiveMessage(message, reaction))),LookRequest); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Conexão pelo celular", MessageBoxButton.OK, MessageBoxImage.Information); return; }
        }

        var dialog = new Window { Title = "Controle pelo celular", Width = 440, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterScreen, Topmost = true, Background = new SolidColorBrush(Color.FromRgb(250, 245, 248)) };
        var panel = new StackPanel { Margin = new Thickness(22) };
        panel.Children.Add(new TextBlock { Text = "Conecte a Eduarda", FontSize = 21, FontWeight = FontWeights.Bold, Margin = new Thickness(0,0,0,12) });
        panel.Children.Add(new TextBlock { Text = "No mesmo Wi-Fi, aponte a câmera para o QR Code. O link libera recados, o provador da mascote e as ações até você desconectar.", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,0,0,12) });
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

    private void ReceiveMessage(string text,string reaction)
    {
        if(Airborne || pressed) {pending=(text,reaction); return;}
        ResetTouch();
        var (next,ms)=reaction switch
        {
            "rescue"=>(Mood.Rescue,7900),"whatsapp"=>(Mood.Reply,4570),
            "noodles"=>(Mood.Noodles,6900),"cry"=>(Mood.Cry,4590),"makeup"=>(Mood.Makeup,5620),
            "boss"=>(Mood.Boss,4470),"scroll"=>(Mood.Scroll,10500),"selfie"=>(Mood.Selfie,5440),
            "stretch"=>(Mood.Stretch,2970),"laugh"=>(Mood.Laugh,2550),"angry"=>(Mood.Grumpy,3200),"kiss"=>(Mood.Kiss,2350),
            "dog"=>(Mood.Dog,7700),"pet"=>(Mood.Pet,5600),"sleep"=>(Mood.Sleep,11300),
            "wave"=>(Mood.Wave,2200),"watch"=>(Mood.Watch,4600),"dance"=>(Mood.Dance,4950),
            "candy"=>(Mood.Candy,4740),"fetch"=>(Mood.Fetch,6760),"doll"=>(Mood.Doll,8040),
            "rope"=>(Mood.Rope,5020),"flex"=>(Mood.Flex,3850),"offer"=>(Mood.Offer,3570),
            "cola"=>(Mood.Cola,3310),"stroke"=>(Mood.Cuddle,2600),_=>(Mood.Smile,2300)
        };
        if(next==Mood.Cuddle){BeginStroke();petUntil=Now+2.5;}
        else Change(next,ms);
        if(!string.IsNullOrWhiteSpace(text))Bubble(text,Math.Clamp(4500+text.Length*70,8000,21500),true);
        else if(!phoneSpeech){balloon.Visibility=Visibility.Hidden;speech.Text="";}
    }
}
