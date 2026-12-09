# Layers and flows

How the code is organized, and what each flow does step by step. The [main README](../README.md) has the overview and how to run it; the diagrams are in [architecture](./architecture/README.md).

## Layers

The projects follow a layered design in the spirit of Clean Architecture: dependencies point inward, the domain does not know about frameworks, and the database, the blob storage, and Kafka sit behind interfaces declared in the inner projects.

| Project | Responsibility |
|---|---|
| `FinanceProcessor.Domain` | `FileUpload` and its life cycle, `Transaction`, the sign of each `TransactionType`, repository and unit of work interfaces. No dependencies. |
| `FinanceProcessor.Contracts` | The DTOs of the public API, shared with the web application. No dependencies. |
| `FinanceProcessor.Application` | CNAB decoding, validation, and parsing; the file hash; paging rules; mappings from the domain to the contracts. |
| `FinanceProcessor.Infrastructure.Core` | Storage and messaging interfaces, message contracts and headers, topic names, and the correlation id. |
| `FinanceProcessor.Infrastructure.Data` | EF Core context, configurations (unique indexes, row version), migrations, repositories, and the unit of work. |
| `FinanceProcessor.Infrastructure.CrossCutting.Kafka` | Producer, consumer, topic creation, and the Kafka health check. |
| `FinanceProcessor.Infrastructure.CrossCutting.StorageAccount` | Azure Blob Storage implementation of the storage interface. |
| `FinanceProcessor.API` | Endpoints, the correlation id middleware, the outbox publisher, and upload metrics. |
| `FinanceProcessor.Worker.DataImporter` | The consumer loop, the message processor with its retries, the importer, and import metrics. |
| `FinanceProcessor.Web` | Blazor pages and a typed client for the API. It references only `Contracts`. |
| `FinanceProcessor.ServiceDefaults` | OpenTelemetry, health checks, HTTP resilience, service discovery, and the validation of service lifetimes. |
| `FinanceProcessor.AppHost` | The Aspire application model: resources, references, and start order. |

The API and the worker are the composition roots; they reference the infrastructure projects only to register them.

### Service lifetimes

A service gets its lifetime from what it is, not from the application that uses it. The `DbContext`, the repositories, and the unit of work are scoped. The storage provider, the CNAB service, `TimeProvider`, and the Kafka producer and consumer are singletons. What differs between the two hosts is who creates the scope: ASP.NET Core creates one per request in the API, and the worker creates one per import attempt with `IServiceScopeFactory`.

All hosts validate the lifetimes at startup in every environment (`ValidateScopes` and `ValidateOnBuild`), so a singleton that captures a scoped service stops the application instead of failing later.

## Data model

| Entity | Fields | Notes |
|---|---|---|
| `FileUpload` | `Id`, `FileName`, `BlobPath`, `FileSizeBytes`, `FileHash`, `UploadedAt`, `CorrelationId`, `Status`, `PublishedAt`, `ProcessedAt`, `TransactionCount`, `NetAmount`, `FailureReason`, `RowVersion` | One row per upload. `FileHash` is unique. `PublishedAt` stays empty until the import request reaches Kafka, which makes the row the outbox of that request. `RowVersion` stops two processes from moving the same file forward. |
| `Transaction` | `Id`, `FileUploadId`, `LineNumber`, `Type`, `Date`, `Time`, `Amount`, `Cpf`, `CardNumber`, `StoreOwnerName`, `StoreName` | One row per line. (`FileUploadId`, `LineNumber`) is unique. `Amount` has the sign of the type. |

Both entities inherit the audit columns and a soft delete flag from `Entity`. Removing an entity through EF Core keeps the row with `IsDeleted` set, and a global query filter hides it from every query. The unique indexes on the file hash and on (upload, line) ignore deleted rows, so a deleted file can be uploaded again. There is no delete endpoint yet; when there is one, deleting an upload must also mark its transactions, since EF only cascades the soft delete to the ones it has loaded.

An upload starts as `Pending`, becomes `Processing` when the worker picks it up, and ends as `Imported` or `Failed`. Only these transitions are allowed, and `Imported` is saved in the same database transaction as the transactions of the file.

