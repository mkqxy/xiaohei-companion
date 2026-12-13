using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using XiaoheiDesktop;

class TranslationTests {
    static int count;
    static void Check(bool ok,string name) { count++; if(!ok){Console.Error.WriteLine("Failed assertion: "+name);throw new Exception(name);} }
    static void Expect<T>(Action f,string label) where T:Exception {
        try {f();}catch(T){count++;return;}
        throw new Exception(label);
    }
    static string Query(string url) {
        var uri=new Uri(url);
        Check(uri.Scheme=="https" && uri.Host=="api.mymemory.translated.net" && uri.AbsolutePath=="/get","Only HTTPS lookups");
        string[] parts=uri.Query.Substring(1).Split('&');
        Check(parts.Length==3 && parts[0].StartsWith("q=") && parts[1].StartsWith("langpair=") && parts[2]=="mt=1","No incidental metadata");
        return Uri.UnescapeDataString(parts[0].Substring(2));
    }
    static void Model() {
        Check(Translation.Languages.Count()==9,"Eight manual languages and Auto");
        Check(Translation.Guess("雨が降っています。")=="ja" && Translation.Guess("안녕하세요!")=="ko","Kana and Hangul");
        Check(Translation.Guess("你好，Windows！")=="zh-CN" && Translation.Guess("Good morning!")=="en","Chinese and English");
        Check(Translation.Guess("Добрый день")=="ru","Russian Cyrillic");
        var queries=new List<string>();
        var token=CancellationToken.None;
        Func<string,CancellationToken,string> echo=delegate(string url,CancellationToken t) {
            string q=Query(url);queries.Add(q);
            Check(Encoding.UTF8.GetByteCount(q)<=500,"UTF-8 segment size");
            return new JavaScriptSerializer().Serialize(new {responseStatus=200,responseData=new{translatedText=WebUtility.HtmlEncode(q)}});
        };
        string sample="  A+B? 50% & # | 文 😸\r\n\r\n <&>  ";
        Check(Translation.Translate(sample,"auto","fr",echo,token)==sample && queries.Count==2,"Query escaping and blank lines");
        string large=new String('纸',166)+"🐈"+new String('山',191);
        queries.Clear();
        Check(Translation.Translate(large,"zh-CN","en",echo,token)==large && queries.Count==3,"No split surrogate pairs at byte 500");
        queries.Clear();
        Expect<ArgumentException>(()=>Translation.Translate(" ","auto","en",echo,token),"Blank");
        Expect<ArgumentException>(()=>Translation.Translate("hi","auto","en",echo,token),"Same language");
        Expect<ArgumentException>(()=>Translation.Translate("hi","en&key=something","zh-CN",echo,token),"Unknown code");
        Expect<ArgumentException>(()=>Translation.Translate(new String('x',1001),"en","fr",echo,token),"Too long");
        Expect<ArgumentException>(()=>Translation.Translate(String.Join("\n",Enumerable.Repeat("line",11)),"en","de",echo,token),"Too many lines");
        Expect<OperationCanceledException>(()=>Translation.Translate("Hello","en","es",echo,new CancellationToken(true)),"Cancelled");
        Check(queries.Count==0,"Validation before any request");
        Expect<InvalidDataException>(()=>Translation.Translate("ok","en","fr",(q,t)=>"{}",token),"No response");
        Expect<InvalidDataException>(()=>Translation.Translate("ok","en","fr",(q,t)=>"<html/>",token),"Do not display HTML as a translation");
        Expect<InvalidOperationException>(()=>Translation.Translate("ok","en","fr",(q,t)=>"{\"quotaFinished\":true,\"responseStatus\":429}",token),"Quota");
        var reply=new {responseStatus=200, responseData=new {translatedText="Hello"}, matches=new[]{
            new {segment="你好",translation="Hello!"},new {segment="你好啊",translation="Hello there!"},new {segment="你好！",translation="Hi!"}}};
        string[] choices=Translation.LookUp("你好","zh-CN","en",(q,t)=>new JavaScriptSerializer().Serialize(reply),token);
        Check(choices.SequenceEqual(new[]{"Hello","Hi!"}),"Only distinct whole-phrase alternatives");
        var cancel=new CancellationTokenSource();
        int calls=0;
        Expect<OperationCanceledException>(()=>Translation.Translate(large,"zh-CN","en",(q,t)=>{calls++;cancel.Cancel();return "{}";},cancel.Token),"Cancel pending query");
        Check(calls==1,"No further requests after cancellation");cancel.Dispose();
    }
    static T Field<T>(object w,string name) {return (T)w.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(w);}
    static void Pump() {
        var frame=new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background,new Action(delegate {frame.Continue=false;}));
        Dispatcher.PushFrame(frame);
    }
    static void Click(TranslationWindow w,string name) {
        Field<Button>(w,name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump();
    }
    static void WaitForTimer(int milliseconds=420) {
        var frame=new DispatcherFrame();
        var timer=new DispatcherTimer(DispatcherPriority.ApplicationIdle){Interval=TimeSpan.FromMilliseconds(milliseconds)};
        timer.Tick+=delegate { timer.Stop();frame.Continue=false; };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }
    static void Composition(TextBox editor,RoutedEvent step) {
        var text=new TextComposition(InputManager.Current,editor,"");
        var args=new TextCompositionEventArgs(Keyboard.PrimaryDevice,text){RoutedEvent=step};
        editor.RaiseEvent(args);
    }
    static void AutomaticTest(){
        var tasks=new List<TaskCompletionSource<string[]>>();
        var tokens=new List<CancellationToken>();
        var inputs=new List<string>();
        var w=new TranslationWindow((text,from,to,token)=>{
            var pending=new TaskCompletionSource<string[]>();
            tasks.Add(pending);tokens.Add(token);inputs.Add(from+"|"+to+"|"+text);
            return pending.Task;
        }){ShowActivated=false,ShowInTaskbar=false,Left=-6000,Top=-6000};
        w.Show();Pump();
        var input=Field<TextBox>(w,"input");
        var output=Field<TextBox>(w,"output");
        var automatic=Field<CheckBox>(w,"autoTranslate");
        var timer=Field<DispatcherTimer>(w,"debounce");
        var provider=Field<TextBlock>(w,"provider");
        Check(automatic.IsChecked==true&&provider.Text.Contains("MyMemory")&&provider.Text.Contains("停笔"),"Automatic mode and service visible on open");
        Check(timer.Interval==TimeSpan.FromMilliseconds(700)&&!timer.IsEnabled,"No lookups on open, 700 ms debounce");
        // Keep the production interval through the first paint on loaded Windows runners.
        input.Text=" ";Check(!timer.IsEnabled,"No lookup for whitespace");
        input.Text=new string('x',1001);Check(!timer.IsEnabled,"No lookup when input is too long");
        input.Text="Hello";WaitForTimer(25);
        input.Text="Hello there";
        Check(timer.IsEnabled&&tasks.Count==0,"Debounce defers intermediate edits");
        WaitForTimer(1000);
        timer.Interval=TimeSpan.FromMilliseconds(190);
        Check(inputs.SequenceEqual(new[]{"en|zh-CN|Hello there"})&&!timer.IsEnabled,"Final text runs once without a click");
        input.Text="你好。";WaitForTimer();
        Check(tokens[0].IsCancellationRequested&&inputs[1]=="zh-CN|en|你好。","New query cancels the previous one and recomputes the language");
        tasks[1].SetResult(new[]{"Hello."});tasks[0].SetResult(new[]{"stale"});Pump();
        Check(output.Text=="Hello.","A slow result cannot overwrite a newer one");
        var select=typeof(TranslationWindow).GetMethod("SelectLanguage",BindingFlags.Instance|BindingFlags.NonPublic);
        select.Invoke(w,new object[]{false,"ja"});WaitForTimer();
        Check(inputs[2]=="zh-CN|ja|你好。","Choosing a different language automatically translates");
        tasks[2].SetResult(new[]{"こんにちは。"});Pump();Click(w,"swap");WaitForTimer();
        Check(inputs[3]=="ja|zh-CN|こんにちは。","Swapping languages automatically translates the last answer");
        automatic.IsChecked=false;
        Check(tokens[3].IsCancellationRequested&&!timer.IsEnabled&&provider.Text.Contains("手动"),"Disabling cancels an automatic request");
        tasks[3].SetResult(new[]{"stale"});Pump();
        input.Text="またね";WaitForTimer();
        Check(tasks.Count==4&&output.Text=="","Manual mode never sends on pause");
        automatic.IsChecked=true;Check(timer.IsEnabled,"Enabled with pending text");
        automatic.IsChecked=false;WaitForTimer();
        Check(tasks.Count==4&&!timer.IsEnabled,"Turning off during debounce prevents the request");
        automatic.IsChecked=true;Click(w,"submit");WaitForTimer();
        Check(tasks.Count==5&&!timer.IsEnabled,"Manual submit immediately replaces the scheduled lookup");
        Click(w,"submit");WaitForTimer();
        Check(tasks.Count==5&&tokens[4].IsCancellationRequested,"Cancel does not requeue");
        tasks[4].SetCanceled();Pump();
        input.Text="仮";Click(w,"clear");WaitForTimer();
        Check(tasks.Count==5&&!timer.IsEnabled,"Clear cancels debounce");
        Composition(input,TextCompositionManager.PreviewTextInputStartEvent);
        input.Text="か";Composition(input,TextCompositionManager.PreviewTextInputUpdateEvent);
        input.Text="かな";WaitForTimer();
        Check(!timer.IsEnabled&&tasks.Count==5,"IME candidates stay local even during a long pause");
        input.Text="仮名";Composition(input,TextCompositionManager.PreviewTextInputEvent);
        WaitForTimer();
        Check(tasks.Count==6&&inputs[5]=="ja|zh-CN|仮名","Only committed IME text sent");
        input.Text="また";w.Close();WaitForTimer();
        Check(tokens[5].IsCancellationRequested&&!timer.IsEnabled&&tasks.Count==6,"Close stops scheduled and in-flight requests");
        tasks[5].SetCanceled();Pump();
    }
    static void WindowTest() {
        var list=new List<TaskCompletionSource<string[]>>();
        var tokens=new List<CancellationToken>();
        var pairs=new List<string>();
        Func<string,string,string,CancellationToken,Task<string[]>> service=(text,from,to,token)=>{
            var t=new TaskCompletionSource<string[]>();
            list.Add(t);tokens.Add(token);pairs.Add(from+"|"+to);return t.Task;
        };
        var w=new TranslationWindow(service){ShowActivated=false,ShowInTaskbar=false,Left=-6000,Top=-6000};
        w.Show();Pump();
        var input=Field<TextBox>(w,"input");var output=Field<TextBox>(w,"output");
        var go=Field<Button>(w,"submit");var copy=Field<Button>(w,"copy");
        Check(!go.IsEnabled && !copy.IsEnabled && input.Text=="" && output.IsReadOnly,"Empty and private at startup");
        Field<CheckBox>(w,"autoTranslate").IsChecked=false;
        input.Text="Hello";Pump();
        Check(go.IsEnabled && list.Count==0,"No automatic submission in manual mode");
        Click(w,"submit");Check(pairs[0]=="en|zh-CN","First language pair");
        input.Text="一起散步吧。";Pump();
        Check(tokens[0].IsCancellationRequested && list.Count==1,"Editing cancels without resending");
        Click(w,"submit");Check(pairs[1]=="zh-CN|en","Auto-switch to English");
        list[1].SetResult(new[]{"Let's take a walk.","Let's go for a walk."});Pump();
        list[0].SetResult(new[]{"stale"});Pump();
        Check(output.Text=="Let's take a walk." && copy.IsEnabled,"Late replies cannot replace current output");
        Click(w,"alternate");Check(output.Text=="Let's go for a walk." && list.Count==2,"Alternate without a new request");
        Click(w,"alternate");Click(w,"swap");
        Check(input.Text=="Let's take a walk." && output.Text=="" && !copy.IsEnabled && list.Count==2,"Swap supports reverse lookup without transmission");
        Click(w,"submit");Check(pairs[2]=="en|zh-CN","Swapped language pair");
        Click(w,"submit");Check(tokens[2].IsCancellationRequested && list.Count==3,"Second click cancels");
        list[2].SetCanceled();Pump();
        Click(w,"submit");list[3].SetException(new WebException("private-data"));Pump();
        var hint=Field<TextBlock>(w,"message");
        Check(!copy.IsEnabled && go.IsEnabled && hint.Text.Contains("网络") && !hint.Text.Contains("private"),"Friendly error, ready to retry");
        Click(w,"clear");Check(input.Text=="" && output.Text=="" && !go.IsEnabled,"Clear");
        input.Text=new String('a',1001);Check(!go.IsEnabled && input.Text.Length==1001,"Do not silently truncate");
        input.Text="Test";Click(w,"pin");Check(!w.Topmost,"Unpin");
        Click(w,"submit");w.Close();Check(tokens[4].IsCancellationRequested,"Closing cancels");
        list[4].SetResult(new[]{"ignored"});Pump();
        Check(output.Text=="","Closed window ignores completion");
    }
    [STAThread] static void Main(string[] args) {
        Model();
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        WindowTest();AutomaticTest();app.Shutdown();
        Console.WriteLine("PASS: "+count+" translation engine and window assertions (offline).");
    }
}
