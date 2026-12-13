using System;
using System.Windows;
using System.Windows.Media;

namespace XiaoheiDesktop {
public sealed partial class PetArt {
    const string CelHair="#1D1718", CelLine="#40251F", CelEar="#EEE58F";
    const double CelWeight=3.65;

    void DrawReferenceHead(DrawingContext d,bool eating,BoyPose pose) {
        double yaw=GuestAttention?pose.FaceYaw*.94:
            pose.Active?pose.HeadTurn*(HumanGreetingActive?.28:.70):headYaw;
        DrawHeadModel(d,yaw,0,eating,pose);
    }

    void DrawHeadModel(DrawingContext d,double yaw,double bounce,bool eating,BoyPose pose) {
        double sign=yaw<0?-1:1,t=Unit(Math.Abs(yaw)),s=t*t;
        d.PushTransform(new TranslateTransform(400,391));
        d.PushTransform(new ScaleTransform(1.345*sign,1.33));
        d.PushTransform(new TranslateTransform(-183,-352));
        // The far ear slips behind the hair. Its border must not cross the cheek.
        d.PushTransform(new TranslateTransform(-79*s,7*t));
        d.PushTransform(new ScaleTransform(-1,1,183,220));
        DrawEarCel(d,0);
        d.Pop();d.Pop();
        Nape.Paint(d,t,CelHair,CelLine,CelWeight);
        d.PushTransform(new TranslateTransform(-43*s,0));
        d.PushTransform(new ScaleTransform(-1,1,183,220));
        SideLock.Paint(d,0,CelHair,CelLine,CelWeight);
        d.Pop();d.Pop();
        Path(d,"M163,317 L202,317 L202,354 Q202,359 207,360 Q184,365 159,360 Q164,357 163,351 Z",HumanSkin,null,0);
        Path(d,"M163,332 L163,353 Q163,357 159,360 M202,332 L202,354 Q202,358 207,360",null,CelLine,3.2);
        Cheeks.Paint(d,t,HumanSkin,CelLine,CelWeight);

        double dx=TrackGaze?3.3*lookAhead:1.3*GazeX,dy=TrackGaze?2.8*GazeY:GazeY;
        if(pose.Active || GuestAttention){dx=.63*pose.LookX;dy=.63*pose.LookY;}
        dx=Math.Max(-3.8,Math.Min(3.8,dx*sign));
        dy=Math.Max(-3.6,Math.Min(3.6,dy));
        double blink=Sleeping?1:Unit(Blink);
        if(!Sleeping && !measuredHumanMotion && blink<.01) {
            double time=(Clock+1.85)%4.93;
            if(time<.16)blink=Math.Sin(Math.PI*time/.16);
        }
        // At a glance both eyes travel together. On the final turn only
        // the far eye narrows, leaving breathing room at the temple.
        double shift=8*t*(1-t);
        DrawInkEye(d,152+62*t+shift,276+4*t,1-.185*s,t,dx,dy,blink,false);
        DrawInkEye(d,214+38*t+shift,276+9*t,1-.62*s,t,dx,dy,blink,true);
        DrawCelMouth(d,183+41*t+shift,318+18*t,t,eating,pose.Smile);

        DrawEarCel(d,t);
        SideLock.Paint(d,t,CelHair,CelLine,CelWeight);
        CrownTop.Paint(d,t,CelHair,CelLine,CelWeight);
        CrownFill.Paint(d,t,CelHair,null,0);
        NearFringe.Paint(d,t,CelHair,CelLine,CelWeight);
        FarFringe.Paint(d,t,CelHair,CelLine,CelWeight);
        Bang.Paint(d,t,CelHair,CelLine,CelWeight);
        d.PushTransform(new TranslateTransform(65*t,9*t));
        d.PushTransform(new ScaleTransform(1-.30*s,1,162,228));
        Path(d,"M168,235 C156,238 153,222 162,224 Q169,225 170,231 M196,231 Q199,220 207,225 Q211,233 198,235",null,CelLine,3.1);
        d.Pop();d.Pop();
        // Follow the crown from a single off-center root in the front view.
        double travel=Ease(t);
        double along=(sign<0?.71:1.29)*(1-travel)+.115*travel;
        Point root=CrownTop.OnArc(t,along<=1?2:3,along<=1?along:along-1);
        Sprout(d,root.X,root.Y+3+bounce,(sign<0?-17:17)*(1-travel)-19*travel,
               .72+.28*travel);
        d.Pop();d.Pop();d.Pop();
    }

