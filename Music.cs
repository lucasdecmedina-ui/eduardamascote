using System;
using System.Threading.Tasks;
using Windows.Media.Control;

namespace EduardaMascote;

// Read only the application ID and playback flag; never capture system sound.
internal sealed class Music
{
    private GlobalSystemMediaTransportControlsSessionManager? manager;
    private bool checking;
    private double next;
    internal bool Enabled=true;
    internal bool Playing { get; private set; }
    internal static bool Matches(string? id,GlobalSystemMediaTransportControlsSessionPlaybackStatus status)
        => status==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing &&
           id?.Contains("spotify",StringComparison.OrdinalIgnoreCase)==true;

    internal async Task Poll(double now)
    {
        if(!Enabled){ Playing=false;return; }
        if(checking||now<next)return;
        checking=true;
        next=now+1.1;
        try
        {
            manager??=await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            bool active=false;
            foreach(var session in manager.GetSessions())
            {
                try
                {
                    string id=session.SourceAppUserModelId;
                    if(id.Contains("spotify",StringComparison.OrdinalIgnoreCase) &&
                        Matches(id,session.GetPlaybackInfo().PlaybackStatus))
                    { active=true;break; }
                }
                catch(Exception) { /* The player can close between the two queries. */ }
            }
            Playing=active && Enabled;
        }
        catch(Exception){ manager=null;Playing=false;next=now+8; }
        finally{checking=false;}
    }
}

internal sealed class Shake
{
    private sealed class Axis
    {
        double extreme,started;
        int direction;
        public bool Step(double x,double now,double scale)
        {
            if(direction==0)
            {
                if(Math.Abs(x-extreme)>=29*scale){ direction=Math.Sign(x-extreme);extreme=x;started=now; }
                return false;
            }
            if(direction*(x-extreme)>0){extreme=x;return false;}
            if(Math.Abs(x-extreme)<32*scale)return false;
            bool fast=now-started<.43;
            direction=-direction;extreme=x;started=now;
            return fast;
        }
    }
    private readonly Axis horizontal=new(), vertical=new();
    private int reversals;
    private double last=-2;
    internal bool Dizzy {get;private set;}
    internal void Sample(double x,double y,double now,double scale)
    {
        if(Dizzy)return;
        bool turn=horizontal.Step(x,now,scale)|vertical.Step(y,now,scale);
        if(!turn||now-last<.065)return;
        if(now-last>.48)reversals=0;
        last=now;
        Dizzy=++reversals>=3;
    }
}
