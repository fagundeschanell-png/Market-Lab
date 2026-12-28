using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using System.Windows.Forms;
using System.Drawing;
using System.Net.Http;
using System.Globalization;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Collections.Generic;
using System.Text.RegularExpressions;
class OrderForm:Form{
 string symbol,qty,price,order,side;Form parentWindow;
 string venue,host,route,chartSource;
 bool by,future,okx;
 readonly TextBox pass=new TextBox();
 readonly ComboBox exchange=new ComboBox(),market=new ComboBox();
 readonly Button ok=new Button();
 readonly int language;
 string T(string ru,string en,string es,string pt){return new[]{ru,en,es,pt}[language];}
 public static string SourceName(string code){return (code=="S"||code=="F"?"Binance":"Bybit")+(code=="F"||code=="L"?" USDT Perpetual":" Spot");}
 void SelectRoute(){
 key.Clear();secret.Clear();pass.Clear();key.ClearUndo();secret.ClearUndo();pass.ClearUndo();result.Clear();connected=false;
 int e=exchange.SelectedIndex,m=market.SelectedIndex;
 bool ready=e>=0&&m>=0;
 okx=e==2;by=e==1;future=m==1;
 Code=ready?"SFYLOW".Substring(e*2+m,1):"";
 venue=ready?exchange.Text+" Global · "+market.Text:"";
 host=!ready?"":okx?"https://openapi.okx.com":by?"https://api.bybit.com":future?"https://fapi.binance.com":"https://api.binance.com";
 route=by?"/v5/order/":future?"/fapi/v1/":"/api/v3/";
 pass.Enabled=ready&&okx;key.Enabled=secret.Enabled=ok.Enabled=ready;
 Text="LIVE · "+(ready?venue:T("Выбор счёта","Select account","Elegir cuenta","Selecionar conta"));
 result.Text=ready?host:T("Выберите биржу и рынок","Select exchange and market","Elige bolsa y mercado","Escolha corretora e mercado");
 }

 readonly TextBox key=new TextBox(),secret=new TextBox(),result=new TextBox();
 
