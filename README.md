# Audiary

A mobile-first app for collecting and rating albums. Search Deezer for music, build collections,
rate albums, mark favourite tracks and follow what your friends are listening to.

[audiary.net](https://audiary.net)

## Stack

- **Frontend**: React, TypeScript, Vite, Tailwind, shadcn/ui, lucide (`frontend/`)
- **Backend**: ASP.NET Core (.NET 10), Entity Framework Core (`backend/`)
- **Database**: PostgreSQL 17
- **Music data**: Deezer API (no key needed)

## Running locally

You need Docker, the .NET 10 SDK and Node.

```bash
docker compose up -d            # PostgreSQL on localhost:5434

cd backend && dotnet watch run  # API on http://localhost:5296; applies migrations on start

cd frontend && npm install && npm run dev   # http://localhost:5173, proxies /api to the backend
```

Sign-up is switched off, so add a user to the database to log in.

## Development

```bash
dotnet build backend                          # backend check
cd frontend && npm run lint && npm run build  # frontend checks
```

To add a migration, run this from `backend/`. It needs `dotnet tool install -g dotnet-ef`.

```bash
dotnet ef migrations add <Name> -o src/Data/Migrations
```

Commit messages are one line, `<type>: <Subject>`, where the type is `feat`, `fix`, `refactor`,
`test`, `docs` or `chore`. Enable the hook that checks this once per clone:

```bash
git config core.hooksPath .githooks
```

## Configuration

| Setting | Where |
|---|---|
| `ConnectionStrings:Default` | Backend. Set in `appsettings.Development.json` locally, and in the env var `ConnectionStrings__Default` in production |
| `Jwt:Secret` | Backend. Set in `appsettings.Development.json` locally, and in the env var `Jwt__Secret` in production |
| `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpirationInDays` | Backend `appsettings.json` |
| `VITE_API_BASE_URL` | Frontend `.env`, read at build time. Leave it empty locally; set it to the API's origin for production |

CORS origins are set in `backend/Program.cs`.

## Deployment

The backend ships as the container in `backend/Dockerfile`, which listens on port 8080. It applies
pending migrations when it starts. The frontend is a static build (`npm run build` → `dist/`) that
is hosted separately.

## Working with Claude Code

Agent context lives in `CLAUDE.md` (with one per folder in `backend/` and `frontend/`) and
`GLOSSARY.md`. Feature work follows this flow:

1. `/spec <idea>` interviews you and writes a spec to `docs/features/`.
2. `/build docs/features/<slug>.md` builds it phase by phase on `dev`, one commit per phase, with
   agents from `.claude/agents/` that implement, simplify, review and commit.
