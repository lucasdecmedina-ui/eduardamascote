using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace EduardaMascote;

internal static class Px
{
    private static readonly Dictionary<string,SolidColorBrush> Colors=new();
    internal static SolidColorBrush Ink(string hex)
    {
        if(!Colors.TryGetValue(hex,out var b))
        {
            b=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+hex));
            b.Freeze(); Colors.Add(hex,b);
        }
        return b;
    }
    internal static void Box(DrawingContext d,string color,double x,double y,double w,double h)
        =>d.DrawRectangle(Ink(color),null,new Rect(Math.Round(x),Math.Round(y),w,h));
    internal static void Disc(DrawingContext d,string color,double x,double y,double r,double? ry=null)
        =>d.DrawEllipse(Ink(color),null,new Point(x,y),r,ry??r);
    internal static void Line(DrawingContext d,string color,double x,double y,double tx,double ty,double width=2)
        =>d.DrawLine(new Pen(Ink(color),width),new Point(x,y),new Point(tx,ty));
    internal static void Path(DrawingContext d,string color,string data)
        =>d.DrawGeometry(Ink(color),null,Geometry.Parse(data));
    internal static void Spark(DrawingContext d,double x,double y,double size,string color)
    {
        Box(d,color,x-1,y-size,3,2*size+1);Box(d,color,x-size,y-1,2*size+1,3);
        Box(d,"fffdea",x-1,y-1,3,3);
    }
}

