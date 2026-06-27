# Image Search Challenge

A full-stack app that takes a search query, retrieves images, processes them
(download, filter, resize), and displays the results.

- **Backend** — ASP.NET Core Web API (`backend/ImageSearch.Api`)
- **Frontend** — React + TypeScript + Vite + Tailwind (`frontend`)

> **Status:** end-to-end skeleton. The search endpoint currently returns
> placeholder images so the full request → response → render path works. The
> real Unsplash search, download, and resize pipeline lands in later slices.

## Prerequisites

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Node.js 20+](https://nodejs.org/) and npm

## Running the app

The backend and frontend run as two separate processes, so use two terminals.

### 1. Backend

```bash
cd backend/ImageSearch.Api
dotnet run
```

The API listens on `http://localhost:5290`.

### 2. Frontend

```bash
cd frontend
npm install   # first run only
npm run dev
```

The app is served at `http://localhost:5173` and calls the backend at
`http://localhost:5290`.

## Configuration

### Unsplash API key (required)

The app won't start without a valid Unsplash access key. The key is **never committed** to the repository and is **never sent to the frontend**.

**Local development — .NET User Secrets (recommended):**

```bash
cd backend/ImageSearch.Api
dotnet user-secrets set "Unsplash:AccessKey" "<your-key>"
```

Get a free key at [unsplash.com/developers](https://unsplash.com/developers).

**Other environments — environment variable:**

```bash
UNSPLASH__ACCESSKEY=<your-key>
```

(Double underscore maps to the `Unsplash:AccessKey` configuration path.)

### Other settings

| Setting | Where | Default | Purpose |
| --- | --- | --- | --- |
| `Cors:AllowedOrigins` | backend `appsettings.json` | `http://localhost:5173` | Front-end origin(s) allowed to call the API |
| `VITE_API_BASE_URL` | frontend `.env` (see `.env.example`) | `http://localhost:5290` | Base URL of the backend API |

If you run either side on a different port, update the matching setting above.

## Extensibility Constraints

Two deliberate trade-offs were made to keep scope contained. Both are straightforward to address in a production deployment.

### In-memory job state and SignalR backplane

Job progress is tracked entirely in-memory within the single API process. SignalR pushes events back to the specific connection that started the job, with no shared backplane. Running more than one API instance would break progress delivery — the instance that handles the background pipeline is not guaranteed to be the one holding the client's SignalR connection.

**Production fix:** Add a Redis backplane for SignalR (`AddStackExchangeRedis`) and move job state into a distributed cache or database. Redis handles both concerns with well-understood tooling.

### Single-project structure

The backend lives in one project (`ImageSearch.Api`). Domain logic (image selection, resize math), infrastructure (HTTP clients, disk I/O), and the web layer (controllers, SignalR hub) are separated by folder and interface but share a single assembly.

**How it would evolve:** A natural split is `ImageSearch.Core` (domain models, interfaces, orchestration logic), `ImageSearch.Infrastructure` (Unsplash client, image download/resize, disk storage), and `ImageSearch.Api` (controllers, SignalR hub, DI wiring). This keeps the domain free of framework dependencies and makes each layer independently testable. The single-project layout was chosen here to avoid cross-project ceremony for a self-contained challenge.
