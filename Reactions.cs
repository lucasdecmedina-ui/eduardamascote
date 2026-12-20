using System;
using System.Windows;
using System.Windows.Media;

namespace EduardaMascote;
internal static class Reactions
{
    private static readonly string[] Rainbow={"fc5076","ff963e","ffe76b","6ce998","5ddaff","8774ff","d86bf2"};
    public static void Draw(DrawingContext d,Mood m,double t,bool dizzy)
    {
        if(dizzy)
        {
            for(int i=0;i<5;i++)
            {
                double a=t*5.4+i*1.257;
                Px.Spark(d,126+70*Math.Cos(a),46+14*Math.Sin(a),4+(1+Math.Sin(a))*2,i%2==0?"ffce42":"fc689e");
            }
        }
        if(m==Mood.Rainbow && t>.92 && t<2.63)
        {
            for(int j=0;j<14;j++)
            {
                double u=(t*2.4+j*.173)%1;
                Px.Box(d,Rainbow[j%7],196+Math.Sin(j*17)*u*42,237-33*Math.Sin(Math.PI*u),4,4);
            }
            Px.Spark(d,202,220,6,"ffffce");
        }
        if(m==Mood.Reply && t>1.3 && t<4.06)
        {
            var f=Math.Sin(t*12);
            Px.Line(d,"ff5668",216,117,227+3*f,104,4);
            Px.Line(d,"ff5668",222,124,242,122+4*f,4);
        }
        if(m==Mood.Scroll)
        {
            d.PushTransform(new TranslateTransform(160+Math.Sin(t*2)*4,52+Math.Sin(t*3)*5));
            Px.Disc(d,"fff4fc",0,0,23);Px.Disc(d,"171422",0,0,21);
            foreach(var (color,x,y) in new[]{("08f2e7",-2.0,-1.0),("fe285c",2.0,1.0),("fffffa",0.0,0.0)})
            {
                Px.Box(d,color,x,y-12,5,18);Px.Disc(d,color,x-3,y+6,8,7);
                Px.Disc(d,"171422",x-3,y+6,3);
                Px.Line(d,color,x+2,y-11,x+9,y-5,5);Px.Box(d,color,x+7,y-8,5,5);
            }
            Px.Disc(d,"fff4fc",-10,25,4);Px.Disc(d,"fff4fc",-17,33,2.5);d.Pop();
        }
        if(m==Mood.Selfie && t>1.4 && t<4.35)
        {
            double u=(t-1.4)%.95;
            if(u<.25){ d.PushOpacity(1-u/.25);Px.Spark(d,193,123,17,"fff3bb");Px.Spark(d,204,109,7,"ffffff");d.Pop();}
        }
        if(m==Mood.Boss && t>1.6 && t<2.12)Px.Spark(d,115+(t-1.6)*135,141,7,"fbffff");
    }
}
