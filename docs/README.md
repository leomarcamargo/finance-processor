# Architecture and functional flows

This document describes how Finance Processor is organized and how each functional flow moves through its components. For an overview and instructions to run the system, see the [main README](../README.md). The diagrams (C4 and the local runtime view) are in [architecture](./architecture/README.md).

## Architectural style

The solution follows a **layered architecture inspired by Clean Architecture**: dependencies point inward, the domain knows nothing about frameworks, and infrastructure details (database, blob storage, and message broker) are hidden behind interfaces declared in the inner layers.

The upload and the import are **separated in time and in process**. The API only validates, stores, and announces a file; a dedicated worker imports it later. Kafka sits between them, so each side can be scaled, deployed, and restarted on its own, and a peak of uploads becomes a queue instead of a slow request.

All applications are orchestrated by **.NET Aspire**. The AppHost declares the resources (SQL Server, Kafka, and Azure Storage), wires the connection strings, and defines the start order (the API and the worker wait for the database and the broker; the web application waits for the API).

## Projects and layers

| Layer | Project | Responsibility |
|---|---|---|
| Presentation | `FinanceProcessor.Web` | Blazor Web App (interactive server rendering). Calls the API through a typed `HttpClient` resolved by Aspire service discovery. |
| Presentation | `FinanceProcessor.API` | Minimal API endpoints for upload, file history, transactions, and dashboard statistics. Versioned (`/api/v1`), described with OpenAPI, errors as Problem Details. |
| Host | `FinanceProcessor.Worker.DataImporter` | Background service that consumes `ImportData` messages and imports the transactions. |
| Application | `FinanceProcessor.Application` | CNAB validation and parsing (`ICnabService`) and the DTOs exchanged with the presentation layer. |
| Domain | `FinanceProcessor.Domain` | Entities (`FileUpload`, `Transaction`), the `TransactionType` enum, and repository contracts. |
| Infrastructure | `FinanceProcessor.Infrastructure.Core` | Abstractions for storage (`IStorageProvider`) and messaging (`IMessagingProvider`), message contracts, and topic names. |
| Infrastructure | `FinanceProcessor.Infrastructure.Data` | Entity Framework Core context, entity configurations, migrations, repositories, and an interceptor that fills the audit columns. |
| Infrastructure | `FinanceProcessor.Infrastructure.CrossCutting.Kafka` | Kafka implementation of `IMessagingProvider` and the producer/consumer registration. |
| Infrastructure | `FinanceProcessor.Infrastructure.CrossCutting.StorageAccount` | Azure Blob Storage implementation of `IStorageProvider`, including the SHA-256 hash. |
| Cross-cutting | `FinanceProcessor.ServiceDefaults` | OpenTelemetry, health checks (`/health` and `/alive`), HTTP resilience, and service discovery shared by every application. |
| Orchestration | `FinanceProcessor.AppHost` | Aspire application model: resources, references, and start order. |

### Dependency rules

- `Domain` depends on nothing.
- `Application` depends on `Domain`.
- `Infrastructure.*` projects implement the contracts of `Domain` and `Infrastructure.Core`.
- `API` and `Worker` are composition roots: they reference the infrastructure only to register it in the dependency injection container.
- `Web` never touches the database, the broker, or the storage; everything goes through the API.

## Data model

| Entity | Main fields | Notes |
|---|---|---|
| `FileUpload` | `Id`, `FileName`, `BlobPath`, `FileSizeBytes`, `FileHash`, `UploadedAt` | One row per uploaded file. `FileHash` is the SHA-256 of the content. |
| `Transaction` | `Id`, `FileUploadId`, `Type`, `Date`, `Time`, `Amount`, `Cpf`, `CardNumber`, `StoreOwnerName`, `StoreName` | One row per CNAB line. `Amount` is stored with its sign (expenses are negative). |

Both entities inherit the audit columns of `Entity`, filled by `AuditSaveChangesInterceptor` on every save.

