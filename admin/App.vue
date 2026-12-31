<script setup lang="ts">
import {ref,computed} from 'vue'
import {Orbit, MessagesSquare, Workflow, Users, Sparkles, RefreshCw, Trash2, Plus, Send} from 'lucide-vue-next'
type Message={id:string,phone:string,text:string,outgoing:boolean,status:string,at:string}
type Rule={trigger:string,reply:string}
const tabs=['Conversas','Fluxo do bot','Clientes']
const page=ref(0),token=ref(''),error=ref(''),connected=ref(false),busy=ref(false)
const messages=ref<Message[]>([]),contacts=ref<{name:string,phone:string}[]>([]),rules=ref<Rule[]>([])
const phone=ref(''),text=ref(''),purpose=ref(''),name=ref(''),number=ref('')
const numbers=computed(()=>[...new Set(messages.value.map(m=>m.phone))])
const thread=computed(()=>messages.value.filter(m=>m.phone===phone.value).reverse())
let session = new AbortController()
function logout(){
  session.abort()
  session = new AbortController()
  connected.value = false
  token.value = phone.value = text.value = purpose.value = name.value = number.value = error.value = ''
  messages.value = []
  contacts.value = []
  rules.value = []
  page.value = 0
}
async function api(path:string,data?:unknown,method=data?'POST':'GET'){
 const r=await fetch('/api/'+path,{signal:session.signal,method,headers:{Authorization:'Bearer '+token.value,'Content-Type':'application/json'},body:JSON.stringify(data)})
 if(!r.ok)throw Error(r.status===401?'Confira o token local.':r.status===503?'IA indisponível. Confira a configuração.':'Falha na operação ('+r.status+'). Confira os dados e o gateway.')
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
 if(page.value===0){
 const data=await api('messages');if(current!==session)return;messages.value=data
 if(!numbers.value.includes(phone.value))phone.value=numbers.value[0]||''
 }else if(page.value===1){
   const flow=await api('flow');if(current!==session)return;rules.value=flow.rules
 }else{
   const data=await api('contacts');if(current!==session)return;contacts.value=data
 }
 connected.value=true
}
async function send(){
 const current=session;await api('reply',{phone:phone.value,text:text.value});text.value=''
 await new Promise(r=>setTimeout(r,500));if(current===session)await refresh()
}
async function add(){
 const current=session;await api('contacts',{name:name.value,phone:number.value});if(current!==session)return;name.value=number.value='';await refresh()
}
async function draft(){const current=session;const draft=await api('draft',{purpose:purpose.value});if(current===session)rules.value=draft.rules}
async function publish(){const current=session;await api('flow',{rules:rules.value},'PUT');if(current!==session)return;error.value='Fluxo publicado.'}
</script>
<template>
<header><Orbit :size="30"/> SiriusWeb <small>WHATSAPP</small><button v-if="connected" @click="logout">Sair</button></header>
<main v-if="!connected" class="login">
 <small>AMBIENTE LOCAL</small><h1>Central de atendimento</h1>
 <form @submit.prevent="run(refresh)"><input required type="password" v-model="token" placeholder="Token administrativo"><button :disabled="busy">Entrar</button></form>
</main>
<main v-else>
<nav><button v-for="(tab,i) in tabs" :disabled="busy" :class="{active:i===page}" @click="page=i;run(refresh)"><component :is="[MessagesSquare,Workflow,Users][i]"/>{{tab}}</button></nav>
<div class="row"><h1>{{tabs[page]}}</h1><button :disabled="busy" @click="run(refresh)"><RefreshCw/>Atualizar</button></div>
<section v-if="page===0" class="chat">
<aside><small>ÚLTIMAS 100 MENSAGENS</small><button v-for="n in numbers" :class="{active:n===phone}" @click="phone=n;text=''">+{{n}}</button></aside>
<article v-if="phone"><strong>+{{phone}}</strong>
<p v-for="m in thread" :class="{mine:m.outgoing}">{{m.text}}<small>{{new Date(m.at).toLocaleString('pt-BR')}} · {{m.status}}</small></p>
<form @submit.prevent="run(send)"><input required maxlength="1000" v-model="text" placeholder="Responder e assumir a conversa"><button :disabled="busy"><Send/>Enviar</button></form></article>
<article v-else><h2>Nenhuma conversa ainda</h2>Envie um evento de teste para o webhook do WhatsApp.</article>
</section>
<section v-if="page===1">
<form @submit.prevent="run(draft)"><input required v-model="purpose" placeholder="Descreva o atendimento para gerar um rascunho"><button :disabled="busy"><Sparkles/>Gerar com IA</button></form>
<h3>Quando a mensagem corresponder ao gatilho</h3>
<div class="row" v-for="(r,i) in rules"><input v-model="r.trigger" placeholder="Gatilho"><textarea v-model="r.reply" placeholder="Resposta"></textarea><button aria-label="Excluir" @click="rules.splice(i,1)"><Trash2/></button></div>
<div class="row"><button @click="rules.push({trigger:'',reply:''})"><Plus/>Regra</button><button :disabled="busy" @click="run(publish)">Publicar fluxo</button></div>
</section>
<section v-if="page===2">
<form @submit.prevent="run(add)"><input required v-model="name" placeholder="Nome"><input required pattern="[0-9]{8,15}" v-model="number" placeholder="Telefone com DDI"><button :disabled="busy">Cadastrar</button></form>
<p v-for="c in contacts">{{c.name}} · +{{c.phone}}</p>
</section>
</main>
<footer role="status">{{busy?'Processando…':error}}</footer>
</template>
<style>
*{box-sizing:border-box}body{margin:0;background:#f3f6fb;color:#172442;font:15px system-ui}header,.row,nav,form,button{display:flex;align-items:center;gap:12px}header{background:#132242;color:white;padding:20px 6%;font-size:22px;font-weight:700}header svg,header small{color:#78e6ce}header button{margin-left:auto}main{width:min(1080px,92%);margin:36px auto}section,.login{background:white;border:1px solid #dae1ed;border-radius:18px;padding:26px}.login{max-width:510px;margin:12vh auto 20px}small{display:block;font-size:11px;letter-spacing:1px;color:#65748d;margin:8px 0}button,input,textarea{padding:12px 16px;border-radius:10px;border:1px solid #dce2eb;font:inherit;min-width:0}button{cursor:pointer;background:#155a56;color:white;border:0;font-weight:600}button:disabled{opacity:.6}button svg{width:17px;height:17px}input,textarea{flex:1}textarea{flex:2}.row{justify-content:space-between;margin:16px 0}nav button,aside button{background:transparent;color:#52627b}.active,button:hover{background:#d0f6ea;color:#114e4b}.chat{display:grid;grid-template-columns:28% 1fr;min-height:420px}aside{border-right:1px solid #eee}article{padding:15px 5%;min-width:0}p{background:#eff3fa;padding:14px;border-radius:12px;overflow-wrap:anywhere;width:fit-content}.mine{margin-left:auto;background:#d8f7ef}footer{text-align:center;color:#854220}form,nav{flex-wrap:wrap}@media(max-width:720px){.chat{display:block}aside{border:0}.row{flex-wrap:wrap}section{padding:12px}h1{font-size:23px}}
</style>
