using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace EduardaMascote;

internal sealed class Wardrobe
{
    // Each pair describes a model and its dye. All rendering is local and cached by pose.
    private static readonly string[] Swatch={"292733","fff0dc","fa94ba","c63364","894ca1","b498fc","3a6fae","80cff4","26785f","9cdb91","ffbf49","f47740","81523e","aab3c4","df323b","162652"};
    private static readonly int[] Limits={6,16,6,16,5,16,8,16,6,6};
    internal static bool Valid(int[]? a)=>a?.Length==10 && a.Select((x,i)=>x>=0 && x<Limits[i]).All(x=>x);
    internal int[] Current { get; private set; }=new int[10];
    private readonly Dictionary<int,ImageSource> rendered=new();
    private static readonly string FileName=Path.Combine(Album.Home,"visual.json");
    internal void Load()
    {
        try
        {
            var a=JsonSerializer.Deserialize<int[]>(File.ReadAllText(FileName));
            if(Valid(a))Set(a!,false);
        }
        catch(Exception e) when(e is JsonException or IOException or UnauthorizedAccessException){}
    }
    internal void Set(int[] values,bool persist=true)
    {
        if(!Valid(values))throw new ArgumentException("Visual inválido");
        if(persist)
        {
            Directory.CreateDirectory(Album.Home);
            File.WriteAllText(FileName,JsonSerializer.Serialize(values));
        }
        Current=values.ToArray(); Clear();
    }
    internal void Clear()=>rendered.Clear();
    internal bool Plain=>Current.All(x=>x==0);
    internal ImageSource Frame(ImageSource src,int i)
    {
        if(Plain)return src;
        if(!rendered.TryGetValue(i,out var result)) rendered[i]=result=Draw(src,i,Current);
        return result;
    }
    internal static byte[] Preview(ImageSource src,int[] look)
    {
        var bmp=Draw(src,0,look);
        var enc=new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var bytes=new MemoryStream();enc.Save(bytes);
        return bytes.ToArray();
    }

    // Eye centre, torso pin and waist in normalized frame coordinates.
    private static (double X,double Y,double WaistX,double WaistY) Pins(int i)=>i switch
    {
        <6 => (127,72,122,134),
        <12 => (139,79,121,135),
        <18 => (148,91,122,135),
        <24 => (128,79,121,138),
        <30 => (128,78,121,137),
        30 or 34 =>(128,93,120,152),
        31 or 32 or 33 =>(126,70,120,125),
        35 => (127,85,119,137),
        >=36 and <42 => (127,94,118,151),
        >=42 and <48 => (117,86,114,143),
        >=48 and <54 => (125,70,119,131),
        >=54 and <60 => (118,80,118,147),
        60 or 61 or 62 =>(124,75,119,134),
        >=63 and <66 =>(119,94,115,151),
        >=66 and <72 => (123,82,117,138),
        >=72 and <78 => (123,72,117,132),
        >=78 and <84 => (119,71,120,135),
        >=84 and <90 => (124,80,120,138),
        >=90 and <96 => (121,78,119,135),
        96 or 97 or 98 =>(125,70,122,125),
        >=99 and <=102 => (128,82,121,138),
        104 or 105 or 106 or 107 =>(139,93,120,143),
        >=108 and <120 => (127,72,120,134),
        >=132 and <144 => (122,78,116,138),
        >=144 and <150 => (120,82,119,151),
        >=150 and <156 => (123,80,120,137),
        >=156 and <162 => (122,77,119,136),
        >=162 and <168 => (123,74,120,136),
        >=168 and <174 => (122,92,118,154),
        >=174 and <186 => (121,80,119,138),
        _=>(123,89,120,142)
    };