# Functional flows

## 1. CNAB file upload

The user uploads a CNAB file through the web application. The API validates it, stores it, and publishes a message for asynchronous processing.

```mermaid
sequenceDiagram
    autonumber
    participant Web
    participant API
    participant Storage as Blob Storage
    participant DB as SQL Server
    participant Kafka

    Web->>API: POST /api/v1/file-upload/upload
    API->>API: Check extension, size, and every line
    alt Invalid file
        API-->>Web: 400 Problem Details (invalid lines and fields)
    else Valid file
        API->>Storage: Upload the file (container cnab-files)
        API->>DB: Insert the FileUpload metadata
        API->>Kafka: Publish ImportData(fileUploadId)
        API-->>Web: 200 OK (FileUploadResponse)
    end
```

1. The web application sends the file as `multipart/form-data`.
2. The API rejects empty files, files that are not `.txt`, and files larger than 10 MB.
3. The API validates every line; if any line is invalid, it answers `400` with the line number, the field, and the reason of each error, and stores nothing.
4. The API uploads the file to the `cnab-files` blob container.
5. The API inserts the metadata, including the SHA-256 hash.
6. The API publishes an `ImportData` message with the id of the upload.
7. The API returns the id, name, size, and date of the upload.

## 2. CNAB file import

The worker consumes the message, downloads the file, parses it, applies the sign of each transaction type, and persists the transactions.

```mermaid
sequenceDiagram
    autonumber
    participant Kafka
    participant Worker
    participant DB as SQL Server
    participant Storage as Blob Storage

    Kafka-->>Worker: ImportData(fileUploadId)
    Worker->>DB: Load the FileUpload
    Worker->>Storage: Download the file
    Worker->>Worker: Parse the valid lines
    Worker->>Worker: Apply the sign of each type
    Worker->>DB: Insert the transactions in one batch
```

1. The worker consumes the message from the `app.finance-processor.import-data` topic.
2. It loads the upload metadata and downloads the file from Blob Storage.
3. It parses the valid lines into transactions.
4. It applies the sign of each type: bank slip (2), financing (3), and rent (9) are expenses and become negative; the other types are income.
5. It inserts all the transactions of the file in a single batch and logs the result.

## 3. Transaction listing

The API returns a page of transactions, most recent first, together with the total amount of all transactions.

```mermaid
sequenceDiagram
    autonumber
    participant Web
    participant API
    participant DB as SQL Server

    Web->>API: GET /api/v1/transactions?page=1&pageSize=10
    API->>DB: Query the requested page
    API->>DB: Sum the amount of all transactions
    API-->>Web: 200 OK (items, paging, total amount)
```

## 4. File history

The API returns a page of uploaded files and the details of a single upload.

```mermaid
sequenceDiagram
    autonumber
    participant Web
    participant API
    participant DB as SQL Server

    Web->>API: GET /api/v1/file-upload?page=1&pageSize=10
    API->>DB: Query the requested page
    API-->>Web: 200 OK (items and paging)
    Web->>API: GET /api/v1/file-upload/status/{id}
    API->>DB: Find the upload
    API-->>Web: 200 OK or 404 Problem Details
```

## 5. Dashboard statistics

The API returns aggregated metrics of the system.

```mermaid
sequenceDiagram
    autonumber
    participant Web
    participant API
    participant DB as SQL Server

    Web->>API: GET /api/v1/dashboard/stats
    API->>DB: Count files and transactions, sum amounts, find the last upload
    API-->>Web: 200 OK (DashboardStats)
```

## Observability

Every application calls `AddServiceDefaults` (the worker calls `ConfigureOpenTelemetry`), which exports traces, metrics, and logs over OTLP to the Aspire Dashboard. ASP.NET Core, `HttpClient`, and the .NET runtime are instrumented, so a request can be followed from the web application to the API in a single trace.
