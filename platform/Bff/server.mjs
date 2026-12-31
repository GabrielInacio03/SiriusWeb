import {createServer} from 'node:http'
import {timingSafeEqual} from 'node:crypto'

const {ADMIN_TOKEN, SERVICE_KEY, MANAGEMENT, MESSAGING}=process.env
if(!ADMIN_TOKEN || !SERVICE_KEY) throw Error('Credenciais ausentes')
const admin=Buffer.from('Bearer '+ADMIN_TOKEN)
const permissions={
  ADM:['dashboard','reports','company','users'],
  Supervisor:['dashboard','reports'],
  Visitante:['dashboard'],
  Agente:['messages']
}
const routes=new Map([
  ['GET /dashboard','dashboard'],['GET /reports','reports'],
  ['GET /company','company'],['PUT /company','company'],
  ['GET /users','users'],['POST /users','users'],['POST /revoke','users'],
  ['GET /messages','messages'],['POST /reply','messages']
])
function request(url,method='GET',body){
  return fetch(url,{method,headers:{'X-Service':SERVICE_KEY,'Content-Type':'application/json'},
    body,signal:AbortSignal.timeout(15000),redirect:'error'})
}
async function identify(header){
  const auth=Buffer.from(header)
  if(auth.length===admin.length && timingSafeEqual(auth,admin))
    return {profile:'ADM',displayName:'Administrador',id:'root'}
  if(!/^Bearer [a-f0-9]{64}$/.test(header))return
  const r=await request(MANAGEMENT+'/identify','POST',JSON.stringify({token:header.slice(7)}))
  if(r.status===401)return
  if(!r.ok)throw Error('Identity unavailable')
  return r.json()
}
function aggregate(messages,daily){
  const rows=new Map()
  for(const m of messages){
    const date=daily ? new Date(m.at).toISOString().slice(0,10) : 'total'
    if(!rows.has(date))rows.set(date,{date,a:0,b:0,c:0,d:0})
    const row=rows.get(date)
    if(!m.outgoing)row.a++
    else if(m.id.includes(':bot:'))row.b++
    else if(m.id.includes(':agent:'))row.c++
    row.d++
  }
  return [...rows.values()]
}
createServer(async(req,res)=>{
  res.setHeader('Cache-Control','no-store')
  res.setHeader('Content-Type','application/json')
  const stop=status=>res.writeHead(status).end()
  try{
    const user=await identify(req.headers.authorization??'')
    if(!user||!Object.hasOwn(permissions,user.profile))return stop(401)
    const allowed=permissions[user.profile]
    const key=req.method+' '+req.url
    if(key==='GET /me')return res.end(JSON.stringify({...user,allowed}))
    const permission=routes.get(key)
    if(!permission)return stop(404)
    if(!allowed.includes(permission))return stop(403)
    if(permission==='dashboard'||permission==='reports'){
      const r=await request(MESSAGING+'/messages')
      if(!r.ok)return stop(r.status)
      return res.end(JSON.stringify(aggregate(await r.json(),permission==='reports')))
    }
    const parts=[]
    let size=0
    for await(const chunk of req){
      if((size+=chunk.length)>65536)return stop(413)
      parts.push(chunk)
    }
    const base=permission==='messages'?MESSAGING:MANAGEMENT
    const upstream=await request(base+req.url,req.method,parts.length?Buffer.concat(parts):undefined)
    if(!upstream.ok)return stop(upstream.status)
    res.writeHead(upstream.status).end(await upstream.text())
  }catch{stop(502)}
}).listen(3000)
