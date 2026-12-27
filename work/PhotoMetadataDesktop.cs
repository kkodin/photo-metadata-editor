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
    async System.Threading.Tasks.Task Initialize(){
        string ui=Path.Combine(Program.Profile,"ui");Directory.CreateDirectory(ui);File.WriteAllText(Path.Combine(ui,"index.html"),Program.Text("editor.html"),new UTF8Encoding(false));
        var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Program.Profile,"WebViewData"),null);
        await web.EnsureCoreWebView2Async(env);
        var core=web.CoreWebView2;
        core.SetVirtualHostNameToFolderMapping("photo-editor.local",ui,CoreWebView2HostResourceAccessKind.DenyCors);
        core.Settings.IsStatusBarEnabled=false;core.Settings.AreDevToolsEnabled=Program.TestRoot!=null;core.Settings.AreDefaultContextMenusEnabled=false;core.Settings.IsZoomControlEnabled=false;
        core.NavigationStarting+=(s,e)=>{if(!e.Uri.StartsWith(Origin,StringComparison.OrdinalIgnoreCase)&&e.Uri!="about:blank")e.Cancel=true;};
        core.NewWindowRequested+=(s,e)=>{e.Handled=true;};
        core.WebMessageReceived+=HandleMessage;
        if(Program.TestRoot!=null){
            watchdog=new Timer{Interval=45000};watchdog.Tick+=(s,e)=>Fail("Self-test timeout");watchdog.Start();
            core.NavigationCompleted+=async(s,e)=>{if(!e.IsSuccess){Fail("Navigation failed: "+e.WebErrorStatus);return;}try{await web.ExecuteScriptAsync(Program.Text("selftest.js"));}catch(Exception error){Fail(error.ToString());}};
        }
        core.Navigate(Origin+"index.html");
    }
    string GetString(Dictionary<string,object> m,string key){object value;return m.TryGetValue(key,out value)?Convert.ToString(value,CultureInfo.InvariantCulture):"";}
    void Reply(string id,object data){web.CoreWebView2.PostWebMessageAsJson(json.Serialize(data));}
    object DateRows(){return dates.Select(d=>d.Row()).ToArray();}
    async void HandleMessage(object sender,CoreWebView2WebMessageReceivedEventArgs e){
        if(!e.Source.StartsWith(Origin,StringComparison.OrdinalIgnoreCase))return;
        string id="";
        try{
            var m=json.Deserialize<Dictionary<string,object>>(e.WebMessageAsJson);id=GetString(m,"id");string action=GetString(m,"action");
            if(action=="about"){
                using(var dialog=new Form{Text="このアプリについて",Size=new Size(760,600),StartPosition=FormStartPosition.CenterParent}){
                    var text=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,Font=new Font("Yu Gothic UI",10),Text="写真メタデータ編集 1.0\r\n\r\n写真はこのPCで処理します。画像加工検知や写真の真正性を保証するアプリではありません。\r\n\r\nMicrosoft WebView2 SDK 1.0.1901.177\r\n\r\n"+Program.Text("LICENSE.txt").Replace("\n","\r\n")+"\r\n\r\n"+Program.Text("NOTICE.txt").Replace("\n","\r\n")};dialog.Controls.Add(text);dialog.ShowDialog(this);
                }Reply(id,new{id,ok=true});
            }else if(action=="save"){
                string name=Path.GetFileName(GetString(m,"name"));if(!name.EndsWith(".jpg",StringComparison.OrdinalIgnoreCase)&&!name.EndsWith(".jpeg",StringComparison.OrdinalIgnoreCase))name="photo_metadata.jpg";
                string path;
                if(Program.TestRoot!=null)path=Path.Combine(Program.TestRoot,"saved.jpg");
                else using(var dialog=new SaveFileDialog{Title="修正版JPEGを保存",FileName=name,Filter="JPEG画像 (*.jpg)|*.jpg",DefaultExt="jpg",AddExtension=true,OverwritePrompt=true}){if(dialog.ShowDialog(this)!=DialogResult.OK){Reply(id,new{id,ok=true,cancelled=true});return;}path=dialog.FileName;}
                byte[] bytes=Convert.FromBase64String(GetString(m,"data"));if(bytes.Length<4||bytes[0]!=255||bytes[1]!=216)throw new InvalidDataException("JPEGデータが不正です。");
                string temporary=Path.Combine(Path.GetDirectoryName(path),".photo-metadata-"+Guid.NewGuid().ToString("N")+".tmp");
                try{File.WriteAllBytes(temporary,bytes);if(File.Exists(path))File.Replace(temporary,path,null);else File.Move(temporary,path);}finally{if(File.Exists(temporary))File.Delete(temporary);}
                string message="保存しました："+path;object sync;bool shouldSync=m.TryGetValue("syncDate",out sync)&&Convert.ToBoolean(sync);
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
            }else if(action=="batchConvertHeic"){
                string[] files;
                using(var od=new OpenFileDialog{Title="JPEGに変換するiOS写真（HEIC/HEIF）を選択",Filter="iOS写真・画像 (*.heic;*.heif;*.png;*.webp;*.jpg;*.jpeg)|*.heic;*.heif;*.png;*.webp;*.jpg;*.jpeg",Multiselect=true}){
                    if(od.ShowDialog(this)!=DialogResult.OK){Reply(id,new{id,ok=true,cancelled=true});return;}
                    files=od.FileNames;
                }
                string outDir;
                using(var fd=new FolderBrowserDialog{Description="変換したJPEGの保存先フォルダーを選択してください",SelectedPath=Path.GetDirectoryName(files[0])}){
                    if(fd.ShowDialog(this)!=DialogResult.OK){Reply(id,new{id,ok=true,cancelled=true});return;}
                    outDir=fd.SelectedPath;
                }
                var rows=new List<object>();int ok=0,failed=0;
                foreach(string f in files){
                    string outName=Path.GetFileNameWithoutExtension(f)+".jpg";
                    string outPath=Path.Combine(outDir,outName);
                    int seq=1;while(File.Exists(outPath)){outPath=Path.Combine(outDir,Path.GetFileNameWithoutExtension(f)+"_"+(seq++)+".jpg");}
                    try{
                        byte[] jpg=await ConvertToJpegAsync(File.ReadAllBytes(f));
                        File.WriteAllBytes(outPath,jpg);
                        try{ApplyTimestamp(outPath);}catch{}
                        rows.Add(new{name=Path.GetFileName(f),output=Path.GetFileName(outPath),status="変換済み"});ok++;
                    }catch(Exception ex){
                        rows.Add(new{name=Path.GetFileName(f),output="",status="失敗："+ex.Message});failed++;
                    }
                }
                Reply(id,new{id,ok=true,rows=rows.ToArray(),message="変換完了："+ok+" 件 ／ 失敗："+failed+" 件（保存先："+outDir+"）"});
            }else if(action=="selftestFixture"&&Program.TestRoot!=null){Reply(id,new{id,ok=true,data=Convert.ToBase64String(File.ReadAllBytes(Path.Combine(Program.TestRoot,"source.jpg"))),expectHistory=File.Exists(Path.Combine(Program.TestRoot,"history.marker"))});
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
                encoder.SetPixelData(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Ignore,decoder.OrientedPixelWidth,decoder.OrientedPixelHeight,decoder.DpiX,decoder.DpiY,pixels.DetachPixelData());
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
                return result;
            }
        });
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
