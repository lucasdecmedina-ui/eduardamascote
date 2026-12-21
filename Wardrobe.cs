using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace EduardaMascote;

internal sealed partial class Wardrobe
{
    // Each pair describes a model and its dye. All rendering is local and cached by pose.
    internal static readonly string[] Swatch={"292733","fff0dc","fa94ba","c63364","894ca1","b498fc","3a6fae","80cff4","26785f","9cdb91","ffbf49","f47740","81523e","aab3c4","df323b","162652"};
    internal static readonly int[] Limits={20,16,16,16,12,16,8,16,6,6,6,16};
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
        if(Plain&&!Doll.BuiltIn(src,i))return src;
        if(!rendered.TryGetValue(i,out var result)) rendered[i]=result=Draw(src,i,Current);
        return result;
    }
    internal static byte[] Preview(ImageSource src,int[] look,int pose=0,int zoom=1)
    {
        var bmp=zoom==2&&Doll.BuiltIn(src,pose)?Doll.Render(pose,Normalize(look),2):Draw(src,pose,Normalize(look));
        if(pose==201 && Doll.BuiltIn(src,pose))bmp=Effects.WithLeaf(bmp,zoom);
        var enc=new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(bmp));
        using var bytes=new MemoryStream();enc.Save(bytes);
        return bytes.ToArray();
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
        104 or 105 or 106=>x>24&&y<12,110=>x>=-4 && y<9,
        111 or 112 or 113=>x>16 && y<4,134 or 135 or 136 or 137=>x>7 && y< -6,
        144=>x>=-4 && x<=40 && y>=-22 && y<31,
        145=>x>=-2 && x<=36 && y>=-19 && y<31,
        146 or 147 or 148=>x>=0 && x<=40 && y>=-19 && y<31,
        >=156 and <=161=>x> -1 && y<4,162 or 163=>x> -9 && y<9,
        >=168 and <=173=>x>=1 && x<33 && y> -27 && y<7,179=>x>=-5 && y<8,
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
            if(cross>1.27 || depth>2*Height+4 || depth< -31)return (1000,-99,0);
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
        27 => (new Foot(-18,37,1,0,16,9),new Foot(19,17,1,0,16,9)),
        28 => (new Foot(-17,35,1,0,16,9),new Foot(15,35,1,0,16,9)),
        42 => (new Foot(-14,39,1,0,15,9),new Foot(12,39,1,0,15,9)),
        47 => (new Foot(-3,39,1,0,16,9),new Foot(26,39,1,0,16,9)),
        60 => (new Foot(-8,34,1,0,16,9),new Foot(20,34,1,0,16,9)),
        69 => (new Foot(-10,35,1,0,14,9),new Foot(12,35,1,0,14,9)),
        72 => (new Foot(-25,37,1,0,16,9),new Foot(18,37,1,0,16,9)),
        73 => (new Foot(-27,35,1,0,16,9),new Foot(17,35,1,0,16,9)),
        75 => (new Foot(-19,35,1,0,16,9),new Foot(19,35,1,0,16,9)),
        80 => (new Foot(-8,34,1,0,16,9),new Foot(21,34,1,0,16,9)),
        82 => (new Foot(-18,34,1,0,16,9),new Foot(9,34,1,0,16,9)),
        84 => (new Foot(-17,35,1,0,16,9),new Foot(18,35,1,0,16,9)),
        86 => (new Foot(-10,35,1,0,16,9),new Foot(23,35,1,0,16,9)),
        88 => (new Foot(-24,33,1,0,16,9),new Foot(15,33,1,0,16,9)),
        89 => (new Foot(-23,34,1,0,16,9),new Foot(19,34,1,0,16,9)),
        95 => (new Foot(-19,40,1,0,16,9),new Foot(26,40,1,0,16,9)),
        103 => (new Foot(-9,39,1,0,16,9),new Foot(20,39,1,0,16,9)),
        104 => (new Foot(-16,35,1,0,16,9),new Foot(23,35,1,0,16,9)),
        105 => (new Foot(-13,35,1,0,15,9),new Foot(13,35,1,0,15,9)),
        106 => (new Foot(-12,35,1,0,16,9),new Foot(15,35,1,0,16,9)),
        108 => (new Foot(-17,39,1,0,16,9),new Foot(17,39,1,0,16,9)),
        109 => (new Foot(-18,40,1,0,16,9),new Foot(16,40,1,0,16,9)),
        110 => (new Foot(-18,40,1,0,16,9),new Foot(13,40,1,0,16,9)),
        111 => (new Foot(-18,40,1,0,16,9),new Foot(18,40,1,0,16,9)),
        112 => (new Foot(-15,40,1,0,16,9),new Foot(18,40,1,0,16,9)),
        114 => (new Foot(-18,40,1,0,16,9),new Foot(14,40,1,0,16,9)),
        116 => (new Foot(-14,43,1,0,16,9),new Foot(17,43,1,0,16,9)),
        117 => (new Foot(-15,40,1,0,16,9),new Foot(20,40,1,0,16,9)),
        118 => (new Foot(-16,41,1,0,16,9),new Foot(16,41,1,0,16,9)),
        132 => (new Foot(-17,40,1,0,16,9),new Foot(18,40,1,0,16,9)),
        133 => (new Foot(-17,40,1,0,16,9),new Foot(17,40,1,0,16,9)),
        134 => (new Foot(-15,40,1,0,16,9),new Foot(16,40,1,0,16,9)),
        135 => (new Foot(-18,39,1,0,16,9),new Foot(20,39,1,0,16,9)),
        136 => (new Foot(-14,40,1,0,16,9),new Foot(25,40,1,0,16,9)),
        137 => (new Foot(-13,39,1,0,16,9),new Foot(24,39,1,0,16,9)),
        138 => (new Foot(-16,38,1,0,16,9),new Foot(17,38,1,0,16,9)),
        139 => (new Foot(-13,40,1,0,16,9),new Foot(19,40,1,0,16,9)),
        140 => (new Foot(-16,40,1,0,16,9),new Foot(17,40,1,0,16,9)),
        141 => (new Foot(-13,40,1,0,16,9),new Foot(22,40,1,0,16,9)),
        142 => (new Foot(-11,40,1,0,16,9),new Foot(17,40,1,0,16,9)),
        143 => (new Foot(-16,39,1,0,16,9),new Foot(16,39,1,0,16,9)),
        158 => (new Foot(-10,33,1,0,16,9),new Foot(20,33,1,0,16,9)),
        159 => (new Foot(-8,33,1,0,16,9),new Foot(23,33,1,0,16,9)),
        160 => (new Foot(-8,33,1,0,16,9),new Foot(22,33,1,0,16,9)),
        161 => (new Foot(-9,33,1,0,16,9),new Foot(21,33,1,0,16,9)),
        163 => (new Foot(-10,36,1,0,16,9),new Foot(19,36,1,0,16,9)),
        165 => (new Foot(-15,35,1,0,16,9),new Foot(16,35,1,0,16,9)),
        166 => (new Foot(-11,34,1,0,16,9),new Foot(21,34,1,0,16,9)),
        176 => (new Foot(-10,33,1,0,16,9),new Foot(21,33,1,0,16,9)),
        179 => (new Foot(-10,33,1,0,16,9),new Foot(22,33,1,0,16,9)),
        182 => (new Foot(-9,33,1,0,16,9),new Foot(21,33,1,0,16,9)),
        188 => (new Foot(-17,33,1,0,16,9),new Foot(18,33,1,0,16,9)),
        189 => (new Foot(-12,39,1,0,16,9),new Foot(19,39,1,0,16,9)),
        _=>default
    };

    private static BitmapSource Draw(ImageSource src,int i,int[] look)
    {
        if(Doll.BuiltIn(src,i))return Doll.Render(i,look);
        return Classic(src,i,look);
    }
    internal static BitmapSource Classic(ImageSource src,int i,int[] look,int zoom=1)
    {
        var p=Poses.Map[i];
        bool side=i is (>=6 and <18) or 119;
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
        bool clothes=look[0]!=0||look[1]!=0||look[2]!=0||look[3]!=0||look[4]!=0||look[5]!=0||look[9]==3||look[10]!=0;
        bool fitted=clothes && Doll.BuiltIn(src,i) && !Doll.Articulated;
        bool dress=look[0] is >=13 and <=17;
        bool top=fitted && Modular.Id(0,look[0])>=0;
        bool leg=fitted && !dress && Modular.Id(2,look[2])>=0;
        bool shoe=fitted && Modular.Id(4,look[4])>=0;
        if(clothes){
            // A wardrobe can mix fitted and traditional pieces. Never let the
            // old artist paint a slot that's already got a registered sprite.
            var legacy=(int[])look.Clone();
            if(top)legacy[0]=legacy[1]=0;
            if(leg)legacy[2]=legacy[3]=legacy[10]=legacy[11]=0;
            if(shoe)legacy[4]=legacy[5]=0;
            if(legacy.Take(6).Any(x=>x!=0)||legacy[9]==3||legacy[10]!=0)
                DressLayers(i,p,legacy,original,pix);
            if(top)Modular.Paint(i,0,look,pix);
            if(leg)Modular.Paint(i,2,look,pix);
            if(shoe)Modular.Paint(i,4,look,pix);
        }
        var body=BitmapSource.Create(240,190,96,96,PixelFormats.Pbgra32,null,pix,960);
        var visual=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);
        using(var d=visual.RenderOpen())
        {
            d.PushTransform(new ScaleTransform(zoom,zoom));
            d.DrawImage(body,new Rect(0,32,240,190));
            if(clothes && !shoe && LooseShoes(i,look)) Footwear(d,i,p,look,original);
            if(i!=41)
            {
                if(look[6]!=0 && i is not (>=99 and <=102))
                {
                    d.PushTransform(new TranslateTransform(p.CrownX,32+p.CrownY+11));
                    d.PushTransform(new RotateTransform(p.Roll*.36));
                    Hat(d,look[6],look[7],side);
                    d.Pop();d.Pop();
                }
                d.PushTransform(new TranslateTransform(p.EyeX+(side?16:0),32+p.EyeY));
                d.PushTransform(new RotateTransform(Math.Abs(p.Roll)<=8 ? 0:p.Roll-Math.Sign(p.Roll)*6));
                if(look[8]!=0 && i is not (>=162 and <=167) && i is not (>=99 and <=102) && i!=119)
                {
                    d.PushTransform(new ScaleTransform(.84,.79));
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
            d.Pop();
        }
        var result=new RenderTargetBitmap(240*zoom,222*zoom,96,96,PixelFormats.Pbgra32);
        result.Render(visual);result.Freeze();return result;
    }
    private static void Hat(DrawingContext d,int type,int shade,bool side)
    {
        (int w,int h,int left,int top)=type switch{
            1=>(128,66,-54,-36),2=>(117,64,-58,-36),3=>(143,58,-77,-36),
            4=>(112,63,-55,-38),5=>(56,44,-49,-37),
            6=>(131,98,-63,-20),_=>(70,43,-35,-40)
        };
        var tile=Catalog.Get(6,type,shade);
        d.DrawImage(tile.Art,new Rect(left+(side?5:0),top,w,h));
    }
    private static void Glasses(DrawingContext d,int type,bool side)
    {
        string color=type switch {2=>"dfa252",3=>"da4b85",5=>"ba90f7",_=>"282235"};
        bool dark=type>=4;
        var line=new Pen(Px.Ink(color),type>=4?2.7:2.1);
        foreach(int x in new[]{-19,19})
        {
            if(side && x>0)continue;
            var lens=dark?Px.Ink("272338"):null;
            if(type==1||type==2)d.DrawEllipse(lens,line,new Point(x,0),16,15);
            else d.DrawRoundedRectangle(lens,line,new Rect(x-17,-12,34,25),8,8);
            if(dark)Px.Line(d,"d3cde9",x-10,0,x-5,-6,2);
        }
        if(!side)Px.Line(d,color,-4,-3,4,-3,2);
        Px.Line(d,color,-34,-4,-49,1,2);
        if(!side)Px.Line(d,color,34,-4,37,-5,2);
    }
}
