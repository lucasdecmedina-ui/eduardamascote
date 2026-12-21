using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace EduardaMascote;

// Atlas columns refer to the same ordered frames as the original chibi.
// Store only the painted rectangle of each layer, and decode on first use.
internal static class Modular
{
    private const int W=160,H=116,Columns=12,Count=204;
    internal static readonly int[][] Styles={new[]{10,11,6,1},new[]{3,8,6,4},new[]{5,2,3,11}};
    internal static readonly string[] Names={"Estrela pop","Borboleta","Céu azul","Cereja"};
    internal static readonly string[] Files=Enumerable.Range(0,12).Select(i=>$"Y2K-{i:00}.png").ToArray();
    internal static int Id(int part,int model)
    {
        if(part is not (0 or 2 or 4))return -1;
        int k=Array.IndexOf(Styles[part/2],model);
        return k<0 ? -1 : part*2+k;
    }
    internal static bool Complete(int[] look)=>Id(0,look[0])>=0&&Id(2,look[2])>=0&&Id(4,look[4])>=0;
    internal static int[] Mix(int[] current)
    {
        int[] look=(int[])current.Clone();
        int a,b,c;
        do {a=Random.Shared.Next(4);b=Random.Shared.Next(4);c=Random.Shared.Next(4);}
        while((a==b&&b==c)||(current[0]==Styles[0][a]&&current[2]==Styles[1][b]&&current[4]==Styles[2][c]));
        for(int slot=0;slot<3;slot++){
            int k=slot==0?a:slot==1?b:c;
            look[slot*2]=Styles[slot][k];look[slot*2+1]=Catalog.Default(slot*2,look[slot*2]);
        }
        return look;
    }

    private sealed record Patch(int Left,int Top,int Width,int Height,byte[] Pixels);
    private static readonly Patch[]?[] cache=new Patch[12][];
    private static Patch[] Load(int k)
    {
        using var stream=typeof(Modular).Assembly.GetManifestResourceStream(Files[k])??throw new InvalidDataException(Files[k]);
        var image=new FormatConvertedBitmap(Atlas.Read(stream),PixelFormats.Pbgra32,null,0);
        if(image.PixelWidth!=W*Columns || image.PixelHeight!=H*Count/Columns)throw new InvalidDataException("Atlas "+Files[k]);
        var tile=new byte[H*W*4];
        var decoded=new byte[image.PixelHeight*image.PixelWidth*4];
        image.CopyPixels(decoded,image.PixelWidth*4,0);
        var all=new Patch[Count];
        for(int i=0;i<Count;i++)
        {
            for(int row=0;row<H;row++)
                Buffer.BlockCopy(decoded,((i/Columns*H+row)*image.PixelWidth+i%Columns*W)*4,tile,row*W*4,W*4);
            int left=W,top=H,right=-1,bottom=-1;
            for(int y=0;y<H;y++)for(int x=0;x<W;x++){
                if(tile[(y*W+x)*4+3]==0)continue;
                left=Math.Min(left,x);right=Math.Max(right,x);top=Math.Min(top,y);bottom=Math.Max(bottom,y);
            }
            if(right<0){all[i]=new Patch(0,0,0,0,Array.Empty<byte>());continue;}
            int w=right-left+1,h=bottom-top+1;
            var px=new byte[w*h*4];
            for(int row=0;row<h;row++)Buffer.BlockCopy(tile,((row+top)*W+left)*4,px,row*w*4,w*4);
            all[i]=new Patch(left+40,top+74,w,h,px);
        }
        return all;
    }
    // Recolour the main fabric, protecting the print, sole, stitching and trim.
    private static void Tint(int id, Color tint, ref int b,ref int g,ref int r,int a)
    {
        double value=.30*r+.54*g+.16*b;
        if(a<190||value<29||value>216)return;
        if(id==0 && (value<104 || r-g>95) || id is 1 or 8 or 9 or 11 && (r-g>48 || value>145)
           ||id is 3 or 7 && r-g<34 ||id is 2 or 5 or 6 && r>b+10 ||id==10 && r-g<18)return;
        double mid=id switch{0=>170,2=>170,3 or 7=>92,5=>69,6=>136,10=>151,_=>55};
        double level=value/mid;
        double mix=Math.Min(1,(value-27)/17);
        int Shift(byte component,int keep){
            double c=component*Math.Min(level,1)+(255-component)*Math.Clamp((level-1)*.5,0,.64);
            return Math.Min(a,(int)(keep*(1-mix)+c*mix));
        }
        b=Shift(tint.B,b);g=Shift(tint.G,g);r=Shift(tint.R,r);
    }
    internal static void Paint(int frame,int part,int[] look,byte[] dst)
    {
        int k=Id(part,look[part]);if(k<0||frame is >=120 and <132)return;
        var patch=(cache[k]??=Load(k))[frame<120?frame:frame-12];
        bool dye=look[part+1]!=Catalog.Default(part,look[part]);
        var tint=Px.Ink(Wardrobe.Swatch[look[part+1]]).Color;
        int sock=look[10];
        var sockColor=Px.Ink(Wardrobe.Swatch[look[11]]).Color;
        int width=patch.Width;
        var pixels=patch.Pixels;
        var pose=Poses.Map[frame];
        for(int y=0;y<patch.Height;y++)
        for(int x=0;x<width;x++){
            int src=4*(y*width+x),a=pixels[src+3];
            if(a==0)continue;
            int py=y+patch.Top,px=x+patch.Left;
            int dest=4*(py*240+px),b=pixels[src],g=pixels[src+1],r=pixels[src+2];
            if(dye)Tint(k,tint,ref b,ref g,ref r,a);
            if(k is 4 or 7 && sock!=0 && py>pose.Waist+17 && a>180){
                var line=px<120?pose.ShoeL:pose.ShoeR;
                int from=line-(sock switch{1=>4,2=>10,3=>13,4=>22,_=>13});
                if(py>=from&&py<line+6&&g>26 && (k==4?r-g<24:r-g<35&&g>106)){
                    double lum=Math.Clamp((.3*r+.5*g+.2*b)/(k==4?62:216),.42,1.12);
                    if(sock==3&&(py-from)%5<2)lum*=.42;
                    if(sock==4&&(px+py)%4!=0&&(py-px)%4!=0)lum*=.5;
                    if(sock==5&&(py-from)%5==0&&px%3==0)lum*=.66;
                    b=Math.Min(a,(int)(sockColor.B*lum));g=Math.Min(a,(int)(sockColor.G*lum));r=Math.Min(a,(int)(sockColor.R*lum));
                }
            }
            int alpha=255-a;
            dst[dest]=(byte)(b+(dst[dest]*alpha+127)/255);
            dst[dest+1]=(byte)(g+(dst[dest+1]*alpha+127)/255);
            dst[dest+2]=(byte)(r+(dst[dest+2]*alpha+127)/255);
            dst[dest+3]=(byte)(a+(dst[dest+3]*alpha+127)/255);
        }
    }
}
