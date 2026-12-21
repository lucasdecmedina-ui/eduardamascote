using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace EduardaMascote;

internal static class LookTests
{
    private static readonly int[][] Fits={
        new[]{10,3,3,15,10,0,5,3,1,0,3,1}, // Y2K, pleats
        new[]{15,2,0,0,7,0,0,1,0,0,2,0},  // check dress
        new[]{7,4,7,6,5,1,1,5,0,0,0,0},   // tube and jeans
        new[]{6,6,8,8,3,0,0,0,0,0,0,0},
        new[]{16,14,0,0,6,0,0,2,0,0,4,0}
    };
    internal static void Check()
    {
        if(Wardrobe.Normalize(new int[10]).Length!=12 || Wardrobe.Valid(new int[11]))throw new Exception("legacy looks");
        for(int k=0;k<12;k++)
        {
            var look=new int[12];look[k]=Wardrobe.Limits[k];
            if(Wardrobe.Valid(look))throw new Exception("range check");
        }
        var wardrobe=new Wardrobe();
        if(Catalog.Miniatures().Length is <10000 or >380000)throw new Exception("miniature size");
        foreach(int[] suit in Fits.Concat(Catalog.Featured))
        {
            wardrobe.Set(suit,false);
            for(int i=0;i<216;i++)
            {
                if(i is >=120 and <132)continue;
                var src=i<96?Extras.Base[i]:i<192?Extras.Frames[i-96]:Glide.Frames[i-192];
                var rendered=(BitmapSource)wardrobe.Frame(src,i);
                if(rendered.PixelWidth!=240||rendered.PixelHeight!=222)throw new Exception("dimensions "+i);
                var original=new byte[240*190*4];var result=new byte[original.Length];
                ((BitmapSource)src).CopyPixels(original,960,0);
                rendered.CopyPixels(new Int32Rect(0,32,240,190),result,960,0);
                if(suit[6]==0 && suit[8]==0 && suit[9]==0)
                {
                    int end=(Poses.Map[i].EyeY+15)*960;
                    if(!original.AsSpan(0,end).SequenceEqual(result.AsSpan(0,end)))throw new Exception("face affected "+i);
                }
                if(i is 0 or 8 or 37 or 47 or 74 or 183 or 199)
                {
                    using var bytes=new MemoryStream(Wardrobe.Preview(src,suit,i));
                    var copy=Atlas.Read(bytes);
                    var pixels=new byte[result.Length];
                    new FormatConvertedBitmap(copy,PixelFormats.Pbgra32,null,0).CopyPixels(new Int32Rect(0,32,240,190),pixels,960,0);
                    if(pixels.Where((v,j)=>Math.Abs(v-result[j])>2).Any())throw new Exception("preview differs "+i);
                }
                if(i==0&&!original.Where((v,j)=>j>960*104&&j%4!=3&&Math.Abs(v-result[j])>=24).Any())
                    throw new Exception("outfit unchanged");
            }
        }
        for(int k=0;k<12;k++)
        for(int v=0;v<Wardrobe.Limits[k];v++)
        {
            var look=new int[12];look[k]=v;
            if(Wardrobe.Preview(Extras.Base[0],look).Length<500)throw new Exception("empty preview");
        }
        // In frame 14 the back foot is nearly vertical. Changing just the shoes
        // must not dye the middle of the calf between the shoe and the knee.
        var stride=(BitmapSource)Extras.Base[14];
        wardrobe.Set(new[]{0,0,0,0,1,14,0,0,0,0,0,0},false);
        var styled=(BitmapSource)wardrobe.Frame(stride,14);
        byte[] before=new byte[80],after=new byte[80];
        int shin=Poses.Map[14].Waist+17;
        stride.CopyPixels(new Int32Rect(87,shin,5,4),before,20,0);
        styled.CopyPixels(new Int32Rect(87,shin+32,5,4),after,20,0);
        if(!before.SequenceEqual(after))throw new Exception("shoe clipped into shin");
        Sheet();
    }

    private static void Sheet()
    {
        int[] poses={0,8,14,37,47,74,145,168,183,199};
        var outfits=Catalog.Featured.Concat(Fits).ToArray();
        int w=poses.Length*168,h=outfits.Length*203;
        var sheet=new DrawingVisual();
        var wardrobe=new Wardrobe();
        using(var d=sheet.RenderOpen())
        {
            d.DrawRectangle(Px.Ink("efdbe5"),null,new Rect(0,0,w,h));
            for(int y=0;y<outfits.Length;y++)
            {
                wardrobe.Set(outfits[y],false);
                for(int x=0;x<poses.Length;x++)
                {
                    int i=poses[x];
                    var src=i<96?Extras.Base[i]:i<192?Extras.Frames[i-96]:Glide.Frames[i-192];
                    d.DrawImage(wardrobe.Frame(src,i),new Rect(x*168-24,y*203,216,199.8));
                }
            }
        }
        var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        bmp.Render(sheet);
        var encoder=new JpegBitmapEncoder{QualityLevel=91};
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        using var stream=File.Create("looks.jpg");encoder.Save(stream);
    }
}
