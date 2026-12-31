# SiriusWeb • plataforma WhatsApp

Base de desenvolvimento para uma empresa e um número por instalação. Use somente dados fictícios. O painel Vue está no repositório irmão admin.

## Rodar no computador

Instale Docker com Compose v2 (contêineres Linux) e Node 24. Extraia SiriusWeb em C:\dev e abra um terminal em C:\dev\SiriusWeb\platform. Reserve espaço para imagens, volumes e cache de build.

```sh
node init.mjs
docker compose up -d --build
docker compose ps
docker compose logs --tail 20 management messaging inbound outbound
```

O primeiro comando gera .env uma vez e recusa sobrescrita. Guarde o arquivo fora do Git. Aguarde MySQL e RabbitMQ inicializarem e as APIs começarem a escutar. Os processos podem reiniciar durante a inicialização. Se necessário, execute docker compose up -d novamente. Com os valores padrão, em instalação limpa, execute

```sh
node smoke.mjs
cd ../admin
npm ci
npm run dev
```

Abra http://localhost:5173 e informe ADMIN_TOKEN do .env. Atualize a caixa de entrada para ver a conversa simulada. Responder assume o atendimento. O texto recebido “atendente” desativa o bot e “bot” o reativa. Em Fluxo do bot, edite gatilhos exatos e publique. O editor substitui o rascunho ao gerar com IA ou atualizar. Publicar substitui as regras vigentes. O painel consulta até 100 mensagens recentes da instalação e 100 clientes. Não há atualização em tempo real.

Para parar, use docker compose down em platform. Os volumes persistem. Não troque as credenciais do .env sem atualizar os bancos e o broker.

## Testes

Com SDK .NET 10, execute dotnet build e dotnet run --project Tests em platform. node Bff/test.mjs testa autenticação e encaminhamento com API simulada nas portas 3000 e 3951. npm run build em admin verifica Vue e TypeScript. O smoke requer a pilha completa e envia duas vezes o mesmo evento fictício. Nunca use o teste com credenciais reais ou uma instalação configurada para envio externo.

## Integrações opcionais

- POST /hook recebe evento textual no formato de exemplo de smoke.mjs, exige app igual a GS_APP e cabeçalho X-Webhook-Token igual a HOOK_KEY. O cabeçalho é uma convenção local. Confirme o mecanismo de autenticação que sua conta Gupshup suporta e adapte a borda antes de expor o endpoint. Outros tipos são ignorados ou rejeitados.
- SEND_LIVE fica desligado. O adaptador usa GS_NUMBER, GS_APP e GS_KEY. Só habilite após validar contrato, consentimento, janela de atendimento, templates, limites e reconciliação. submitted indica aceite pelo provedor. Ainda não tratamos comprovantes de entrega.
- AI_KEY habilita rascunhos via OpenAI. AI_CHAT=true também permite enviar o texto integral recebido sem regra correspondente ao modelo. Não há anonimização automática. Avalie base legal, retenção, transferência de dados e custos antes de usar. O modelo não tem ferramentas nem acesso ao banco. O rascunho passa por validação e publicação manual. Respostas em conversa são automáticas e podem conter erros. Sem chave há regras e resposta padrão.

Consulte [Arquitetura e evolução](ARCHITECTURE.md).
