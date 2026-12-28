# Roteiro do Vídeo de Demonstração (Máximo 15 minutos)

## Preparação antes de gravar
1. Deixe o cluster Kubernetes rodando (`kubectl get pods -n conexao-solidaria` com tudo `Running`).
2. Deixe abertas as abas do navegador:
   - GitHub (repositório + aba **Actions** com o workflow verde)
   - Diagrama de Arquitetura (`docs/arquitetura.md` no GitHub)
   - Swagger: `http://localhost:30080/swagger`
   - Front-end Painel de Transparência: `http://localhost:30080`
   - RabbitMQ Management: `http://localhost:31672` (`guest` / `guest`) — aba **Queues and Streams**
   - Grafana: `http://localhost:30300` (`admin` / `admin`) — Dashboard **Conexão Solidária — Observabilidade em Tempo Real**
3. Deixe um terminal PowerShell pronto para o `kubectl get pods -n conexao-solidaria`.

---

## Passo a Passo da Gravação (~10–12 minutos)

### 1. Introdução e Explicação do Diagrama de Arquitetura (2 min)
- Apresentar a plataforma **Conexão Solidária** para a ONG Esperança Solidária.
- Mostrar o diagrama em `docs/arquitetura.md`:
  - Explicar os **2 microsserviços** (`ConexaoSolidaria.Api` e `ConexaoSolidaria.Worker`).
  - Explicar a escolha dos dois bancos (**PostgreSQL** para Usuários/Campanhas com integridade ACID e **MongoDB** para histórico/auditoria de Doações de alta escrita).
  - Explicar o fluxo assíncrono via **RabbitMQ** (`DoacaoRecebidaEvent`) — destacando que a API **não** atualiza o valor arrecadado diretamente.
  - Explicar a observabilidade (`/health`, `/metrics`, Prometheus, Grafana e Zabbix).

### 2. Pipeline de CI no GitHub Actions (2 min)
- Abrir a aba **Actions** no GitHub (`https://github.com/rodrigosiqsilva/HackathonFiap/actions`).
- Mostrar o workflow `.github/workflows/ci.yml` acionado no push da `main`.
- Abrir a última execução bem-sucedida e mostrar:
  - `dotnet restore` e `dotnet build`
  - `dotnet test` (14 testes unitários de domínio passando — bônus!)
  - Build das imagens Docker (`conexao-solidaria-api` e `conexao-solidaria-worker`).

### 3. Kubernetes e Observabilidade no Grafana (2 min)
- No terminal, executar:
  ```powershell
  kubectl get pods -n conexao-solidaria
  kubectl get svc -n conexao-solidaria
  ```
- Mostrar os pods de `api` (2 réplicas), `worker`, `postgres`, `mongodb`, `rabbitmq`, `prometheus`, `grafana`, `zabbix-server` e `zabbix-agent` em estado `Running`.
- Abrir o **Grafana** (`http://localhost:30300`) e exibir o dashboard **Conexão Solidária — Observabilidade em Tempo Real** com métricas reais (Serviços ativos, Requisições HTTP, Memória, CPU, Doações publicadas/processadas e Total Arrecadado).

### 4. Demonstração Funcional Ponta a Ponta (5 min)
1. **Login como GestorONG (Swagger):**
   - `POST /api/auth/login` com `gestor@esperancasolidaria.org` / `Gestor@123`.
   - Copiar o `token` JWT e clicar em **Authorize** no Swagger.
2. **Criação de Campanha (`GestorONG`):**
   - `POST /api/campanhas` criando uma campanha nova (ex.: `"Inverno Solidário 2027"`, meta `10000`, `dataFim` futura).
   - Copiar o `id` da campanha criada.
   - *(Opcional rápido)* Mostrar a regra de negócio rejeitando `metaFinanceira: 0` ou `dataFim` no passado (HTTP `400`).
3. **Login como Doador (Swagger):**
   - `POST /api/auth/login` com `doador@esperancasolidaria.org` / `Doador@123` (ou cadastrar um novo doador em `POST /api/auth/registrar-doador` mostrando validação de CPF).
   - Atualizar o botão **Authorize** no Swagger com o token do `Doador`.
4. **Simulação de Doação + Prova no RabbitMQ + Consulta na API Pública:**
   - Mostrar o payload em `POST /api/doacoes`: `{ "idCampanha": "<ID>", "valorDoacao": 250.00 }`.
   - Executar e mostrar o retorno **`202 Accepted`** (*"enviada para processamento assíncrono via RabbitMQ"*).
   - Abrir a interface do **RabbitMQ** (`http://localhost:31672` -> Queues -> `doacoes.recebidas`) e mostrar o gráfico de mensagens publicadas/entregues (`Publish` / `Deliver / Ack`).
   - Consultar `GET /api/campanhas/transparencia` (API pública) e provar que o `valorTotalArrecadado` foi atualizado para `250.00` pelo Worker!
   - *(Bônus visual — 30s)* Abrir o **Front-end** (`http://localhost:30080`) mostrando o Painel de Transparência com a barra de progresso atualizada e atualizar o **Grafana** mostrando o contador de doações e o valor arrecadado subindo em tempo real!

### 5. Encerramento (30 seg)
- Reforçar que todo o passo a passo local, manifestos K8s, diagramas e PDF de justificativa dos bancos estão no repositório público.
