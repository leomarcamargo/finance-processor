# Architecture diagrams

All diagrams are draw.io files in this folder, so they can be edited and exported again.

## Architecture

How the solution runs under Aspire: the three .NET applications, the containers they depend on, the protocol of each connection, where the telemetry goes, the order in which everything starts, and which resources keep their data between runs.

![Architecture](./architecture.png)

Source: [`architecture.drawio`](./architecture.drawio).

## C4 model

The same system at the levels of the [C4 model](https://c4model.com). Source: [`c4.drawio`](./c4.drawio), one page per diagram.

### Level 1: system context

Who uses the system and where the files come from.

![System context](./c4-1-context.png)

### Level 2: containers

The applications and data stores, and how they talk to each other.

![Containers](./c4-2-containers.png)

### Level 3: components

The API keeps the upload endpoint thin: validation, storage, persistence, and publishing are separate components, and the import request goes through the outbox publisher, which a background service also uses to retry what Kafka did not accept.

![API components](./c4-3a-api-components.png)

In the worker, the consumer loop only consumes and commits. The message processor owns the retries and opens a new scope for each attempt, and the importer does the actual work inside one database transaction.

![Data Importer Worker components](./c4-3b-worker-components.png)

![Web Application components](./c4-3c-web-components.png)

## Exporting

With the draw.io desktop app installed, each page can be exported from the command line, for example:

```bash
drawio -x -f png -p 2 -s 1.5 -b 20 -o c4-2-containers.png c4.drawio
drawio -x -f png -s 1.5 -b 20 -o architecture.png architecture.drawio
```