 readonly Panel fields=new Panel();
 bool busy,connected;
 readonly JavaScriptSerializer json=new JavaScriptSerializer();
 public OrderForm(string[] a){
 language=a.Length>2&&a[2]=="en-US"?1:a.Length>2&&a[2]=="es-ES"?2:a.Length>2&&a[2]=="pt-BR"?3:0;
 symbol=a[1].Substring(2);chartSource=SourceName(a[1].Substring(0,1));StartPosition=FormStartPosition.CenterParent;
 Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(21,29,41);ForeColor=Color.White;
 ClientSize=new Size(565,369);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
 fields.Dock=DockStyle.Fill;Controls.Add(fields);
 LabelAt(T("График","Chart","Gráfico","Gráfico")+" · "+chartSource+" · "+symbol,12,540).ForeColor=Color.Salmon;
 LabelAt(T("Счёт выбирается отдельно. Ключ без права вывода.","Select the account separately. No withdrawal permissions.","Elige la cuenta por separado. Sin permisos de retiro.","Escolha a conta separadamente. Sem permissão de saque."),40,540);
 exchange.DropDownStyle=market.DropDownStyle=ComboBoxStyle.DropDownList;
 exchange.Items.AddRange(new object[]{"Binance","Bybit","OKX"});
 market.Items.AddRange(new object[]{"Spot","USDT Perpetual"});
 Field(T("Биржа","Exchange","Bolsa","Corretora"),exchange,70);
 Field(T("Рынок","Market","Mercado","Mercado"),market,107);
 Field("API key",key,144);Field("API secret",secret,181);Field("OKX passphrase",pass,218);
 pass.UseSystemPasswordChar=key.UseSystemPasswordChar=secret.UseSystemPasswordChar=true;
 exchange.SelectedIndexChanged+=delegate{SelectRoute();};market.SelectedIndexChanged+=delegate{SelectRoute();};
 ok.Text=T("Подключить","Connect","Conectar","Conectar");ok.SetBounds(158,257,168,36);ok.BackColor=Color.DarkSlateGray;ok.FlatStyle=FlatStyle.Flat;
 fields.Controls.Add(ok);AcceptButton=ok;
 result.SetBounds(12,305,540,58);SelectRoute();result.Multiline=true;result.BorderStyle=BorderStyle.None;result.ReadOnly=true;result.BackColor=BackColor;result.ForeColor=Color.Salmon;fields.Controls.Add(result);
 ok.Click+=async delegate{await Run("balance");if(connected)DialogResult=DialogResult.OK;};
 FormClosing+=(s,e)=>{if(busy)e.Cancel=true;};
 }
 public string Code {get;private set;}
 public string Label {get{return venue+" · …"+key.Text.Substring(key.Text.Length-4);}}
 public void Forget(){key.Clear();secret.Clear();pass.Clear();result.Clear();connected=false;Code="";Dispose();}
 public async Task<string> Dispatch(string[] a,Form owner){
 if(!connected||busy||a.Length<7||!Regex.IsMatch(a[2],@"\A[SFYL]:[A-Z0-9]{2,24}USDT\z")||(!okx&&(a.Length!=7||a[2][0]!=Code[0]))||(okx&&(a.Length!=8||a[7]!=Code+":"+a[2]||future!="FL".Contains(a[2].Substring(0,1))))||!Regex.IsMatch(a[1],@"\A(balance|orders|positions|cancel|market|limit)\z")||(a[1]=="positions"&&!future))return T("Выберите подходящий график.","Select a matching chart.","Elige un gráfico compatible.","Selecione um gráfico compatível.");
 if(a[3]!="Buy"&&a[3]!="Sell")return T("Проверьте сторону.","Check side.","Verifica el lado.","Confira o lado.");
 chartSource=SourceName(a[2].Substring(0,1));symbol=a[2].Substring(2);side=a[3];qty=a[4];price=a[5];order=a[6];parentWindow=owner;
 result.Clear();await Run(a[1]);return result.Text.Length==0?T("Действие отменено","Canceled","Cancelado","Cancelado"):result.Text;
 }
 Label LabelAt(string t,int y,int w){var l=new Label{Text=t,Left=12,Top=y,Width=w,Height=26};fields.Controls.Add(l);return l;}
 void Field(string t,Control c,int y){LabelAt(t,y,143);c.SetBounds(158,y,350,28);fields.Controls.Add(c);}
 void Summarize(object item,StringBuilder output){
 if(output.Length>30000)return;
 var arr=item as object[];if(arr!=null){foreach(var child in arr)Summarize(child,output);return;}
 var row=item as Dictionary<string,object>;if(row==null)return;
 foreach(string k in new[]{"result","list","coin","balances","details"})if(row.ContainsKey(k)&&!(row[k] is string))Summarize(row[k],output);
 var line=new StringBuilder();
 foreach(string k in new[]{"instId","ordId","state","ccy","availBal","cashBal","totalEq","pos","avgPx","sz","px","accFillSz","upl","symbol","asset","coin","free","locked","availableBalance","balance","walletBalance","positionAmt","size","side","entryPrice","avgPrice","orderId","status","orderStatus","price","origQty","qty","executedQty","cumExecQty","unrealisedPnl","unRealizedProfit"}){
 if(!row.ContainsKey(k)||row[k] is object[]||row[k] is Dictionary<string,object>)continue;
 line.Append(k+" "+row[k]+"  ");
 }
 if(line.Length>0)output.AppendLine(line.ToString());
 }
 static string Sign(string k,string data){using(var h=new HMACSHA256(Encoding.UTF8.GetBytes(k)))return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(data))).Replace("-","").ToLowerInvariant();}
 static decimal Number(string x){decimal n;if(!Regex.IsMatch(x,@"\A\d{1,12}(\.\d{1,12})?\z")||!decimal.TryParse(x,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out n)||n<=0)throw new FormatException();return n;}
 static string Query(Dictionary<string,string> d){var a=new List<string>();foreach(var i in d)a.Add(i.Key+"="+Uri.EscapeDataString(i.Value));return string.Join("&",a);}

 static string Val(Dictionary<string,object> d,string k){return d!=null&&d.ContainsKey(k)?Convert.ToString(d[k],CultureInfo.InvariantCulture):"";}
 static string Fmt(decimal n){return n.ToString("0.############################",CultureInfo.InvariantCulture);}
 static string OKSign(string secretValue,string input){
 using(var mac=new HMACSHA256(Encoding.UTF8.GetBytes(secretValue)))return Convert.ToBase64String(mac.ComputeHash(Encoding.UTF8.GetBytes(input)));
 }
 async Task<object[]> V5(HttpClient http,string path,Dictionary<string,object> payload=null,bool publicData=false){
 string body=payload==null?"":json.Serialize(payload);
 using(var req=new HttpRequestMessage(payload==null?HttpMethod.Get:HttpMethod.Post,"https://openapi.okx.com"+path)){
 if(payload!=null)req.Content=new StringContent(body,Encoding.UTF8,"application/json");
 if(!publicData){
 string stamp=DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'",CultureInfo.InvariantCulture);
 req.Headers.Add("OK-ACCESS-KEY",key.Text);req.Headers.Add("OK-ACCESS-PASSPHRASE",pass.Text);
 req.Headers.Add("OK-ACCESS-TIMESTAMP",stamp);
 req.Headers.Add("OK-ACCESS-SIGN",OKSign(secret.Text,stamp+req.Method.Method+path+body));
 }
 using(var resp=await http.SendAsync(req)){
 var obj=json.DeserializeObject(await resp.Content.ReadAsStringAsync()) as Dictionary<string,object>;
 var code=Val(obj,"code");
 if(!resp.IsSuccessStatusCode||code!="0"||!obj.ContainsKey("data")||!(obj["data"] is object[])){
 throw new InvalidDataException(Regex.IsMatch(code,@"^\d{1,8}$")?code:"HTTP "+(int)resp.StatusCode);
 }
 return (object[])obj["data"];
 }}
 }
 async Task RunOKX(string action){
 bool cancel=action=="cancel",limit=action=="limit",trade=limit||action=="market",sent=false;
 string coin=symbol.Substring(0,symbol.Length-4),inst=coin+"-USDT"+(future?"-SWAP":""),kind=future?"SWAP":"SPOT",client="";
 string invalid=T("Проверьте инструмент, шаг цены и объём","Check instrument, tick and size","Revisa instrumento, precio y cantidad","Verifique instrumento, preço e quantidade");
 busy=true;fields.Enabled=false;
 try{
 using(var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false})){
 http.Timeout=TimeSpan.FromSeconds(12);
 object[] rows;
 if(action=="balance"){
 rows=await V5(http,"/api/v5/account/balance");
 var account=rows.Length==1?rows[0] as Dictionary<string,object>:null;
 if(account==null||!account.ContainsKey("details")||!(account["details"] is object[]))throw new InvalidDataException("balance");
 connected=true;
 }else if(action=="positions")rows=await V5(http,"/api/v5/account/positions?instType=SWAP&instId="+inst);
 else if(action=="orders")rows=await V5(http,"/api/v5/trade/orders-pending?instType="+kind+"&instId="+inst);
 else{
 var args=new Dictionary<string,object>{{"instId",inst}};
 string detail;
 if(cancel){
 if(!Regex.IsMatch(order,@"\A[0-9]{1,32}\z")){result.Text="OKX · ordId?";return;}
 args["ordId"]=order;detail=T("Отмена","Cancel","Cancelar","Cancelar")+" ID "+order;
 }else if(trade){
 decimal amount=Number(qty),px=limit?Number(price):0;
 var specs=await V5(http,"/api/v5/public/instruments?instType="+kind+"&instId="+inst,null,true);
 var m=specs.Length==1?specs[0] as Dictionary<string,object>:null;
 if(Val(m,"instId")!=inst||Val(m,"instType")!=kind||Val(m,"state")!="live"||
 (future?(Val(m,"ctType")!="linear"||Val(m,"ctValCcy")!=coin||Val(m,"settleCcy")!="USDT"||Number(Val(m,"ctMult"))!=1):(Val(m,"quoteCcy")!="USDT"||Val(m,"baseCcy")!=coin)))throw new FormatException();
 decimal unit=future?Number(Val(m,"ctVal")):1,step=Number(Val(m,"lotSz")),min=Number(Val(m,"minSz"));
 if(amount<unit*min||amount%(unit*step)!=0||(limit&&px%Number(Val(m,"tickSz"))!=0)){
 result.Text=invalid+" · min "+Fmt(unit*min)+" "+coin+" · step "+Fmt(step*unit)+" · tick "+Val(m,"tickSz");return;}
 string size=Fmt(amount/unit);
 args["sz"]=size;args["tdMode"]=future?"cross":"cash";args["side"]=side.ToLowerInvariant();args["ordType"]=action;
 if(limit)args["px"]=price;
 if(future)args["posSide"]="net";else if(!limit){args["tgtCcy"]="base_ccy";args["banAmend"]=true;}
 client="ML"+Guid.NewGuid().ToString("N").Substring(0,30);args["clOrdId"]=client;
 detail=side+" "+qty+" "+coin+(future?" = "+size+" contracts · CROSS / NET":" · CASH")+"\n"+(limit?"Limit "+price+" USDT · "+Fmt(px*amount)+" USDT":"Market")+" · "+T("Без SL/TP","No SL/TP","Sin SL/TP","Sem SL/TP");
 }else return;
 string title=Label+" · "+inst+"\n"+T("Источник котировки","Quote source","Fuente de precio","Fonte do preço")+" · "+chartSource+"\n"+detail+"\n"+T("Подтвердить на реальном счёте OKX?","Confirm on your real OKX account?","¿Confirmar en tu cuenta real OKX?","Confirmar na sua conta real OKX?");
 if(MessageBox.Show(parentWindow??this,title,"OKX LIVE",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 sent=true;rows=await V5(http,cancel?"/api/v5/trade/cancel-order":"/api/v5/trade/order",args);
 var ack=rows.Length==1?rows[0] as Dictionary<string,object>:null;
 if(Val(ack,"sCode")!="0"||!Regex.IsMatch(Val(ack,"ordId"),@"^\d+$")||(cancel&&Val(ack,"ordId")!=order))throw new InvalidDataException(Val(ack,"sCode"));
 }
 var output=new StringBuilder();Summarize(rows,output);
 result.Text="OKX · "+(action=="balance"?"Account":inst)+(future&&action!="balance"?" · sz / pos = contracts":"")+" "+client+Environment.NewLine+(output.Length>0?output.ToString():"—");
 }
 }catch(FormatException){result.Text=sent?"OKX · "+client+" · "+T("Проверьте статус","Check status","Verifica el estado","Confira o estado"):invalid;}
 catch(Exception ex){
 string code=ex is InvalidDataException&&Regex.IsMatch(ex.Message,@"^\d{1,8}$")?ex.Message:"";
 result.Text="OKX "+code+" "+client+" "+(sent?T("Проверьте статус до повтора","Check order before retry","Verifica antes de repetir","Verifique antes de repetir"):T("Проверьте доступ, время и параметры","Check access, time and parameters","Revisa acceso, hora y parámetros","Verifique acesso, hora e parâmetros"));
 }finally{busy=false;fields.Enabled=true;}
 }

 async Task Run(string action){
 if(busy||String.IsNullOrEmpty(Code))return;
 bool cancel=action=="cancel",limit=action=="limit",trade=limit||action=="market",write=trade||cancel;
 if(!Regex.IsMatch(key.Text,@"\A[A-Za-z0-9_-]{8,160}\z")||secret.Text.Length<8||(okx&&!Regex.IsMatch(pass.Text,@"\A[ -~]{1,128}\z"))){result.Text=T("Проверьте поля API","Check API fields","Revisa los datos API","Verifique os dados da API");return;}
 if(action!="balance"&&!connected){result.Text="Сначала нажмите «Подключить / баланс».";return;}
 
 if(okx){await RunOKX(action);return;}
 var args=new Dictionary<string,string>();if(by)args["category"]=future?"linear":"spot";args["symbol"]=symbol;
 var method=HttpMethod.Get;string path="",client="";
 if(action=="balance"){args.Clear();if(by)args["accountType"]="UNIFIED";path=by?"/v5/account/wallet-balance":future?"/fapi/v3/balance":"/api/v3/account";}
 else if(action=="orders")path=route+(by?"realtime":"openOrders");
 else if(action=="positions")path=by?"/v5/position/list":"/fapi/v3/positionRisk";
 else if(cancel){
 if(!Regex.IsMatch(order,@"\A[A-Za-z0-9_-]{1,64}\z")){result.Text=T("Проверьте ID.","Check ID.","Verifica el ID.","Confira o ID.");return;}
 path=route+(by?"cancel":"order");method=by?HttpMethod.Post:HttpMethod.Delete;args["orderId"]=order;
 }else{
 try{Number(qty);if(limit)Number(price);}catch{result.Text=T("Введите положительное число через точку.","Use a positive decimal number.","Usa un número decimal positivo.","Use um número decimal positivo.");return;}
 method=HttpMethod.Post;path=route+(by?"create":"order");
 args["side"]=by?side:side.ToUpperInvariant();args[by?"orderType":"type"]=by?(limit?"Limit":"Market"):(limit?"LIMIT":"MARKET");
 args[by?"qty":"quantity"]=qty;
 if(limit){args["price"]=price;args["timeInForce"]="GTC";}
 if(by&&!future&&!limit)args["marketUnit"]="baseCoin";
 client="ML"+Guid.NewGuid().ToString("N");args[by?"orderLinkId":"newClientOrderId"]=client;
 }
 if(write){
 string detail=cancel?T("ОТМЕНА ID ","Cancel ID ","Cancelar ID ","Cancelar ID ")+order:side+" "+qty+" "+(limit?" × "+price+" = "+(Number(price)*Number(qty)).ToString(CultureInfo.InvariantCulture)+" USDT · GTC":T("по рынку, цена не гарантирована","Market, price not guaranteed","Mercado, precio no garantizado","Mercado, preço não garantido"))+T("\nБез SL и TP.","\nNo SL or TP.","\nSin SL ni TP.","\nSem SL nem TP.")+(future?T(" Возможно открытие или разворот позиции."," May open or reverse a position."," Puede abrir o invertir una posición."," Pode abrir ou inverter uma posição."):"");
 if(MessageBox.Show(parentWindow??this,venue+" · "+symbol+" · API …"+key.Text.Substring(key.Text.Length-4)+"\n"+detail+T("\nПодтвердить действие на реальные средства?","\nConfirm with real funds?","\n¿Confirmar con fondos reales?","\nConfirmar com fundos reais?"),"LIVE",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 }
 busy=true;fields.Enabled=false;result.Text="Запрос… "+client;
 try{
 string stamp=((DateTime.UtcNow.Ticks-621355968000000000L)/10000).ToString(CultureInfo.InvariantCulture);
 using(var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false})){
 http.Timeout=TimeSpan.FromSeconds(12);
 var req=new HttpRequestMessage();req.Method=method;
 if(by){
 string data=method==HttpMethod.Get?Query(args):json.Serialize(args);
 if(method==HttpMethod.Get)path+="?"+data;else req.Content=new StringContent(data,Encoding.UTF8,"application/json");
 req.Headers.Add("X-BAPI-API-KEY",key.Text);req.Headers.Add("X-BAPI-TIMESTAMP",stamp);req.Headers.Add("X-BAPI-RECV-WINDOW","5000");req.Headers.Add("X-BAPI-SIGN",Sign(secret.Text,stamp+key.Text+"5000"+data));
 }else{
 args["timestamp"]=stamp;string data=Query(args);path+="?"+data+"&signature="+Sign(secret.Text,data);req.Headers.Add("X-MBX-APIKEY",key.Text);
 }
 req.RequestUri=new Uri(host+path);
 using(var resp=await http.SendAsync(req)){
 string raw=await resp.Content.ReadAsStringAsync();
 var o=json.DeserializeObject(raw) as Dictionary<string,object>;
 bool ok=resp.IsSuccessStatusCode&&(!by||(o!=null&&o.ContainsKey("retCode")&&o["retCode"].ToString()=="0"));
 if(ok&&action=="balance"){
 ok=by?o.ContainsKey("result")&&o["result"]!=null:future?raw.TrimStart().StartsWith("["):o!=null&&o.ContainsKey("balances");
 if(ok)connected=true;
 }
 string status=ok?(write?T("Ответ биржи. Проверьте исполнение в заявках и на бирже.","Check execution on the exchange.","Verifica la ejecución en la bolsa.","Confira a execução na corretora."):action=="balance"?T("Подключено","Connected","Conectado","Conectado"):"LIVE"):T("Ошибка биржи. Проверьте статус перед повтором.","Exchange error. Check before retry.","Error. Verifica antes de repetir.","Erro. Verifique antes de repetir.");
 if(ok&&action=="balance"&&!by&&!future&&o!=null)raw=json.Serialize(o["balances"]);
 if(!ok){result.Text=status+" "+client+(o!=null&&o.ContainsKey(by?"retCode":"code")?" · "+o[by?"retCode":"code"]:"");return;}
 var view=new StringBuilder();
 Summarize(json.DeserializeObject(raw),view);
 result.Text=status+" "+client+Environment.NewLine+(view.Length>0?view.ToString():T("Нет записей","No records","Sin registros","Sem registros"));
 }}
 }catch{result.Text=(write?T("Статус неизвестен. Проверьте на бирже до повтора. ","Unknown status. Check before retry. ","Estado desconocido. Verifica antes de repetir. ","Estado desconhecido. Confira antes de repetir. "):T("Проверьте сеть, ключи и системное время. ","Check network, keys and clock. ","Verifica red, claves y hora. ","Confira rede, chaves e hora. "))+client;}
 finally{busy=false;fields.Enabled=true;}
 }
}