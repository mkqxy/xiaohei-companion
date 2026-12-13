using System;
using System.Windows;

namespace XiaoheiDesktop {
// One clock drives both the position on the desktop and the contact poses in the atlas.
public sealed partial class PetWindow {
    double hopStarted, hopFrom, hopTo, hopDuration;
    bool freeHopActive;
    int fetchHops;

    bool UsesRabbitGait {
        get { return !art.HumanForm && !art.IsChangingForm && !art.TailActive &&
                     SpriteAtlas.Current!=null && SpriteAtlas.Current.BoundsInHops; }
    }

    double BoundLength { get { return Math.Max(35,Math.Min(125,art.SpriteBounds().Height*.52)); } }
    double BoundDuration { get { return .56/Math.Sqrt(Profile.animationSpeed); } }

    void ResetHop() {
        freeHopActive=false;
        art.HopColumn=-1;
        art.HopLift=0;
    }

    void PlaceBound(double from,double to,double phase,Rect area) {
        double flight=UnitPlay((phase-.20)/.53);
        // Weight shifts while feet are planted. The centre of mass travels in flight.
        Left=Confine(from+(to-from)*flight,area.Left,area.Right-Width);
        DrawBound(Math.Abs(to-from),phase);
    }

    void DrawBound(double length,double phase) {
        double flight=UnitPlay((phase-.20)/.53);
        double reach=length/Math.Max(1,art.SpriteBounds().Height);
        art.HopLift=Math.Min(.175,reach*.39)*4*flight*(1-flight);
        if (phase<.15) art.HopColumn=0;
        else if (phase<.32) art.HopColumn=2;
        else if (phase<.62) art.HopColumn=3;
        else if (phase<.85) art.HopColumn=5;
        else art.HopColumn=7;
    }

    string BoundToward(double now,double target,Rect area,double period) {
        if(freeHopActive && now>=hopStarted+hopDuration) {
            Left=Confine(hopTo,area.Left,area.Right-Width);
            freeHopActive=false;
        }
        if(!freeHopActive) {
            double gap=Confine(target,area.Left,area.Right-Width)-Left;
            if(Math.Abs(gap)<Math.Max(4,BoundLength*.14)) return "waiting";
            hopFrom=Left;
            hopTo=Left+Math.Sign(gap)*Math.Min(Math.Abs(gap),BoundLength);
            hopStarted=now;
            hopDuration=period;
            freeHopActive=true;
        }
        // Keep the chosen landing spot even if the pointer moves behind the rabbit.
        PlaceBound(hopFrom,hopTo,UnitPlay((now-hopStarted)/hopDuration),area);
        return hopTo<hopFrom?"running-left":"running-right";
    }

    void PlaceFetchLeg(double from,double to,double elapsed,Rect area) {
        double progress=UnitPlay(elapsed/outboundDuration);
        if(!UsesRabbitGait || fetchHops==0) {
            Left=Confine(from+(to-from)*SmoothPlay(progress),area.Left,area.Right-Width);
            return;
        }
        double cycles=progress*fetchHops;
        int index=Math.Min(fetchHops-1,(int)cycles);
        double stride=(to-from)/fetchHops;
        PlaceBound(from+index*stride,from+(index+1)*stride,cycles-index,area);
    }
}
}