    void DrawEarCel(DrawingContext d,double turn) {
        double twitch=Clock%7;
        bool flick=!Sleeping && twitch>4.9 && twitch<5.16;
        d.PushTransform(new RotateTransform(flick?2.5*Math.Sin(Math.PI*(twitch-4.9)/.26):0,118,233));
        EarShell.Paint(d,turn,CelEar,CelLine,CelWeight);
        EarCap.Paint(d,turn,CelHair,CelLine,CelWeight);
        EarInner.Paint(d,turn,"#B3B557",CelLine,3.35);
        d.Pop();
    }
    static void Sprout(DrawingContext d,double x,double y,double slant,double amount) {
        if(amount<.05)return;
        d.PushTransform(new TranslateTransform(x,y));
        d.PushTransform(new RotateTransform(slant));
        d.PushTransform(new ScaleTransform(.6+.4*amount,amount));
        Path(d,"M-7,0 C-18,-25 -6,-40 5,-35 C15,-30 13,-9 6,0",CelHair,CelLine,CelWeight);
        d.Pop();d.Pop();d.Pop();
    }

    static void DrawInkEye(DrawingContext d,double x,double y,double width,double turn,
                            double dx,double dy,double close,bool far) {
        d.PushTransform(new TranslateTransform(x,y));
        d.PushTransform(new ScaleTransform(width,1-.025*turn));
        double open=1-Ease((close-.02)/.91);
        if(open>.03) {
            d.PushTransform(new TranslateTransform(dx*open,dy*open+3*(1-open)));
            d.PushTransform(new RotateTransform((far?15:8)*turn*open));
            d.PushTransform(new ScaleTransform(1,open));
            Path(d,"M0,-21 C8,-21 12,-12 12,0 C12,12 8,21 0,21 C-8,21 -12,12 -12,0 C-12,-12 -8,-21 0,-21 Z",
                "#080508","#301C19",3.1);
            d.Pop();d.Pop();d.Pop();
        }
        if(open<.20) {
            d.PushOpacity(Ease((.20-open)/.17));
            Path(d,"M-13,1 Q0,13 13,1",null,CelLine,3.7);
            d.Pop();
        }
        if(open>.015) {
            d.PushTransform(new TranslateTransform(dx*.6,dy*.75+4*(1-open)));
            d.PushTransform(new ScaleTransform(far?-1-.15*turn:1,1));
            d.PushOpacity(Math.Min(1,open*3));
            Path(d,"M-17,-12 C-13,-30 7,-38 16,-22",null,CelLine,3.65+turn*(far?1.5:.55));
            d.Pop();d.Pop();d.Pop();
        }
        d.Pop();d.Pop();
    }

    void DrawCelMouth(DrawingContext d,double x,double y,double t,bool eating,bool smile) {
        d.PushTransform(new TranslateTransform(x,y));
        d.PushTransform(new RotateTransform(11*t));
        d.PushTransform(new ScaleTransform(1-.21*t,1));
        if(MouthActive && MouthAmount>.04) {
            E(d,0,1,4+4*MouthAmount,1+6*MouthAmount,"#CB7863",CelLine,2.6);
        } else if(eating) {
            E(d,0,1,4.5,2+Math.Abs(Math.Sin(Clock*5)),CelLine,null,0);
        } else if(smile || Animation=="waving" || Animation=="jumping") {
            Path(d,"M-12,-3 Q0,2 12,-3 Q2,15 -12,-3 Z","#DD8875",CelLine,3.1);
        } else if(Animation=="failed"){
            Path(d,"M-9,1 Q0,-5 9,1",null,CelLine,3.9);
        } else Path(d,"M-11,-2 Q-3,6 11,-1",null,CelLine,4.0);
        d.Pop();d.Pop();d.Pop();
    }
}
}
