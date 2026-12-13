using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace XiaoheiDesktop {
public sealed partial class PetWindow {
    enum DesktopGame { None, Fetch, Follow }
    DesktopGame desktopGame;
    ToyBallWindow toy;
    double gameStarted, throwOrigin, throwTarget, outboundDuration;
    double lastToyWheel = Double.NegativeInfinity;
    int throwSide;
    double HumanGameDirection,HumanCarryingBall;

    void PlayWithWheel(object sender, MouseWheelEventArgs e) {
        if (Keyboard.Modifiers != ModifierKeys.None || e.Delta == 0) return;
        e.Handled = true;
        double now = clock.Elapsed.TotalSeconds;
        bool fresh = now - lastToyWheel > .42;
        lastToyWheel = now;
        if (!fresh) return; // One play session per physical scroll gesture.
        if (e.Delta > 0) TossBall();
        else FollowPointer();
    }

    public void TossBall() { StartDesktopPlay(DesktopGame.Fetch); }
    public void FollowPointer() { StartDesktopPlay(DesktopGame.Follow); }

    void StartDesktopPlay(DesktopGame game) {
        if (Timer.Running) { Say("专注结束后再一起玩吧。", 3, true); return; }
        StopGuestPlay();
        art.CancelTail();
        PlayAnimation("idle", null);
        animationUntil = 0;
        bubble.Visibility = Visibility.Collapsed;
        if (pocket != null && pocket.IsVisible) {
            pocket.FlushNote();
            if (!pocket.HasUnsavedNote) pocket.Hide();
        }
        desktopGame = game;
        gameStarted = clock.Elapsed.TotalSeconds;
        if (game != DesktopGame.Fetch) return;

        Rect area = WorkArea();
        throwOrigin = Left;
        double roomRight = area.Right - Width - Left, roomLeft = Left - area.Left;
        throwSide = roomRight >= roomLeft ? 1 : -1;
        double distance = Math.Min(Math.Max(0, Math.Max(roomRight, roomLeft)), Math.Min(310, area.Width * .26));
        throwTarget = throwOrigin + throwSide * distance;
        fetchHops = UsesRabbitGait ? Math.Max(1,(int)Math.Ceiling(distance/BoundLength)) : 0;
        // SmoothPlay peaks at 1.5 times the average. Keep small bodies within
        // the same cadence limit as following the pointer at full speed.
        double average=art.HumanForm?Math.Min(177,Math.Max(1,art.SpriteBounds().Height*.63)):177;
        outboundDuration = fetchHops>0 ? fetchHops*BoundDuration : Math.Max(.90, distance / average);
        toy = new ToyBallWindow(this, Math.Max(17, Math.Min(35, art.SpriteBounds().Height * .18)));
        UpdateFetch(0, area);
        toy.Show();
    }

    void CancelDesktopPlay() {
        ResetHop();
        desktopGame = DesktopGame.None;
        if (toy != null) { toy.Close(); toy = null; }
    }

    static double UnitPlay(double value) { return Math.Max(0, Math.Min(1, value)); }
    static double SmoothPlay(double value) {
        double t = UnitPlay(value);
        return t * t * (3 - 2 * t);
    }
    static double Confine(double x, double min, double max) { return Math.Max(min, Math.Min(max, x)); }

    string UpdateDesktopPlay(double now, double dt) {
        HumanGameDirection=0;HumanCarryingBall=0;
        if (desktopGame == DesktopGame.None) return null;
        if (pressing || !IsVisible || Companion.Sleeping || Timer.Running) { CancelDesktopPlay(); return null; }
        double age = now - gameStarted;
        Rect area = WorkArea();
        if (desktopGame == DesktopGame.Fetch) return UpdateFetch(age, area);
        if (age >= 8) {
            if (freeHopActive && UsesRabbitGait && now<hopStarted+hopDuration)
                return BoundToward(now,hopTo,area,BoundDuration);
            if(freeHopActive) Left=Confine(hopTo,area.Left,area.Right-Width);
            CancelDesktopPlay(); return null;
        }
        NativePoint point;
        if (!GetCursorPos(out point)) return "waiting";
        // Both coordinates are local DIPs, including on scaled secondary monitors.
        double dx = PointFromScreen(new Point(point.X, point.Y)).X - Width / 2;
        if(UsesRabbitGait) {
            double gap=Math.Max(0,Math.Abs(dx)-Math.Max(20,art.SpriteBounds().Width*.34));
            return BoundToward(now,Left+Math.Sign(dx)*gap,area,BoundDuration);
        }
        if(Math.Abs(dx)>5)HumanGameDirection=Math.Sign(dx);
        return FollowStep(dx, dt, area);
    }

    string FollowStep(double dx, double dt, Rect area) {
        double gap = Math.Abs(dx) - Math.Max(14, art.SpriteBounds().Width * .30);
        if (gap <= .5) return "waiting";
        double speed = art.HumanForm ? Math.Min(Math.Min(182,art.SpriteBounds().Height*.95), Math.Sqrt(1450*gap)) : Math.Min(255,60+gap*1.7);
        double step = Math.Sign(dx) * Math.Min(gap,dt*speed);
        double target = Confine(Left + step, area.Left, area.Right - Width);
        if (Math.Abs(target - Left) < .05) return "waiting";
        Left = target;
        return dx < 0 ? "running-left" : "running-right";
    }

    string UpdateFetch(double age, Rect area) {
        double catchTime = .30 + outboundDuration, returnTime = catchTime + .40;
        double homeTime = returnTime + outboundDuration;
        HumanGameDirection=age < catchTime+.16 ? throwSide : -throwSide;
        if (age >= homeTime + .82) {
            Left = Confine(throwOrigin, area.Left, area.Right - Width);
            CancelDesktopPlay();
            return null;
        }
        var bounds = art.SpriteBounds();
        double contact = Math.Min(bounds.Width * .26, 40), ground = PawBaseline - Math.Max(5, bounds.Height * .045) - toy.Height / 2;
        double centerOffset = Width / 2, ballX, lift;
        // Match the near wrist of the carrying pose. The toy has a separate
        // window and its diameter is clamped independently of the pet's scale.
        double carryLift=bounds.Height*.30;
        if(art.HumanForm) {
            contact=bounds.Height*.141+toy.Width*.268;
            carryLift=ground-PawBaseline+bounds.Height*.462+toy.Height*.24;
        }
        string pose;
        if (age < returnTime) {
            double launch = UnitPlay(age / .92);
            ballX = throwOrigin + centerOffset + throwSide * contact + (throwTarget - throwOrigin) * (1 - Math.Pow(1 - launch, 1.5));
            // First an arc from the paw, then two progressively softer bounces.
            double arc = Math.Max(32, Math.Min(98, bounds.Height * .56));
            if (launch < .58) {
                double p = launch / .58;
                lift = arc * 4 * p * (1 - p) + (1 - p) * bounds.Height * .20;
            } else if (launch < .84) {
                double p = (launch - .58) / .26;
                lift = arc * .28 * 4 * p * (1 - p);
            } else {
                double p = (launch - .84) / .16;
                lift = arc * .08 * 4 * p * (1 - p);
            }
            PlaceFetchLeg(throwOrigin,throwTarget,age-.30,area);
            pose = age < .30 ? "review" : age < catchTime ? (throwSide < 0 ? "running-left" : "running-right") : "waiting";
            // Lift the ball and bring it to the other side as the pet turns.
            if (age >= catchTime) {
                HumanCarryingBall=SmoothPlay((age-catchTime)/.38);
                double turn = SmoothPlay((age - catchTime) / .40);
                ballX = Left + centerOffset + throwSide * contact * (1 - 2 * turn);
                lift = carryLift * turn;
            }
        } else {
            int facing = -throwSide;
            PlaceFetchLeg(throwTarget,throwOrigin,age-returnTime,area);
            double drop = SmoothPlay((age - homeTime) / .28);
            HumanCarryingBall=1-drop;
            ballX = Left + centerOffset + facing * (contact + 8 * drop);
            lift = carryLift * (1 - drop);
            if (age < homeTime && !art.HumanForm) lift += UsesRabbitGait ? art.HopLift*bounds.Height : 2.5*Math.Abs(Math.Sin((age-returnTime)*11));
            pose = age < homeTime ? (facing < 0 ? "running-left" : "running-right") : "waving";
        }
        toy.Place(Confine(ballX - toy.Width / 2, area.Left, area.Right - toy.Width),
                  Confine(ground - lift - toy.Height / 2, area.Top, area.Bottom - toy.Height),
                  throwSide * Math.Min(540, age * 440), UnitPlay((homeTime + .82 - age) / .20));
        return pose;
    }
}

// A small click-through window lets the ball travel over the desktop while
// the rectangular area between the ball and the pet remains fully interactive.
sealed class ToyBallWindow : Window {
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr handle, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr handle, int index, int value);
    readonly RotateTransform spin = new RotateTransform();
    public ToyBallWindow(PetWindow pet, double size) {
        Title = "桌宠的小球";
        Width = Height = size;
        AllowsTransparency = true; WindowStyle = WindowStyle.None; Background = null;
        ResizeMode = ResizeMode.NoResize; Owner = pet; Topmost = pet.Topmost;
        ShowInTaskbar = false; ShowActivated = false; Focusable = false;
        var art = new ToyBallArt { RenderTransformOrigin = new Point(.5,.5), RenderTransform = spin, IsHitTestVisible = false };
        Content = art;
        SourceInitialized += delegate {
            var handle = new WindowInteropHelper(this).Handle;
            const int extendedStyle = -20, transparent = 0x20, noActivate = 0x08000000;
            SetWindowLong(handle, extendedStyle, GetWindowLong(handle, extendedStyle) | transparent | noActivate);
        };
    }
    public void Place(double x, double y, double angle, double opacity) {
        Left = x; Top = y; spin.Angle = angle; Opacity = opacity;
    }
}
sealed class ToyBallArt : FrameworkElement {
    static readonly Geometry ribbon = Geometry.Parse("M2,7 Q11,15 22,8 L23,12 Q11,19 1,11 Z");
    protected override void OnRender(DrawingContext dc) {
        dc.PushTransform(new ScaleTransform(ActualWidth / 24, ActualHeight / 24));
        var outline = new EllipseGeometry(new Point(12,12),10,10);
        dc.DrawGeometry(PetArt.B("#F4A76A"), null, outline);
        dc.PushClip(outline);
        dc.DrawGeometry(PetArt.B("#FFEBB6"), null, ribbon);
        dc.DrawEllipse(PetArt.B("#FFF6D6"), null, new Point(8,6.5),2.1,1.1);
        dc.Pop();
        dc.DrawGeometry(null, new Pen(PetArt.B("#694838"),1.45), outline);
        dc.Pop();
    }
}
}
