using System;
using System.Windows;
using System.Windows.Media;

namespace XiaoheiDesktop {
public sealed partial class PetArt {
    // Local drawing frame: the collar is at (183,362). The profile is a
    // separate drawing. In-betweens use corresponding cubic control points,
    // leaving the eye shapes and the expression independent of the outline.
    sealed class CelCurve {
        const int Steps=64;
        readonly int[] front, profile;
        // Optional unstroked closing corner hides the seam under the next lock.
        readonly Point? closure;
        readonly Geometry[] strokes=new Geometry[Steps+1];
        public CelCurve(int[] a,int[] b,Point? corner=null) {
            closure=corner;
            if(a.Length!=b.Length || a.Length%6!=2)throw new ArgumentException("Incompatible keys");
            front=a;profile=b;
        }
        Point At(int i,double t){
            return new Point(front[i]+(profile[i]-front[i])*t,front[i+1]+(profile[i+1]-front[i+1])*t);
        }
        // Sample the same cubic as the painted silhouette. Bind the sprout
        // to an arc parameter rather than blending its screen coordinates.
        public Point OnArc(double turn,int segment,double u) {
            double t=Math.Round(Unit(turn)*Steps)/Steps;
            int k=segment*6;
            Point a=At(k,t), b=At(k+2,t), c=At(k+4,t), e=At(k+6,t);
            Point ab=a+(b-a)*u, bc=b+(c-b)*u, ce=c+(e-c)*u;
            Point abc=ab+(bc-ab)*u, bce=bc+(ce-bc)*u;
            return abc+(bce-abc)*u;
        }
        public void Paint(DrawingContext d,double t,string fill,string stroke,double width) {
            int i=(int)Math.Round(Unit(t)*Steps);
            if(strokes[i]==null) {
                double u=i/(double)Steps;
                var g=new StreamGeometry();
                using(var c=g.Open()) {
                    c.BeginFigure(At(0,u),true,false);
                    for(int p=2;p<front.Length;p+=6)
                        c.BezierTo(At(p,u),At(p+2,u),At(p+4,u),true,true);
                    if(closure.HasValue)c.LineTo(closure.Value,false,false);
                }
                g.Freeze();strokes[i]=g;
            }
            d.DrawGeometry(fill==null?null:B(fill),stroke==null?null:P(stroke,width),strokes[i]);
        }
    }

