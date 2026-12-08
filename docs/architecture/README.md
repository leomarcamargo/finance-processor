# Architecture views

The architecture is documented with the [C4 model](https://c4model.com), from the system context down to the components of each application, plus a runtime view of the local environment that .NET Aspire orchestrates. The sources are draw.io files, so the diagrams can be edited and exported again.

## Level 1 - System context

Who uses the system and where the CNAB files come from.

![System context](./c4-1-context.png)

## Level 2 - Containers

The deployable units (applications and data stores) and how they communicate. The upload and the import are separated by Kafka: the API only validates, stores, and announces a file, and the worker imports it later.

![Containers](./c4-2-containers.png)

## Level 3 - Components

### API

The upload endpoint orchestrates validation, storage, metadata, and publishing. Storage and messaging sit behind `IStorageProvider` and `IMessagingProvider`, so a provider can be replaced without touching the endpoints.

![API components](./c4-3a-api-components.png)

### Data Importer Worker

![Data Importer Worker components](./c4-3b-worker-components.png)

### Web Application

![Web Application components](./c4-3c-web-components.png)

## Local runtime view

What actually runs on a developer workstation after `dotnet run --project src/FinanceProcessor.AppHost`: the .NET projects started by the AppHost, the containers it starts in Docker, the protocol of each connection, where the telemetry goes, the startup order defined with `WaitFor`, and which resources keep their data between runs.

![Local runtime view](./local-runtime.png)

## Editing

The C4 views are pages of [`c4.drawio`](./c4.drawio), and the runtime view is [`local-runtime.drawio`](./local-runtime.drawio). Open them with [draw.io](https://www.drawio.com/), edit them, and export each page as PNG with the same names used in this document. With the draw.io desktop app, for example:

```bash
drawio -x -f png -p 2 -s 1.5 -b 20 -o c4-2-containers.png c4.drawio
```
