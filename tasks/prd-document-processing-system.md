# PRD: Document Processing System

## Introduction

Build a Document Processing System that allows loading, processing, and analyzing text files asynchronously, with a REST API to control and monitor the process. The system supports file upload via a Blazor Web App UI as well as scanning pre-placed files in a configured folder. Document analysis includes basic statistics and AI-powered content summaries via a local Ollama LLM instance. Real-time updates are delivered through SignalR WebSockets.

This is a technical challenge submission — all code is AI-assisted using Claude Code (Claude Opus 4.6) with full prompt history transparency.

## Goals

- Deliver a fully functional REST API with all 5 specified endpoints
- Implement real asynchronous batch processing with proper concurrency management
- Provide AI-powered content summaries using local Ollama integration
- Build a Blazor Web App (.NET 9) for file upload, monitoring, and event triggering
- Achieve real-time status updates via SignalR
- Containerize the entire stack with Docker Compose (API + Frontend + Ollama)
- Comprehensive test coverage: unit, integration (large files), performance, and Playwright E2E
- Score high across all 6 evaluation criteria (Architecture 25%, API 20%, Concurrency 20%, Code Quality 15%, Docs 10%, Error Handling 10%)

## User Stories

### US-001: Create Solution Structure

**Description:** As a developer, I need a well-organized multi-project solution so that concerns are properly separated.

**Acceptance Criteria:**

- [ ] Solution with projects: `DocProcessor.Api`, `DocProcessor.Web`, `DocProcessor.Shared`, `DocProcessor.Tests`, `DocProcessor.PlaywrightTests`
- [ ] Shared project contains DTOs, enums (ProcessStatus), and interfaces
- [ ] Api project references Shared; Web project references Shared
- [ ] Solution builds successfully with `dotnet build`
- [ ] .gitignore, .editorconfig configured

---

### US-002: Set Up Data Model and EF Core with SQLite

**Description:** As a developer, I need persistent storage for processes, results, and logs so that data survives restarts.

**Acceptance Criteria:**

- [ ] `ProcessEntity` model with: Id (Guid), Status (enum), FolderPath, CreatedAt, StartedAt, CompletedAt, ErrorMessage
- [ ] `ProcessResultEntity` model with: Id, ProcessId (FK), TotalWords, TotalLines, TotalCharacters, MostFrequentWords (JSON), FilesProcessed (JSON), Summary
- [ ] `ActivityLogEntity` model with: Id, ProcessId (FK), Timestamp, Level, Message
- [ ] `AppDbContext` with SQLite configuration
- [ ] EF Core migrations created and applied
- [ ] Database seeding works on startup

---

### US-003: Implement File Scanner Service

**Description:** As a user, I want the system to scan a configured folder for text files so that I can process pre-placed documents.

**Acceptance Criteria:**

- [ ] `IFileScanner` interface with `ScanFolder(string path)` returning list of file info
- [ ] Supports `.txt` files only
- [ ] Returns file name, size, path for each discovered file
- [ ] Handles empty folders gracefully (returns empty list)
- [ ] Handles non-existent folders with appropriate error
- [ ] Logs folder scan activity

---

### US-004: Implement File Upload Service

**Description:** As a user, I want to upload text files via the API/UI so that I don't need filesystem access.

**Acceptance Criteria:**

- [ ] `POST /api/files/upload` endpoint accepts multipart file upload (single or multiple)
- [ ] Files saved to a managed upload directory
- [ ] Validates file extension (.txt only) and size (max 10MB per file)
- [ ] Returns list of uploaded file paths
- [ ] Rejects non-text files with 400 Bad Request

---

### US-005: Implement Document Analyzer Service

**Description:** As the system, I need to extract statistics from text files so that results contain meaningful data.

**Acceptance Criteria:**

- [ ] `IDocumentAnalyzer` interface with `AnalyzeAsync(string filePath, CancellationToken)` 
- [ ] Extracts: word count, line count, character count
- [ ] Identifies top 10 most frequent words (excluding common stop words)
- [ ] Returns `DocumentStats` DTO with all metrics
- [ ] Handles encoding issues gracefully (UTF-8, ASCII)
- [ ] Handles empty files without crashing

