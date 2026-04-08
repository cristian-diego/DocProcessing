# DocProcessing - Document Processing System

A full-stack document processing system that analyzes text files in batches, provides real-time progress tracking via SignalR, and generates AI-powered summaries using Ollama.

## Architecture Overview

```
+------------------+       HTTP/REST        +------------------+       SQLite
|                  | ---------------------> |                  | ----------------> docprocessing.db
|  Blazor Server   |                        |   ASP.NET Core   |
|  (Web Frontend)  | <--------------------- |   Minimal API    | ----+
|  Port 5001       |       SignalR          |   Port 5000      |     |
|                  |       WebSocket        |                  |     |  HTTP
+------------------+                        +------------------+     |
                                                   |                 v
                                                   |          +-----------+
                                                   +--------> |  Ollama   |
                                                   File I/O   |  LLM API  |
                                                   |          +-----------+
                                                   v
                                             /testdata/*.txt
```

**Data flow:**
1. User uploads `.txt` files via the Blazor frontend
2. Web app calls the REST API to start processing
3. API scans files, processes them in configurable batches using concurrent pipelines
4. Real-time progress is pushed to the frontend via a SignalR hub
5. Upon completion, results (word counts, line counts, character counts, frequency analysis) are persisted to SQLite
6. An optional AI summary is generated via Ollama

## Tech Stack

