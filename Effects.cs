using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace EduardaMascote;

// The hand, leaf, ball and particles are layered separately so they can move at
// a different speed from the drawn poses. All coordinates refer to a 252-DIP stage.
internal sealed class Effects : FrameworkElement
{
    private static readonly Brush Cord = Ink("#694736");
    private static readonly Brush Skin = Ink("#FFC0AC");
    private static readonly Brush Pink = Ink("#F16C86");
    private static readonly Brush Shimmer = Ink("#FFF1BB");
    private static SolidColorBrush Ink(string color)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        b.Freeze(); return b;
    }

    private static BitmapSource Paint(int w,int h,params (string Color,string Path)[] layers)
    {
        var visual = new DrawingVisual();
        RenderOptions.SetEdgeMode(visual, EdgeMode.Aliased);
        using(var dc=visual.RenderOpen())
            foreach(var layer in layers)
                dc.DrawGeometry(Ink(layer.Color),null,Geometry.Parse(layer.Path));
        var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        bmp.Render(visual); bmp.Freeze(); return bmp;
    }

    private static readonly BitmapSource Leaf=Paint(82,31,
        ("#193D34","M0,21 Q12,21 20,11 Q40,-6 66,9 L81,18 L74,21 L70,20 L67,24 L57,23 L52,26 L45,25 L41,28 L34,25 L28,27 L24,24 L17,25 L13,22 L5,23 Z"),
        ("#448948","M6,21 Q12,20 21,12 Q42,-4 65,10 L78,18 L73,19 L69,18 L66,22 L56,21 L52,24 L44,23 L41,26 L34,23 L28,25 L24,22 L17,23 L13,20 Z"),
        ("#83C858","M11,20 Q31,-1 52,6 Q66,8 78,18 Q49,8 11,20 Z"),
        ("#BEE673","M14,19 Q29,3 48,6 L33,10 L26,14 Z M46,7 L56,7 L65,12 Z"),
        ("#61B44C","M18,19 L33,15 L24,21 Z M28,22 L42,13 L39,24 Z M46,14 L60,15 L62,21 L54,19 L47,21 Z"),
        ("#286643","M5,21 Q34,7 72,16 Q41,10 5,23 Z M19,17 L35,18 L29,16 Z M38,14 L31,21 L42,13 Z M49,13 L56,21 L52,13 Z M59,14 L67,19 L62,13 Z"),
        ("#E1F991","M6,21 Q35,8 72,16 Q37,10 6,22 Z M23,15 L30,8 L26,15 Z M38,13 L44,6 L41,13 Z M54,13 L51,8 L57,13 Z"),
        ("#FCFFDD","M33,9 h3 v2 h-3 Z M59,10 h2 v2 h-2 Z"));
    private static readonly BitmapSource Hand=Paint(44,28,
        ("#47283E","M0,14 L2,11 L11,6 L18,4 L26,4 L34,7 L37,4 L42,6 L44,16 L41,22 L35,22 L31,19 L21,21 L13,25 L10,25 L8,22 L5,22 L4,20 L2,20 L0,18 Z"),
        ("#F1C3BA","M2,14 L12,8 L19,6 L26,6 L35,9 L35,17 L21,19 L13,23 L10,23 L10,20 L6,20 L5,18 L2,18 Z"),
        ("#FFF4E9","M2,14 L12,8 L19,6 L26,6 L34,9 L33,14 L21,14 L13,17 L10,20 L7,18 L4,17 L2,17 Z"),
        ("#995965","M4,19 L14,12 L17,12 L7,19 Z M9,21 L18,15 L20,15 L11,22 Z M16,22 L23,14 L24,16 L19,21 Z"),
        ("#FFFFFF","M11,10 L20,6 L26,6 L30,8 L20,8 L11,12 Z"),
        ("#B24A75","M34,8 L37,6 L40,7 L42,16 L40,20 L35,20 L32,16 Z"),
        ("#FC90AF","M35,9 L37,6 L40,7 L41,14 L34,15 Z"),
        ("#FFE2EA","M36,9 h4 v2 h-4 Z"));
    private static readonly BitmapSource Heart=Paint(13,12,
        ("#872348","M0,2 L2,0 H5 L6.5,2 L8,0 H11 L13,2 V6 L7,12 H6 L0,6 Z"),
        ("#FF5686","M1,3 L3,1 H5 L6.5,3 L8,1 H10 L12,3 V6 L6.5,11 L1,6 Z"),
        ("#FFA7BD","M1,3 L3,1 H5 L5,3 L2,6 Z M7,9 L11,5 L11,6 L7,10 Z"),
        ("#FFFFFF","M2,3 h2 v2 h-2 Z"));
    private static readonly BitmapSource Ball=Paint(12,12,
        ("#5F2033","M3,0 H9 L12,3 V9 L9,12 H3 L0,9 V3 Z"),
        ("#C63339","M3,1 H9 L11,3 V9 L9,11 H3 L1,9 V3 Z"),
        ("#FF594B","M3,1 H8 L10,3 V7 L7,9 H3 L1,7 V3 Z"),
        ("#FFF0AE","M3,2 h3 v2 h-3 Z"));
    private readonly List<(double X,double Y,double Born,double V,double Size)> hearts=new();
    internal double Time, Elapsed, Opening, Tilt, Stroke, Blush;
    internal double CanopyFlex,CanopyOffset,CanopyBob,Release;
    internal Point LeftHand,RightHand;
    internal readonly FrameworkElement Canopy;
    private sealed class BackgroundLayer : FrameworkElement
    {
        private readonly Effects owner;
        public BackgroundLayer(Effects fx)
        {
            owner=fx;IsHitTestVisible=false;
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.NearestNeighbor);
        }
        protected override void OnRender(DrawingContext dc)=>owner.DrawLeaf(dc,ActualWidth/252);
    }
    internal bool Petting;
    internal bool Dizzy;
    internal Mood Action;
    internal double Throw = -1;
    internal double Pulse;
    public Effects()
    {
        Canopy=new BackgroundLayer(this);
        IsHitTestVisible=false;
        RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.NearestNeighbor);
    }

    internal void Pop(double x,double y,double now,int count=1)
    {
        for(int n=0;n<count;n++)
        {
            if(hearts.Count>=24) hearts.RemoveAt(0);
            hearts.Add((x,y,now+n*.065,Random.Shared.Next(-35,36),Random.Shared.Next(14,24)));
        }
    }

    internal void Advance(double now)
    {
        Time=now;
        if(Opening>0||painted)Canopy.InvalidateVisual();
        for(int i=hearts.Count-1;i>=0;i--) if(now-hearts[i].Born>1.05) hearts.RemoveAt(i);
        if (Dizzy || Action!=Mood.Idle || Opening>0 || Petting || Blush>0 || Throw>=0 || Pulse>0 || hearts.Count>0 || painted)
            InvalidateVisual();
    }

    private bool painted;
    private static readonly Pen Rope = new(Cord,1.9);
    private static readonly Pen Stitch = new(Ink("#F2C786"),.72);
    internal static BitmapSource WithLeaf(BitmapSource body,int zoom)
    {
        var visual=new DrawingVisual();
        using(var d=visual.RenderOpen()){
            var layer=new Effects{Opening=1,LeftHand=new Point(89,149),RightHand=new Point(161,150)};
            layer.DrawLeaf(d,zoom);
            d.DrawImage(body,new Rect(6*zoom,30*zoom,240*zoom,222*zoom));
        }
        var still=new RenderTargetBitmap(252*zoom,252*zoom,96,96,PixelFormats.Pbgra32);
        still.Render(visual);still.Freeze();return still;
    }
    private void DrawLeaf(DrawingContext dc,double k)
    {
        if(k<=0 || Opening<=.001)return;
        double open=Math.Clamp(Opening,0,1),detach=Math.Clamp(Release,0,1);
        double lift=Math.Sin(detach*Math.PI);
        double x=126+CanopyOffset+32*detach;
        double y=65-29*open+CanopyBob+32*detach*detach-13*lift;
        double half=104*open*(1+.014*CanopyFlex)*(1-.54*detach);
        double height=(73+CanopyFlex*3.4)*(.28+.72*open)*(1-.45*detach);
        double angle=Tilt+detach*29+3.6*lift;
        var spin=new RotateTransform(angle,x,y);
        dc.PushTransform(new ScaleTransform(k,k));
        dc.PushOpacity(Math.Clamp(open*2,0,1)*(1-detach*detach));
        void StringTo(int side,Point hand)
        {
            var from=spin.Transform(new Point(x+side*half*.78,y+height*.125));
            double pull=1-Math.Pow(1-open,3);
            var tip=from+(hand-from)*(pull*(1-Math.Min(1,detach*2.2)));
            double slack=(1-open)*15+10*detach+2.5*Math.Sin(Time*4.5+side);
            var bend=new Point((from.X+tip.X)*.5+side*slack,(from.Y+tip.Y)*.5+Math.Abs(slack)*.45);
            var cord=new StreamGeometry();
            using(var path=cord.Open())
            {
                path.BeginFigure(from,false,false);
                path.QuadraticBezierTo(bend,tip,true,false);
            }
            dc.DrawGeometry(null,Rope,cord);
            dc.DrawGeometry(null,Stitch,cord);
        }
        if(detach<.46){StringTo(-1,LeftHand);StringTo(1,RightHand);}
        dc.PushTransform(spin);
        dc.DrawImage(Leaf,new Rect(x-half,y-height*.5,2*half,height));
        dc.Pop();dc.Pop();dc.Pop();
    }

    protected override void OnRender(DrawingContext dc)
    {
        var k=ActualWidth/252;
        if(k<=0)return;
        dc.PushTransform(new ScaleTransform(k,k));
        painted=Dizzy || Action!=Mood.Idle || Opening>0 || Petting || Blush>0 || Throw>=0 || Pulse>0 || hearts.Count>0;
        Reactions.Draw(dc,Action,Elapsed,Dizzy);
        if(Petting)
        {
            double s=Math.Sin(Stroke), c=Math.Cos(Stroke*2);
            double x=92+s*25,y=39+5*c;
            dc.PushTransform(new RotateTransform(s*8,x+54,y+37));
            dc.DrawImage(Hand,new Rect(x,y,116,74)); dc.Pop();
        }
        if(Blush>0)
        {
            dc.PushOpacity(.55*Math.Clamp(Blush,0,1));
            foreach(int x in new[]{100,155})
            {
                dc.DrawEllipse(Pink,null,new Point(x,151),10,4);
                for(int i=-1;i<=1;i++) dc.DrawRectangle(Skin,null,new Rect(x+i*4-1,149,2,4));
            }
            dc.Pop();
        }
        if(Throw>=0 && Throw<=1)
        {
            double t=Throw;
            double x=144+83*Math.Sin(Math.PI*t*.9);
            double y=t<.68 ? 128+86*t/.68-90*Math.Sin(Math.PI*t/.68) : 214-30*Math.Sin((t-.68)/.32*Math.PI);
            dc.DrawImage(Ball,new Rect(x-10,y-10,20,20));
        }
        foreach(var h in hearts)
        {
            var u=(Time-h.Born)/1.05;
            if(u<0 || u>1) continue;
            double s=h.Size*(.65+.45*Math.Sin(Math.PI*Math.Min(1,u*2.2))+.25*u);
            dc.PushOpacity(Math.Clamp((1-u)*4,0,1));
            dc.DrawImage(Heart,new Rect(Math.Clamp(h.X+h.V*u+5*Math.Sin(7*u)-s/2,2,249-s),
                Math.Max(0,h.Y-95*u-s/2),s,s*.93)); dc.Pop();
        }
        if(Pulse>0)
        {
            dc.PushOpacity(Math.Min(1,Pulse));
            for(int i=0;i<4;i++)
            {
                double x=(i%2==0?37:208)+4*Math.Cos(i+Time*5),y=87+42*(i/2)+7*Math.Sin(i+Time*6);
                double size=4+2*Math.Cos(Time*12+i);
                dc.DrawRectangle(Shimmer,null,new Rect(x-size,y-1,2*size,2));
                dc.DrawRectangle(Shimmer,null,new Rect(x-1,y-size,2,2*size));
            }
            dc.Pop();
        }
        dc.Pop();
    }
}