## Upload

```mermaid
sequenceDiagram
    autonumber
    participant Web
    participant API
    participant Storage as Blob Storage
    participant DB as SQL Server
    participant Kafka

    Web->>API: POST /api/v1/files (x-correlation-id)
    API->>API: Check name, extension, size, and every line
    alt Invalid file
        API-->>Web: 400 with the first 100 errors and their total
    else Same SHA-256 already stored
        API-->>Web: 409 with the existing upload
    else New valid file
        API->>Storage: Store the file as uploads/{id}.txt
        API->>DB: Insert the upload (Pending, not published)
        API->>Kafka: Publish ImportData (key: upload id)
        API->>DB: Record the publication
        API-->>Web: 202 Accepted, Location: /api/v1/files/{id}
    end
```

The API decodes the file (UTF-8 with or without a byte order mark, or ISO-8859-1) and validates every line before storing anything. The errors returned to the client say which line and field failed, without the content of the line, because it holds a CPF and a card.

Duplicates are detected by the SHA-256 of the content. When two uploads of the same file arrive together, the unique index decides: the request that loses deletes its blob and answers `409`.

If Kafka is down, the producer gives up after 10 seconds and the request still succeeds. `PendingImportRequestsPublisher` looks every 10 seconds for uploads older than 30 seconds that were never published and publishes them, stopping at the first failure so it does not hammer a broker that is still down.

## Import

```mermaid
sequenceDiagram
    autonumber
    participant Kafka
    participant Worker
    participant DB as SQL Server
    participant Storage as Blob Storage

    Kafka-->>Worker: ImportData(fileUploadId)
    Worker->>DB: Load the upload (new scope for each attempt)
    alt Already Imported or Failed
        Worker->>Worker: Skip the repeated request
    else Pending or Processing
        Worker->>DB: Mark Processing
        Worker->>Storage: Download the file
        Worker->>Worker: Check the SHA-256, parse every line, apply the signs
        Worker->>DB: Insert the transactions and mark Imported
    end
    Worker->>Kafka: Commit the offset
```

The worker handles one message at a time and commits its offset only after handling it, so a crash or a shutdown in the middle makes Kafka deliver the message again. A repeated request finds the file already `Imported` and is skipped.

Database and storage errors are retried with exponential backoff and jitter, up to four attempts in total. A file that is invalid, or whose content no longer matches the hash recorded at upload, fails at once. Either way, a file that cannot be imported ends as `Failed` with the reason, and the message is committed so it does not block the partition.

## Read endpoints

The transaction list is ordered by date, time, and id, so pages do not repeat or skip rows when many transactions share the same date and time. Each transaction carries the file and the line it came from, and `fileId` narrows the list and its total to one file; the details page of a file links to it. The list endpoints reject a page outside 1 to 1,000,000 or a page size outside 1 to 100 with `400`.

## Observability

Every application exports traces, metrics, and logs over OTLP to the Aspire Dashboard. ASP.NET Core, `HttpClient`, SQL Server calls, and the .NET runtime are instrumented.

The correlation id is the thread that ties one upload together. The web application sends it in `x-correlation-id`, the API returns it, adds it to its log scope, and stores it with the upload, and the import request carries it in a Kafka header to the worker, which adds it to its own log scope. The API also sends the W3C `traceparent`, so the worker continues the trace of the upload.

The business metrics are:

| Metric | Tags | Meaning |
|---|---|---|
| `finance_processor.uploads` | `outcome`: accepted, invalid, duplicate | Uploads received |
| `finance_processor.import_requests.publish_failures` | | Requests left to the outbox |
| `finance_processor.imports` | `outcome`: imported, failed, skipped | Import requests handled |
| `finance_processor.transactions.imported` | | Transactions saved |
| `finance_processor.import.duration` | `outcome` | Time to handle a request, retries included |

`/health` checks SQL Server and Kafka (and the blob storage, through the Aspire integration), and Aspire waits for it before starting the web application and the worker. `/alive` only says that the process answers. Both return just the overall status.
