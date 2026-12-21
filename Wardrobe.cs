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
    internal static readonly string[] Swatch={"292733","fff0dc","fa94ba","c63364","894ca1","b498fc","3a6fae","80cff4","26785f","9cdb91","ffbf49","f47740","81523e","aab3c4","df323b","162652"};
    internal static readonly int[] Limits={19,16,13,16,12,16,8,16,6,6,6,16};
    internal static bool Valid(int[]? a)=>a?.Length is 10 or 12 && a.Select((x,i)=>x>=0 && x<Limits[i]).All(x=>x);
    internal static int[] Normalize(int[] a)
    {
        if(!Valid(a))throw new ArgumentException("Visual inválido");
        var result=new int[12];a.CopyTo(result,0);
        if(result[9]==2)result[9]=0;
        return result;
    }
    internal int[] Current { get; private set; }=new int[12];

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
        values=Normalize(values);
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
    internal static byte[] Preview(ImageSource src,int[] look,int pose=0)
    {
        var bmp=Draw(src,pose,Normalize(look));
        var enc=new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var bytes=new MemoryStream();enc.Save(bytes);
        return bytes.ToArray();
    }


    private static readonly Color[] Palette=Swatch.Select(hex=>Px.Ink(hex).Color).ToArray();
    private static readonly Color Cream=Color.FromRgb(255,242,220), Black=Color.FromRgb(35,24,39),
        Skin=Color.FromRgb(255,202,175), Gold=Color.FromRgb(255,201,97);
    private static readonly string[] Heart={"01100110","11111111","11111111","01111110","00111100","00011000"};
    private static readonly string[] Butterfly={"10000001","11000011","11100111","01111110","00111100","01100110","01000010"};
    private static readonly string[] Star={"00011000","00011000","11111111","01111110","00111100","01100110","01000010"};
    private static bool Motif(int x,int y,string[] motif)
    {
        int a=x+8,b=y+21;
        return a>=0 && b>=0 && a<16 && b<2*motif.Length && motif[b/2][a/2]=='1';
    }

    // Coordinates relative to the hem, with separate cutouts for props crossing the torso.
    private static bool InFront(int i,int x,int y)=>i switch
    {
        42=>x>22,43 or 44=>x>4 && y<19,45 or 46 or 47=>x>4 && y< -4 || x>17 && y<10,
        54=>x>1 && y<11,55=>x>15 && y<4,56=>x>6 && y<4,57=>x>0 && y<15,
        58 or 59=>x>2 && y<10,64 or 65=>x>10,
        78=>x>=-8 && x<18 && y<14,79 or 80=>x>6 && y< -16,
        81 or 82=>x>5 && y<7,83=>Math.Abs(x)<17 && y<10,
        90 or 91=>Math.Abs(x)<17 && y<0,
        104 or 105 or 106=>x>24,110=>x>=-4 && y<9,
        111 or 112 or 113=>x>16 && y<4,134 or 135 or 136 or 137=>x>7 && y< -6,
        144=>x>=-4 && x<=40 && y<31,
        145=>x>=-2 && x<=36 && y<31,
        146 or 147 or 148=>x>=0 && x<=40 && y<31,
        >=156 and <=161=>x> -1 && y<4,162 or 163=>x> -9 && y<9,
        >=168 and <=173=>x>=-3 && x<33 && y<7,179=>x>=-5 && y<8,
        _=>false
    };
    private static bool Seated(int i)=>i is 30 or 34 or (>=36 and <=44) or (>=54 and <=59)
        or (>=63 and <=65) or 93 or 107 or (>=144 and <=149) or (>=168 and <=173) or 186 or 187;

    // A swinging foot can be almost vertical. Measure the cuff and sole
    // in each shoe's own coordinates, instead of across the whole leg.
    private readonly record struct Foot(int X,int Y,double Cos,double Sin,int Width,int Height)
    {
        public (double Distance,int Depth,int Across) Locate(int x,int y)
        {
            double u=(x-X)*Cos+(y-Y)*Sin,v=(y-Y)*Cos-(x-X)*Sin;
            var depth=v+Height;
            double cross=Math.Abs(u)/(depth<0?Width*.76:Width);
            if(cross>1 || depth>2*Height+1 || depth< -25)return (1000,-99,0);
            if(depth>=0 && cross*cross+v*v/(Height*Height)>1.35)return (1000,-99,0);
            return (cross*cross+v*v/(Height*Height),(int)Math.Round(depth),(int)Math.Round(u));
        }
    }
    private static (Foot L,Foot R) Shoes(int i)=>i switch
    {
        6 => (new Foot(-5,41,1.000,0.000,16,10),new Foot(19,41,1.000,0.000,16,10)),
        7 => (new Foot(-21,40,0.985,0.174,16,10),new Foot(14,30,0.829,-0.559,16,10)),
        8 => (new Foot(-28,29,0.342,0.940,16,10),new Foot(20,36,0.921,-0.391,16,10)),
        9 => (new Foot(-11,41,1.000,0.000,16,10),new Foot(11,40,1.000,0.000,16,10)),
        10 => (new Foot(-32,27,0.242,0.970,16,10),new Foot(11,40,1.000,0.000,16,10)),
        11 => (new Foot(-17,31,0.574,0.819,16,10),new Foot(7,40,1.000,0.000,16,10)),
        12 => (new Foot(-26,42,0.906,0.423,16,10),new Foot(1,43,0.970,0.242,16,10)),
        13 => (new Foot(-30,40,0.799,0.602,16,10),new Foot(8,29,0.978,0.208,16,10)),
        14 => (new Foot(-54,24,0.358,0.934,16,10),new Foot(17,30,0.978,0.208,16,10)),
        15 => (new Foot(-29,40,0.940,0.342,16,10),new Foot(5,28,0.906,0.423,16,10)),
        16 => (new Foot(-38,33,0.438,0.899,16,10),new Foot(30,34,1.000,0.000,16,10)),
        17 => (new Foot(-16,44,0.974,0.225,16,10),new Foot(11,20,0.669,0.743,16,10)),
        30 => (new Foot(-15,32,1.000,0.000,16,10),new Foot(11,30,1.000,0.000,16,10)),
        31 => (new Foot(-25,27,0.454,0.891,16,10),new Foot(15,24,1.000,0.000,16,10)),
        32 => (new Foot(-18,18,0.469,0.883,16,10),new Foot(4,19,1.000,0.000,16,10)),
        33 => (new Foot(18,20,0.777,-0.629,16,10),new Foot(46,16,0.407,-0.914,16,10)),
        34 => (new Foot(-20,21,1.000,0.000,16,10),new Foot(27,21,1.000,0.000,16,10)),
        36 => (new Foot(19,12,0.191,0.982,16,10),new Foot(43,11,0.309,0.951,16,10)),
        37 => (new Foot(-5,20,1.000,0.000,10,9),new Foot(15,20,1.000,0.000,10,9)),
        38 => (new Foot(6,20,1.000,0.000,16,10),new Foot(32,12,0.259,0.966,16,10)),
        39 => (new Foot(12,16,0.174,0.985,16,10),new Foot(33,13,0.309,0.951,16,10)),
        40 => (new Foot(9,21,1.000,0.000,10,9),new Foot(29,17,0.391,0.921,10,9)),
        43 => (new Foot(-18,23,1.000,0.000,16,10),new Foot(9,22,1.000,0.000,16,10)),
        44 => (new Foot(-2,25,1.000,0.000,16,10),new Foot(33,24,1.000,0.000,16,10)),
        54 => (new Foot(4,22,1.000,0.000,10,9),new Foot(24,22,1.000,0.000,10,9)),
        55 => (new Foot(-6,22,1.000,0.000,10,9),new Foot(17,22,1.000,0.000,10,9)),
        56 => (new Foot(-7,22,1.000,0.000,10,9),new Foot(12,22,1.000,0.000,10,9)),
        57 => (new Foot(2,20,1.000,0.000,10,9),new Foot(24,20,1.000,0.000,10,9)),
        58 => (new Foot(2,22,1.000,0.000,10,9),new Foot(23,22,1.000,0.000,10,9)),
        59 => (new Foot(5,22,1.000,0.000,10,9),new Foot(28,22,1.000,0.000,10,9)),
        61 => (new Foot(-28,34,0.993,0.122,16,10),new Foot(18,34,0.998,-0.070,16,10)),
        62 => (new Foot(-37,34,0.995,0.105,16,10),new Foot(21,33,1.000,0.000,16,10)),
        63 => (new Foot(-6,30,1.000,0.000,16,10),new Foot(23,30,1.000,0.000,16,10)),
        70 => (new Foot(-9,35,0.985,0.174,16,10),new Foot(10,37,0.985,0.174,16,10)),
        74 => (new Foot(-7,36,1.000,0.000,16,10),new Foot(37,25,0.743,-0.669,16,10)),
        76 => (new Foot(-6,39,1.000,0.000,16,10),new Foot(40,12,0.423,-0.906,16,10)),
        77 => (new Foot(-36,12,0.259,0.966,16,10),new Foot(-6,41,1.000,0.000,16,10)),
        93 => (new Foot(-12,22,1.000,0.000,16,10),new Foot(38,22,1.000,0.000,16,10)),
        94 => (new Foot(-30,19,0.375,0.927,16,10),new Foot(-4,24,1.000,0.000,16,10)),
        96 => (new Foot(-4,35,0.669,-0.743,16,10),new Foot(25,28,0.616,-0.788,16,10)),
        97 => (new Foot(-13,34,0.914,-0.407,16,10),new Foot(22,24,0.743,-0.669,16,10)),
        98 => (new Foot(-21,36,0.819,0.574,16,10),new Foot(39,11,0.669,-0.743,16,10)),
        99 => (new Foot(-26,33,0.891,0.454,16,10),new Foot(6,33,0.990,0.139,16,10)),
        100 => (new Foot(-28,32,0.940,0.342,16,10),new Foot(5,33,0.990,0.139,16,10)),
        101 => (new Foot(-30,25,0.966,0.259,16,10),new Foot(4,26,0.988,0.156,16,10)),
        115 => (new Foot(-23,48,1.000,0.000,16,10),new Foot(18,28,0.966,0.259,16,10)),
        119 => (new Foot(-30,48,1.000,0.000,16,10),new Foot(19,48,1.000,0.000,16,10)),
        144 => (new Foot(2,26,1.000,0.000,10,9),new Foot(32,26,1.000,0.000,10,9)),
        145 => (new Foot(6,26,1.000,0.000,10,9),new Foot(26,26,1.000,0.000,10,9)),
        146 => (new Foot(3,26,1.000,0.000,10,9),new Foot(36,26,1.000,0.000,10,9)),
        147 => (new Foot(8,26,1.000,0.000,10,9),new Foot(38,26,1.000,0.000,10,9)),
        148 => (new Foot(7,26,1.000,0.000,10,9),new Foot(29,26,1.000,0.000,10,9)),
        149 => (new Foot(-1,26,1.000,0.000,10,9),new Foot(18,26,1.000,0.000,10,9)),
        168 => (new Foot(2,18,1.000,0.000,10,9),new Foot(20,18,1.000,0.000,10,9)),
        169 => (new Foot(6,18,1.000,0.000,10,9),new Foot(24,18,1.000,0.000,10,9)),
        170 => (new Foot(4,18,1.000,0.000,10,9),new Foot(22,18,1.000,0.000,10,9)),
        171 => (new Foot(2,18,1.000,0.000,10,9),new Foot(20,18,1.000,0.000,10,9)),
        172 => (new Foot(1,18,1.000,0.000,10,9),new Foot(19,18,1.000,0.000,10,9)),
        173 => (new Foot(5,18,1.000,0.000,10,9),new Foot(23,18,1.000,0.000,10,9)),
        186 => (new Foot(-14,25,1.000,0.000,16,10),new Foot(30,25,1.000,0.000,16,10)),
        192 => (new Foot(-13,40,1.000,0.000,15,10),new Foot(13,39,1.000,0.000,15,10)),
        193 => (new Foot(-16,39,1.000,0.000,15,10),new Foot(16,33,1.000,0.000,15,10)),
        194 => (new Foot(-8,34,0.966,-0.259,15,10),new Foot(17,30,0.966,-0.259,15,10)),
        195 => (new Foot(-14,33,0.966,-0.259,15,10),new Foot(13,27,0.966,-0.259,15,10)),
        196 => (new Foot(-10,32,0.966,-0.259,15,10),new Foot(14,29,0.966,-0.259,15,10)),
        197 => (new Foot(-10,31,0.966,-0.259,15,10),new Foot(13,29,0.966,-0.259,15,10)),
        198 => (new Foot(-10,32,0.966,-0.259,15,10),new Foot(15,29,0.966,-0.259,15,10)),
        199 => (new Foot(-17,34,0.966,-0.259,15,10),new Foot(7,35,0.966,-0.259,15,10)),
        200 => (new Foot(-36,33,0.927,0.375,15,10),new Foot(-12,37,0.927,0.375,15,10)),
        201 => (new Foot(-41,29,0.927,0.375,15,10),new Foot(-16,38,0.927,0.375,15,10)),
        202 => (new Foot(-42,31,0.927,0.375,15,10),new Foot(-14,36,0.927,0.375,15,10)),
        203 => (new Foot(-27,37,0.999,-0.035,15,10),new Foot(-1,38,0.999,-0.035,15,10)),
        204 => (new Foot(-21,40,1.000,0.000,15,10),new Foot(6,39,1.000,0.000,15,10)),
        205 => (new Foot(-28,36,0.974,0.225,15,10),new Foot(-1,36,0.974,0.225,15,10)),
        206 => (new Foot(-28,34,0.974,0.225,15,10),new Foot(-4,36,0.974,0.225,15,10)),
        207 => (new Foot(-34,30,0.974,0.225,15,10),new Foot(-9,39,0.974,0.225,15,10)),
        208 => (new Foot(-42,32,0.974,0.225,15,10),new Foot(-16,39,0.974,0.225,15,10)),
        209 => (new Foot(-24,36,0.974,0.225,15,10),new Foot(1,40,0.974,0.225,15,10)),
        210 => (new Foot(-17,42,1.000,0.000,15,10),new Foot(8,43,1.000,0.000,15,10)),
        211 => (new Foot(-16,44,1.000,0.000,15,10),new Foot(7,44,1.000,0.000,15,10)),
        212 => (new Foot(-15,39,1.000,0.000,15,10),new Foot(10,39,1.000,0.000,15,10)),
        213 => (new Foot(-13,37,1.000,0.000,15,10),new Foot(12,37,1.000,0.000,15,10)),
        214 => (new Foot(-17,37,1.000,0.000,15,10),new Foot(7,37,1.000,0.000,15,10)),
        215 => (new Foot(-13,40,1.000,0.000,15,10),new Foot(12,40,1.000,0.000,15,10)),
        _=>default
    };

    private static BitmapSource Draw(ImageSource src,int i,int[] look)
    {
        var p=Poses.Map[i];
        bool sitting=Seated(i),side=i is (>=6 and <18) or 119;
        int top=look[0],bottom=look[2],shoe=look[4],sock=look[10];
        bool dress=top is >=13 and <=17;
        bool skirt=dress || bottom is 2 or 3 or 4 or 10 or 11 or 12;
        bool coat=top!=0||look[1]!=0,legs=skirt||bottom!=0||look[3]!=0,feet=shoe!=0||look[5]!=0;
        var upper=Palette[look[1]];var lower=dress?upper:Palette[look[3]];
        var shoes=Palette[look[5]];var socks=Palette[look[11]];
        var original=new byte[240*190*4];
        if(src is BitmapSource raw && raw.PixelWidth==240 && raw.PixelHeight==190 && raw.Format==PixelFormats.Pbgra32)
            raw.CopyPixels(original,960,0);
        else
        {
            var v=new DrawingVisual();
            using(var dc=v.RenderOpen())dc.DrawImage(src,new Rect(0,0,240,190));
            var bmp=new RenderTargetBitmap(240,190,96,96,PixelFormats.Pbgra32);
            bmp.Render(v);bmp.CopyPixels(original,960,0);
        }
        var pix=(byte[])original.Clone();
        bool fitted=i is not (30 or 31 or 32 or 33 or 34 or 41 or 43 or 44 or 63 or 64 or 65 or 93 or 94 or 96 or 97 or 98 or 101 or 103 or 104 or 105 or 106 or 107 or 115 or 188);
        bool folded=i is 37 or 40 or 41 or (>=54 and <=59) or 64 or 65 or 107 or (>=144 and <=149) or (>=168 and <=173) or 186 or 187;
        var pair=Shoes(i);
        bool upright=pair.L.Width==0 && fitted && !sitting && !side && Math.Abs(p.ShoeL-p.ShoeR)<=2;
        int shift=i is >=12 and <=17 ? 11 : i is 30 or 44 or 63 or 64 or 104 or 105 or 106 or 119 ? 8:0;
        for(int py=Math.Max(p.EyeY+16,p.Waist-38);py<190;py++)
        for(int px=50;px<=190;px++)
        {
            int k=(py*240+px)*4,x=px-120,y=py-p.Waist,m=Math.Abs(x);
            if(InFront(i,x,y))continue;
            int alpha=original[k+3],b=original[k],g=original[k+1],r=original[k+2];
            int seam=x<0?p.ShoeL:p.ShoeR,ankle=py-seam;
            int local=m-14;
            if(pair.L.Width>0)
            {
                var left=pair.L.Locate(x,y);var right=pair.R.Locate(x,y);
                var match=left.Distance<right.Distance?left:right;
                ankle=match.Depth;
                local=match.Across;
            }
            bool foot=ankle>=0 && y>=1 && i is not (41 or 64 or 65 or 107 or 187);
            if(i is 144 or 145 or 146 or 147 or 148 && x>=0)foot=false;
            int radius=y<0 ? 34 : (foot||side) ? 70 : sitting ? 55 : i is 74 or 76 or 77 or 115 or (>=96 and <=98) or 33 ? 54 : 36;
            if(Math.Abs(x-(y<0?shift:0))>radius)continue;
            // Original ink is retained along the outline and at the seams.
            // Brown hair, skin, coloured accessories and translucent fringes are excluded.
            bool neutral=alpha>222 && r>19 && g>16 && b>14 && r-g<=23 && r-b<=27
                && r-g>=-8 && r-b>=-12 && 100*g>=r*74 && 100*b>=r*66 && (r<146||foot);
            bool flare=skirt && !sitting && fitted && y>=0;
            int hem=dress ? (top==15?27:top==16?19:23) : bottom is 2 or 12?18:bottom==10?24:21;
            if(side)hem-=3;
            double width=(side?16:18)+y*(bottom==12 && !dress ? 0.42 : 0.72);
            int drift=side?(int)(-y*.28):0;
            double cross=Math.Abs(x-drift);
            if(y>=0 && y<=hem)hem-=(int)(2.8*cross*cross/(width*width));
            bool overlay=flare && y<=hem && cross<=width && (!foot||y<8);
            if(overlay)
            {
                // A hand in front of a skirt must keep its border, including the
                // outline one pixel outside the opaque skin region.
                bool arm=false;
                for(int yy=-2;yy<=2&&!arm;yy++)
                for(int xx=-2;xx<=2;xx++)
                {
                    int at=k+yy*960+xx*4;
                    if(at<0||at+3>=original.Length)continue;
                    if(original[at+2]>150 && original[at+2]-original[at+1]>24 && original[at+3]>170){arm=true;break;}
                }
                if(arm)continue;
            }
            if(!neutral&&!overlay)continue;
            int light=(r+g+b)/3;
            Color dye;double f;
            if(y<0)
            {
                if(!coat && look[9]!=3)continue;
                int u=x-shift;
                if(y< -34 || (y< -30&&Math.Abs(u)>23) || (y< -10 && r>118))continue;
                dye=upper; f=Math.Clamp(light/67.0,.29,1.22);
                bool tube=top is 7 or 8 or 9 or 16;
                int edge=-19+(top is 8 or 16?Math.Max(0,4-Math.Abs(u)/2):0);
                bool sleeveless=tube || top is 10 or 11 or 12 or 14 or 18;
                if((tube&&y<edge) || (sleeveless&&Math.Abs(u)>16&&y< -10))
                {
                    dye=Skin; f=Math.Clamp(.61+light/165.0,.55,1.03);
                }
                else
                {
                    if(tube&&y<=edge+1){dye=top==8?Cream:Black;f=.9;}
                    if(top==1&& (y+36)%9<3)dye=Cream;
                    if(top==2){if(Math.Abs(u)<2)dye=Gold;else if(Math.Abs(u)>11)f*=.57;}
                    if(top==3&&y< -22)f*=.55;
                    if(top is 4 or 9 or 15 && (Math.Abs(u)%10<2||y%10==0))dye=look[1]==0?Cream:Black;
                    if(top==6)
                    {
                        if(y< -17&&Math.Abs(u)<-y-15)dye=Cream;
                        if(Math.Abs(u)<2&&y%6>-3)dye=Gold;
                    }
                    if(top==8&&Math.Abs(u)<7&&Math.Abs(Math.Abs(u)-(y+32)%7)<=1)dye=Cream;
                    if(top==12 && ((int)(23+u+4*Math.Sin(y*.42+u*.2))%9)<4)dye=Black;
                    if(top==14 && y < -21 && Math.Abs(u)<9)dye=Skin;
                    if(top==17&&Math.Abs(u)<5)dye=Cream;
                    if(top is 10 or 11 or 12 or 18 && y> -5){dye=Skin;f=.95;}
                    if(top==18&&Math.Abs(u)>10&&y< -12)dye=Black;
                    if((top==5||look[9]==3)&&Motif(u,y,Heart)||top==10&&Motif(u,y,Star)||top==11&&Motif(u,y,Butterfly))
                    {dye=look[1] is 1 or 9 or 10 ? Black:Cream;f=1;}
                    if(!coat&&(look[9]!=3||!Motif(u,y,Heart)))continue;
                }
            }
            else if(foot && !overlay)
            {
                if(!feet)continue;
                dye=shoes;f=Math.Clamp(.17+light/126.0,.27,1.16);
                if(shoe<=5)
                {
                    if(ankle>(pair.L.Width>0?15:11) && !folded || shoe==1&&light>125 || shoe==4&&ankle<6){dye=Cream;f=Math.Clamp(light/100.0,.46,1.0);}
                    if(shoe==0 && light>160){dye=Cream;f=.92;}
                    if(shoe==2&&ankle<4)dye=Black;
                    if(shoe==3&&ankle<8&&ankle%4==0)dye=Cream;
                    if(shoe==5&&ankle>=4&&ankle<8)dye=look[5]==1?Black:Cream;
                }
                else
                {
                    bool heel=shoe<=8;
                    int instep=heel?8:6;
                    f=Math.Clamp(.48+light/360.0,.32,1.17);
                    if(ankle<instep && (!upright || Math.Abs(local)<9-ankle/3))
                    {
                        dye=sock>0?socks:Skin;f=Math.Clamp(.58+light/210.0,.62,1.02);
                    }
                    if(heel)
                    {
                        if(ankle>=11){dye=shoe==8?Gold:Black;f=.86;}
                        if(shoe==7 && ankle is 2 or 3){dye=shoes;f=.92;}
                        if(ankle==7&&local> -3&&local<4){dye=shoe==8?Gold:Cream;f=.88;}
                        if(upright && ankle>9 && local< -6){dye=Black;f=.38;}
                    }
                    else
                    {
                        if(ankle>12){dye=Black;f=.75;}
                        if(shoe==9&&ankle==8 || shoe==11&&ankle<=7&&Math.Abs(local)<2)dye=Cream;
                        if(shoe==10 && ((ankle>=5 && ankle<=8 && Math.Abs(local)<2)||
                            (Math.Abs(local) is >=2 and <=5 && ankle is >=4 and <=8)))
                        {dye=Gold;f=1;}
                    }
                }
            }
            else
            {
                int sockH=sock switch {1=>5,2=>12,3=>17,4=>25,5=>16,_=>0};
                if(overlay || (skirt&&(sitting||y<=hem)))
                {
                    dye=lower;
                    f=overlay ? 1.04-.33*cross/width-.08*Math.Sin((x-drift)*.3) : Math.Clamp(light/81.0,.32,1.15);
                    if((dress&&top==14||!dress&&bottom==3) && Math.Abs((int)((x-drift)*22/width))%7<=1)f*=.62;
                    if((dress&&top==15||!dress&&bottom==4) && (Math.Abs(x)%9<2||y%9<2))dye=look[dress?1:3]==0?Cream:Black;
                    if((!dress&&bottom==10||dress&&top==16) && (y%9==6||y%9==7))dye=Cream;
                    if(!dress&&bottom==11 && Math.Abs(x)<2 && y%6<3)dye=Gold;
                    if(dress&&top==17&&y<5)dye=Black;
                    if(overlay)
                    {
                        alpha=pix[k+3]=255;
                        if(cross>width-1.6 || y==hem||y==hem-1){dye=Black;f=.78;}
                        else if(y==0||y==1)f*=.67;
                    }
                }
                else if(sock>0 && !folded && ankle>=-sockH)
                {
                    dye=socks;f=Math.Clamp(light/82.0,.4,1.13);
                    if(sock==3&&(-ankle%7)<3)dye=look[11]==1?Black:Cream;
                    if(sock==4&& (x+y)%6!=0 && (x-y)%6!=0){dye=Skin;f=.92;}
                    if(sock==5&&ankle< -11&&Math.Abs(x)%6<4)dye=Cream;
                    if(ankle==-sockH)f*=.5;
                }
                else if(feet && !folded && shoe is 2 or 3 && ankle>= (shoe==2?-12:-6))
                {dye=shoes;f=.72;if(ankle==-10||ankle==-5)dye=Gold;}
                else
                {
                    if(!legs)continue;
                    dye=lower;f=Math.Clamp(light/80.0,.28,1.18);
                    if(skirt||bottom==5&&y>14){dye=Skin;f=Math.Clamp(.62+light/215.0,.5,1.03);}
                    if(bottom==1&&m>19)dye=Cream;
                    if(bottom==6&&y%11==0)f*=.92;
                    if(bottom==7 && y is 14 or 15 or 21 && m>7 && m<19)dye=Cream;
                    if(bottom==8 && m>=14 && y is >=7 and <=18){f*=.66;if(y==9)dye=Gold;}
                    if(bottom==9 && m>15&&m<19)dye=Black;
                    if(y<3)f*=.66;
                }
            }
            byte Tone(int value)=>(byte)Math.Clamp(value*f*alpha/255.0,0,alpha);
            pix[k]=Tone(dye.B);pix[k+1]=Tone(dye.G);pix[k+2]=Tone(dye.R);
        }

        var body=BitmapSource.Create(240,190,96,96,PixelFormats.Pbgra32,null,pix,960);
        var visual=new DrawingVisual();
        using(var d=visual.RenderOpen())
        {
            d.DrawImage(body,new Rect(0,32,240,190));
            if(i!=41)
            {
                if(look[6]!=0 && i is not (>=99 and <=102))
                {
                    d.PushTransform(new TranslateTransform(p.CrownX,32+p.CrownY+11));
                    d.PushTransform(new RotateTransform(p.Roll*.36));
                    Hat(d,look[6],Swatch[look[7]],side);
                    d.Pop();d.Pop();
                }
                d.PushTransform(new TranslateTransform(p.EyeX+(side?16:0),32+p.EyeY));
                d.PushTransform(new RotateTransform(p.Roll));
                if(look[8]!=0 && i is not (>=162 and <=167) && i is not (>=99 and <=102) && i!=119)
                {
                    d.PushTransform(new ScaleTransform(.87,.85));
                    Glasses(d,look[8],side);d.Pop();
                }
                if(!side && look[9] is 1 or 4 or 5)
                {
                    string shade=look[9]==4?"ffe370":Swatch[look[7]];
                    if(look[9]==1){Px.Box(d,shade,-52,-26,22,5);Px.Box(d,"fff7ee",-50,-25,13,1);}
                    if(look[9]==4)Px.Spark(d,-39,14,6,shade);
                    if(look[9]==5){for(int a=0;a<6;a++)Px.Disc(d,"ffbde1",-42+Math.Cos(a*1.047)*6,-34+Math.Sin(a*1.047)*6,4);Px.Disc(d,"ffe594",-42,-34,4);}
                }
                d.Pop();d.Pop();
            }
        }
        var result=new RenderTargetBitmap(240,222,96,96,PixelFormats.Pbgra32);
        result.Render(visual);result.Freeze();return result;
    }
    private static void Hat(DrawingContext d,int type,string c,bool side)
    {
        const string ink="331f37";
        d.PushTransform(new TranslateTransform(0,0));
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
        if(!side)Px.Line(d,color,-4,-3,4,-3,3);Px.Line(d,color,-39,-6,-49,-10,3);
        if(!side)Px.Line(d,color,36,-6,43,-10,3);
    }
}
