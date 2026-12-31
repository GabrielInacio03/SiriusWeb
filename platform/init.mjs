import {randomBytes} from 'node:crypto'
import {writeFileSync} from 'node:fs'
const keys='ADMIN_TOKEN SERVICE_KEY HOOK_KEY DB_PASS ROOT_PASS MQ_PASS MONGO_PASS'.split(' ')
writeFileSync('.env',keys.map(k=>k+'='+randomBytes(32).toString('hex')).join('\n')+'\nGS_APP=sandbox\nTENANT=demo\n',{flag:'wx',mode:0o600})
