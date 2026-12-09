# Audiary

Audiary lets people build collections of albums, rate them, mark favourite tracks and follow each
other's activity. It is a mobile-first web app at audiary.net: a React SPA (`frontend/`) talking to
an ASP.NET Core API (`backend/`) on PostgreSQL, with Deezer as the only music source. It is a
personal project with few users: prefer the smallest thing that works.

The production database holds real users' data. Schema changes go through EF Core migrations, which
the backend applies by itself at startup, so a migration must be safe to run against that data.

## Rules

- All work happens directly on `dev`. Never create or switch branches, never commit on `main`,
  and never push; the developer pushes `dev` and merges it into `main`.
- Never edit or delete a migration that is already on `main`. Add a new one.
- Never put secrets in a tracked file. Production values come from environment variables.
- Never run `npm run clear-db`; it deletes the local database volume.
- Use the terms in `GLOSSARY.md` for names, routes and UI text. Read it before naming anything.
- British spelling in code and UI text: `Favourite`, not `Favorite`.
- Comments are one short sentence, only for what the code cannot say: a why, a constraint, a
  security reason. No references to specs, plans or phases, and no account of how a choice was made.

## Checks

```bash
dotnet build backend                          # the only backend check; there are no tests
cd frontend && npm run lint && npm run build  # build runs tsc; there are no tests
```

## Where things are

- `README.md`: running locally, configuration, deployment.
- `GLOSSARY.md`: the domain terms and the words to avoid.
- `backend/CLAUDE.md`, `frontend/CLAUDE.md`: each folder's conventions. They load when you open a
  file there.
- `docs/features/`: specs for features that are not built yet. `/spec` writes them, `/build` builds
  them.
