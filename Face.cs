using System;
using System.Windows;
using System.Windows.Media;

namespace EduardaMascote;

internal sealed partial class Doll
{
    private static readonly Brush Cheek=C("fbc1a7");
    private void Head()
    {
        At(0,bob);Turn(nod,-1,-34);
        // This is the same clean, glasses-free portrait in every frame.
        // The face, frames, temples and hat all share the neck transform.
        d.DrawImage(head,new Rect(-54.288,-110.896,97.904,80.504));
        if(v[6]!=0)
        {
            int h=v[6];
            (int w,int size,int x,int y)=h switch{
                1=>(101,53,-48,-123),2=>(94,52,-52,-121),3=>(115,50,-60,-124),
                4=>(94,54,-51,-126),5=>(49,37,-39,-119),6=>(105,80,-56,-112),_=>(54,37,-32,-126)};
            Piece(6,x,y,w,size);
        }
        if(v[9] is 1 or 4 or 5)
        {
            if(v[9]==1) {Line(Ink,5,-36,-70,-24,-75);Line(Dye(7),3,-36,-70,-24,-75);}
            if(v[9]==4)Oval(C("ffdc78"),-28,-40,2,2,.8);
            if(v[9]==5)
            {
                for(int k=0;k<5;k++)Oval(C("fda1be"),-31+4*Math.Cos(k*1.257),-73+4*Math.Sin(k*1.257),2.5,2.5,.65);
                Oval(C("ffdf70"),-31,-73,2,2);
            }
        }
        bool closed=i is 198 or 199 or 200 or 201 or 2 or 18 or 19 or 20 or 21 or 23 or 35 or 38 or 39 or 40 or 41 or 47 or 58 or 59 or 73 or 77 or 79 or 80 or 88 or 89 or 94 or 95 or 103 or 104 or 105 or 106 or 107 or 142 or 147 or 148 or 153 or 154 or 155 or 158 or 171 or 175 or 178 or 183 or 184 or 187 or 189 or 190 or 206 or 207;
        bool mad=i is >=24 and <=29 or >=108 and <=119 or 132 or 133 or 134 or 135 or 136;
        bool crying=i is >=150 and <=155;
        bool dizzy=i is >=99 and <=102;
        bool mouth=i is 3 or 4 or 5 or 19 or 20 or 31 or 32 or 33 or 36 or 39 or 42 or 46 or 47 or 50 or 52 or 55 or 61 or 62 or 68 or 69 or 72 or 73 or 74 or 77 or 82 or 87 or 89 or 94 or 95 or 96 or 97 or 98 or 113 or 114 or 115 or 118 or 143 or 146 or 152 or 153 or 166 or 171 or 175 or 176 or 177 or 181 or 182 or 183 or 184 or 185 or 189 or 192 or 193 or 194 or 196 or 197 or 198 or 199 or 200 or 201 or 202 or 203 or 204 or 207;
        if(closed||dizzy||i is 1 or 49 or 177 or 188)
        {
            Shape(Cheek,"M-18,-59 L-6,-66 Q7,-68 6,-49 L5,-44 -15,-44 -18,-49Z");
            if(i!=177)Shape(Cheek,"M14,-69 Q27,-73 31,-64 L31,-50 24,-46 14,-47Z");
            for(int k=0;k<2;k++)
            {
                if(i==177&&k==1)continue;
                At(k==0?-6:22,k==0?-54:-57);
                if(dizzy)Shape(null,"M0,0 C-3,-3 -5,4 0,4 C8,4 7,-7 0,-7 C-11,-7 -11,10 1,9 C8,9 9,5 9,0",1.8);
                else if(i is 1 or 49 or 188)
                {
                    Oval(White,0,1,7.5,4.5);Oval(Ink,2,1,4.6,4.7);Oval(White,1,-.6,1.5,1.5);
                    Shape(null,"M-8,-2 Q-1,-4 8,-2",2.4);
                }
                else if(i is 2 or 38 or 40 or 41 or 147 or 148 or 187)
                    Shape(null,"M-7,0 Q0,5 7,0",2.1);
                else Shape(null,"M-7,2 Q0,-6 7,2",2.25);
                Pop();
            }
        }
        if(mad){Line(Ink,2.6,-13,-64,1,-59);Line(Ink,2.6,16,-62,27,-68);}
        if(i is 18 or 19 or 20 or 21 or 22 or 23 or 35 or 91)
        {
            Oval(C("f4928e"),-10,-43,6,2.6);Oval(C("f4928e"),25,-45,4,2.3);
        }
        if(crying)
        {
            for(int side=0;side<2;side++)
            {
                double x=side==0?-10:25,y=side==0?-44:-47;
                Line(C("81cdec"),3.9,x,y,x-1,y+4+(i%3)*2);Oval(White,x-.6,y+2,1,1.5);
            }
        }
        if(mouth||mad||dizzy||crying||i is 22 or 23 or 79 or 80 or 92 or 103 or 104 or 105 or 106 or 107 or 145 or 147 or 148 or 159 or 178)
        {
            Oval(Cheek,10,-40,6.4,3.7);
            if(mouth)
            {
                Shape(C("743338"),"M4,-42 Q10,-40 16,-42 Q15,-33 10,-33 Q5,-33 4,-42Z",1.25);
                Oval(C("ff8482"),10,-36,3.6,1.95);
                Line(White,1,7,-40.5,13,-40.5);
            }
            else if(i is 22 or 23 or 178)Shape(null,"M8,-42 Q14,-41 10,-40 Q14,-38 8,-37",1.6);
            else if(mad||crying)Shape(null,"M6,-39 Q10,-43 14,-39",1.65);
            else Oval(C("76343f"),10,-39.5,2.6,3.4,1.05);
        }
        if(i is >=164 and <=167)Item(14,8,-56,68);
        else if(v[8]!=0)Frames();
        Pop(2);
    }
    private void Frames()
    {
        // The original artwork has slightly different eye heights. Set both
        // rims on one optical line, with no additional pose-dependent roll.
        int type=v[8];
        Brush edge=type switch{2=>C("b17239"),3=>C("a6396a"),5=>C("5d447e"),_=>C("291d29")};
        var pen=P(edge,type>=4?2.2:1.8);
        var lens=type>=4?C("302838"):null;
        const double cy=-56.4;
        Line(edge,1.9,-32,-52,-20.6,cy);
        Line(edge,1.8,35.6,cy,38,-59);
        Shape(null,"M6.3,-57.4 Q8,-58.6 10.4,-57.4",1.8,edge);
        foreach(double x in new double[]{-7.1,23.6})
        {
            if(type<=2)d.DrawEllipse(lens,pen,new Point(x,cy),13.65,13.65);
            else d.DrawRoundedRectangle(lens,pen,new Rect(x-13.6,cy-11.7,27.2,23.4),6.5,6.5);
            if(type>=4)Line(C("918c98"),1.6,x-9,cy-1,x-4,cy-6);
        }
    }
}
