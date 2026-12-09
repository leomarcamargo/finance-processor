# Finance Processor

[![.NET](https://img.shields.io/badge/.NET-11-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![Aspire](https://img.shields.io/badge/Aspire-17-6C3FC5)](https://learn.microsoft.com/dotnet/aspire/)
[![Blazor](https://img.shields.io/badge/Blazor-Web%20App-512BD4?logo=blazor)](https://learn.microsoft.com/aspnet/core/blazor/)
[![Kafka](https://img.shields.io/badge/Apache%20Kafka-3%20partitions-231F20?logo=apachekafka)](https://kafka.apache.org/)
[![Tests](https://img.shields.io/badge/tests-xUnit%20v3-5E2D79)](https://xunit.net/)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](./LICENSE)

Finance Processor imports CNAB files, the fixed-width text format Brazilian banks use to send card transactions to merchants. You upload a file in the web application, the API validates every line and stores it, and a worker imports the transactions in the background through Kafka. The web application then shows each file with its import status, and the transactions with their totals.

It started as a technical challenge for a job application. Since then it has been rebuilt around the parts that matter in a real system of this kind: a pipeline that neither loses nor duplicates money when something fails halfway, and enough observability to find out what happened to a given file.

- [Architecture](#architecture)
- [What happens when something fails](#what-happens-when-something-fails)
- [Running it](#running-it)
- [Project structure](#project-structure)
- [REST API](#rest-api)
- [CNAB file format](#cnab-file-format)
- [Tests](#tests)
- [Further reading](#further-reading)
- [License](#license)

## Architecture

Everything runs locally under Aspire. One `dotnet run` starts the three .NET applications and the containers they need, in the right order, and sends their traces, metrics, and logs to the Aspire Dashboard.

![Architecture](./docs/architecture/architecture.png)

| Application | What it does |
|---|---|
| **Web** (Blazor, interactive server) | Upload page, file history with the import status, transaction list, and dashboard. It only talks to the API. |
| **API** (ASP.NET Core minimal API) | Validates uploads, rejects a file that was already uploaded, stores the file, and publishes an import request. Also serves the read endpoints. |
| **Data Importer** (worker service) | Consumes the import requests, checks and parses each file, and saves its transactions. |

The upload and the import are separate on purpose. The API answers `202 Accepted` as soon as the file is stored, so a large file never holds the request, and the worker can be restarted or scaled without touching the API. The topic has 3 partitions and the messages are keyed by upload id, so up to three workers import in parallel.

The C4 diagrams (context, containers, and the components of each application) are in [docs/architecture](./docs/architecture/README.md), and the layers and flows are described in [docs/README.md](./docs/README.md).

### Stack

.NET 11 and C# 15, Aspire 17, ASP.NET Core minimal APIs with API versioning and Swagger, Blazor with a small hand-written stylesheet, Entity Framework Core 11 on SQL Server, Azure Blob Storage (Azurite locally), Kafka through Confluent.Kafka, Polly for retries, OpenTelemetry, and xUnit v3 on Microsoft.Testing.Platform.

## What happens when something fails

Moving a file from the API to the worker crosses three systems (blob storage, SQL Server, and Kafka), and any of them can fail between two steps. The import is built on at-least-once delivery with an idempotent consumer: a request may arrive more than once, but a file is imported once.

| Situation | Behavior |
|---|---|
| The same file is uploaded twice, even at the same moment | The second upload gets `409 Conflict`. The SHA-256 of the content has a unique index. |
| Kafka is down during an upload | The upload is still accepted. The upload row works as an outbox: a background job in the API publishes the request when Kafka is back. |
| The worker stops after saving but before committing the offset | Kafka delivers the message again. The file is already `Imported`, so the worker skips it. |
| The database or the storage fails during an import | The worker retries with exponential backoff, each attempt with a new `DbContext`. If it still fails, the file is marked `Failed` with the reason. |
| The file is invalid, or changed in storage after the upload | The file is marked `Failed` right away, without retries. |

The transactions of a file and its `Imported` status are saved in the same database transaction, and (upload, line number) is unique, so a file is never half imported or imported twice.

Each upload also carries a correlation id from the browser to the worker. The web application sends it in `x-correlation-id`, the API stores it with the upload and passes it on in a Kafka message header, and both applications add it to their logs. The file details page shows it, so you can search for everything related to one upload.

## Running it

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0) and Docker (or another OCI runtime).

```bash
git clone https://github.com/leomarcamargo/finance-processor.git
cd finance-processor
dotnet run --project src/FinanceProcessor.AppHost
```

The console prints the address of the Aspire Dashboard, where you can open every resource: the web application (`web`), the API with Swagger UI at `/swagger` (`api`), the worker logs (`worker-data-importer`), Kafka UI (`kafka-ui`), SQL Server, and Azurite. The API applies the database migrations on startup, and SQL Server and Azurite keep their data between runs.

To try it, upload [`samples/CNAB.txt`](./samples/CNAB.txt) on the **Upload file** page. The details page refreshes until the file is imported, then shows the number of transactions and the net amount. Uploading the same file again shows the duplicate check.

## Project structure

```
finance-processor
├── src
│   ├── FinanceProcessor.AppHost                                  # Aspire application model
│   ├── FinanceProcessor.ServiceDefaults                          # OpenTelemetry, health checks, HTTP resilience, service discovery
│   ├── FinanceProcessor.Web                                      # Blazor front-end
│   ├── FinanceProcessor.API                                      # Minimal API, outbox publisher
│   ├── FinanceProcessor.Worker.DataImporter                      # Kafka consumer that imports the files
│   ├── FinanceProcessor.Contracts                                # Public DTOs shared by the API and the web application
│   ├── FinanceProcessor.Application                              # CNAB decoding, validation and parsing, mappings
│   ├── FinanceProcessor.Domain                                   # Entities and business rules, repository contracts
│   ├── FinanceProcessor.Infrastructure.Core                      # Storage and messaging abstractions, correlation id
│   ├── FinanceProcessor.Infrastructure.Data                      # EF Core context, migrations, repositories, unit of work
│   ├── FinanceProcessor.Infrastructure.CrossCutting.Kafka        # Producer, consumer, topic creation, health check
│   └── FinanceProcessor.Infrastructure.CrossCutting.StorageAccount # Azure Blob Storage
├── samples                                                       # A valid CNAB file
├── test
│   └── FinanceProcessor.Tests                                    # Unit and integration tests
└── docs                                                          # Architecture, flows, and diagrams
```

## REST API

The endpoints live under `/api/v1`, and errors use [Problem Details](https://www.rfc-editor.org/rfc/rfc9457). Swagger UI is available at `/swagger`.

| Method | Route | Description |
|---|---|---|
| `POST` | `/api/v1/files` | Uploads a `.txt` file of up to 10 MB (`multipart/form-data`, field `file`). Returns `202` with the location of the new file, `400` with the first 100 validation errors and their total, or `409` when the same content was already uploaded. |
| `GET` | `/api/v1/files` | Files, most recent first, with their import status. |
| `GET` | `/api/v1/files/{id}` | One file: status (`Pending`, `Processing`, `Imported`, `Failed`), number of transactions, net amount, failure reason, and correlation id. |
| `GET` | `/api/v1/transactions` | Transactions, most recent first, with the file and line each one came from, plus their total amount. `fileId` narrows the list, and the total, to one file. |
| `GET` | `/api/v1/dashboard/stats` | Number of files and transactions, total amount, and date of the last upload. |

The list endpoints take `page` (1 to 1,000,000) and `pageSize` (1 to 100). Dates are returned with their offset, in UTC. The API also answers `/health` (database and Kafka) and `/alive`.

## CNAB file format

Each line is one transaction of 81 characters (positions are 1-based):

| Field | Positions | Description |
|---|---|---|
| Type | 1 | Transaction type, from the table below |
| Date | 2–9 | `YYYYMMDD` |
| Amount | 10–19 | In cents |
| CPF | 20–30 | Taxpayer ID of the beneficiary |
| Card | 31–42 | Card used in the transaction |
| Time | 43–48 | `HHMMSS` |
| Store owner | 49–62 | Name of the store owner |
| Store name | 63–81 | Name of the store |

| Type | Description | Sign |
|---|---|---|
| 1 | Debit | + |
| 2 | Bank slip (boleto) | − |
| 3 | Financing | − |
| 4 | Credit | + |
| 5 | Loan receipt | + |
| 6 | Sales | + |
| 7 | TED receipt | + |
| 8 | DOC receipt | + |
| 9 | Rent | − |

The trailing spaces of the store name can be left out. Numeric fields must contain only digits, the amount must be greater than zero, and the date must fall between 1900 and next year. Blank lines are only accepted at the end of the file. The file can be UTF-8, with or without a byte order mark, or ISO-8859-1, which is what many bank systems still produce.

```
3201903010000014200096206760174753****3153153453JOAO MACEDO   BAR DO JOAO
```

The CPFs, cards, and names in [`samples/CNAB.txt`](./samples/CNAB.txt) are fictitious.

## Tests

```bash
dotnet test
dotnet test --project test/FinanceProcessor.Tests -- --filter-trait "Category=Unit"
dotnet test --project test/FinanceProcessor.Tests -- --filter-trait "Category=Integration"
```

The unit tests cover the parser (including encodings and culture), the domain rules, and how the worker and the outbox handle failures: transient and permanent errors, redelivered and malformed messages, and Kafka being down. They also check that the HTTP client never retries an upload. The integration tests need Docker. They start the whole application with `Aspire.Hosting.Testing` and follow an upload until its transactions are imported, along with duplicate uploads, a message delivered twice, the correlation id, and the validation errors.

## Further reading

- [Architecture diagrams](./docs/architecture/README.md)
- [Layers and flows](./docs/README.md)
- [Aspire](https://learn.microsoft.com/dotnet/aspire/) and [testing with Aspire](https://learn.microsoft.com/dotnet/aspire/testing/overview)
- [Entity Framework Core](https://learn.microsoft.com/ef/core/)
- [xUnit v3](https://xunit.net/docs/getting-started/v3/whats-new)

## License

Released under the [MIT License](./LICENSE).
