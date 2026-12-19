using System;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Threading;
using System.Windows.Forms;
using System.Drawing;
using System.Diagnostics;

internal static class Server {
    static readonly object gate=new object();
    static readonly List<TcpListener> remotes=new List<TcpListener>();
    static readonly SemaphoreSlim capacity=new SemaphoreSlim(24);
    static string key;
    static TcpListener local;
    static int port=49726;
    static string Site {get{return "http://127.0.0.1:"+port+"/";}}
    static string PortPath {get{return Path.Combine(Engine.Root,"port.txt");}}
    static string SecretPath {get{return Path.Combine(Engine.Root,"pair.bin");}}
    static NotifyIcon tray;
    static System.Threading.Timer cleaner;
    static void Open(){
        string browser=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),@"Microsoft\Edge\Application\msedge.exe");
        try{
            if(File.Exists(browser))Process.Start(browser,"--app="+Site);
            else Process.Start(Site);
        }catch{Process.Start(Site);}
    }
    [STAThread] static void Main(){
        Application.EnableVisualStyles();
        using(var mutex=new Mutex(false,@"Local\ClipdockDesktop_710c7d")){
            try{
                if(!mutex.WaitOne(0)){
                    if(File.Exists(PortPath)&&int.TryParse(File.ReadAllText(PortPath),out port)&&port>1024&&port<65536)Open();
                    return;
                }
            }catch(AbandonedMutexException){}
            try{
                Engine.Init();
                try{local=Start(IPAddress.Loopback,port);}catch(SocketException){
                    local=Start(IPAddress.Loopback,0); port=((IPEndPoint)local.LocalEndpoint).Port;
                }
                File.WriteAllText(PortPath,port.ToString());
                cleaner=new System.Threading.Timer(_=>Engine.Cleanup(),null,60000,60000);
#if QA
                File.WriteAllText(Path.Combine(Engine.Root,"url.txt"),Site);
                while(!File.Exists(Path.Combine(Engine.Root,"qa-stop")))Thread.Sleep(250);
#else
                var menu=new ContextMenuStrip();
                menu.Items.Add("Open Clipdock",null,(s,e)=>Open());
                menu.Items.Add("Exit Clipdock",null,(s,e)=>Application.Exit());
                tray=new NotifyIcon{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath),Text="Clipdock",ContextMenuStrip=menu,Visible=true};
                tray.DoubleClick+=(s,e)=>Open();
                Open();Application.Run();
#endif
            }catch(Exception e){
#if QA
                File.WriteAllText(Path.Combine(Engine.Root,"launch-error.log"),e.ToString());
#else
                MessageBox.Show("Could not start Clipdock.\n"+e.Message,"Clipdock",MessageBoxButtons.OK,MessageBoxIcon.Error);
#endif
            }finally{
                Engine.Stopping=true;
                if(tray!=null){tray.Visible=false;tray.Dispose();}
                if(cleaner!=null)cleaner.Dispose();
                if(local!=null)local.Stop();
                StopShare(false);Thread.Sleep(750);
                foreach(var dir in Directory.GetDirectories(Engine.Cache))if(Regex.IsMatch(Path.GetFileName(dir),"^[a-f0-9]{40}$"))Engine.Remove(dir);
            }
        }
    }
    static bool Private(IPAddress ip){
#if QA
        if(IPAddress.IsLoopback(ip))return true;
#endif
        if(ip.AddressFamily!=AddressFamily.InterNetwork)return false;
        var b=ip.GetAddressBytes();
        return b[0]==10||(b[0]==172&&b[1]>=16&&b[1]<=31)||(b[0]==192&&b[1]==168);
    }
    static IPAddress[] Candidates(){
#if QA
        return new[]{IPAddress.Parse("127.0.0.2")};
#else
        return NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up && (n.NetworkInterfaceType==NetworkInterfaceType.Wireless80211||n.NetworkInterfaceType==NetworkInterfaceType.Ethernet)&&n.GetIPProperties().GatewayAddresses.Any(g=>g.Address.AddressFamily==AddressFamily.InterNetwork)).OrderByDescending(n=>n.NetworkInterfaceType==NetworkInterfaceType.Wireless80211).SelectMany(n=>n.GetIPProperties().UnicastAddresses.Select(a=>a.Address)).Where(Private).Distinct().ToArray();
