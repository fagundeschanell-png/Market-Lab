$ErrorActionPreference='Stop'
$src=[IO.File]::ReadAllText((Join-Path $PSScriptRoot '..\OrderForm.cs'))
$src=$src.Replace('new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false}','new Offline()').Replace('if(MessageBox.Show(parentWindow??this,title,','if(SkipConfirm()&&MessageBox.Show(parentWindow??this,title,').Replace('if(write){','if(false){').Replace('class OrderForm:','partial class OrderForm:')
if($src.Contains('new HttpClientHandler') -or !$src.Contains('new HttpClient(new Offline())')){throw 'Offline guard failed'}
$src+=@'
partial class OrderForm{
 static bool SkipConfirm(){return false;}
 class Offline:HttpMessageHandler{
 protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage q,System.Threading.CancellationToken ct){
 string u=q.RequestUri.Host;
 if(u=="openapi.okx.com"){
 if(!expectedOKX||q.Headers.Contains("X-MBX-APIKEY")||q.Headers.Contains("X-BAPI-API-KEY"))throw new Exception();
 bool spec=q.RequestUri.AbsolutePath.EndsWith("public/instruments");
 string body=q.Content==null?"":q.Content.ReadAsStringAsync().GetAwaiter().GetResult();
 string data;
 if(spec){
 if(q.Headers.Contains("OK-ACCESS-KEY")||q.Headers.Contains("OK-ACCESS-PASSPHRASE"))throw new Exception();
 data=swap?"{\"instId\":\"BTC-USDT-SWAP\",\"instType\":\"SWAP\",\"state\":\"live\",\"ctVal\":\"0.01\",\"ctValCcy\":\"BTC\",\"ctMult\":\"1\",\"ctType\":\"linear\",\"settleCcy\":\"USDT\"":"{\"instId\":\"BTC-USDT\",\"instType\":\"SPOT\",\"state\":\"live\",\"baseCcy\":\"BTC\",\"quoteCcy\":\"USDT\"";
 data+=",\"minSz\":\"0.01\",\"lotSz\":\"0.01\",\"tickSz\":\"0.1\"}";
 }else{
 string ts=System.Linq.Enumerable.First(q.Headers.GetValues("OK-ACCESS-TIMESTAMP"));
 var bytes=Encoding.UTF8.GetBytes(ts+q.Method.Method+q.RequestUri.PathAndQuery+body);
 using(var mac=new HMACSHA256(Encoding.UTF8.GetBytes("dummysecret"))){
 if(System.Linq.Enumerable.First(q.Headers.GetValues("OK-ACCESS-SIGN"))!=Convert.ToBase64String(mac.ComputeHash(bytes)))throw new Exception();}
 if(System.Linq.Enumerable.First(q.Headers.GetValues("OK-ACCESS-PASSPHRASE"))!="test-pass"||System.Linq.Enumerable.First(q.Headers.GetValues("OK-ACCESS-KEY"))!="dummykey")throw new Exception();
 if(q.Method==HttpMethod.Post){
 if(!body.Contains(swap?"\"instId\":\"BTC-USDT-SWAP\"":"\"instId\":\"BTC-USDT\""))throw new Exception();
 if(q.RequestUri.AbsolutePath.EndsWith("/order")){
 if(!body.Contains(swap?"\"sz\":\"100\"":"\"sz\":\"1\""))throw new Exception();
 if(!swap&&body.Contains("market")&&!body.Contains("base_ccy"))throw new Exception();
 }else if(!body.Contains("\"ordId\":\"123\""))throw new Exception();
 }
 data=q.RequestUri.AbsolutePath.EndsWith("balance")?"{\"details\":[]}":"{\"sCode\":\"0\",\"ordId\":\"123\"}";
 if(reject)data="{\"sCode\":\"51000\"}";else calls++;
 }
 return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.OK){Content=new StringContent("{\"code\":\"0\",\"data\":["+data+"]}")});
 }
 if(expectedOKX||q.Headers.Contains("OK-ACCESS-KEY"))throw new Exception();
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
 static int calls;static bool expectedOKX,swap,reject;
 [STAThread]static int Main(){
 foreach(string lang in new[]{"ru","en-US","es-ES","pt-BR"})using(var picker=new OrderForm(new[]{"","F:BTCUSDT",lang})){picker.Opacity=0;picker.ShowInTaskbar=false;picker.Show();Application.DoEvents();
 if(picker.Code!=""||picker.Text.Contains("Binance"))return 10;Console.WriteLine(picker.Text);
 for(int ix=0;ix<6;ix++){
 picker.exchange.SelectedIndex=ix/2;picker.market.SelectedIndex=ix%2;
 if(!picker.ok.Enabled||picker.Code!="SFYLOW".Substring(ix,1)||picker.pass.Enabled!=(ix>=4)||!picker.Text.Contains(picker.exchange.Text)||!picker.Text.Contains(picker.market.Text))return 12;
 picker.key.Text="test-only";picker.secret.Text="test-only";picker.pass.Text="test-only";picker.market.SelectedIndex=-1;
 if(picker.ok.Enabled||picker.key.Text!=""||picker.secret.Text!=""||picker.pass.Text!=""||picker.key.CanUndo||picker.pass.CanUndo||picker.secret.CanUndo)return 13;
 }
 picker.Close();}
 foreach(string v in new[]{"S","Y","F","L","O","W"}){
 using(var f=new OrderForm(new[]{"trade",v+":BTCUSDT","Buy","1","limit","100"})){
 if(f.Code!=""||f.key.Enabled)return 6;
 int idx="SFYLOW".IndexOf(v);
 expectedOKX=idx>=4;swap=idx==5;
 f.exchange.SelectedIndex=(idx/2+1)%3;f.market.SelectedIndex=idx%2;
 f.key.Text="oldkey";f.pass.Text="oldpass";f.secret.Text="oldsecret";
 f.exchange.SelectedIndex=idx/2;
 if(f.Code!=v||f.key.Text!=""||f.secret.Text!=""||f.pass.Text!=""||f.pass.Enabled!=expectedOKX)return 7;
 if(expectedOKX)f.pass.Text="test-pass";
 f.key.Text="dummykey";f.secret.Text="dummysecret";
 foreach(string action in new[]{"balance","orders","limit","market","cancel","positions"}){
 if(action=="positions"&&!f.future)continue;
 var cmd=expectedOKX?new[]{"api",action,swap?"F:BTCUSDT":"S:BTCUSDT","Buy","1","100","123",v+":"+(swap?"F":"S")+":BTCUSDT"}:new[]{"api",action,v+":BTCUSDT","Buy","1","100","123"};
 var task=f.connected? (Task)f.Dispatch(cmd,null):f.Run("balance");while(!task.IsCompleted){Application.DoEvents();System.Threading.Thread.Sleep(10);}task.GetAwaiter().GetResult();
 if(!f.connected||f.result.Text.Contains("неизвестен"))return 3;
 }int prev=calls;
 if(expectedOKX){
 string k=swap?"F:BTCUSDT":"S:BTCUSDT";
 foreach(string amount in new[]{"0.000001","1"}){
 reject=amount=="1";
 var cmd=new[]{"api","limit",k,"Sell",amount,"100","",v+":"+k};
 var task=f.Dispatch(cmd,null);while(!task.IsCompleted){Application.DoEvents();System.Threading.Thread.Sleep(5);}
 var answer=task.GetAwaiter().GetResult();
 if(!answer.Contains(reject?"51000":"step")||calls!=prev)return 9;
 reject=false;
 }}
 f.Dispatch(new[]{"api","orders",v=="Y"?"S:BTCUSDT":"Y:BTCUSDT","Buy","","",""},null).GetAwaiter().GetResult();if(prev!=calls)return 8;f.Forget();if(f.connected||!f.IsDisposed)return 5;}}
 Console.WriteLine("Offline requests: "+calls);return calls==33?0:4;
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