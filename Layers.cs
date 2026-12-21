using System;

namespace EduardaMascote;

internal sealed partial class Wardrobe
{
    // Draw into each pose's actual silhouette. The garment coordinates are
    // anchored at the waist, with distinct origins and axes for the two legs.
    private static readonly int[] HeartRows={0x66,0xff,0xff,0x7e,0x3c,0x18,0,0};
    // Use the same complete shoe sprites as the 3.4 fitting room, but place
    // them in each original frame's ankle coordinates. On crossed legs or
    // soles facing the viewer the drawing itself provides the visible shape.
    private static bool LooseShoes(int i,int[] look)=>
        (look[4]!=0||look[5]!=0) && !Seated(i) && i is not (17 or 31 or 32 or 33 or 34 or 94 or 96 or 97 or 98 or 107 or 115 or 187 or >=120 and <132);
    // The original drawings have a white toe cap. Find the two local
    // highlights independently, keeping the artist's ankle axis and scale.
    private static (Foot L,Foot R) Anchors(int i,Pose p,byte[] rgba)
    {
        var pair=Shoes(i);
        if(pair.L.Width==0)pair=(new Foot(-13,p.ShoeL-p.Waist+8,1,0,15,9),new Foot(13,p.ShoeR-p.Waist+8,1,0,15,9));
        if(Seated(i)||i is 31 or 32 or 34 or 94)return pair;
        if(i==208)pair=(pair.L with {X=-32},pair.R with {X=-6});
        Foot Align(Foot f,Foot other)
        {
            int x0=f.X+120,y0=p.Waist+f.Y;
            int count=0,sx=0,sy=0;
            for(int y=Math.Max(y0-12,p.Waist+3);y<=Math.Min(189,y0+12);y++)
            for(int x=x0-15;x<=x0+15;x++)
            {
                int j=(y*240+x)*4;
                if(rgba[j+3]<210 || rgba[j]<145 || rgba[j+1]<151 ||
                    Math.Abs(rgba[j]-rgba[j+2])>24 || Math.Abs(rgba[j+1]-rgba[j+2])>20)continue;
                double dx=x-120,dy=y-p.Waist;
                if((dx-f.X)*(dx-f.X)+(dy-f.Y)*(dy-f.Y)>
                   (dx-other.X)*(dx-other.X)+(dy-other.Y)*(dy-other.Y))continue;
                count++;sx+=x;sy+=y;
            }
            if(count<9||count>240)return f;
            double back=i is >=6 and <18 or 119?2:1.3;
            double sole=i is >=194 and <210 or 96 or 97 or 98 or 74 or 76 or 77?-2.3:0;
            int ax=(int)Math.Round((double)sx/count-x0-back*f.Cos+sole*f.Sin);
            int ay=(int)Math.Round((double)sy/count-y0-back*f.Sin-sole*f.Cos);
            return f with {X=f.X+Math.Clamp(ax,-7,7),Y=f.Y+Math.Clamp(ay,-5,5)};
        }
        var l=Align(pair.L,pair.R);var r=Align(pair.R,pair.L);
        return (l,r);
    }
    private static void Footwear(System.Windows.Media.DrawingContext dc,int i,Pose p,int[] look,byte[] original)
    {
        var pair=Anchors(i,p,original);
        void Shoe(Foot f,int side)
        {
            bool skate=look[4]==5&&look[5]==0;
            bool flat=look[4]>=6;
            double width=(skate?1.19:1.13)*f.Width/15.0;
            double height=look[4] is 2 or 3 ? .95:1;
            double sole=Math.Min(188-p.Waist-f.Y,f.Height);
            double x=side*(skate?.4:flat?1.6:.8);
            dc.PushTransform(new System.Windows.Media.TranslateTransform(120+f.X,32+p.Waist+f.Y));
            dc.PushTransform(new System.Windows.Media.RotateTransform(Math.Atan2(f.Sin,f.Cos)*180/Math.PI));
            dc.PushTransform(new System.Windows.Media.TranslateTransform(x,sole-17*height));
            dc.PushTransform(new System.Windows.Media.ScaleTransform(width,height));
            Doll.PaintShoe(dc,i,look,side);
            dc.Pop();dc.Pop();dc.Pop();dc.Pop();
        }
        if(pair.L.Y<pair.R.Y){Shoe(pair.L,-1);Shoe(pair.R,1);}
        else{Shoe(pair.R,1);Shoe(pair.L,-1);}
    }
    // The waist drifts sideways with the torso. Coordinates are relative to
    // the belt, not the screen, so the print stays in front during the swing.
    private static (double Hip,double Neck,double Tilt) Fit(int i)=>i switch
    {
        6 or 7 or 8 or 9 or 10 or 11=>(-2,1,0),
        >=12 and <=17=>(-5,10,.2),
        23=>(-8,8,.18),30 or 44 or 63 or 64 or 104 or 105 or 106 or 119=>(2,12,.15),
        43=>(-4,13,.17),74=>(-3,-5,0),76=>(-6,-5,0),77=>(-6,1,.08),
        192=>(0,0,0),193=>(-2,-2,.04),194=>(-3,1,.1),
        195=>(-9,-4,.15),196=>(-6,0,.12),197=>(-5,-2,.11),198=>(-5,0,.12),
        199=>(-6,1,.15),200=>(-6,4,.16),201=>(-8,2,.18),202=>(-7,3,.17),
        203=>(-2,5,.1),204=>(-7,1,.07),205=>(-6,3,.13),206=>(-5,4,.13),
        207=>(-7,2,.16),208=>(-7,3,.16),209=>(-4,4,.13),
        _=>(0,0,0)
    };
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
        bool changeFoot=shoe!=0||look[5]!=0;
        bool replace=LooseShoes(i,look);
        var shirt=Catalog.Get(0,top,look[1]);
        var pants=dress?shirt:Catalog.Get(2,bottom,look[3]);
        var tint=Px.Ink(Swatch[look[5]]).Color;
        var socks=sock==0?null:Catalog.Get(10,sock,look[11]);
        var (left,right)=Anchors(i,p,original);
        var (hip,neck,tilt)=Fit(i);
        bool tucked=i is 41 or 64 or 65 or 107 or 187;
        bool rolled=i is 31 or 32 or 33 or 34 or 94 or 96 or 97 or 98 or 101;
        bool flare=!tucked&&!rolled&&!sitting;
        bool close=i is >=192 and <=215;
        double cut=dress?top switch{13=>.53,14=>.56,15=>.53,16=>.54,_=>.52}:1;
        double upperH=tube?22:side?32:close?30:34;
        if(i is >=168 and <=173 or 37 or 40 or 54 or 58 or 59)upperH=tube?17:26;
        int leftAnkle=p.ShoeL-p.Waist,rightAnkle=p.ShoeR-p.Waist;
        double swing=flare?Math.Clamp((left.X+right.X-2*hip)*.19,-12,12):0;
        double rise=sock switch{1=>4,2=>10,3=>13,4=>22,5=>13,_=>0};