// Positions in DIPs relative to the mascote's feet, facing the wider side of the desktop.
internal sealed class SideStage : FrameworkElement
{
    private const string Edge="301d2c";
    private double t,scale=1,startX,space;
    private int direction;
    private Mood scene;
    private Window? layer;
    internal static double Ease(double u){ u=Math.Clamp(u,0,1);return u*u*(3-2*u); }
    internal static (double Dog,double Ball,double Y,bool Back) Fetch(double t,double length)
    {
        double shot=Math.Clamp((t-.98)/1.36,0,1);
        double ball=63+(length-63)*(1-Math.Pow(1-shot,1.64));
        double y=shot<.68 ? -91+80*shot/.68-87*Math.Sin(Math.PI*shot/.68)
            : shot<.9 ? -11-32*Math.Sin(Math.PI*(shot-.68)/.22) : -11-7*Math.Sin(Math.PI*(shot-.9)/.10);
        double turn=Ease((t-2.72)/.35);
        double dog=39+(length-39-43)*Ease((t-1.16)/1.52);
        dog+=40*turn;
        bool back=t>=2.91;
        if(t>3.07)dog+=(92-dog)*Ease((t-3.07)/1.35);
        if(t>=2.72)
        {
            ball=dog+43-82*turn;
            y=-11-16*Ease((t-2.72)/.28)+Math.Sin(25*t)*1.5;
        }
        return (dog,ball,y,back);
    }
    public void Open(Window owner,Mood action,double k,int side)
    {
        Close();
        scene=action; t=0; scale=k;direction=side;
        var area=SystemParameters.WorkArea;
        double x=owner.Left+owner.Width/2;
        double left=Math.Max(area.Left,x-(side>0?190:535)*k);
        double right=Math.Min(area.Right,x+(side>0?535:190)*k);
        startX=x-left;
        space=Math.Clamp((side>0?right-x:x-left)/k-60,145,437);
        var w=new Window { AllowsTransparency=true, WindowStyle=WindowStyle.None, ResizeMode=ResizeMode.NoResize,
            ShowInTaskbar=false, ShowActivated=false, Topmost=true, Focusable=false, IsHitTestVisible=false,
            Background=Brushes.Transparent, Owner=owner, WindowStartupLocation=WindowStartupLocation.Manual,
            Left=left, Top=owner.Top+owner.Height-234*k, Width=right-left,Height=234*k,Content=this };
        layer=w;
        w.Show();
    }
    public void Update(double elapsed){ t=elapsed; InvalidateVisual(); }
    public void Close()
    {
        if(layer!=null){layer.Content=null;layer.Close();layer=null;}
    }
    protected override void OnRender(DrawingContext d)
    {
        d.PushTransform(new TranslateTransform(startX,227*scale));
        d.PushTransform(new ScaleTransform(direction*scale,scale));
        Paint(d,scene,t,space);
        d.Pop();d.Pop();
    }
    internal static void Paint(DrawingContext d,Mood mood,double t,double span)
    {
        if(mood==Mood.Fetch)
        {
            var f=Fetch(t,span);
            if(t>.36 && t<4.42)
            {
                d.PushOpacity(Math.Min(Ease((t-.36)/.28),1-Ease((t-4.30)/.12)));
                Dog(d,f.Dog,t,f.Back?-1:1,t>1.16 && (t<2.67 || t>3.07),false);
                d.Pop();
            }
            if(t>=.98 && t<2.91) Ball(d,f.Ball,f.Y);
        }
        else if(mood==Mood.Rescue) Rescue(d,t,span);
    }
    private static void Ball(DrawingContext d,double x,double y)
    {
        Px.Disc(d,"772539",x,y,10);Px.Disc(d,"e8454f",x,y-1,8.5);Px.Disc(d,"ff8b60",x-2,y-3,5);
        Px.Box(d,"ffefbe",x-5,y-6,4,3);
    }
    private static void Dog(DrawingContext d,double x,double t,int side,bool run,bool afraid)
    {
        if(Extras.Frames[24]!=null)
        {
            int i=run?(int)(t*13)%6:(int)(t*3)%2;
            int pose=24+(side<0&&!afraid ? 6 : 0)+i;
            double h=run?3*Math.Abs(Math.Sin(t*13)):0;
            d.PushTransform(new TranslateTransform(x,-h));
            d.PushTransform(new ScaleTransform(side*.69,.69));
            d.DrawImage(Extras.Frames[pose],new Rect(-120,-187,240,190));
            if(afraid){ Px.Disc(d,"92e2fa",30,-82,4,7);Px.Spark(d,19,-97,6,"fef5ad"); }
            d.Pop();d.Pop();return;
        }
        double a=t*(run?23:5),bounce=run ? 3*Math.Abs(Math.Sin(a)):0;
        d.PushTransform(new TranslateTransform(x,-bounce));
        d.PushTransform(new ScaleTransform(side*1.06,1.06));
        // Feathered tail, long low torso, alternating little copper paws.
        d.PushTransform(new RotateTransform((afraid?36:0)+Math.Sin(19*t)*20,-22,-19));
        Px.Path(d,Edge,"M-21,-14 L-34,-18 -44,-29 -43,-39 -39,-43 -33,-41 -36,-35 -32,-29 -25,-28 Z");
        Px.Path(d,"74412d","M-25,-18 L-34,-21 -41,-31 -39,-39 -37,-38 -39,-33 -34,-27 -24,-25 Z");
        Px.Line(d,"b3693c",-36,-26,-27,-22,2);d.Pop();
        for(int i=0;i<4;i++)
        {
            double hip=i<2?-16:14;
            double paw=hip+(run?Math.Sin(a+(i%2)*Math.PI+(i<2?1.4:0))*10:(i%2==0?-4:4));
            double level=run?Math.Max(0,Math.Cos(a+i*Math.PI)*4):0;
            Px.Line(d,Edge,hip,-18,paw,-5-level,10);
            Px.Line(d,i%2==0?"74402a":"b36739",hip,-17,paw,-5-level,6);
            Px.Box(d,Edge,paw-4,-7-level,12,7);Px.Box(d,i%2==0?"985027":"db9052",paw-2,-6-level,9,4);
        }
        Px.Disc(d,Edge,0,-20,29,14); Px.Disc(d,"5d3027",0,-20,27,12);
        Px.Box(d,"804633",-17,-30,31,4);Px.Box(d,"a15a32",-20,-15,34,4);
        Px.Box(d,"421f2c",5,-33,10,25); Px.Box(d,"ec4d84",7,-33,6,24);
        Px.Line(d,"fc72ac",10,-19,25,-24,5);Px.Box(d,"ffd2d7",8,-25,3,6);
        double nod=(run?Math.Sin(a)*2:Math.Sin(6*t)*1.3)+(afraid&&!run?5:0);
        d.PushTransform(new TranslateTransform(24,-34+nod));
        Px.Disc(d,Edge,0,0,16,16);Px.Disc(d,"66332b",0,0,14,14);
        Px.Disc(d,Edge,12,6,12,7);Px.Disc(d,"c67a40",12,6,10,5);
        Px.Disc(d,"2a1820",21,3,4,3);Px.Box(d,"d39876",20,1,2,1);
        Px.Disc(d,"f7d8b8",6,-2,afraid?5:3.5);
        Px.Disc(d,"221524",7,-2,3.1);Px.Box(d,"fffaf1",6,-4,2,2);
        Px.Line(d,"e2a067",2,-8,9,-9,3);
        d.PushTransform(new RotateTransform((run?Math.Sin(a)*20+32:0),-8,-7));
        Px.Path(d,Edge,"M-9,-13 L-16,-10 -23,5 -22,14 -18,19 -8,20 -3,9 -3,-5 Z");
        Px.Path(d,"814330","M-10,-10 L-15,-7 -20,7 -18,15 -10,16 -6,7 -6,-6 Z");
        Px.Line(d,"b36436",-12,-5,-17,7,3);Px.Line(d,"51282a",-11,5,-14,16,3);
        d.Pop();
        if(afraid)
        {
            Px.Disc(d,"82dcee",-20,-19,3,5);
            Px.Line(d,"ffefe0",-22,-29,-17,-21,3);
        }
        d.Pop();d.Pop();d.Pop();
    }

