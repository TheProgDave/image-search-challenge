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

## Running with Docker

The quickest way to run the whole app. Requires [Docker](https://docs.docker.com/get-docker/) with Compose.

```bash
cp .env.example .env   # then paste your Unsplash access key into .env
docker compose up --build
```

- Frontend: <http://localhost:5173>
- API: <http://localhost:5290>

Processed images persist in the `image-storage` volume across restarts.

## Running the app locally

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

## Technologies

### Backend
| Technology | Role |
| --- | --- |
| ASP.NET Core 10 | Web API framework |
| C# 13 | Language |
| ASP.NET Core SignalR | Real-time job progress push |
| SkiaSharp | Image decode and resize |
| Unsplash API | Image search source |
| xUnit | Unit tests |

### Frontend
| Technology | Role |
| --- | --- |
| React 19 | UI framework |
| TypeScript 6 | Language |
| Vite 8 | Dev server and bundler |
| Tailwind CSS 4 | Styling |
| `@microsoft/signalr` | SignalR client |
| oxlint | Linter |
