using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace XiaoheiDesktop {
public sealed partial class PetWindow {
    TranslationWindow translator;
    public void OpenTranslation() {
        gestures.CancelPendingTap();
        if(translator==null) {
            translator=new TranslationWindow(Translation.RunAsync,Pref.AutoTranslate,delegate(bool enabled) {
                Pref.AutoTranslate=enabled;
                Save();
            });
            translator.Closed+=delegate{translator=null;};
            translator.Place(WorkArea(),Left,Top,Width,Height);
        }
        if(!translator.IsVisible)translator.Show();
        translator.WindowState=WindowState.Normal;
        translator.Activate();
        translator.FocusEditor();
    }
}

// The window owns its transient text and pending request. Only one may be open
// per pet. No provider SDK, clipboard listener, stored history or API keys.
public sealed class TranslationWindow : Window {
    static readonly Brush faint=PetArt.B("#71847D");
    readonly TextBox input=new TextBox(), output=new TextBox();
    readonly TextBlock count=PocketDesign.Type("",11.5,UI.Muted);
    readonly TextBlock empty=PocketDesign.Type("输入文字，或粘贴一段原文",15.5,faint);
    readonly TextBlock message=PocketDesign.Type("",14.5,faint);
    readonly Button source,target,swap,pin,submit,copy,clear,alternate;
    readonly CheckBox autoTranslate;
    readonly TextBlock provider=PocketDesign.Type("",12,UI.Muted);
    readonly DispatcherTimer debounce=new DispatcherTimer(DispatcherPriority.Background) {
        Interval=TimeSpan.FromMilliseconds(700)
    };
    string[] answers=new string[0];
    int choice;
    readonly Func<string,string,string,CancellationToken,Task<string[]>> run;
    string from="auto", to="zh-CN", preferredTarget="zh-CN";
    CancellationTokenSource pending;
    bool swapping, composing, automaticRequest;
    string Source {get{return from=="auto"?Translation.Guess(input.Text):from;}}

    public TranslationWindow():this(Translation.RunAsync) {}
    public TranslationWindow(Func<string,string,string,CancellationToken,Task<string[]>> translate)
        :this(translate,true,null) {}
    internal TranslationWindow(Func<string,string,string,CancellationToken,Task<string[]>> translate,
                               bool automatic,Action<bool> saveAutomatic) {
        run=translate;
        Title="随手翻译 · 小黑的口袋";
        WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;
        Background=Brushes.Transparent;UseLayoutRounding=true;Topmost=true;
        WindowStartupLocation=WindowStartupLocation.Manual;
        FontFamily=new FontFamily("Microsoft YaHei UI");Foreground=UI.Ink;
        Width=444;Height=482;
        TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
        var surface=new Grid {Margin=new Thickness(12)};
        surface.Children.Add(new Border {Background=Brushes.White,CornerRadius=new CornerRadius(21),
            Effect=new DropShadowEffect {BlurRadius=19,ShadowDepth=3,Direction=270,Color=Color.FromRgb(29,60,47),Opacity=.22}});
        var stack=new Grid();
        foreach(int height in new int[]{42,51,0,0,57})stack.RowDefinitions.Add(new RowDefinition{
            Height=height==0?new GridLength(1,GridUnitType.Star):new GridLength(height)});
        surface.Children.Add(new Border{Background=Brushes.White,CornerRadius=new CornerRadius(21),BorderBrush=UI.Line,
            BorderThickness=new Thickness(1),Padding=new Thickness(17,10,17,6),Child=stack});
        Content=surface;

        var header=new DockPanel{Background=Brushes.Transparent};
        var close=PocketDesign.Control("close",null,"关闭翻译（Esc）",Close,Brushes.Transparent,UI.Ink);
        Right(header,close);
        pin=PocketDesign.Control("pin",null,"取消置顶",delegate{Topmost=!Topmost;RefreshPin();},PocketDesign.Mist,PocketDesign.Pine);
        pin.Margin=new Thickness(0,0,5,0);Right(header,pin);
        var title=PocketDesign.Row();
        title.Children.Add(PocketDesign.Badge(31));
        var heading=PocketDesign.Type("随手翻译",17,UI.Ink,true);
        heading.Margin=new Thickness(10,0,0,0);title.Children.Add(heading);
        var handle=new Border{Child=title,Background=Brushes.Transparent,Cursor=Cursors.SizeAll};
        handle.MouseLeftButtonDown+=delegate(object s,MouseButtonEventArgs e){
            if(e.LeftButton==MouseButtonState.Pressed)DragMove();
        };
        header.Children.Add(handle);Add(stack,header,0);
        var languages=new Grid {Margin=new Thickness(3,3,3,5)};
        languages.ColumnDefinitions.Add(new ColumnDefinition());
        languages.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(46)});
        languages.ColumnDefinitions.Add(new ColumnDefinition());
        source=UI.Button("",delegate{Choose(true);},false);
        target=UI.Button("",delegate{Choose(false);},false);
        foreach(var b in new[]{source,target}) {
            b.Padding=new Thickness(6,6,6,6); b.Background=Brushes.Transparent;
        }
        swap=PocketDesign.Control("swap",null,"交换语言",Swap,Brushes.White,PocketDesign.Pine);
        swap.Width=40;swap.Height=31;
        Grid.SetColumn(swap,1);Grid.SetColumn(target,2);
        languages.Children.Add(source);languages.Children.Add(swap);languages.Children.Add(target);
        Add(stack,new Border{Child=languages,Background=PetArt.B("#F0F5F2"),CornerRadius=new CornerRadius(12),Margin=new Thickness(0,4,0,1)},1);

        var editBar=new DockPanel();
        var paste=PocketDesign.Control("paste","粘贴","粘贴原文",Paste,Brushes.Transparent,PocketDesign.Pine);
        clear=PocketDesign.Control("clear",null,"清空原文和译文",delegate{input.Clear();FocusEditor();},Brushes.Transparent,UI.Muted);
        Right(editBar,clear);Right(editBar,paste);
        count.Margin=new Thickness(4,0,0,0);editBar.Children.Add(count);
        var editor=TextArea(input,empty,editBar,false);
        editor.BorderThickness=new Thickness(1);editor.BorderBrush=UI.Line;
        input.IsKeyboardFocusedChanged+=delegate{editor.BorderBrush=input.IsKeyboardFocused ? PetArt.B("#64A994") : UI.Line;};
        Add(stack,editor,2);

        var resultBar=new DockPanel();
        copy=PocketDesign.Control("copy","复制","复制译文",Copy,Brushes.Transparent,PocketDesign.Pine);
        Right(resultBar,copy);
        alternate=UI.Button("",delegate{if(answers.Length>1)ShowAnswer((choice+1)%answers.Length);},false);
        alternate.Foreground=PocketDesign.Pine;alternate.Background=Brushes.White;
        alternate.Padding=new Thickness(10,4,10,4);
        alternate.ToolTip="切换本次查询的其他译法，不会重新联网";
        Right(resultBar,alternate);
        var resultLabel=PocketDesign.Type("译文",12,PocketDesign.Pine,true);
        resultLabel.Margin=new Thickness(4,0,0,0);resultBar.Children.Add(resultLabel);
        Add(stack,TextArea(output,message,resultBar,true),3);
        var bottom=new DockPanel{Margin=new Thickness(2,4,0,0)};
        submit=UI.Button("翻译",Submit,true);
        submit.MinWidth=142;submit.Height=39;submit.Padding=new Thickness(14,5,14,5);
        submit.ToolTip="按 Ctrl + Enter 翻译，按 Enter 换行";
        Right(bottom,submit);
        var service=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        autoTranslate=UI.Check("自动翻译",automatic,delegate(bool enabled) {
            if(saveAutomatic!=null)saveAutomatic(enabled);
            RefreshMode();
            if(enabled)QueueTranslation();
            else {
                debounce.Stop();
                if(pending!=null && automaticRequest)Reset(false);
            }
        });
        autoTranslate.HorizontalAlignment=HorizontalAlignment.Left;
        autoTranslate.Margin=new Thickness(0,0,0,2);
        AutomationProperties.SetName(autoTranslate,"自动翻译");
        service.Children.Add(autoTranslate);
        service.Children.Add(provider);
        service.ToolTip="自动翻译会在输入或粘贴后稍候 0.7 秒再发送。请勿输入敏感信息。小黑不保存翻译历史。";
        bottom.Children.Add(service); Add(stack,bottom,4);
        debounce.Tick+=AutoTick;
        input.TextChanged+=delegate {if(!swapping)Edited(true);};
        // Composition text can be visible in the TextBox before the user selects
        // a candidate. Watch handled events too, as WPF's text editor consumes them.
        input.AddHandler(TextCompositionManager.PreviewTextInputStartEvent,new TextCompositionEventHandler(BeginComposition),true);
        input.AddHandler(TextCompositionManager.PreviewTextInputUpdateEvent,new TextCompositionEventHandler(BeginComposition),true);
        input.AddHandler(TextCompositionManager.PreviewTextInputEvent,new TextCompositionEventHandler(EndComposition),true);
        input.LostKeyboardFocus+=delegate {composing=false;};
        PreviewKeyDown+=delegate(object s,KeyEventArgs e) {
            if(composing)return;
            if(e.Key==Key.Escape) {e.Handled=true;Close();}
            else if(e.Key==Key.Return && Keyboard.Modifiers==ModifierKeys.Control) {
                e.Handled=true;if(pending==null && submit.IsEnabled)Submit();
            }
        };
        Loaded+=delegate{FocusEditor();};
        Closed+=delegate{Cancel();};
        RefreshPin();RefreshMode();Reset(true);
    }
    internal void Place(Rect area,double left,double top,double width,double height) {
        Width=Math.Min(Width,area.Width);Height=Math.Min(Height,area.Height);
        double x=left-Width;
        if(x<area.Left) x=left+width;
        Left=Math.Max(area.Left,Math.Min(x,area.Right-Width));
        Top=Math.Max(area.Top,Math.Min(top+height-Height,area.Bottom-Height));
    }
    internal void FocusEditor() {input.Focus();Keyboard.Focus(input);}
    static void Add(Grid stack,FrameworkElement element,int row) {
        Grid.SetRow(element,row);stack.Children.Add(element);
    }
    static void Right(DockPanel row,Button control) {
        control.VerticalAlignment=VerticalAlignment.Center;
        DockPanel.SetDock(control,Dock.Right);row.Children.Add(control);
    }
    static Border TextArea(TextBox box,TextBlock hint,DockPanel tools,bool result) {
        var panel=new DockPanel();
        DockPanel.SetDock(tools,Dock.Bottom);
        panel.Children.Add(tools);
        var body=new Grid {Margin=new Thickness(3,0,0,4)};
        box.FontSize=result ? 17 : 16;box.IsReadOnly=result;
        box.TextWrapping=TextWrapping.Wrap;box.AcceptsReturn=true;box.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;
        box.BorderThickness=new Thickness(0);box.Padding=new Thickness(0);
        box.Background=Brushes.Transparent;box.Foreground=result ? PetArt.B("#104B40") : UI.Ink;
        box.CaretBrush=PocketDesign.Pine;
        box.VerticalContentAlignment=VerticalAlignment.Top;box.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        var scrollHost=new FrameworkElementFactory(typeof(ScrollViewer),"PART_ContentHost");
        scrollHost.SetValue(FrameworkElement.FocusableProperty,false);
        box.Template=new ControlTemplate(typeof(TextBox)){VisualTree=scrollHost};
        AutomationProperties.SetName(box,result?"译文":"原文");
        TextBlock.SetLineHeight(box,25);
        body.Children.Add(box);
        hint.IsHitTestVisible=false;hint.VerticalAlignment=VerticalAlignment.Top;hint.Margin=new Thickness(2,2,0,0);
        body.Children.Add(hint);panel.Children.Add(body);
        return new Border{Child=panel,CornerRadius=new CornerRadius(14),Background=result?PetArt.B("#EAF6EF"):Brushes.White,
            Padding=new Thickness(11,12,8,6),Margin=new Thickness(0,10,0,0)};
    }
    void RefreshPin() {
        pin.Background=Topmost ? PocketDesign.Mist : Brushes.Transparent;
        pin.ToolTip=Topmost ? "取消置顶" : "置顶翻译窗口";
        AutomationProperties.SetName(pin,pin.ToolTip.ToString());
    }
    static FrameworkElement LanguageLabel(string name) {
        var label=PocketDesign.Row();
        var title=PocketDesign.Type(name,14,UI.Ink,true);title.Margin=new Thickness(0,0,6,0);
        label.Children.Add(title);label.Children.Add(PocketDesign.Icon("down",UI.Muted,15));return label;
    }
    void RefreshLanguages() {
        string name=from=="auto" && !String.IsNullOrWhiteSpace(input.Text) ? "自动 · "+Translation.Label(Source) : Translation.Label(from);
        source.Content=LanguageLabel(name);target.Content=LanguageLabel(Translation.Label(to));
        source.ToolTip="原文语言。自动识别中、英、日、韩、俄，其他语言请手动选择。";
        target.ToolTip="译文语言";
        AutomationProperties.SetName(source,"原文语言 "+name);
        AutomationProperties.SetName(target,"译文语言 "+Translation.Label(to));
    }
    void Choose(bool original) {
        var button=original?source:target;
        var menu=new ContextMenu {FontFamily=FontFamily,FontSize=14,Foreground=UI.Ink,
            Background=Brushes.White,BorderBrush=UI.Line,MinWidth=button.ActualWidth,Padding=new Thickness(4),PlacementTarget=button,Placement=PlacementMode.Bottom};
        foreach(var code in Translation.Languages) {
            if(!original && code=="auto")continue;
            string chosen=code;
            var item=new MenuItem{Header=Translation.Label(code),IsCheckable=true,IsChecked=code==(original?from:to),Padding=new Thickness(7,6,10,6)};
            item.Click+=delegate{SelectLanguage(original,chosen);};
            menu.Items.Add(item);
        }
        menu.IsOpen=true;
    }
    void SelectLanguage(bool original,string code) {
        if(original) {
            if(from==code)return;
            string previous=Source;from=code;
            if(from=="auto")to=AutoTarget();
            else if(to==Source)to=previous!=Source?previous:Translation.Other(Source);
        } else {
            if(to==code)return;
            if(code==Source && (from!="auto" || !String.IsNullOrWhiteSpace(input.Text))) {
                Swap();return;
            }
            to=code;preferredTarget=code;
        }
        Edited(false);FocusEditor();
    }
    void Swap() {
        string old=Source;
        if(old==to)old=Translation.Other(to);
        from=to;to=old;
        if(output.Text.Length>0) {
            swapping=true;
            try {input.Text=output.Text;input.CaretIndex=input.Text.Length;}
            finally {swapping=false;}
        }
        Edited(false);FocusEditor();
    }
    void Message(string text,bool error) {
        message.Text=text;message.Foreground=error?PetArt.B("#97442B"):faint;
        message.Visibility=Visibility.Visible;
    }
    void Cancel() {
        debounce.Stop();
        var old=pending;pending=null;
        if(old!=null)old.Cancel();
    }
    void RefreshMode() {
        bool automatic=autoTranslate.IsChecked==true;
        provider.Text=automatic?"停笔 0.7 秒后发送至 MyMemory":"手动翻译时发送至 MyMemory";
        empty.Text=automatic?"输入或粘贴文字，停笔后自动翻译":"输入文字，或粘贴一段原文";
    }
    void BeginComposition(object sender,TextCompositionEventArgs args) {
        composing=true;
        debounce.Stop();
    }
    void EndComposition(object sender,TextCompositionEventArgs args) {
        if(!composing)return;
        composing=false;
        QueueTranslation();
    }
    void Edited(bool textChanged) {
        Reset(textChanged);
        QueueTranslation();
    }
    bool ReadyForAuto {
        get {return autoTranslate.IsChecked==true && !composing && IsVisible &&
                    pending==null && submit.IsEnabled && output.Text.Length==0;}
    }
    void QueueTranslation() {
        debounce.Stop();
        if(ReadyForAuto)debounce.Start();
    }
    void AutoTick(object sender,EventArgs args) {
        debounce.Stop();
        if(ReadyForAuto)StartRequest(true);
    }
    string AutoTarget() {
        return !String.IsNullOrWhiteSpace(input.Text) && Source==preferredTarget ? Translation.Other(Source) : preferredTarget;
    }
    void Reset(bool edited) {
        Cancel();
        if(edited && from=="auto")to=AutoTarget();
        RefreshLanguages();
        count.Text=input.Text.Length+" / "+Translation.MaxLength;
        count.ToolTip=null;
        bool tooLong=input.Text.Length>Translation.MaxLength,blank=String.IsNullOrWhiteSpace(input.Text);
        count.Foreground=tooLong?PetArt.B("#97442B"):UI.Muted;
        empty.Visibility=input.Text.Length==0?Visibility.Visible:Visibility.Collapsed;
        clear.IsEnabled=input.Text.Length>0;
        answers=new string[0];alternate.Visibility=Visibility.Collapsed;
        output.Clear();copy.IsEnabled=false;copy.Content=PocketDesign.Labeled("copy","复制",PocketDesign.Pine);
        Message(tooLong ? "文字太长了，请分段翻译。每次最多 1000 个字符。" : "译文会显示在这里",tooLong);
        submit.IsEnabled=!blank && !tooLong;
        ActionLabel(false);
    }
    void ActionLabel(bool busy) {
        var content=PocketDesign.Row();
        content.Children.Add(PocketDesign.Type(busy?"取消翻译":"翻译",14,Brushes.White,true));
        if(!busy) {
            var shortcut=PocketDesign.Type("Ctrl + Enter",11,PetArt.B("#D6ECE3"));
            shortcut.Margin=new Thickness(12,0,0,0);content.Children.Add(shortcut);
        }
        submit.Content=content;AutomationProperties.SetName(submit,busy?"取消翻译":"翻译");
        submit.ToolTip=busy?"停止本次翻译":"按 Ctrl + Enter 翻译，按 Enter 换行";
    }
    void Paste() {
        try {
            string text=Clipboard.GetText(TextDataFormat.UnicodeText);
            if(String.IsNullOrWhiteSpace(text)) {PasteProblem("剪贴板里没有文字。");return;}
            if(text.Length>Translation.MaxLength) {PasteProblem("剪贴板内容超过 1000 个字符，请分段复制。");return;}
            input.Text=text;input.CaretIndex=text.Length;FocusEditor();
        } catch {PasteProblem("剪贴板暂时不可用，请稍后再试。");}
    }
    void PasteProblem(string text) {
        if(output.Text.Length==0 && pending==null) Message(text,true);
        else {count.Text="粘贴失败";count.ToolTip=text;}
    }
    void ShowAnswer(int index) {
        choice=index;
        message.Text="";message.Visibility=Visibility.Collapsed;
        output.Text=answers[index];output.ScrollToHome();copy.IsEnabled=true;
        copy.Content=PocketDesign.Labeled("copy","复制",PocketDesign.Pine);
        alternate.Visibility=answers.Length>1 ? Visibility.Visible : Visibility.Collapsed;
        alternate.Content="换个译法  "+(index+1)+"/"+answers.Length;
    }
    void Copy() {
        if(output.Text.Length==0)return;
        try {
            Clipboard.SetText(output.Text);
            copy.Content=PocketDesign.Labeled("check","已复制",PocketDesign.Pine);
        } catch {copy.Content=PocketDesign.Labeled("copy","重试复制",PocketDesign.Pine);}
    }
    void Submit() {
        if(composing)return;
        if(pending!=null) {Reset(false);Message("已取消，原文还在。",false);return;}
        if(submit.IsEnabled)StartRequest(false);
    }
    async void StartRequest(bool automatic) {
        Reset(false);
        automaticRequest=automatic;
        var current=new CancellationTokenSource(TimeSpan.FromSeconds(35));pending=current;
        ActionLabel(true);Message("正在翻译…",false);
        try {
            string[] values=await run(input.Text,Source,to,current.Token);
            current.Token.ThrowIfCancellationRequested();
            if(current!=pending)return;
            if(values==null || values.Length==0)throw new InvalidDataException();
            answers=values;ShowAnswer(0);
        } catch(Exception e) {
            if(current!=pending)return;
            if(current.IsCancellationRequested)Message("连接超时，请检查网络后重试。",true);
            else if(e is ArgumentException || (e is InvalidOperationException && !(e is System.Net.WebException)))Message(e.Message,true);
            else if(e is InvalidDataException)Message("翻译服务未返回有效译文，请重试或切换语言。",true);
            else Message("暂时连不上 MyMemory，请检查网络后重试。",true);
        } finally {
            if(current==pending) {pending=null;ActionLabel(false);}
            current.Dispose();
        }
    }
}
}
