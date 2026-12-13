using System;
using System.Windows;
using System.Windows.Media;

namespace XiaoheiDesktop {
public sealed partial class PetArt {
    // One cycle is two steps. Use travelled distance in the model's coordinates
    // so the supporting shoe tracks the desk even at a different pet size.
    double walkPhase, walkFacing, walkWeight, walkPace, heldBall;
    double headYaw,lookAhead;
    bool measuredHumanMotion;
    static double Stride(double pace) { return 444+164*pace; }

    internal void UpdateHumanMotion(double dx,double dt,bool carried,bool playing,double direction,double ball) {
        measuredHumanMotion=true;
        var frame=SpriteBounds();
        double distance=frame.Height>0?Math.Abs(dx)*208/(frame.Height*.19):0;
        bool free=HumanForm && !Sleeping && !carried;
        bool moving=free && distance>.015 && dt>0;
        double speed=moving?distance/dt:0;
        if(moving) {
            if(walkWeight<.025)walkPhase=.24;
            walkFacing=Math.Sign(dx);
            walkPace+=(Ease((speed-400)/670)-walkPace)*Unit(dt*10);
            walkPhase=(walkPhase+Math.Min(dt*1.92,distance/Stride(walkPace)))%1;
        } else if(free && playing && Math.Abs(direction)>.25) {
            walkFacing=Math.Sign(direction);
        } else if(!free || walkWeight<.05)walkFacing=0;
        walkWeight+=(Unit(speed/195)-walkWeight)*Unit(dt*(moving?16:19));
        heldBall=free?Unit(ball):0;
        // The eyes lead. A full reversal passes through the front key before
        // the second ear disappears. No timer runs while drawing a preview.
        double target=moving?Math.Sign(dx):free&&playing?Math.Sign(direction):0;
        if(!moving && !playing && TrackGaze) {
            // Only track a nearby pointer while hovered. Keep a small dead zone
            // at the bridge of the nose so a stationary face does not jitter.
            target=.78*Math.Sign(GazeX)*Ease((Math.Abs(GazeX)-.018)/.32);
        }
        if(!free || Performing || GuestAttention || IsChangingForm || TailActive)target=0;
        double delta=Math.Max(0,Math.Min(dt,.06));
        lookAhead+=(target-lookAhead)*Unit(31*delta);
        double response=moving||playing?14:10;
        headYaw+=(target-headYaw)*(1-Math.Exp(-response*delta));
        if(Math.Abs(headYaw-target)<.004)headYaw=target;
    }

    void CopyHumanMotion(PetArt source) {
        measuredHumanMotion=source.measuredHumanMotion;
        walkPhase=source.walkPhase;walkPace=source.walkPace;walkFacing=source.walkFacing;
        walkWeight=source.walkWeight;heldBall=source.heldBall;
        headYaw=source.headYaw;lookAhead=source.lookAhead;
    }

    struct StepPose {
        public Point Ankle;
        public double Pitch, Bend;
    }

    static StepPose WalkingStep(double phase,double weight,double pace,double track) {
        // A brisk chase shortens support and adds a brief flight phase.
        double contact=.53-.13*pace;
        double t=phase%1, u=Unit((t-contact)/(1-contact));
        double lift=Math.Sin(Math.PI*u);
        double travel=t<contact?contact*.5-t:contact*(Ease(u)-.5);
        // Roll off the toe, clear the floor, then present the heel for landing.
        double toe=Ease((t-contact+.12)/.125)*(1-Ease((t-.58)/.21));
        double kick=Math.Sin(Math.PI*Unit(u/.74));
        kick=kick*kick*weight*pace;
        double heel=Ease((t-.8)/.16)+1-Ease(t/.085);
        double pitch=weight*((17+23*pace)*toe-8*heel);
        // Rotate around the heel/toe contact point, not around a floating ankle.
        double radians=pitch*Math.PI/180, c=Math.Cos(radians), s=Math.Sin(radians);
        double pivot=pitch>0?68:-40;
        double roll=Math.Max(0,Math.Max(69*c+4*s,(pitch>0?64:68)*c+pivot*s)-69);
        double rollX=pivot*(1-c)+66*s;
        return new StepPose {
            Ankle=new Point(track+weight*travel*Stride(pace)+rollX-74*kick,
                1035-roll-weight*(46+33*pace)*lift*lift-46*kick),
            Pitch=pitch, Bend=weight*(6+7*Math.Pow(Math.Sin(Math.PI*2*t),2)+(28+29*pace)*lift*lift)+18*kick
        };
    }

