using System;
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
        public double ShoulderL,ElbowL,ShoulderR,ElbowR,HeadTurn,HeadTilt,Lean,Stance,LookX,LookY;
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
            double shoulder=51*arm+3*greeting,elbow=97*arm+15*greeting;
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

    // Chamfered iron weights turn slowly enough for the second face and pale
    // bevel to remain distinct in a 170 px desktop character.
    static void DrawIronPiece(DrawingContext d,double x,double y,double angle,double scale) {
        d.PushTransform(new TranslateTransform(x,y));
        d.PushTransform(new RotateTransform(angle));
        d.PushTransform(new ScaleTransform(scale,scale));
        Path(d,"M-6,-3 L4,-4 L7,-1 L5,3 L-5,4 L-7,1 Z","#758C95","#303F48",1.1);
        Path(d,"M-6,-3 L4,-4 L7,-1 L-4,0 Z","#D8E5DF",null,0);
        Path(d,"M-4,0 L7,-1 L5,3 L-5,4 Z","#566D78",null,0);
        d.Pop();d.Pop();d.Pop();
    }
    void DrawPracticePieces(DrawingContext d) {
        if(!HumanGestureActive || humanGesture!=HumanGesture.Metal || MasterActive)return;
        double t=Clock-humanGestureAt;
        for(int i=0;i<3;i++){
            double lift=ActionBeat(t,.38+.14*i,.77,2.73+.10*i,.66);
            double visible=ActionBeat(t,.10+.05*i,.18,3.49+.07*i,.23);
            if(visible<=0)continue;
            double hover=ActionBeat(t,1.08+.14*i,.25,2.61+.1*i,.30);
            double x=28+12*i+(-1-i*2)*lift+hover*(10*MetalAimX+2*Math.Sin(t*3.1+i*1.25));
            double y=192-(i==1?135:118+i*3)*lift+hover*(10*MetalAimY+2.1*Math.Sin(t*4.1+i*1.5));
            d.PushOpacity(visible);
            DrawIronPiece(d,x,y,-15+7*i+lift*(28-16*i)+hover*9*Math.Sin(t*3+i),i==1?1.03:.85);
            d.Pop();
        }
    }
}
}
