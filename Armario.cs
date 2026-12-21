using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Windows.Input;

namespace EduardaMascote;

internal sealed class Armario : Window
{
    private record Rack(string Name,int Part,int Dye,(int Id,string Label)[] Pieces);
    private record Group(string Name,Rack[] Racks);
    private static readonly Group[] Sections={
        new("Blusas",new Rack[]{
            new("Camisas",0,1,new (int,string)[]{(0,"Básica"),(6,"Gola polo"),(1,"Listrada"),(4,"Xadrez"),(5,"Coração"),(2,"Jaqueta"),(3,"Gola alta")}),
            new("Tomara que caia",0,1,new (int,string)[]{(7,"Faixa lisa"),(8,"Com laço"),(9,"Xadrez punk")}),
            new("Bad girl 2000",0,1,new (int,string)[]{(10,"Estrela pop"),(11,"Borboleta"),(12,"Zebra"),(18,"Asas"),(19,"Cerejinha")})
        }),
        new("Vestidos",new Rack[]{
            new("Vestidos",0,1,new (int,string)[]{(13,"Evasê"),(14,"Plissado"),(15,"Xadrez"),(16,"Sem alça com renda"),(17,"Retrô com cinto")})
        }),
        new("Calças e saias",new Rack[]{
            new("Calças",2,3,new (int,string)[]{(0,"Cargo"),(1,"Esportiva"),(6,"Jeans"),(7,"Rasgada"),(8,"Cargo jeans"),(14,"Punk"),(15,"Corações"),(9,"Faixa lateral"),(5,"Short")}),
            new("Saias",2,3,new (int,string)[]{(2,"Lisa"),(3,"Plissada"),(4,"Xadrez"),(10,"Babados"),(11,"Jeans com botões"),(12,"Com corrente"),(13,"Laço rosa")})
        }),
        new("Meias",new Rack[]{
            new("Meias",10,11,new (int,string)[]{(0,"Sem meia"),(1,"Soquete"),(2,"Cano alto"),(3,"Listrada"),(4,"Arrastão"),(5,"Rendada")})
        }),
        new("Calçados",new Rack[]{
            new("Tênis",4,5,new (int,string)[]{(0,"Clássico"),(1,"Retrô"),(3,"Cano alto"),(4,"Biqueira clara"),(5,"Skate"),(2,"Coturno")}),
            new("Saltos",4,5,new (int,string)[]{(6,"Scarpin"),(7,"Com tira"),(8,"Dourado")}),
            new("Sapatilhas",4,5,new (int,string)[]{(9,"Bailarina"),(10,"Laço dourado"),(11,"Boneca")})
        }),
        new("Acessórios",new Rack[]{
            new("Chapéus",6,7,new (int,string)[]{(0,"Sem chapéu"),(1,"Boné"),(2,"Gorro"),(3,"Chapéu"),(4,"Orelhinhas"),(5,"Laço"),(6,"Fone"),(7,"Coroa")}),
            new("Óculos",8,-1,new (int,string)[]{(0,"Sem óculos"),(1,"Redondos"),(2,"Dourados"),(3,"Rosa"),(4,"Escuros"),(5,"Lilás")}),
            new("Detalhes",9,7,new (int,string)[]{(0,"Sem detalhe"),(1,"Presilha"),(3,"Coração"),(4,"Brinco"),(5,"Flor")})
        }),
        new("Y2K",new Rack[]{
            new("Blusas",0,1,new (int,string)[]{(10,"Estrela pop"),(11,"Borboleta"),(6,"Polo azul"),(1,"Coração")}),
            new("Parte de baixo",2,3,new (int,string)[]{(3,"Plissada"),(8,"Cargo índigo"),(6,"Jeans estrela"),(4,"Saia xadrez")}),
            new("Calçados",4,5,new (int,string)[]{(5,"Tênis preto"),(2,"Coturno"),(3,"Tênis rosa"),(11,"Sapatilha")})
        })
    };
    private static readonly string[] Shades={"Preto","Creme","Rosa","Framboesa","Roxo","Lavanda","Azul","Céu","Verde","Menta","Amarelo","Laranja","Caramelo","Cinza","Vermelho","Marinho"};
    private static readonly (int Frame,string Name)[] Views={
        (0,"De pé"),(7,"Andando"),(37,"Sentada"),(77,"Dançando"),(47,"Chanel"),(183,"Acenando"),(201,"Na folhinha")
    };
    private static readonly string FileName=Path.Combine(Album.Home,"looks-pc.json");
    private static readonly ControlTemplate ButtonSkin=(ControlTemplate)XamlReader.Parse("""
        <ControlTemplate xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" TargetType="Button">
          <Border Name="shell" CornerRadius="9" Background="{TemplateBinding Background}"
              Padding="{TemplateBinding Padding}" BorderBrush="{TemplateBinding BorderBrush}"
              BorderThickness="{TemplateBinding BorderThickness}">
            <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True"><Setter TargetName="shell" Property="BorderBrush" Value="#B43B6B"/></Trigger>
            <Trigger Property="IsKeyboardFocused" Value="True"><Setter TargetName="shell" Property="BorderBrush" Value="#9A3156"/></Trigger>
            <Trigger Property="IsPressed" Value="True"><Setter TargetName="shell" Property="Opacity" Value="0.72"/></Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
        """);
    private static Brush Ink(string hex)=>Px.Ink(hex);
    private readonly Func<int,ImageSource> source;
    private readonly Action<int[]> apply;
    private readonly Wardrobe preview=new();
    private readonly Image display=new(){Width=250,Height=251,Stretch=Stretch.Uniform};
    private readonly Button glasses;
    private int lastPair=1;
    private bool enlarge,compare;
    private readonly Button zoomButton,compareButton;
    private readonly TextBlock poseLabel=Label("",13);
    private readonly TextBlock state=Label("",12);
    private readonly StackPanel editor=new();
    private readonly UniformGrid favorites=new(){Columns=3,Rows=2};
    private int[] look;
    internal int[] Draft => (int[])look.Clone();
    private int[][] saved=Array.Empty<int[]>();
    private int section,sub,pose;
    private bool Dress=>look[0] is >=13 and <=17;
    private static TextBlock Label(string text,double size=14,bool bold=false)
        =>new(){Text=text,FontSize=size,Foreground=Ink("382337"),VerticalAlignment=VerticalAlignment.Center,
            TextWrapping=TextWrapping.Wrap,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal};
    private static Button Key(object content,Action click,bool selected=false)
    {
        var b=new Button{Content=content,Cursor=Cursors.Hand,Template=ButtonSkin,MinHeight=34,
            Margin=new Thickness(3),FontSize=13,FontWeight=FontWeights.SemiBold,Padding=new Thickness(10,6,10,6),
            Foreground=Ink(selected?"88214c":"442840"),Background=Ink(selected?"ffdeeb":"fffdfc"),
            BorderThickness=new Thickness(1),BorderBrush=Ink(selected?"ae3868":"e7d8de")};
        b.Click+=(_,_)=>click();return b;
    }
    private static void TitleRow(Panel pane,string title)
    {
        var t=Label(title,14,true);t.Margin=new Thickness(4,12,4,6);pane.Children.Add(t);
    }
    internal Armario(int[] current,Func<int,ImageSource> get,Action<int[]> commit,bool loadSaved=true)
    {
        Title="Armário da Eduarda  •  3.6";WindowStartupLocation=WindowStartupLocation.CenterScreen;
        Background=Ink("fff9f6");FontFamily=new FontFamily("Segoe UI");UseLayoutRounding=true;
        Width=Math.Min(808,SystemParameters.WorkArea.Width); Height=Math.Min(699,SystemParameters.WorkArea.Height);
        ResizeMode=ResizeMode.CanMinimize;Topmost=true;
        source=get;apply=commit;look=Wardrobe.Normalize(current);
        if(loadSaved)try
        {
            var records=JsonSerializer.Deserialize<int[][]>(File.ReadAllText(FileName));
            if(records!=null)saved=records.Where(Wardrobe.Valid).Take(6).Select(Wardrobe.Normalize).ToArray();
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){}
        var canvas=new Grid{Margin=new Thickness(20,16,20,18)};
        canvas.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(252)});
        canvas.ColumnDefinitions.Add(new ColumnDefinition());
        var left=new StackPanel();
        var header=Label("Armário da Eduarda",23,true);header.Margin=new Thickness(2,0,0,13);
        left.Children.Add(header);
        var stage=new StackPanel();
        RenderOptions.SetBitmapScalingMode(display,BitmapScalingMode.HighQuality);
        stage.Children.Add(display);
        var turns=new DockPanel{Margin=new Thickness(8,2,8,9)};
        var prev=Key("‹",()=>Move(-1));var next=Key("›",()=>Move(1));
        prev.ToolTip="Pose anterior";next.ToolTip="Próxima pose";
        prev.FontSize=next.FontSize=17;prev.Padding=next.Padding=new Thickness(12,2,12,3);
        DockPanel.SetDock(prev,Dock.Left);DockPanel.SetDock(next,Dock.Right);
        turns.Children.Add(prev);turns.Children.Add(next);poseLabel.TextAlignment=TextAlignment.Center;
        turns.Children.Add(poseLabel);stage.Children.Add(turns);
        left.Children.Add(new Border{Background=Ink("f2e6fa"),CornerRadius=new CornerRadius(18),Child=stage});
        glasses=Key("Tirar óculos",()=>
        {
            if(look[8]!=0){lastPair=look[8];look[8]=0;}else look[8]=lastPair;
            Refresh();PaintEditor();
        });
        var detail=new UniformGrid{Columns=2};
        zoomButton=Key("Ampliar",()=>ToggleZoom());
        compareButton=Key("Ver original",()=>ToggleCompare());
        foreach(var b in new[]{zoomButton,compareButton}){b.Padding=new Thickness(1,3,1,3);b.FontSize=12;detail.Children.Add(b);}
        left.Children.Add(detail);
        glasses.MinHeight=30;glasses.Padding=new Thickness(3);
        left.Children.Add(glasses);
        TitleRow(left,"Meus looks no PC");
        left.Children.Add(favorites);left.Children.Add(Key("♡  Salvar look",Save));
        canvas.Children.Add(left);
        var side=new DockPanel{Margin=new Thickness(19,1,0,0)};
        Grid.SetColumn(side,1);canvas.Children.Add(side);
        var footer=new StackPanel();DockPanel.SetDock(footer,Dock.Bottom);side.Children.Add(footer);
        state.Margin=new Thickness(5,5,5,4);state.Foreground=Ink("8e4363");footer.Children.Add(state);
        var buttons=new UniformGrid{Columns=3};
        buttons.Children.Add(Key("Sortear look",Randomize));
        buttons.Children.Add(Key("Salvar PNG",ExportPng));
        buttons.Children.Add(Key("Roupa original",()=>SelectLook(new int[12])));
        footer.Children.Add(buttons);
        var wear=Key("Vestir a Eduarda",Commit);wear.MinHeight=43;wear.FontSize=15;
        wear.Background=Ink("472942");wear.Foreground=Brushes.White;wear.IsDefault=true;
        footer.Children.Add(wear);
        var collection=new StackPanel();
        var label=Label("Coleção Y2K   ·   Looks prontos",14,true);label.Margin=new Thickness(4,4,4,4);collection.Children.Add(label);
        var picks=new UniformGrid{Columns=4,Margin=new Thickness(0,2,0,9)};
        var titles=Modular.Names;
        for(int k=0;k<4;k++)
        {
            var style=Catalog.Featured[k];var model=new Wardrobe();model.Set(style,false);
            var outfit=new StackPanel();
            outfit.Children.Add(new Image{Source=model.Frame(source(0),0),Height=73,Width=84});
            outfit.Children.Add(new TextBlock{Text=titles[k],TextAlignment=TextAlignment.Center,FontSize=12});
            var pick=Key(outfit,()=>{var snap=style.ToArray();snap[8]=look[8];SelectLook(snap);});pick.Padding=new Thickness(0,0,0,4);
            pick.Background=Ink(k%2==0?"ffeaf0":"f1eafa");picks.Children.Add(pick);
        }
        collection.Children.Add(picks);DockPanel.SetDock(collection,Dock.Top);
        side.Children.Add(collection);
        side.Children.Add(new ScrollViewer{Content=editor,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        Content=new Viewbox{Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,
            Child=new Border{Width=780,Height=640,Background=Background,Child=canvas}};
        PreviewKeyDown+=(_,e)=>{if(e.Key==System.Windows.Input.Key.Escape)Close();};
        DrawSaved();SelectLook(look);
    }
    private void ToggleZoom()
    {
        enlarge=!enlarge;zoomButton.Content=enlarge?"Corpo inteiro":"Ampliar";DrawPose();
    }
    private void ToggleCompare()
    {
        compare=!compare;compareButton.Content=compare?"Ver look":"Ver original";DrawPose();
    }
    private void ExportPng()
    {
        int n=Views[pose].Frame;
        var box=new Microsoft.Win32.SaveFileDialog{FileName="Eduarda-"+n+".png",Filter="Imagem PNG|*.png",OverwritePrompt=true};
        if(box.ShowDialog(this)!=true)return;
        try{
            var png=Wardrobe.Preview(source(n),compare?new int[12]:look,n);
            File.WriteAllBytes(box.FileName,png);state.Text="PNG salvo com fundo transparente.";
        }
        catch(Exception e){state.Text=e.Message;}
    }
    private void Move(int step){pose=(pose+step+Views.Length)%Views.Length;DrawPose();}
    private void DrawPose()
    {
        var (n,title)=Views[pose];poseLabel.Text=title;
        if(Doll.BuiltIn(source(n),n))
        {
            var active=compare?new int[12]:look;
            int skip=active[6]==0?26:0;
            var sprite=Doll.Render(n,active,2);
            if(enlarge)display.Source=new CroppedBitmap(sprite,new Int32Rect(112,196,250,248));
            else if(n==201)display.Source=Effects.WithLeaf(sprite,2);
            else display.Source=new CroppedBitmap(sprite,new Int32Rect(38,skip*2,404,444-skip*2));
            return;
        }
        var img=compare?source(n):preview.Frame(source(n),n);
        if(img is BitmapSource b && b.PixelWidth==240)
        {
            int extra=b.PixelHeight==222 && look[6]==0?22:0;
            display.Source=new CroppedBitmap(b,new Int32Rect(21,extra,198,b.PixelHeight-extra));
        }
        else display.Source=img;
    }
    private void DrawSaved()
    {
        favorites.Children.Clear();
        for(int i=0;i<6;i++)
        {
            if(i>=saved.Length)
            {
                var empty=Label("♡",17);empty.HorizontalAlignment=HorizontalAlignment.Center;empty.Foreground=Ink("c7a8b7");
                favorites.Children.Add(new Border{Child=empty,CornerRadius=new CornerRadius(10),Margin=new Thickness(3),
                    Background=Ink("f6ebef"),Height=54});continue;
            }
            var v=saved[i];var still=new Wardrobe();still.Set(v,false);
            var pic=new Image{Source=still.Frame(source(0),0),Height=52};
            var card=Key(pic,()=>SelectLook(v));card.Padding=new Thickness(0);card.ToolTip="Look "+(i+1);
            favorites.Children.Add(card);
        }
    }
    private void Save()
    {
        var next=new[]{look.ToArray()}.Concat(saved.Where(a=>!a.SequenceEqual(look))).Take(6).ToArray();
        try
        {
            Directory.CreateDirectory(Album.Home);
            File.WriteAllText(FileName,JsonSerializer.Serialize(next));
            saved=next;DrawSaved();state.Text="Salvo nos favoritos deste PC.";
        }
        catch(Exception ex){state.Text=ex.Message;}
    }
    private void Commit()
    {
        try{apply(look.ToArray());state.Text="A Eduarda já está com este look.";}
        catch(Exception ex){state.Text=ex.Message;}
    }
    private void Randomize()
    {
        var next=Wardrobe.Limits.Select(n=>Random.Shared.Next(n)).ToArray();
        if(Random.Shared.Next(3)>0)next[8]=0;
        if(Random.Shared.Next(2)==0)next[6]=0;
        SelectLook(next);
    }
    internal void SelectLook(int[] values)
    {
        look=Wardrobe.Normalize(values);OpenSection(Dress?1:6);Refresh();
    }
    private void OpenSection(int index)
    {
        section=index;sub=Math.Max(0,Array.FindIndex(Sections[index].Racks,r=>r.Pieces.Any(t=>t.Id==look[r.Part])));
        PaintEditor();
    }
    private void Refresh()
    {
        compare=false;compareButton.Content="Ver original";
        state.Text="Confira a prévia e clique em Vestir a Eduarda.";
        glasses.Content=look[8]==0?"Colocar óculos":"Tirar óculos";
        preview.Set(look,false);DrawPose();
    }
    private void Choose(Rack rack,int id)
    {
        if(rack.Part==2&&Dress){look[0]=0;look[1]=0;}
        if(rack.Dye>=0&&rack.Part!=9&&look[rack.Part]!=id)look[rack.Dye]=Catalog.Default(rack.Part,id);
        look[rack.Part]=id;Refresh();PaintEditor();
    }
    private void PaintEditor()
    {
        editor.Children.Clear();var nav=new UniformGrid{Columns=4};
        foreach(int i in new[]{6,0,2,4,1,3,5})
        {
            int idx=i;var b=Key(Sections[i].Name,()=>OpenSection(idx),idx==section);
            b.Padding=new Thickness(2,8,2,8);
            if(idx==section){b.Background=Ink("472942");b.Foreground=Brushes.White;}
            nav.Children.Add(b);
        }
        var mix=Key("Misturar Y2K",()=>SelectLook(Modular.Mix(look)));mix.Padding=new Thickness(1,5,1,5);mix.Foreground=Ink("a32053");
        nav.Children.Add(mix);editor.Children.Add(nav);
        var racks=Sections[section].Racks;var rack=racks[sub];
        if(racks.Length>1)
        {
            var lines=new WrapPanel{Margin=new Thickness(0,9,0,0)};
            for(int j=0;j<racks.Length;j++)
            {
                int index=j;var b=Key(racks[j].Name,()=>{sub=index;PaintEditor();},index==sub);
                b.Padding=new Thickness(7,5,7,5);lines.Children.Add(b);
            }
            editor.Children.Add(lines);
        }
        bool covered=rack.Part==2&&Dress;
        TitleRow(editor,covered?"Escolha uma peça para tirar o vestido":rack.Name);
        var items=new UniformGrid{Columns=rack.Pieces.Length<=5?Math.Max(1,rack.Pieces.Length):rack.Pieces.Length<=8?4:5};editor.Children.Add(items);
        foreach(var (id,name) in rack.Pieces)
        {
            bool selected=!covered&&look[rack.Part]==id;
            var tile=Catalog.Thumb(rack.Part,id);
            var box=new StackPanel();
            if(tile!=null)
            {
                if(selected&&rack.Dye>=0)tile=Catalog.Get(rack.Part,id,look[rack.Dye]);
                var pic=new Image{Source=tile.Art,Width=40*Math.Min(tile.Ratio,1),Height=40*Math.Min(1,1/tile.Ratio)};
                box.Children.Add(new Border{Height=40,Child=pic});
            }
            var caption=new TextBlock{Text=name,FontSize=11.6,TextWrapping=TextWrapping.Wrap,TextAlignment=TextAlignment.Center};
            box.Children.Add(caption);
            var button=Key(box,()=>Choose(rack,id),selected);
            button.ToolTip=name;button.Padding=new Thickness(1,3,1,3);
            items.Children.Add(button);
        }
        if(covered||rack.Dye<0 || !rack.Pieces.Any(v=>v.Id==look[rack.Part]) ||
           (look[rack.Part]==0 && rack.Part is 6 or 9 or 10) || (rack.Part==9&&look[9]!=1))return;
        TitleRow(editor,"Cor  ·  "+Shades[look[rack.Dye]]);
        var colors=new UniformGrid{Columns=8};editor.Children.Add(colors);
        for(int k=0;k<Shades.Length;k++)
        {
            int idx=k;bool active=look[rack.Dye]==idx;
            var b=Key(active?"✓":"",()=>{look[rack.Dye]=idx;Refresh();PaintEditor();});
            b.Padding=new Thickness(0);b.ToolTip=Shades[k];b.Background=Ink(Wardrobe.Swatch[k]);
            b.Foreground=k is 1 or 2 or 5 or 7 or 9 or 10 or 13?Ink("322438"):Brushes.White;
            b.BorderBrush=active?Ink("a22f63"):Ink("ddccd6");
            b.BorderThickness=new Thickness(active?2:1);
            colors.Children.Add(b);
        }
    }
    internal void Verify()
    {
        for(int i=0;i<Sections.Length;i++)
        {
            OpenSection(i);
            for(int j=0;j<Sections[i].Racks.Length;j++)
            {
                sub=j;var r=Sections[i].Racks[j];
                foreach(var piece in r.Pieces){Choose(r,piece.Id);if(!Wardrobe.Valid(look))throw new Exception(r.Name);}
            }
        }
        foreach(var item in Catalog.Featured)SelectLook(item);
        SelectLook(Catalog.Featured[0]);
        for(int i=0;i<Views.Length;i++)Move(1);
        ToggleCompare();ToggleZoom();Move(-1);ToggleZoom();Move(1);ToggleCompare();Commit();
    }
}
