# FinanceProcessor Project Architecture

This project was developed with layered architecture following Clean Architecture principles. The application processes CNAB files asynchronously, separating upload operations (API) from background processing (Worker).

## Application Layers

- **FinanceProcessor.API**:  
  Interface layer that exposes RESTful endpoints for file uploads, transaction listings, and statistics queries. Uses ASP.NET Core to manage HTTP requests.

- **FinanceProcessor.Web**:  
  Frontend application built with Blazor InteractiveServer, providing a modern interface for users to interact with the system, view data, and perform uploads.

- **FinanceProcessor.Application**:  
  Contains application logic, CNAB file validation, data parsing, and DTO mapping. Orchestrates communication between API and domain.

- **FinanceProcessor.Domain**:  
  Defines entities, enums, and abstractions that represent business concepts. Implements domain rules and repositories.

- **FinanceProcessor.Infrastructure.Core**:  
  Provides abstractions for storage and messaging. Defines interfaces for storage provider and message broker.

- **FinanceProcessor.Infrastructure.Data**:  
  Implements database access via Entity Framework Core, including configurations, migrations, and concrete repositories.

- **FinanceProcessor.Infrastructure.CrossCutting.Kafka**:  
  Implements integration with Apache Kafka for asynchronous message processing.

- **FinanceProcessor.Worker.DataImporter**:  
  Background worker that consumes messages from Kafka queue, processes CNAB files, and persists transactions to the database.


# Functional Flows

## 1. CNAB File Upload

**Description**: User uploads CNAB file through the web. The API validates, stores, and publishes a message for asynchronous processing.

```mermaid
sequenceDiagram
    participant Web as Web
    participant API as API
    participant Storage as Storage
    participant DB as DB
    participant Kafka as Kafka

    Web->>API: POST /file-upload
    API->>Storage: Save file
    API->>DB: Insert metadata
    API->>Kafka: Publish ImportData
    API-->>Web: HTTP 200
```

**Flow**:
1. User uploads CNAB file.
2. API validates format and size.
3. API stores file in Storage.
4. API inserts metadata into database.
5. API publishes message to Kafka for processing.
6. API returns success to user.

---

## 2. CNAB File Processing

**Description**: Worker consumes message from queue, processes CNAB file, applies signs, and persists transactions to database.

```mermaid
sequenceDiagram
    participant Kafka as Kafka
    participant Worker as Worker
    participant Storage as Storage
    participant DB as DB

    Kafka->>Worker: Consume ImportData
    Worker->>Storage: Download file
    Worker->>Worker: Parse and validation
    Worker->>Worker: Apply signs
    Worker->>DB: Insert transactions
    DB-->>Worker: Confirm
```

**Flow**:
1. Worker consumes message from Kafka queue.
2. Worker downloads file from Storage.
3. Worker performs parsing and line validation.
4. Worker applies sign rule (input/output) according to type.
5. Worker inserts batch of transactions into database.
6. Worker logs success.

---

## 3. Transaction Listing

**Description**: API returns paginated transactions with total calculation of all transactions.

```mermaid
sequenceDiagram
    participant Web as Web
    participant API as API
    participant DB as DB

    Web->>API: GET /transactions
    API->>DB: Query page
    API->>DB: Calculate total
    API-->>Web: HTTP 200
```

**Flow**:
1. Web requests transactions for specified page.
2. API queries page transactions from database.
3. API calculates sum total of all transactions.
4. API returns response with items and total.

---

## 4. Statistics Dashboard

**Description**: API provides aggregated system metrics.

```mermaid
sequenceDiagram
    participant Web as Web
    participant API as API
    participant DB as DB

    Web->>API: GET /dashboard/stats
    API->>DB: Query metrics
    API-->>Web: HTTP 200
```

**Flow**:
1. Web requests dashboard statistics.
2. API queries aggregated metrics from database.
3. API returns dashboard data (files, transactions, total, last upload).