    static void DrawSideLeg(DrawingContext d,Point hip,StepPose step,bool far) {
        var foot=step.Ankle;
        var knee=hip+(foot-hip)*.50+new Vector(step.Bend,-2);
        // Fold the cuff in the local axis of the moving shin. At push-off a
        // vertical screen-space cuff would invert and leave a gap above the shoe.
        var cuffPitch=.78*Math.Atan2(knee.X-foot.X,foot.Y-knee.Y)*180/Math.PI+.22*step.Pitch;
        var cuff=new Matrix();
        cuff.Rotate(cuffPitch);
        cuff.Translate(foot.X,foot.Y);
        string cloth=far?"#3D3A39":Trousers;
        d.PushTransform(new TranslateTransform(foot.X,foot.Y));
        d.PushTransform(new RotateTransform(step.Pitch));
        Path(d,"M-43,-15 Q-15,-33 24,-15 L36,9 C58,17 88,19 86,47 Q76,65 33,64 L-37,64 Q-54,61 -51,38 Z",far?"#252629":ShoeUpper,HumanInk,4);
        Path(d,"M-12,12 Q6,-1 34,4 L53,17 Q21,13 1,29 Q-9,26 -12,12 Z",far?"#8D7123":ShoeStrap,HumanInk,3.6);
        Path(d,"M-51,44 C-16,51 6,47 33,43 Q71,36 86,43 Q87,58 68,64 Q51,71 4,69 L-40,68 Q-55,66 -51,44 Z",far?"#ABA399":ShoeSole,HumanInk,4);
        Path(d,"M-44,64 L6,65 M37,66 Q65,67 78,55",null,HumanInk,4);
        d.Pop();d.Pop();

        // A single outline from hip to cuff keeps the fabric continuous as it folds.
        var leg=new StreamGeometry();
        using(var path=leg.Open()) {
            path.BeginFigure(hip+new Vector(59,-38),true,true);
            path.BezierTo(hip+new Vector(61,28),knee+new Vector(62,-51),knee+new Vector(61,-6),true,true);
            path.BezierTo(knee+new Vector(58,31),cuff.Transform(new Point(74,-88)),cuff.Transform(new Point(47,-60)),true,true);
            path.QuadraticBezierTo(cuff.Transform(new Point(60,-43)),cuff.Transform(new Point(39,-20)),true,true);
            path.QuadraticBezierTo(cuff.Transform(new Point(22,4)),cuff.Transform(new Point(-38,-9)),true,true);
            path.QuadraticBezierTo(cuff.Transform(new Point(-67,-18)),cuff.Transform(new Point(-53,-54)),true,true);
            var fold=knee+new Vector(-61-step.Bend*.23,4);
            path.BezierTo(cuff.Transform(new Point(-73,-81)),fold+(foot-knee)*.22,fold,true,true);
            path.QuadraticBezierTo(hip+new Vector(-62,42),hip+new Vector(-59,-38),true,true);
        }
        d.DrawGeometry(B(cloth),P(HumanInk,4),leg);
        d.PushTransform(new MatrixTransform(cuff));
        Path(d,"M-45,-10 Q-26,-43 22,-26 Q33,-22 37,-9 Q0,4 -45,-10 Z",far?"#262628":ShoeUpper,HumanInk,3.4);
        Path(d,"M-48,-56 Q-24,-62 10,-48 M-41,-41 Q-24,-46 -13,-42",null,"#292623",3.8);
        d.Pop();
    }

