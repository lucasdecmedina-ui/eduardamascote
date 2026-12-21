using System;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace EduardaMascote;

// One atlas per family. The small tiles are cached independently of clothing
// combinations. Dye only the fabric; retain high contrast prints and stitching.
internal static class Catalog
{
    internal static readonly string[] Files={"Blusas.png","Cintura.png","Calcados.png","Acessorios.png"};
    private static readonly int[] Tops={0,1,2,3,4,5,6,7,8,9,10,11,12,15,16,17,18,19,13,14};
    private static readonly int[] Bottoms={8,9,0,1,2,6,10,11,12,13,3,4,5,7,14,15};
    private static readonly int[] Dyes={0,14,0,5,14,0,7,2,0,14,2,0,0,4,14,14,0,4,0,2,0,14,14,0,6,0,6,2,0,0,6,6,6,0,14,2,0,1,0,2,0,0,0,14,10,2,0,0,0,2,0,0,14,0,10,1,0,0,0,0};
    internal static readonly int[][] Featured={
        new[]{10,2,3,0,5,0,0,0,0,0,0,0},
        new[]{11,0,8,6,2,0,0,0,0,0,0,0},
        new[]{6,7,6,6,3,2,0,0,0,0,0,0},
        new[]{1,14,4,14,11,0,0,0,0,0,0,0}
    };
    static readonly Tile[] Tiles=new Tile[60];
    static readonly Dictionary<(int,int),Tile> Dyed=new();
    internal static int Index(int part,int id)=>part switch
    {
        0=>Tops[id],2=>20+Bottoms[id],4=>36+id,6 when id>0=>47+id,10 when id>0=>54+id,_=>-1
    };
    internal static int Default(int part,int id)
    {
        int index=Index(part,id);return index<0?0:Dyes[index];
    }
    internal static Tile Get(int part,int id,int shade)
    {
        int n=Index(part,id);var original=Tiles[n];
        if(Dyes[n]==shade)return original;
        if(!Dyed.TryGetValue((n,shade),out var tile))
        {
            if(Dyed.Count>=100)Dyed.Clear();
            Dyed[(n,shade)]=tile=original.Dye(n,Dyes[n],Px.Ink(Wardrobe.Swatch[shade]).Color);
        }
        return tile;
    }
    internal static Tile? Thumb(int part,int id)
    {
        int n=Index(part,id);return n<0?null:Tiles[n];
    }
    internal static void Load()
    {
        int n=0;
        for(int k=0;k<4;k++)
        {
            using var data=typeof(Catalog).Assembly.GetManifestResourceStream(Files[k])??throw new InvalidDataException(Files[k]);
            var png=Atlas.Read(data);
            int w=png.PixelWidth,h=png.PixelHeight,cols=k==0?5:4,rows=k<2?4:3;
            var source=new FormatConvertedBitmap(png,PixelFormats.Pbgra32,null,0);
            var ink=new byte[4*w*h];source.CopyPixels(ink,w*4,0);
            int[] topX={0,293,565,837,1112,1402},topY={0,283,548,812,1122};
            for(int j=0;j<rows;j++)
            for(int i=0;i<cols;i++)
            {
                int x0=k==0?topX[i]:w*i/cols,x1=k==0?topX[i+1]:w*(i+1)/cols;
                int y0=k==0?topY[j]:h*j/rows,y1=k==0?topY[j+1]:h*(j+1)/rows;
                if(k==0&&j==2){int[] cuts={0,307,555,820,1130,1402};x0=cuts[i];x1=cuts[i+1];}
                int l=x1,r=x0,t=y1,b=y0;
                for(int y=y0;y<y1;y++)
                for(int x=x0;x<x1;x++)
                {
                    if(ink[(y*w+x)*4+3]<148)continue;
                    l=Math.Min(l,x);r=Math.Max(r,x);t=Math.Min(t,y);b=Math.Max(b,y);
                }
                if(r-l<70||b-t<70)throw new InvalidDataException($"Peça {n}");
                var crop=new CroppedBitmap(source,new Int32Rect(l,t,r-l+1,b-t+1));
                Tiles[n++]=new Tile(crop);
            }
        }
        // Use the twelve approved thumbnails in the desktop and phone pickers.
        using var stream=typeof(Catalog).Assembly.GetManifestResourceStream("Modular.png")!;
        var sheet=Atlas.Read(stream);
        Int32Rect[] crops={
            new(42,90,316,265),new(393,89,316,268),new(739,79,325,273),new(1093,92,315,263),
            new(20,447,353,230),new(392,386,314,363),new(732,383,337,370),new(1069,448,357,227),
            new(30,813,329,233),new(387,769,315,278),new(730,809,342,236),new(1080,801,339,239)
        };
        for(int k=0;k<crops.Length;k++){
            int idx=Index(2*(k/4),Modular.Styles[k/4][k%4]);
            Tiles[idx]=new Tile(new CroppedBitmap(sheet,crops[k]));
        }
    }
    internal sealed class Tile
    {
        const int Size=84;
        internal readonly BitmapSource Art;
        internal readonly double Ratio;
        readonly byte[] px;
        internal Tile(BitmapSource source)
        {
            Ratio=(double)source.PixelWidth/source.PixelHeight;
            var visual=new DrawingVisual();
            RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);
            using(var d=visual.RenderOpen())d.DrawImage(source,new Rect(0,0,Size,Size));
            var bmp=new RenderTargetBitmap(Size,Size,96,96,PixelFormats.Pbgra32);
            bmp.Render(visual);bmp.Freeze();Art=bmp;px=new byte[Size*Size*4];bmp.CopyPixels(px,Size*4,0);
        }
        Tile(byte[] pixels,double ratio)
        {
            px=pixels;Ratio=ratio;
            Art=BitmapSource.Create(Size,Size,96,96,PixelFormats.Pbgra32,null,px,Size*4);
            Art.Freeze();
        }
        internal Rect Fit(double cx,double cy,double box)
        {
            double w=box*Math.Min(1,Ratio),h=box*Math.Min(1,1/Ratio);
            return new Rect(cx-w/2,cy-h/2,w,h);
        }
        internal Tile Dye(int n,int original,Color tint)
        {
            byte[] buf=(byte[])px.Clone();
            double mid=original switch{0=>54,1=>210,2=>166,4=>93,5=>162,6=>96,7=>180,10=>156,_=>86};
            for(int i=0;i<buf.Length;i+=4)
            {
                int r=px[i+2],g=px[i+1],b=px[i],a=px[i+3];
                double y=.30*r+.54*g+.16*b;
                if(a<120 || y<29 || (original!=1&&y>207) || (original==0 && (Math.Max(r,b)-g>46 || y>145))
                    || (original==6 && r>b+5) || (original==2 && y<85)
                    || (original==14 && r<g+34) || (n==58 && r>140))continue;
                double value=y/mid;
                double blend=Math.Min(1,(y-27)/14);
                byte Adjust(int c,int keep)
                {
                    double dyed=c*Math.Min(1,value)+(value>1?(255-c)*Math.Min(.75,(value-1)*.57):0);
                    return (byte)Math.Clamp(keep*(1-blend)+blend*dyed,0,a);
                }
                buf[i]=Adjust(tint.B,b);buf[i+1]=Adjust(tint.G,g);buf[i+2]=Adjust(tint.R,r);
            }
            return new Tile(buf,Ratio);
        }
        // UVs correspond to an untrimmed garment. Adjacent pixels are sampled
        // together so seams survive at desktop scale without shimmer.
        internal bool Paint(byte[] output,int at,double u,double v,double light=1)
        {
            if(u<0||v<0||u>1||v>1)return false;
            int x=(int)(u*(Size-2)),y=(int)(v*(Size-2));
            int offset=(x+y*Size)*4;
            int Value(int c){int m=offset+c;return (px[m]+px[m+4]+px[m+Size*4]+px[m+Size*4+4]+2)/4;}
            int a=Value(3);if(a<70)return false;
            for(int c=0;c<3;c++)output[at+c]=(byte)Math.Min(255,Value(c)*light*255/a);
            output[at+3]=255;return true;
        }
    }

    private static string? atlas;
    internal static string Miniatures()
    {
        if(atlas!=null)return atlas;
        const int s=44;
        var visual=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);
        using(var d=visual.RenderOpen())
        {
            for(int n=0;n<Tiles.Length;n++)
            {
                var tile=Tiles[n];
                d.DrawImage(tile.Art,tile.Fit((n%10+.5)*s,(n/10+.5)*s,s-4));
            }
        }
        var bmp=new RenderTargetBitmap(s*10,s*6,96,96,PixelFormats.Pbgra32);
        bmp.Render(visual);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
        using var stream=new MemoryStream();encoder.Save(stream);
        return atlas=Convert.ToBase64String(stream.ToArray());
    }
}
