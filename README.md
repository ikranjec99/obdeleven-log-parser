# OBDeleven Log Parser

Got a check engine light. Built a full diagnostic-log pipeline anyway.

Takes an OBDeleven export (plain text) and turns it into structured, typed data —
then serves it through an ASP.NET Core API and a React dashboard with a searchable
fault timeline and sensor charts.

![OBDeleven Log Parser](docs/screenshot.webp)

**Pipeline: CLI → REST API → React visualization**

```
OBDeleven_Log.txt
      │
      ▼
┌─────────────────────┐   ┌──────────────────────────┐   ┌─────────────────────┐
│  OBDelevenLogParser │   │ OBDelevenLogParser.Api   │   │        web/         │
│  .Core (library)    │◄──│ ASP.NET Core (net10)     │◄──│ React 19 + Zustand  │
│  parsing → typed    │   │ upload · validate · serve│   │ timeline · charts   │
│  models             │   └──────────────────────────┘   └─────────────────────┘
│         ▲           │
│  .Cli (tool)        │
└─────────────────────┘
```

| Project | What it is |
|---|---|
| `src/OBDelevenLogParser.Core` | Pure parsing library — no CLI/API dependencies. Text log → typed C# models (`OBDLog`, `EcuModule`, `FaultEntry`, timeline events). |
| `src/OBDelevenLogParser.Cli` | Console tool that parses a log and prints/writes JSON. |
| `src/OBDelevenLogParser.Api` | ASP.NET Core Minimal API: multipart upload, validation, typed JSON, flattened timeline endpoint. Storage behind `ILogRepository` (in-memory or SQLite via Dapper), OpenAPI/Swagger included. |
| `tests/OBDelevenLogParser.Tests` | xUnit unit tests for the parser, timeline and CLI argument handling. |
| `tests/OBDelevenLogParser.Api.Tests` | xUnit integration tests that host the API with `WebApplicationFactory` (upload validation, 404/422 paths, round-trips). |
| `web/` | React 19 + TypeScript + Zustand frontend: drag-and-drop upload, searchable/filterable timeline, sensor charts (Recharts). |

## Quick start

### Docker (no .NET or Node needed)

```bash
docker compose up --build
```

Then open **http://localhost:8080** for the UI. The API is also reachable
directly at **http://localhost:5085** (`/health`, `/api/logs`).

- `web` container: nginx serving the built SPA, reverse-proxying `/api` and
  `/health` to the `api` container (same origin — no CORS anywhere).
- `api` container: .NET 10 minimal-API build configured with `Storage__Provider=Sqlite`,
  writing to a named `logs-data` volume — uploaded logs survive container restarts.
- Interactive API docs (Swagger) at **http://localhost:5085/swagger**.

### Manually

```bash
# API
dotnet run --project src/OBDelevenLogParser.Api --urls http://localhost:5085

# Web (Node 20+)
cd web
npm install
npm run dev
```

## CLI usage

```bash
dotnet run --project src/OBDelevenLogParser.Cli -- --input path/to/OBDeleven_Log.txt
dotnet run --project src/OBDelevenLogParser.Cli -- --input path/to/OBDeleven_Log.txt -o log.json
```

Options can be written in long, short, or equals form, and the input path can be
positional. With no input path the tool looks for `OBDeleven_Log.txt` in the
current directory.

## Storage

The API talks to storage through `ILogRepository`, chosen at startup by
configuration (`Storage:Provider`, env var `Storage__Provider`):

| Provider | Config | When |
|---|---|---|
| `InMemory` (default) | — | Demo/dev, zero setup — data resets on restart |
| `Sqlite` | `Storage:SqlitePath` (default `data/logs.db`) | Durable single-file storage, written with Dapper |

```bash
# run the API against a real file
Storage__Provider=Sqlite dotnet run --project src/OBDelevenLogParser.Api
```

## API

Base URL: `http://localhost:5085` — opening it takes you straight to the
Swagger UI (`/` redirects to `/swagger`).

| Method | Path | Description | Errors |
|---|---|---|---|
| `GET` | `/health` | Health probe — `self` plus a SQLite probe when using SQLite storage; `503` if storage is down | — |
| `POST` | `/api/logs` | Multipart upload (`file` field, `.txt`/`.log`, max 5 MB) → `201` + `LogSummary` + `Location` | `400` empty/bad type · `413` too large · `422` not an OBDeleven export · `429` rate limit (30 uploads/min per IP) |
| `GET` | `/api/logs` | List stored logs (summaries) | — |
| `GET` | `/api/logs/{id}` | Full typed log (camelCase JSON) | `404` |
| `GET` | `/api/logs/{id}/timeline` | Flattened chronological fault events (for tables/charts) | `404` |
| `DELETE` | `/api/logs/{id}` | Remove a log | `404` |

All errors share one shape: `{"error": "human-readable message"}`.

Small production touches: responses are gzipped when the client supports it,
the two read-by-id endpoints are output-cached for one minute (stored logs are
immutable), and the Swagger UI assets are vendored under
`src/OBDelevenLogParser.Api/wwwroot/swagger` (swagger-ui-dist 5.36.0) so the
docs need no internet access.

## Tests

```bash
dotnet test
```

42 tests across the parser, the timeline builder, CLI argument helpers, and the
API (integration tests spin the real app in-memory via `WebApplicationFactory`,
including an end-to-end SQLite test that proves uploaded logs survive an app
restart). CI (GitHub Actions) builds and tests both the .NET solution and the
web frontend on every push.

## Design notes & tradeoffs

- **Storage behind an interface**: `InMemoryLogRepository` for zero-setup demos,
  `SqliteLogRepository` (Dapper, WAL mode) for durability. Swapping in
  EF Core/PostgreSQL is a single-class change.
- **Validation at the edge**: extension allowlist, size cap, and a
  "does this look like an export?" check (no modules *and* no VIN → `422`), so
  garbage files fail loudly instead of returning empty results.
- **`Core` has zero dependencies** beyond the BCL — the parsing logic is testable
  without hosting anything.
- **Zustand only** on the frontend, with a race-condition guard: a stale fetch
  cannot overwrite a newer log selection.

## Requirements

- Docker (easiest — `docker compose up --build`, nothing else required), **or**
- .NET 10 SDK + Node 20+ (local development)
- OBDeleven log file exported from the [OBDeleven app](https://obdeleven.com)

## Background

Full write-up on how this was built and what I learned along the way:
[ikranjec99.github.io/blog/obdeleven-log-parser](https://ikranjec99.github.io/blog/obdeleven-log-parser/)

## License

See [LICENSE](LICENSE).
