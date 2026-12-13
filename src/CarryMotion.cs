using System;
using System.Windows;
using System.Windows.Media;

namespace XiaoheiDesktop {
public sealed partial class PetWindow {
    readonly RotateTransform carryTurn = new RotateTransform();
    readonly ScaleTransform landingSquash = new ScaleTransform();
    readonly TranslateTransform carryLift = new TranslateTransform();
    bool wasDragging;
    double landedAt = Double.NegativeInfinity;
    Vector dragOffset, sampledOffset;
    double dragSpeed, lastStrideAt, dragHopPhase;

    void BeginPetDrag(Point screen) {
        down=screen;
        original=new Point(Left,Top);
        sampledOffset=dragOffset=new Vector();
        dragSpeed=dragHopPhase=0;
        dragging=false;
        pressing=true;
    }

    void MovePetDrag(Point screen,double dpi) {
        if(!pressing)return;
        dragOffset=(screen-down)/dpi;
        if(!gestures.Move(dragOffset.Length))return;
        if(!dragging) {
            dragging=true;
            ClearActionSound();
            art.CancelActing();
            art.CancelHeadNap();
            animationUntil=0;
        }
        // Position stays under the pointer. Only the gait is sampled on frame ticks.
        Left=original.X+dragOffset.X;
        Top=original.Y+dragOffset.Y;
    }

    void EndPetDrag() {
        pressing=dragging=false;
        dragSpeed=dragHopPhase=0;
        sampledOffset=dragOffset=new Vector();
    }

    double SampleDrag(double now,double dt) {
        // MouseMove already set Left when the animation tick starts. Retain the
        // total pointer displacement since the previous sample, in DIPs.
        Vector move=dragOffset-sampledOffset;
        double x=Math.Abs(move.X),y=Math.Abs(move.Y);
        const double grace=.12;
        if(now-lastStrideAt>=grace)dragSpeed=0;
        if(art.Sleeping||art.IsChangingForm||(y>=3&&y>x*1.3)) {
            sampledOffset=dragOffset;
            dragSpeed=dragHopPhase=0;
            return 0;
        }
        // A direction change takes a few pixels, so hand jitter cannot make
        // the face flip on every frame. Slow drags accumulate between samples.
        if(x>=(move.X*dragSpeed>0?1.5:3)) {
            if(dragSpeed==0){
                art.ClearSnack();
                if(art.TailActive)art.CancelTail();
                if(art.GuestIsHeyxiu)StopGuestPlay();
                dragHopPhase=0;
            }
            double h=Math.Max(1,art.SpriteBounds().Height);
            double elapsed=dragSpeed==0?dt:now-lastStrideAt;
            dragSpeed=Math.Sign(move.X)*Confine(x/Math.Max(.001,elapsed),h*.26,h*1.1);
            lastStrideAt=now;
            sampledOffset=dragOffset;
        }
        if(dragSpeed==0)return 0;
        art.GuestAttention=false;
        double weight=1-SmoothPlay((now-lastStrideAt)/grace);
        if(UsesRabbitGait) {
            dragHopPhase=(dragHopPhase+dt/BoundDuration)%1;
            DrawBound(BoundLength*.72,dragHopPhase);
            art.HopLift*=weight;
        }
        return dragSpeed*dt*weight;
    }

    void BuildCarryMotion() {
        var motion = new TransformGroup();
        motion.Children.Add(landingSquash);
        motion.Children.Add(carryTurn);
        motion.Children.Add(carryLift);
        art.RenderTransform = motion;
    }

    void UpdateCarryMotion(double now,bool carried) {
        if (wasDragging && !dragging) landedAt = now;
        wasDragging = dragging;
        carryTurn.CenterX = art.ActualWidth / 2;
        carryTurn.CenterY = art.ActualHeight * .32;
        landingSquash.CenterX = art.ActualWidth / 2;
        landingSquash.CenterY = art.ActualHeight;
        carryTurn.Angle = carried ? Math.Sin(now * 8) * 3 : 0;
        carryLift.Y = carried ? -3 * Pref.Scale / .36 : 0;
        double elapsed = now - landedAt;
        double bounce = !dragging && elapsed >= 0 && elapsed < .42 ? Math.Sin(Math.PI * elapsed / .42) : 0;
        landingSquash.ScaleX = 1 + bounce * .055;
        landingSquash.ScaleY = 1 - bounce * .085;
    }
}
}
