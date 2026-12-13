using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Cache;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace XiaoheiDesktop {
// The editor calls this service after a typing pause or a manual submit.
// Neither local language detection nor opening the editor sends anything.
public static class Translation {
    public const int MaxLength = 1000;
    public const int MaxBytes = 500;
    static readonly string[] codes = {"auto", "zh-CN", "en", "ja", "ko", "fr", "de", "es", "ru"};
    static readonly string[] names = {"自动识别", "中文", "英语", "日语", "韩语", "法语", "德语", "西班牙语", "俄语"};
    public static IEnumerable<string> Languages { get { return Array.AsReadOnly(codes); } }
    public static string Label(string code) {
        int i = Array.IndexOf(codes, code);
        return names[i < 0 ? 0 : i];
    }
    public static string Guess(string text) {
        int han=0, kana=0, hangul=0, latin=0, cyrillic=0;
        foreach(char c in text ?? "") {
            if(c>='\u3041' && c<='\u30ff' || c>='\uff66' && c<='\uff9f') kana++;
            else if(c>='\uac00' && c<='\ud7a3' || c>='\u3131' && c<='\u318e') hangul++;
            else if(c>='\u3400' && c<='\u9fff' || c>='\uf900' && c<='\ufaff') han++;
            else if(c>='\u0400' && c<='\u04ff') cyrillic++;
            else if(c<='\u024f' && Char.IsLetter(c)) latin++;
        }
        if(kana>0 && kana+han>=hangul && 4*(kana+han)>=latin) return "ja";
        if(hangul>0 && hangul>=han && 4*hangul>=latin) return "ko";
        if(cyrillic>0 && cyrillic>=latin && cyrillic>=han) return "ru";
        return han>0 && han*4>=latin ? "zh-CN" : "en";
    }
    public static string Other(string language) { return language=="zh-CN" ? "en" : "zh-CN"; }

    // Prefer sentence, then word boundaries. Never split a UTF-16 surrogate or
    // send more than the service's 500 UTF-8 bytes per segment.
    static int End(string value, int begin) {
        int bytes=0, sentence=0, word=0, i=begin;
        while(i<value.Length) {
            char ch=value[i];
            int characters=Char.IsSurrogatePair(value,i) ? 2 : 1;
            bytes+=characters==2 ? 4 : ch<=127 ? 1 : ch<=2047 ? 2 : 3;
            if (bytes>MaxBytes) break;
            i+=characters;
            if ("。！？；!?;".IndexOf(ch)>=0 || (ch=='.' && i<value.Length && Char.IsWhiteSpace(value[i]))) sentence=i;
            else if (Char.IsWhiteSpace(ch) || "，、,：:".IndexOf(ch)>=0) word=i;
        }
        if(i==value.Length) return i;
        int halfway=begin+(i-begin)/2;
        return sentence>=halfway ? sentence : word>=halfway ? word : i;
    }
    public static string Translate(string text, string from, string to, Func<string,CancellationToken,string> get, CancellationToken token) {
        return LookUp(text,from,to,get,token)[0];
    }
    static string Phrase(string text) {
        return WebUtility.HtmlDecode(text??"").Trim().TrimEnd('.','。','!','！','?','？').TrimEnd();
    }
    // Alternatives are available only for a single segment. A fuzzy search
    // hit for a different phrase must never appear as the user's translation.
    public static string[] LookUp(string text,string from,string to,Func<string,CancellationToken,string> get,CancellationToken token) {
        if(String.IsNullOrWhiteSpace(text)) throw new ArgumentException("先输入或粘贴要翻译的文字。");
        if(text.Length>MaxLength) throw new ArgumentException("请分段翻译，每次最多 1000 个字符。");
        if(from=="auto") from=Guess(text);
        if(Array.IndexOf(codes,from)<1 || Array.IndexOf(codes,to)<1 || from==to)
            throw new ArgumentException("请选择两种不同的语言。");
        var segments=new List<string>();
        int count=0;
        foreach (string line in text.Replace("\r\n","\n").Replace('\r','\n').Split('\n')) {
            if(segments.Count>0) segments.Add("\r\n");
            if(line.Length==0) segments.Add("");
            for(int start=0;start<line.Length;) {
                int end=End(line,start);
                string part=line.Substring(start,end-start);
                segments.Add(part);
                if(!String.IsNullOrWhiteSpace(part) && ++count>10)
                    throw new ArgumentException("文字分段较多，请每次翻译 10 小段以内。");
                start=end;
            }
        }
        var options=new List<string>();
        var output=new StringBuilder();
        var json=new JavaScriptSerializer {MaxJsonLength=524288,RecursionLimit=20};
        foreach (string part in segments) {
            token.ThrowIfCancellationRequested();
            string query=part.Trim();
            if(query.Length==0) { output.Append(part);continue; }
            int offset=part.Length-part.TrimStart().Length;
            string url="https://api.mymemory.translated.net/get?q="+Uri.EscapeDataString(query)
                      +"&langpair="+Uri.EscapeDataString(from+"|"+to)+"&mt=1";
            string raw=get(url,token);
            token.ThrowIfCancellationRequested();
            Reply reply;
            try { reply=json.Deserialize<Reply>(raw); }
            catch(Exception) { throw new InvalidDataException(); }
            if(reply!=null && (reply.quotaFinished || reply.responseStatus==429))
                throw new InvalidOperationException("今天的翻译额度已用完，请稍后再试。");
            if(reply==null || reply.responseStatus!=200 || reply.responseData==null ||
               String.IsNullOrWhiteSpace(reply.responseData.translatedText))
                throw new InvalidDataException();
            string value=WebUtility.HtmlDecode(reply.responseData.translatedText).Trim();
            if(value.Length==0) throw new InvalidDataException();
            if(segments.Count==1 && reply.matches!=null && query.Length<=160) {
                foreach(var match in reply.matches) {
                    if(match==null || String.IsNullOrWhiteSpace(match.translation) ||
                       !String.Equals(Phrase(match.segment),Phrase(query),StringComparison.OrdinalIgnoreCase)) continue;
                    string alternative=WebUtility.HtmlDecode(match.translation).Trim();
                    if(alternative.Length==0 || alternative.Length>500 ||
                       String.Equals(Phrase(alternative),Phrase(value),StringComparison.OrdinalIgnoreCase)) continue;
                    bool exists=false;
                    foreach(string item in options)if(String.Equals(Phrase(item),Phrase(alternative),StringComparison.OrdinalIgnoreCase))exists=true;
                    if(!exists)options.Add(part.Substring(0,offset)+alternative+part.Substring(offset+query.Length));
                    if(options.Count==3)break;
                }
            }
            // Some languages omit the space between two sentences. Supply one
            // for a Latin result when a Chinese paragraph needed segmentation.
            if(offset==0 && output.Length>0 && "。！？!?.;；".IndexOf(output[output.Length-1])>=0 &&
               to!="zh-CN" && to!="ja" && Char.IsLetterOrDigit(value[0])) output.Append(' ');
            output.Append(part,0,offset).Append(value).Append(part,offset+query.Length,part.Length-offset-query.Length);
        }
        options.Insert(0,output.ToString());
        return options.ToArray();
    }
    sealed class Reply {
        public bool quotaFinished { get;set; }
        public int responseStatus { get;set; }
        public Result responseData { get;set; }
        public Match[] matches { get;set; }
    }
    sealed class Match { public string segment { get;set; } public string translation { get;set; } }
    sealed class Result { public string translatedText { get;set; } }

    static string Read(string url,CancellationToken token) {
        if((int)ServicePointManager.SecurityProtocol!=0 &&
           (ServicePointManager.SecurityProtocol & SecurityProtocolType.Tls12)==0)
            ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
        var request=(HttpWebRequest)WebRequest.Create(url);
        request.UserAgent="XiaoheiCompanion/3.12";
        request.Timeout=12000;
        request.ReadWriteTimeout=12000;
        request.AllowAutoRedirect=false;
        request.CachePolicy=new RequestCachePolicy(RequestCacheLevel.NoCacheNoStore);
        request.Accept="application/json";
        using(token.Register(request.Abort)) {
            try {
                using(var response=(HttpWebResponse)request.GetResponse())
                using(var reader=new StreamReader(response.GetResponseStream(),Encoding.UTF8)) {
                    if(response.StatusCode!=HttpStatusCode.OK)throw new InvalidDataException();
                    char[] buffer=new char[4096]; int length;
                    var result=new StringBuilder();
                    while((length=reader.Read(buffer,0,buffer.Length))>0) {
                        token.ThrowIfCancellationRequested();
                        if(result.Length+length>524288) throw new InvalidDataException();
                        result.Append(buffer,0,length);
                    }
                    return result.ToString();
                }
            } catch(WebException e) {
                using(var error=e.Response as HttpWebResponse) {
                    token.ThrowIfCancellationRequested();
                    if(error!=null && (int)error.StatusCode==429)
                        throw new InvalidOperationException("翻译请求过于频繁或额度已用完，请稍后再试。");
                    throw;
                }
            }
        }
    }
    public static Task<string[]> RunAsync(string text,string from,string to,CancellationToken token) {
        return Task.Run(()=>LookUp(text,from,to,Read,token),token);
    }
}
}
