using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Reflection;
using System.Globalization;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Windows.Foundation;

static class Program {
    public static string Profile, TestRoot;
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode)] static extern bool SetDllDirectory(string path);
    [STAThread] static void Main(string[] args) {
        try {
            for(int i=0;i<args.Length;i++) {
                if(args[i]=="--profile" && i+1<args.Length) Profile=Path.GetFullPath(args[++i]);
                else if(args[i]=="--self-test" && i+1<args.Length) TestRoot=Path.GetFullPath(args[++i]);
            }
            if(Profile==null) Profile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PhotoMetadataEditor");
            Directory.CreateDirectory(Profile);
            AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{
                string name=new AssemblyName(e.Name).Name+".dll";
                if(name!="Microsoft.Web.WebView2.Core.dll" && name!="Microsoft.Web.WebView2.WinForms.dll")return null;
                return Assembly.Load(Resource(name));
            };
            string native=Path.Combine(Profile,"runtime","1.0.1901.177","x64"); Directory.CreateDirectory(native);
            string loader=Path.Combine(native,"WebView2Loader.dll");
            byte[] loaderBytes=Resource("WebView2Loader.dll");
            if(!File.Exists(loader) || !File.ReadAllBytes(loader).SequenceEqual(loaderBytes)) File.WriteAllBytes(loader,loaderBytes);
            SetDllDirectory(native);
            Run();
        } catch(Exception e) {
            if(TestRoot!=null) {Directory.CreateDirectory(TestRoot);File.WriteAllText(Path.Combine(TestRoot,"result.txt"),"FAIL "+e.ToString(),Encoding.UTF8);Environment.ExitCode=1;}
            else MessageBox.Show("起動できませんでした。\r\n"+e.Message,"写真メタデータ編集",MessageBoxButtons.OK,MessageBoxIcon.Error);
        }
    }
    [MethodImpl(MethodImplOptions.NoInlining)] static void Run(){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new EditorForm());}
    public static byte[] Resource(string name){using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)){if(s==null)throw new FileNotFoundException("必要な内蔵ファイルがありません："+name);using(var m=new MemoryStream()){s.CopyTo(m);return m.ToArray();}}}
    public static string Text(string name){return Encoding.UTF8.GetString(Resource(name)).TrimStart('\uFEFF');}
}

sealed class DateInfo {
    public string Path, Name, Current, Target, Status; public bool CanApply; public DateTime TargetTime;
    public object Row(){return new {path=Path,name=Name,current=Current,target=Target,status=Status,canApply=CanApply};}
}

