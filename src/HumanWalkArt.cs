using System;
using System.Windows;
using System.Windows.Media;

namespace XiaoheiDesktop {
public sealed partial class PetArt {
    const double WalkCycle = 352;
    double walkDistance, walkFacing, walkWeight, heldBall;
    bool measuredHumanMotion;

    internal void UpdateHumanMotion(double dx,double dt,bool carried,bool playing,double direction,double ball) {
        measuredHumanMotion=true;
        var frame=SpriteBounds();
        double distance=frame.Height>0?Math.Abs(dx)*208/(frame.Height*.19):0;
        bool moving=HumanForm && !Sleeping && !carried && distance>.015 && dt>0;
        double target=HumanForm && !Sleeping && !carried ? (moving?Math.Sign(dx):playing?direction:0) : 0;
        walkFacing+=(target-walkFacing)*Unit(dt*14);
        double speed=moving?distance/dt:0;
        walkWeight+=(Unit(speed/310)-walkWeight)*Unit(dt*(moving?13:18));
        if(moving)walkDistance=(walkDistance+distance)%WalkCycle;
        heldBall=HumanForm?ball:0;
    }

    void CopyHumanMotion(PetArt source) {
        measuredHumanMotion=source.measuredHumanMotion;
        walkDistance=source.walkDistance;walkFacing=source.walkFacing;
        walkWeight=source.walkWeight;heldBall=source.heldBall;
    }

    // One foot stays on the floor and travels backwards at the same rate as
    // the window moves forwards. It lifts only on the recovery half of a step.
    static Point WalkingFoot(double phase,double weight,double hip) {
        const double contact=.55, reach=WalkCycle*contact*.5;
        double t=phase%1.0;
        if(t<contact)return new Point(hip+weight*(reach-t*WalkCycle),1044);
        double swing=(t-contact)/(1-contact);
        return new Point(hip+weight*(-reach+2*reach*Ease(swing)),1044-75*weight*Math.Sin(Math.PI*swing));
    }

    static void DrawSideLeg(DrawingContext d,Point hip,Point foot,bool far) {
        Vector reach=foot-hip;
        double distance=Math.Min(reach.Length,329), half=distance*.5;
        Vector axis=reach;axis.Normalize();
        Vector forward=new Vector(axis.Y,-axis.X);
        var knee=hip+axis*half+forward*Math.Sqrt(165*165-half*half);
        string cloth=far?"#393835":Trousers;
        var leg=new StreamGeometry();
        using(var path=leg.Open()) {
            path.BeginFigure(hip+new Vector(45,-38),true,true);
            path.QuadraticBezierTo(knee+forward*48,knee+forward*44,true,true);
            path.QuadraticBezierTo(knee+reach*.22+forward*41,foot+forward*32,true,true);
            path.QuadraticBezierTo(foot+new Vector(0,10),foot-forward*32,true,true);
            path.QuadraticBezierTo(knee+reach*.2-forward*43,knee-forward*43,true,true);
            path.QuadraticBezierTo(knee-reach*.29-forward*49,hip+new Vector(-45,-38),true,true);
        }
        d.PushTransform(new TranslateTransform(foot.X,foot.Y));
        d.PushTransform(new RotateTransform((1044-foot.Y)*.23));
        Path(d,"M-30,-13 Q-14,-22 11,-12 L23,12 Q41,15 61,27 Q71,33 69,46 Q58,56 34,55 L-30,55 Q-43,53 -42,43 L-37,6 Z",far?"#262629":ShoeUpper,HumanInk,4.2);
        Path(d,"M12,12 Q38,12 48,24 L42,31 Q22,24 9,25 Z",far?"#7E6C25":ShoeStrap,HumanInk,3.8);
        Path(d,"M-41,44 Q-25,41 2,45 Q39,51 69,41 L69,47 Q65,60 33,60 L-29,60 Q-40,58 -41,44 Z",far?"#A59D91":ShoeSole,HumanInk,3.5);
        d.Pop();d.Pop();
        d.DrawGeometry(B(cloth),P(HumanInk,4),leg);
    }

    void DrawWalkingBoy(DrawingContext d,double facing,double cycle,double weight) {
        // The face and both shoes point along the route in the three-quarter pose.
        double sign=facing<0?-1:1;
        d.PushTransform(new ScaleTransform(sign,1));
        d.PushTransform(new ScaleTransform(.19,.19));
        d.PushTransform(new TranslateTransform(-400,-1104));
        double swing=Math.Cos(cycle*2*Math.PI)*weight;
        double hipY=717-7*weight+8*weight*Math.Cos(cycle*4*Math.PI);
        DrawSideLeg(d,new Point(418,hipY-9),WalkingFoot(cycle+.5,weight,420)+new Vector(0,-14),true);
        DrawSideLeg(d,new Point(379,hipY),WalkingFoot(cycle,weight,376),false);
        d.PushTransform(new TranslateTransform(0,hipY-717));
        Path(d,"M330,684 Q389,676 470,691 L461,720 Q413,727 373,721 L335,717 Z",Trousers,null,0);
        d.Pop();

        d.PushTransform(new TranslateTransform(7,hipY-716));
        d.PushTransform(new RotateTransform(4+3.2*weight,400,704));
        d.PushTransform(new ScaleTransform(.73,1,400,450));
        DrawGestureSleeve(d,false,-21+28*swing,-12,false,false);
        DrawTee(d);
        DrawGestureSleeve(d,true,-6+27*swing-66*heldBall,-18-14*heldBall,false,false);
        d.Pop();
        d.PushTransform(new TranslateTransform(14,-2));
        d.PushTransform(new RotateTransform(2,400,391));
        DrawReferenceHead(d,false,new BoyPose{Active=true,FaceYaw=.90,LookX=9,LookY=2+2*heldBall});
        d.Pop();d.Pop();
        d.Pop();d.Pop();d.Pop();
    }
}
}
