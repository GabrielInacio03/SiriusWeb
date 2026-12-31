# SiriusWeb

O SiriusWeb é uma plataforma de atendimento pelo WhatsApp em desenvolvimento. No painel, agentes atendem conversas e supervisores acompanham indicadores. A integração opcional com IA permite gerar rascunhos de regras e responder a mensagens sem uma regra correspondente.

A versão atual atende **uma empresa e um número por instalação**. O modo local simula o envio de mensagens e funciona sem conta na Gupshup, chave de IA ou número real.

> **Use apenas dados fictícios.** O token inicial identifica o ADM. Cada usuário cadastrado recebe um token individual. Mantenha o ambiente restrito ao seu computador e nunca publique o arquivo `platform/.env`.

## Como rodar no computador

Os comandos abaixo usam PowerShell. Instale Git, Node.js 24 com npm e Docker com Compose v2. No Windows, abra o Docker Desktop em modo de contêineres Linux. O Docker compila o backend, então o SDK .NET 10 local é opcional.

Antes de começar, execute `node -v` e `npm.cmd -v`. Se o PowerShell não encontrar o Node após a instalação, feche e reabra o terminal e o editor. Se instalou no caminho padrão, também pode atualizar apenas o terminal atual com este comando.

```powershell
$env:Path = "C:\Program Files\nodejs;$env:Path"
```

No PowerShell, use `npm.cmd` para evitar o bloqueio de `npm.ps1` pela política de execução.

### 1. Baixe o projeto

```powershell
git clone https://github.com/GabrielInacio03/SiriusWeb.git
cd SiriusWeb
```

Se você já tem o projeto, abra o terminal na pasta que contém `admin` e `platform` e siga para a próxima etapa.

### 2. Prepare o ambiente e inicie os serviços

```powershell
cd platform
if (!(Test-Path .env)) { node init.mjs }
docker compose up -d --build
docker compose ps
```

O script gera as credenciais locais uma única vez. Guarde o arquivo `.env` para os próximos acessos. Aguarde o MySQL e o RabbitMQ iniciarem. As APIs e os workers podem reiniciar durante esse período.

### 3. Simule uma conversa

Na mesma pasta, com a configuração padrão e o envio real desligado, execute

```powershell
node smoke.mjs
```

O teste envia duas vezes o mesmo evento fictício com o texto **oi**. Se tudo estiver funcionando, ele confirma que o histórico contém uma entrada e uma resposta simulada, sem duplicação. Use esse teste somente em uma instalação de demonstração.

### 4. Abra o painel

```powershell
cd ../admin
npm.cmd ci
npm.cmd run dev
```

1. Abra [localhost:5173](http://localhost:5173) ou o endereço exibido pelo Vite.
2. Abra `platform/.env` no seu editor e copie apenas o valor depois de `ADMIN_TOKEN=`.
3. Cole o valor em **Token de acesso** e clique em **Entrar**.
4. Em **Usuários**, escolha o perfil Agente e crie uma conta. Copie o token exibido uma única vez e entregue-o em privado.
5. Saia e entre com o token do agente. Em **Conversas**, clique em **Atualizar** para ver a simulação.

| Perfil | Acesso |
| --- | --- |
| ADM | Dashboard, relatórios, empresa e número Enterprise, usuários |
| Supervisor | Dashboard e relatórios |
| Agente | Conversas e respostas |
| Visitante | Dashboard |

O cadastro da empresa e do número é local e não muda o provedor. Revogar remove a conta e invalida o token para novas requisições. O ADM inicial é configurado pelo arquivo de ambiente. Clientes e fluxos estão fora das permissões atuais.

Ao responder pelo painel, você assume a conversa e o bot deixa de responder a esse contato. O contato pode enviar `bot` para reativar a automação ou `atendente` para solicitar atendimento humano.

## Como parar e iniciar novamente

Use `Ctrl+C` no terminal do painel. Na pasta `platform`, execute `docker compose down` para parar os serviços mantendo os volumes de dados.

Para voltar a rodar, abra dois terminais na raiz do projeto.

| Terminal | Pasta | Comando |
| --- | --- | --- |
| Backend | `cd platform` | `docker compose up -d` |
| Painel | `cd admin` | `npm.cmd run dev` |

## Solução de problemas

| Sintoma | O que verificar |
| --- | --- |
| Docker não conecta | Inicie o Docker Desktop e confirme que `docker info` mostra os dados do servidor. |
| O teste não recebe resposta | Em `platform`, execute `docker compose logs --tail 50 management messaging inbound outbound`. Aguarde a inicialização e confira se o contato de teste está em modo humano. |
| O painel recusa o token | Confira o valor de `ADMIN_TOKEN` no arquivo usado pelo Compose. Não inclua o nome da variável nem espaços. |
| O painel não alcança a API | Verifique se o gateway está ativo na porta 8080 com `docker compose ps`. O Vite encaminha as chamadas de `/api` para esse gateway. |

## Como o projeto está organizado

| Componente | Responsabilidade |
| --- | --- |
| [admin](admin/) | Painel em Vue 3, TypeScript e Vite. |
| [Gateway](platform/gateway.conf) e [BFF](platform/Bff/) | NGINX encaminha o webhook e as chamadas do painel. O BFF em Node.js autentica o painel e restringe as rotas disponíveis. |
| [Management](platform/Management/) | API .NET 10 que gerencia contatos e regras publicadas com EF Core e MySQL. |
| [Messaging](platform/Messaging/) | API .NET 10 que recebe eventos, consulta o histórico e encaminha respostas humanas. |
| [Worker](platform/Worker/) | Processos de entrada e saída que consomem filas RabbitMQ e registram mensagens e sessões no MongoDB. |
| [Domain](platform/Domain/) e [Application](platform/Application/) | Regras de domínio e decisão de resposta do bot. |

## Validação para desenvolvimento

Com o SDK .NET 10 e o Node.js 24 instalados, execute na raiz do projeto. Os testes do BFF usam as portas 3000 e 3951.

```powershell
dotnet build platform/Sirius.slnx -c Release
dotnet run --project platform/Tests -c Release --no-build
node platform/Bff/test.mjs
npm.cmd ci --prefix admin
npm.cmd run build --prefix admin
```

Consulte a [arquitetura](platform/ARCHITECTURE.md), o [guia de integrações opcionais](platform/README.md) e as [instruções do painel](admin/README.md) para mais detalhes.
