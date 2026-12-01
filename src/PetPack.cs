using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Web.Script.Serialization;

namespace XiaoheiDesktop {
public sealed class PetPack {
    const int ProfileLimit=64*1024;
    const int FileLimit=PictureSkin.MaximumBytes+ProfileLimit+64*1024;
    static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
    CustomizationProfile appearance;
    byte[] png;
    SpriteAtlas atlas;

    internal static void WriteFile(string file,Action<Stream> write) {
        string target=Path.GetFullPath(file);
        string staging=Path.Combine(Path.GetDirectoryName(target),Guid.NewGuid().ToString("N")+".tmp");
        try {
            using(var stream=new FileStream(staging,FileMode.CreateNew,FileAccess.Write,FileShare.None)) write(stream);
            if(File.Exists(target)) File.Replace(staging,target,null); else File.Move(staging,target);
        } finally {if(File.Exists(staging))File.Delete(staging);}
    }
    internal static byte[] ReadFile(string path,int limit) {
        using(var input=File.OpenRead(path)) {
            if(input.Length>limit)throw new ArgumentException("文件过大，无法导入。");
            return ReadBytes(input,limit);
        }
    }
    static byte[] ReadBytes(Stream input,int limit) {
        var buffer=new byte[8192];
        using(var output=new MemoryStream()) {
            int read;
            while((read=input.Read(buffer,0,buffer.Length))>0) {
                if(output.Length+read>limit)throw new ArgumentException("分享文件超出大小限制。");
                output.Write(buffer,0,read);
            }
            return output.ToArray();
        }
    }
    static void WriteEntry(ZipArchive archive,string name,byte[] data) {
        using(var entry=archive.CreateEntry(name,CompressionLevel.NoCompression).Open()) entry.Write(data,0,data.Length);
    }
    public static void Export(string path,CustomizationProfile draft) {
        var profile=CustomizationProfile.Parse(draft.Json());
        var portable=new {schemaVersion=1,profile.name,profile.greeting,profile.animationSpeed,profile.scale,profile.customActions};
        byte[] json=Utf8.GetBytes(new JavaScriptSerializer().Serialize(portable));
        var active=SpriteAtlas.Current;
        byte[] skin=active!=null&&active.IsCustomSkin?active.ShareablePng():null;
        WriteFile(path,delegate(Stream file) {
            using(var archive=new ZipArchive(file,ZipArchiveMode.Create,true)) {
                WriteEntry(archive,"pet.json",json);
                if(skin!=null)WriteEntry(archive,"spritesheet.png",skin);
            }
        });
    }
    public static PetPack Open(string path) {
        var pack=new PetPack();
        using(var file=File.OpenRead(path)) {
            if(file.Length>FileLimit)throw new ArgumentException("分享包超过 21 MiB。");
            using(var archive=new ZipArchive(file,ZipArchiveMode.Read)) {
                if(archive.Entries.Count<1||archive.Entries.Count>2)throw new ArgumentException("分享包应包含 pet.json 和可选的 spritesheet.png。");
                foreach(var entry in archive.Entries) {
                    if(entry.FullName=="pet.json"&&pack.appearance==null) {
                        using(var data=entry.Open())pack.appearance=ReadAppearance(Utf8.GetString(ReadBytes(data,ProfileLimit)));
                    } else if(entry.FullName=="spritesheet.png"&&pack.png==null) {
                        using(var data=entry.Open())pack.png=ReadBytes(data,PictureSkin.MaximumBytes);
                        using(var data=new MemoryStream(pack.png))pack.atlas=SpriteAtlas.Load(data);
                    } else throw new ArgumentException("分享包包含未知或重复的文件。");
                }
            }
        }
        if(pack.appearance==null)throw new ArgumentException("分享包缺少 pet.json。");
        return pack;
    }
    static CustomizationProfile ReadAppearance(string json) {
        var values=new JavaScriptSerializer().DeserializeObject(json) as Dictionary<string,object>;
        string[] keys={"schemaVersion","name","greeting","animationSpeed","scale","customActions"};
        if(values==null||values.Count!=keys.Length)throw new ArgumentException("分享包的形象设置不完整。");
        foreach(string key in keys)if(!values.ContainsKey(key))throw new ArgumentException("分享包的形象设置不完整。");
        return CustomizationProfile.Parse(json);
    }
    public CustomizationProfile Install(CustomizationProfile local) {
        var merged=CustomizationProfile.Parse(local.Json());
        merged.name=appearance.name;merged.greeting=appearance.greeting;
        merged.animationSpeed=appearance.animationSpeed;merged.scale=appearance.scale;merged.customActions=appearance.customActions;
        string target=SpriteAtlas.InstalledPath;
        var prior=SpriteAtlas.Current;
        byte[] priorBytes=(prior!=null&&prior.IsCustomSkin)?ReadFile(target,PictureSkin.MaximumBytes):null;
        SpriteAtlas.Install(png,atlas);
        if(!Store.Write("profile.json",merged.Json())) {
            string reason=Store.LastError;
            SpriteAtlas.Install(priorBytes,prior);
            throw new IOException(reason);
        }
        return merged;
    }
}
}
