$ErrorActionPreference='Stop'
$src=[IO.File]::ReadAllText((Join-Path $PSScriptRoot '..\OrderForm.cs'))
$src=$src.Replace('new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}','new Offline()').Replace('if(write){','if(false){').Replace('class OrderForm:','partial class OrderForm:')
if($src.Contains('new HttpClientHandler') -or !$src.Contains('new HttpClient(new Offline())')){throw 'Offline guard failed'}
$src+=@'
partial class OrderForm{
 class Offline:HttpMessageHandler{
 protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage q,System.Threading.CancellationToken ct){
 string u=q.RequestUri.Host;
 bool by=u=="api.bybit.com";
 if(!by&&u!="api.binance.com"&&u!="fapi.binance.com")throw new Exception();
 string p=q.RequestUri.Query.TrimStart('?');
 if(by){
 if(q.Content!=null)p=q.Content.ReadAsStringAsync().GetAwaiter().GetResult();
 string t=System.Linq.Enumerable.First(q.Headers.GetValues("X-BAPI-TIMESTAMP"));
 if(Sign("dummysecret",t+"dummykey5000"+p)!=System.Linq.Enumerable.First(q.Headers.GetValues("X-BAPI-SIGN")))throw new Exception();
 }else{
 int i=p.IndexOf("&signature=");
 if(Sign("dummysecret",p.Substring(0,i))!=p.Substring(i+11))throw new Exception();
 }
 if(q.Method==HttpMethod.Post&&!p.Contains("BTCUSDT"))throw new Exception();
 calls++;
 return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=new StringContent(u=="fapi.binance.com"&&q.RequestUri.AbsolutePath.EndsWith("balance")?"[]":"{\"retCode\":0,\"result\":{\"orderId\":123},\"balances\":[],\"orderId\":123}")});
 }}
 static int calls;
 [STAThread]static int Main(){
 foreach(string v in new[]{"S","Y","F","L"}){
 using(var f=new OrderForm(new[]{"trade",v+":BTCUSDT","Buy","1","limit","100"})){
 f.key.Text="dummykey";f.secret.Text="dummysecret";
 foreach(string action in new[]{"balance","orders","limit","market","cancel","positions"}){
 if(action=="positions"&&!f.future)continue;
 var task=f.connected? (Task)f.Dispatch(new[]{"api",action,v+":BTCUSDT","Buy","1","100","123"},null):f.Run("balance");while(!task.IsCompleted){Application.DoEvents();System.Threading.Thread.Sleep(10);}task.GetAwaiter().GetResult();
 if(!f.connected||f.result.Text.Contains("неизвестен"))return 3;
 }f.Forget();if(f.connected||!f.IsDisposed)return 5;}}
 Console.WriteLine("Offline requests: "+calls);return calls==22?0:4;
 }}
'@
$base=Join-Path $env:TEMP ([guid]::NewGuid().ToString())
try{
[IO.File]::WriteAllText("$base.cs",$src,[Text.Encoding]::UTF8)
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:exe /nowarn:0162 /reference:System.Net.Http.dll,System.Windows.Forms.dll,System.Drawing.dll,System.Web.Extensions.dll "/out:$base.exe" "$base.cs"
if($LASTEXITCODE){throw 'compile failed'}
& "$base.exe"
if($LASTEXITCODE){throw 'mock failed'}
}finally{foreach($x in "$base.cs","$base.exe"){if(Test-Path -LiteralPath $x){Remove-Item -LiteralPath $x}}}