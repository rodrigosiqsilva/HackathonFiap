# Conexão Solidária — ONG Esperança Solidária (Hackathon FIAP 11NETT)

Plataforma digital **Conexão Solidária**, desenvolvida como MVP para a **ONG Esperança Solidária**, com arquitetura de microsserviços em **.NET 8**, comunicação assíncrona via **RabbitMQ**, persistência poliglota (**PostgreSQL** + **MongoDB**), orquestração em **Kubernetes**, observabilidade com **Prometheus, Grafana e Zabbix**, e pipeline de **CI no GitHub Actions**.

---

## Arquitetura da Solução

```mermaid
flowchart LR
    User["Usuário / Swagger / Front-end HTML"] --> API["ConexaoSolidaria.Api (.NET 8)"]
    API -- "Leitura/Escrita Usuários e Campanhas" --> PG[("PostgreSQL (Banco X)")]
    API -- "Leitura Histórico de Doações" --> MONGO[("MongoDB (Banco Y)")]
    API -- "Publica DoacaoRecebidaEvent" --> RMQ["RabbitMQ (Fila: doacoes.recebidas)"]
    RMQ -- "Consome Evento" --> WORKER["ConexaoSolidaria.Worker (.NET 8)"]
    WORKER -- "Atualiza ValorTotalArrecadado" --> PG
    WORKER -- "Grava Auditoria/Histórico da Doação" --> MONGO
    API -- "/metrics & /health" --> PROM["Prometheus"]
    WORKER -- "/metrics & /health" --> PROM
    PROM --> GRAF["Grafana (Dashboards)"]
    ZBX["Zabbix Server + Agent"] -. "Monitoramento Infra/Pods" .-> API
```

> Veja também a documentação detalhada em [docs/arquitetura.md](docs/arquitetura.md) e a justificativa da escolha dos bancos de dados em [docs/justificativa-bancos.pdf](docs/justificativa-bancos.pdf).

---

## Requisitos Atendidos

- **Autenticação e Autorização (RBAC com JWT):** Perfis `GestorONG` e `Doador`.
- **Gestão de Campanhas (`GestorONG`):** Criar/editar campanhas; valida `DataFim` não no passado e `MetaFinanceira > 0`.
- **Cadastro de Doador (Público):** E-mail único, validação de CPF (formato e dígitos verificadores) e senha com hash **BCrypt**.
- **Painel de Transparência (Público):** Lista apenas campanhas `Ativa` com `Titulo`, `MetaFinanceira` e `ValorTotalArrecadado` (disponível via API e Front-end HTML).
- **Processo de Doação Assíncrono (`Doador`):** Bloqueia campanhas `Concluida`/`Cancelada`; a API **não** altera o total arrecadado diretamente — publica `DoacaoRecebidaEvent` no RabbitMQ e o `Worker` atualiza o PostgreSQL e grava o histórico no MongoDB.
- **Orquestração Kubernetes:** Manifestos completos em `k8s/` (`Namespace`, `ConfigMap`, `Secret`, `Deployments`, `Services`).
- **Observabilidade:** Endpoints `/health` e `/metrics` em ambos os microsserviços + **Prometheus**, **Grafana** (dashboard pré-provisionado) e **Zabbix**.
- **CI/CD (GitHub Actions):** Build `.NET`, execução dos testes unitários (`xUnit`) e build das imagens Docker a cada push na branch `main`.

---

## Pré-requisitos para Execução Local

- [Docker Desktop](https://www.docker.com/products/docker-desktop/) com **Kubernetes habilitado** (ou Kind / Minikube)
- `kubectl` CLI
- [.NET 8 SDK](https://dotnet.microsoft.com/download) (opcional, apenas para rodar build/testes fora do Docker)

---

## Como Subir Localmente no Kubernetes (Passo a Passo)

### 1. Clonar o repositório
```bash
git clone https://github.com/rodrigosiqsilva/HackathonFiap.git
cd HackathonFiap
```

### 2. Gerar as imagens Docker dos microsserviços localmente
```bash
docker build -t conexao-solidaria-api:latest -f src/ConexaoSolidaria.Api/Dockerfile .
docker build -t conexao-solidaria-worker:latest -f src/ConexaoSolidaria.Worker/Dockerfile .
```

### 3. Aplicar os manifestos no cluster Kubernetes
```bash
kubectl apply -f k8s/00-namespace.yaml
kubectl apply -f k8s/01-config-and-secrets.yaml
kubectl apply -f k8s/02-infra-data-broker.yaml
kubectl apply -f k8s/03-applications.yaml
kubectl apply -f k8s/04-observability.yaml
```

### 4. Verificar os pods rodando
```bash
kubectl get pods -n conexao-solidaria
kubectl get services -n conexao-solidaria
```

Aguarde todos os pods ficarem com status `Running` e `READY 1/1`.

### 5. Acessar a aplicação e ferramentas (Kubernetes LoadBalancer)

| Serviço | URL | Credenciais padrão |
|---|---|---|
| **Painel Web (Front-end)** | http://localhost:8080 | Público / Contas abaixo |
| **Swagger UI (API)** | http://localhost:8080/swagger | JWT via `/api/auth/login` |
| **Health / Metrics API** | http://localhost:8080/health e `/metrics` | Público |
| **RabbitMQ Management** | http://localhost:15672 | `guest` / `guest` |
| **Grafana (Dashboard)** | http://localhost:3000 | `admin` / `admin` |
| **Prometheus** | http://localhost:9090 | — |

> **Dica (Minikube/Kind):** caso use Minikube ou Kind onde `LoadBalancer` não exponha automaticamente em `localhost`, utilize `kubectl port-forward -n conexao-solidaria svc/api 8080:8080`, `svc/rabbitmq 15672:15672` e `svc/grafana 3000:3000`.

### Para remover do cluster
```bash
kubectl delete namespace conexao-solidaria
```

---

## Alternativa Rápida com Docker Compose

```bash
docker compose up --build -d
```

- **Front-end / API:** http://localhost:8080 e http://localhost:8080/swagger
- **RabbitMQ UI:** http://localhost:15672 (`guest` / `guest`)
- **Grafana:** http://localhost:3000 (`admin` / `admin`)
- **Prometheus:** http://localhost:9090

---

## Contas de Demonstração (Seed Automático)

Ao iniciar, a API cria automaticamente as tabelas no PostgreSQL e dois usuários de teste:

| Perfil (Role) | E-mail | Senha |
|---|---|---|
| `GestorONG` | `gestor@esperancasolidaria.org` | `Gestor@123` |
| `Doador` | `doador@esperancasolidaria.org` | `Doador@123` |

---

## Principais Endpoints da API

- `POST /api/auth/login` — Autenticação e geração do Token JWT
- `POST /api/auth/registrar-doador` — Cadastro público de Doador (CPF + BCrypt)
- `GET /api/campanhas/transparencia` — Painel público (apenas campanhas `Ativa`)
- `GET /api/campanhas` — Listagem completa (`GestorONG`)
- `POST /api/campanhas` — Criar campanha (`GestorONG`)
- `PUT /api/campanhas/{id}` — Editar campanha (`GestorONG`)
- `POST /api/doacoes` — Enviar intenção de doação (`Doador` -> publica no RabbitMQ e retorna `202 Accepted`)
- `GET /api/doacoes/minhas` — Histórico de doações processadas no MongoDB (`Doador`)
- `GET /health` e `GET /metrics` — Saúde e métricas Prometheus

---

## Testes Unitários (xUnit)

```bash
dotnet test ConexaoSolidaria.sln --verbosity normal
```
