// Market Lab test environments only. Requires Node.js 20+.
const http=require('node:http'),crypto=require('node:crypto'),fs=require('node:fs')
async function exchange({chart,action,side,qty,price,id},send=fetch){
 if(!/^[SFYL]:[A-Z0-9]{2,24}USDT$/.test(chart))throw Error('Select a USDT chart')
 const [venue,symbol]=chart.split(':'),by='YL'.includes(venue),future='FL'.includes(venue)
 const category=future?'linear':'spot',prefix=by?'BYBIT_TEST':future?'BINANCE_FUTURES_TEST':'BINANCE_TEST'
 const key=process.env[prefix+'_KEY'],secret=process.env[prefix+'_SECRET']
 if(!key||!secret)throw Error('Missing '+prefix+' credentials')
 const host=by?'https://api-testnet.bybit.com':future?'https://demo-fapi.binance.com':'https://testnet.binance.vision'
 const base=future?'/fapi':'/api/v3'
 const stamp=String(Date.now()),sign=s=>crypto.createHmac('sha256',secret).update(s).digest('hex')
 let method='GET',path,args=by?{category,symbol}:{symbol}
 if(action==='balance'){
 path=by?'/v5/account/wallet-balance':future?'/fapi/v3/balance':'/api/v3/account'
 args=by?{accountType:'UNIFIED'}:{}
 }else if(action==='orders')path=by?'/v5/order/realtime':base+(future?'/v1':'')+'/openOrders'
 else if(action==='cancel'){
 if(!/^[a-zA-Z0-9_-]{1,64}$/.test(id))throw Error('Invalid ID')
 path=by?'/v5/order/cancel':base+(future?'/v1':'')+'/order';method=by?'POST':'DELETE';args.orderId=id
 }else if(action==='limit'){
 if(!['Buy','Sell'].includes(side)||![qty,price].every(x=>/^\d{1,12}(\.\d{1,12})?$/.test(x)&&Number(x)>0))throw Error('Invalid price or quantity')
 method='POST';path=by?'/v5/order/create':base+(future?'/v1':'')+'/order'
 Object.assign(args,by?{side,orderType:'Limit',qty,price,timeInForce:'GTC',orderLinkId:crypto.randomUUID()}:{side:side.toUpperCase(),type:'LIMIT',quantity:qty,price,timeInForce:'GTC',newClientOrderId:crypto.randomUUID()})
 }else throw Error('Invalid action')
 let body,headers={},query=''
 if(by){
 const data=method==='GET'?new URLSearchParams(args).toString():JSON.stringify(args)
 if(method==='GET')query='?'+data;else body=data
 headers={'Content-Type':'application/json','X-BAPI-API-KEY':key,'X-BAPI-TIMESTAMP':stamp,'X-BAPI-RECV-WINDOW':'5000','X-BAPI-SIGN':sign(stamp+key+'5000'+data)}
 }else{
 const data=new URLSearchParams({...args,timestamp:stamp}).toString()
 query='?'+data+'&signature='+sign(data);headers={'X-MBX-APIKEY':key}
 }
 const res=await send(host+path+query,{method,headers,body,redirect:'error',signal:AbortSignal.timeout(10000)})
 const data=JSON.parse(await res.text(),(k,v,ctx)=>k==='orderId'&&typeof v==='number'?ctx?.source||String(v):v)
 if(!res.ok||(by&&data.retCode!==0))throw Error('Exchange: '+String(data.retMsg||data.msg||res.status).slice(0,200))
 if(action==='balance'){
 const coins=by?data.result.list[0].coin:future?data:data.balances
 return coins.filter(c=>+(c.walletBalance??c.balance??c.free)||+c.locked).map(c=>[c.coin||c.asset,c.walletBalance??c.balance??c.free])
 }
 if(action==='orders')return (by?data.result.list:data).map(o=>[o.orderId,o.side,o.price,o.qty||o.origQty,o.orderStatus||o.status])
 return {id:by?data.result.orderId:data.orderId,status:by?'Acknowledged':data.status}
}
module.exports=exchange
if(require.main===module){
 const server=http.createServer(async(req,res)=>{
 const host='127.0.0.1:'+server.address().port
 res.setHeader('Cache-Control','no-store');res.setHeader('X-Frame-Options','SAMEORIGIN')
 if(req.headers.host!==host)return res.writeHead(403).end()
 if(req.method==='GET'&&/^\/index\.html(\?.*)?$/.test(req.url)){
 res.setHeader('Content-Type','text/html; charset=utf-8');return fs.createReadStream(__dirname+'/index.html').pipe(res)
 }
 if(req.method!=='POST'||req.url!=='/test-api'||req.headers.origin!=='http://'+host||req.headers['content-type']!=='application/json'||!(+req.headers['content-length']<=1200))return res.writeHead(403).end()
 res.setHeader('Content-Type','application/json')
 try{let raw='';for await(const s of req)raw+=s
 res.end(JSON.stringify(await exchange(JSON.parse(raw))))
 }catch(e){res.writeHead(400).end(JSON.stringify({error:/^(Missing |Select |Exchange:|Invalid )/.test(e.message)?e.message:'Unknown result. Check orders before retry.'}))}
 })
 server.listen(0,'127.0.0.1',()=>console.log('Market Lab TEST: http://127.0.0.1:'+server.address().port+'/index.html'))
}