using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Microsoft.Win32;

namespace XiaoheiDesktop {
public sealed partial class PetWindow {
    static string DroppedPack(IDataObject data) {
        if(!data.GetDataPresent(DataFormats.FileDrop))return null;
        var files=data.GetData(DataFormats.FileDrop) as string[];
        if(files==null||files.Length!=1||!String.Equals(Path.GetExtension(files[0]),".petpack",StringComparison.OrdinalIgnoreCase))return null;
        return files[0];
    }
    void EnablePetPackDrop() {
        AllowDrop=true;
        PreviewDragOver+=delegate(object sender,DragEventArgs e) {
            e.Effects=DroppedPack(e.Data)!=null?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;
        };
        PreviewDrop+=delegate(object sender,DragEventArgs e) {
            string path=DroppedPack(e.Data);e.Handled=true;
            if(path!=null)TryOpenPetPack(path);
        };
    }
    internal bool TryOpenPetPack(string path) {
        try {
            var imported=PetPack.Open(path).Install(Profile);
            Profile=imported;
            SetScale(imported.scale);
            ResetFormAfterSkinSelection();
            Title=imported.name+" · 桌面伙伴";
            if(pocket!=null&&pocket.IsVisible)pocket.ShowTab("个性化");
            Say(imported.name+" 来到桌面啦。",5,true);
            return true;
        } catch(Exception error) {MessageBox.Show(pocket??(Window)this,error.Message,"分享包没有打开");return false;}
    }
}

public sealed partial class PocketWindow {
    const string DownloadUrl="https://github.com/mkqxy/xiaohei-companion/releases/latest/download/Xiaohei-Windows.zip";
    static string lastPackFolder;

    void PopulateAppearanceCard(StackPanel card,Func<CustomizationProfile> draft) {
        var head=new DockPanel();
        var preview=new Image{Width=64,Height=64,Stretch=Stretch.Uniform,Margin=new Thickness(0,0,14,0)};
        DockPanel.SetDock(preview,Dock.Left);head.Children.Add(preview);
        var text=UI.Stack();
        text.Children.Add(UI.Heading("我的桌宠"));
        var tip=UI.Text("选一张透明角色图，就能呼吸、小跳和散步。侧身图可选朝右的姿势，向左走时会自动转身。",12,UI.Muted);
        text.Children.Add(tip);head.Children.Add(text);card.Children.Add(head);
        var status=UI.Text("打开朋友的 .petpack，或直接把它拖到桌宠身上。",12,UI.Muted);
        var grid=new UniformGrid{Columns=2,Margin=new Thickness(0,12,0,0)};
        Action update=delegate{var atlas=SpriteAtlas.Current;preview.Source=atlas==null?null:atlas.Frame(0,0);};
        Action<string,Action,bool> button=delegate(string label,Action click,bool primary) {
            var b=UI.Button(label,click,primary);b.Margin=new Thickness(0,0,5,6);grid.Children.Add(b);
        };
        button("换成我的图片",delegate{
            var dialog=new OpenFileDialog{Title="选择透明 PNG，或 1536 × 2288 动作图集",Filter="自动识别图片或图集 (*.png)|*.png|作为单张角色图导入 (*.png)|*.png",CheckFileExists=true};
            if(dialog.ShowDialog(this)!=true)return;
            try {
                SpriteAtlas.Import(dialog.FileName,dialog.FilterIndex==2);pet.ResetFormAfterSkinSelection();update();
                status.Text="形象已应用。现在可以改名字、写台词，再分享给朋友。";
            } catch(Exception error){MessageBox.Show(this,error.Message,"形象没有更换");}
        },true);
        button("打开分享包",delegate{
            var dialog=new OpenFileDialog{Title="打开朋友的桌宠",Filter="桌宠分享包 (*.petpack)|*.petpack",CheckFileExists=true};
            var appDir=AppDomain.CurrentDomain.BaseDirectory;
            if(!String.IsNullOrEmpty(lastPackFolder)&&Directory.Exists(lastPackFolder))dialog.InitialDirectory=lastPackFolder;
            else if(File.Exists(Path.Combine(appDir,"柚子兔.petpack")))dialog.InitialDirectory=appDir;
            if(dialog.ShowDialog(this)==true&&pet.TryOpenPetPack(dialog.FileName))lastPackFolder=Path.GetDirectoryName(dialog.FileName);
        },false);
        button("分享桌宠",delegate{
            var profile=draft();
            string stem=new string((profile.name??"").Where(c=>!Path.GetInvalidFileNameChars().Contains(c)).ToArray()).Trim(' ','.');
            var dialog=new SaveFileDialog{Title="把桌宠分享给朋友",Filter="桌宠分享包 (*.petpack)|*.petpack",DefaultExt=".petpack",FileName="桌宠-"+(String.IsNullOrWhiteSpace(stem)?"我的伙伴":stem)};
            if(dialog.ShowDialog(this)!=true)return;
            try {PetPack.Export(dialog.FileName,profile);status.Text="已保存 "+Path.GetFileName(dialog.FileName)+"。发给朋友后，在「打开分享包」中选它即可。";}
            catch(Exception error){MessageBox.Show(this,error.Message,"分享包没有保存");}
        },false);
        button("复制下载地址",delegate{
            try {Clipboard.SetText(DownloadUrl);status.Text="已复制 GitHub 公开版下载地址。分享当前版本请直接发送同一版的 ZIP。";}
            catch(Exception error){MessageBox.Show(this,error.Message,"下载地址未复制");}
        },false);
        card.Children.Add(grid);card.Children.Add(status);
        var reset=UI.Button("恢复内置形象",delegate{
            try {SpriteAtlas.Reset();pet.ResetFormAfterSkinSelection();update();status.Text="已换回小黑和嘿咻。";}
            catch(Exception error){MessageBox.Show(this,error.Message,"无法恢复");}
        },false);
        reset.Margin=new Thickness(0,8,0,0);reset.HorizontalAlignment=HorizontalAlignment.Left;reset.Padding=new Thickness(10,5,10,5);
        card.Children.Add(reset);update();
    }
}
}
