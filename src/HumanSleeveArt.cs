using System;
using System.Windows;
using System.Windows.Media;

namespace XiaoheiDesktop {
public sealed partial class PetArt {
    // Outline both layers around the same shoulder, elbow and wrist. The outer
    // sleeve extends just past the bend, overlapping the green undershirt.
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
        var hem = elbow + forearm * 23;

        d.PushTransform(new TranslateTransform(wrist.X,wrist.Y));
        d.PushTransform(new RotateTransform(lower * 180 / Math.PI));
        if(openHand && palmUp) {
            // The thumb silhouettes above the palm; the other fingers curl
            // together beneath the weights, with a rounded line to the wrist.
            Path(d,"M-17,-5 Q-17,3 -20,9 Q-28,22 -24,27 Q-20,31 -15,25 L-10,18 Q-7,28 -9,40 Q-12,54 -6,56 Q-2,58 3,49 Q12,48 15,39 Q23,29 19,14 L15,-5 Z",HumanSkin,HumanInk,3.1);
            Path(d,"M3,49 Q7,44 8,36",null,"#715D52",2);
        } else if(openHand) {
            Path(d,"M-16,-6 Q-18,4 -18,13 Q-18,22 -13,32 Q-6,48 -1,46 Q2,45 0,38 Q5,47 9,43 Q11,41 7,33 Q14,40 17,36 Q18,33 13,24 L9,17 Q17,24 21,20 Q23,16 15,8 L13,-6 Z",HumanSkin,HumanInk,3.2);
        } else {
            Path(d,"M-18,-7 Q-21,13 -14,29 Q-9,40 -2,38 Q2,42 8,36 Q17,34 17,22 L16,-6 Z",HumanSkin,HumanInk,3.2);
        }
        d.Pop();d.Pop();

        var sleeve = new StreamGeometry();
        using(var g=sleeve.Open()) {
            g.BeginFigure(elbow-m*27-forearm*14,true,true);
            g.QuadraticBezierTo(elbow+forearm*40-m*31,wrist-m*21-forearm*3,true,false);
            g.QuadraticBezierTo(wrist+forearm*3,wrist+m*21,true,false);
            g.QuadraticBezierTo(elbow+forearm*49+m*26,elbow+m*26-forearm*12,true,false);
        }
        d.DrawGeometry(B(LongSleeve),P(HumanInk,3.7),sleeve);
        var shirt = new StreamGeometry();
        using(var g=shirt.Open()) {
            g.BeginFigure(shoulder+n*24-arm*27,true,true);
            g.QuadraticBezierTo(shoulder-n*23-arm*47,shoulder-n*29,true,false);
            g.QuadraticBezierTo(elbow-n*34-arm*14,elbow-n*34,true,false);
            g.QuadraticBezierTo(elbow-n*34+forearm*18,hem-m*31,true,false);
            g.QuadraticBezierTo(hem+forearm*5,hem+m*30,true,false);
            g.QuadraticBezierTo(elbow+m*29+forearm*3,elbow+n*27-arm*6,true,false);
            g.QuadraticBezierTo(shoulder+arm*52+n*27,shoulder+n*24-arm*27,true,false);
        }
        d.DrawGeometry(B(Tee),P(HumanInk,3.8),shirt);
        if(!left)d.Pop();
    }
}
}