    // The tufted nape and the ear root occupy more of the silhouette in profile.
    static readonly CelCurve Nape=new CelCurve(
        new[]{186,165, 120,156,78,195,90,272, 72,274,68,297,84,306,
              79,317,87,330,99,327, 101,340,109,343,118,339,
              121,350,134,354,141,346, 148,354,155,355,166,342,
              172,346,193,345,200,342, 211,355,218,354,225,346,
              232,354,245,350,248,339, 257,343,265,340,267,327,
              279,330,287,317,282,306, 298,297,294,274,276,272,
              288,195,246,156,180,165},
        new[]{189,164, 120,152,96,179,81,246, 66,246,58,260,70,273,
              54,281,53,302,74,311, 70,324,81,330,96,325,
              89,342,101,349,116,340, 114,357,130,361,143,352,
              149,361,157,360,166,348, 180,355,201,353,212,350,
              222,355,238,364,247,349, 257,346,262,338,261,326,
              269,322,270,300,263,290, 270,280,272,265,267,250,
              267,187,232,153,183,164});
    // Cut the cheek at the neck. Its silhouette turns in slightly at the
    // temple and becomes a single generous arc from the cheek to the chin.
    static readonly CelCurve Cheeks=new CelCurve(
        new[]{180,339, 144,339,119,324,118,302, 117,288,117,274,118,260,
              118,227,142,196,183,196, 224,196,248,227,248,260,
              249,274,249,288,248,302, 247,324,222,339,186,339},
        new[]{163,345, 149,337,145,320,145,298, 145,275,153,245,156,230,
              163,191,183,184,215,188, 249,190,276,226,266,273,
              262,292,273,300,271,318, 269,343,245,353,206,351});
    static readonly CelCurve EarShell=new CelCurve(
        new[]{123,194, 102,177,79,165,65,171, 57,176,59,203,65,223,
              53,222,52,240,69,246, 55,256,62,272,81,268,
              72,286,92,295,104,283, 114,287,127,271,128,251},
        new[]{150,189, 118,177,79,195,71,208, 64,218,69,239,77,264,
              60,260,59,278,78,284, 63,297,80,308,89,302,
              88,315,98,321,112,314, 111,326,120,321,137,309});
    static readonly CelCurve EarCap=new CelCurve(
        new[]{65,172, 79,164,104,175,123,194, 113,198,106,202,102,210,
              95,188,79,174,65,172},
        new[]{71,209, 84,189,121,180,158,183, 144,189,133,203,126,215,
              115,203,87,197,71,209});
    static readonly CelCurve EarInner=new CelCurve(
        new[]{92,190, 79,185,71,197,78,208, 66,211,72,230,83,228,
              76,242,87,247,99,244, 94,255,107,262,115,258},
        new[]{111,208, 94,204,94,217,106,227, 89,230,89,245,101,250,
              92,261,98,276,116,274, 112,286,127,293,141,288},new Point(145,216));
    static readonly CelCurve SideLock=new CelCurve(
        new[]{120,232, 113,245,98,252,103,275, 91,288,92,318,104,319,
              104,336,118,340,131,328, 121,306,129,278,132,258},
        new[]{158,234, 151,248,110,258,119,279, 125,290,136,286,131,300,
              119,322,135,348,145,339, 150,367,192,354,171,271});
    static readonly CelCurve CrownTop=new CelCurve(
        new[]{87,229, 76,211,86,176,103,167, 100,142,112,133,127,146,
              143,157,146,132,183,132, 220,132,223,157,239,146,
              254,133,266,142,263,167, 280,176,290,211,279,229},
        new[]{166,182, 145,180,120,182,103,186, 108,176,119,167,132,167,
              156,167,169,131,224,153, 251,166,246,176,262,166,
              276,156,286,173,278,196, 295,204,308,242,288,264},new Point(201,178));
    static readonly CelCurve NearFringe=new CelCurve(
        new[]{116,176, 97,180,72,204,86,230, 90,236,94,234,99,227,
              95,251,112,277,127,267, 134,264,126,238,157,215},
        new[]{168,182, 144,188,113,220,127,249, 130,259,150,250,159,228,
              152,248,171,288,185,276, 191,270,185,238,220,216});
    static readonly CelCurve FarFringe=new CelCurve(
        new[]{250,176, 269,180,294,204,280,230, 276,236,272,234,267,227,
              271,251,254,277,239,267, 232,264,240,238,209,215},
        new[]{277,195, 298,208,307,241,290,264, 284,272,273,278,266,279,
              273,248,271,245,260,233, 256,229,249,218,247,209});
    static readonly CelCurve Bang=new CelCurve(
        new[]{153,205, 155,230,165,245,183,245, 201,245,211,230,213,205},
        new[]{219,204, 221,231,232,254,252,254, 270,254,277,232,273,205});
    // Behind the three separated tufts. This closes the arc above the eyes
    // without putting a line across the crown.
    static readonly CelCurve CrownFill=new CelCurve(
        new[]{91,208, 138,155,229,155,275,208, 252,213,221,202,183,217,
              145,202,114,213,91,208},
        new[]{123,213, 172,161,244,170,288,220, 278,248,259,222,227,224,
              195,207,158,223,123,213});

    void DrawWalkingHead(DrawingContext d,double bounce,double facing) {
        if(facing<0)d.PushTransform(new ScaleTransform(-1,1,400,390));
        double yaw=measuredHumanMotion?headYaw:Math.Sign(facing);
        DrawHeadModel(d,yaw,bounce,false,new BoyPose{Active=true,
            LookX=4.7*(measuredHumanMotion?lookAhead:Math.Sign(facing)),LookY=heldBall*4-.6});
        if(facing<0)d.Pop();
    }
}
}
