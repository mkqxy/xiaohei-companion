using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace XiaoheiDesktop {
public sealed partial class PetWindow {
    const int HotkeyId=0x3154, HotkeyMessage=0x0312;
    const uint ControlAltNoRepeat=0x4003, KeyT=0x54;
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd,int id);
    HwndSource shortcutSource;
    public bool TranslationShortcutActive {get{return shortcutSource!=null;}}
    IntPtr OnShortcut(IntPtr hwnd,int message,IntPtr wp,IntPtr lp,ref bool handled) {
        if(message==HotkeyMessage && wp.ToInt32()==HotkeyId && TranslationShortcutActive){
            handled=true;
            OpenTranslation();
        }
        return IntPtr.Zero;
    }
    // Register only this one explicit, optional key combination. No key or
    // clipboard monitoring; activation simply brings the editor to the front.
    internal void SetTranslationShortcut(bool enabled) {
        if(!enabled)ReleaseTranslationShortcut();
        else if(shortcutSource==null) {
            var source=HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
            if(source!=null && RegisterHotKey(source.Handle,HotkeyId,ControlAltNoRepeat,KeyT)) {
                shortcutSource=source;
                source.AddHook(OnShortcut);
            }
        }
        Pref.TranslationShortcut=TranslationShortcutActive;
        Save();
    }
    void ReleaseTranslationShortcut() {
        var source=shortcutSource;
        shortcutSource=null;
        if(source==null || source.IsDisposed)return;
        UnregisterHotKey(source.Handle,HotkeyId);
        source.RemoveHook(OnShortcut);
    }
}

public sealed partial class PocketWindow {
    FrameworkElement TranslationShortcutCard() {
        var panel=UI.Stack();
        panel.Children.Add(UI.Heading("随手翻译"));
        var toggle=UI.Check("用 Ctrl + Alt + T 打开翻译小窗",pet.TranslationShortcutActive,null);
        const string privacy="快捷键只打开小窗。开启自动翻译时，停笔 0.7 秒后原文会发给 MyMemory。可在小窗左下角关闭。";
        var hint=UI.Text(privacy,12,UI.Muted);
        toggle.Click+=delegate {
            bool enabled=toggle.IsChecked==true;
            pet.SetTranslationShortcut(enabled);
            toggle.IsChecked=pet.TranslationShortcutActive;
            bool failed=enabled&&!pet.TranslationShortcutActive;
            hint.Foreground=failed?PetArt.B("#97442B"):UI.Muted;
            hint.Text=failed?"快捷键不可用，可能已被占用。右键小黑也能打开翻译。":privacy;
        };
        panel.Children.Add(toggle);panel.Children.Add(hint);
        return UI.Card(panel);
    }
}
}
