using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using XiaoheiDesktop;

public static class PetPackTests {
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static string Local(string name){return Path.Combine(Store.Dir,name);}
    static byte[] Pixels(BitmapSource source) {
        var image=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);
        var bytes=new byte[image.PixelWidth*image.PixelHeight*4];
        image.CopyPixels(bytes,image.PixelWidth*4,0);return bytes;
    }
    static void MakePicture(string path) {
        const int w=80,h=96;
        var pixels=new byte[w*h*4];
        for(int y=10;y<82;y++)for(int x=7;x<45;x++) {
            int p=(y*w+x)*4;pixels[p+1]=(byte)(x*4);pixels[p+2]=210;pixels[p+3]=255;
        }
        var img=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,pixels,w*4);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(img));
        using(var file=File.Create(path))encoder.Save(file);
    }
    static void Reject(Action action) {
        try {action();}catch(ArgumentException){return;}catch(InvalidDataException){return;}
        throw new Exception("Invalid pack was accepted");
    }
    [STAThread] public static void Main(string[] args) {
        Directory.CreateDirectory(Store.Dir);
        var shared=new CustomizationProfile{name="豆豆",greeting="你好",scale=.61,animationSpeed=1.5,quiet=true,waterMinutes=40,
            customActions=new[]{new CustomAction{label="碰个爪",animation="waving",message="啪"}}};
        string builtin=Local("builtin.petpack"),custom=Local("custom.petpack");
        PetPack.Export(builtin,shared);
        MakePicture(Local("subject.png"));SpriteAtlas.Import(Local("subject.png"));
        var atlas=SpriteAtlas.Current;
        Check(atlas.IsCustomSkin,"Single PNG didn't install as an animated pet.");
        Check(!Pixels(atlas.Frame(4,0)).SequenceEqual(Pixels(atlas.Frame(4,2))),"Imported subject doesn't visibly jump.");
        Check(!Pixels(atlas.Frame(1,1)).SequenceEqual(Pixels(atlas.Frame(2,1))),"Directional movement is identical.");
        var right=Pixels(atlas.Frame(1,0));var left=Pixels(atlas.Frame(2,0));
        int rightRamp=right[(120*192+115)*4+1]-right[(120*192+75)*4+1];
        int leftRamp=left[(120*192+115)*4+1]-left[(120*192+75)*4+1];
        Check(rightRamp>20&&leftRamp< -20,"The single image should visibly turn to face left.");
        PetPack.Export(custom,shared);
        using(var file=File.OpenRead(custom))using(var zip=new ZipArchive(file,ZipArchiveMode.Read)){
            Check(zip.Entries.Count==2,"Unexpected personal files are present.");
            using(var reader=new StreamReader(zip.GetEntry("pet.json").Open())){
                var json=reader.ReadToEnd();
                Check(!json.Contains("quiet")&&!json.Contains("waterMinutes")&&!json.Contains("focusMinutes"),"Private preferences shouldn't be shared.");
            }
        }
        byte[] expectedPixels=Pixels(atlas.Frame(4,2));
        string note="我的笔记";File.WriteAllText(Local("note.txt"),note);
        var local=new CustomizationProfile{focusMinutes=55,waterMinutes=10,roaming=true,quiet=false,autoExpressions=false};
        var current=PetPack.Open(builtin).Install(local);
        Check(!SpriteAtlas.Current.IsCustomSkin&&!File.Exists(Local("custom-spritesheet.png")),"Built-in pet didn't replace the previous skin.");
        current=PetPack.Open(custom).Install(current);
        Check(Pixels(SpriteAtlas.Current.Frame(4,2)).SequenceEqual(expectedPixels),"Round trip changed atlas pixels.");
        byte[] restoredFile=File.ReadAllBytes(Local("custom-spritesheet.png"));
        Check(current.name==shared.name && current.greeting==shared.greeting && current.scale==shared.scale && current.customActions[0].message=="啪","Pet appearance didn't round-trip.");
        Check(current.focusMinutes==55 && current.waterMinutes==10 && current.roaming && !current.quiet && !current.autoExpressions
            && File.ReadAllText(Local("note.txt"))==note,"Import modified local preferences or notes.");
        Check(CustomizationProfile.Load().name==shared.name,"Installed profile doesn't persist.");
        string backup=File.ReadAllText(Local("profile.json"));
        Directory.CreateDirectory(Local("profile.json.tmp"));
        try {
            bool failed=false;
            try{PetPack.Open(builtin).Install(current);}catch(IOException){failed=true;}
            Check(failed&&SpriteAtlas.Current.IsCustomSkin&&File.ReadAllBytes(Local("custom-spritesheet.png")).SequenceEqual(restoredFile)
                &&File.ReadAllText(Local("profile.json"))==backup,"Partially failed import must roll back the prior skin.");
        } finally {Directory.Delete(Local("profile.json.tmp"));}
        string invalid=Local("unexpected.petpack");
        using(var file=File.Create(invalid))using(var zip=new ZipArchive(file,ZipArchiveMode.Create)){
            using(var writer=new StreamWriter(zip.CreateEntry("../note.txt").Open()))writer.Write("bad");
        }
        Reject(delegate{PetPack.Open(invalid);});
        Check(File.ReadAllText(Local("note.txt"))==note,"Unrecognized pack entries were extracted.");
        Check(!atlas.BoundsInHops && !SpriteAtlas.BuiltIn.BoundsInHops,"Standard skins must retain their original movement.");
        var rabbit=PetPack.Open(args[1]).Install(current);
        Check(SpriteAtlas.Current.BoundsInHops,"Yuzu is missing its hop cycle.");
        string reexport=Local("rabbit-roundtrip.petpack");
        PetPack.Export(reexport,rabbit);
        SpriteAtlas.Reset();
        PetPack.Open(reexport).Install(rabbit);
        Check(SpriteAtlas.Current.BoundsInHops,"Sharing a rabbit discarded its hop cycle.");
        Console.WriteLine("PASS: single-picture animation, share scope, round trip, persistence and rollback.");
    }
}
