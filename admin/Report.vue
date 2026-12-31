<script setup lang="ts">
import {computed,ref} from 'vue'
import {Inbox,Bot,Headset,MessagesSquare,Download} from 'lucide-vue-next'
const props=defineProps<{demo:boolean,overview:boolean,stats:Row[]}>()
const dateKey=(d:Date)=>[d.getFullYear(),String(d.getMonth()+1).padStart(2,'0'),String(d.getDate()).padStart(2,'0')].join('-')
const today=new Date()
function back(days:number){
 const d=new Date(today)
 d.setDate(d.getDate()-days)
 return dateKey(d)
}
const from=ref(back(6)),to=ref(back(0)),by=ref('campaign')
const campaigns=['Boas-vindas','Agendamentos','Suporte']
const agents=['Ana Lima','Caio Reis','Lia Alves']
const filter=ref('')
const options=computed(()=>by.value==='campaign'?campaigns:agents)
const sample=Array.from({length:720},(_,i)=>({
 date:back(Math.floor(i/24)),campaign:campaigns[i%3],agent:agents[Math.floor(i/3)%3],
 bot:(i*17+Math.floor(i/24)*13)%11<4,goal:i%5===0
})).filter((_,i)=>i%24< [19,12,21,16,23,15,9][Math.floor(i/24)%7])
const valid=computed(()=>from.value&&to.value&&from.value<=to.value)
type Row={date:string,a:number,b:number,c:number,d:number}
const rows=computed(()=>{
 const map=new Map<string,Row>()
 function row(date:string){
   if(date<from.value||date>to.value)return
   if(!map.has(date))map.set(date,{date,a:0,b:0,c:0,d:0})
   return map.get(date)!
 }
 if(props.demo){
   for(const x of sample){
     if(filter.value && (by.value==='campaign'?x.campaign:x.agent)!==filter.value)continue
     const r=row(x.date)
     if(r){r.a++;if(x.bot)r.b++;else r.c++;if(x.goal)r.d++}
   }
 }else{
   for(const x of props.stats){
     if(props.overview||row(x.date))map.set(x.date,x)
   }
 }
 return Array.from(map.values()).sort((a,b)=>a.date.localeCompare(b.date))
})
const labels=computed(()=>props.demo?['Recebidos','Finalizados pelo bot','Com agentes','Meta atingida']:['Recebidas','Saídas do bot','Saídas de agentes','Total de mensagens'])
const totals=computed(()=>(['a','b','c','d'] as const).map(k=>rows.value.reduce((n,r)=>n+r[k],0)))
const peak=computed(()=>Math.max(1,...rows.value.map(r=>Math.max(r.a,r.b+r.c))))
const share=computed(()=>Math.round(100*totals.value[1]/(totals.value[1]+totals.value[2]||1)))
const short=(s:string)=>s.split('-').reverse().slice(0,2).join('/')
function download(){
 const data=[['Data',...labels.value],...rows.value.map(r=>[r.date,r.a,r.b,r.c,r.d])]
 const link=document.createElement('a')
 link.href=URL.createObjectURL(new Blob(['\ufeff'+data.map(r=>r.join(';')).join('\n')],{type:'text/csv;charset=utf-8'}))
 link.download=(props.demo?'exemplo':'mensagens')+'-'+from.value+'-'+to.value+'.csv'
 link.click()
 setTimeout(()=>URL.revokeObjectURL(link.href),1000)
}
</script>
<template>
<div class="report">
<div v-if="!overview" class="filters">
  <template v-if="demo">
    <select aria-label="Agrupar por" v-model="by" @change="filter=''"><option value="campaign">Campanha</option><option value="agent">Agente</option></select>
    <select aria-label="Filtrar" v-model="filter"><option value="">Todas as opções</option><option v-for="o in options" :key="o">{{o}}</option></select>
  </template>
  <label>De <input type="date" v-model="from"></label>
  <label>Até <input type="date" v-model="to"></label>
  <button :disabled="!valid||!rows.length" @click="download"><Download/>Exportar CSV</button>
</div>
<div class="note">{{demo?'Dados fictícios dos últimos 30 dias · Cada atendimento tem uma campanha e um agente responsável.':'Amostra das 100 mensagens mais recentes · Inclui saídas simuladas, pendentes e canceladas. Datas em UTC.'}}</div>
<section v-if="!valid">Informe um período válido.</section>
<template v-else>
<div class="cards">
  <section v-for="(label,i) in labels" :key="label">
    <component :is="[Inbox,Bot,Headset,MessagesSquare][i]"/>
    <span>{{label}}</span><b>{{totals[i]}}</b>
  </section>
</div>
<section v-if="!rows.length">Sem registros nesse período. Experimente ampliar as datas.</section>
<template v-else>
<div class="plots" :style="overview?{gridTemplateColumns:'1fr'}:{}">
<section v-if="!overview">
<h2>{{demo?'Atendimentos por dia':'Mensagens por dia'}}</h2>
<div class="legend"><span>Bot</span><span>Agentes</span><span>Recebidos</span></div>
<div class="scroll">
<div class="bars">
  <div v-for="r in rows" :key="r.date" class="day" :title="r.date+' · Bot '+r.b+' · Agentes '+r.c+' · Recebidos '+r.a">
    <div class="pair"><i :style="{height:100*r.a/peak+'%'}"></i><div><i :style="{height:100*r.b/peak+'%'}"></i><i :style="{height:100*r.c/peak+'%'}"></i></div></div>
    {{short(r.date)}}
  </div>
</div>
</div>
</section>
<section>
<h2>{{demo?'Resolução pelo bot':'Participação nas saídas'}}</h2>
<template v-if="totals[1]+totals[2]">
<div class="ring" :style="{background:'conic-gradient(var(--bot) '+share+'%,var(--agent) 0)'}"><b>{{share}}%<small>BOT</small></b></div>
<div class="legend"><span>Bot {{totals[1]}}</span><span>Agentes {{totals[2]}}</span></div>
</template>
<p v-else>Sem saídas no período.</p>
</section>
</div>
<section v-if="!overview"><h2>Detalhamento diário</h2>
<div class="scroll"><table><thead><tr><th>Data</th><th v-for="l in labels" :key="l">{{l}}</th></tr></thead>
<tbody><tr v-for="r in [...rows].reverse()" :key="r.date"><td>{{r.date.split('-').reverse().join('/')}}</td><td>{{r.a}}</td><td>{{r.b}}</td><td>{{r.c}}</td><td>{{r.d}}</td></tr></tbody></table></div>
</section>
</template>
</template>
</div>
</template>