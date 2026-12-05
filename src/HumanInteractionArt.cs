using System;
using System.Windows;
using System.Windows.Media;

namespace XiaoheiDesktop {
public sealed partial class PetArt {
    enum HumanGesture { None, Greeting, Metal }
    HumanGesture humanGesture;
    double humanGestureAt=Double.NegativeInfinity;
    int greetingSide=-1;
    public const double GreetingDuration=2.6, MetalDuration=3.9;
    public bool HumanGreetingActive {get{return HumanGestureActive && humanGesture==HumanGesture.Greeting;}}
    public bool MetalPracticeActive {get{return HumanGestureActive && humanGesture==HumanGesture.Metal;}}
    public bool HumanGestureActive {
        get {
            double age=Clock-humanGestureAt;
            return HumanForm && humanGesture!=HumanGesture.None && age>=0 &&
                age<(humanGesture==HumanGesture.Greeting?GreetingDuration:MetalDuration);
        }
    }
    public void BeginHumanGreeting() {
        if(!HumanForm)return;
        greetingSide=GazeX>.12?1:-1;
        humanGesture=HumanGesture.Greeting;humanGestureAt=Clock;InvalidateVisual();
    }
    public void BeginMetalPractice() {
        if(!HumanForm)return;
        humanGesture=HumanGesture.Metal;humanGestureAt=Clock;InvalidateVisual();
    }

    struct BoyPose {
        public bool Active,OpenLeft,OpenRight,Smile;
        public double ShoulderL,ElbowL,ShoulderR,ElbowR,HeadTurn,HeadTilt,Lean,Stance,LookX,LookY,FaceYaw;
    }
    static double ActionBeat(double time,double from,double attack,double end,double release) {
        return Ease((time-from)/attack)*(1-Ease((time-end)/release));
    }
    // The live gaze is already smoothed in PetWindow.Animate. Center this
    // small range around the raised hand so nearby cursor travel is visible.
    double MetalAimX {get{return Math.Max(-1,Math.Min(1,(GazeX+.27)*2.7));}}
    double MetalAimY {get{return Math.Max(-1,Math.Min(1,(GazeY+.05)*2.4));}}
    BoyPose ReadBoyPose() {
        var pose=new BoyPose();
        if(!HumanForm || Sleeping)return pose;
        if(MasterActive) {
            double t=Clock-masterAt;
            double watch=ActionBeat(t,.12,.55,4.8,.55);
            double reach=ActionBeat(t,1.24,.60,4.15,.64);
            double aim=ActionBeat(t,2.25,.48,3.37,.42);
            double bow=ActionBeat(t,4.34,.30,4.78,.43);
            pose.Active=true;pose.OpenLeft=reach>.18;
            pose.ShoulderL=37*reach+12*aim;pose.ElbowL=57*reach+19*aim;
            pose.ShoulderR=-3*reach;pose.ElbowR=3*reach;
            pose.HeadTurn=-watch;pose.HeadTilt=-8*watch+6*bow;pose.Lean=-3*watch-5*bow;
            pose.Stance=reach*.68;pose.LookX=-7*watch;pose.LookY=-5.5*watch+6*bow;pose.Smile=true;
            return pose;
        }
        if(!HumanGestureActive)return pose;
        double age=Clock-humanGestureAt;
        pose.Active=true;
        if(humanGesture==HumanGesture.Greeting) {
            double turn=ActionBeat(age,.02,.36,2.11,.45);
            double arm=ActionBeat(age,.25,.39,1.93,.47);
            double greeting=ActionBeat(age,.58,.23,1.72,.23)*Math.Sin((age-.56)*12.5);
            pose.Smile=true;
            double shoulder=38*arm+2*greeting,elbow=118*arm+7*greeting;
            if(greetingSide<0) {
                pose.OpenLeft=arm>.19;
                pose.ShoulderL=shoulder;pose.ElbowL=elbow;pose.ShoulderR=3*turn;pose.ElbowR=8*turn;
            } else {
                pose.OpenRight=arm>.19;
                pose.ShoulderR=-shoulder;pose.ElbowR=-elbow;pose.ShoulderL=-3*turn;pose.ElbowL=-8*turn;
            }
            pose.HeadTurn=greetingSide*turn;pose.HeadTilt=greetingSide*7*turn;
            pose.Lean=greetingSide*3.5*arm;pose.Stance=.48*arm;
            pose.LookX=greetingSide*7*turn;pose.LookY=-2*turn;
        } else {
            double brace=ActionBeat(age,.05,.42,3.32,.46);
            double lift=ActionBeat(age,.38,.69,2.88,.65);
            double settle=ActionBeat(age,1.1,.43,2.64,.44);
            pose.OpenLeft=lift>.18;
            pose.ShoulderL=43*lift-3*MetalAimX*settle;pose.ElbowL=55*lift+(12-5*MetalAimY)*settle;
            pose.ShoulderR=-3*brace;pose.ElbowR=3*settle;
            pose.HeadTurn=-brace;pose.HeadTilt=-4*lift;pose.Lean=-3*lift;pose.Stance=brace;
            pose.LookX=-6.5*brace+3.2*MetalAimX*settle;
            pose.LookY=4*brace-8.8*lift+3.2*MetalAimY*settle;
        }
        return pose;
    }