---

### US-006: Integrate Ollama for Content Summary

**Description:** As a user, I want AI-generated summaries of processed documents so I can quickly understand their content.

**Acceptance Criteria:**

- [ ] `IOllamaSummaryService` interface with `GenerateSummaryAsync(string content, CancellationToken)`
- [ ] Calls local Ollama API (configurable endpoint, default `http://localhost:11434`)
- [ ] Uses configurable model (default: `llama3.2` or `mistral`)
- [ ] Generates a 2-3 sentence summary per document
- [ ] Aggregates summaries for the full process result
- [ ] Graceful fallback if Ollama is unavailable (returns "Summary unavailable - Ollama not reachable")
- [ ] Configurable timeout for LLM calls

---

### US-007: Implement Batch Processing Engine

**Description:** As the system, I need to process documents in configurable batches so that large file sets don't overwhelm resources.

**Acceptance Criteria:**

- [ ] `IProcessingEngine` with `StartProcessAsync(Guid processId, CancellationToken)`
- [ ] Configurable batch size (default: 5 files per batch)
- [ ] Processes files within each batch concurrently using `Parallel.ForEachAsync` or `Task.WhenAll`
- [ ] Updates progress after each batch completes (total_files, processed_files, percentage)
- [ ] Supports CancellationToken for stop/cancel operations
- [ ] Transitions process state correctly: PENDING → RUNNING → COMPLETED/FAILED
- [ ] Catches per-file errors without failing the entire batch
- [ ] Persists partial results on failure

---

### US-008: Implement Process State Management

**Description:** As the system, I need thread-safe state management so that concurrent processes don't corrupt data.

**Acceptance Criteria:**

- [ ] `IProcessManager` interface for state transitions
- [ ] Uses `ConcurrentDictionary` for in-memory state + EF Core for persistence
- [ ] Valid state transitions enforced (e.g., cannot go from COMPLETED to RUNNING)
- [ ] `CancellationTokenSource` per process for stop/pause support
- [ ] Pause stores current progress; resume continues from last batch
- [ ] Thread-safe updates using locks or `SemaphoreSlim` where needed
- [ ] State changes trigger SignalR notifications

---

### US-009: Implement POST /process/start Endpoint

**Description:** As a user, I want to start a new analysis process so that my documents get processed.

**Acceptance Criteria:**

- [ ] Accepts optional JSON body: `{ "folder_path": "string", "batch_size": int }`
- [ ] If no folder_path, uses default configured folder
- [ ] Creates process in PENDING state, then immediately transitions to RUNNING
- [ ] Returns 202 Accepted with process_id and status
- [ ] Validates folder exists and contains .txt files
- [ ] Returns 400 if folder is empty or invalid
- [ ] Processing runs in background (fire-and-forget with proper error handling)

---

### US-010: Implement POST /process/stop/{process_id} Endpoint

**Description:** As a user, I want to stop a running process so that I can cancel unnecessary work.

**Acceptance Criteria:**

- [ ] Cancels the CancellationToken for the target process
- [ ] Transitions state to STOPPED
- [ ] Returns 200 OK with updated status
- [ ] Returns 404 if process_id not found
- [ ] Returns 409 Conflict if process is already in terminal state (COMPLETED, FAILED, STOPPED)
- [ ] Partial results are preserved

---

### US-011: Implement GET /process/status/{process_id} Endpoint

**Description:** As a user, I want to check the status of a specific process so I know its progress.

**Acceptance Criteria:**

- [ ] Returns full process status including progress (total_files, processed_files, percentage)
- [ ] Includes started_at, estimated_completion timestamps
- [ ] Returns 200 OK with process details
- [ ] Returns 404 if process_id not found
- [ ] Response matches the specified JSON format from requirements

---

### US-012: Implement GET /process/list Endpoint

**Description:** As a user, I want to see all processes so I can monitor the system.

**Acceptance Criteria:**

- [ ] Returns array of all processes with their current states
- [ ] Includes summary info: id, status, progress percentage, created_at
- [ ] Ordered by created_at descending (newest first)
- [ ] Returns 200 OK (empty array if no processes)
- [ ] Supports optional query param `?status=RUNNING` to filter

