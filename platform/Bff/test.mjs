import assert from 'node:assert/strict'
import {createServer} from 'node:http'
const api='http://127.0.0.1:3951'
Object.assign(process.env,{ADMIN_TOKEN:'test',SERVICE_KEY:'internal',MANAGEMENT:api,MESSAGING:api})
const roles=['ADM','Agente','Supervisor','Visitante']
const mock=createServer(async(req,res)=>{
 assert.equal(req.headers['x-service'],'internal')
 assert.equal(req.headers.authorization,undefined)
 if(req.url==='/identify'){
   let data=''
   for await(const chunk of req)data+=chunk
   const profile=roles[Number(JSON.parse(data).token[0])]
   return profile?res.end(JSON.stringify({profile})):res.writeHead(401).end()
 }
 res.end(JSON.stringify([{id:'test:bot:1',text:'private',at:new Date(),outgoing:true}]))
}).listen(3951,'127.0.0.1')
await import('./server.mjs')
const base='http://127.0.0.1:3000'
assert.equal((await fetch(base+'/messages')).status,401)
const matrix={
 'GET /dashboard':[0,2,3],'GET /reports':[0,2],
 'GET /messages':[1],'POST /reply':[1],
 'GET /company':[0],'PUT /company':[0],
 'GET /users':[0],'POST /users':[0],'POST /revoke':[0]
}
for(const i of roles.keys()){
 const headers={Authorization:'Bearer '+String(i).repeat(64),'X-Role':'ADM'}
 assert.equal((await (await fetch(base+'/me',{headers})).json()).profile,roles[i])
 for(const [key,list] of Object.entries(matrix)){
   const [method,path]=key.split(' ')
   const r=await fetch(base+path,{headers,method})
   assert.equal(r.status,list.includes(i)?200:403,key+' '+roles[i])
   if(['/dashboard','/reports'].includes(path))assert.doesNotMatch(await r.text(),/private|test:bot/)
 }
}
console.log('BFF OK')
mock.close()
process.exit()
