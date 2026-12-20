using System;
namespace EduardaMascote;

internal enum Mood
{
    Idle, Walk, Run, Smile, Laugh, Grumpy, Sit, Sleep, Drag, Fall, Land, Jump, Wave,
    Kiss, Bashful, Cuddle, Dog, Pet, Watch, Doll, Fetch, Rope, Dance, Cola, Offer, Flex, Candy, Rainbow, Reply, Rescue, Noodles, Cry, Makeup, Boss, Scroll, Selfie, Stretch
}
internal enum Touch { Normal, Kisses, Strokes }

internal static class Clips
{
    // Durations in milliseconds. Each keyframe can hold for a different length.
    private static int Keys(double ms, params (int Frame,int Duration)[] sequence)
    {
        foreach (var key in sequence)
        {
            if (ms<key.Duration) return key.Frame;
            ms-=key.Duration;
        }
        return sequence[^1].Frame;
    }
    private static int Loop(double ms,int step,params int[] poses)
        => poses[(int)(ms/step)%poses.Length];
    public static int Frame(Mood m,double seconds,double remaining,bool glider=false)
    {
        double t=Math.Max(0,seconds*1000);
        if(m==Mood.Sleep && remaining<1.05)
            return Keys((1.05-remaining)*1000,(40,180),(39,160),(38,270),(37,150),(36,150),(30,140));
        if(m==Mood.Dog && remaining<.78)
            return Keys((.78-remaining)*1000,(45,190),(44,150),(43,170),(42,170),(30,100));
        if(m==Mood.Sit && remaining<.4) return remaining<.18 ? 30:36;
        return m switch
        {
            Mood.Idle => Keys(t%5170,(0,1870),(1,60),(2,78),(1,60),(0,2040),(1,65),(2,96),(1,57),(0,844)),
            Mood.Smile => Keys(t,(3,240),(18,420),(3,700)),
            Mood.Wave => t<175 ? 3 : remaining<.2 ? 4 : Loop(t-175,210,4,5,5,4,5,5),
            Mood.Walk => Loop(t,104,6,7,8,9,10,11),
            Mood.Run => Loop(t,72,12,13,14,15,16,17),
            Mood.Laugh => Loop(t,150,19,20,20,19,20,20,18),
            Mood.Grumpy => Keys(t,(24,100),(25,130),(26,165),(27,200),(28,140),(29,130),(28,140),(27,500),(26,2000)),
            Mood.Sit => t<180 ? 30 : t<430 ? 36 : 37,
            Mood.Sleep => Keys(t,(30,150),(36,200),(37,550),(38,950),(39,640),(40,800),(41,60000)),
            Mood.Drag => Loop(t,330,32,32,33,32),
            Mood.Fall => glider ? 31 : 32,
            Mood.Land => Keys(t,(34,180),(30,95),(35,235),(0,200)),
            Mood.Jump => Keys(t,(30,160),(31,255),(33,155),(34,145),(35,220)),
            Mood.Kiss => Keys(t%2500,(18,300),(21,260),(22,190),(23,730),(22,140),(18,880)),
            Mood.Bashful => Keys(t,(18,520),(19,330),(18,500),(19,320),(18,500)),
            Mood.Cuddle => t<150 ? 1 : t<310 ? 2 : 35,
            Mood.Dog => t<1380 ? Keys(t,(30,140),(42,300),(43,490),(44,205),(45,245))
                : Keys((t-1380)%3400,(46,1110),(47,480),(46,510),(45,550),(47,750)),
            Mood.Pet => t<160 ? 30 : Loop(t-160,530,42,43,43,42,43),
            Mood.Watch => Keys(t,(48,650),(49,1050),(50,420),(51,170),(52,630),(53,380),(52,620),(51,240),(48,900)),
            Mood.Doll => t<150 ? 36 : Loop(t-150,410,54,55,56,57,58,57,58,59,59,59,55),
            Mood.Fetch => Keys(t,(60,650),(61,330),(62,570),(63,2870),(64,840),(65,1140),(64,400)),
            Mood.Rainbow => t<540 ? 1 : t<2620 ? 50 : t<3000 ? 2 : 18,
            Mood.Reply => Keys(t,(24,240),(25,250),(26,270),(28,540),(27,1100),(28,520),(27,1350),(26,360)),
            Mood.Rescue => Keys(t,(48,760),(50,720),(25,540),(28,540),(62,1040),(25,1380),(22,870),(5,1610),(3,520)),
            Mood.Rope => Loop(t,106,66,67,68,69,70,71),
            Mood.Dance => Loop(t,205,72,73,74,75,76,77,74,73,72,75,77,76),
            Mood.Cola => Keys(t,(78,600),(79,380),(80,1180),(79,290),(78,630),(3,220)),
            Mood.Offer => Keys(t,(81,530),(82,465),(83,1430),(82,750),(81,370)),
            Mood.Flex => Keys(t,(84,470),(85,260),(86,530),(87,550),(88,320),(89,1110),(88,250),(84,300)),
            Mood.Candy => t<1660 ? Keys(t,(90,550),(91,425),(92,685))
                : t<3580 ? Loop(t-1660,160,93,94,95,94) : t<3780 ? 34 : t<4350 ? 20 : 18,
            _ => 0
        };
    }

    public static int Fallback(int i) => i switch
    {
        0 or 1 or 2 or 24 => 0,
        >=6 and <=17 => i%2==0 ? 1:2,
        19 or 20 or 35 => 5, 21 or 22 or 23 => 9, >=25 and <=29 => 4,
        30 or 34 or 36 or 37 or 38 => 6, 32 or 33 => 8, 39 or 40 or 41 => 7,
        42 or 43 or 44 => 11, 45 or 46 or 47 => 10, _ => 3
    };

    public static int Basic(int i) => i switch
    {
        <48=>i, 48 or 49=>0, 50=>3, 51 or 52=>4,53=>5,
        >=54 and <=59=>37, 60=>4,61=>30,62=>5,63=>30,64=>42,65=>47,
        >=66 and <=71 => i%2==0 ? 30:31, >=72 and <=77=>i%2==0 ? 5:35,
        90=>18,91=>21,92=>19,93=>30,94 or 95=>31,_=>3
    };
}

internal sealed class Flight
{
    public double HeightLeft, Speed, Age, Sway, Opening;
    public bool Leaf;
    public void Begin(double height,double scale)
    {
        HeightLeft=Math.Max(0,height);
        Age=Speed=Sway=Opening=0;
        Leaf=height>=86*scale;
    }
    public bool Step(double delta,double scale)
    {
        Age+=delta;
        double ramp=Math.Clamp((Age-.095)/.22,0,1);
        Opening=Leaf ? ramp*ramp*(3-2*ramp) : 0;
        Speed+=1250*scale*delta;
        if (Opening>0)
        {
            var max=scale*(258-168*Opening);
            Speed=Math.Min(Speed,max);
        }
        HeightLeft=Math.Max(0,HeightLeft-Speed*delta);
        Sway=Opening*scale*(29*Math.Sin(Age*2.4)+6*Math.Sin(Age*4.8))*Math.Min(1,Age*2);
        return HeightLeft<=0;
    }
}