---

### US-013: Implement GET /process/results/{process_id} Endpoint

**Description:** As a user, I want to get analysis results so I can see the document statistics.

**Acceptance Criteria:**

- [ ] Returns full results: total_words, total_lines, total_characters, most_frequent_words, files_processed, summary
- [ ] Returns 200 OK with results
- [ ] Returns 404 if process_id not found
- [ ] Returns 409 if process is not yet COMPLETED (with current status in response)
- [ ] Partial results available if process STOPPED or FAILED

---

### US-014: Implement Pause/Resume Endpoints

**Description:** As a user, I want to pause and resume a process so I can manage system resources.

**Acceptance Criteria:**

- [ ] `POST /process/pause/{process_id}` - pauses a RUNNING process
- [ ] `POST /process/resume/{process_id}` - resumes a PAUSED process
- [ ] Pause saves current batch progress
- [ ] Resume continues from the next unprocessed file
- [ ] Returns 409 if invalid state transition
- [ ] State changes broadcast via SignalR

---

### US-015: Set Up SignalR Hub for Real-Time Updates

**Description:** As a user, I want real-time updates so I don't need to poll the API for status changes.

**Acceptance Criteria:**

- [ ] `ProcessHub` SignalR hub at `/hubs/process`
- [ ] Broadcasts: status changes, progress updates, completion/failure events
- [ ] Events: `ProcessStatusChanged`, `ProcessProgressUpdated`, `ProcessCompleted`, `ProcessFailed`
- [ ] Clients can subscribe to specific process_id updates
- [ ] Works with Blazor Web App client

---

### US-016: Set Up Structured Logging with Serilog

**Description:** As a developer, I need structured logging so I can debug and monitor the system effectively.

**Acceptance Criteria:**

- [ ] Serilog configured with Console and File sinks
- [ ] Log file rotation (daily, max 7 files)
- [ ] Structured JSON format for file logs
- [ ] Request/response logging middleware
- [ ] Process lifecycle events logged (start, progress, complete, fail, stop)
- [ ] Log levels configurable via appsettings.json

---

### US-017: Build Blazor Dashboard Page

**Description:** As a user, I want a dashboard to see all processes and their statuses at a glance.

**Acceptance Criteria:**

- [ ] Dashboard page at `/` showing all processes in a table/card layout
- [ ] Shows: process ID (short), status (colored badge), progress bar, timestamps
- [ ] Auto-refreshes via SignalR (no manual polling)
- [ ] Click on a process navigates to detail page
- [ ] Status badges: green=COMPLETED, blue=RUNNING, yellow=PAUSED, red=FAILED, gray=STOPPED/PENDING
- [ ] Verify in browser using Playwright

---

### US-018: Build Blazor File Upload Page

**Description:** As a user, I want to upload files through the web interface so I can easily add documents for processing.

**Acceptance Criteria:**

- [ ] Upload page at `/upload`
- [ ] Drag-and-drop zone + file picker button
- [ ] Shows upload progress per file
- [ ] Validates .txt files only, max 10MB
- [ ] After upload, option to "Start Processing" which calls POST /process/start
- [ ] Shows error messages for invalid files
- [ ] Verify in browser using Playwright

---

### US-019: Build Blazor Process Detail Page

**Description:** As a user, I want to see detailed results of a process so I can review the analysis.

**Acceptance Criteria:**

- [ ] Detail page at `/process/{id}`
- [ ] Shows full status, progress bar, timestamps
- [ ] Action buttons: Stop, Pause, Resume (enabled based on state)
- [ ] Results section: statistics table, frequent words chart/list, AI summary
- [ ] List of processed files with per-file stats
- [ ] Activity log timeline
- [ ] Real-time updates via SignalR
- [ ] Verify in browser using Playwright

---

### US-020: Configure Swagger/OpenAPI Documentation

**Description:** As a developer, I want API documentation so the endpoints are easy to understand and test.

**Acceptance Criteria:**

- [ ] Swagger UI available at `/swagger`
- [ ] All endpoints documented with descriptions
- [ ] Request/response schemas documented
- [ ] Example values provided
- [ ] API versioning info displayed

---

