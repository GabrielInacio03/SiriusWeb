import {createServer} from 'node:http'
import {timingSafeEqual} from 'node:crypto'
const {ADMIN_TOKEN,SERVICE_KEY,MANAGEMENT,MESSAGING}=process.env
if(!ADMIN_TOKEN || !SERVICE_KEY) throw Error('Credenciais ausentes')
const expected=Buffer.from('Bearer '+ADMIN_TOKEN)
const routes=new Map([
 ['GET /flow',MANAGEMENT],['PUT /flow',MANAGEMENT],['POST /draft',MANAGEMENT],
 ['GET /contacts',MANAGEMENT],['POST /contacts',MANAGEMENT],
 ['GET /messages',MESSAGING],['POST /reply',MESSAGING]
])
createServer(async(req,res)=>{
 const auth=Buffer.from(req.headers.authorization??'')
 if(auth.length!==expected.length || !timingSafeEqual(auth,expected))return res.writeHead(401).end()
 const base=routes.get(req.method+' '+req.url)
 if(!base)return res.writeHead(404).end()
 try{
   const parts=[]
   let size=0
   for await(const chunk of req){
     if((size+=chunk.length)>65536)return res.writeHead(413).end()
     parts.push(chunk)
   }
   const upstream=await fetch(base+req.url,{method:req.method,headers:{'X-Service':SERVICE_KEY,'Content-Type':'application/json'},
     body:parts.length?Buffer.concat(parts):undefined,signal:AbortSignal.timeout(15000)})
   res.writeHead(upstream.status,{'Cache-Control':'no-store','Content-Type':'application/json'})
   res.end(upstream.ok?await upstream.text():'')
 }catch{res.writeHead(502).end()}
}).listen(3000)
