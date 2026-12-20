using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace EduardaMascote;

internal static class Extras
{
    internal static readonly ImageSource[] Frames=new ImageSource[96];
    // Unique boundaries for each strip, since every pose has a different silhouette.
    private static readonly int[][] Cuts={
        new[]{4,185,362,544,724,902,1086},new[]{5,182,360,536,720,904,1086},
        new[]{5,175,351,528,716,900,1086},new[]{5,175,352,530,702,892,1086},
        new[]{5,178,355,540,727,905,1086},new[]{5,178,355,540,727,905,1086},
        new[]{5,177,346,525,714,907,1086},new[]{5,172,358,535,723,902,1086},
        new[]{5,183,356,545,719,899,1086},new[]{5,178,361,541,721,901,1086},
        new[]{5,180,360,545,725,904,1086},new[]{5,181,366,539,724,901,1086},
        new[]{5,177,355,544,719,901,1086},new[]{5,184,366,545,723,912,1086},
        new[]{5,177,367,538,732,910,1086},new[]{5,175,365,530,721,905,1086}
    };
    private static readonly int[] Y1={0,197,390,589,803,941,1075,1264,1448};
    private static readonly int[] Y2={0,185,368,553,745,913,1093,1276,1448};
    private static readonly int[] FloorA={186,190,185,189,190,189,384,383,382,383,383,383,582,582,582,582,582,582,785,785,785,785,785,785,921,921,921,921,921,921,1065,1065,1065,1065,1065,1065,1259,1259,1259,1259,1259,1259,1446,1446,1446,1446,1446,1446};
    private static readonly int[] FloorB={180,180,180,180,180,180,361,361,361,361,361,361,549,549,549,549,549,549,736,736,736,736,736,736,906,906,906,906,906,906,1088,1088,1088,1088,1088,1088,1270,1270,1270,1270,1270,1270,1446,1446,1446,1446,1446,1446};
    private static readonly int[] AnchorA={107,293,472,635,810,990,106,267,425,599,776,960,98,266,447,625,806,984,97,267,452,626,810,988,92,266,446,634,813,995,92,266,446,634,813,995,90,272,447,617,798,993,96,257,434,625,809,993};
    private static readonly int[] AnchorB={103,282,466,646,827,1005,98,277,460,640,823,1005,99,277,463,646,829,1008,100,284,463,648,827,1005,104,286,463,644,830,1009,95,275,457,644,821,1001,101,280,462,646,819,1000,88,274,441,638,812,1001};
    internal static string Bundle=>Path.Combine(AppContext.BaseDirectory,"Cartelas");
    private static readonly byte[][] Samples=new byte[2][];
    private static byte[] Sample(BitmapSource image)
    {
        // Compare the same pixel strips even if the PNG was renamed or re-encoded.
        var bgra=new FormatConvertedBitmap(image,PixelFormats.Pbgra32,null,0);
        int stride=4*image.PixelWidth;
        var bytes=new byte[stride*8];
        for(int i=0;i<8;i++)
            bgra.CopyPixels(new Int32Rect(0,80+i*180,image.PixelWidth,1),bytes,stride,i*stride);
        return bytes;
    }
    internal static bool IsEmbeddedArt(BitmapSource image)
    {
        if(image.PixelWidth!=1086 || image.PixelHeight!=1448)return false;
        var bytes=Sample(image);
        return Samples.Any(s=>s!=null && s.SequenceEqual(bytes));
    }
    internal static void Load()
    {
        for(int s=0;s<2;s++)
        {
            string name=s==0?"Reacoes.png":"Cotidiano.png";
            var disk=Path.Combine(Bundle,name);
            using Stream data=typeof(Extras).Assembly.GetManifestResourceStream(name)??File.OpenRead(disk);
            var png=Atlas.Read(data);
            if(png.PixelWidth!=1086 || png.PixelHeight!=1448) throw new InvalidDataException(name);
            Samples[s]=Sample(png);
            var boundaries=s==0?Y1:Y2;
            for(int i=0;i<48;i++)
            {
                int row=i/6,col=i%6,top=boundaries[row],bottom=boundaries[row+1];
                int floor=(s==0?FloorA:FloorB)[i],pin=(s==0?AnchorA:AnchorB)[i];
                int[] xs=Cuts[s*8+row];int x=xs[col],width=xs[col+1]-x;
                var crop=new CroppedBitmap(png,new Int32Rect(x,top,width,bottom-top));
                crop.Freeze();
                var group=new DrawingGroup();
                using(var ctx=group.Open())
                {
                    ctx.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,240,190));
                    double k=Math.Min(1,187.0/(floor-top));
                    ctx.PushClip(new RectangleGeometry(new Rect(0,0,240,190)));
                    ctx.DrawImage(crop,new Rect(120+(x-pin)*k,187-(floor-top)*k,width*k,(bottom-top)*k));
                    ctx.Pop();
                }
                var result=new DrawingImage(group);result.Freeze();
                Frames[s*48+i]=result;
            }
        }
    }
    internal static void Organize()
    {
        try
        {
            Directory.CreateDirectory(Album.Art);Directory.CreateDirectory(Bundle);
            foreach(var file in new[]{"Reacoes.png","Cotidiano.png"})
            {
                var local=Path.Combine(Album.Art,file);
                var portable=Path.Combine(Bundle,file);
                foreach(var target in new[]{local,portable})
                {
                    if(File.Exists(target))continue;
                    using var src=typeof(Extras).Assembly.GetManifestResourceStream(file);
                    if(src==null)continue;
                    using var dest=new FileStream(target,FileMode.CreateNew,FileAccess.Write);
                    src.CopyTo(dest);
                }
            }
            foreach(int n in new[]{96,1,2,12})
            {
                var path=Path.Combine(Album.Art,Album.Name(n));
                var target=Path.Combine(Bundle,Album.Name(n));
                if(File.Exists(path)&&!File.Exists(target))File.Copy(path,target);
            }
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){ /* portable copies are optional */ }
    }
    internal static int Phase(double t,int ms,params int[] list) => list[(int)(t*1000/ms)%list.Length];
    internal static int Pick(Mood m,double t,int original,bool rude,bool dizzy)
    {
        if(m==Mood.Drag) return dizzy ? Phase(t,155,99,100,101,100):Phase(t,115,96,97,98,97);
        if(m==Mood.Grumpy && rude)return t>=.86 ? 119:t<.13 ? 116:t<.26?117:Phase(t-.26,280,117,118,118,117);
        if(m==Mood.Grumpy)return t<.14?114:t<.35?115:t<.63?116:108;
        return m switch
        {
            Mood.Rainbow=> t<.33?102:t<.62?103:t<.89?104:t<2.55?Phase(t,99,105,106):107,
            Mood.Reply=> t<.29?108:t<.53?109:t<1.14?110:t<1.51?111:t<4.13?Phase(t,325,112,113,113):110,
            Mood.Rescue=> t<1.56?132:t<1.92?133:t<2.4?134:t<2.99?135:t<3.22?136:t<3.66?137:t<3.86?138:t<4.82?Phase(t-3.86,106,139,140,139,138):t<5.82?141:t<6.14?142:143,
            Mood.Noodles=>t<.59?144:t<5.7?Phase(t-.59,422,145,146,147,147,148,148):149,
            Mood.Cry=>t<.6?150:t<1.13?151:t<2.76?Phase(t,280,152,153,153):t<3.61?154:155,
            Mood.Makeup=>t<.63?156:t<1.32?157:t<2.75?Phase(t,350,158,157):t<3.81?159:t<4.8?160:161,
            Mood.Boss=>t<.52?162:t<.86?163:t<1.14?164:t<1.78?165:t<2.67?166:167,
            Mood.Scroll=>Phase(t,518,168,168,169,170,171,172,171,169,173,173,169,168),
            Mood.Selfie=> t<.73?174:t<1.73?175:t<2.72?176:t<3.66?177:t<4.52?178:179,
            Mood.Wave=>t<.21?180:Phase(t-.21,175,181,182,183,184,185,183,182,183,185),
            Mood.Stretch=>Math.Min(191,186+(int)(t/.47)),
            _=>original
        };
    }
}
