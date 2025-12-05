# FinanceProcessor - Technical Documentation

## 📋 Overview

**FinanceProcessor** is a complete solution for processing CNAB (National Center for Banking Automation) files, built with .NET 10 and .NET Aspire. The application allows users to upload CNAB files, view extracted transactions, manage uploaded files, and track real-time statistics through an intuitive dashboard.

## 🏗️ System Architecture

FinanceProcessor is a distributed application built with .NET Aspire, which orchestrates multiple services in an integrated manner:

### Core Components

#### 1. **REST API** (`FinanceProcessor.API`)
Service responsible for providing HTTP endpoints that power the web application. Built with ASP.NET Core, it offers:

- **Upload Endpoints**: Receives CNAB files, validates their content, and persists to storage
- **Transaction Endpoints**: Provides paginated access to processed transactions with total calculations
- **File Management Endpoints**: Lists and details saved files with metadata
- **Dashboard Endpoint**: Returns aggregated system statistics (total files, transactions, total value, etc.)

All endpoints follow RESTful patterns with standardized responses and robust error handling.

#### 2. **Web Application** (`FinanceProcessor.Web`)
Modern interface built with **Blazor** (interactively rendered on the server), offering:

- **Dashboard**: Visualization of main system statistics in informative cards
- **File Upload**: Intuitive interface for uploading CNAB files with client-side validation
- **Transaction Listing**: Paginated table showing total value of all transactions
- **File Management**: View complete upload history with technical details (SHA-256 hash, size, date)

The application uses Bootstrap 5 for professional styling and Bootstrap Icons for a cohesive visual experience.

#### 3. **Processing Worker** (`FinanceProcessor.Worker.DataImporter`)
Background service that processes files asynchronously through Kafka queues:

- **Message Consumption**: Continuously monitors the data import queue
- **CNAB Parsing**: Extracts transactions from files using specific validation rules
- **Data Persistence**: Stores transactions in the relational database
- **Resilient Processing**: Implements retry logic and exception handling to ensure reliable processing

This worker decouples upload from processing, allowing uploads to be fast while processing happens in the background.

## 🛠️ Technology Stack

### Backend
- **.NET 10**: Base framework for the entire application
- **.NET Aspire**: Orchestration and configuration of distributed services
- **ASP.NET Core**: Web framework for REST API
- **Entity Framework Core**: ORM for data access
- **Kafka**: Message broker for asynchronous processing
- **Azure Blob Storage / Local Storage**: File storage

### Frontend
- **Blazor**: Interactive framework with C# on the server
- **Bootstrap 5**: CSS framework for responsive design
- **Bootstrap Icons**: SVG icons for interface
- **JavaScript Interop**: Integration with JavaScript when needed

### Infrastructure
- **.NET Aspire AppHost**: Container and service orchestration
- **SQL Server**: Primary relational database
- **Docker**: Service containerization (when used locally or in production)

## 📊 Data Flow

```
User
   ↓
[CNAB Upload] → API (Validation) → Storage
                                      ↓
                             Kafka Message
                                      ↓
                             Worker (Processing)
                                      ↓
                           Database (Transactions)
                                      ↓
                             Web (Dashboard)
                                      ↓
                              Visualization
```

1. **Upload**: User submits CNAB file through the web
2. **Validation**: API validates file format and structure
3. **Storage**: File is saved to blob storage and metadata to DB
4. **Queue**: Import message is published to Kafka
5. **Processing**: Worker consumes message and processes transactions
6. **Persistence**: Transactions are inserted into the database
7. **Visualization**: Dashboard and listings are updated with new data

## 🚀 How to Run

### Prerequisites

- **.NET 10 SDK** installed ([download](https://dotnet.microsoft.com/download/dotnet/10.0))
- **.NET Aspire** installed (`dotnet workload install aspire`)
- **Docker Desktop** installed (to run dependencies like Kafka, SQL Server)
- **Visual Studio 2026** or **Visual Studio Code** with C# extensions

### Initial Setup

1. **Run the AppHost**
```bash
cd src/FinanceProcessor.AppHost
dotnet run
```

The AppHost will open a page in your browser with all initialized services and their respective access URLs:
- 🖥️ REST API
- 🌐 Blazor Web
- 📨 Kafka
- 🗄️ Database
- 🔄 Processing Worker

## 🔒 Security and Validation

- **Input Validation**: All files are validated before processing
- **Integrity Hash**: SHA-256 calculated for each file
- **Error Handling**: Exceptions captured and reported with friendly messages
- **Process Isolation**: Worker processes in background without affecting the API

## 📈 Performance and Scalability

- **Pagination**: All listing endpoints implement pagination
- **Asynchronous Processing**: Kafka decouples upload from processing
- **Response Caching**: Stateless API allows horizontal scaling
- **Indexed Database**: Indexes on frequently searched keys

## 📖 API Swagger/OpenAPI

The REST API is fully documented via Swagger/OpenAPI with versioning standard `/api/v1/`.

After running the application, access: `https://localhost:7123/swagger/index.html`

## 🧪 Integration Tests with .NET Aspire

The project includes automated integration tests using **MSTest with .NET Aspire Testing**. Tests validate the API endpoints in a controlled environment, ensuring functionality and robustness.

To run:

```bash
dotnet test test/FinanceProcessor.Tests
```

## 📚 Additional Resources

- **CNAB Specification**: [Central Bank of Brazil](https://www.bcb.gov.br)
- **.NET Aspire Documentation**: [Microsoft Docs](https://learn.microsoft.com/en-us/dotnet/aspire/)
- **.NET Aspire Testing**: [Microsoft Docs](https://learn.microsoft.com/en-us/dotnet/aspire/testing)
- **Blazor Documentation**: [Microsoft Docs](https://learn.microsoft.com/en-us/aspnet/core/blazor/)
- **Entity Framework Core**: [Microsoft Docs](https://learn.microsoft.com/en-us/ef/core/)