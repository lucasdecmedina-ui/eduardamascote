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
        if(Doll.Articulated)throw new Exception("The illustrated chibi must be the default");
        var wardrobe=new Wardrobe();
        var bare=new Wardrobe();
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
                ((BitmapSource)bare.Frame(src,i)).CopyPixels(new Int32Rect(0,32,240,190),original,960,0);
                rendered.CopyPixels(new Int32Rect(0,32,240,190),result,960,0);
                var sourcePixels=new byte[original.Length];
                ((BitmapSource)src).CopyPixels(sourcePixels,960,0);
                if(!original.SequenceEqual(sourcePixels))throw new Exception("Original art changed "+i);
                if(suit[6]==0 && suit[8]==0 && suit[9]==0)
                {
                    int end=Math.Max(Poses.Map[i].EyeY+16,Poses.Map[i].Waist-38)*960;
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
        // Visibility of the glasses cannot change a pixel on the legs.
        var match=new[]{11,0,12,0,5,0,0,0,1,0,2,0};
        foreach(int frame in new[]{0,2,8,14,74,145,200,205})
        {
            var test=(int[])match.Clone();var wearing=Doll.Render(frame,test);
            test[8]=0;var without=Doll.Render(frame,test);
            var x=new byte[222*960];var y=new byte[x.Length];
            wearing.CopyPixels(x,960,0);without.CopyPixels(y,960,0);
            if(x.SequenceEqual(y)||!x.AsSpan(156*960).SequenceEqual(y.AsSpan(156*960)))
                throw new Exception("Óculos "+frame);
        }
        // A shoe change may only touch the ankle and the shoe.
        var blue=new[]{6,7,6,6,3,2,0,0,0,0,0,0};
        var blueOther=(int[])blue.Clone();blueOther[4]=5;
        foreach(int n in new[]{0,14,198,201,208})
        {
            byte[] x=new byte[222*960],y=new byte[x.Length];
            Doll.Render(n,blue).CopyPixels(x,960,0);Doll.Render(n,blueOther).CopyPixels(y,960,0);
            if(x.SequenceEqual(y)||!x.AsSpan(0,138*960).SequenceEqual(y.AsSpan(0,138*960)))throw new Exception("Calçado "+n);
        }
        foreach(int a in Enumerable.Range(0,4))
        foreach(int b in Enumerable.Range(0,4))
        foreach(int c in Enumerable.Range(0,4)){
            int[] mixed=Catalog.Featured[a].ToArray();
            Array.Copy(Catalog.Featured[b],2,mixed,2,2);
            Array.Copy(Catalog.Featured[c],4,mixed,4,2);
            if(!Modular.Complete(mixed))throw new Exception("Y2K");
            foreach(int n in new[]{0,7,37,77,201}){
                var source=n>=192?Glide.Frames[n-192]:Extras.Base[n];
                var bytes=Wardrobe.Preview(source,mixed,n);
                if(bytes.Length<1200)throw new Exception("preview "+n);
            }
        }
        Sheet(Catalog.Featured,new[]{0,7,37,77,47,183,201},"y2k.jpg");
        Sheet(new[]{match,blue}.Concat(Catalog.Featured).Concat(Fits.Take(2)).ToArray(),new[]{0,2,8,14,37,47,74,145,179,183,201,207},"looks.jpg");
        var clean=(int[])match.Clone();clean[8]=0;
        Sheet(new[]{new int[12],match,clean,blue},new[]{0,8,74,195,201,205},"prova.jpg",2);
        Sheet(new[]{new int[12],Catalog.Featured[0],blue,Catalog.Featured[3]},new[]{0,5,14,20,31,41,47,76,96,115,146,201},"vista.jpg");
        Sheet(new[]{new int[12],match,blue,Fits[1]},new[]{2,6,13,37,51,59,65,72,98,112,151,167,171,185,189},"poses.jpg");
        var shoes=Enumerable.Range(0,12).Select(k=>{
            var outfit=(int[])blue.Clone();
            outfit[4]=k;outfit[5]=Catalog.Default(4,k);
            if(k>=6){outfit[2]=3;outfit[3]=0;}
            return outfit;
        }).ToArray();
        Sheet(shoes,new[]{0,9,13,37,74,198,201,208},"shoes.jpg");
        var reference=Doll.Render(0,blue);
        byte[] classic=new byte[222*960],alt=new byte[classic.Length],again=new byte[classic.Length];
        reference.CopyPixels(classic,960,0);
        Doll.Articulated=true;
        try { Doll.Render(0,blue).CopyPixels(alt,960,0); }
        finally { Doll.Articulated=false; }
        Doll.Render(0,blue).CopyPixels(again,960,0);
        if(classic.SequenceEqual(alt)||!classic.SequenceEqual(again))throw new Exception("Style switch");
        // Inspect every foot in context at 100% on the same baseline.
        var view=new DrawingVisual();
        using(var d=view.RenderOpen())
        {
            d.DrawRectangle(Px.Ink("f6e8f1"),null,new Rect(0,0,12*138,17*71));
            for(int k=0;k<204;k++)
            {
                int index=k<120?k:k+12;
                var cut=new CroppedBitmap(Doll.Render(index,blue),new Int32Rect(51,151,138,71));
                d.DrawImage(cut,new Rect(k%12*138,k/12*71,138,71));
            }
        }
        var contact=new RenderTargetBitmap(12*138,17*71,96,96,PixelFormats.Pbgra32);
        contact.Render(view);MotionChecks.Save(contact,"pes.jpg");
    }

    private static void Sheet(int[][] outfits,int[] poses,string file,int zoom=1)
    {
        int cw=154*zoom,ch=222*zoom,w=poses.Length*cw,h=outfits.Length*ch;
        var sheet=new DrawingVisual();
        using(var d=sheet.RenderOpen())
        {
            d.DrawRectangle(Px.Ink("f6e8f1"),null,new Rect(0,0,w,h));
            for(int y=0;y<outfits.Length;y++)
            for(int x=0;x<poses.Length;x++)
                d.DrawImage(Doll.Render(poses[x],outfits[y],zoom),new Rect(x*cw-43*zoom,y*ch,240*zoom,ch));
        }
        var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        bmp.Render(sheet);
        var encoder=new JpegBitmapEncoder{QualityLevel=93};
        encoder.Frames.Add(BitmapFrame.Create(bmp));
        using var stream=File.Create(file);encoder.Save(stream);
    }
}
