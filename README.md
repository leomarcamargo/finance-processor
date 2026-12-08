# Finance Processor

[![.NET](https://img.shields.io/badge/.NET-11-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Aspire](https://img.shields.io/badge/Aspire-13-6C3FC5)](https://learn.microsoft.com/dotnet/aspire/)
[![Blazor](https://img.shields.io/badge/Blazor-Web%20App-512BD4?logo=blazor)](https://learn.microsoft.com/aspnet/core/blazor/)
[![Kafka](https://img.shields.io/badge/Apache%20Kafka-event%20driven-231F20?logo=apachekafka)](https://kafka.apache.org/)
[![Tests](https://img.shields.io/badge/tests-xUnit%20v3-5E2D79)](https://xunit.net/)

A distributed system that ingests **CNAB** bank files (the fixed-width format used by Brazilian banks), validates every record, and imports the transactions **asynchronously** through Apache Kafka. A Blazor front-end lets the user upload files, follow the import history, and browse the imported transactions and their totals.

The whole solution is orchestrated by **.NET Aspire**: one command starts the API, the worker, the web application, and their infrastructure (SQL Server, Kafka, and Azure Blob Storage emulated with Azurite), with distributed tracing, metrics, and logs in the Aspire Dashboard.

## Table of contents

- [Highlights](#highlights)
- [Architecture](#architecture)
- [How a file is processed](#how-a-file-is-processed)
- [Technology stack](#technology-stack)
- [Getting started](#getting-started)
- [Project structure](#project-structure)
- [REST API](#rest-api)
- [CNAB file format](#cnab-file-format)
- [Testing](#testing)
- [Further reading](#further-reading)

## Highlights

- **Asynchronous ingestion**: the upload returns as soon as the file is validated and stored; the import happens in a background worker fed by Kafka, so a large file never blocks the user.
- **Fail-fast validation**: every line is checked (length, type, date, amount, CPF, card, time, store owner, and store name) before anything is stored, and the user gets the list of invalid lines with the field that failed.
- **Integrity**: each file gets a SHA-256 hash, stored with its metadata.
- **Clean, layered architecture**: domain, application, and infrastructure are separated, and the infrastructure (storage and messaging) sits behind abstractions, so a provider can be replaced without touching the business code.
- **Cloud-native by default**: service discovery, resilience (retries, timeouts, and circuit breaker), health checks, and OpenTelemetry come from a shared `ServiceDefaults` project.
- **Versioned, documented API**: minimal APIs under `/api/v1`, described with OpenAPI and browsable in Swagger UI.
- **Integration tests on the real topology**: the tests start the whole distributed application with `Aspire.Hosting.Testing` and call the API over HTTP.

## Architecture

The solution follows a layered (Clean Architecture) design and is split into three deployable applications plus the infrastructure they depend on.

![C4 level 2 - Containers](./docs/architecture/c4-2-containers.png)

| Application | Type | Responsibility |
|---|---|---|
| **Finance Processor Web** | Blazor Web App (interactive server) | Dashboard, file upload, import history, and transaction list. Talks only to the API. |
| **Finance Processor API** | ASP.NET Core minimal API | Validates and stores uploaded files, publishes import requests, and serves the read endpoints. |
| **Data Importer Worker** | .NET Worker Service | Consumes import requests from Kafka, parses the file, and persists the transactions. |

| Infrastructure | Used for |
|---|---|
| **SQL Server** | File metadata and imported transactions (Entity Framework Core). |
| **Azure Blob Storage** (Azurite locally) | The original CNAB files. |
| **Apache Kafka** | The `app.finance-processor.import-data` topic that decouples the upload from the import. |
| **Aspire Dashboard** | Traces, metrics, and structured logs of every application. |

The full set of views (C4 context, containers, and components, plus the local runtime view orchestrated by Aspire) is in [docs/architecture](./docs/architecture/README.md). The detailed description of each layer and the sequence diagrams of every flow are in [docs/README.md](./docs/README.md).

## How a file is processed

```mermaid
sequenceDiagram
    autonumber
    actor User
    participant Web as Web (Blazor)
    participant API
    participant Blob as Blob Storage
    participant DB as SQL Server
    participant Kafka
    participant Worker as Data Importer Worker

    User->>Web: Select a CNAB file
    Web->>API: POST /api/v1/file-upload/upload
    API->>API: Validate every line
    alt File is invalid
        API-->>Web: 400 Problem Details with the invalid lines
    else File is valid
        API->>Blob: Store the original file
        API->>DB: Save the file metadata (name, size, SHA-256)
        API->>Kafka: Publish ImportData(fileUploadId)
        API-->>Web: 200 OK (upload id)
    end
    Kafka-->>Worker: ImportData(fileUploadId)
    Worker->>DB: Load the file metadata
    Worker->>Blob: Download the file
    Worker->>Worker: Parse lines and apply the sign of each type
    Worker->>DB: Insert the transactions
```

## Technology stack

| Area | Technology |
|---|---|
| Runtime | .NET 11, C# 15 |
| Orchestration | .NET Aspire 13 (AppHost, ServiceDefaults, Aspire Dashboard) |
| API | ASP.NET Core minimal APIs, Asp.Versioning, Problem Details, Swagger / OpenAPI (Swashbuckle) |
| Front-end | Blazor Web App with interactive server rendering, custom design system (no CSS framework) |
| Messaging | Apache Kafka (Confluent.Kafka) |
| Data | SQL Server, Entity Framework Core 11 with migrations and an audit interceptor |
| Storage | Azure Blob Storage (Azurite emulator in development) |
| Resilience | Microsoft.Extensions.Http.Resilience (Polly) |
| Observability | OpenTelemetry (traces, metrics, and logs over OTLP) |
| Tests | xUnit v3 on Microsoft.Testing.Platform, Aspire.Hosting.Testing |

## Getting started

### Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (or another OCI runtime) for SQL Server, Kafka, and Azurite
- Optional: Visual Studio 2026, JetBrains Rider, or Visual Studio Code with the C# Dev Kit

> Aspire 13 no longer needs a workload: the AppHost SDK is restored from NuGet like any other package.

### Run

```bash
git clone https://github.com/leomarcamargo/finance-processor.git
cd finance-processor
dotnet run --project src/FinanceProcessor.AppHost
```

The console prints the URL of the **Aspire Dashboard**. From it you can open every resource:

| Resource | What you get |
|---|---|
| `web` | The Finance Processor web application |
| `api` | The REST API; Swagger UI at `/swagger` |
| `worker-data-importer` | Logs and traces of the import worker |
| `kafka` / `kafka-ui` | The broker and its web UI |
| `sql-server` / `database` | SQL Server and the application database |
| `storage` / `blobs` | Azurite and the blob container with the uploaded files |

The API applies the Entity Framework Core migrations on startup, so the database is ready on the first run. SQL Server and Azurite run as persistent containers, so the data survives a restart of the AppHost.

### Try it

1. Open the web application and go to **Upload file**.
2. Upload [`samples/CNAB.txt`](./samples/CNAB.txt), a valid file with 21 transactions (see the [format](#cnab-file-format) below).
3. Open **Files** to see the upload with its size and SHA-256 hash, and **Transactions** to see the imported records a moment later.

## Project structure

```
finance-processor
├── src
│   ├── FinanceProcessor.AppHost                                  # Aspire orchestration (resources and dependencies)
│   ├── FinanceProcessor.ServiceDefaults                          # OpenTelemetry, health checks, resilience, service discovery
│   ├── FinanceProcessor.Web                                      # Blazor Web App (front-end)
│   ├── FinanceProcessor.API                                      # Minimal API (upload and read endpoints)
│   ├── FinanceProcessor.Worker.DataImporter                      # Background worker (Kafka consumer)
│   ├── FinanceProcessor.Application                              # CNAB validation and parsing, DTOs
│   ├── FinanceProcessor.Domain                                   # Entities, enums, repository contracts
│   ├── FinanceProcessor.Infrastructure.Core                      # Storage and messaging abstractions
│   ├── FinanceProcessor.Infrastructure.Data                      # EF Core context, configurations, migrations, repositories
│   ├── FinanceProcessor.Infrastructure.CrossCutting.Kafka        # Kafka messaging provider
│   └── FinanceProcessor.Infrastructure.CrossCutting.StorageAccount # Azure Blob Storage provider
├── samples                                                       # Sample CNAB file
├── test
│   └── FinanceProcessor.Tests                                    # Unit and integration tests (xUnit v3)
└── docs                                                          # Architecture views (C4, runtime) and functional flows
```

## REST API

All endpoints are versioned under `/api/v1` and return JSON. Errors follow [RFC 9457 Problem Details](https://www.rfc-editor.org/rfc/rfc9457).

| Method | Route | Description |
|---|---|---|
| `POST` | `/api/v1/file-upload/upload` | Uploads a CNAB file (`multipart/form-data`, field `file`, `.txt`, up to 10 MB). Returns `400` with the invalid lines when validation fails. |
| `GET` | `/api/v1/file-upload?page=1&pageSize=10` | Paginated list of uploaded files. |
| `GET` | `/api/v1/file-upload/status/{id}` | Details of one upload (name, size, SHA-256, date). |
| `GET` | `/api/v1/transactions?page=1&pageSize=10` | Paginated transactions, most recent first, with the total amount of all transactions. |
| `GET` | `/api/v1/dashboard/stats` | Number of files and transactions, total amount, and date of the last upload. |

The page size is limited to 100. The full contract is in Swagger UI at `/swagger` on the API.

## CNAB file format

Each line of the file is one transaction with fixed-width fields (positions are 1-based):

| Field | Start | End | Length | Description |
|---|---|---|---|---|
| Type | 1 | 1 | 1 | Transaction type (see below) |
| Date | 2 | 9 | 8 | Date of the transaction (`YYYYMMDD`) |
| Amount | 10 | 19 | 10 | Amount in cents (divided by 100 on import) |
| CPF | 20 | 30 | 11 | Taxpayer ID of the beneficiary |
| Card | 31 | 42 | 12 | Card used in the transaction |
| Time | 43 | 48 | 6 | Time of the transaction (`HHMMSS`) |
| Store owner | 49 | 62 | 14 | Name of the store owner |
| Store name | 63 | 81 | 19 | Name of the store |

| Type | Description | Nature | Sign |
|---|---|---|---|
| 1 | Debit | Income | + |
| 2 | Bank slip (boleto) | Expense | − |
| 3 | Financing | Expense | − |
| 4 | Credit | Income | + |
| 5 | Loan receipt | Income | + |
| 6 | Sales | Income | + |
| 7 | TED receipt | Income | + |
| 8 | DOC receipt | Income | + |
| 9 | Rent | Expense | − |

Example line (more in [`samples/CNAB.txt`](./samples/CNAB.txt)):

```
3201903010000014200096206760174753****3153153453JOAO MACEDO   BAR DO JOAO
```

## Testing

| Suite | What it covers | Needs Docker |
|---|---|---|
| **Unit** | CNAB validation and parsing: every field rule, line counting, and the mapping of each field. | No |
| **Integration** | Starts the complete distributed application (API, worker, web, SQL Server, Kafka, and Azurite) with `Aspire.Hosting.Testing`, waits for the API to be healthy, and exercises its endpoints over HTTP, including valid and invalid uploads. | Yes |

```bash
# Everything
dotnet test

# Only one suite
dotnet test --project test/FinanceProcessor.Tests -- --filter-trait "Category=Unit"
dotnet test --project test/FinanceProcessor.Tests -- --filter-trait "Category=Integration"
```

The tests use xUnit v3 and run on Microsoft.Testing.Platform, which is enabled for `dotnet test` in [`global.json`](./global.json).

## Further reading

- [Architecture views (C4 and local runtime)](./docs/architecture/README.md)
- [Architecture and functional flows](./docs/README.md)
- [.NET Aspire](https://learn.microsoft.com/dotnet/aspire/) and [Aspire testing](https://learn.microsoft.com/dotnet/aspire/testing/overview)
- [Blazor](https://learn.microsoft.com/aspnet/core/blazor/)
- [Entity Framework Core](https://learn.microsoft.com/ef/core/)
- [xUnit v3](https://xunit.net/docs/getting-started/v3/whats-new)
