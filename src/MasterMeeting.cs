using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XiaoheiDesktop {
public sealed partial class PetWindow {
    public void VisitMaster() {
        if(Timer.Running){Say("等专注结束，再找师父练习吧。",3,true);return;}
        if(art.UsingCustomSkin && !art.HumanForm){Say("换回小黑的形象，就能和师父一起练习。",3,true);return;}
        StopGuestPlay();art.CancelTail();
        PlayAnimation(art.HumanForm?"waving":"idle",null);
        bubble.Visibility=Visibility.Collapsed;
        art.BeginMasterMeeting();
        UpdateFormLayout(true);
        if(art.HumanForm){
            CueAfter("human-master",.76);
            if(!audio.HasClip("human-master"))Say("师父！",2,false);
        }
        else CueAfter("master-sleeve",2.06);
    }
}

public sealed partial class PetArt {
    double masterAt=double.NegativeInfinity,callAt=double.NegativeInfinity,mouthAt=double.NegativeInfinity;
    double[] mouth;
    public bool MasterActive {get{return Clock-masterAt>=0 && Clock-masterAt<5.8;}}
    bool CatCallActive {get{return !HumanForm && Clock-callAt>=0 && (Clock-callAt<1.84 || MouthActive);}}
    internal bool Performing {get{return MasterActive || CatCallActive || MouthActive || HumanGestureActive;}}
    int MouthFrame {get{return mouth==null?-1:(int)((Clock-mouthAt)*25);}}
    internal bool MouthActive {get{return mouth!=null && Clock>=mouthAt && MouthFrame<mouth.Length;}}
    double MouthAmount {get{return MouthActive?mouth[MouthFrame]:0;}}
    internal void BeginMouth(double[] track){mouth=track;mouthAt=Clock;}
    internal bool ClearMouth(){bool playing=MouthActive;mouth=null;return playing;}
    public void BeginMasterMeeting(){masterAt=Clock;InvalidateVisual();}
    public void BeginCatCall(){callAt=Clock;InvalidateVisual();}
    internal void CancelActing(){masterAt=callAt=double.NegativeInfinity;humanGesture=HumanGesture.None;ClearMouth();}
    void CopyActing(PetArt other){
        masterAt=other.masterAt;callAt=other.callAt;mouthAt=other.mouthAt;mouth=other.mouth;
        humanGesture=other.humanGesture;humanGestureAt=other.humanGestureAt;greetingSide=other.greetingSide;
    }

    void DrawCatCall(DrawingContext d,SpriteAtlas atlas) {
        Rect r=SpriteBounds();
        double t=Clock-callAt;
        d.PushTransform(new TranslateTransform(r.X,r.Y));
        d.PushTransform(new ScaleTransform(r.Width/192,r.Height/208));
        double rise=Math.Sin(Math.PI*Unit(t/.51));
        double curl=Ease((t-.37)/.53)*(1-Ease((t-1.12)/.57));
        double stretch=Ease((t-.29)/.54)*(1-Ease((t-1.06)/.53));
        double wiggle=curl*Math.Sin((t-.84)*11);
        const string ink="#392521",fur="#0A0604";
        // Keep the face and the four paws readable as he rolls onto his side.
        // The haunch stays on the grass. The tail, feet and head trail in turn.
        double bx=96+23*stretch, by=166-5*stretch-7*Math.Sin(Math.PI*stretch);
        // Slide the tail behind the haunch, then curl its tip up on the far side.
        var tail=new StreamGeometry();
        using(var c=tail.Open()) {
            c.BeginFigure(new Point(77+47*stretch,by+12),false,false);
            c.BezierTo(new Point(48+96*stretch,187-8*stretch),
                new Point(35+139*stretch,173+5*stretch),
                new Point(32+139*stretch,156-21*stretch-5*rise+5*wiggle),true,false);
        }
        d.DrawGeometry(null,new Pen(B(ink),26){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round},tail);
        d.DrawGeometry(null,new Pen(B(fur),18){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round},tail);
        d.PushTransform(new TranslateTransform(bx,by));
        d.PushTransform(new RotateTransform(-76*stretch));
        d.PushTransform(new ScaleTransform(1-.18*curl,1-.12*curl));
        Path(d,"M-21,-41 Q-54,11 -31,27 Q-24,33 0,29 Q24,33 31,27 Q53,11 21,-41Z",fur,ink,4);
        for(int side=-1;side<=1;side+=2) {
            double bend=stretch*(side<0?45:8)+wiggle*side*5;
            d.PushTransform(new ScaleTransform(side,1));
            d.PushTransform(new RotateTransform(-side*bend,13,-5));
            Path(d,"M23,-9 C27,7 29,30 16,32 Q0,36 3,-7",fur,ink,3.6);
            d.Pop();d.Pop();
        }
        d.Pop();d.Pop();d.Pop();
        double hx=96-21*curl,hy=80+54*curl-4*rise;
        d.PushTransform(new TranslateTransform(hx,hy));
        d.PushTransform(new RotateTransform(-61*curl+5*rise+2*wiggle));
        d.PushTransform(new ScaleTransform(1-.21*curl,1-.21*curl));
        d.PushTransform(new TranslateTransform(-96,-80));
        if(atlas!=null) {
            d.PushClip(Geo("M0,0 H192 V137 H135 L112,141 L80,141 L57,137 H0Z"));
            int blink=t>.94 && t<1.12?3:0;
            d.DrawImage(atlas.Frame(0,blink),new Rect(0,0,192,208));
            d.Pop();
        } else {
            d.PushTransform(new ScaleTransform(.52,.59));DrawHead(d,Clock);d.Pop();
        }
        double open=MouthAmount;
        if(open>.03) {
            d.PushTransform(new ScaleTransform(1,1+open*.59,96,113));
            Path(d,"M88,114 Q96,113 104,114 Q102,121 96,126 Q91,122 88,114 Z","#5F8991","#362220",2.7);
            d.Pop();
        }
        d.Pop();d.Pop();d.Pop();d.Pop();
        DrawHeyxiuBody(d,new Point(144+17*curl,188-4*curl),1.18,1,1,0,0);
        d.Pop();d.Pop();
    }

    void DrawMasterMeeting(DrawingContext d,SpriteAtlas atlas) {
        double t=Clock-masterAt;
        double size=Math.Min(ActualWidth/200,ActualHeight/208);
        if(size<=0)return;
        d.PushTransform(new TranslateTransform((ActualWidth-200*size)/2,ActualHeight-208*size));
        d.PushTransform(new ScaleTransform(size,size));
        double arrive=Ease(t/.63),leave=Ease((t-5.08)/.72),opacity=arrive*(1-leave);
        double catchPose=Ease((t-1.35)/.5)*(1-Ease((t-3.45)/.55));
        d.PushOpacity(opacity);
        d.PushTransform(new TranslateTransform(-16*(1-arrive)-13*leave,0));
        DrawMaster(d,t,catchPose,HumanForm);
        d.Pop();d.Pop();

        // The cat springs towards his open hand,
        // settles in the crook of his arm, then springs back to the ground.
        double up=Ease((t-1.22)/.84),down=Ease((t-3.55)/.82),held=up*(1-down);
        double arc=Math.Sin(Math.PI*up)+Math.Sin(Math.PI*down);
        double catX=142-58*held,catY=200-123*held-24*arc;
        if(HumanForm){
            double stage=arrive*(1-leave),boyScale=1-.39*stage;
            d.PushTransform(new TranslateTransform(100+45*stage-96*boyScale,200-198*boyScale));
            d.PushTransform(new ScaleTransform(boyScale,boyScale));
            DrawBoy(d,false);d.Pop();d.Pop();
            double away=Ease((t-1.27)/1.04),back=Ease((t-3.27)/.95);
            double x=82+22*away*(1-back);
            double y=80+41*away*(1-back)-12*(Math.Sin(Math.PI*away)+Math.Sin(Math.PI*back));
            double hovering=ActionBeat(t,2.18,.21,3.19,.28);
            double visible=ActionBeat(t,.90,.32,4.19,.28);
            if(visible>0){
                d.PushOpacity(visible);
                DrawIronPiece(d,x,y+1.3*hovering*Math.Sin(4*t),-13+31*away-25*back,.77);
                d.Pop();
            }
        } else {
            double squash=1-.055*Math.Sin(Math.PI*Unit((t-2.06)/.17))-.073*Math.Sin(Math.PI*Unit((t-4.37)/.20));
            d.PushTransform(new TranslateTransform(catX,catY));
            d.PushTransform(new RotateTransform(-6*arc+4.2*held));
            double scale=.39-.17*held;
            d.PushTransform(new ScaleTransform(scale,scale*squash));
            d.PushTransform(new TranslateTransform(-96,-199));
            double tucked=Ease((held-.27)/.67);
            d.PushOpacity(1-tucked);
            DrawSoloCat(d,atlas,false);
            d.Pop();
            if(tucked>0) {
                d.PushOpacity(tucked);
                DrawHeldCat(d,t);
                d.Pop();
            }
            d.Pop();d.Pop();d.Pop();d.Pop();
            DrawHeyxiuBody(d,new Point(162,196),.43,.94,1,0,0);
        }
        d.Pop();d.Pop();
    }

    static void DrawHeldCat(DrawingContext d,double t) {
        const string fur="#0A0807",ink="#3B2926";
        double breath=.85*Math.Sin(4*t);
        d.PushTransform(new ScaleTransform(1,1+.012*breath,87,177));
        Path(d,"M109,164 Q138,172 146,153 C152,137 151,125 156,124 Q166,125 165,142 Q165,174 144,184 Q130,191 110,182 Z",fur,ink,3.8);
        Path(d,"M47,145 Q60,128 83,128 Q106,130 125,143 Q145,153 142,168 Q138,184 117,187 Q94,195 72,185 Q52,181 45,166 Z",fur,ink,4.1);
        Path(d,"M85,158 Q93,146 107,148 Q119,153 117,165 Q116,177 108,182 M112,176 Q121,170 128,175",null,ink,2.9);
        // Head turns into his sleeve: a sliver of the far eye remains visible
        // just below the raised ear. The forepaws fold against the chest.
        Path(d,"M44,145 Q29,140 24,129 Q17,115 22,103 Q29,85 50,81 Q68,77 83,88 Q99,98 100,114 Q104,133 89,148 Q73,159 55,153 Z",fur,ink,4.1);
        Path(d,"M27,107 Q24,96 30,84 Q44,84 57,95 L61,106 Z","#ACCA98",ink,3.3);
        Path(d,"M68,86 L77,76 Q86,81 90,94 Z",fur,ink,2.5);
        Path(d,"M26,116 Q22,119 24,126 Q28,129 29,121 Z","#F4EBC5",ink,1.7);
        Path(d,"M42,147 Q55,143 62,154 Q68,164 78,165 M48,154 Q54,165 64,170",null,ink,3);
        d.Pop();
    }

    static readonly Lazy<BitmapSource[]> mentorPoses = new Lazy<BitmapSource[]>(LoadMentorPoses);

    static BitmapSource[] LoadMentorPoses() {
        using(var stream=typeof(PetArt).Assembly.GetManifestResourceStream("Xiaohei.Mentor.png")) {
            var atlas=new BitmapImage();
            atlas.BeginInit();
            atlas.CacheOption=BitmapCacheOption.OnLoad;
            atlas.StreamSource=stream;
            atlas.EndInit();
            atlas.Freeze();
            var poses=new BitmapSource[6];
            int width=atlas.PixelWidth/poses.Length;
            for(int i=0;i<poses.Length;i++) {
                var cel=new CroppedBitmap(atlas,new Int32Rect(i*width,0,width,atlas.PixelHeight));
                cel.Freeze();
                poses[i]=cel;
            }
            return poses;
        }
    }

    static void DrawMaster(DrawingContext d,double t,double catchPose,bool greeting) {
        var poses=mentorPoses.Value;
        double tilt=greeting?ActionBeat(t,.46,.77,4.28,.82):catchPose;
        int frame=(int)Math.Round(tilt*(poses.Length-1));
        double breath=.34*Math.Sin(t*2.7);
        d.DrawImage(poses[frame],new Rect(16,2+breath,85.8,197-breath));
    }
}
}