        for(int py=Math.Max(p.EyeY+16,p.Waist-38);py<190;py++)
        for(int px=48;px<=191;px++)
        {
            int at=(py*240+px)*4,x=px-120,y=py-p.Waist;
            if(InFront(i,x,y))continue;
            int a=original[at+3],b=original[at],g=original[at+1],r=original[at+2];
            bool neutral=a>214&&r>=17&&g>=13&&b>=12&&r-g<=22&&r-b<=26&&r-g>=-9&&r-b>=-13&&g>=r*.74&&b>=r*.65;
            int light=(r+g+b)/3;
            double shadow=Math.Clamp(.78+light/275.0,.68,1.09);
            double seam=y-Math.Clamp((x-hip)*tilt,-4,4);
            if(seam<0 && !(close&&Math.Abs(x-hip)>20&&y>=-5))
            {
                if(!changeTop||!neutral||r>138||seam< -36)continue;
                double u=x-hip-(neck-hip)*Math.Clamp(-seam/31,0,1);
                if(Math.Abs(u)>(side?25:34))continue;
                double v=1+(seam+.25)/upperH;
                double tw=side?37:close?bare?36:49:bare?40:53;
                if(dress)tw=side?48:top==14?58:66;
                bool arm=Math.Abs(u)>(side?14:close?15:17)&&y< -10;
                bool exposed=bare&&(arm||(tube&&v<0));
                if(v<0 && !tube && seam< -35)continue;
                double tx=.5+u/tw;
                bool painted=false;
                if(!exposed&&v>=0)painted=shirt.Paint(output,at,tx,v*cut,shadow);
                if(!painted)
                {
                    if(exposed||bare&&v<.35)
                    {
                        if(light>18)SkinAt(output,at,Math.Max(54,light),y< -28);
                    }
                    else if(light>19)
                    {
                        // Fill the sides of sleeves in extreme poses, sampling
                        // the matching fabric, not the central printed motif.
                        double border=dress ? .18:.25;
                        if(!shirt.Paint(output,at,Math.Clamp(tx,border,1-border),Math.Clamp(v,.14,.96)*cut,shadow*.88))
                            shirt.Paint(output,at,tx<.5?.29:.71,.7*cut,shadow*.88);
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
            double along=Math.Clamp(seam/Math.Max(12,(left.Y+right.Y)*.5),0,1);
            double middle=hip*(1-along)+(left.X+right.X)*.5*along;
            bool isL=x<middle;
            if(Math.Min(l.Distance,rr.Distance)<1.28||side||rolled)isL=l.Distance==rr.Distance?x<middle:l.Distance<rr.Distance;
            var f=isL?left:right;
            double across=(x-f.X)*f.Cos+(y-f.Y)*f.Sin;
            double depth=-(x-f.X)*f.Sin+(y-f.Y)*f.Cos+f.Height;
            bool inFoot=Math.Abs(across)<=f.Width+1&&depth>=0&&depth<=2*f.Height+1&&y>=1&&!tucked;
            if(i is >=144 and <=148&&x>=0)inFoot=false;
            // Clear the old outline before drawing the complete shoe. Keep
            // the trouser or sock behind the opening, never old laces.
            bool zone=Math.Abs(across)<=f.Width+3 && depth>=-2 &&
                depth<=2*f.Height+4 && y>=1 && !tucked;
            bool shoePixel=r-g<23 && r-b<27 && g-b<18;
            if(replace && zone && a!=0 && shoePixel)
            {
                double ankle=shoe>=6?.56:.78;
                double edge=Math.Abs(across)/f.Width;
                double taper=shoe>=6?-.3:side?.54:.41;
                bool trim=depth>(shoe>=9?1.45:1.06)*f.Height ||
                    (depth>taper*f.Height && edge>ankle);
                if(trim)
                {
                    // Avoid cutting through the hair immediately behind the ankle.
                    if(edge>1.02 && depth<f.Height*.7 && light<70 && r-g>15)continue;
                    output[at]=output[at+1]=output[at+2]=output[at+3]=0;
                    continue;
                }
                if(light>124)
                {
                    light=62;shadow=.94;
                    if(!changeLeg)Pixel(output,at,66,55,56);
                }
                neutral=true;
                inFoot=false;
            }
            if(replace)
            {
                if((x-hip)*(x-hip)>49 && py>Math.Max(left.Y,right.Y)+p.Waist+10 &&
                    a>0&&a<110 && shoePixel)
                    output[at]=output[at+1]=output[at+2]=output[at+3]=0;
                inFoot=false;
            }
            bool ink=neutral && (light<151||inFoot);
            if(!ink&&!(skirt&&flare))continue;
            if(inFoot&&ink)
            {
                // Preserve the hand-drawn short view of a shoe mostly hidden
                // behind hands, knees or a prop. Keep its original highlights.
                if(changeFoot&&light>27&&light<160)
                {
                    double amount=Math.Clamp((light-21)/49.0,.15,1.15);
                    if(depth>f.Height*1.55)amount*=.52;
                    byte Dye(byte c)=>(byte)Math.Clamp(light*.18+c*.82*amount,0,255);
                    Pixel(output,at,Dye(tint.R),Dye(tint.G),Dye(tint.B));
                }
                continue;
            }
            if(!changeLeg)continue;
            if(skirt||shortLeg)
            {
                double length=(shortLeg?15:bottom==10||dress?23:bottom==12?17:20);
                if(sitting||rolled)length=Math.Min(length,Math.Max(11,Math.Max(leftAnkle,rightAnkle)+3));
                if(side)length-=2;
                double t=(Math.Max(0,seam)+.4)/length;
                double spread=shortLeg?53:side?52:sitting?86:top==17&&dress?70:bottom is 11 or 12&&!dress?58:69;
                if(close)spread-=7;
                double cx=hip+swing*t+(side?-4:0);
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
                if(socks!=null&&depth>=-rise)
                {
                    double su=Math.Clamp(.5+across/(2*f.Width),.14,.86);
                    if(socks.Paint(output,at,su,Math.Clamp((depth+rise)/(rise+6),.02,1)*.7,shadow))continue;
                }
                SkinAt(output,at,light,t<1.07);
            }
            else if(ink&&light>23)
            {
                // Map each half of a pair of trousers along the corresponding
                // thigh. A shared belt stays straight, even during high kicks.
                double root=hip+(isL?-10:10);
                if(seam<6){isL=x<hip;f=isL?left:right;root=hip+(isL?-10:10);}
                double ax=f.X+f.Sin*f.Height-root,ay=Math.Max(6,f.Y-f.Cos*f.Height);
                double len2=ax*ax+ay*ay;
                double v=Math.Clamp(((x-root)*ax+Math.Max(0,seam)*ay)/len2,0,1);
                double offset=((x-root)*ay-y*ax)/Math.Sqrt(len2);
                double u=(isL ? .25:.75)+Math.Clamp(offset/(sitting?78:56),-.235,.235);
                double z=Math.Clamp((seam+.4)/7,0,1);
                u=Math.Clamp((.5+(x-hip)/59.0)*(1-z)+u*z,.04,.96);
                v=Math.Clamp(seam/29.0*(1-z)+v*z,.02,.965);
                if(sitting)
                {
                    u=Math.Clamp(.5+x/125.0,.14,.86);v=Math.Clamp(y/(190.0-p.Waist),.08,.92);
                }
                double minV=.04+.24*Math.Clamp((Math.Abs(x-hip)-17)/14.0,0,1);
                if(!pants.Paint(output,at,u,Math.Max(v,minV),shadow))
                    pants.Paint(output,at,isL?.24:.76,Math.Max(v,minV),shadow*.91);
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
