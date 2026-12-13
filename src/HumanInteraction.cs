using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace XiaoheiDesktop {
public sealed partial class PetWindow {
    Button formPlayTool,formFriendTool;

    static void SetFormTool(Button button,string label,string tip) {
        button.Tag=label;
        button.Content=ActionIcon(label);
        button.ToolTip=tip;
        AutomationProperties.SetName(button,tip);
    }
    void RefreshFormTools() {
        if(art.HumanForm) {
            SetFormTool(formPlayTool,"御金","御金练习");
            SetFormTool(formFriendTool,"师父","找师父练习");
        } else {
            SetFormTool(formPlayTool,"分身","放出或召回嘿咻");
            SetFormTool(formFriendTool,"皇受","叫皇受来玩");
        }
        if(pocket!=null)pocket.RefreshCompanionForm();
    }

    bool BeginHumanInteraction() {
        if(!art.HumanForm)return false;
        if(Timer.Running) {
            Say("等专注结束，再一起玩吧。",3,true);
            return false;
        }
        StopGuestPlay();
        art.CancelTail();
        art.Clock=clock.Elapsed.TotalSeconds;
        PlayAnimation("idle",null);
        bubble.Visibility=Visibility.Collapsed;
        return true;
    }
    public void GreetAsHuman() {
        if(art.HumanForm && art.MouthActive)return;
        if(!BeginHumanInteraction())return;
        Companion.Stroke();
        art.BeginHumanGreeting();
        CueAfter("human-hello",.16);
        if(!audio.HasClip("human-hello"))Say("我叫小黑，我也是妖精。",3,false);
        Save();RefreshPocket();
    }
    public void PracticeMetal() {
        if(!BeginHumanInteraction())return;
        Companion.Play();
        art.BeginMetalPractice();
        Save();RefreshPocket();
    }
}
public sealed partial class PocketWindow {
    internal void RefreshCompanionForm() {
        if(livePreview!=null)ShowTab("陪伴");
    }
}
}
