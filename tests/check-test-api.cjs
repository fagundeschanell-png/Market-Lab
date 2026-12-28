const exchange=require('../test-api.cjs'),assert=require('node:assert/strict')
;(async()=>{
let calls=0
for(const venue of ['S','F','Y','L']){
 const by='YL'.includes(venue),prefix=by?'BYBIT_TEST':venue==='F'?'BINANCE_FUTURES_TEST':'BINANCE_TEST'
 process.env[prefix+'_KEY']='mock';process.env[prefix+'_SECRET']='mock'
 for(const action of ['balance','orders','limit','cancel']){
 const out=await exchange({chart:venue+':BTCUSDT',action,side:'Buy',qty:'0.001',price:'100',id:'123'},async(url,opt)=>{
 const u=new URL(url);assert(['testnet.binance.vision','demo-fapi.binance.com','api-testnet.bybit.com'].includes(u.hostname))
 assert.equal(opt.method,action==='limit'?'POST':action==='cancel'?by?'POST':'DELETE':'GET')
 assert.equal((by?opt.headers['X-BAPI-SIGN']:u.searchParams.get('signature')).length,64)
 calls++
 const order={orderId:'123',side:'Buy',price:'100',qty:'0.001',status:'NEW'}
 const data=action==='balance'?by?{list:[{coin:[{coin:'USDT',walletBalance:'10'}]}]}:venue==='F'?[{asset:'USDT',balance:'10'}]:{balances:[{asset:'USDT',free:'10'}]}:action==='orders'?by?{list:[order]}:[order]:order
 return new Response(JSON.stringify(by?{retCode:0,result:data}:data))
 })
 assert.equal(action==='balance'?out[0][1]:action==='orders'?out[0][0]:out.id,action==='balance'?'10':'123')
 }
}
console.log('Mock checks:',calls)
})()
