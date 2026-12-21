using System;

namespace EduardaMascote;

internal sealed partial class Wardrobe
{
    // Draw into each pose's actual silhouette. The garment coordinates are
    // anchored at the waist, with distinct origins and axes for the two legs.
    private static readonly int[] HeartRows={0x66,0xff,0xff,0x7e,0x3c,0x18,0,0};
    private static void DressLayers(int i,Pose p,int[] look,byte[] original,byte[] output)
    {
        if(i is >=120 and <132)return; // Chanel only
        bool sitting=Seated(i),side=i is (>=6 and <18) or 119;
        int top=look[0],bottom=look[2],shoe=look[4],sock=look[10];
        bool dress=top is >=13 and <=17;
        bool skirt=dress||bottom is 2 or 3 or 4 or 10 or 11 or 12 or 13;
        bool shortLeg=!dress&&bottom==5;
        bool tube=top is 7 or 8 or 9 or 16;
        bool bare=tube||top is 3 or 11 or 12 or 13 or 15 or 17 or 19;
        bool changeTop=top!=0||look[1]!=0||look[9]==3;
        bool changeLeg=skirt||bottom!=0||look[3]!=0;
        bool changeFoot=shoe!=0||look[5]!=0||changeLeg||changeTop||sock!=0;
        var shirt=Catalog.Get(0,top,look[1]);
        var pants=dress?shirt:Catalog.Get(2,bottom,look[3]);
        var shoes=Catalog.Get(4,shoe,look[5]);
        var socks=sock==0?null:Catalog.Get(10,sock,look[11]);
        var pair=Shoes(i);
        bool measured=pair.L.Width>0;
        bool tucked=i is 41 or 64 or 65 or 107 or 187;
        bool rolled=i is 31 or 32 or 33 or 34 or 94 or 96 or 97 or 98 or 101;
        bool flare=!tucked&&!rolled&&!sitting;
        bool close=i is >=192 and <=215;
        double cut=dress?top switch{13=>.53,14=>.56,15=>.53,16=>.54,_=>.52}:1;
        double upperH=tube?22:side?32:close?30:34;
        if(i is >=168 and <=173 or 37 or 40 or 54 or 58 or 59)upperH=tube?17:26;
        int shift=i is >=12 and <=17?10:i is 30 or 44 or 63 or 64 or 104 or 105 or 106 or 119?8:0;
        int leftAnkle=p.ShoeL-p.Waist,rightAnkle=p.ShoeR-p.Waist;
        var left=measured?pair.L:new Foot(-13,leftAnkle+8,1,0,15,9);
        var right=measured?pair.R:new Foot(13,rightAnkle+8,1,0,15,9);
        double swing=measured&&flare?Math.Clamp((left.X+right.X)*.21,-10,10):0;

        for(int py=Math.Max(p.EyeY+16,p.Waist-38);py<190;py++)
        for(int px=48;px<=191;px++)
        {
            int at=(py*240+px)*4,x=px-120,y=py-p.Waist;
            if(InFront(i,x,y))continue;
            int a=original[at+3],b=original[at],g=original[at+1],r=original[at+2];
            bool neutral=a>214&&r>=17&&g>=13&&b>=12&&r-g<=22&&r-b<=26&&r-g>=-9&&r-b>=-13&&g>=r*.74&&b>=r*.65;
            int light=(r+g+b)/3;
            double shadow=Math.Clamp(.78+light/275.0,.68,1.09);
            if(y<0)
            {
                if(!changeTop||!neutral||r>138||y< -35)continue;
                double u=x-shift;
                if(i is >=12 and <=17)u=x+y*.38;
                if(Math.Abs(u)>(side?24:34))continue;
                double v=1+(y+.25)/upperH;
                double tw=side?35:close?bare?38:49:bare?43:52;
                if(dress)tw=side?48:top==14?58:66;
                bool arm=Math.Abs(u)>(side?12:17)&&y< -10;
                bool exposed=bare&&(arm||(tube&&v<0));
                if(v<0 && !tube && y< -32)continue;
                double tx=.5+u/tw;
                bool painted=false;
                if(!exposed&&v>=0)painted=shirt.Paint(output,at,tx,v*cut,shadow);
                if(!painted)
                {
                    if(exposed||bare&&v<.32)
                    {
                        if(light>26)SkinAt(output,at,light,y< -28);
                    }
                    else if(light>24)
                    {
                        // Fill the sides of sleeves in extreme poses, sampling
                        // the matching fabric, not the central printed motif.
                        double border=dress ? .18:.25;
                        shirt.Paint(output,at,Math.Clamp(tx,border,1-border),Math.Clamp(v,.14,.96)*cut,shadow*.84);
                    }
                }
                if(look[9]==3&&Math.Abs(u+8)<5&&y>=-22&&y<=-15)
                {
                    int row=y+22;
                    if((HeartRows[row]&(1<<(int)(u+12)))!=0)Pixel(output,at,252,76,117);
                }
                continue;
            }

            var l=left.Locate(x,y);var rr=right.Locate(x,y);
            bool isL=l.Distance<rr.Distance || l.Distance==rr.Distance&&x<0;
            var f=isL?left:right;
            double across=(x-f.X)*f.Cos+(y-f.Y)*f.Sin;
            double depth=-(x-f.X)*f.Sin+(y-f.Y)*f.Cos+f.Height;
            bool inFoot=Math.Abs(across)<=f.Width+1&&depth>=0&&depth<=2*f.Height+1&&y>=1&&!tucked;
            if(i is >=144 and <=148&&x>=0)inFoot=false;
            // New outlines for heeled shoes, combat boots and low-cut flats.
            // Only replace an unobstructed foot. Bent legs keep the painted edges.
            bool flat=f.Cos>.97&&flare&&!side&&i is not 27 and not 115;
            if(changeFoot&&flat&&y>9&&Math.Abs(across)<=f.Width+1)
            {
                double height=shoe switch{2=>9,3=>5,6 or 7 or 8=>3,9 or 10=>-3,_=>1};
                double v=(depth+height)/(2*f.Height+height+1);
                double tx=.5+across/(2*f.Width+2);
                if(!isL)tx=1-tx;
                if(v>=0&&v<=1&&(neutral||a<40)&&shoes.Paint(output,at,tx,v))continue;
                if(inFoot&&neutral&&shoe is >=6 and <=11)
                {
                    if(depth<7&&Math.Abs(across)<10)
                    {
                        if(socks==null||!socks.Paint(output,at,Math.Clamp(tx,.16,.84),.44))
                            SkinAt(output,at,74,depth<2);
                    }
                    else if(depth>=7||Math.Abs(across)>=10)
                    {
                        // Trim the old, wider trainer only at the outer contour.
                        if(Math.Abs(across)>9||depth>=12)
                            output[at]=output[at+1]=output[at+2]=output[at+3]=0;
                        else shoes.Paint(output,at,Math.Clamp(tx,.25,.75),.68);
                    }
                    continue;
                }
            }
            // Preserve the ball, pets, phone, hands and ink in front.
            bool ink=neutral && (r<151||inFoot);
            if(!ink&&!(skirt&&flare))continue;
            if(inFoot&&ink)
            {
                if(changeFoot)
                {
                    double tx=.5+across/(2*f.Width+1);
                    if(!isL||side)tx=1-tx;
                    double sy=depth/(2*f.Height+1);
                    if(shoe is 2 or 3)sy=.2+sy*.8;
                    if(!shoes.Paint(output,at,tx,sy))
                    {
                        if(light>21)shoes.Paint(output,at,Math.Clamp(tx,.2,.8),Math.Clamp(sy,.43,.92),.8);
                    }
                }
                if(!skirt||y>12)continue;
            }
            if(!changeLeg)continue;
            if(skirt||shortLeg)
            {
                double length=(shortLeg?15:bottom==10||dress?23:bottom==12?17:19);
                if(sitting||rolled)length=Math.Min(length,Math.Max(11,Math.Max(leftAnkle,rightAnkle)+3));
                if(side)length-=2;
                double t=(y+.4)/length;
                double spread=shortLeg?53:side?52:sitting?86:top==17&&dress?70:bottom is 11 or 12&&!dress?58:69;
                double cx=swing*t+(side?-4:0);
                double u=(x-cx)/spread+.5;
                bool cloth=t<=1&&u>=0&&u<=1&&(!inFoot||y<10);
                if(cloth&&!ink)
                {
                    if(!flare||y<2||shortLeg||r>122||NearbyHand(original,at))continue;
                    if(a>174 && r>=80 && r-g>26)continue;
                }
                if(cloth&&pants.Paint(output,at,u,dress?cut+(1-cut)*t:t,ink?shadow:1))continue;
                if(!ink||inFoot)continue;
                if(t<.71 || sitting||tucked)
                {
                    double fold=sitting?Math.Clamp((y+1.0)/Math.Max(12,187-p.Waist),.12,.96):Math.Clamp(t,.11,.83);
                    if(light>24)pants.Paint(output,at,Math.Clamp(u,.18,.82),dress?cut+(1-cut)*fold:fold,shadow*.87);
                    continue;
                }
                if(light<=24)continue;
                double rise=sock switch{1=>4,2=>11,3=>14,4=>22,5=>13,_=>0};
                if(socks!=null&&depth>=-rise)
                {
                    double su=Math.Clamp(.5+across/(2*f.Width),.14,.86);
                    if(socks.Paint(output,at,su,Math.Clamp(1+depth/rise,.02,1)*.7,shadow))continue;
                }
                SkinAt(output,at,light,t<1.07);
            }
            else if(ink&&light>23)
            {
                // Map each half of a pair of trousers along the corresponding
                // thigh. A shared belt stays straight, even during high kicks.
                double root=isL?-10:10;
                if(y<6){isL=x<0;f=isL?left:right;root=isL?-10:10;}
                double ax=f.X+f.Sin*f.Height-root,ay=Math.Max(6,f.Y-f.Cos*f.Height);
                double len2=ax*ax+ay*ay;
                double v=Math.Clamp(((x-root)*ax+y*ay)/len2,0,1);
                double offset=((x-root)*ay-y*ax)/Math.Sqrt(len2);
                double u=(isL ? .25:.75)+Math.Clamp(offset/(sitting?78:56),-.235,.235);
                double z=Math.Clamp((y+.4)/7,0,1);
                u=Math.Clamp((.5+x/59.0)*(1-z)+u*z,.02,.98);
                v=Math.Clamp(y/29.0*(1-z)+v*z,.02,.965);
                if(sitting)
                {
                    u=Math.Clamp(.5+x/97.0,.08,.92);v=Math.Clamp(y/(190.0-p.Waist),.05,.94);
                }
                if(!pants.Paint(output,at,u,v,shadow))
                    pants.Paint(output,at,Math.Clamp(u,.21,.79),v,shadow*.91);
            }
        }
    }

    private static bool NearbyHand(byte[] px,int at)
    {
        for(int dy=-2;dy<=2;dy++)
        for(int dx=-2;dx<=2;dx++)
        {
            int k=at+dy*960+dx*4;
            if(k>=0&&k+3<px.Length&&px[k+3]>165&&px[k+2]>130&&px[k+2]-px[k+1]>22)return true;
        }
        return false;
    }
    private static void SkinAt(byte[] dest,int at,int light,bool shaded)
    {
        double v=Math.Clamp(.57+light*.006,.61,1)*(shaded ? .88:1);
        Pixel(dest,at,(byte)(255*v),(byte)(203*v),(byte)(176*v));
    }
    private static void Pixel(byte[] dest,int at,byte r,byte g,byte b)
    {
        dest[at]=b;dest[at+1]=g;dest[at+2]=r;dest[at+3]=255;
    }
}
