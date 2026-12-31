<script setup lang="ts">
import {ref,computed} from 'vue'
import {Orbit,ChartColumn,LogOut,ArrowRight,Sun,Moon, MessagesSquare, Building2, Users, LayoutDashboard, RefreshCw, Trash2, Plus, Send} from 'lucide-vue-next'
import Report from './Report.vue'
const dark=ref(false),demo=ref(false)
type Message={id:string,phone:string,text:string,outgoing:boolean,status:string,at:string}
type User={id:string,displayName:string,profile:string}
const tabs=['Conversas','Empresa e número','Usuários','Dashboard','Relatórios']
const keys=['messages','company','users','dashboard','reports']
const me=ref<User & {allowed:string[]}>()
const menu=computed(()=>demo.value?[4]:[3,4,0,1,2].filter(i=>me.value?.allowed.includes(keys[i])))
const page=ref(3),token=ref(''),error=ref(''),connected=ref(false),busy=ref(false)
const messages=ref<Message[]>([]),users=ref<User[]>([])
const stats=ref<{date:string,a:number,b:number,c:number,d:number}[]>([])
const company=ref(''),enterprise=ref(''),issued=ref(''),profile=ref('Visitante')
const phone=ref(''),text=ref(''),name=ref('')
const numbers=computed(()=>[...new Set(messages.value.map(m=>m.phone))])
const thread=computed(()=>messages.value.filter(m=>m.phone===phone.value).reverse())
let session = new AbortController()
function logout(){
  session.abort()
  session = new AbortController()
  connected.value = false
  token.value = phone.value = text.value = company.value = enterprise.value = issued.value = name.value = error.value = ''
  messages.value = []
  users.value = [];me.value=undefined;profile.value="Visitante"
  stats.value = []
  page.value = 3
  demo.value=false
}
async function api(path:string,data?:unknown,method=data?'POST':'GET'){
 const r=await fetch('/api/'+path,{signal:session.signal,method,headers:{Authorization:'Bearer '+token.value,'Content-Type':'application/json'},body:JSON.stringify(data)})
 if(r.status===401||r.status===403){logout();error.value="Acesso inválido ou revogado.";throw Error(error.value)}
 if(r.status===409)throw Error('Já existe um usuário com esse nome.')
 if(!r.ok)throw Error(r.status===503?'IA indisponível. Confira a configuração.':'Falha na operação ('+r.status+'). Confira os dados e o gateway.')
 const result=await r.text()
 return result?JSON.parse(result):null
}
async function run(action:()=>Promise<void>){
 if(busy.value)return
 busy.value=true;error.value=''
 const current=session;try{await action()}catch(e){if(current===session)error.value=String(e)}finally{busy.value=false}
}
async function refresh(){
 const current=session
 if(!connected.value){
   const user=await api('me')
   if(current!==session)return
   me.value=user
   page.value=menu.value[0]
 }
 const data=await api(keys[page.value])
 if(current!==session)return
 if(page.value===0){
   messages.value=data
   if(!numbers.value.includes(phone.value))phone.value=numbers.value[0]||''
 }else if(page.value===1){
   company.value=data.company;enterprise.value=data.enterprise
 }else if(page.value===2)users.value=data
 else stats.value=data
 connected.value=true
}
async function send(){
 const current=session;await api('reply',{phone:phone.value,text:text.value});text.value=''
 await new Promise(r=>setTimeout(r,500));if(current===session)await refresh()
}

async function createUser(){
 const current=session
 const result=await api('users',{displayName:name.value,profile:profile.value})
 if(current!==session)return
 issued.value=result.token
 name.value=''
 await refresh()
}
async function revoke(user:User){
 if(!confirm('Remover o acesso de '+user.displayName+'?'))return
 const current=session
 await api('revoke',{id:user.id})
 if(current===session){issued.value='';await refresh()}
}
async function save(){
 await api('company',{company:company.value,enterprise:enterprise.value},'PUT')
 error.value='Cadastro salvo.'
}
</script>
<template>
<div class="shell" :class="{dark,guest:!connected&&!demo}">
<nav v-if="connected||demo">
  <div class="brand"><Orbit/> SiriusWeb</div>
  <small>{{demo?'EXEMPLO':me?.profile}}</small>
  <button v-for="i in menu" :key="i" :class="{active:page===i}" :disabled="busy||demo" @click="issued='';stats=[];page=i;run(refresh)">
    <component :is="[MessagesSquare,Building2,Users,LayoutDashboard,ChartColumn][i]"/>{{tabs[i]}}
  </button>
  <div class="bottom">
    <button @click="dark=!dark"><component :is="dark?Sun:Moon"/>{{dark?'Tema claro':'Tema escuro'}}</button>
    <button @click="logout"><LogOut/>{{demo?'Voltar ao login':'Sair'}}</button>
  </div>
