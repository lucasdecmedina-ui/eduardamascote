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
    internal static readonly ImageSource[] Base=new ImageSource[96];
    internal static readonly string[] Sheets={"Movimentos.png","Brincadeiras.png","Reacoes.png","Cotidiano.png"};
    internal static string Bundle=>Path.Combine(AppContext.BaseDirectory,"Cartelas");
    private static readonly byte[][] Samples=new byte[4][];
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
        if(image.PixelWidth==1536 && image.PixelHeight==1024 ||
            image.PixelWidth==1920 && image.PixelHeight==1972)return true;
        if(image.PixelWidth!=1086 || image.PixelHeight!=1448)return false;
        var bytes=Sample(image);
        return Samples.Any(s=>s!=null && s.SequenceEqual(bytes));
    }
    internal static void Load()
    {
        Glide.Load();
        Catalog.Load();Doll.Load();
        for(int s=0;s<Sheets.Length;s++)
        {
            string name=Sheets[s];
            using Stream data=typeof(Extras).Assembly.GetManifestResourceStream(name)??File.OpenRead(Path.Combine(Bundle,name));
            var png=Atlas.Read(data);
            if(png.PixelWidth!=1086 || png.PixelHeight!=1448)throw new InvalidDataException(name);
            Samples[s]=Sample(png);
            var image=new FormatConvertedBitmap(png,PixelFormats.Pbgra32,null,0);
            var source=new byte[1086*1448*4]; image.CopyPixels(source,1086*4,0);
            for(int n=s*48;n<(s+1)*48;n++)
            {
                var p=Poses.Map[n];
                var px=new byte[240*190*4];
                for(int row=0;row<p.H;row++)
                    Buffer.BlockCopy(source,((p.Y+row)*1086+p.X)*4,px,((p.Top+row)*240+p.Left)*4,p.W*4);
                var frame=BitmapSource.Create(240,190,96,96,PixelFormats.Pbgra32,null,px,960);
                frame.Freeze();
                (n<96?Base:Frames)[n%96]=frame;
            }
        }
    }

    internal static string Folder=>Path.Combine(Album.Art,"3.6");
    internal static void Organize()
    {
        foreach(string dir in new[]{Folder,Bundle})
        foreach(string name in Sheets.Append(Glide.Name).Concat(Catalog.Files).Concat(Doll.Sheets).Append("Modular.png").Concat(Modular.Files))
        {
            try
            {
                Directory.CreateDirectory(dir);
                string file=Path.Combine(dir,name);
                if(File.Exists(file))continue;
                using var input=typeof(Extras).Assembly.GetManifestResourceStream(name);
                if(input==null)continue;
                using var dest=new FileStream(file,FileMode.CreateNew,FileAccess.Write);
                input.CopyTo(dest);
            }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException){ }
        }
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
