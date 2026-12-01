using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace XiaoheiDesktop {
// Generates the same portable atlas format used for hand-animated skins.
internal static class PictureSkin {
    internal const int MaximumBytes = 20 * 1024 * 1024;

    internal static Size PngSize(Stream input) {
        if (input.Length > MaximumBytes) throw new ArgumentException("PNG 图片最多 20 MiB。");
        var header = new byte[24];
        var signature = new byte[] {137,80,78,71,13,10,26,10,0,0,0,13,73,72,68,82};
        input.Position = 0;
        if (input.Read(header,0,header.Length) != header.Length) throw new ArgumentException("无法读取 PNG 图片。");
        for (int n=0;n<signature.Length;n++)
            if (header[n]!=signature[n]) throw new ArgumentException("请选择 PNG 格式的图片。");
        long width = ReadNumber(header,16), height = ReadNumber(header,20);
        if (width<1 || height<1 || width>4096 || height>4096 || width*height>12582912)
            throw new ArgumentException("图片每边最多 4096 像素，总像素最多 1200 万。");
        input.Position = 0;
        return new Size(width,height);
    }
    static long ReadNumber(byte[] bytes,int start) {
        return ((long)bytes[start]<<24) | ((long)bytes[start+1]<<16) | ((long)bytes[start+2]<<8) | bytes[start+3];
    }

    static BitmapSource Subject(Stream input) {
        var decoder = new PngBitmapDecoder(input,BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.OnLoad);
        var image = new FormatConvertedBitmap(decoder.Frames[0],PixelFormats.Bgra32,null,0);
        int w=image.PixelWidth,h=image.PixelHeight;
        var line=new byte[w*4];
        int left=w,right=-1,top=h,bottom=-1;
        bool clear=false;
        for (int y=0;y<h;y++) {
            image.CopyPixels(new Int32Rect(0,y,w,1),line,w*4,0);
            for (int x=0;x<w;x++) {
                byte alpha=line[x*4+3];
                if (alpha==0) clear=true;
                if (alpha<16) continue;
                left=Math.Min(left,x);right=Math.Max(right,x);top=Math.Min(top,y);bottom=y;
            }
        }
        if (right<left) throw new ArgumentException("图片里没有可见的角色。");
        if (!clear) throw new ArgumentException("这张图片没有透明背景。请先去掉底色，再导入透明 PNG。");
        var crop=new CroppedBitmap(image,new Int32Rect(left,top,right-left+1,bottom-top+1));
        double fit=Math.Min(148.0/crop.PixelWidth,156.0/crop.PixelHeight);
        int width=Math.Max(1,(int)Math.Round(crop.PixelWidth*fit)),height=Math.Max(1,(int)Math.Round(crop.PixelHeight*fit));
        var visual=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);
        using(var dc=visual.RenderOpen()) dc.DrawImage(crop,new Rect(0,0,width,height));
        var thumbnail=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        thumbnail.Render(visual);thumbnail.Freeze();
        return thumbnail;
    }

    static void DrawPose(DrawingContext dc,BitmapSource subject,int row,int col,int count) {
        double angle=2*Math.PI*col/count, wave=Math.Sin(angle), crest=(1-Math.Cos(angle))*.5;
        double x=96,y=193,tilt=0,sx=1,sy=1;
        switch(row) {
            case 0: sy+=.018*crest; sx-=.009*crest; break;
            case 1: case 2:
                double direction=row==1?1:-1;
                x+=3*wave*direction; y-=8*Math.Abs(wave); tilt=direction*(3+3*wave); sx=direction; break;
            case 3: tilt=7*wave; y-=4*crest; break;
            case 4:
                double[] heights={0,0,20,9,0};
                double[] stretch={1,.90,1.04,1.02,.95};
                y-=heights[col]; sy=stretch[col];sx=1/Math.Sqrt(sy);break;
            case 5: x+=3*wave; sy-=.05*crest; tilt=-4*crest; break;
            case 6: tilt=5*wave; break;
            case 7: sy-=.035*crest; tilt=2*wave; break;
            case 8: tilt=-5*crest; y-=3*crest; break;
            default:
                double gaze=(row-9)*Math.PI+col*Math.PI/8;
                x+=2.8*Math.Sin(gaze);y-=2.5*Math.Cos(gaze);tilt=2*Math.Sin(gaze);break;
        }
        dc.PushTransform(new TranslateTransform(col*SpriteAtlas.CellWidth+x,row*SpriteAtlas.CellHeight+y));
        dc.PushTransform(new RotateTransform(tilt));
        dc.PushTransform(new ScaleTransform(sx,sy));
        dc.DrawImage(subject,new Rect(-subject.PixelWidth*.5,-subject.PixelHeight,subject.PixelWidth,subject.PixelHeight));
        dc.Pop();dc.Pop();dc.Pop();
    }

    internal static byte[] Build(Stream input) {
        var subject=Subject(input);
        var visual=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(visual,BitmapScalingMode.HighQuality);
        using(var dc=visual.RenderOpen()) {
            for(int row=0;row<11;row++) {
                int count=row<9?SpriteTimeline.Count(SpriteTimeline.States[row]):8;
                for(int col=0;col<count;col++) DrawPose(dc,subject,row,col,count);
            }
        }
        var canvas=new RenderTargetBitmap(SpriteAtlas.Width,SpriteAtlas.Height,96,96,PixelFormats.Pbgra32);
        canvas.Render(visual);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(canvas));
        using(var output=new MemoryStream()) {encoder.Save(output);return output.ToArray();}
    }
}
}
