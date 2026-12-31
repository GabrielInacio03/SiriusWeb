import assert from 'node:assert/strict'
import {createServer} from 'node:http'
Object.assign(process.env,{ADMIN_TOKEN:'test',SERVICE_KEY:'internal',MANAGEMENT:'http://127.0.0.1:3951'})
const mock=createServer((req,res)=>{
 assert.equal(req.headers['x-service'],'internal')
 assert.equal(req.headers.authorization,undefined)
 res.end('[]')
}).listen(3951,'127.0.0.1')
await import('./server.mjs')
const base='http://127.0.0.1:3000'
const headers={Authorization:'Bearer test','X-Service':'fake'}
assert.equal((await fetch(base+'/contacts')).status,401)
assert.equal((await fetch(base+'/other',{headers})).status,404)
assert.deepEqual(await (await fetch(base+'/contacts',{headers})).json(),[])
console.log('BFF OK')
mock.close()
process.exit()
