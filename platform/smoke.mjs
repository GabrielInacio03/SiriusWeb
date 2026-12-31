import assert from 'node:assert/strict'
import {randomUUID} from 'node:crypto'
import {loadEnvFile} from 'node:process'
loadEnvFile()
const {GS_APP,ADMIN_TOKEN,HOOK_KEY,SEND_LIVE}=process.env
assert.notEqual(SEND_LIVE,'true','Use uma instalação de teste sem envio real')
const base='http://127.0.0.1:8080'
const headers={Authorization:'Bearer '+ADMIN_TOKEN}
assert.equal((await fetch(base+'/api/messages')).status,401)
const id=randomUUID()
const event={app:GS_APP,type:'message',payload:{id,source:'5511000000000',type:'text',payload:{text:'oi'}}}
for(let i=0;i<2;i++){
 const res=await fetch(base+'/hook',{method:'POST',headers:{'Content-Type':'application/json','X-Webhook-Token':HOOK_KEY},body:JSON.stringify(event)})
 assert.equal(res.status,200)
}
for(let i=0;i<30;i++){
 await new Promise(r=>setTimeout(r,1000))
 const messages=await (await fetch(base+'/api/messages',{headers})).json()
 const pair=messages.filter(m=>m.id.endsWith(':'+id))
 if(pair.some(m=>m.status==='simulated')){
   assert.equal(pair.length,2)
   console.log('Entrada e resposta simulada registradas sem duplicação')
   process.exit(0)
 }
}
throw Error('Sem resposta. Confira os logs e se o contato está em modo humano.')
