using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace XiaoheiDesktop {
public sealed partial class PetWindow {
    internal readonly PetAudio audio = new PetAudio(Path.Combine(Store.Dir,"sounds"));
    public event Action<string> SoundCueRequested;
    public bool CaptureSoundCues {get;set;}
    string pendingSound;
    double soundAt;

    void CueAfter(string cue,double delay) {
        pendingSound=cue;soundAt=art.Clock+delay;
    }
    void UpdateSoundCue() {
        if(pendingSound==null || art.Clock<soundAt)return;
        string cue=pendingSound;pendingSound=null;
        if(art.Clock-soundAt<.26)PlaySound(cue);
    }
    void ClearActionSound() {
        pendingSound=null;
        if(art.ClearMouth())audio.Stop();
    }

    void UpdateAudioSettings() {
        audio.Enabled = Pref.SoundEnabled;
        audio.Volume = Pref.SoundVolume;
        Pref.SoundVolume = audio.Volume;
        audio.Suppressed = Pref.Quiet || Companion.Sleeping || Timer.Running || !IsVisible;
        if(audio.Suppressed || (!CaptureSoundCues && (!audio.Enabled || audio.Volume==0)))art.ClearMouth();
    }

    public bool PlaySound(string cue) {
        UpdateAudioSettings();
        if(!audio.Play(cue,false,CaptureSoundCues))return false;
        if(cue=="cat-answer" || cue=="human-hello" || cue=="human-master") {
            art.BeginMouth(audio.MouthTrack(cue));
        }
        var notify=SoundCueRequested;if(notify!=null)notify(cue);
        return true;
    }
    public void OpenSoundSettings() {
        OpenPocket();
        pocket.ShowTab("设置");
    }

    public void Meow() {
        if(art.HumanForm || art.UsingCustomSkin || art.MouthActive)return;
        if(Timer.Running) { Say("专注结束后再听我叫吧。",2,true);return; }
        StopGuestPlay();art.CancelTail();
        Companion.Stroke();
        PlayAnimation("waving",null);
        art.BeginCatCall();
        CueAfter("cat-answer",.20);
        if(!Pref.SoundEnabled || Pref.SoundVolume<=0 || Pref.Quiet)
            Say(Pref.Quiet?"安静陪伴中，右键可调声音。":"声音已关，右键选「声音与台词」。",2,true);
        Save();RefreshPocket();
    }

    void RespondAsCat(string cue) {
        if(!art.HumanForm && !art.UsingCustomSkin)PlaySound(cue);
    }

    public void SetSoundEnabled(bool enabled) {
        Pref.SoundEnabled = enabled;
        UpdateAudioSettings();
        Save();
    }

    public void SetSoundVolume(double volume) {
        Pref.SoundVolume = volume;
        UpdateAudioSettings();
        scaleSave.Stop();
        scaleSave.Start();
    }

    public bool PreviewSound(string cue="pet") {
        UpdateAudioSettings();
        return audio.Play(cue, true);
    }
}

public sealed partial class PocketWindow {
    FrameworkElement AudioSettings() {
        var sound = UI.Stack();
        sound.Children.Add(UI.Heading("声音与台词"));
        Action refresh=null;
        sound.Children.Add(UI.Check("互动音效", pet.Pref.SoundEnabled, delegate(bool on){pet.SetSoundEnabled(on);if(refresh!=null)refresh();}));
        var level = UI.Text("", 12, UI.Muted);
        var volume = new Slider {
            Minimum = 0, Maximum = 100, Value = pet.Pref.SoundVolume * 100,
            TickFrequency = 1, IsSnapToTickEnabled = true,
            Margin = new Thickness(0, 7, 0, 8)
        };
        AutomationProperties.SetName(volume, "音效音量");
        Action display = delegate {level.Text = "音量  " + Math.Round(volume.Value) + "%";};
        volume.ValueChanged += delegate {pet.SetSoundVolume(volume.Value / 100);display();if(refresh!=null)refresh();};
        display();
        sound.Children.Add(level);
        sound.Children.Add(volume);
        sound.Children.Add(UI.Text("点猫脸听叫声，点身体换表情。变身或单击人形小黑听自我介绍。", 12, UI.Muted));
        var cues=new[]{"cat-answer","human-hello","human-master","pet","heyxiu","snack","focus-complete","tabby-paws","tabby-leaf","bidiu-hop","bidiu-bite","master-sleeve"};
        var pick=new ComboBox{ItemsSource=new[]{"猫形应声","人形自我介绍","人形喊师父","长按呼噜","嘿咻回应","咬小鱼干","专注结束","皇受落爪","皇受扑叶","比丢落地","比丢吃果子","无限衣袖"},SelectedIndex=pet.Art.HumanForm?1:0,Margin=new Thickness(0,9,0,0)};
        AutomationProperties.SetName(pick,"选择互动声音");
        Func<string> selected=delegate{return cues[pick.SelectedIndex];};
        sound.Children.Add(pick);
        var status=UI.Text("",12,UI.Muted);
        status.Margin=new Thickness(0,2,0,6);
        sound.Children.Add(status);
        var preview = UI.Button("试听", delegate {pet.PreviewSound(selected());}, false);
        preview.Margin = new Thickness(0, 9, 0, 0);
        sound.Children.Add(preview);
        Button restore=null;
        restore=UI.Button("恢复默认",delegate {
            try { pet.audio.RestoreClip(selected());refresh(); }
            catch(Exception e) {status.Text="恢复失败："+e.Message;}
        },false);
        refresh=delegate {
            bool custom=pet.audio.HasClip(selected()),speech=selected().StartsWith("human-");
            bool available=custom||PetAudio.HasBuiltIn(selected());
            bool muted=!pet.Pref.SoundEnabled || pet.Pref.SoundVolume<=0;
            preview.IsEnabled=available&&!muted;
            restore.IsEnabled=custom;
            string note=custom?"已连接本地录音。":speech?"只有气泡，导入原声后即可播放。":available?"使用内置声音。":"可选用自己的录音。";
            string tip=selected()=="human-master"?"人形点「找师父练习」时播放。":
                selected()=="human-hello"?"变身或点人形小黑时播放。":
                selected()=="cat-answer"?"单击猫脸或右键「喵一声」。":"";
            string reason=muted?"请打开互动音效，并调高音量。":
                pet.Pref.Quiet?"当前已开启安静陪伴，仅能试听。":
                pet.Timer.Running?"专注期间仅可试听。":"";
            status.Text=note+tip+reason;
            preview.Content=!available?"尚未导入录音":muted?"已静音":"试听";
        };
        var import=UI.Button("换成本地 WAV",delegate {
            var dialog=new Microsoft.Win32.OpenFileDialog{Title="选择 5 秒以内的 16 位 PCM WAV",Filter="WAV 短音效 (*.wav)|*.wav"};
            if(dialog.ShowDialog(this)!=true)return;
            try {pet.audio.ImportClip(selected(),dialog.FileName);refresh();pet.PreviewSound(selected());}
            catch(Exception e) {status.Text="未能导入："+e.Message;}
        },false);
        pick.SelectionChanged+=delegate{refresh();};
        var buttons=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Margin=new Thickness(0,6,0,6)};
        buttons.Children.Add(import);buttons.Children.Add(restore);
        buttons.Margin=new Thickness(0,8,0,8);
        sound.Children.Add(buttons);
        sound.Children.Add(UI.Text("支持 5 秒内的 16 位 PCM WAV。个人录音只留在这台电脑。",11,UI.Muted));
        refresh();
        return UI.Card(sound);
    }
}
}