### US-021: Create Test Data Files

**Description:** As a tester, I need sample text files so I can demonstrate system functionality.

**Acceptance Criteria:**

- [ ] 10+ text files in `testdata/` folder
- [ ] Varied content: technology, science, literature, history, etc.
- [ ] Each file minimum 500 words
- [ ] 2 large files (1MB+ each) for performance testing
- [ ] 1 edge case file: empty file, single word file, unicode content
- [ ] Files included in the repository

---

### US-022: Write Integration Tests

**Description:** As a developer, I need integration tests to verify the API works end-to-end.

**Acceptance Criteria:**

- [ ] Uses `WebApplicationFactory<Program>` for in-memory test server
- [ ] Tests all 5+ API endpoints
- [ ] Tests process lifecycle: start → running → completed
- [ ] Tests stop/pause/resume flows
- [ ] Tests concurrent process execution (multiple simultaneous processes)
- [ ] Tests with large files (1MB+) - verifies processing completes and results are correct
- [ ] Tests error cases: invalid folder, non-existent process, invalid state transitions
- [ ] Performance assertions: large file processing completes within reasonable time
- [ ] Memory usage stays within bounds during large file processing

---

### US-023: Write Playwright E2E Tests

**Description:** As a QA engineer, I need E2E tests to verify the Blazor frontend works correctly.

**Acceptance Criteria:**

- [ ] Playwright test project with C# (.NET)
- [ ] Tests: dashboard loads and shows processes
- [ ] Tests: file upload flow (select file → upload → start processing)
- [ ] Tests: process detail page shows results after completion
- [ ] Tests: real-time updates appear without page refresh
- [ ] Tests: action buttons (stop, pause, resume) work correctly
- [ ] Tests: error states displayed properly
- [ ] Tests run in CI via Docker

---

### US-024: Docker Compose Setup

**Description:** As a user, I want to run the entire system with a single command using Docker Compose.

**Acceptance Criteria:**

- [ ] `Dockerfile` for API project (multi-stage build)
- [ ] `Dockerfile` for Web project (multi-stage build)
- [ ] `docker-compose.yml` with services: api, web, ollama
- [ ] Ollama service pre-configured with model pull on startup
- [ ] Shared volume for uploaded files between api and web
- [ ] SQLite database persisted via volume
- [ ] Health checks for all services
- [ ] `docker compose up` starts everything
- [ ] Environment variables for configuration
- [ ] `.dockerignore` files configured

---

### US-025: Write README.md and API_DOCS.md

**Description:** As a reviewer, I need comprehensive documentation to understand and run the project.

**Acceptance Criteria:**

- [ ] README.md with: project description, architecture diagram (text), design decisions, tech stack justification
- [ ] Installation instructions (local + Docker)
- [ ] Usage instructions with curl examples
- [ ] How to run tests (unit, integration, Playwright)
- [ ] Key findings and technical considerations
- [ ] AI usage declaration with link to prompts folder
- [ ] API_DOCS.md with all endpoints: method, path, description, request body, response body, status codes, examples

---

### US-026: Configure CI-Ready Scripts

**Description:** As a developer, I want scripts to easily run all tests and build the project.

**Acceptance Criteria:**

- [ ] `scripts/build.sh` - builds entire solution
- [ ] `scripts/test.sh` - runs all unit and integration tests
- [ ] `scripts/test-e2e.sh` - runs Playwright tests (requires running app)
- [ ] `scripts/run.sh` - runs API + Web locally
- [ ] All scripts documented in README

## Functional Requirements

