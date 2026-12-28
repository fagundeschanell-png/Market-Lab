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
 readonly string venue,host,route;
 readonly bool by,future;
 readonly TextBox key=new TextBox(),secret=new TextBox(),result=new TextBox();
 
 readonly Panel fields=new Panel();
 bool busy,connected;
 readonly JavaScriptSerializer json=new JavaScriptSerializer();
 public OrderForm(string[] a){
 Code=a[1].Substring(0,1);symbol=a[1].Substring(2);by="YL".Contains(a[1][0].ToString());future="FL".Contains(a[1][0].ToString());
 venue=(by?"Bybit Global":"Binance Global")+(future?" USDT Perpetual":" Spot");
 host=by?"https://api.bybit.com":future?"https://fapi.binance.com":"https://api.binance.com";
 route=by?"/v5/order/":future?"/fapi/v1/":"/api/v3/";
 Text="LIVE  |  "+venue+"  |  "+symbol;StartPosition=FormStartPosition.CenterParent;
 Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(21,29,41);ForeColor=Color.White;
 ClientSize=new Size(530,238);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
 fields.Dock=DockStyle.Fill;Controls.Add(fields);
 LabelAt("LIVE   •   "+venue,12,500).ForeColor=Color.Salmon;
 LabelAt("HMAC · без права вывода. Только на время подключения.",40,500);
 Field("API key",key,73);Field("API secret",secret,108);
 key.UseSystemPasswordChar=secret.UseSystemPasswordChar=true;
 var ok=new Button{Text="Подключить",Left=158,Top=145,Width=146,Height=35,BackColor=Color.DarkSlateGray,FlatStyle=FlatStyle.Flat};
 fields.Controls.Add(ok);AcceptButton=ok;
 result.SetBounds(12,187,505,44);result.Multiline=true;result.BorderStyle=BorderStyle.None;result.ReadOnly=true;result.BackColor=BackColor;result.ForeColor=Color.Salmon;fields.Controls.Add(result);
 ok.Click+=async delegate{await Run("balance");if(connected)DialogResult=DialogResult.OK;};
 FormClosing+=(s,e)=>{if(busy)e.Cancel=true;};
 }
 public string Code {get;private set;}
 public string Label {get{return venue+" · …"+key.Text.Substring(key.Text.Length-4);}}
 public void Forget(){key.Clear();secret.Clear();result.Clear();connected=false;Dispose();}
 public async Task<string> Dispatch(string[] a,Form owner){
 if(!connected||busy||a.Length!=7||!Regex.IsMatch(a[2],@"\A"+Code+":[A-Z0-9]{2,24}USDT\\z")||!Regex.IsMatch(a[1],@"\A(balance|orders|positions|cancel|market|limit)\z")||(a[1]=="positions"&&!future))return "Выберите подходящий график.";
 if(a[3]!="Buy"&&a[3]!="Sell")return "Проверьте сторону.";
 symbol=a[2].Substring(2);side=a[3];qty=a[4];price=a[5];order=a[6];parentWindow=owner;
 result.Clear();await Run(a[1]);return result.Text.Length==0?"Действие отменено":result.Text;
 }
 Label LabelAt(string t,int y,int w){var l=new Label{Text=t,Left=12,Top=y,Width=w,Height=26};fields.Controls.Add(l);return l;}
 void Field(string t,Control c,int y){LabelAt(t,y,143);c.SetBounds(158,y,350,28);fields.Controls.Add(c);}
 void Summarize(object item,StringBuilder output){
 if(output.Length>30000)return;
 var arr=item as object[];if(arr!=null){foreach(var child in arr)Summarize(child,output);return;}
 var row=item as Dictionary<string,object>;if(row==null)return;
 foreach(string k in new[]{"result","list","coin","balances"})if(row.ContainsKey(k)&&!(row[k] is string))Summarize(row[k],output);
 var line=new StringBuilder();
 foreach(string k in new[]{"symbol","asset","coin","free","locked","availableBalance","balance","walletBalance","positionAmt","size","side","entryPrice","avgPrice","orderId","status","orderStatus","price","origQty","qty","executedQty","cumExecQty","unrealisedPnl","unRealizedProfit"}){
 if(!row.ContainsKey(k)||row[k] is object[]||row[k] is Dictionary<string,object>)continue;
 line.Append(k+" "+row[k]+"  ");
 }
 if(line.Length>0)output.AppendLine(line.ToString());
 }
 static string Sign(string k,string data){using(var h=new HMACSHA256(Encoding.UTF8.GetBytes(k)))return BitConverter.ToString(h.ComputeHash(Encoding.UTF8.GetBytes(data))).Replace("-","").ToLowerInvariant();}
 static decimal Number(string x){decimal n;if(!Regex.IsMatch(x,@"\A\d{1,12}(\.\d{1,12})?\z")||!decimal.TryParse(x,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out n)||n<=0)throw new FormatException();return n;}
 static string Query(Dictionary<string,string> d){var a=new List<string>();foreach(var i in d)a.Add(i.Key+"="+Uri.EscapeDataString(i.Value));return string.Join("&",a);}
 async Task Run(string action){
 if(busy)return;
 bool cancel=action=="cancel",limit=action=="limit",trade=limit||action=="market",write=trade||cancel;
 if(!Regex.IsMatch(key.Text,@"\A[A-Za-z0-9_-]{8,160}\z")||secret.Text.Length<8){result.Text="Введите ключ и секрет HMAC.";return;}
 if(action!="balance"&&!connected){result.Text="Сначала нажмите «Подключить / баланс».";return;}
 
 var args=new Dictionary<string,string>();if(by)args["category"]=future?"linear":"spot";args["symbol"]=symbol;
 var method=HttpMethod.Get;string path="",client="";
 if(action=="balance"){args.Clear();if(by)args["accountType"]="UNIFIED";path=by?"/v5/account/wallet-balance":future?"/fapi/v3/balance":"/api/v3/account";}
 else if(action=="orders")path=route+(by?"realtime":"openOrders");
 else if(action=="positions")path=by?"/v5/position/list":"/fapi/v3/positionRisk";
 else if(cancel){
 if(!Regex.IsMatch(order,@"\A[A-Za-z0-9_-]{1,64}\z")){result.Text="Проверьте ID.";return;}
 path=route+(by?"cancel":"order");method=by?HttpMethod.Post:HttpMethod.Delete;args["orderId"]=order;
 }else{
 try{Number(qty);if(limit)Number(price);}catch{result.Text="Введите положительное число через точку.";return;}
 method=HttpMethod.Post;path=route+(by?"create":"order");
 args["side"]=by?side:side.ToUpperInvariant();args[by?"orderType":"type"]=by?(limit?"Limit":"Market"):(limit?"LIMIT":"MARKET");
 args[by?"qty":"quantity"]=qty;
 if(limit){args["price"]=price;args["timeInForce"]="GTC";}
 if(by&&!future&&!limit)args["marketUnit"]="baseCoin";
 client="ML"+Guid.NewGuid().ToString("N");args[by?"orderLinkId":"newClientOrderId"]=client;
 }
 if(write){
 string detail=cancel?"ОТМЕНА ID "+order:side+" "+qty+" "+(limit?" × "+price+" = "+(Number(price)*Number(qty)).ToString(CultureInfo.InvariantCulture)+" USDT · GTC":"по рынку, цена не гарантирована")+"\nБез SL и TP."+(future?" Возможно открытие или разворот позиции.":"");
 if(MessageBox.Show(parentWindow??this,venue+" · "+symbol+" · API …"+key.Text.Substring(key.Text.Length-4)+"\n"+detail+"\nПодтвердить действие на реальные средства?","LIVE",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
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
 string status=ok?(write?"Ответ биржи. Проверьте исполнение в заявках и на бирже.":action=="balance"?"Подключено":"LIVE"):"Ошибка биржи. Проверьте статус перед повтором.";
 if(ok&&action=="balance"&&!by&&!future&&o!=null)raw=json.Serialize(o["balances"]);
 if(!ok){result.Text=status+" "+client+(o!=null&&o.ContainsKey(by?"retCode":"code")?" · "+o[by?"retCode":"code"]:"");return;}
 var view=new StringBuilder();
 Summarize(json.DeserializeObject(raw),view);
 result.Text=status+" "+client+Environment.NewLine+(view.Length>0?view.ToString():"Нет записей");
 }}
 }catch{result.Text=(write?"Статус неизвестен. Проверьте на бирже до повтора. ":"Проверьте сеть, ключи и системное время. ")+client;}
 finally{busy=false;fields.Enabled=true;}
 }
}