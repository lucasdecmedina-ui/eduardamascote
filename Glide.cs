using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace EduardaMascote;

internal static class Glide
{
    internal const string Name="Pouso.png";
    internal static readonly BitmapSource[] Frames=new BitmapSource[24];
    private static readonly (Point Left,Point Right)[] Grips={
        (new Point(76,124),new Point(163,119)),
        (new Point(72,111),new Point(165,105)),
        (new Point(71,95),new Point(168,95)),
        (new Point(70,89),new Point(158,87)),
        (new Point(76,85),new Point(160,84)),
        (new Point(79,83),new Point(157,83)),
        (new Point(86,85),new Point(161,85)),
        (new Point(86,86),new Point(160,86)),
        (new Point(82,86),new Point(156,86)),
        (new Point(82,87),new Point(155,88)),
        (new Point(84,91),new Point(155,89)),
        (new Point(86,90),new Point(159,90)),
        (new Point(86,91),new Point(157,91)),
        (new Point(86,88),new Point(158,88)),
        (new Point(85,89),new Point(157,89)),
        (new Point(87,89),new Point(159,86)),
        (new Point(83,88),new Point(157,85)),
        (new Point(85,90),new Point(158,86)),
        (new Point(86,92),new Point(161,87)),
        (new Point(88,91),new Point(160,91)),
        (new Point(90,99),new Point(161,99)),
        (new Point(85,116),new Point(158,114)),
        (new Point(81,139),new Point(154,139)),
        (new Point(98,147),new Point(145,146)),
    };

    internal static (Point Left,Point Right) Grip(int index)=>Grips[Math.Clamp(index-192,0,23)];
    internal static void Load()
    {
        using var data=typeof(Glide).Assembly.GetManifestResourceStream(Name)??throw new InvalidDataException(Name);
        var png=Atlas.Read(data);
        if(png.PixelWidth!=1536 || png.PixelHeight!=1024)throw new InvalidDataException(Name);
        for(int i=0;i<24;i++)
        {
            var m=Poses.Map[192+i];
            var crop=new CroppedBitmap(png,new Int32Rect(m.X,m.Y,m.W,m.H));
            var v=new DrawingVisual();RenderOptions.SetBitmapScalingMode(v,BitmapScalingMode.HighQuality);
            using(var dc=v.RenderOpen())dc.DrawImage(crop,new Rect(m.Left,m.Top,256*.76,256*.76));
            var result=new RenderTargetBitmap(240,190,96,96,PixelFormats.Pbgra32);
            result.Render(v);result.Freeze();Frames[i]=result;
        }
    }

    // Convert artist's grip coordinates through the same pivot, angle and scale
    // as the sprite. A hat adds 32 px above it but does not move its hands.
    internal static (Point Left,Point Right) Hands(int frame,double x,double y,double roll,double sx,double sy,bool dressed,bool landing)
    {
        var (l,r)=Grips[Math.Clamp(frame-192,0,23)];
        double a=roll*Math.PI/180,c=Math.Cos(a),s=Math.Sin(a);
        double margin=dressed?31.5:0;
        double pivot=65-margin+(187+margin)*(landing ? .97 : .22);
        Point Place(Point p)
        {
            double u=(p.X-120)*(187.0/190)*sx,v=(65+p.Y*(187.0/190)-pivot)*sy;
            return new Point(126+x+c*u-s*v,pivot+y+s*u+c*v);
        }
        return (Place(l),Place(r));
    }
}

internal sealed class Flight
{
    public double HeightLeft,Speed,Age,Sway,Opening;
    public bool Leaf;
    private double horizontal,drift,sign,leftRoom,rightRoom;
    private static double Ease(double t){t=Math.Clamp(t,0,1);return t*t*(3-2*t);}
    internal double Flare=>Leaf ? 1-Ease(HeightLeft/(unit*51)):0;
    private double unit=1;
    internal double Tilt=>Opening*(1-.65*Flare)*(-sign*7.6*Math.Cos(2.32*Age+.23)+2.6*Math.Sin(Age*4.7));
    internal double Swing=>Opening*(1-.8*Flare)*(sign*8.2*Math.Sin(2.32*Age-.45)+1.8*Math.Sin(4.7*Age+.23));
    internal double Float=>Opening*(1-Flare)*(2.3*Math.Sin(Age*4.8)+1.15*Math.Sin(Age*7.2));
    internal double Flex=>Opening*Math.Sin(5.7*Age)+1.8*Math.Exp(-7*Math.Max(0,Age-.46))*Math.Sin(14*Math.Max(0,Age-.46));
    internal int Frame
    {
        get
        {
            if(!Leaf)return Age<.13?192:193;
            if(Flare>.82)return 211;
            if(Flare>.41)return 210;
            if(Age<.55)return 192+Math.Min(5,(int)(Age/.092));
            double t=(Age-.55)%3.04;
            // Suspend the blink briefly and ease at the ends of the leg swing.
            int[] cycle=Cycle;return 192+cycle[(int)(t*cycle.Length/3.04)%cycle.Length];
        }
    }
    private static readonly int[] Cycle={6,6,7,8,8,9,10,11,12,13,13,14,15,16,16,17,17,14,13,13,14,15,16,17,14,13,7,6};
    public void Begin(double height,double scale,double release=0,double left=500,double right=500)
    {
        unit=scale;HeightLeft=Math.Max(0,height);Leaf=height>=86*scale;
        Age=Speed=Sway=Opening=drift=0;
        leftRoom=Math.Max(0,left);rightRoom=Math.Max(0,right);
        sign=left<54*scale?1:right<54*scale?-1:release<0?-1:1;
        horizontal=Leaf?Math.Clamp(release,-190*scale,190*scale):0;
    }
    public bool Step(double delta,double scale)
    {
        // Use bounded steps for equivalent movement at 30, 60 and 144 Hz.
        while(delta>1e-8 && HeightLeft>0)
        {
            double dt=Math.Min(delta,1.0/144);delta-=dt;
            Age+=dt;
            Opening=Leaf?Ease((Age-.055)/.41):0;
            double terminal=(92 + 10*Math.Sin(Age*3.3)+5*Math.Cos(Age*5.1))*(1-.52*Flare);
            double gravity=1110*scale;
            double accel=gravity*(1-Opening) + Opening*(terminal*scale-Speed)*9;
            Speed=Math.Max(0,Speed+dt*accel);
            HeightLeft=Math.Max(0,HeightLeft-Speed*dt);
            drift+=horizontal*dt;horizontal*=Math.Exp(-4.5*dt);
            double aim=drift+sign*Opening*scale*(33*Math.Sin(2.32*Age-.67)+5*Math.Sin(4.7*Age-.45));
            double room=aim<0?leftRoom:rightRoom;
            aim=room<.01?0:room*Math.Tanh(aim/room);
            Sway+=(aim-Sway)*(1-Math.Exp(-9*dt))*(1-Flare);
        }
        return HeightLeft<=0;
    }
}
