# EventBoard frontend

This directory contains the React/Vite single-page application for EventBoard.

Use the repository [README](../README.md) for full-stack setup, Docker deployment, configuration, architecture, routes, validation, and acceptance evidence.

## Commands

Run from the repository root:

```powershell
npm install --prefix event-board-frontend
npm run dev --prefix event-board-frontend
npm run build --prefix event-board-frontend
npm run lint --prefix event-board-frontend
```

On Windows systems that block `npm.ps1`, use `npm.cmd`.

The local development API fallback is `http://localhost:5100/api`. The Docker image builds with `VITE_API_BASE_URL=/api`, and Nginx proxies browser requests to the internal API service.