    static void DrawWalkingArm(DrawingContext d,bool far,double swing,double pace,double weight,double carry) {
        // All limbs face right in model space. Only the whole figure is mirrored.
        double s=far?-swing:swing;
        double upper=4+13*weight*pace+(34+7*pace)*s;
        double elbow=-10-(14+40*pace)*weight+(9-4*pace)*s;
        if(!far) {
            upper+=(-32-upper)*carry;
            elbow+=(-37-elbow)*carry;
        } else {
            upper+=(-22-upper)*carry;
            elbow+=(-46-elbow)*carry;
        }
        string tee=far?"#1B1E24":Tee, green=far?"#647449":LongSleeve;
        d.PushTransform(new TranslateTransform((far?430:368)-s*24*(1-carry),461-4*s*s));
        d.PushTransform(new RotateTransform(upper));
        d.PushTransform(new TranslateTransform(0,135));
        d.PushTransform(new RotateTransform(elbow));
        Path(d,"M-24,86 L-24,119 Q-24,132 -8,140 Q7,146 22,136 Q32,128 28,113 L24,94 Z",far?"#E9CA9B":HumanSkin,HumanInk,4);
        Path(d,"M26,115 Q18,108 12,115 L8,124 Q9,131 16,128",null,"#584139",3);
        Path(d,"M-37,0 Q-40,7 -34,38 Q-41,65 -32,78 L-33,98 Q-5,107 31,99 L31,83 Q40,64 33,53 Q39,14 35,0 C35,-44 -37,-44 -37,0 Z",green,HumanInk,4);
        Path(d,"M-31,78 Q-6,73 11,83 M16,77 L32,69",null,"#414C32",3);
        d.Pop();d.Pop();
        Path(d,"M-37,-25 C-54,0 -46,52 -51,96 Q-55,120 -45,131 Q-2,145 45,132 Q49,112 42,79 L39,9 Q35,-18 19,-28",tee,null,0);
        Path(d,"M-37,-25 C-54,0 -46,52 -51,96 Q-55,120 -45,131 Q-2,145 45,132 Q49,112 42,79 L39,9",null,HumanInk,4);
        Path(d,"M-48,108 L-40,109 L-39,125 L-47,124 Z","#ABB38D",HumanInk,2.5);
        d.Pop();d.Pop();
    }

    void DrawWalkingBoy(DrawingContext d,double facing,double cycle,double weight,double pace) {
        double angle=2*Math.PI*cycle;
        double swing=Math.Cos(angle-.12)*weight;
        double bob=weight*((7+9*pace)*Math.Cos(2*angle-.7-.64*pace)-2-7*pace);
        double lean=weight*(.45+2.8*pace+.35*Math.Sin(2*angle-.5))*(1-heldBall);
        d.PushTransform(new ScaleTransform(facing<0?-1:1,1));
        d.PushTransform(new ScaleTransform(.19,.19));
        d.PushTransform(new TranslateTransform(-400,-1104));
        d.PushTransform(new TranslateTransform(0,bob));
        d.PushTransform(new RotateTransform(lean,400,705));
        DrawWalkingArm(d,true,swing,pace,weight,heldBall);
        d.Pop();d.Pop();
        double spread=48-38*weight;
        d.PushTransform(new TranslateTransform(0,-8));
        DrawSideLeg(d,new Point(436,733+bob),WalkingStep(cycle+.5,weight,pace,400+spread),true);
        d.Pop();
        DrawSideLeg(d,new Point(364,725+bob),WalkingStep(cycle,weight,pace,400-spread),false);
        d.PushTransform(new TranslateTransform(0,bob));
        d.PushTransform(new RotateTransform(lean,400,705));
        Path(d,"M370,363 L429,363 L431,399 Q490,428 464,459 L339,451 Q330,424 370,400 Z",HumanSkin,HumanInk,4);
        Path(d,"M354,407 Q311,418 301,454 Q296,502 304,560 Q307,603 294,652 Q290,664 298,677 L296,702 C339,717 461,717 508,698 L506,676 Q513,658 507,636 Q499,577 506,543 Q519,482 496,441 Q477,415 443,408 Z",Tee,HumanInk,4);
        Path(d,"M355,406 Q393,415 438,403 L461,414 Q415,439 335,417 Z",CollarGreen,HumanInk,4);
        Path(d,"M318,674 Q382,692 455,680 M402,662 Q457,659 494,643",null,"#10141A",3.6);
        DrawWalkingArm(d,false,swing,pace,weight,heldBall);
        d.PushTransform(new TranslateTransform(1.8*swing,6-bob*.24));
        d.PushTransform(new RotateTransform(-1.8+.9*weight*Math.Sin(2*angle)-lean*.68,400,390));
        DrawWalkingHead(d,weight*Math.Sin(2*angle-1.1),facing);
        d.Pop();
        d.Pop();d.Pop();d.Pop();d.Pop();d.Pop();d.Pop();
    }
}
}