| Technology | Purpose |
|---|---|
| **.NET 9 / C# 12** | Runtime and language -- latest LTS with performance improvements |
| **ASP.NET Core Minimal API** | Backend REST API -- lightweight, fast, minimal ceremony |
| **Blazor Server (Interactive SSR)** | Frontend -- server-rendered with real-time interactivity, no JS framework needed |
| **Entity Framework Core + SQLite** | Data persistence -- zero-config embedded database, great for single-node deployments |
| **SignalR** | Real-time push -- WebSocket-based progress and status notifications |
| **Serilog** | Structured logging -- console + file sinks with environment and thread enrichment |
| **Ollama** | AI summaries -- local LLM inference, no cloud API keys required |
| **Playwright** | E2E testing -- cross-browser automation with .NET-native bindings |
| **xUnit + FluentAssertions** | Unit and integration testing |
| **Docker Compose** | Container orchestration for API, Web, and Ollama services |

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) (required)
- [Docker](https://www.docker.com/) (optional, for containerized deployment)
- [Ollama](https://ollama.ai/) (optional, for AI summaries -- system falls back gracefully if unavailable)
- [PowerShell](https://github.com/PowerShell/PowerShell) (required only for Playwright browser installation)

## Quick Start

### Local Development

```bash
# Clone and build
git clone <repo-url>
cd DocProcessing
dotnet build

# Run both API and Web concurrently
./scripts/run.sh

# Or run individually:
dotnet run --project src/DocProcessor.Api/DocProcessor.Api.csproj   # API on :5000
dotnet run --project src/DocProcessor.Web/DocProcessor.Web.csproj   # Web on :5001
```

Open [http://localhost:5001](http://localhost:5001) for the web UI, or [http://localhost:5000/swagger](http://localhost:5000/swagger) for the API docs.

> **macOS note:** Port 5000 may conflict with AirPlay Receiver. If the API fails to start, disable AirPlay Receiver in **System Settings > General > AirDrop & Handoff**, or override the port with `ASPNETCORE_URLS=http://localhost:5050 dotnet run --project src/DocProcessor.Api/DocProcessor.Api.csproj --no-launch-profile`.

### Docker Compose

```bash
docker compose up --build

# API:    http://localhost:5000
# Web:    http://localhost:5001
# Ollama: http://localhost:11434
```

To pull an Ollama model for AI summaries:

```bash
docker compose exec ollama ollama pull llama3.2
```

## API Endpoints

| Method | Path | Description |
|--------|------|-------------|
| `POST` | `/process/start` | Start a new document processing job |
| `POST` | `/process/stop/{processId}` | Stop a running or paused process |
| `POST` | `/process/pause/{processId}` | Pause a running process |
| `POST` | `/process/resume/{processId}` | Resume a paused process |
| `GET` | `/process/status/{processId}` | Get status and progress of a process |
| `GET` | `/process/list` | List all processes (optional `?status=` filter) |
| `GET` | `/process/results/{processId}` | Get results of a completed process |
| `POST` | `/api/files/upload` | Upload one or more `.txt` files |
| `GET` | `/health` | Health check |

### Quick curl Examples

```bash
# Start processing with default folder
curl -X POST http://localhost:5000/process/start \
  -H "Content-Type: application/json" \
  -d '{}'

# Start processing with custom folder and batch size
curl -X POST http://localhost:5000/process/start \
  -H "Content-Type: application/json" \
  -d '{"folder_path": "../../testdata", "batch_size": 5}'

# Check status
curl http://localhost:5000/process/status/{process-id}

# List all processes
curl http://localhost:5000/process/list

# Upload files
curl -X POST http://localhost:5000/api/files/upload \
  -F "files=@document1.txt" \
  -F "files=@document2.txt"
```

See [API_DOCS.md](API_DOCS.md) for full endpoint documentation with request/response schemas.

## Running Tests

### Unit and Integration Tests

```bash
./scripts/test.sh
# or
dotnet test tests/DocProcessor.Tests/
```

### Playwright E2E Tests

```bash
./scripts/test-e2e.sh
# or manually:
dotnet build tests/DocProcessor.PlaywrightTests/
pwsh tests/DocProcessor.PlaywrightTests/bin/Debug/net9.0/playwright.ps1 install chromium
dotnet test tests/DocProcessor.PlaywrightTests/
```

E2E tests launch the API and Web apps automatically. Set `SKIP_APP_LAUNCH=1` and `API_BASE_URL` / `WEB_BASE_URL` environment variables to test against already-running instances.

### Build Only

```bash
./scripts/build.sh
```

## Design Decisions and Trade-offs

### SQLite over PostgreSQL/SQL Server
SQLite provides zero-configuration persistence suitable for a single-node processing tool. The trade-off is no concurrent write scalability, but the application serializes writes through a single `ProcessManager` anyway.

### Blazor Server over Blazor WebAssembly
Server-side rendering avoids downloading the .NET runtime to the browser, reduces initial load time, and simplifies SignalR integration since the server already has a persistent connection. The trade-off is that each user session holds a WebSocket connection to the server.

### Minimal API over Controllers
Minimal APIs reduce boilerplate and align with the project's focused scope. Endpoint methods are static for testability and performance.

### Background Task.Run over IHostedService
Processing is triggered on-demand per request rather than running as a long-lived background service. This simplifies lifecycle management at the cost of losing in-progress work on app restart.

### Ollama for AI Summaries
Using a local LLM avoids cloud API costs and data privacy concerns. The system degrades gracefully when Ollama is unavailable -- processing completes without a summary.

## Key Technical Considerations

### Concurrency
- File processing uses `Task.Run` with configurable batch sizes to control parallelism
- `CancellationTokenSource` per process enables cooperative cancellation
- SignalR notifications are fire-and-forget to avoid blocking the processing pipeline

### Batch Processing
- Files are processed in configurable batches (default batch size from `ProcessingOptions`)
- Progress is reported after each batch via `IProgress<T>` callbacks
- Partial results are preserved when a process is stopped or fails

### Real-time Updates
- SignalR hub at `/hubs/process` pushes status changes, progress updates, completion, and failure events
- The Blazor frontend subscribes on page load and unsubscribes on dispose to prevent memory leaks

## Project Structure

```
DocProcessing/
  src/
    DocProcessor.Api/          # REST API + SignalR hub + background processing
    DocProcessor.Web/          # Blazor Server frontend
    DocProcessor.Shared/       # DTOs, enums, interfaces shared between projects
  tests/
    DocProcessor.Tests/        # Unit and integration tests
    DocProcessor.PlaywrightTests/  # E2E browser tests
  scripts/                     # Build, test, and run scripts
  testdata/                    # Sample .txt files for testing
  docker-compose.yml           # Container orchestration
```

## AI Usage Declaration

This project was developed with assistance from **Claude Code (Claude Opus 4.6)** by Anthropic. All prompts used during development are stored in the `/prompts` folder.

---

[Full API Documentation](API_DOCS.md)
