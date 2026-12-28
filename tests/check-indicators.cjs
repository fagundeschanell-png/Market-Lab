const fs=require('fs'),vm=require('vm'),s=fs.readFileSync('index.html','utf8'),M=vm.runInNewContext(s.slice(s.indexOf('function studiesML(){'),s.indexOf('const ML=studiesML()'))+';studiesML()')
let count=0
function match(a,b,msg){
 if(typeof b==='object'&&b!==null){for(const k in b)match(a?.[k],b[k],msg+'.'+k);return}
 if(a!==b&&(!Number.isFinite(a)||!Number.isFinite(b)||Math.abs(a-b)>1e-8))throw Error(msg+' got '+a+' expected '+b)
 count++
}
const make=(c,i)=>({time:86400+60*i,open:c,close:c,high:c+1,low:c-1,volume:i+1}),bars=[1,2,3,4,5,6].map(make)
const ta=M.api(bars)
for(const [k,p,value] of [
 ['SMA',3,5],['EMA',3,5.03125],['WMA',3,32/6],['RSI',3,100],['CCI',3,100],
 ['MACD',{fast:2,slow:3,signal:2},{macd:6-0.5+0.5/243-5.03125}],
 ['BB',3,{middle:5,upper:5+2*Math.sqrt(2/3),lower:5-2*Math.sqrt(2/3)}],
 ['ATR',3,2],['ADX',{n:3,signal:3},{adx:100,plus:50,minus:0}],['STOCH',{n:3,smooth:2,d:2},{k:75,d:75}],
 ['VWAP',{},91/21],['OBV',{},20],['MOM',3,3],['ROC',3,100],['VOL',{},6],['VP',{n:1,rows:8,area:100},{poc:5.125,vah:7,val:5}]
])match(ta(k,p),value,k)
for(const [name,n] of Object.entries({SMA:19,EMA:0,WMA:19,BB:19,RSI:14,CCI:19,MACD:0,STOCH:17,ADX:27,ATR:14,OBV:0,VOL:0,VP:99,VWAP:0,MOM:10,ROC:10})){
 const history=[],read=M.api(history)
 for(let i=0;i<120;i++){
 const c=make(100+Math.sin(i)*7,i);history.push(c)
 const v=read(name)
 match(v==null,i<n,name+' ready '+i)
 if(i>n)match(read(name,{},1),M.api(history.slice(0,-1))(name),name+' past')
 }
 const x=M.stream(name,M.check(name,{}))
 history.forEach((_,i)=>x.push(history,i))
 for(let j=0;j<3;j++){history[119]=make(99+j,119);x.push(history,119);match(x.values[119],M.api(history)(name),name+' update')}
}
match(M.api([make(1,0),make(6,1441)])('VWAP'),6,'UTC reset')
match(M.api([1,1,1,1].map(make))('RSI',3),50,'flat')
match(M.api([1,4,2,5].map(make))('RSI',3),75,'mixed')
match(M.api([1,4,2,5].map(make))('ATR',3),11/3,'TR')
match(M.api([{...make(3,0),volume:0}])('VWAP'),null,'no volume')
let denied=false;try{ta('EMA',3,-1)}catch{denied=true};match(denied,true,'lookahead')
console.log(count,'checks passed')
