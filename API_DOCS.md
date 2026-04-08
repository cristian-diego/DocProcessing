# DocProcessor API Documentation

Base URL: `http://localhost:5000`

All responses use standard HTTP status codes. Successful responses return JSON. Error responses use the [RFC 7807 Problem Details](https://tools.ietf.org/html/rfc7807) format for validation errors.

---

## Standard Response Format

### ProcessResponse

```json
{
  "process_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "status": "RUNNING",
  "progress": {
    "total_files": 10,
    "processed_files": 4,
    "percentage": 40
  },
  "started_at": "2026-04-07T10:30:00Z",
  "estimated_completion": "2026-04-07T10:35:00Z",
  "results": null,
  "error_message": null
}
```

### Status Values

| Status | Description |
|--------|-------------|
| `PENDING` | Process created, not yet started |
| `RUNNING` | Actively processing files |
| `PAUSED` | Processing paused by user |
| `COMPLETED` | All files processed successfully |
| `FAILED` | Processing encountered an error |
| `STOPPED` | Processing stopped by user |

---

## Endpoints

### POST /process/start

Start a new document processing job.

**Request Body (optional):**

```json
{
  "folder_path": "/path/to/text/files",
  "batch_size": 5
}
```

| Field | Type | Required | Default | Description |
|-------|------|----------|---------|-------------|
| `folder_path` | string | No | Value from `ProcessingOptions:DefaultFolder` | Path to folder containing `.txt` files |
| `batch_size` | integer | No | Value from `ProcessingOptions:DefaultBatchSize` | Number of files to process concurrently per batch |

**Response:** `202 Accepted`

```json
{
  "process_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "status": "PENDING",
  "progress": {
    "total_files": 0,
    "processed_files": 0,
    "percentage": 0
  },
  "started_at": null,
  "estimated_completion": null,
  "results": null,
  "error_message": null
}
```

**Error Responses:**

| Status | Condition |
|--------|-----------|
| `400 Bad Request` | Folder does not exist or contains no `.txt` files |

**curl Example:**

```bash
# With default folder
curl -X POST http://localhost:5000/process/start \
  -H "Content-Type: application/json" \
  -d '{}'

# With custom folder and batch size
curl -X POST http://localhost:5000/process/start \
  -H "Content-Type: application/json" \
  -d '{"folder_path": "../../testdata", "batch_size": 3}'
```

---

### POST /process/stop/{processId}

Stop a running or paused process. Triggers cooperative cancellation.

**Path Parameters:**

| Parameter | Type | Description |
|-----------|------|-------------|
| `processId` | GUID | The process identifier |

**Response:** `200 OK`

```json
{
  "process_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "status": "STOPPED",
  "progress": {
    "total_files": 10,
    "processed_files": 4,
    "percentage": 40
  },
  "started_at": "2026-04-07T10:30:00Z",
  "estimated_completion": null,
  "results": null,
  "error_message": null
}
```

**Error Responses:**

| Status | Condition |
|--------|-----------|
| `404 Not Found` | Process does not exist |
| `409 Conflict` | Process is already in a terminal state (COMPLETED, FAILED, STOPPED) |

**curl Example:**

```bash
curl -X POST http://localhost:5000/process/stop/3fa85f64-5717-4562-b3fc-2c963f66afa6
```

---

### POST /process/pause/{processId}

Pause a running process. Only processes with status `RUNNING` can be paused.

**Path Parameters:**

| Parameter | Type | Description |
|-----------|------|-------------|
| `processId` | GUID | The process identifier |

**Response:** `200 OK`

```json
{
  "process_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "status": "PAUSED",
  "progress": {
    "total_files": 10,
    "processed_files": 6,
    "percentage": 60
  },
  "started_at": "2026-04-07T10:30:00Z",
  "estimated_completion": null,
  "results": null,
  "error_message": null
}
```

**Error Responses:**

| Status | Condition |
|--------|-----------|
| `404 Not Found` | Process does not exist |
| `409 Conflict` | Process is not in RUNNING state |

**curl Example:**

```bash
curl -X POST http://localhost:5000/process/pause/3fa85f64-5717-4562-b3fc-2c963f66afa6
```

---

### POST /process/resume/{processId}

Resume a paused process. Only processes with status `PAUSED` can be resumed.

**Path Parameters:**

| Parameter | Type | Description |
|-----------|------|-------------|
| `processId` | GUID | The process identifier |

**Response:** `200 OK`

```json
{
  "process_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "status": "RUNNING",
  "progress": {
    "total_files": 10,
    "processed_files": 6,
    "percentage": 60
  },
  "started_at": "2026-04-07T10:30:00Z",
  "estimated_completion": "2026-04-07T10:35:00Z",
  "results": null,
  "error_message": null
}
```

**Error Responses:**

| Status | Condition |
|--------|-----------|
| `404 Not Found` | Process does not exist |
| `409 Conflict` | Process is not in PAUSED state |

**curl Example:**

```bash
curl -X POST http://localhost:5000/process/resume/3fa85f64-5717-4562-b3fc-2c963f66afa6
```

---

### GET /process/status/{processId}

Get the current status and progress of a process.

**Path Parameters:**

| Parameter | Type | Description |
|-----------|------|-------------|
| `processId` | GUID | The process identifier |

**Response:** `200 OK`

```json
{
  "process_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "status": "RUNNING",
  "progress": {
    "total_files": 10,
    "processed_files": 7,
    "percentage": 70
  },
  "started_at": "2026-04-07T10:30:00Z",
  "estimated_completion": "2026-04-07T10:33:00Z",
  "results": null,
  "error_message": null
}
```

**Error Responses:**

| Status | Condition |
|--------|-----------|
| `404 Not Found` | Process does not exist |

**curl Example:**

```bash
curl http://localhost:5000/process/status/3fa85f64-5717-4562-b3fc-2c963f66afa6
```

---

### GET /process/list

List all processes, optionally filtered by status.

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| `status` | string | No | Filter by status (case-insensitive): `PENDING`, `RUNNING`, `PAUSED`, `COMPLETED`, `FAILED`, `STOPPED` |

**Response:** `200 OK`

```json
[
  {
    "process_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "status": "COMPLETED",
    "progress": {
      "total_files": 10,
      "processed_files": 10,
      "percentage": 100
    },
    "started_at": "2026-04-07T10:30:00Z",
    "estimated_completion": null,
    "results": null,
    "error_message": null
  }
]
```

**curl Examples:**

```bash
# List all processes
curl http://localhost:5000/process/list

# List only running processes
curl "http://localhost:5000/process/list?status=running"

# List completed processes
curl "http://localhost:5000/process/list?status=COMPLETED"
```

---

### GET /process/results/{processId}

Get the full results of a completed process, including per-file statistics and word frequency analysis.

**Path Parameters:**

| Parameter | Type | Description |
|-----------|------|-------------|
| `processId` | GUID | The process identifier |

**Response:** `200 OK`

```json
{
  "process_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "status": "COMPLETED",
  "progress": {
    "total_files": 3,
    "processed_files": 3,
    "percentage": 100
  },
  "started_at": "2026-04-07T10:30:00Z",
  "estimated_completion": null,
  "results": {
    "total_words": 15420,
    "total_lines": 892,
    "total_characters": 98541,
    "most_frequent_words": [
      { "word": "the", "count": 423 },
      { "word": "and", "count": 287 },
      { "word": "of", "count": 245 }
    ],
    "files_processed": [
      {
        "file_name": "document1.txt",
        "word_count": 5200,
        "line_count": 310,
        "character_count": 33100
      },
      {
        "file_name": "document2.txt",
        "word_count": 4800,
        "line_count": 280,
        "character_count": 30441
      }
    ],
    "summary": "The documents cover topics related to..."
  },
  "error_message": null
}
```

**Error Responses:**

| Status | Condition |
|--------|-----------|
| `404 Not Found` | Process does not exist |
| `409 Conflict` | Process is in PENDING or RUNNING state (results not yet available) |

Note: PAUSED, STOPPED, and FAILED processes may return partial results.

**curl Example:**

```bash
curl http://localhost:5000/process/results/3fa85f64-5717-4562-b3fc-2c963f66afa6
```

---

### POST /api/files/upload

Upload one or more `.txt` files for processing.

**Request:** `multipart/form-data`

| Field | Type | Description |
|-------|------|-------------|
| `files` | file(s) | One or more `.txt` files. Max 10 MB per file. |

**Response:** `200 OK`

```json
[
  {
    "file_name": "document1.txt",
    "file_size": 15234,
    "saved_path": "/uploads/a1b2c3d4_document1.txt",
    "success": true,
    "error": null
  },
  {
    "file_name": "image.png",
    "file_size": 204800,
    "saved_path": "",
    "success": false,
    "error": "Only .txt files are allowed."
  }
]
```

**Error Responses:**

| Status | Condition |
|--------|-----------|
| `400 Bad Request` | No files were uploaded |

Each file in the batch is validated independently. Failed files do not prevent successful files from being saved.

**curl Example:**

```bash
# Upload a single file
curl -X POST http://localhost:5000/api/files/upload \
  -F "files=@document1.txt"

# Upload multiple files
curl -X POST http://localhost:5000/api/files/upload \
  -F "files=@document1.txt" \
  -F "files=@document2.txt" \
  -F "files=@document3.txt"
```

---

### GET /health

Health check endpoint.

**Response:** `200 OK`

```json
{
  "status": "healthy"
}
```

**curl Example:**

```bash
curl http://localhost:5000/health
```

---

## SignalR Hub

**Endpoint:** `/hubs/process`

The SignalR hub pushes real-time events to connected clients.

### Events

| Event | Parameters | Description |
|-------|-----------|-------------|
| `ProcessStatusChanged` | `processId` (string), `status` (string) | Fired when a process transitions to a new status |
| `ProcessProgressUpdated` | `processId` (string), `processed` (int), `total` (int), `percentage` (int) | Fired after each batch completes |
| `ProcessCompleted` | `processId` (string) | Fired when processing finishes successfully |
| `ProcessFailed` | `processId` (string), `error` (string) | Fired when processing encounters an error |

### JavaScript Connection Example

```javascript
const connection = new signalR.HubConnectionBuilder()
    .withUrl("http://localhost:5000/hubs/process")
    .build();

connection.on("ProcessProgressUpdated", (processId, processed, total, percentage) => {
    console.log(`Process ${processId}: ${percentage}% (${processed}/${total})`);
});

connection.start();
```