sealed class EditorForm:Form {
    WebView2 web; JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=200*1024*1024};
    List<DateInfo> dates=new List<DateInfo>(); bool allowClose,checkingClose; Timer watchdog;
    const string Origin="https://photo-editor.local/";
    public EditorForm(){
        Text="写真メタデータ編集";Size=new Size(1440,1000);MinimumSize=new Size(920,680);StartPosition=FormStartPosition.CenterScreen;
        try{var appIcon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);if(appIcon!=null)Icon=appIcon;}catch{}
        if(Program.TestRoot!=null){ShowInTaskbar=false;Opacity=0;}
        web=new WebView2{Dock=DockStyle.Fill,DefaultBackgroundColor=Color.FromArgb(245,247,243)};Controls.Add(web);
        Shown+=async(s,e)=>{try{await Initialize();}catch(Exception error){Fail(error.ToString());}};
        FormClosing+=async(s,e)=>{
            if(allowClose||Program.TestRoot!=null)return;e.Cancel=true;if(checkingClose)return;checkingClose=true;
            try{string answer=web.CoreWebView2==null?"false":await web.ExecuteScriptAsync("Boolean(window.hasUnsavedChanges&&window.hasUnsavedChanges())");
                if(answer=="true"&&MessageBox.Show(this,"未保存の変更があります。保存せずに終了しますか？","写真メタデータ編集",MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
                allowClose=true;Close();
            }catch{allowClose=true;Close();}finally{checkingClose=false;}
        };
    }
    static void EnsureExtractedFile(string path,byte[] content){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        if(File.Exists(path)){
            var fi=new FileInfo(path);
            if(fi.Length==content.Length && File.ReadAllBytes(path).SequenceEqual(content)) return;
        }
        File.WriteAllBytes(path,content);
    }
    async System.Threading.Tasks.Task Initialize(){
        string ui=Path.Combine(Program.Profile,"ui");Directory.CreateDirectory(ui);
        File.WriteAllText(Path.Combine(ui,"index.html"),Program.Text("editor.html"),new UTF8Encoding(false));
        EnsureExtractedFile(Path.Combine(ui,"vendor","libheif","libheif-bundle.js"),Program.Resource("libheif-bundle.js"));
        var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Program.Profile,"WebViewData"),null);
        await web.EnsureCoreWebView2Async(env);
        var core=web.CoreWebView2;
        core.SetVirtualHostNameToFolderMapping("photo-editor.local",ui,CoreWebView2HostResourceAccessKind.DenyCors);
        core.Settings.IsStatusBarEnabled=false;core.Settings.AreDevToolsEnabled=Program.TestRoot!=null;core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.IsZoomControlEnabled=false;
        core.NavigationStarting+=(s,e)=>{if(!e.Uri.StartsWith(Origin,StringComparison.OrdinalIgnoreCase)&&e.Uri!="about:blank")e.Cancel=true;};
        core.NewWindowRequested+=(s,e)=>{e.Handled=true;};
        core.WebMessageReceived+=HandleMessage;
        if(Program.TestRoot!=null){
            watchdog=new Timer{Interval=60000};watchdog.Tick+=(s,e)=>Fail("Self-test timeout");watchdog.Start();
            core.NavigationCompleted+=async(s,e)=>{if(!e.IsSuccess){Fail("Navigation failed: "+e.WebErrorStatus);return;}try{await web.ExecuteScriptAsync(Program.Text("selftest.js"));}catch(Exception error){Fail(error.ToString());}};
        }
        core.Navigate(Origin+"index.html");
    }
    string GetString(Dictionary<string,object> m,string key){object value;return m.TryGetValue(key,out value)?Convert.ToString(value,CultureInfo.InvariantCulture):"";}
    bool GetBool(Dictionary<string,object> m,string key){object value;return m.TryGetValue(key,out value)&&Convert.ToBoolean(value);}
    void Reply(string id,object data){web.CoreWebView2.PostWebMessageAsJson(json.Serialize(data));}
    object DateRows(){return dates.Select(d=>d.Row()).ToArray();}
    static string NextUniqueJpegPath(string outDir,string sourceName){
        string stem=Path.GetFileNameWithoutExtension(sourceName);
        if(string.IsNullOrEmpty(stem))stem="photo";
        string outPath=Path.Combine(outDir,stem+".jpg");
        int seq=1;
        while(File.Exists(outPath)) outPath=Path.Combine(outDir,stem+"_"+(seq++)+".jpg");
        return outPath;
    }
    static bool IsCodecMissingError(Exception ex){
        if(ex==null)return false;
        int hr=ex.HResult;
        if(hr==unchecked((int)0xC00D5212) || hr==unchecked((int)0x88982F50) || hr==unchecked((int)0x88982F8B)) return true;
        string msg=ex.Message??"";
        if(msg.IndexOf("0xC00D5212",StringComparison.OrdinalIgnoreCase)>=0 || msg.IndexOf("0x88982F50",StringComparison.OrdinalIgnoreCase)>=0) return true;
        return ex.InnerException!=null && IsCodecMissingError(ex.InnerException);
    }
    async void HandleMessage(object sender,CoreWebView2WebMessageReceivedEventArgs e){
        if(!e.Source.StartsWith(Origin,StringComparison.OrdinalIgnoreCase))return;
        string id="";
        try{
            var m=json.Deserialize<Dictionary<string,object>>(e.WebMessageAsJson);id=GetString(m,"id");string action=GetString(m,"action");
            if(action=="about"){
                using(var dialog=new Form{Text="このアプリについて",Size=new Size(760,620),StartPosition=FormStartPosition.CenterParent}){
                    string body="写真メタデータ編集 1.1\r\n\r\n写真はこのPCで処理します。画像加工検知や写真の真正性を保証するアプリではありません。\r\n\r\n"
                        +"Microsoft WebView2 SDK 1.0.1901.177\r\n\r\n"
                        +Program.Text("LICENSE.txt").Replace("\r\n","\n").Replace("\n","\r\n")+"\r\n\r\n"
                        +Program.Text("NOTICE.txt").Replace("\r\n","\n").Replace("\n","\r\n")+"\r\n\r\n"
                        +"========================================\r\n\r\n"
                        +Program.Text("libheif-NOTICE.txt").Replace("\r\n","\n").Replace("\n","\r\n")+"\r\n\r\n"
                        +Program.Text("libheif-LICENSE.txt").Replace("\r\n","\n").Replace("\n","\r\n");
                    var text=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,Font=new Font("Yu Gothic UI",10),Text=body};dialog.Controls.Add(text);dialog.ShowDialog(this);
                }Reply(id,new{id,ok=true});
            }else if(action=="save"){
                string name=Path.GetFileName(GetString(m,"name"));if(!name.EndsWith(".jpg",StringComparison.OrdinalIgnoreCase)&&!name.EndsWith(".jpeg",StringComparison.OrdinalIgnoreCase))name="photo_metadata.jpg";
                string path;
                if(Program.TestRoot!=null)path=Path.Combine(Program.TestRoot,"saved.jpg");
                else using(var dialog=new SaveFileDialog{Title="修正版JPEGを保存",FileName=name,Filter="JPEG画像 (*.jpg)|*.jpg",DefaultExt="jpg",AddExtension=true,OverwritePrompt=true}){if(dialog.ShowDialog(this)!=DialogResult.OK){Reply(id,new{id,ok=true,cancelled=true});return;}path=dialog.FileName;}
                byte[] bytes=Convert.FromBase64String(GetString(m,"data"));if(bytes.Length<4||bytes[0]!=255||bytes[1]!=216)throw new InvalidDataException("JPEGデータが不正です。");
                string temporary=Path.Combine(Path.GetDirectoryName(path),".photo-metadata-"+Guid.NewGuid().ToString("N")+".tmp");
                try{File.WriteAllBytes(temporary,bytes);if(File.Exists(path))File.Replace(temporary,path,null);else File.Move(temporary,path);}finally{if(File.Exists(temporary))File.Delete(temporary);}
                string message="保存しました："+path;bool shouldSync=GetBool(m,"syncDate");
                if(shouldSync){try{ApplyTimestamp(path);message+="\r\nファイル更新日時をEXIF撮影日時に合わせました。";}catch(Exception error){message+="\r\n更新日時は変更できませんでした："+error.Message;}}
                Reply(id,new{id,ok=true,message,path});
            }else if(action=="pickDates"){
                string[] paths;
                if(Program.TestRoot!=null)paths=new[]{Path.Combine(Program.TestRoot,"date-only.jpg")};
                else using(var dialog=new OpenFileDialog{Title="更新日時を変更する写真を選択",Filter="JPEG画像 (*.jpg;*.jpeg)|*.jpg;*.jpeg",Multiselect=true}){if(dialog.ShowDialog(this)!=DialogResult.OK){Reply(id,new{id,ok=true,cancelled=true});return;}paths=dialog.FileNames;}
                foreach(string path in paths){if(dates.Any(d=>String.Equals(d.Path,path,StringComparison.OrdinalIgnoreCase)))continue;DateInfo info;try{info=ReadTimestamp(path);info.Status="未変更";}catch(Exception error){info=new DateInfo{Path=path,Name=Path.GetFileName(path),Status=error.Message,CanApply=false};}dates.Add(info);}
                Reply(id,new{id,ok=true,rows=DateRows()});
            }else if(action=="clearDates"){dates.Clear();Reply(id,new{id,ok=true});
            }else if(action=="applyDates"){
                int ok=0,failed=0;foreach(var info in dates){if(!info.CanApply)continue;try{var updated=ApplyTimestamp(info.Path);info.Current=updated.Current;info.Target=updated.Target;info.Status="変更済み";ok++;}catch(Exception error){info.Status="失敗："+error.Message;failed++;}}
                Reply(id,new{id,ok=true,rows=DateRows(),message="完了："+ok+" 件 ／ 失敗："+failed+" 件"});
            }else if(action=="convertImage"){
                byte[] src=Convert.FromBase64String(GetString(m,"data"));
                byte[] jpg=await ConvertToJpegAsync(src);
                Reply(id,new{id,ok=true,data=Convert.ToBase64String(jpg)});
            }else if(action=="pickBatchHeic"){
                string[] files; string outDir;
                if(Program.TestRoot!=null && File.Exists(Path.Combine(Program.TestRoot,"sample.heic"))){
                    files=new[]{Path.Combine(Program.TestRoot,"sample.heic")};
                    outDir=Path.Combine(Program.TestRoot,"batch-out");
                    Directory.CreateDirectory(outDir);
                }else{
                    using(var od=new OpenFileDialog{Title="JPEGに変換するiOS写真（HEIC/HEIF）を選択",Filter="iOS写真・画像 (*.heic;*.heif;*.png;*.webp;*.jpg;*.jpeg)|*.heic;*.heif;*.png;*.webp;*.jpg;*.jpeg",Multiselect=true}){
                        if(od.ShowDialog(this)!=DialogResult.OK){Reply(id,new{id,ok=true,cancelled=true});return;}
                        files=od.FileNames;
                    }
                    using(var fd=new FolderBrowserDialog{Description="変換したJPEGの保存先フォルダーを選択してください",SelectedPath=Path.GetDirectoryName(files[0])}){
                        if(fd.ShowDialog(this)!=DialogResult.OK){Reply(id,new{id,ok=true,cancelled=true});return;}
                        outDir=fd.SelectedPath;
                    }
                }
                Reply(id,new{id,ok=true,files=files.Select(f=>new{path=f,name=Path.GetFileName(f)}).ToArray(),outDir});
            }else if(action=="batchConvertOne"){
                string srcPath=GetString(m,"path");
                string outDir=GetString(m,"outDir");
                bool skipWinrt=GetBool(m,"skipWinrt");
                byte[] raw=File.ReadAllBytes(srcPath);
                if(!skipWinrt){
                    try{
                        byte[] jpg=await ConvertToJpegAsync(raw);
                        string outPath=NextUniqueJpegPath(outDir,Path.GetFileName(srcPath));
                        File.WriteAllBytes(outPath,jpg);
                        bool synced=false;
                        try{ApplyTimestamp(outPath);synced=true;}catch{}
                        Reply(id,new{id,ok=true,done=true,output=Path.GetFileName(outPath),path=outPath,timestampSynced=synced});
                        return;
                    }catch(Exception ex){
                        Reply(id,new{id,ok=true,done=false,codecMissing=IsCodecMissingError(ex),winrtError=ex.Message,data=Convert.ToBase64String(raw)});
                        return;
                    }
                }
                Reply(id,new{id,ok=true,done=false,codecMissing=true,data=Convert.ToBase64String(raw)});
            }else if(action=="batchSaveConverted"){
                string outDir=GetString(m,"outDir");
                string sourceName=GetString(m,"sourceName");
                byte[] jpg=Convert.FromBase64String(GetString(m,"data"));
                if(jpg.Length<4||jpg[0]!=255||jpg[1]!=216)throw new InvalidDataException("変換後のJPEGデータが不正です。");
                Directory.CreateDirectory(outDir);
                string outPath=NextUniqueJpegPath(outDir,sourceName);
                File.WriteAllBytes(outPath,jpg);
                bool synced=false;
                try{ApplyTimestamp(outPath);synced=true;}catch{}
                Reply(id,new{id,ok=true,output=Path.GetFileName(outPath),path=outPath,timestampSynced=synced});
            }else if(action=="selftestFixture"&&Program.TestRoot!=null){
                string heicPath=Path.Combine(Program.TestRoot,"sample.heic");
                string heicB64=File.Exists(heicPath)?Convert.ToBase64String(File.ReadAllBytes(heicPath)):"";
                Reply(id,new{id,ok=true,data=Convert.ToBase64String(File.ReadAllBytes(Path.Combine(Program.TestRoot,"source.jpg"))),heicData=heicB64,expectHistory=File.Exists(Path.Combine(Program.TestRoot,"history.marker"))});
            }else if(action=="selftestScreenshot"&&Program.TestRoot!=null){using(var stream=File.Create(Path.Combine(Program.TestRoot,"screenshot.png"))){await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png,stream);}Reply(id,new{id,ok=true});
            }else if(action=="selftestDone"&&Program.TestRoot!=null){
                string testResult=GetString(m,"message");File.WriteAllText(Path.Combine(Program.TestRoot,"result.txt"),testResult,Encoding.UTF8);if(testResult.StartsWith("PASS"))File.WriteAllText(Path.Combine(Program.TestRoot,"history.marker"),"saved");watchdog.Stop();allowClose=true;BeginInvoke(new Action(Close));
            }else throw new InvalidOperationException("対応していない操作です。");
        }catch(Exception error){Reply(id,new{id,ok=false,message=error.Message});}
    }
    static T AwaitOp<T>(IAsyncOperation<T> op){
        using(var ev=new System.Threading.ManualResetEventSlim(false)){
            op.Completed=(o,s)=>ev.Set();
            ev.Wait();
            return op.GetResults();
        }
    }
    static void AwaitAction(IAsyncAction act){
        using(var ev=new System.Threading.ManualResetEventSlim(false)){
            act.Completed=(o,s)=>ev.Set();
            ev.Wait();
            act.GetResults();
        }
    }
    public static System.Threading.Tasks.Task<byte[]> ConvertToJpegAsync(byte[] input){
        return System.Threading.Tasks.Task.Run(()=>{
            using(var inStream=new InMemoryRandomAccessStream())
            using(var outStream=new InMemoryRandomAccessStream()){
                using(var writer=new DataWriter(inStream)){
                    writer.WriteBytes(input);
                    AwaitOp(writer.StoreAsync());
                    writer.DetachStream();
                }
                inStream.Seek(0);
                var decoder=AwaitOp(BitmapDecoder.CreateAsync(inStream));
                var pixels=AwaitOp(decoder.GetPixelDataAsync(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Ignore,new BitmapTransform(),ExifOrientationMode.RespectExifOrientation,ColorManagementMode.DoNotColorManage));
                var props=new BitmapPropertySet();
                props.Add("ImageQuality",new BitmapTypedValue(0.92f,PropertyType.Single));
                var encoder=AwaitOp(BitmapEncoder.CreateAsync(BitmapEncoder.JpegEncoderId,outStream,props));
                uint w=decoder.OrientedPixelWidth, h=decoder.OrientedPixelHeight;
                encoder.SetPixelData(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Ignore,w,h,decoder.DpiX,decoder.DpiY,pixels.DetachPixelData());
                try{
                    var keys=new[]{"System.Photo.DateTaken","System.Photo.CameraManufacturer","System.Photo.CameraModel","System.GPS.Latitude","System.GPS.Longitude","System.GPS.Altitude"};
                    var readProps=AwaitOp(decoder.BitmapProperties.GetPropertiesAsync(keys));
                    foreach(var kv in readProps){
                        try{
                            var single=new BitmapPropertySet();single.Add(kv.Key,kv.Value);
                            AwaitAction(encoder.BitmapProperties.SetPropertiesAsync(single));
                        }catch{}
                    }
                }catch{}
                AwaitAction(encoder.FlushAsync());
                outStream.Seek(0);
                byte[] result=new byte[outStream.Size];
                using(var reader=new DataReader(outStream)){
                    AwaitOp(reader.LoadAsync((uint)result.Length));
                    reader.ReadBytes(result);
                    reader.DetachStream();
                }
                byte[] heifTiff=TryExtractHeifExifTiff(input);
                if(heifTiff!=null) result=TryInjectExifTiffIntoJpeg(result,heifTiff,(int)w,(int)h);
                return result;
            }
        });
    }
    static uint ReadU16BE(byte[] b,int p){return (uint)((b[p]<<8)|b[p+1]);}
    static uint ReadU32BE(byte[] b,int p){return ((uint)b[p]<<24)|((uint)b[p+1]<<16)|((uint)b[p+2]<<8)|b[p+3];}
    static long ReadSizedBE(byte[] b,int p,int sz){long v=0;for(int i=0;i<sz;i++)v=(v<<8)|b[p+i];return v;}
    static string AsciiAt(byte[] b,int p,int n){return Encoding.ASCII.GetString(b,p,Math.Min(n,Math.Max(0,b.Length-p)));}
    static bool TryReadBox(byte[] b,long p,long limit,out string type,out long data,out long end){
        type="";data=0;end=0;
        if(p+8>limit)return false;
        long size=ReadU32BE(b,(int)p);type=AsciiAt(b,(int)p+4,4);long hdr=8;
        if(size==1){if(p+16>limit)return false;size=(long)((((ulong)ReadU32BE(b,(int)p+8))<<32)|ReadU32BE(b,(int)p+12));hdr=16;}
        else if(size==0)size=limit-p;
        if(size<hdr||p+size>limit)return false;
        data=p+hdr;end=p+size;return true;
    }
    static byte[] TryExtractHeifExifTiff(byte[] b){
        try{
            if(b==null||b.Length<12||AsciiAt(b,4,4)!="ftyp")return null;
            long metaData=-1,metaEnd=-1;
            for(long p=0;p+8<=b.Length;){
                string type;long data,end;
                if(!TryReadBox(b,p,b.Length,out type,out data,out end))break;
                if(type=="meta"){metaData=data;metaEnd=end;break;}
                p=end;
            }
            if(metaData<0)return null;
            long childStart=metaData+4;
            var exifIds=new HashSet<uint>();
            long idatStart=-1,ilocData=-1,ilocEnd=-1;
            for(long p=childStart;p+8<=metaEnd;){
                string type;long data,end;
                if(!TryReadBox(b,p,metaEnd,out type,out data,out end))break;
                if(type=="idat")idatStart=data;
                else if(type=="iloc"){ilocData=data;ilocEnd=end;}
                else if(type=="iinf"&&data+6<=end){
                    int ver=b[data];long q=ver==0?data+6:data+8;
                    while(q+8<=end){
                        string it;long idata,iend;
                        if(!TryReadBox(b,q,end,out it,out idata,out iend))break;
                        if(it=="infe"&&idata+8<=iend){
                            int iv=b[idata];
                            if(iv==2&&idata+12<=iend){uint id=ReadU16BE(b,(int)idata+4);if(AsciiAt(b,(int)idata+8,4)=="Exif")exifIds.Add(id);}
                            else if(iv>=3&&idata+14<=iend){uint id=ReadU32BE(b,(int)idata+4);if(AsciiAt(b,(int)idata+10,4)=="Exif")exifIds.Add(id);}
                            else if(iv<2&&idata+10<=iend){uint id=ReadU16BE(b,(int)idata+4);if(AsciiAt(b,(int)idata+8,4)=="Exif")exifIds.Add(id);}
                        }
                        q=iend;
                    }
                }
                p=end;
            }
            if(exifIds.Count==0||ilocData<0||ilocData+8>ilocEnd)return null;
            int v=b[ilocData];
            int oSz=b[ilocData+4]>>4,lSz=b[ilocData+4]&15,bSz=b[ilocData+5]>>4,iSz=(v==1||v==2)?(b[ilocData+5]&15):0;
            int pos=(int)ilocData+6;
            uint count=v<2?ReadU16BE(b,pos):ReadU32BE(b,pos);pos+=v<2?2:4;
            for(uint i=0;i<count&&pos<ilocEnd;i++){
                uint id=v<2?ReadU16BE(b,pos):ReadU32BE(b,pos);pos+=v<2?2:4;
                int cm=0;if(v==1||v==2){cm=(int)(ReadU16BE(b,pos)&15);pos+=2;}
                uint dref=ReadU16BE(b,pos);pos+=2;
                long baseOff=ReadSizedBE(b,pos,bSz);pos+=bSz;
                uint ec=ReadU16BE(b,pos);pos+=2;
                using(var ms=new MemoryStream()){
                    for(uint j=0;j<ec;j++){
                        if((v==1||v==2)&&iSz>0)pos+=iSz;
                        long eo=ReadSizedBE(b,pos,oSz);pos+=oSz;
                        long el=ReadSizedBE(b,pos,lSz);pos+=lSz;
                        if(exifIds.Contains(id)&&dref==0){
                            long abs=(cm==1&&idatStart>=0)?idatStart+baseOff+eo:(cm==0?baseOff+eo:-1);
                            if(abs>=0&&abs<b.Length){
                                long len=el==0?(b.Length-abs):el;
                                if(abs+len<=b.Length)ms.Write(b,(int)abs,(int)len);
                            }
                        }
                    }
                    if(ms.Length>=12){
                        byte[] raw=ms.ToArray();
                        long skip=ReadU32BE(raw,0);
                        long ts=4+skip;
                        if(ts+8<=raw.Length&&((raw[ts]==73&&raw[ts+1]==73&&raw[ts+2]==42&&raw[ts+3]==0)||(raw[ts]==77&&raw[ts+1]==77&&raw[ts+2]==0&&raw[ts+3]==42))){
                            byte[] tiff=new byte[raw.Length-ts];System.Buffer.BlockCopy(raw,(int)ts,tiff,0,tiff.Length);return tiff;
                        }
                    }
                }
            }
            return null;
        }catch{return null;}
    }
    static ushort ReadTiffU16(byte[] b,int p,bool le){return le?(ushort)(b[p]|(b[p+1]<<8)):(ushort)((b[p]<<8)|b[p+1]);}
    static uint ReadTiffU32(byte[] b,int p,bool le){return le?((uint)b[p]|((uint)b[p+1]<<8)|((uint)b[p+2]<<16)|((uint)b[p+3]<<24)):(((uint)b[p]<<24)|((uint)b[p+1]<<16)|((uint)b[p+2]<<8)|b[p+3]);}
    static void WriteTiffU16(byte[] b,int p,ushort v,bool le){if(le){b[p]=(byte)(v&255);b[p+1]=(byte)(v>>8);}else{b[p]=(byte)(v>>8);b[p+1]=(byte)(v&255);}}
    static void WriteTiffU32(byte[] b,int p,uint v,bool le){if(le){b[p]=(byte)(v&255);b[p+1]=(byte)((v>>8)&255);b[p+2]=(byte)((v>>16)&255);b[p+3]=(byte)(v>>24);}else{b[p]=(byte)(v>>24);b[p+1]=(byte)((v>>16)&255);b[p+2]=(byte)((v>>8)&255);b[p+3]=(byte)(v&255);}}
    static byte[] TryInjectExifTiffIntoJpeg(byte[] jpeg,byte[] tiffSrc,int width,int height){
        try{
            if(jpeg==null||jpeg.Length<4||jpeg[0]!=255||jpeg[1]!=216||tiffSrc==null||tiffSrc.Length<14||tiffSrc.Length+8>65535)return jpeg;
            byte[] tiff=(byte[])tiffSrc.Clone();
            bool le=tiff[0]==73&&tiff[1]==73,be=tiff[0]==77&&tiff[1]==77;
            if((!le&&!be)||ReadTiffU16(tiff,2,le)!=42)return jpeg;
            int ifd0=(int)ReadTiffU32(tiff,4,le);
            if(ifd0<8||ifd0+2>tiff.Length)return jpeg;
            int n=ReadTiffU16(tiff,ifd0,le),exifIfd=0;
            if(ifd0+2+n*12>tiff.Length)return jpeg;
            for(int i=0;i<n;i++){
                int k=ifd0+2+i*12;ushort tag=ReadTiffU16(tiff,k,le),type=ReadTiffU16(tiff,k+2,le);uint cnt=ReadTiffU32(tiff,k+4,le);
                if(tag==0x0112&&type==3&&cnt==1)WriteTiffU16(tiff,k+8,1,le);
                else if(tag==0x8769&&type==4&&cnt==1)exifIfd=(int)ReadTiffU32(tiff,k+8,le);
            }
            if(exifIfd>=8&&exifIfd+2<=tiff.Length&&width>0&&height>0){
                int en=ReadTiffU16(tiff,exifIfd,le);
                if(exifIfd+2+en*12<=tiff.Length){
                    for(int i=0;i<en;i++){
                        int k=exifIfd+2+i*12;ushort tag=ReadTiffU16(tiff,k,le),type=ReadTiffU16(tiff,k+2,le);uint cnt=ReadTiffU32(tiff,k+4,le);
                        if((tag==0xA002||tag==0xA003)&&cnt==1){
                            uint val=(uint)(tag==0xA002?width:height);
                            if(type==3&&val<=65535)WriteTiffU16(tiff,k+8,(ushort)val,le);
                            else if(type==4)WriteTiffU32(tiff,k+8,val,le);
                        }
                    }
                }
            }
            int segLen=tiff.Length+8;
            byte[] seg=new byte[segLen+2];
            seg[0]=255;seg[1]=225;seg[2]=(byte)(segLen>>8);seg[3]=(byte)(segLen&255);
            seg[4]=69;seg[5]=120;seg[6]=105;seg[7]=102;seg[8]=0;seg[9]=0;
            System.Buffer.BlockCopy(tiff,0,seg,10,tiff.Length);
            int p=2,oldStart=-1,oldEnd=-1,app0End=-1;
            while(p<jpeg.Length){
                int start=p;if(jpeg[p++]!=255)break;
                while(p<jpeg.Length&&jpeg[p]==255)p++;
                if(p>=jpeg.Length)break;
                byte marker=jpeg[p++];
                if(marker==217||marker==218)break;
                if(marker==1||(marker>=208&&marker<=215))continue;
                if(p+2>jpeg.Length)break;
                int len=(jpeg[p]<<8)|jpeg[p+1];
                if(len<2||p+len>jpeg.Length)break;
                if(marker==224&&app0End<0)app0End=p+len;
                if(marker==225&&len>=8&&jpeg[p+2]==69&&jpeg[p+3]==120&&jpeg[p+4]==105&&jpeg[p+5]==102&&jpeg[p+6]==0&&jpeg[p+7]==0&&oldStart<0){oldStart=start;oldEnd=p+len;}
                p+=len;
            }
            using(var ms=new MemoryStream()){
                if(oldStart>=0){ms.Write(jpeg,0,oldStart);ms.Write(seg,0,seg.Length);ms.Write(jpeg,oldEnd,jpeg.Length-oldEnd);}
                else{int ins=app0End>0?app0End:2;ms.Write(jpeg,0,ins);ms.Write(seg,0,seg.Length);ms.Write(jpeg,ins,jpeg.Length-ins);}
                return ms.ToArray();
            }
        }catch{return jpeg;}
    }
    public static DateInfo ReadTimestamp(string path){
        DateTime target;string date,offset="",subsec="";
        using(var image=Image.FromFile(path)){
            if(!image.PropertyIdList.Contains(0x9003))throw new InvalidDataException("EXIFの撮影日時がありません。");
            Func<int,string> read=tag=>Encoding.ASCII.GetString(image.GetPropertyItem(tag).Value).Trim('\0',' ');
            date=read(0x9003);target=DateTime.SpecifyKind(DateTime.ParseExact(date,"yyyy:MM:dd HH:mm:ss",CultureInfo.InvariantCulture),DateTimeKind.Local);
            if(image.PropertyIdList.Contains(0x9011))offset=read(0x9011);
            if(offset.Length>0)target=DateTimeOffset.ParseExact(date+offset,"yyyy:MM:dd HH:mm:sszzz",CultureInfo.InvariantCulture).LocalDateTime;
            if(image.PropertyIdList.Contains(0x9291))subsec=read(0x9291);
            if(subsec.Length>0&&subsec.All(Char.IsDigit)){string ticks=(subsec+"0000000").Substring(0,7);target=target.AddTicks(Int64.Parse(ticks,CultureInfo.InvariantCulture));}
        }
        return new DateInfo{Path=path,Name=Path.GetFileName(path),Current=File.GetLastWriteTime(path).ToString("yyyy/MM/dd HH:mm:ss.fff"),Target=target.ToString("yyyy/MM/dd HH:mm:ss.fff"),TargetTime=target,CanApply=true};
    }
    public static DateInfo ApplyTimestamp(string path){var info=ReadTimestamp(path);File.SetLastWriteTime(path,info.TargetTime);if(Math.Abs((File.GetLastWriteTime(path)-info.TargetTime).TotalSeconds)>1)throw new IOException("更新日時を確認できませんでした。");info.Current=File.GetLastWriteTime(path).ToString("yyyy/MM/dd HH:mm:ss.fff");return info;}
    void Fail(string message){if(Program.TestRoot!=null){Directory.CreateDirectory(Program.TestRoot);File.WriteAllText(Path.Combine(Program.TestRoot,"result.txt"),"FAIL "+message,Encoding.UTF8);Environment.ExitCode=1;allowClose=true;Close();}else MessageBox.Show(this,message,"写真メタデータ編集",MessageBoxButtons.OK,MessageBoxIcon.Error);}
}
