using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;
using System.Diagnostics;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Web;
using System.Threading;

internal class UserError : Exception { public UserError(string s) : base(s) {} }
internal class Job {
    public string id, owner, url, format, title, stage, error, details, file, name;
    public volatile bool canceled, finished;
    public volatile int progress;
    public int resolution, rate;
    public long size;
    public DateTime created = DateTime.UtcNow;
    public string Dir {get{return Path.Combine(Engine.Cache,id);}}
    public bool Tik {get{return url.Contains("tiktok.com/");}}
    public object View() {
        bool done=finished;
        return new {id,title,format,stage,details,progress,error,finished=done,ready=done && !canceled && error==null && file!=null,size,name,platform=Tik?"TikTok":"YouTube"};
    }
    public void Check(){if(canceled||Engine.Stopping)throw new UserError("Canceled");}
    public void Step(string s,int p=-1){stage=s; progress=p; Check();}
}

internal static class Engine {
#if QA
    internal static readonly string Root=AppDomain.CurrentDomain.BaseDirectory;
#else
    internal static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Clipdock");
#endif
    internal static readonly string Bin=Path.Combine(Root,"tools"), Cache=Path.Combine(Root,"sessions");
    internal static volatile bool Stopping;
    static readonly object toolGate=new object();
    static bool verified;
    static readonly List<Job> jobs=new List<Job>();
    static readonly SemaphoreSlim slots=new SemaphoreSlim(2);
    public static string Token(){
        var b=new byte[20];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(b);
        return BitConverter.ToString(b).Replace("-","").ToLowerInvariant();
    }
    internal static void Init(){
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        Directory.CreateDirectory(Bin);Directory.CreateDirectory(Cache);
        foreach(var d in Directory.GetDirectories(Cache))if(Regex.IsMatch(Path.GetFileName(d),"^[0-9a-f]{40}$"))Remove(d);
    }
    internal static void Remove(string path){try{if(Directory.Exists(path))Directory.Delete(path,true);}catch{}}
    internal static void Cleanup(){
        lock(jobs){
            foreach(var j in jobs.Where(j=>j.finished && DateTime.UtcNow.Subtract(j.created).TotalHours>=4).ToList()){
                jobs.Remove(j);Remove(j.Dir);
            }
        }
    }
    internal static object List(string owner){
        lock(jobs)return jobs.Where(j=>j.owner==owner).Select(j=>j.View()).ToArray();
    }
    internal static Job Find(string id,string owner){
        lock(jobs)return jobs.FirstOrDefault(j=>j.id==id && (owner==null||j.owner==owner));
    }
    internal static void Cancel(string owner,string id){
        lock(jobs){
            var j=Find(id,owner);if(j==null)return;
            if(!j.finished){j.canceled=true;return;}
            jobs.Remove(j);Remove(j.Dir);
        }
    }
    internal static string Canonical(string input){
        const string msg="Paste a YouTube video, Short or TikTok video link.";
        if(input==null||input.Length>2048)throw new UserError(msg);
        string s=Regex.Match(input.Trim(),@"(?i)https?://[^\s<>""']+").Value;
        if(s=="")s="https://"+input.Trim();
        Uri u;
        if(!Uri.TryCreate(s,UriKind.Absolute,out u)||u.UserInfo!=""||!u.IsDefaultPort)throw new UserError(msg);
        string h=u.Host.ToLowerInvariant(), p=u.AbsolutePath.TrimEnd('/');
        string v="";
        if(h=="youtu.be"||h=="www.youtu.be")v=p.TrimStart('/');
        if(new[]{"youtube.com","www.youtube.com","m.youtube.com","music.youtube.com","www.youtube-nocookie.com"}.Contains(h)){
            if(p=="/watch")v=HttpUtility.ParseQueryString(u.Query)["v"]??"";
            else v=Regex.Match(p,@"^/(?:shorts|embed|live|v)/([\w-]+)$").Groups[1].Value;
        }
        if(Regex.IsMatch(v,@"^[A-Za-z0-9_-]{11}$"))return "https://www.youtube.com/watch?v="+v;
        if(new[]{"tiktok.com","www.tiktok.com","m.tiktok.com","vm.tiktok.com","vt.tiktok.com"}.Contains(h)){
            if(Regex.IsMatch(p,@"^/@[a-zA-Z0-9._-]{1,60}/video/[0-9]{10,24}$"))return "https://www.tiktok.com"+p;
            if(Regex.IsMatch(p,@"^/t/[a-zA-Z0-9_-]{4,40}$"))return "https://www.tiktok.com"+p+"/";
            if((h=="vm.tiktok.com"||h=="vt.tiktok.com")&&Regex.IsMatch(p,@"^/[a-zA-Z0-9_-]{4,40}$"))return "https://"+h+p+"/";
        }
        throw new UserError(msg);
    }
    internal static object Enqueue(string owner,string url,string format,string res,string rate){
        int n,b;
        if(!new[]{"mp4","m4a","mp3"}.Contains(format)||!int.TryParse(res,out n)||!new[]{360,480,720,1080,1440,2160}.Contains(n)||!int.TryParse(rate,out b)||!new[]{96,128,192,256,320}.Contains(b))throw new UserError("Choose a supported quality.");
        var job=new Job{id=Token(),owner=owner,format=format,url=Canonical(url),resolution=n,rate=b,stage="Queued",progress=-1};
        job.title=job.Tik?"TikTok video":"YouTube video";
        job.details=(format=="mp4"?"Up to "+n+"p  ·  ":"")+b+" kbps";
        lock(jobs){
            if(jobs.Count(j=>!j.finished)>=5 || jobs.Count(j=>!j.finished&&j.owner==owner)>=3)throw new UserError("The queue is full. Wait for a download to finish.");
            if(jobs.Count>=30 || jobs.Sum(j=>j.size)>6000000000L)throw new UserError("Remove some recent files to make room.");
            jobs.Insert(0,job);
        }
        ThreadPool.QueueUserWorkItem(x=>ProcessJob(job));
        return new{id=job.id};
    }
    static string Hash(string path){
        using(var sha=SHA256.Create())using(var stream=File.OpenRead(path))return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
    }
    static void GetTool(Job j,string label,string remote,string checksum,params string[] files){
        bool zip=remote.EndsWith(".zip");
        bool valid=true;
        for(int i=0;i<files.Length;i+=2){
            string dest=Path.Combine(Bin,files[i]);if(!File.Exists(dest)||Hash(dest)!=files[i+1])valid=false;
        }
        if(valid)return;
        string tmp=Path.Combine(j.Dir,"setup.part");
        string step="First setup · "+label;
        j.Step(step);
        var req=(HttpWebRequest)WebRequest.Create("https://github.com/"+remote);
        req.UserAgent="Clipdock/1.0";req.Timeout=60000;req.ReadWriteTimeout=60000;
        using(var response=req.GetResponse())using(var input=response.GetResponseStream())using(var output=File.Create(tmp)){
            byte[] buf=new byte[131072];int count;
            while((count=input.Read(buf,0,buf.Length))>0){
                output.Write(buf,0,count);j.Check();
                if(output.Position>240000000)throw new UserError("Unexpected setup file size.");
                if(response.ContentLength>0)j.progress=(int)(output.Position*100/response.ContentLength);
            }
        }
        j.Step("Verifying "+label);
        if(Hash(tmp)!=checksum)throw new UserError("Setup verification failed. Check your network and try again.");
        using(var archive=zip?ZipFile.OpenRead(tmp):null){
            for(int i=0;i<files.Length;i+=2){
                string target=Path.Combine(Bin,files[i]), stage=Path.Combine(j.Dir,files[i]);
                if(zip)archive.Entries.First(e=>e.Name==files[i]).ExtractToFile(stage);
                else File.Move(tmp,stage);
                if(Hash(stage)!=files[i+1])throw new UserError("The tool failed verification.");
                if(File.Exists(target))File.Delete(target);
                File.Move(stage,target);
            }
        }
        if(zip)File.Delete(tmp);
    }
    static void Setup(Job j){
        j.Step("Checking media tools");
        lock(toolGate){
            j.Check();if(verified)return;
            const string yt="4ecf269cf8d492df9a1e5c8b52658a2b531bb18cb7739045229707fa3d8c76b6";
            GetTool(j,"yt-dlp","yt-dlp/yt-dlp/releases/download/2026.12.12/yt-dlp.exe",yt,"yt-dlp.exe",yt);
            GetTool(j,"Deno","denoland/deno/releases/download/v2.9.9/deno-x86_64-pc-windows-msvc.zip","efdeb5d780faba02b4af2dddaaae6b360c188f97f0e43774df56e0240b7aeade","deno.exe","0c4af03c7512cd49fb3133539a75d4df13359ea4dc60fbf0029c8303ec061b88");
            GetTool(j,"FFmpeg","GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-essentials_build.zip","b9bbbb3acece000cbeec994f856649354e52c773807841e78908374b24d658fd","ffmpeg.exe","ed8f66cb877087a96f5bbb40a2944f0e764f2ad8870d5cb647360d912e62bc07","ffprobe.exe","df0199f606faa88e9ad192732a7c3987acfb647663534c297772e17730611a08");
            verified=true;
        }
    }
    static string Q(string arg){return "\""+arg.Replace("\"","\\\"")+"\"";}
    static void Run(Job j,string program,string args,Action<string> receive){
        j.Check();
        var psi=new ProcessStartInfo(Path.Combine(Bin,program+".exe"),args){
            UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=j.Dir,RedirectStandardOutput=true,RedirectStandardError=true,
            StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8
        };
        psi.EnvironmentVariables["DENO_NO_UPDATE_CHECK"]="1";
        psi.EnvironmentVariables["PATH"]=Bin+";"+Environment.SystemDirectory+";"+Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        string last="";
        using(var proc=new Process{StartInfo=psi}){
            proc.OutputDataReceived+=(s,e)=>{if(e.Data!=null)try{receive(e.Data);}catch{}};
            proc.ErrorDataReceived+=(s,e)=>{if(e.Data!=null)last=e.Data;};
            proc.Start();proc.BeginOutputReadLine();proc.BeginErrorReadLine();
            var timer=Stopwatch.StartNew();
            while(!proc.WaitForExit(300)){
                if(j.canceled||Stopping||timer.Elapsed.TotalMinutes>90){
                    try{var kill=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"taskkill.exe"),"/PID "+proc.Id+" /T /F"){UseShellExecute=false,CreateNoWindow=true});kill.WaitForExit(4000);kill.Dispose();}catch{try{proc.Kill();}catch{}}
                    j.Check();throw new UserError("Processing timed out. Try a shorter video.");
                }
            }
            proc.WaitForExit();j.Check();
            if(proc.ExitCode!=0){
#if QA
                File.AppendAllText(Path.Combine(Root,"test.log"),program+" "+last+"\r\n");
#endif
                if(program!="yt-dlp")throw new UserError("Conversion failed. Try another quality or check free disk space.");
                if(Regex.IsMatch(last,"sign in|login|bot|private|age.restricted|unavailable|not available",RegexOptions.IgnoreCase))throw new UserError("This video is unavailable or needs sign-in. Try a different public link.");
                if(last.Contains("Requested format"))throw new UserError("No compatible stream was found without a watermark label.");
                if(last.Contains("live"))throw new UserError("Try again after the live stream ends.");
                if(last.Contains("403")||last.Contains("429"))throw new UserError("The platform refused the download. Try again later.");
                throw new UserError("Couldn’t download this video. Check the link and connection, or try a different video.");
            }
        }
    }
    static void ProcessJob(Job j){
        bool entered=false;
        try{
            while(!(entered=slots.Wait(300)))j.Check();
            j.Check();Directory.CreateDirectory(j.Dir);
            Setup(j);
            bool video=j.format=="mp4";
            string selection=j.Tik?"b[format_id!^=download][format_note!*=?watermarked]":(video?"bv*+ba/b":"ba/b");
            j.Step("Reading link");
            Run(j,"yt-dlp","--ignore-config --no-plugin-dirs --no-playlist --no-cache-dir --no-colors --no-warnings --no-simulate --encoding utf-8 --newline --progress --progress-delta 0.4 --no-mtime --retries 2 --fragment-retries 2 --socket-timeout 20 --max-filesize 2G --match-filters \"!is_live\" --js-runtimes "+Q("deno:"+Path.Combine(Bin,"deno.exe"))+" --ffmpeg-location "+Q(Bin)+" --merge-output-format mkv --print \"before_dl:title=%(title)j\" --progress-template \"download:dl=%(progress._percent_str)s\" -f "+Q(selection)+" -S "+Q("res:"+j.resolution+",vcodec:h264,acodec:m4a")+" -o \"source.%(ext)s\" -- "+Q(j.url),line=>{
                if(line.StartsWith("title=")){
                    string title=new JavaScriptSerializer().Deserialize<string>(line.Substring(6));
                    if(!String.IsNullOrWhiteSpace(title))j.title=Regex.Replace(title,@"\s+"," ").Trim();
                    j.stage="Downloading";
                }
                var m=Regex.Match(line,@"^dl=\s*(\d+)");
                if(m.Success){j.stage="Downloading";j.progress=Math.Min(100,int.Parse(m.Groups[1].Value));}
            });
            var src=Directory.GetFiles(j.Dir,"source.*").FirstOrDefault(f=>Regex.IsMatch(f,@"\\source\.(mp4|webm|mkv|ogg|opus|m4a|mov|mp3|ts|aac)$",RegexOptions.IgnoreCase));
            if(src==null)throw new UserError("No complete file found. Try a shorter, non-live video under 2 GB.");
            j.Step("Checking tracks");
            var meta=new Dictionary<string,string>();
            Run(j,"ffprobe","-v error -select_streams v:0 -show_entries stream=codec_name,width,height:format=duration -of default=noprint_wrappers=1 "+Q(src),l=>{
                var p=l.Split('=');if(p.Length==2)meta[p[0]]=p[1];
            });
            double duration=0;
            if(meta.ContainsKey("duration"))double.TryParse(meta["duration"],System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out duration);
            string args="-nostdin -loglevel error -progress pipe:1 -i "+Q(src)+" -map_metadata -1 -map_chapters -1 ";
            if(video){
                if(!meta.ContainsKey("width"))throw new UserError("This link has no usable video track.");
                int w=int.Parse(meta["width"]),h=int.Parse(meta["height"]),r=Math.Min(w,h);
                args+="-map 0:v:0 -map 0:a:0? ";
                if(meta["codec_name"]=="h264"&&r<=j.resolution)args+="-c:v copy ";
                else{
                    args+="-c:v libx264 -preset veryfast -crf 19 -pix_fmt yuv420p -threads 4 ";
                    if(r>j.resolution)args+="-vf scale="+(w<h?j.resolution+":-2":"-2:"+j.resolution)+" ";
                }
                j.details=Math.Min(r,j.resolution)+"p  ·  "+j.rate+" kbps";
            } else {args+="-vn -map 0:a:0 ";j.details=j.rate+" kbps";}
            args+=(j.format=="mp3"?"-c:a libmp3lame ":"-c:a aac -movflags +faststart ")+"-ac 2 -b:a "+j.rate+"k ";
            string dest=Path.Combine(j.Dir,"output."+j.format);
            j.Step(video?"Preparing MP4":"Converting audio");
            Run(j,"ffmpeg",args+Q(dest),l=>{
                long us;
                if(l.StartsWith("out_time_us=")&&long.TryParse(l.Substring(12),out us)&&duration>0)j.progress=(int)Math.Max(0,Math.Min(99,us/10000.0/duration));
            });
            j.Check();j.size=new FileInfo(dest).Length;
            if(j.size<128)throw new UserError("The file is empty. Try a different link.");
            string name=Regex.Replace(j.title,@"[\\/:*?""<>|\p{Cc}\p{Cf}]"," ").Trim(' ','.');
            if(name.Length>85)name=name.Substring(0,85).TrimEnd();
            if(name.Length>0&&char.IsHighSurrogate(name[name.Length-1]))name=name.Substring(0,name.Length-1);
            if(name.Length==0)name="Clipdock";
            j.name=name+"."+j.format;j.file=dest;j.stage="Ready";j.progress=100;
        }catch(UserError e){j.error=e.Message;}
        catch(WebException){j.error="Couldn’t fetch the media tools from GitHub. Check your connection and try again.";}
        catch(IOException){j.error="Couldn’t write a file. Check free disk space and try again.";}
        catch(Exception ex){
#if QA
            File.AppendAllText(Path.Combine(Root,"test.log"),ex.ToString()+"\r\n");
#endif
            j.error="Couldn’t prepare this file. Restart Clipdock and retry.";
        }finally{
            if(j.error!=null)Remove(j.Dir);
            else try{foreach(string f in Directory.GetFiles(j.Dir))if(f!=j.file)File.Delete(f);}catch{}
            j.finished=true;
            if(entered)slots.Release();
        }
    }
}