    private static BitmapSource Draw(ImageSource src,int i,int[] look)
    {
        var (eyeX,eyeY,waistX,waistY)=Pins(i);
        bool sitting=i is 30 or 34 or (>=36 and <=44) or (>=54 and <=59) or (>=63 and <=65) or 93 or 107 or (>=144 and <=149) or (>=168 and <=173) or 186 or 187 or 188;
        bool side=i is >=6 and <18 or 119;
        bool legsVisible=!sitting && i!=41;
        var source=new DrawingVisual();
        using(var dc=source.RenderOpen())dc.DrawImage(src,new Rect(0,0,240,190));
        var snapshot=new RenderTargetBitmap(240,190,96,96,PixelFormats.Pbgra32);snapshot.Render(source);
        var pix=new byte[240*190*4];snapshot.CopyPixels(pix,960,0);
        var old=(byte[])pix.Clone();
        var top=Px.Ink(Swatch[look[1]]).Color;
        var bottom=Px.Ink(Swatch[look[3]]).Color;
        var shoe=Px.Ink(Swatch[look[5]]).Color;
        var detail=Px.Ink(Swatch[look[7]]).Color;
        bool flared=look[2] is 2 or 3 or 4;
        bool handsFull=i is 42 or 43 or 44 or 45 or 46 or 47 or 64 or 65 or 107 or (>=144 and <150) or (>=168 and <174) or (>=54 and <60);
        for(int y=0;y<190;y++)for(int x=0;x<240;x++)
        {
            int j=(y*240+x)*4,alpha=old[j+3];
            int b=old[j],g=old[j+1],r=old[j+2],shade=(r+g+b)/3;
            bool neutral=Math.Max(r,Math.Max(g,b))-Math.Min(r,Math.Min(g,b))<22 && r-b<11 && shade<127;
            double d=x-waistX;
            if(y<waistY-39 || Math.Abs(d)>67 || (handsFull && d>21))continue;
            bool footwear=y>=(look[4]==2?160:look[4]==3?165:171) && legsVisible;
            bool upper=y<waistY;
            bool skirt=flared && legsVisible && y>=waistY-1 && y<=waistY+(look[2]==4 ? 32:20)
                && Math.Abs(d)<25+(y-waistY)*.52 && (neutral||alpha<64) && !handsFull;
            if(!skirt && (alpha<152 || !neutral || shade<17))continue;
            var c=upper?top:footwear?shoe:bottom;
            double factor=Math.Clamp(.47+shade/108.0,.46,1.21);
            if(skirt)
            {
                c=bottom;
                factor=.91;
                if(look[2]==3)factor=1-.32*(Math.Abs(Math.Round(d)%9)<2?1:0);
                if(y==waistY+1 || y==waistY+(look[2]==4?32:20) || Math.Abs(d)>23+(y-waistY)*.52)factor=.48;
                if(look[2]==4 && (x%10<2 || y%10<2))factor=.65;
                pix[j+3]=255; alpha=255;
            }
            else if(upper)
            {
                if(look[1]==0 && look[0]==0)continue;
                if(look[0]==1 && y%9<3)c=Colors.Ivory;
                if(look[0]==2 && Math.Abs(d)<3)c=detail;
                if(look[0]==2 && Math.Abs(d)>12)factor*=.62;
                if(look[0]==3 && y<waistY-22 && Math.Abs(d)<25)factor*=.62;
                if(look[0]==4 && (x%10<2 || y%10<2))c=detail;
                if(look[0]==5 && y>=waistY-6)c=detail;
            }
            else if(footwear)
            {
                if(look[5]==0 && look[4]==0)continue;
                if(look[4]==1 && y>181)c=Colors.White;
                if(look[4]==2 && (y==163||y==164))c=detail;
                if(look[4]==3 && y%5<2)c=Colors.Ivory;
                if(look[4]==4 && y<176)c=Colors.Ivory;
            }
            else
            {
                if(look[3]==0 && look[2]==0)continue;
                if(flared && legsVisible){c=Px.Ink("46334a").Color;factor*=.82;}
                if(look[2]==1 && Math.Abs(d)>19)c=detail;
                if(look[2]==5 && y>waistY+18)c=Px.Ink("594e65").Color;
            }
            byte Dye(int channel)=>(byte)Math.Clamp(channel*factor*alpha/255.0,0,alpha);
            pix[j]=Dye(c.B);pix[j+1]=Dye(c.G);pix[j+2]=Dye(c.R);
        }
        var body=BitmapSource.Create(240,190,96,96,PixelFormats.Pbgra32,null,pix,960);
        var visual=new DrawingVisual();
        using(var d=visual.RenderOpen())
        {
            d.DrawImage(body,new Rect(0,32,240,190));
            d.PushTransform(new TranslateTransform(0,32));
            if(!handsFull && (look[0]==5 || look[9]==3))
            {
                d.PushTransform(new TranslateTransform(waistX,waistY-17));
                Px.Path(d,look[0]==5?"ffebd5":Swatch[look[7]],"M0,6 L-8,-1 -8,-5 -4,-7 0,-4 4,-7 8,-5 8,-1 Z");d.Pop();
            }
            if(!handsFull && look[9]==2){Px.Disc(d,"ffe0a3",waistX,waistY-25,4);Px.Disc(d,"ffefcb",waistX,waistY-26,2);}
            if(i!=41)
            {
                d.PushTransform(new TranslateTransform(eyeX,eyeY));
                if(look[6]!=0 && i is not (>=99 and <=102)) Hat(d,look[6],Swatch[look[7]],side);
                if(look[8]!=0 && i is not (>=162 and <168) && i is not (>=99 and <=102) && i!=119)
                    Glasses(d,look[8],side);
                if(look[9] is 1 or 4 or 5)
                {
                    string shade=look[9]==4?"ffe370":Swatch[look[7]];
                    if(look[9]==1){Px.Box(d,shade,-52,-26,22,5);Px.Box(d,"fff7ee",-50,-25,13,1);}
                    if(look[9]==4)Px.Spark(d,-39,14,6,shade);
                    if(look[9]==5){for(int p=0;p<6;p++)Px.Disc(d,"ffbde1",-42+Math.Cos(p*1.047)*6,-34+Math.Sin(p*1.047)*6,4);Px.Disc(d,"ffe594",-42,-34,4);}
                }
                d.Pop();
            }
            d.Pop();
        }
        var result=new RenderTargetBitmap(240,222,96,96,PixelFormats.Pbgra32);
        result.Render(visual);result.Freeze();return result;
    }
    private static void Hat(DrawingContext d,int type,string c,bool side)
    {
        const string ink="331f37";
        d.PushTransform(new TranslateTransform(side?-23:-8,-59));
        switch(type)
        {
            case 1:
                Px.Path(d,ink,"M-51,9 Q-48,-30 2,-30 Q44,-29 49,0 L68,9 60,14 9,8 -45,16 Z");
                Px.Path(d,c,"M-47,9 Q-42,-28 4,-27 Q39,-26 45,0 L9,4 -44,12 Z");
                Px.Line(d,c,10,5,62,10,5);Px.Spark(d,15,-11,6,"ffe7af");break;
            case 2:
                Px.Disc(d,ink,0,-20,11);Px.Disc(d,c,0,-20,8);
                Px.Path(d,ink,"M-54,12 Q-50,-24 0,-23 Q50,-22 54,12 L48,19 -49,19 Z");
                Px.Path(d,c,"M-50,10 Q-46,-20 0,-20 Q45,-20 50,10 L47,16 -46,16 Z");
                for(int x=-44;x<48;x+=8)Px.Box(d,"fff3e5",x,6,2,8);break;
            case 3:
                Px.Disc(d,ink,0,5,61,13);Px.Disc(d,c,0,5,57,10);
                Px.Path(d,ink,"M-40,5 L-32,-23 32,-23 40,5 Z");Px.Path(d,c,"M-36,2 L-29,-20 29,-20 36,2 Z");
                Px.Box(d,"492a37",-34,-6,68,6);break;
            case 4:
                foreach(int sideSign in new[]{-1,1})
                {d.PushTransform(new ScaleTransform(sideSign,1));Px.Path(d,ink,"M15,-4 L45,-28 49,12 Z");Px.Path(d,c,"M22,-3 L42,-21 45,7 Z");Px.Path(d,"ffabc8","M31,0 L40,-14 42,5 Z");d.Pop();}break;
            case 5:
                Px.Path(d,ink,"M-28,-26 L0,-14 29,-26 25,2 0,-7 -29,4 Z");Px.Path(d,c,"M-25,-21 L0,-11 25,-21 21,-1 0,-9 -25,0 Z");
                Px.Disc(d,c,0,-10,9);Px.Disc(d,"ffe4df",-2,-12,3);break;
            case 6:
                d.DrawGeometry(null,new Pen(Px.Ink(c),7),Geometry.Parse("M-54,56 Q-61,-12 0,-10 Q60,-11 54,56"));
                foreach(int x in new[]{-54,54}){Px.Disc(d,ink,x,56,14,20);Px.Disc(d,c,x,56,10,16);Px.Disc(d,"ffefeb",x,56,4);}break;
            case 7:
                Px.Path(d,ink,"M-35,-19 L-16,-8 0,-28 16,-8 35,-19 30,2 -30,2 Z");
                Px.Path(d,"ffc545","M-30,-14 L-14,-4 0,-23 14,-4 30,-14 27,0 -27,0 Z");Px.Disc(d,c,0,-6,5);break;
        }
        d.Pop();
    }
    private static void Glasses(DrawingContext d,int type,bool side)
    {
        string color=type switch {2=>"dfa252",3=>"da4b85",5=>"ba90f7",_=>"282235"};
        bool dark=type>=4;
        var line=new Pen(Px.Ink(color),type>=3?3.5:2.2);
        foreach(int x in new[]{-19,19})
        {
            if(side && x>0)continue;
            var lens=dark?Px.Ink("272338"):null;
            if(type==1||type==2)d.DrawEllipse(lens,line,new Point(x,0),16,15);
            else d.DrawRoundedRectangle(lens,line,new Rect(x-17,-12,34,25),8,8);
            if(dark)Px.Line(d,"d3cde9",x-10,0,x-5,-6,2);
        }
        Px.Line(d,color,-4,-3,4,-3,3);Px.Line(d,color,-39,-6,-49,-10,3);
        if(!side)Px.Line(d,color,36,-6,43,-10,3);
    }
}
