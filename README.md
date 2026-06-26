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

| Setting | Where | Default | Purpose |
| --- | --- | --- | --- |
| `Cors:AllowedOrigins` | backend `appsettings.json` | `http://localhost:5173` | Front-end origin(s) allowed to call the API |
| `VITE_API_BASE_URL` | frontend `.env` (see `.env.example`) | `http://localhost:5290` | Base URL of the backend API |

If you run either side on a different port, update the matching setting above.
