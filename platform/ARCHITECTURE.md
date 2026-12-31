# Decisão de arquitetura

O monorepo SiriusWeb agrupa admin e platform com deploy independente. O atendimento começa como tela do painel. Extraia outro cliente e BFF quando permissões, tempo real ou ritmo de entrega justificarem.

```mermaid
flowchart LR
 Vue --> Gateway
 Gateway --> BFF
 BFF --> Management --> MySQL
 BFF --> Messaging
 WhatsApp <--> Meta <--> Gupshup
 Gupshup -->|webhook| Gateway
 Gateway -->|hook| Messaging
 Messaging -->|entrada ou resposta humana| RabbitMQ
 RabbitMQ --> Inbound
 Inbound -->|consulta fluxo| Management
 Inbound -->|resposta| RabbitMQ
 RabbitMQ --> Outbound --> Gupshup
 Inbound --> MongoDB
 Outbound --> MongoDB
 Messaging --> MongoDB
 Management -. rascunho .-> IA
 Inbound -. triagem .-> IA
```

## Fronteiras

Management controla contatos e regras publicadas com EF Core 10 e MySQL. Messaging adapta HTTP, consulta histórico e assume conversas. Worker executa dois papéis em processos distintos. MongoDB é propriedade do contexto de conversas. API e workers são partes desse contexto. O BFF Node restringe rotas e troca credenciais, sem lógica de domínio. O webhook evita depender do frontend e do BFF.

A separação DDD e Clean é inicial. Domain e Application possuem assemblies separados. Core inclui o adaptador de IA, configuracao e o contrato Job. Persistência e orquestração de transporte estão nos hosts. Ao ampliar, separar assemblies por contexto e inverter dependências de repositórios, relógio e publicação. Usar testes de arquitetura. O futuro canal web deve entrar por outro adaptador e incluir canal e número na identidade da conversa.

## Entrega e escala

- O webhook aguarda confirmação do RabbitMQ. Publicação persistente e obrigatória, filas quorum, consumidor ativo único por partição, prefetch 8 e ACK manual. SHA-256 de empresa e telefone distribui as conversas. Um canal por partição consome em série. Há quatro partições por sentido. Para distribuir carga, atribua conjuntos SHARDS disjuntos a processos distintos. Réplicas idênticas podem ficar em espera. Alterar a quantidade exige versionar filas e drenar a antiga.
- O histórico usa chave única por empresa, direção e ID do evento. Repetições concluídas são ignoradas. Falhas capturadas seguem diretamente para wa.failed via NACK sem requeue. O limite de cinco entregas protege contra retornos inesperados ao broker. Não existe retentativa automática temporizada. Inspecione a causa antes de reprocessar. A DLQ contém dados sensíveis.
- Não há garantia exatamente uma vez. Uma queda entre aceite externo e gravação pode duplicar envio. A troca para humano pode competir com uma resposta em trânsito. Antes de produção, implementar inbox/outbox transacional, reconciliação via ID do provedor, bloqueio por versão da sessão, retentativas com atraso e jitter para erros transitórios, limites por empresa e número, além de processamento independente de status.
- Gargalos atuais incluem confirmação serial por publicador, consulta HTTP de fluxo por mensagem e espera por IA na partição. Medir p95/p99 de aceite, idade da mensagem mais antiga, backlog, DLQ, consumo de tokens, erros e saturação. Testar rajadas e queda do provedor antes de dimensionar. Evoluir para pool limitado de canais, cache local invalidado por evento de publicação e tarefas de IA com prazo e verificação de versão. Produção requer cluster com pelo menos três nós para tolerar perda de um nó quorum. O Compose usa um nó.

## Segurança e próximos incrementos

1. O Compose é local. Apenas o gateway publica porta em loopback. A credencial administrativa é compartilhada e fica na memória da página. Há um segredo interno comum e Mongo usa usuário de inicialização privilegiado. Não exponha isso à internet. Antes de clientes reais, adotar TLS, OIDC com PKCE e MFA, sessão HttpOnly e proteção CSRF, autorização por objeto e papel, contas mínimas por serviço, gestão de segredos, redes segmentadas e auditoria sem conteúdo. Substituir EnsureCreated por migrações versionadas antes da evolução do esquema.
2. Hoje TENANT é fixo por instalação. Não compartilhar bancos ou filas entre instalações. Criar empresas, usuários, vínculos, números enterprise verificados e resolução do tenant pelo vínculo autenticado e pelo canal verificado. Aplicar filtros, índices compostos e testes negativos de acesso entre empresas. Definir retenção, exclusão LGPD, criptografia em repouso e backups com restauração testada.
3. Atendimento precisa de presença, pausas, capacidade, distribuição atômica, encerramento, SLA e SignalR. Para imagem, áudio e vídeo, usar armazenamento privado, validação de tamanho e tipo, análise antimalware, expiração e URLs assinadas. Trafegar referências nas filas.
4. Evoluir regras para grafo versionado com condições, estado, simulação, limites de ciclos e rollback. Para otimização com IA, avaliar conversas anonimizadas, medir resolução, abandono e transferência humana e comparar versões com aprovação e rollback. Incluir filtro de dados pessoais e avaliações de segurança antes de ativar IA em produção.
5. Campanhas precisam de opt-in, opt-out, templates e filas com cota separada. Relatórios e dashboard devem ler projeções agregadas no MySQL alimentadas por eventos idempotentes, sem varrer o histórico operacional.

O Meter Sirius.Worker publica sirius.job.duration em segundos por direction, shard e outcome. Use dotnet-counters monitor --process-id <PID> --counters Sirius.Worker em ambiente com acesso ao processo. O histograma inclui o ACK ou NACK.