    private static void Rescue(DrawingContext d,double t,double span)
    {
        double end=Math.Min(211,span*.73), hit=3.22;
        double safe=-Math.Min(120,span*.50);
        if(t<7.74)
        {
            double x=span+31+(safe-span-31)*Ease(t/1.60);
            d.PushOpacity(1-Ease((t-7.06)/.68));
            Dog(d,x,t,t<1.67?-1:1,t<1.6,t<3.65);d.Pop();
        }
        if(t>=1.06 && t<hit)
        {
            double arrival=Ease((t-1.06)/2.16),x=span+39+(end-span-39)*arrival;
            double a=12*t;
            d.PushTransform(new TranslateTransform(x, -3*Math.Abs(Math.Sin(a))));
            for(int i=-1;i<=1;i+=2)
            {
                double toe=i*(12+8*Math.Cos(a));
                Px.Line(d,"343248",10*i,-52,toe,-7,17);
                Px.Box(d,"211c31",toe-14,-10,24,10);Px.Box(d,"765343",toe-12,-9,20,5);
            }
            Px.Box(d,"25293a",-24,-85,49,41);Px.Box(d,"7e5585",-21,-81,43,31);
            Px.Box(d,"65416b",11,-78,10,31);Px.Box(d,"ad7ba0",-15,-65,18,5);
            Px.Line(d,Edge,13,-73,-43,-66,14);Px.Line(d,"a7cc72",13,-73,-43,-66,9);
            Px.Box(d,"5c994d",-55,-70,16,10);Px.Box(d,"b5dc69",-54,-74,10,8);
            d.PushTransform(new RotateTransform(5*Math.Sin(a/2),0,-84));
            Px.Box(d,Edge,-31,-136,60,54);Px.Box(d,"89bd60",-28,-133,53,47);
            Px.Box(d,"b2d971",-27,-131,41,24);Px.Box(d,"577c54",18,-125,7,36);
            Px.Path(d,"363646","M-30,-128 L-32,-143 -20,-137 -15,-146 -2,-137 12,-144 23,-139 27,-126 16,-128 9,-123 -2,-128 -19,-122 Z");
            foreach(int eye in new[]{-20,4})
            {
                Px.Disc(d,"3b3543",eye,-112,9);Px.Disc(d,"f3e8b7",eye,-112,7);Px.Disc(d,"332439",eye-3,-111,3);
            }
            Px.Box(d,"312439",-21,-99,27,10);Px.Box(d,"ffeabe",-18,-99,6,5);Px.Box(d,"ffeabe",-5,-94,6,5);
            d.Pop();d.Pop();
        }
        if(t>=2.99 && t<hit)
        {
            double b=(t-2.99)/.23;
            double x=83+(end-83)*b;
            Px.Line(d,"ff538c",Math.Max(75,x-64),-98,x,-99,10);
            Px.Line(d,"fff5cb",Math.Max(76,x-58),-98,x,-99,4);
            Px.Spark(d,x,-98,9,"fff9a9");
        }
        if(t>=hit && t<hit+.84)
        {
            var v=(t-hit)/.84;
            d.PushOpacity(1-v);
            for(int i=0;i<27;i++)
            {
                double x=end+Math.Cos(2.4*i)*(18+v*(26+i%6*12));
                double y=-84+Math.Sin(2.4*i)*(18+52*v)+121*v*v;
                if(y<0)Px.Box(d,i%3==0?"b4df6c":i%3==1?"ab7eae":"ffd56d",x,y,9-4*v,9-4*v);
            }
            d.Pop();
        }
        if(t>=4.8 && t<5.82)
        {
            double u=t-4.8;
            for(int i=0;i<3;i++)
            {
                d.PushOpacity(Math.Clamp(.85-u,0,1));
                Px.Disc(d,"ede4ed",68+u*35+5*i,-139-20*u-6*i,3+u*6);
                d.Pop();
            }
        }
        if(t>=6.14 && t<7.65)Px.Spark(d,72,-135,6+2*Math.Cos(t*10),"ffe89a");
    }
}
