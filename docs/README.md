# Arquitetura do Projeto FinanceProcessor

Este projeto foi desenvolvido com arquitetura em camadas seguindo princípios de Clean Architecture. A aplicação processa arquivos CNAB de forma assíncrona, separando as operações de upload (API) do processamento em background (Worker).

## Camadas da Aplicação

- **FinanceProcessor.API**:  
  Camada de interface que expõe endpoints RESTful para upload de arquivos, listagem de transações e consulta de estatísticas. Utiliza ASP.NET Core para gerenciar requisições HTTP.

- **FinanceProcessor.Web**:  
  Aplicação frontend construída com Blazor InteractiveServer, fornecendo interface moderna para usuários interagirem com o sistema, visualizar dados e realizar uploads.

- **FinanceProcessor.Application**:  
  Contém a lógica de aplicação, validação de arquivos CNAB, parsing de dados e mapeamento de DTOs. Orquestra a comunicação entre API e domínio.

- **FinanceProcessor.Domain**:  
  Define entidades, enums e abstrações que representam conceitos do negócio. Implementa as regras de domínio e repositórios.

- **FinanceProcessor.Infrastructure.Core**:  
  Fornece abstrações para armazenamento e mensageria. Define interfaces para storage provider e message broker.

- **FinanceProcessor.Infrastructure.Data**:  
  Implementa acesso ao banco de dados via Entity Framework Core, incluindo configurações, migrations e repositórios concretos.

- **FinanceProcessor.Infrastructure.CrossCutting.Kafka**:  
  Implementa integração com Apache Kafka para processamento assíncrono de mensagens.

- **FinanceProcessor.Worker.DataImporter**:  
  Worker background que consome mensagens de fila Kafka, processa arquivos CNAB e persiste transações no banco de dados.


# Fluxos Funcionais

## 1. Upload de Arquivo CNAB

**Descrição**: Usuário faz upload de arquivo CNAB através da web. A API valida, armazena e publica mensagem para processamento assíncrono.

```mermaid
sequenceDiagram
    participant Web as Web
    participant API as API
    participant Storage as Storage
    participant DB as DB
    participant Kafka as Kafka

    Web->>API: POST /file-upload
    API->>Storage: Salvar arquivo
    API->>DB: Inserir metadados
    API->>Kafka: Publicar ImportData
    API-->>Web: HTTP 200
```

**Fluxo**:
1. Usuário faz upload de arquivo CNAB.
2. API valida formato e tamanho.
3. API armazena arquivo no Storage.
4. API insere metadados no banco de dados.
5. API publica mensagem no Kafka para processamento.
6. API retorna sucesso ao usuário.

---

## 2. Processamento de Arquivo CNAB

**Descrição**: Worker consome mensagem da fila, processa arquivo CNAB, aplica sinais e persiste transações no banco.

```mermaid
sequenceDiagram
    participant Kafka as Kafka
    participant Worker as Worker
    participant Storage as Storage
    participant DB as DB

    Kafka->>Worker: Consumir ImportData
    Worker->>Storage: Download arquivo
    Worker->>Worker: Parse e validação
    Worker->>Worker: Aplicar sinais
    Worker->>DB: Inserir transações
    DB-->>Worker: Confirmar
```

**Fluxo**:
1. Worker consome mensagem da fila Kafka.
2. Worker faz download do arquivo do Storage.
3. Worker realiza parse e validação das linhas.
4. Worker aplica regra de sinal (entrada/saída) conforme tipo.
5. Worker insere lote de transações no banco.
6. Worker registra sucesso em logs.

---

## 3. Listagem de Transações

**Descrição**: API retorna transações paginadas com cálculo do total de todas as transações.

```mermaid
sequenceDiagram
    participant Web as Web
    participant API as API
    participant DB as DB

    Web->>API: GET /transactions
    API->>DB: Consultar página
    API->>DB: Calcular total
    API-->>Web: HTTP 200
```

**Fluxo**:
1. Web requisita transações da página especificada.
2. API consulta transações da página no banco.
3. API calcula soma total de todas as transações.
4. API retorna resposta com itens e total.

---

## 4. Dashboard de Estatísticas

**Descrição**: API fornece métricas agregadas do sistema.

```mermaid
sequenceDiagram
    participant Web as Web
    participant API as API
    participant DB as DB

    Web->>API: GET /dashboard/stats
    API->>DB: Consultar métricas
    API-->>Web: HTTP 200
```

**Fluxo**:
1. Web requisita estatísticas do dashboard.
2. API consulta métricas agregadas no banco.
3. API retorna dados do dashboard (arquivos, transações, total, último upload).

