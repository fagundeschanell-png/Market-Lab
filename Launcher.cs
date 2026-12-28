using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;
using Microsoft.Web.WebView2.Core;
class Terminal:Form {
 WebView2 app=new WebView2();
 string url=new Uri(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"index.html")).AbsoluteUri;
 string profile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MarketLab","Terminal");
 bool check,tradeCheck,glassCheck,glassReady;
 CoreWebView2Frame live;
 public Terminal(bool test){
 check=test;if(test){ShowInTaskbar=false;Opacity=0;}Text="Market Lab";WindowState=test?FormWindowState.Normal:FormWindowState.Maximized;MinimumSize=new Size(860,540);
 Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
 Controls.Add(app);app.Dock=DockStyle.Fill;
 Shown+=async delegate{
 try{
 var env=await CoreWebView2Environment.CreateAsync(null,profile);
 await app.EnsureCoreWebView2Async(env);
 app.CoreWebView2.FrameCreated+=(s,e)=>{
 var f=e.Frame;
 if(check)live=f;
 f.WebMessageReceived+=(sender,args)=>{
 if(args.Source!=url+"?live15"||!args.WebMessageAsJson.StartsWith("\"")||args.WebMessageAsJson.Length>400)return;
 AccountCommand(f,args.TryGetWebMessageAsString());
 };
 f.Destroyed+=delegate{if(accountFrame==f)Disconnect();};
 };
 FormClosing+=(s,e)=>{if(pending)e.Cancel=true;else Disconnect();};
 app.CoreWebView2.NavigationStarting+=(s,e)=>{if(e.Uri!=url)e.Cancel=true;};
 app.CoreWebView2.NewWindowRequested+=(s,e)=>{if(!e.Uri.StartsWith(url+"?"))e.Handled=true;};
 app.CoreWebView2.WebMessageReceived+=(s,e)=>{
 if(e.Source!=url)return;
 string msg=e.WebMessageAsJson;
 if(msg.Length>250||!msg.StartsWith("\""))return;
 HandleCommand(e.TryGetWebMessageAsString());
 };
 if(check)app.NavigationCompleted+=async(s,e)=>{
 try{
 if(!e.IsSuccess)throw new Exception();
 await app.ExecuteScriptAsync("document.getElementById('live15').click()");
 await System.Threading.Tasks.Task.Delay(1700);
 if(live==null)throw new Exception();
 var r=await live.ExecuteScriptAsync("(()=>{document.querySelector('#add17').click();document.querySelector('#cgOpen').click();const edge=document.querySelector('#cancel17').getBoundingClientRect().left>document.querySelector('#cgOpen').getBoundingClientRect().right-1;document.querySelector('#cgPages button').click();window.chrome.webview.postMessage('api|connect|S:BTCUSDT');return !!(edge&&document.querySelector('#realAccount')&&window.chrome?.webview)})()");
 for(int i=0;i<30&&!glassReady;i++)await System.Threading.Tasks.Task.Delay(300);
 var probe=await live.ExecuteScriptAsync("!!(document.querySelector('#board17>.glassCell.focus31')&&!document.querySelector('#mtVenue,#testTicket')&&document.querySelector('#realAccount:disabled'))");
 bool valid=false;foreach(var w in panes.Values)valid=w.Visible&&w.Width>100&&w.Width<app.Width&&w.Height>80&&w.Parent==this;
 Environment.ExitCode=probe!="true"?11:!valid?12:r!="true"?7:!tradeCheck?8:!glassCheck?9:!glassReady?10:0;
 if(Environment.ExitCode==0){
 int old=0;foreach(var w in panes.Values)old=w.Left;
 await live.ExecuteScriptAsync("document.querySelector('.glassCell button').click()");
 await System.Threading.Tasks.Task.Delay(330);
 foreach(var w in panes.Values)if(w.Left>=old)Environment.ExitCode=13;
 await live.ExecuteScriptAsync("document.querySelector('.glassCell button:last-child').click()");
 await System.Threading.Tasks.Task.Delay(280);
 var closed=await live.ExecuteScriptAsync("!!(!document.querySelector('.glassCell')&&document.querySelector('#board17>div.focus31')&&document.querySelector('#realAccount:enabled'))");
 if(panes.Count>0||closed!="true")Environment.ExitCode=14;
 }
 }catch{Environment.ExitCode=6;}Close();
 };
 app.Source=new Uri(url);
 }catch(Exception ex){Environment.ExitCode=3;if(!check)MessageBox.Show(ex.Message);Close();}
 };
 }
 OrderForm account;
 CoreWebView2Frame accountFrame;
 bool pending;
 void Disconnect(){
 if(account!=null){account.Forget();account=null;}accountFrame=null;
 }
 async void AccountCommand(CoreWebView2Frame f,string msg){
 if(!msg.StartsWith("api|")||pending)return;
 string[] a=msg.Split('|');if(a.Length<2)return;
 if(accountFrame!=null&&accountFrame!=f)return;
 string text="";pending=true;
 try{
 if(a[1]=="disconnect"){Disconnect();text="Отключено. Заявки на бирже остаются активны.";}
 else if(a[1]=="connect"&&account==null&&(a.Length==3||a.Length==4)&&System.Text.RegularExpressions.Regex.IsMatch(a[2],@"\A[SFYL]:[A-Z0-9]{2,24}USDT\z")){
 var form=new OrderForm(new[]{"",a[2],a.Length==4?a[3]:"ru"});
 if(check){tradeCheck=form.Code==""&&form.Text.IndexOf("Binance")<0;form.Forget();}
 else if(form.ShowDialog(this)==DialogResult.OK){account=form;accountFrame=f;text="Подключено. Проверьте инструмент и объём перед отправкой.";}
 else form.Forget();
 }else if(account!=null&&a[1]!="state")text=await account.Dispatch(a,this);
 }catch{ text="Не удалось получить ответ. Проверьте заявки перед повтором."; }
 finally{pending=false;}
 try{f.PostWebMessageAsJson(new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new{type="account",code=account==null?"":account.Code,label=account==null?"":account.Label,text=text}));}catch{Disconnect();}
 }
 void HandleCommand(string msg){
 if(msg=="hide"||msg=="show"){
 foreach(var web in panes.Values)web.Visible=msg=="show"&&web.Width>0;
 return;
 }
 string[] v=msg.Split('|');int id;
 if(v.Length<3||v[0]!="cg"||!int.TryParse(v[2],out id))return;
 WebView2 w;
 if(v[1]=="lang"&&v.Length==4){
 WebView2 pane;
 if(panes.TryGetValue(id,out pane)){
 pane.Tag=Prefix(v[3]);if(pane.Source==null)return;
 string path=System.Text.RegularExpressions.Regex.Replace(pane.Source.AbsolutePath,"^/(ru|es|pt|en)(?=/|$)","");
 pane.Source=new Uri("https://www.coinglass.com"+Prefix(v[3])+path+pane.Source.Query+pane.Source.Fragment);}
 return;}
 if(v[1]=="new"&&v.Length==5){
 string[] pages={"/","/FundingRate","/LiquidationHeatMap/BTC","/liquidations"};
 if(Array.IndexOf(pages,v[3])>=0&&!panes.ContainsKey(id)&&panes.Count<16)Glass(id,Prefix(v[4])+v[3]);
 return;}
 if(!panes.TryGetValue(id,out w))return;
 if(v[1]=="drop"){panes.Remove(id);Controls.Remove(w);w.Dispose();return;}
 if(v[1]!="rect"||v.Length!=9)return;
 int[] a=new int[6];
 for(int j=0;j<6;j++)if(!int.TryParse(v[j+3],out a[j])||a[j]<0||a[j]>50000)return;
 if(a[4]<1||a[5]<1||a[2]>a[4]||a[3]>a[5])return;
 double sx=(double)app.Width/a[4],sy=(double)app.Height/a[5];
 Rectangle rect=Rectangle.FromLTRB((int)Math.Ceiling(a[0]*sx),(int)Math.Ceiling(a[1]*sy),(int)(a[2]*sx),(int)(a[3]*sy));
 if(rect.Width<10||rect.Height<10){w.Hide();w.Width=0;return;}
 w.Bounds=rect;w.Show();w.BringToFront();
 }
 readonly System.Collections.Generic.Dictionary<int,WebView2> panes=new System.Collections.Generic.Dictionary<int,WebView2>();
 static string Prefix(string lang){lang=lang.Split('-')[0];return lang=="ru"||lang=="es"||lang=="pt"?"/"+lang:"";}
 async void Glass(int id,string path){
 glassCheck=true;
 var web=new WebView2{Visible=false,Width=0};
 panes.Add(id,web);Controls.Add(web);
 try{
 var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(profile,"CoinGlass"));
 if(web.IsDisposed)return;
 await web.EnsureCoreWebView2Async(env);
 web.CoreWebView2.Profile.PreferredColorScheme=CoreWebView2PreferredColorScheme.Dark;
 await web.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync("if(window===top&&location.hostname==='www.coinglass.com'){localStorage.setItem('joy-mode','dark')}");
 if(web.IsDisposed)return;
 web.CoreWebView2.Settings.IsWebMessageEnabled=false;
 web.CoreWebView2.Settings.AreHostObjectsAllowed=false;
 web.CoreWebView2.Settings.IsPasswordAutosaveEnabled=false;
 web.CoreWebView2.NavigationStarting+=(s,e)=>{Uri u;if(!Uri.TryCreate(e.Uri,UriKind.Absolute,out u)||u.Scheme!="https"||!(u.Host=="coinglass.com"||u.Host.EndsWith(".coinglass.com")))e.Cancel=true;};
 web.CoreWebView2.NewWindowRequested+=(s,e)=>{e.Handled=true;if(e.IsUserInitiated)web.CoreWebView2.Navigate(e.Uri);};
 web.CoreWebView2.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
 web.NavigationCompleted+=async(s,e)=>{if(check&&e.IsSuccess){var n=await web.ExecuteScriptAsync("document.documentElement.dataset.joyColorScheme===\u0027dark\u0027 && document.documentElement.lang===\u0027"+(path.StartsWith("/ru")?"ru":path.StartsWith("/es")?"es":path.StartsWith("/pt")?"pt":"en")+"\u0027 ? document.body.innerText.length:0");int count;glassReady=int.TryParse(n,out count)&&count>150;}};
 if(web.Tag is string)path=(string)web.Tag+System.Text.RegularExpressions.Regex.Replace(path,"^/(ru|es|pt|en)(?=/|$)","");
 web.ZoomFactor=0.8;web.Source=new Uri("https://www.coinglass.com"+path);
 }catch(Exception ex){if(!web.IsDisposed&&!check)MessageBox.Show(ex.Message,"CoinGlass");}
 }
 [STAThread] static int Main(string[] args){
 Application.EnableVisualStyles();System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
 if(args.Length>0&&args[0]=="--check")return File.Exists("index.html")?0:2;
 Application.Run(new Terminal(args.Length>0&&args[0]=="--ui-check"));return Environment.ExitCode;
 }
}