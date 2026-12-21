using System;
using System.Windows;
using System.Windows.Media;

namespace EduardaMascote;

internal sealed partial class Doll
{
    private bool Dress=>v[0] is >=13 and <=17;
    private bool Skirt=>Dress||v[2] is 2 or 3 or 4 or 10 or 11 or 12 or 13;
    private void Leg(int side,double x,double y,double angle)
    {
        bool bare=Skirt||v[2]==5;
        double hip=side*8;
        double length=Math.Sqrt((x-hip)*(x-hip)+y*y);
        double theta=-Math.Atan2(x-hip,y)*180/Math.PI;
        // The leg rotates at the hip. The sole rotates independently at the ankle.
        At(hip,0);Turn(theta);
        double w=bare?14:11;
        // A rounded stroke extends past its endpoint. Stop the underlayer
        // inside the collar of the shoe, even on a rotated high top.
        double stop=length-(bare?2.8:v[4] is 2 or 3?9:5);
        Line(Ink,w+2,0,6,0,stop);
        Line(bare?Skin:Dye(3),w,0,6,0,stop);
        if(bare)
        {
            Line(Shade,1.6,-5,9,-5,Math.Max(10,length-3));
            if(v[10]>0)
            {
                double h=Math.Min(length-7,v[10] switch{1=>6,2=>15,3=>20,4=>28,_=>18});
                d.PushClip(new RectangleGeometry(new Rect(-10,length-h,20,h+2)));
                Piece(10,-10,length-h,20,(h+3)*1.42);Pop();
                Line(Ink,1,-7,length-h,-7+14,length-h);
            }
        }
        Pop(2);
        At(x,y);Turn(angle);
        if(v[4]>=6)
        {
            // The ankle runs down inside the low opening of a heel or flat.
            double h=v[4]>=9?8:5;
            Line(Ink,10,0,1,0,h);
            Line(bare?Skin:Dye(3),8,0,-2,0,h);
            if(bare)Line(Shade,1,-3,2,-3,h);
        }
        Shoe(side);
        Pop(2);
        if(!bare)
        {
            // Two rotating legs, a single waistband above them.
            At(hip,0);Turn(theta);
            double half=v[2] is 0 or 8 or 14 or 15?29:24;
            double cx=-side*half*.26;
            double end=length+(v[4] is 2 or 3?0:5);
            d.PushClip(new RectangleGeometry(new Rect(side<0?cx-half:cx,3,half,end)));
            Piece(2,cx-half,0,2*half,end);Pop(3);
        }
    }
    internal static void PaintShoe(DrawingContext dc,int frame,int[] look,int side)
    {
        var painter=new Doll(dc,frame,look);
        painter.profile=frame is >=6 and <=17 or 119;
        painter.Shoe(side);
    }
    private void Shoe(int side)
    {
        // Both sneakers use a single, complete toe and sole. No source shoe
        // or neighbouring trouser texture is composited inside the shoe.
        if(v[4]==5&&v[5]==0)
        {
            if(side==1)d.PushTransform(new ScaleTransform(-1,1));
            d.PushClip(Geometry.Parse("M-12,15 L-12,8 -10,1 -7,-3 6,-3 10,3 12,9 12,17 -10,17Z"));
            d.DrawImage(skater,new Rect(-13,-4,26,23));Pop();
            if(side==1)Pop();
        }
        else
        {
            if(side<0&&profile||side>0)d.PushTransform(new ScaleTransform(-1,1));
            double h=v[4] switch{2=>28,3=>24,6 or 7 or 8=>20,>=9=>15,_=>19};
            double width=v[4] switch{6 or 7 or 8=>21,>=9=>22,_=>25};
            Piece(4,-width*.5,17-h,width,h);
            if(side<0&&profile||side>0)Pop();
        }
    }
    private void Legs()
    {
        if(seated)
        {
            // Cross-legged. The knees cover the backs of the shoes.
            for(int s=-1;s<=1;s+=2)
            {
                At(s*15,17);Turn(s*11);
                Oval(Skirt||v[2]==5?Skin:Dye(3),0,0,18,15,1.3);
                if(!Skirt&&v[2]!=5)
                {
                    d.PushClip(new EllipseGeometry(new Point(),17.6,14.6));
                    Piece(2,s<0?-20:-54,-22,74,42);Pop();
                }
                Pop(2);
            }
            for(int s=-1;s<=1;s+=2)
            {
                At(s*9,21);Turn(s*-12);
                d.PushTransform(new ScaleTransform(.74,.72));Shoe(-s);Pop(3);
            }
        }
        else
        {
            if(ly<ry){Leg(-1,lx,ly,la);Leg(1,rx,ry,ra);}
            else{Leg(1,rx,ry,ra);Leg(-1,lx,ly,la);}
        }
        if(Dress)return;
        if(Skirt)
        {
            double w=seated?64:54;
            double h=seated?22:v[2] is 11 or 12?23:27;
            if(v[2] is 11 or 12)w-=9;
            d.PushTransform(new MatrixTransform(1,0,hem/25,1,0,0));
            Piece(2,-w*.5,-2,w,h);Pop();
        }
        else if(v[2]==5)Piece(2,-21,-2,42,22);
        else
        {
            d.PushClip(new RectangleGeometry(new Rect(-25,-2,50,seated?18:14)));
            Piece(2,-24,-2,48,49);Pop();
        }
    }
    private Point Elbow(int side,Point hand)
    {
        double x=(side*14+hand.X)*.5,y=(-21+hand.Y)*.5;
        bool bent=Math.Abs(hand.X)<20||hand.Y<=-28;
        if(bent){x+=side*(i is >=84 and <=89?12:8);y+=8;}
        if(i is >=192 and <=214 && hand.Y< -19)
            {
                x=side*(Math.Abs(hand.X)*.68+3);
                y=hand.Y*.4-2;
            }
        return new Point(x,y);
    }
    private void Bone(Point a,Point b,double w)
    {
        Line(Ink,w+2.5,a.X,a.Y,b.X,b.Y);
        Line(Shade,w,a.X,a.Y,b.X,b.Y);
        Line(Skin,w-1.2,a.X+.35,a.Y-.45,b.X+.35,b.Y-.45);
    }
    private void Torso()
    {
        var a=new Point(-13,-22);var b=new Point(13,-22);
        Bone(a,Elbow(-1,left),9.5);Bone(b,Elbow(1,right),9.5);
        Shape(Skin,"M-5,-34 L5,-34 5,-29 Q17,-28 18,-20 L13,-13 12,1 -12,1 -13,-13 -18,-20 Q-16,-28 -5,-29Z",1.2);
        Shape(Shade,"M-5,-32 L5,-32 5,-28 Q0,-26 -5,-28Z");
        // Blend each shoulder into the upper arm under the garment.
        foreach(int s in new[]{-1,1})
        {
            var joint=Elbow(s,s<0?left:right);
            Line(Skin,8.1,12*s,-21,14*s+(joint.X-14*s)*.31,-22+(joint.Y+22)*.31);
        }
        if(Dress)
        {
            double w=seated?64:57;
            d.PushClip(new RectangleGeometry(new Rect(-36,-31,72,31)));
            Piece(0,-w/2,-28,w,53);Pop();
            d.PushTransform(new MatrixTransform(1,0,hem/25,1,0,0));
            d.PushClip(new RectangleGeometry(new Rect(-40,-.8,80,33)));
            Piece(0,-w/2,-28,w,seated?51:55);Pop(2);
        }
        else
        {
            bool tube=v[0] is 7 or 8 or 9;
            double w=v[0] switch{7 or 8 or 9=>30,11 or 12 or 19 or 3=>31,_=>43};
            double h=tube?20:29;
            double bottom=v[0] is 10 or 18?-2:0;
            Piece(0,-w/2,bottom-h,w,h);
        }
        if(v[9]==3)
        {
            At(-7,-15);Shape(C("ff6596"),"M0,4 L-4,0 Q-4,-5 0,-2 Q4,-5 4,0Z",.7);Pop();
        }
    }
    private void Forearm(int s,Point hand)
    {
        Point elbow=Elbow(s,hand);
        Bone(elbow,hand,i is >=86 and <=89?11:9.2);
        if(hand.X*s>=19&&hand.Y>=-22)
            Line(Skin,8.25,elbow.X,elbow.Y,elbow.X*.68+4.48*s,elbow.Y*.68-7.04);
        Oval(Skin,elbow.X,elbow.Y,4.6,4.6);
        At(hand.X,hand.Y);
        var angle=-Math.Atan2(hand.X-elbow.X,hand.Y-elbow.Y)*180/Math.PI;
        Turn(angle);
        if(s>0)d.PushTransform(new ScaleTransform(-1,1));
        Shape(Skin,"M-4.7,-3 Q-7,0 -5,4 Q-3,7 1,6 Q3,6 3,4 Q6,5 6,1 Q6,-2 4.5,-4",1.15);
        Shape(Shade,"M-5,2 Q-2,6 2,4 Q1,6 -2,5 Q-5,4 -5,2");
        Line(Shade,1.1,3,3.8,3,1);
        Line(White,.8,-4,-1,-3,-2.4);
        if(s>0)Pop();
        Pop();
        if(i is 117 or 118 && s<0)
        {
            Line(Ink,5,0,0,0,-12);Line(Skin,3.1,0,0,0,-12);
            Line(Shade,1,-2,1,-2,4);Line(Shade,1,2,1,2,4);
        }
        else if(i==143&&s>0){Line(Ink,6,1,-2,3,-9);Line(Skin,3.8,1,-2,3,-9);}
        else if((i is >=51 and <=53 or 112 or 113)&&s<0 || i is >=51 and <=53&&s>0)
        {
            if(i is >=51 and <=53&&s>0){Line(Ink,5,1,0,10,-4);Line(Skin,3.1,1,0,10,-4);}
            if(i is 112 or 113 && s<0){Line(Ink,5,0,0,11,-4);Line(Skin,3.1,0,0,11,-4);}
        }
        else if(i is 176 or 177 && s<0)
        {
            foreach(int x in new[]{-4,4}){Line(Ink,4.4,0,0,x,-10);Line(Skin,2.6,0,0,x,-10);}
        }
        Pop();
    }
}