</nav>
<main v-if="!connected&&!demo" class="login">
  <div class="brand"><Orbit/> SiriusWeb</div>
  <h1>Central de atendimento</h1>
  <form @submit.prevent="run(refresh)">
    <label for="token">Token de acesso</label>
    <input id="token" required type="password" v-model="token" placeholder="Insira seu token local">
    <button :disabled="busy">Entrar <ArrowRight/></button>
    <button class="quiet" type="button" :disabled="busy" @click="logout();page=4;demo=true"><ChartColumn/>Explorar relatório de exemplo</button>
  </form>
</main>
<main v-else>
  <header>
    <div><small>{{demo?'DEMONSTRAÇÃO':me?.displayName}}</small><h1>{{tabs[page]}}</h1></div>
    <button v-if="!demo" class="quiet" :disabled="busy" @click="run(refresh)"><RefreshCw/>Atualizar</button>
  </header>

  <Report v-if="page>=3" :key="page" :stats="stats" :overview="page===3" :demo="demo"/>
<section v-if="page===0" class="chat">
<aside><small>ÚLTIMAS 100 MENSAGENS</small><button v-for="n in numbers" :key="n" :class="{active:n===phone}" @click="phone=n;text=''">+{{n}}</button></aside>
<article v-if="phone"><strong>+{{phone}}</strong>
<p v-for="m in thread" :key="m.id" :class="{mine:m.outgoing}">{{m.text}}<small>{{new Date(m.at).toLocaleString('pt-BR')}} · {{m.status}}</small></p>
<form @submit.prevent="run(send)"><input required maxlength="1000" v-model="text" placeholder="Responder e assumir a conversa"><button :disabled="busy"><Send/>Enviar</button></form></article>
<article v-else><h2>Nenhuma conversa ainda</h2>Envie um evento de teste para o webhook do WhatsApp.</article>
</section>

<section v-if="page===1">
 <h2>Empresa da instalação</h2>
 <form class="registry" @submit.prevent="run(save)">
   <label>Nome da empresa<input required maxlength="100" v-model.trim="company"></label>
   <label>Número Enterprise com DDI<input type="tel" pattern="[0-9]{8,15}" v-model="enterprise" placeholder="5511999999999"></label>
   <div class="note">Cadastro local de uma empresa e um número. O envio do WhatsApp continua usando a configuração do provedor.</div>
   <button :disabled="busy">Salvar cadastro</button>
 </form>
</section>
<section v-if="page===2">
 <h2>Novo usuário</h2>
 <form @submit.prevent="run(createUser)">
   <input required maxlength="100" v-model.trim="name" placeholder="Nome do usuário" aria-label="Nome do usuário">
   <select v-model="profile" aria-label="Perfil"><option>Visitante</option><option>Supervisor</option><option>Agente</option><option>ADM</option></select>
   <button :disabled="busy||!!issued"><Plus/>Criar usuário</button>
 </form>
 <div v-if="issued" class="secret">Copie o token agora e entregue em privado. Ele não será exibido novamente.
   <input readonly :value="issued" aria-label="Token gerado" @focus="($event.target as HTMLInputElement).select()">
   <button @click="issued=''">Concluir</button>
 </div>
 <div class="note">O acesso inicial ADM é gerenciado pelo ADMIN_TOKEN da instalação.</div>
 <div class="scroll"><table><thead><tr><th>Nome</th><th>Perfil</th><th>Acesso</th></tr></thead>
 <tbody><tr v-for="u in users" :key="u.id"><td>{{u.displayName}}</td><td>{{u.profile}}</td><td>
 <button class="quiet" style="margin-left:auto" :disabled="busy||me?.id===u.id" @click="run(()=>revoke(u))"><Trash2/>Revogar</button>
 </td></tr></tbody></table></div>
</section>
</main>
<footer v-if="busy||error" role="status">{{busy?'Processando…':error}}</footer>
</div>
</template>
<style src="./panel.css"></style>
