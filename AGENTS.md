# Repository Guidelines

## Project Structure & Module Organization

- `backend/` contains the .NET 8 API. Controllers define routes; `Services/` holds application logic; `Data/` contains EF Core setup; and `Models/`, `Dtos/`, and `Migrations/` define persistence and contracts. Static uploads live under `wwwroot/uploads/`.
- `EventBoard.Tests/` contains xUnit tests in `IntegrationTests/` and `UnitTests/`, with shared fixtures in `TestHelpers/`.
- `event-board-frontend/src/` contains the React/Vite client, organized into `components/`, `pages/`, `context/`, `hooks/`, and `services/`.
- Keep generated `bin/`, `obj/`, `dist/`, and `node_modules/` files out of commits.

## Build, Test, and Development Commands

Run commands from the repository root:

- `dotnet build backend/EventBoard.Api.csproj` - restore and compile the API.
- `dotnet run --project backend/EventBoard.Api.csproj` - start the backend.
- `dotnet test EventBoard.Tests/EventBoard.Tests.csproj` - run all .NET tests.
- `npm install --prefix event-board-frontend` - install frontend dependencies.
- `npm run dev --prefix event-board-frontend` - start Vite locally.
- `npm run build --prefix event-board-frontend` - create the production bundle.
- `npm run lint --prefix event-board-frontend` - run ESLint.

On Windows systems that block `npm.ps1`, use `npm.cmd` with the same arguments.

## Coding Style & Naming Conventions

Use four-space indentation in C#. Use PascalCase for types and public members, camelCase for locals and parameters, and `I` prefixes for interfaces. Keep nullable reference types clean, use async EF Core APIs, and return DTOs rather than entities.

Use functional React components, PascalCase filenames, camelCase variables, and single quotes in JSX modules. Follow existing CSS-module patterns.

## Testing Guidelines

Use xUnit, Moq, `WebApplicationFactory`, and EF Core InMemory patterns already present. Name tests after behavior, such as `MyEvents_ReturnsOnlyAuthenticatedUsersEvents`. Cover authorization, empty results, ownership isolation, and sensitive fields. Run backend tests and the frontend build before committing.

## Commit & Pull Request Guidelines

Prefer focused Conventional Commits, for example `feat: add user dashboard` or `fix: correct backend reference`. Pull requests should include a summary, linked issue or acceptance criteria, validation results, migration notes when applicable, and screenshots for UI changes.

## Security & Configuration

Never commit JWT secrets, production connection strings, refresh tokens, or sensitive uploads. Derive current-user identity from validated claims, not client-supplied ownership IDs. Include an EF Core migration whenever the persisted model changes.
