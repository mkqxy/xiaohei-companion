using System;
using System.Windows;
using System.Windows.Media;

namespace XiaoheiDesktop {
public sealed partial class PetArt {
    // Outline both layers around the same shoulder, elbow and wrist. The T-shirt hem sits
    // above the elbow; only the continuous undershirt goes around the joint.
    static void DrawGestureSleeve(DrawingContext d, bool left, double shoulderAngle, double elbowAngle, bool openHand, bool palmUp) {
        if(!left) d.PushTransform(new ScaleTransform(-1,1,395,0));
        double upper = (13 + shoulderAngle * .72) * Math.PI / 180;
        double lower = (5 + shoulderAngle * .78 + elbowAngle * .93) * Math.PI / 180;
        var arm = new Vector(-Math.Sin(upper),Math.Cos(upper));
        var forearm = new Vector(-Math.Sin(lower),Math.Cos(lower));
        var n = new Vector(arm.Y,-arm.X);
        var m = new Vector(forearm.Y,-forearm.X);
        var shoulder = new Point(302,452);
        var elbow = shoulder + arm * 128;
        var wrist = elbow + forearm * 116;
        var hem = elbow - arm * 38;

        d.PushTransform(new TranslateTransform(wrist.X,wrist.Y));
        d.PushTransform(new RotateTransform(lower * 180 / Math.PI + (openHand && !palmUp ? 10+elbowAngle*.12 : 0)));
        if(openHand && palmUp) {
            // The thumb silhouettes above the palm; the other fingers curl
            // together beneath the weights, with a rounded line to the wrist.
            Path(d,"M-17,-5 Q-17,3 -20,9 Q-28,22 -24,27 Q-20,31 -15,25 L-10,18 Q-7,28 -9,40 Q-12,54 -6,56 Q-2,58 3,49 Q12,48 15,39 Q23,29 19,14 L15,-5 Z",HumanSkin,HumanInk,3.1);
            Path(d,"M3,49 Q7,44 8,36",null,"#715D52",2);
        } else if(openHand) {
            Path(d,"M-15,-6 Q-17,3 -20,10 Q-30,17 -29,22 Q-27,28 -19,24 L-12,20 Q-12,32 -14,45 Q-15,52 -10,52 Q-5,51 -3,36 L-3,54 Q-3,60 2,59 Q7,58 8,36 L10,51 Q11,56 15,53 Q19,50 17,31 L20,41 Q23,45 26,40 Q28,36 22,15 Q20,7 14,-6 Z",HumanSkin,HumanInk,3.2);
        } else {
            Path(d,"M-18,-7 Q-21,13 -14,29 Q-9,40 -2,38 Q2,42 8,36 Q17,34 17,22 L16,-6 Z",HumanSkin,HumanInk,3.2);
        }
        d.Pop();d.Pop();

        var sleeve = new StreamGeometry();
        using(var g=sleeve.Open()) {
            // Offset one rounded centreline so both outlines follow the same
            // bend. Sampling its tangent avoids a cusp on a deeply bent elbow.
            const int steps=18;
            var outside=new Point[steps+1];
            var inside=new Point[steps+1];
            Point start=elbow-arm*65, end=elbow+forearm*65;
            for(int i=0;i<=steps;i++) {
                double t=i/(double)steps;
                Point a=start+(elbow-start)*t, b=elbow+(end-elbow)*t;
                Point center=a+(b-a)*t;
                Vector tangent=b-a;tangent.Normalize();
                var normal=new Vector(tangent.Y,-tangent.X);
                double radius=23.5-1.5*t;
                outside[i]=center-normal*radius;
                inside[i]=center+normal*radius;
            }
            g.BeginFigure(outside[0],true,true);
            for(int i=1;i<=steps;i++)g.LineTo(outside[i],true,true);
            g.LineTo(wrist-m*19,true,true);
            g.QuadraticBezierTo(wrist+forearm*3,wrist+m*19,true,false);
            for(int i=steps;i>=0;i--)g.LineTo(inside[i],true,true);
        }
        d.DrawGeometry(B(LongSleeve),P(HumanInk,3.3),sleeve);
        var shirt = new StreamGeometry();
        using(var g=shirt.Open()) {
            g.BeginFigure(shoulder+n*24-arm*27,true,true);
            g.QuadraticBezierTo(shoulder-n*23-arm*47,shoulder-n*29,true,false);
            g.QuadraticBezierTo(hem-n*32-arm*15,hem-n*29,true,false);
            g.QuadraticBezierTo(hem+arm*7,hem+n*27,true,false);
            g.QuadraticBezierTo(shoulder+arm*48+n*26,shoulder+n*24-arm*27,true,false);
        }
        d.DrawGeometry(B(Tee),P(HumanInk,3.8),shirt);
        if(!left)d.Pop();
    }
}
}