#endif
    }
    static string[] ShareLinks(){
        lock(gate)return remotes.Select(l=>"http://"+l.LocalEndpoint+"/"+key+"/").ToArray();
    }
    static void EnableShare(){
        lock(gate){
            if(remotes.Count!=0)return;
            try{key=Encoding.ASCII.GetString(ProtectedData.Unprotect(File.ReadAllBytes(SecretPath),null,DataProtectionScope.CurrentUser));}catch{key=null;}
            if(key==null||!Regex.IsMatch(key,"^[0-9a-f]{40}$")){
                key=Engine.Token();
                File.WriteAllBytes(SecretPath,ProtectedData.Protect(Encoding.ASCII.GetBytes(key),null,DataProtectionScope.CurrentUser));
            }
            foreach(var ip in Candidates()){
                try{remotes.Add(Start(ip,port));}catch(SocketException){}
            }
            if(remotes.Count==0)throw new UserError("No available home network found. Connect this PC to your home Wi-Fi or Ethernet and try again.");
        }
    }
    static void StopShare(bool revoke){
        lock(gate){
            foreach(var l in remotes)l.Stop();remotes.Clear();key=null;
            if(revoke&&File.Exists(SecretPath))File.Delete(SecretPath);
        }
    }
    static TcpListener Start(IPAddress addr,int p){
        var listener=new TcpListener(addr,p);listener.ExclusiveAddressUse=true;listener.Start(24);
        string host=listener.LocalEndpoint.ToString();
        bool pc=addr.Equals(IPAddress.Loopback);
        new Thread(()=>{
            while(!Engine.Stopping)try{
                var connection=listener.AcceptTcpClient();
                if((!pc&&!Private(((IPEndPoint)connection.Client.RemoteEndPoint).Address))||!capacity.Wait(0)){connection.Close();continue;}
                ThreadPool.QueueUserWorkItem(x=>{
                    try{using(connection){connection.SendTimeout=30000;connection.ReceiveTimeout=10000;Serve(connection.GetStream(),pc,host);}}catch{}finally{capacity.Release();}
                });
            }catch{break;}
        }){IsBackground=true}.Start();
        return listener;
    }
    static void Header(Stream s,int code,string type,long length,string extra=""){
        string text=code==200?"OK":code==206?"Partial Content":code==416?"Range Not Satisfiable":code==400?"Bad Request":"Not Found";
        byte[] b=Encoding.ASCII.GetBytes("HTTP/1.1 "+code+" "+text+"\r\nConnection: close\r\nContent-Type: "+type+"\r\nContent-Length: "+length+"\r\nX-Content-Type-Options: nosniff\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nContent-Security-Policy: default-src 'self'; base-uri 'none'; frame-ancestors 'none'; object-src 'none'; form-action 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:\r\n"+extra+"\r\n");
        s.Write(b,0,b.Length);
    }
    static void Send(Stream s,int code,string type,string content){
        var data=Encoding.UTF8.GetBytes(content);Header(s,code,type,data.Length);s.Write(data,0,data.Length);
    }
    static void Missing(Stream s){Send(s,404,"text/plain","This link is unavailable. Reopen Clipdock and reconnect from your PC.");}
    static void FileResponse(Stream s,Job j,string range,bool head){
        if(j==null||!j.finished||j.error!=null||j.file==null||!File.Exists(j.file)){Missing(s);return;}
        using(var f=new FileStream(j.file,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)){
            long start=0,end=f.Length-1;
            var m=Regex.Match(range??"",@"^bytes=(\d+)-(\d*)$");
            if(m.Success){
                if(!long.TryParse(m.Groups[1].Value,out start))start=f.Length;
                long requested;if(long.TryParse(m.Groups[2].Value,out requested))end=Math.Min(end,requested);
                if(start>end){Header(s,416,"text/plain",0,"Content-Range: bytes */"+f.Length+"\r\n");return;}
            }
            string extra="Accept-Ranges: bytes\r\nContent-Disposition: attachment; filename=\"Clipdock."+j.format+"\"; filename*=UTF-8''"+Uri.EscapeDataString(j.name).Replace("'","%27")+"\r\n";
            if(m.Success)extra+="Content-Range: bytes "+start+"-"+end+"/"+f.Length+"\r\n";
            long left=end-start+1;
            Header(s,m.Success?206:200,j.format=="mp4"?"video/mp4":j.format=="mp3"?"audio/mpeg":"audio/mp4",left,extra);
            if(head)return;
            f.Position=start;byte[] buf=new byte[131072];int n;
            while(left>0&&(n=f.Read(buf,0,(int)Math.Min(left,buf.Length)))>0){s.Write(buf,0,n);left-=n;}
        }
    }
    static readonly Dictionary<string,string> Assets=new Dictionary<string,string>{
        {"index.html","text/html; charset=utf-8"},{"app.js","application/javascript"},{"qr.js","application/javascript"},{"style.css","text/css"},
        {"mark.svg","image/svg+xml"},{"art.svg","image/svg+xml"},{"icon.png","image/png"},{"inter.woff2","font/woff2"},{"manrope.woff2","font/woff2"},{"licenses.txt","text/plain; charset=utf-8"}
    };
    static void Serve(NetworkStream s,bool pc,string host){
        byte[] b=new byte[16384];int n=0,off=-1;
        while(n<b.Length){
            int count=s.Read(b,n,b.Length-n);if(count==0)return;
            int k=Math.Max(0,n-3);n+=count;
            for(;k+3<n;k++)if(b[k]==13&&b[k+1]==10&&b[k+2]==13&&b[k+3]==10){off=k+4;break;}
            if(off>0)break;
        }
        if(off<0)return;
        var lines=Encoding.ASCII.GetString(b,0,off-4).Split(new[]{"\r\n"},StringSplitOptions.None);
        string[] req=lines[0].Split(' ');
        if(req.Length!=3||!req[1].StartsWith("/"))return;
        var headers=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        foreach(var line in lines.Skip(1)){int pos=line.IndexOf(':');if(pos<=0)return;headers.Add(line.Substring(0,pos),line.Substring(pos+1).Trim());}
        string h,origin;
        if(!headers.TryGetValue("host",out h)||h!=host||(headers.TryGetValue("origin",out origin)&&origin!="http://"+host)){Missing(s);return;}
        string path=req[1].Split('?')[0].Substring(1);
        if(!pc){
            string active;lock(gate)active=key;
            if(active==null||!path.StartsWith(active+"/",StringComparison.Ordinal)){Missing(s);return;}
            path=path.Substring(active.Length+1);
        }
        if(req[0]=="GET"||req[0]=="HEAD"){
            if(path=="")path="index.html";
            string mime;
            if(Assets.TryGetValue(path,out mime)){
                using(var data=Assembly.GetExecutingAssembly().GetManifestResourceStream(path)){
                    Header(s,200,mime,data.Length);
                    if(req[0]=="GET")data.CopyTo(s);
                }return;
            }
            if(Regex.IsMatch(path,@"^file/[0-9a-f]{40}$")){
                string range;headers.TryGetValue("range",out range);
                FileResponse(s,Engine.Find(path.Substring(5),null),range,req[0]=="HEAD");return;
            }
        }
        string client,cl;int len;
        if(req[0]!="POST"||!headers.TryGetValue("X-Clipdock",out client)||!Regex.IsMatch(client,"^[a-f0-9]{32}$")||
            !headers.TryGetValue("Content-Length",out cl)||!int.TryParse(cl,out len)||len<2||len>8192||headers.ContainsKey("Transfer-Encoding")){Missing(s);return;}
        byte[] payload=new byte[len];int used=Math.Min(n-off,len);Buffer.BlockCopy(b,off,payload,0,used);
        while(used<len){int c=s.Read(payload,used,len-used);if(c==0)return;used+=c;}
        var json=new JavaScriptSerializer{RecursionLimit=4,MaxJsonLength=131072};
        var a=json.Deserialize<Dictionary<string,string>>(Encoding.UTF8.GetString(payload));
        string owner=(pc?"desktop":"mobile")+client;
        object response=new{ok=true};
        try{
            if(path=="state")response=new{pc,links=pc?ShareLinks():new string[0],items=Engine.List(owner),setup=File.Exists(Path.Combine(Engine.Bin,"ffprobe.exe"))};
            else if(path=="start")response=Engine.Enqueue(owner,a["url"],a["format"],a["res"],a["rate"]);
            else if(path=="remove")Engine.Cancel(owner,a["id"]);
            else if(pc&&path=="share"){EnableShare();response=new{links=ShareLinks()};}
            else if(pc&&path=="disconnect")StopShare(true);
            else{Missing(s);return;}
            Send(s,200,"application/json",json.Serialize(response));
        }catch(UserError e){Send(s,400,"application/json",json.Serialize(new{error=e.Message}));}
        catch{Send(s,400,"application/json","{\"error\":\"Could not complete the request. Check the settings and try again.\"}");}
    }
}
