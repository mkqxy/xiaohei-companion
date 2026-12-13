using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace XiaoheiDesktop {
internal static class PocketDesign {
    static SolidColorBrush Brush(string name) {return PetArt.B(name);}
    internal static readonly Brush Mist=Brush("#E7F3ED"), Pine=Brush("#1C6853"), Page=Brush("#F6F8F6");
    internal static TextBlock Type(string text,double size,Brush color,bool bold=false) {
        var t=UI.Text(text,size,color);
        t.VerticalAlignment=VerticalAlignment.Center;
        if(bold)t.FontWeight=FontWeights.SemiBold;
        return t;
    }
    static string Lines(string key) {
        switch(key) {
            case "translate": return "M2,6 H14 M8,3 V6 M12,6 Q10,14 3,17 M5,9 Q7,13 11,15 M12,21 L17,9 L22,21 M14,17 H20";
            case "pin": return "M14,2 L22,10 M15,3 L9,8 L6,8 L4,10 L14,20 L16,18 L16,15 L21,9 M9,15 L2.5,21.5";
            case "close": return "M6,6 L18,18 M18,6 L6,18";
            case "down": return "M6,9 L12,15 L18,9";
            case "swap": case "切换形态": return "M3,8 H20 L16,4 M21,16 H4 L8,20";
            case "copy": return "M10,8 H18 Q21,8 21,11 V18 Q21,21 18,21 H10 Q8,21 8,19 V10 Q8,8 10,8 Z M4,15 Q3,15 3,13 V5 Q3,3 5,3 H13 Q15,3 15,5";
            case "paste": return "M8,5 H6 Q4,5 4,7 V19 Q4,21 6,21 H18 Q20,21 20,19 V7 Q20,5 18,5 H16 M9,3 H15 V7 H9 Z M8,12 H16 M8,16 H13";
            case "check": return "M4,12 L9.5,18 L20,6";
            case "clear": return "M3,6 H21 M9,6 V3 H15 V6 M5,7 L6,20 Q6,21 8,21 H16 Q18,21 18,20 L19,7 M10,10 V17 M14,10 V17";
            case "globe": return "M3,12 A9,9 0 1 1 21,12 A9,9 0 1 1 3,12 M3,12 H21 M12,3 C7,7 7,17 12,21 C17,17 17,7 12,3";
            case "enter": return "M20,5 V13 Q20,15 18,15 H4 M9,10 L4,15 L9,20";
            case "找师父练习": return "M9,12 C7,12 7,5 9,4 Q12,1 15,4 C17,5 17,12 15,12 M9,7 Q12,9 15,7 M10,12 L12,16 L14,12 M10,14 L6,16 L4,21 H20 L18,16 L14,14 M10,14 L13,17 L11,21";
            case "尾巴分身": return "M3,19 Q11,20 11,13 Q11,9 14,9 M10,16 Q12,14 16,15 M13,5 A2,2 0 1 0 17,5 A2,2 0 1 0 13,5 M17,13 A2,2 0 1 0 21,13 A2,2 0 1 0 17,13";
            case "皇受来串门": return "M3,12 L4,4 L9,7 Q12,6 15,7 L20,4 L21,12 Q21,20 12,20 Q3,20 3,12 Z M8,12 H9 M15,12 H16 M11,15 L13,15";
            case "比丢来串门": return "M3,15 C3,7 8,4 12,4 C16,4 21,7 21,15 Q21,20 12,20 Q3,20 3,15 Z M8,11 H8.5 M15.5,11 H16 M10,14 L12,12 L14,14 L12,16 Z";
            case "抛球接回": return "M3,12 A9,9 0 1 0 21,12 A9,9 0 1 0 3,12 M4,8 Q14,9 16,20 M20,7 Q9,10 8,20";
            case "跟着鼠标走": return "M4,3 L20,12 L13,13 L9,20 Z";
            case "御金练习": return "M4,11 L15,3 L21,8 L10,16 Z M5,16 L10,21 L21,13";
            case "喂小鱼干": return "M7,12 Q13,2 22,12 Q13,22 7,12 L2,17 V7 Z M16,11 H16.4";
            case "嘿咻捉迷藏": return "M3,10 A7,7 0 1 1 17,10 A7,7 0 1 1 3,10 M15,15 L21,21 M7,10 V11 M12,10 V11";
            case "休息 / 叫醒": return "M11,3 Q2,5 3,13 Q4,21 12,21 Q19,21 21,14 Q9,18 11,3 Z M15,3 H20 L15,9 H20";
            case "一起玩": return "M12,2 L15,9 L22,12 L15,15 L12,22 L9,15 L2,12 L9,9 Z";
            default: return "M12,20 C2,14 1,8 5,5 Q9,2 12,7 Q15,2 19,5 C23,8 22,14 12,20 Z";
        }
    }
    internal static FrameworkElement Icon(string key, Brush color, double size=18) {
        var canvas=new Canvas {Width=24,Height=24};
        canvas.Children.Add(new Path{Data=Geometry.Parse(Lines(key)),Stroke=color,StrokeThickness=1.85,
            StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round});
        return new Viewbox{Width=size,Height=size,Child=canvas,VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false};
    }
    // A tiny face remains legible at normal Windows task scale.
    internal static FrameworkElement Badge(double size) {
        var c=new Canvas {Width=38,Height=32};
        Action<string,string> shape=(path,fill)=>c.Children.Add(new Path{Data=Geometry.Parse(path),Fill=Brush(fill)});
        shape("M2,14 Q0,7 3,1 Q7,0 13,4 Q19,2 25,4 Q31,0 35,1 Q38,6 36,14 C39,26 30,31 19,31 C8,31 -1,26 2,14 Z","#1A2421");
        shape("M3,11 Q3,7 4,3 L9,6 Z M35,11 Q35,7 34,3 L29,6 Z","#ABC784");
        foreach(double x in new[]{11.35,26.65}) {
            c.Children.Add(new Path{Data=new EllipseGeometry(new Point(x,16.7),7,9.55),Fill=Brush("#FFF7CF")});
            c.Children.Add(new Path{Data=new EllipseGeometry(new Point(x+.3,16.5),4.1,6.05),Fill=Brush("#131C18")});
        }
        shape("M17.3,24.2 H20.7 L19,26.7 Z","#7FC3BF");
        return new Viewbox{Width=size,Height=size*32/38,Child=c,VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false};
    }
    internal static StackPanel Row() {return new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};}
    internal static FrameworkElement Labeled(string key,string text,Brush color) {
        var row=Row(); row.Children.Add(Icon(key,color,17));
        var t=Type(text,13,color,true); t.Margin=new Thickness(6,0,0,0);row.Children.Add(t);return row;
    }
    internal static Button Control(string key,string label,string hint,Action invoke,Brush background,Brush foreground) {
        var b=UI.Button(hint,invoke,false);b.Background=background;b.Foreground=foreground;
        b.Content=label==null ? Icon(key,foreground) : Labeled(key,label,foreground);
        b.ToolTip=hint;b.Margin=new Thickness(0);b.Padding=new Thickness(label==null?6:10,6,label==null?6:10,6);
        System.Windows.Automation.AutomationProperties.SetName(b,hint);
        return b;
    }
    internal static ControlTemplate SwitchTemplate() {
        var row=new FrameworkElementFactory(typeof(DockPanel));
        row.SetValue(Panel.BackgroundProperty,Brushes.Transparent);
        var track=new FrameworkElementFactory(typeof(Border),"track");
        track.SetValue(DockPanel.DockProperty,Dock.Right);
        track.SetValue(FrameworkElement.WidthProperty,37d);track.SetValue(FrameworkElement.HeightProperty,21d);
        track.SetValue(FrameworkElement.MarginProperty,new Thickness(12,0,0,0));
        track.SetValue(Border.CornerRadiusProperty,new CornerRadius(11));
        track.SetValue(Border.BackgroundProperty,Brush("#99ADA4"));
        var thumb=new FrameworkElementFactory(typeof(Ellipse),"thumb");
        thumb.SetValue(FrameworkElement.WidthProperty,15d);thumb.SetValue(FrameworkElement.HeightProperty,15d);
        thumb.SetValue(Shape.FillProperty,Brushes.White);thumb.SetValue(FrameworkElement.MarginProperty,new Thickness(3));
        thumb.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Left);
        track.AppendChild(thumb);row.AppendChild(track);
        var content=new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        row.AppendChild(content);
        var template=new ControlTemplate(typeof(CheckBox)){VisualTree=row};
        var on=new Trigger{Property=CheckBox.IsCheckedProperty,Value=true};
        on.Setters.Add(new Setter(Border.BackgroundProperty,Pine,"track"));
        on.Setters.Add(new Setter(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Right,"thumb"));
        template.Triggers.Add(on);
        var over=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};
        over.Setters.Add(new Setter(System.Windows.Controls.Control.ForegroundProperty,Pine));template.Triggers.Add(over);
        return template;
    }
    internal static Border Hero(FrameworkElement pet,StackPanel words) {
        var layout=new Grid {Height=146};
        layout.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(148)});
        layout.ColumnDefinitions.Add(new ColumnDefinition());
        var scene=new Canvas {Width=148,Height=146,IsHitTestVisible=false};
        Action<string,string> path=(d,fill)=>scene.Children.Add(new Path{Data=Geometry.Parse(d),Fill=Brush(fill)});
        scene.Children.Add(new Path {Data=new EllipseGeometry(new Point(67,78),54,53),Fill=Brush("#FDF9DC")});
        path("M14,126 Q34,96 56,116 Q111,91 135,125 Q86,143 14,126","#C0DDC0");
        path("M18,127 Q72,102 131,126 Q87,142 18,127","#95C4A8");
        path("M25,119 Q13,115 17,104 Q25,104 25,119 Q24,101 34,100 Q37,111 25,119 M121,120 Q111,117 109,108 Q118,108 121,120 Q119,104 130,101 Q132,112 121,120","#6BAB87");
        path("M20,60 Q32,58 32,47 Q34,59 44,60 Q34,62 32,72 Q30,61 20,60 M108,28 Q117,28 118,19 Q119,28 128,28 Q119,30 118,39 Q116,30 108,28","#EDB659");
        layout.Children.Add(scene);
        pet.VerticalAlignment=VerticalAlignment.Bottom;pet.Margin=new Thickness(0,0,0,16);layout.Children.Add(pet);
        Grid.SetColumn(words,1);words.Margin=new Thickness(6,4,14,4);words.VerticalAlignment=VerticalAlignment.Center;layout.Children.Add(words);
        return new Border{Child=layout,CornerRadius=new CornerRadius(18),Margin=new Thickness(0,0,0,16),
            Background=new LinearGradientBrush(Brush("#DAEEE1").Color,Brush("#EDF4E3").Color,18)};
    }
}
}
