using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace EduardaMascote;

// Local coordinates in DIP. The belt is the root and the ankle is the
// shared pivot of the cuff, the sock and the complete shoe silhouette.
internal sealed partial class Doll
{
    public static readonly string[] Sheets={"Eduarda-Y2K.png","Objetos.png"};
    private static BitmapSource head=null!,hairL=null!,hairR=null!,skater=null!;
    private static readonly BitmapSource[] objects=new BitmapSource[16];
    private static BitmapSource Read(int n)
    {
        using var file=typeof(Doll).Assembly.GetManifestResourceStream(Sheets[n])??throw new InvalidDataException(Sheets[n]);
        return Atlas.Read(file);
    }
    internal static void Load()
    {
        BitmapSource art=Read(0),items=Read(1);
        static BitmapSource Crop(BitmapSource src,int l,int t,int w,int h)
        {
            var crop=new CroppedBitmap(src,new Int32Rect(l,t,w,h));crop.Freeze();return crop;
        }
        head=Crop(art,70,0,422,347);
        hairL=Crop(art,78,340,92,345);
        hairR=Crop(art,441,340,47,345);
        skater=Crop(art,194,688,111,99);
        int width=items.PixelWidth;
        var pixels=new byte[width*items.PixelHeight*4];
        new FormatConvertedBitmap(items,PixelFormats.Pbgra32,null,0).CopyPixels(pixels,4*width,0);
        for(int n=0;n<16;n++)
        {
            int x=n%4,y=n/4,l=width,r=0,t=width,b=0;
            for(int j=width*y/4;j<width*(y+1)/4;j++)
            for(int k=width*x/4;k<width*(x+1)/4;k++)
                if(pixels[4*(j*width+k)+3]>145)
                {l=Math.Min(l,k);r=Math.Max(r,k);t=Math.Min(t,j);b=Math.Max(b,j);}
            objects[n]=Crop(items,l,t,r-l+1,b-t+1);
        }
    }
    internal static bool BuiltIn(ImageSource src,int i)
        => i is >=0 and <216 && !(i is >=120 and <132) &&
            ReferenceEquals(src,i<96?Extras.Base[i]:i<192?Extras.Frames[i-96]:Glide.Frames[i-192]);
    private readonly DrawingContext d;
    private readonly int i;
    private readonly int[] v;
    private static readonly Brush Ink=Px.Ink("27151e"),Skin=Px.Ink("ffccaf"),Shade=Px.Ink("df937b"),White=Px.Ink("fff6ea");
    private static Brush C(string s)=>Px.Ink(s);
    private Brush Dye(int slot)=>C(Wardrobe.Swatch[v[slot]]);
    private static Pen P(Brush b,double size)=>new Pen(b,size){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
    private void Line(Brush b,double w,double x,double y,double u,double z)=>d.DrawLine(P(b,w),new Point(x,y),new Point(u,z));
    private void Oval(Brush b,double x,double y,double rx,double ry,double edge=0)=>d.DrawEllipse(b,edge==0?null:P(Ink,edge),new Point(x,y),rx,ry);
    private void Shape(Brush? b,string path,double edge=0,Brush? color=null)=>d.DrawGeometry(b,edge>0?P(color??Ink,edge):null,Geometry.Parse(path));
    private void At(double x,double y)=>d.PushTransform(new TranslateTransform(x,y));
    private void Turn(double angle,double x=0,double y=0)=>d.PushTransform(new RotateTransform(angle,x,y));
    private void Pop(int count=1){while(count-->0)d.Pop();}
    private void Item(int id,double x,double y,double w,double angle=0)
    {
        var src=objects[id];double h=w*src.PixelHeight/src.PixelWidth;
        Turn(angle,x,y);d.DrawImage(src,new Rect(x-w/2,y-h/2,w,h));Pop();
    }
    private void Piece(int slot,double x,double y,double w,double h)
        =>d.DrawImage(Catalog.Get(slot,v[slot],v[slot+1]).Art,new Rect(x,y,w,h));
    private Doll(DrawingContext ctx,int n,int[] look){d=ctx;i=n;v=look;Plan();}
    // The illustrated poses are the default. The articulated 3.4 model is
    // optional and never replaces the source frames or the user's outfit.
    internal static bool Articulated {get;set;}
    internal static BitmapSource Render(int n,int[] look,int zoom=1)
    {
        if(!Articulated)
        {
            var src=n<96 ? Extras.Base[n] : n<192 ? Extras.Frames[n-96] : Glide.Frames[n-192];
            return Wardrobe.Classic(src,n,look,zoom);
        }
        var visual=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);
        using(var dc=visual.RenderOpen())
        {
            dc.PushTransform(new ScaleTransform(zoom,zoom));
            new Doll(dc,n,look).Paint();dc.Pop();
        }
        var bmp=new RenderTargetBitmap(240*zoom,222*zoom,96,96,PixelFormats.Pbgra32);
        bmp.Render(visual);bmp.Freeze();return bmp;
    }
    private double yRoot=119,nod,bob,hair,hem;
    private bool seated,profile;
    private Point left=new(-24,11),right=new(24,11);
    private double lx=-11,rx=11,ly=51,ry=51,la,ra;
    private void Paint()
    {
        At(120,32+yRoot);
        if(i==41){Sleep();Pop();return;}
        BackHair();
        if(i is >=66 and <=71)Rope(false);
        if(i is 42 or 43 or 44 or 64 or 65)Item(0,50,189-yRoot-27,55);
        Legs();
        Torso();
        Head();
        Props();
        if(i is >=66 and <=71)Rope(true);
        Pop();
    }
    private void BackHair()
    {
        // Long straight locks move behind the shoulders. The roots only
        // follow the head, while the tips lag behind the running pose.
        At(0,bob);
        Turn(nod,-1,-34);
        d.PushTransform(new MatrixTransform(1,0,hair/78,1,hair*31/78,0));
        if(seated)d.PushTransform(new ScaleTransform(1,.76,0,-31));
        Shape(C("371e1a"),"M-47,-32 L37,-32 36,31 Q34,48 3,47 L-19,47 Q-46,47 -47,30Z",1.1);
        d.DrawImage(hairL,new Rect(-52.432,-32.016,21.344,80.04));
        d.DrawImage(hairR,new Rect(31.784,-32.016,10.904,80.04));
        Shape(C("4e2a22"),"M-32,-31 Q-26,2 -31,44 L-28,45 Q-24,11 -32,-31");
        Shape(C("482720"),"M31,-31 Q26,9 30,43 L32,42 Q30,8 31,-31");
        Shape(C("2a1615"),"M-24,-31 Q-17,3 -24,46 Q-20,8 -24,-31");
        if(seated)Pop();
        Pop(3);
    }
    private void Sleep()
    {
        yRoot=159;seated=true;
        Turn(-13);
        Shape(C("412320"),"M-52,6 Q-52,-71 25,-49 Q67,-42 57,17 L-40,19Z",1.2);
        At(27,-1);Turn(56);Torso();Pop(2);
        At(20,-22);lx=16;rx=31;ly=ry=24;la=64;ra=81;Legs();Pop();
        At(-20,24);nod=-13;Head();Pop();
        Oval(Skin,-10,8,11,5,1.3);Pop();
        for(int a=0;a<3;a++)
        {
            double x=19+a*11,y=-51-a*10;
            Line(Ink,1.7,x,y,x+6,y);Line(Ink,1.7,x+6,y,x,y+6);Line(Ink,1.7,x,y+6,x+6,y+6);
        }
    }
}
