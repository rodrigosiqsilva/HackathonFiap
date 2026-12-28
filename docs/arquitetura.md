# Arquitetura — Plataforma Conexão Solidária

## 1. Visão Geral

A solução **Conexão Solidária** foi projetada com foco em **desacoplamento, escalabilidade, resiliência e observabilidade**, atendendo aos requisitos da ONG Esperança Solidária:

- **2 Microsserviços distintos em .NET 8:**
  1. `ConexaoSolidaria.Api`: responsável pela camada HTTP/REST, autenticação JWT/RBAC, gestão de campanhas, cadastro de doadores, painel de transparência (API + Front-end estático) e publicação assíncrona de intenções de doação.
  2. `ConexaoSolidaria.Worker`: serviço consumidor assíncrono que escuta a fila `doacoes.recebidas` no RabbitMQ, valida a regra de negócio da campanha, grava o documento de auditoria da doação no **MongoDB** e atualiza o saldo consolidado (`ValorTotalArrecadado`) no **PostgreSQL**.
- **Persistência Poliglota:**
  - **PostgreSQL (Banco X):** dados relacionais e transacionais (`usuarios` e `campanhas`).
  - **MongoDB (Banco Y):** histórico de doações e auditoria de eventos processados (`doacoes`).
- **Mensageria Assíncrona:** **RabbitMQ** com exchange durável (`conexao.solidaria.events`) e fila durável (`doacoes.recebidas`) + confirmação manual (`BasicAck` / `BasicNack`).
- **Observabilidade:** Endpoints `/health` e `/metrics` expostos por ambos os serviços, coletados pelo **Prometheus**, visualizados em dashboard pré-provisionado no **Grafana**, acompanhados pela stack **Zabbix Server + Zabbix Agent 2** no cluster.

---

## 2. Diagrama de Arquitetura

```mermaid
flowchart TB
    subgraph Clients["Clientes"]
        SW["Swagger / Postman"]
        FE["Front-end HTML (Painel de Transparência)"]
    end

    subgraph K8s["Cluster Kubernetes (Namespace: conexao-solidaria)"]
        subgraph Microservices["Microsserviços .NET 8"]
            API["ConexaoSolidaria.Api\n(2 réplicas | :8080)\nJWT/RBAC + /health + /metrics"]
            WORKER["ConexaoSolidaria.Worker\n(1 réplica | :8081)\nConsumer + /health + /metrics"]
        end

        subgraph Messaging["Mensageria"]
            RMQ["RabbitMQ 3.13\nExchange: conexao.solidaria.events\nQueue: doacoes.recebidas\nUI :15672"]
        end

        subgraph Databases["Bancos de Dados (Persistência Poliglota)"]
            PG[("PostgreSQL 16\n(Banco X - Relacional)\nusuarios, campanhas")]
            MONGO[("MongoDB 7\n(Banco Y - NoSQL)\ndoacoes (auditoria)")]
        end

        subgraph Observability["Observabilidade"]
            PROM["Prometheus\nScrape /metrics (5s)"]
            GRAF["Grafana\nDashboard Tempo Real"]
            ZBX["Zabbix Server + Agent 2\nMonitoramento Cluster"]
        end
    end

    SW --> API
    FE --> API
    API -->|CRUD Usuários & Campanhas| PG
    API -->|Consulta Histórico| MONGO
    API -->|Publica DoacaoRecebidaEvent| RMQ
    RMQ -->|Consome DoacaoRecebidaEvent| WORKER
    WORKER -->|Atualiza ValorTotalArrecadado| PG
    WORKER -->|Grava DoacaoRegistro| MONGO

    PROM -->|Scrape :8080/metrics| API
    PROM -->|Scrape :8081/metrics| WORKER
    GRAF -->|Datasource| PROM
    ZBX -.->|Health / Host Metrics| API
```

---

## 3. Fluxo Assíncrono de Doação (Sequência)

```mermaid
sequenceDiagram
    actor Doador
    participant API as ConexaoSolidaria.Api
    participant PG as PostgreSQL
    participant RMQ as RabbitMQ
    participant Worker as ConexaoSolidaria.Worker
    participant Mongo as MongoDB

    Doador->>API: POST /api/doacoes (JWT Doador, IdCampanha, ValorDoacao)
    API->>PG: Consulta campanha (valida se Status == Ativa)
    API->>RMQ: Publica DoacaoRecebidaEvent (doacoes.recebidas)
    API-->>Doador: 202 Accepted (EmProcessamento)
    Note over API,PG: API NÃO atualiza ValorTotalArrecadado diretamente!
    RMQ->>Worker: Entrega DoacaoRecebidaEvent
    Worker->>PG: Atualiza ValorTotalArrecadado += ValorDoacao
    Worker->>Mongo: Insere DoacaoRegistro (auditoria)
    Worker->>RMQ: BasicAck
    Doador->>API: GET /api/campanhas/transparencia
    API->>PG: Consulta campanhas Ativas
    API-->>Doador: Retorna ValorTotalArrecadado atualizado!
```