- FR-1: The system must expose a REST API with endpoints: POST /process/start, POST /process/stop/{id}, GET /process/status/{id}, GET /process/list, GET /process/results/{id}
- FR-2: The system must expose bonus endpoints: POST /process/pause/{id}, POST /process/resume/{id}, POST /api/files/upload
- FR-3: The system must scan a configurable folder for .txt files when starting a process
- FR-4: The system must accept file uploads via multipart form data (single or multiple files)
- FR-5: The system must process documents in configurable batch sizes using real async operations
- FR-6: The system must extract per-file statistics: word count, line count, character count, top 10 frequent words
- FR-7: The system must generate AI-powered content summaries using a local Ollama LLM instance
- FR-8: The system must aggregate statistics across all files in a process result
- FR-9: The system must manage process states: PENDING, RUNNING, PAUSED, COMPLETED, FAILED, STOPPED
- FR-10: The system must enforce valid state transitions (e.g., only RUNNING can transition to PAUSED)
- FR-11: The system must persist all process data, results, and activity logs in SQLite via EF Core
- FR-12: The system must broadcast real-time updates via SignalR when state or progress changes
- FR-13: The system must support concurrent process execution without race conditions
- FR-14: The system must provide a Blazor Web App with dashboard, upload, and detail pages
- FR-15: The system must include Swagger/OpenAPI documentation at /swagger
- FR-16: The system must gracefully handle Ollama unavailability with fallback responses
- FR-17: The system must validate all inputs and return appropriate HTTP status codes
- FR-18: The system must log all significant events using structured logging (Serilog)

## Non-Goals

- No user authentication or authorization (open API)
- No support for non-text file formats (PDF, DOCX, etc.)
- No cloud deployment or CI/CD pipeline configuration
- No rate limiting or API throttling
- No file content encryption
- No multi-tenant support
- No database migration beyond initial setup
- No mobile-responsive UI (desktop-first is fine)

## Technical Considerations

### Architecture
- **Multi-project solution**: Api, Web, Shared, Tests, PlaywrightTests
- **Clean separation**: API layer → Service layer → Data layer
- **DI throughout**: All services registered via interfaces
- **Background processing**: `IHostedService` or `Channel<T>` for process queue

### Concurrency
- `ConcurrentDictionary` for in-memory process tracking
- `CancellationTokenSource` per process for stop/pause
- `SemaphoreSlim` for batch concurrency control
- EF Core with scoped `DbContext` per operation (no shared context across threads)

### Ollama Integration
- HTTP client calling Ollama REST API (`/api/generate`)
- Configurable model and endpoint via appsettings.json
- Timeout and retry policy with Polly
- Docker Compose includes Ollama service with model auto-pull

### Performance
- Batch processing prevents memory overload on large file sets
- Streaming file reads for large files (avoid loading entire file into memory)
- Progress tracking per-batch, not per-character

### Dependencies
- .NET 9
- Microsoft.EntityFrameworkCore.Sqlite
- Microsoft.AspNetCore.SignalR
- Serilog.AspNetCore + Serilog.Sinks.Console + Serilog.Sinks.File
- Swashbuckle.AspNetCore (Swagger)
- Microsoft.Playwright (E2E tests)
- Microsoft.AspNetCore.Mvc.Testing (integration tests)
- xUnit + FluentAssertions

## Success Metrics

- All 5 required API endpoints functional and returning correct HTTP status codes
- Process lifecycle works end-to-end: start → progress updates → completion with results
- Concurrent execution of 3+ processes without data corruption
- Large file (1MB+) processing completes without memory issues
- Blazor UI reflects real-time status via SignalR without page refresh
- `docker compose up` starts the full stack successfully
- All integration tests pass
- All Playwright E2E tests pass
- Full prompt history documented in `/prompts` folder

## Open Questions

- Should there be a maximum number of concurrent processes? (Suggest: configurable, default 5)
- Should the Ollama model be pulled automatically on first run or require manual setup? (Suggest: auto-pull in Docker, manual locally)
- Should activity logs be viewable via API endpoint? (Suggest: yes, as part of process detail)

## Parallelization Strategy

This project will be built using 3 parallel agent teams:

| Agent | Scope | User Stories |
|-------|-------|-------------|
| **Backend** | API + Processing Engine + Data Layer + SignalR | US-001 through US-016, US-020 |
| **Frontend** | Blazor Web App pages + SignalR client | US-017, US-018, US-019 |
| **QA** | Test data + Integration tests + Playwright + Docker | US-021, US-022, US-023, US-024, US-025, US-026 |

**Dependencies:**
- Frontend depends on Backend API being functional (Shared DTOs available first)
- QA integration tests depend on Backend API
- QA Playwright tests depend on both Backend + Frontend
- Docker Compose can be set up early, refined as projects finalize
