using System;
using System.Windows;
using System.Windows.Media;

namespace EduardaMascote;

internal sealed partial class Doll
{
    private void Plan()
    {
        void Hands(double x,double y,double u,double z){left=new(x,y);right=new(u,z);}
        void Sit(){seated=true;yRoot=154;hair=-4;Hands(-4,6,5,6);}
        void Down(int amount=20){yRoot+=amount;ly-=amount;ry-=amount;lx-=6;rx+=6;nod=5;}
        if(i is >=192 and <=215)
        {
            var g=Glide.Grip(i);
            Hands(g.Left.X-120,g.Left.Y-yRoot,g.Right.X-120,g.Right.Y-yRoot);
            double u=i-192;
            if(u<20)
            {
                double s=Math.Sin((u-6)*.61),k=Math.Clamp((19-u)*.5,0,1);
                double sail=Math.Clamp(u*.22,0,1)*k;
                lx-=sail*(12+11*s);rx-=sail*(9+10*s);
                ly-=sail*(9+7*s);ry-=sail*(8-7*s);
                la=sail*(17+15*s);ra=sail*(11+15*s);
                hair=-sail*(16+15*s);hem=hair*.28;nod=-3*sail*s;
            }
            if(i==212)Down(8);
            if(i==213)Down(14);
            if(i==214)Down(3);
            if(i==215)Hands(-24,11,24,11);
            return;
        }
        switch(i)
        {
            case 1:case 2:bob=1;break;
            case 4:case 5:right=new(i==4?43:32,i==4?-27:-49);nod=-3;break;
            case >=6 and <=17:
            {
                profile=true;bool run=i>=12;
                double phase=(i-6)*Math.PI/3,step=Math.Sin(phase),swing=Math.Cos(phase);
                double stride=run?32:18;
                // A separate stance and swing phase keeps the planted foot
                // at ground level without the moving shoe cutting into it.
                lx=-6-stride*step;rx=6+stride*step;
                ly-=Math.Max(0,-swing)*(run?24:13)+(run?9:0);
                ry-=Math.Max(0,swing)*(run?24:13)+(run?9:0);
                la=step*32+Math.Max(0,-swing)*20;ra=-step*32+Math.Max(0,swing)*20;
                hair=(run?-29:-11)+swing*4;hem=-5+step*5;
                double a=step*(run?28:19);
                Hands(-13+a,(run?-5:9)-Math.Abs(a)*.36,16-a,(run?-11:7)-Math.Abs(a)*.24);
                nod=run?5:1.5;bob=2*Math.Abs(swing);break;
            }
            case 18:case 21:Hands(-4,8,5,9);nod=-6;break;
            case 19:case 22:left=new(7,-37);nod=-5;break;
            case 20:Hands(-6,-25,12,-25);bob=-1;break;
            case 23:left=new(35,-36);nod=6;break;
            case 25:case 109:nod=7;left=new(-30,4);break;
            case 26:case 108:case 167:Hands(14,-9,-14,-9);nod=3;break;
            case 27:case 115:rx=29;ry=28;ra=-33;Hands(-32,-1,16,-9);break;
            case 28:case 116:Hands(-28,-24,23,-28);break;
            case 29:case 114:Hands(-29,8,30,8);bob=3;break;
            case 30:case 34:case 93:Down(i==34?29:21);Hands(-17,19,18,17);break;
            case 31:case 32:case 33:case 94:case 95:
                Hands(-39,-42,38,-44);ly=35;ry=31;lx=i==33?9:-25;rx=i==33?33:16;
                la=i==33?-28:25;ra=-20;nod=i==95?-6:3;hair=-11;break;
            case 35:Hands(-24,10,21,10);nod=-4;break;
            case >=36 and <=40:Sit();nod=i==39?-6:(i-37)*3;
                if(i==36)Hands(-31,19,22,13);
                if(i==39)left=new(8,-36);break;
            case 42:right=new(29,7);nod=7;break;
            case 43:case 44:case 63:case 64:case 65:
                Down(31);Hands(i==63?24:27,14,i==44||i==65?54:42,3);nod=10;break;
            case >=45 and <=47:Hands(11,i==45?1:-10,35,i==45?2:-12);nod=i==47?7:-3;break;
            case 48:case 49:case 50:nod=(i-49)*6;break;
            case 51:case 52:case 53:right=new(39,i==51?-25:i==52?-34:-39);nod=-5;break;
            case >=54 and <=59:Sit();Hands(i==54?4:8,i==55?-30:-13,30,i==55?-23:-11);nod=i%3*4;break;
            case 60:left=new(1,-6);break;
            case 61:Hands(-45,-31,35,-22);nod=-6;break;
            case 62:Hands(-34,0,43,-42);lx=-29;nod=4;break;
            case >=66 and <=71:
                int k=i-66;Hands(-36,-2-k%3*5,36,-2-k%3*5);
                if(k==3||k==4){ly=ry=39;la=16;ra=-16;bob=1;}break;
            case >=72 and <=77:
                int f=i-72;nod=f%2==0?6:-6;hair=f%2==0?-12:9;hem=hair*.5;
                Hands(-38+5*f,f==3?-14:-39,32+f,f==4?-12:-43);
                if(f==0||f==1)lx=-25;
                if(f==2||f==4){rx=41;ry=f==4?17:32;ra=-38;}
                if(f==5){lx=-35;ly=25;la=43;}break;
            case 78:case 81:case 83:Hands(-6,-7,13,-9);break;
            case 79:case 80:Hands(0,-30,25,-23);nod=i==79?-4:-8;break;
            case 82:Hands(11,-11,30,-12);break;
            case 84:case 85:case 142:Hands(-17,1,17,1);break;
            case >=86 and <=89:
                Hands(-27,-30-(i-86)*4,26,-30-(i-86)*4);nod=i==87?-6:2;break;
            case 90:case 91:Hands(-9,-16,12,-16);break;
            case 92:left=new(8,-37);break;
            case 96:case 97:case 98:Hands(-40,-24-i%3*6,38,-25);ly=34;ry=26+i%3*9;
                lx=-24+i%3*9;rx=29;ra=-25;hair=-21;break;
            case >=99 and <=102:nod=(i%3-1)*9;hair=nod;bob=i%3*2;break;
            case 103:Hands(5,-37,15,-37);break;
            case 104:case 105:case 106:Down(14);nod=10;Hands(-16,11,27,9);break;
            case 107:Sit();right=new(11,-31);nod=8;break;
            case 110:Hands(2,-11,20,-10);nod=7;break;
            case >=111 and <=113:Hands(i==111?-25:18,i==111?9:-21,42,-16);nod=i==113?-5:3;break;
            case 117:case 118:left=new(0,i==117?-16:-24);nod=4;break;
            case 119:nod=-8;Hands(-30,-3,10,15);break;
            case 132:case 133:right=new(19,i==132?4:-7);nod=-4;break;
            case >=134 and <=141:Hands(i<=137?19:-23,-17,36,i==136?-31:-22);nod=i%2*5;break;
            case 143:right=new(34,-29);nod=-5;break;
            case >=144 and <=149:Sit();Hands(i is 146 or 147?6:-4,i is 146 or 147?-32:-10,24,-5);nod=i==147?6:1;break;
            case >=150 and <=155:Hands(-5,i==154?-51:-17,13,i==154?-50:-17);nod=i==153?-6:5;break;
            case >=156 and <=161:Hands(i==158?-8:i==159?10:-12,i is 158 or 159?-38:-15,29,-13);nod=(i%3-1)*4;break;
            case 162:case 163:Hands(-17,i==162?-7:-24,26,i==162?-7:-24);break;
            case 164:left=new(-20,-53);break;
            case 165:right=new(35,-53);break;
            case 166:Hands(-16,-1,21,0);nod=-6;break;
            case >=168 and <=173:Sit();Hands(-2,-11-i%3,20,-8);nod=i==171?1:6;break;
            case >=174 and <=179:Hands(i is 176 or 177?-26:-20,i is 176 or 177?-35:8,i==179?16:46,i==179?-10:-29-i%3*5);nod=(i%3-1)*5;break;
            case >=181 and <=185:right=new(35+9*Math.Cos((i-181)*1.7),-42+5*Math.Sin((i-181)*1.7));nod=(i-183)*3;break;
            case 186:case 187:Sit();nod=6;break;
            case 188:Down(11);Hands(-14,12,11,12);break;
            case 189:case 190:Hands(-36,i==189?-53:-30,36,i==189?-55:-29);nod=-6;break;
            case 191:bob=2;break;
        }
    }
    private void Rope(bool front)
    {
        int step=i-66;
        if((step>2)!=front)return;
        double bottom=step switch{0=>65,1=>-60,2=>-130,3=>-56,4=>61,_=>67};
        double y=left.Y;
        var curve=new StreamGeometry();
        using(var g=curve.Open())
        {
            g.BeginFigure(left,false,false);
            g.BezierTo(new Point(-94,y),new Point(-57,bottom),new Point(0,bottom),true,false);
            g.BezierTo(new Point(57,bottom),new Point(94,y),right,true,false);
        }
        d.DrawGeometry(null,P(Ink,3.4),curve);d.DrawGeometry(null,P(C("e86684"),1.9),curve);
    }
    private void Props()
    {
        switch(i)
        {
            case >=45 and <=47:Item(1,24,i==45?-11:-22,53,i==47?8:0);break;
            case >=54 and <=59:Item(2,20,i==55?-36:-24,34,i%2==0?10:-9);break;
            case 60:case 61:Item(3,left.X+2,left.Y-8,20);break;
            case 78:Item(6,4,-15,17);break;
            case 79:case 80:Item(6,16,-33,18,i==80?-61:-35);break;
            case 81:case 82:case 83:Item(7,i==82?22:4,-18,18);break;
            case 90:case 91:Item(11,2,-20,21,i==90?-9:9);break;
            case 105:case 106:Item(13,23,5,88,i==106?2:-2);break;
            case >=110 and <=113:Item(i==110?5:4,i==110?11:42,i==110?-18:-35,i==110?20:28,i==110?11:5);break;
            case >=134 and <=141:Item(12,45,right.Y-8,36,i>=138&&i<=140?(i-138)*120:i==136?-22:-4);break;
            case >=144 and <=148:Item(8,10,-6,27);if(i is 146 or 147){Line(C("f2bb49"),2,11,-32,13,-14);Line(C("ffdf73"),1.5,15,-34,17,-14);}break;
            case >=156 and <=161:Item(9,27,-24,24);Item(10,left.X,left.Y-4,9,10);break;
            case 162:case 163:Item(14,5,i==162?-10:-27,53);break;
            case >=168 and <=173:Item(5,10,-18,23,i%2==0?10:15);break;
            case >=174 and <=179:Item(5,right.X,right.Y-13,22,i==179?13:-8);break;
        }
        Forearm(-1,left);Forearm(1,right);
        if(i==73||i==176||i==166||i==95)Item(15,-60,-55,21);
    }
}