    // The ends and the middle share one continuous, rectangular metal strip.
    // Roll changes the visible face thickness; bow changes its silhouette.
    static void DrawStrip(DrawingContext d,double x,double y,double angle,double scale,double bow,double roll) {
        d.PushTransform(new TranslateTransform(x,y));
        d.PushTransform(new RotateTransform(angle));
        d.PushTransform(new ScaleTransform(scale,scale));
        double halfWidth=2.2+1.2*Math.Cos(roll);
        double top=-halfWidth, bottom=halfWidth;
        var face=new StreamGeometry();
        using(var g=face.Open()) {
            g.BeginFigure(new Point(-15,top),true,true);
            g.QuadraticBezierTo(new Point(0,top+2*bow),new Point(15,top-1),true,false);
            g.LineTo(new Point(15,bottom-1),true,false);
            g.QuadraticBezierTo(new Point(0,bottom+2*bow),new Point(-15,bottom),true,false);
        }
        var fill=new LinearGradientBrush();
        fill.StartPoint=new Point(0,.5);fill.EndPoint=new Point(1,.5);
        double shine=.49+.26*Math.Sin(roll);
        fill.GradientStops.Add(new GradientStop(B("#728C99").Color,0));
        fill.GradientStops.Add(new GradientStop(B("#AFC4CB").Color,shine-.12));
        fill.GradientStops.Add(new GradientStop(B("#F4FCFA").Color,shine));
        fill.GradientStops.Add(new GradientStop(B("#91A9B3").Color,shine+.12));
        fill.GradientStops.Add(new GradientStop(B("#526E7D").Color,1));
        d.DrawGeometry(fill,P("#344958",.85),face);
        var rim=new StreamGeometry();
        using(var g=rim.Open()){
            g.BeginFigure(new Point(-14,top+.45),false,false);
            g.QuadraticBezierTo(new Point(0,top+.45+2*bow),new Point(14,top-.55),true,false);
        }
        d.DrawGeometry(null,P("#E5F4F5",.7),rim);
        d.Pop();d.Pop();d.Pop();
    }
    static void DrawIronPiece(DrawingContext d,double x,double y,double angle,double scale) {
        DrawStrip(d,x,y,angle,scale,2.6,angle*Math.PI/90);
    }
    void DrawPracticePieces(DrawingContext d) {
        if(!MetalPracticeActive || MasterActive)return;
        double t=Clock-humanGestureAt;
        double visible=ActionBeat(t,.15,.32,3.43,.34);
        if(visible<=0)return;
        double lift=ActionBeat(t,.30,.78,2.92,.67);
        double guide=ActionBeat(t,.94,.38,2.66,.42);
        double bend=ActionBeat(t,1.1,.65,2.49,.65);
        double x=31+4*lift+10*guide*MetalAimX;
        double y=136-67*lift+guide*(10*MetalAimY+1.1*Math.Sin(t*3.5));
        d.PushOpacity(visible);
        DrawStrip(d,x,y,-20+lift*13+guide*(10*MetalAimX+8*Math.Sin(t*2)),1.05,-1+13*bend,t*2.8);
        d.Pop();
    }
}
}
