# Frontend

React 19, TypeScript (strict), Vite 7, Tailwind v4, shadcn/ui (new-york) and react-router 7. The
app is mobile-first and dark only.

## Shape of a feature

- One folder per route under `src/` (`home/`, `search/`, `collections/`, `following/`, ...), with the
  page in `index.tsx` and its parts beside it. Copy `src/home/` or `src/collections/`.
- File names are kebab-case. Pages and app components use `export default function PascalCase`;
  hooks, providers and helpers use named exports.
- Import across folders with `@/` (which is `src/`). Within a feature folder, use relative imports.
- Code style is 2 spaces, double quotes, semicolons and trailing commas. No formatter enforces it, so
  match the file you are in.
- `erasableSyntaxOnly` and `verbatimModuleSyntax` are on: no enums (use an `as const` object), and
  type-only imports use `import type`.

## Talking to the API

- Add calls to the matching module in `src/api/`, one per backend resource, as small
  `export async function` wrappers around `get`, `post`, `patch` and `remove` from `client.ts`.
  Paths start with `/api/`.
- `client.ts` attaches the token, sends the user to `/auth?expired=true` on a 401, and shows a toast
  for every other failure. Callers must not show a second toast for a generic failure.
- There is no data-fetching library. Load data in `useEffect` with a `cancelled` flag and show
  `Spinner` while loading, as `src/home/index.tsx` does.
- In development, Vite proxies `/api` to the backend on port 5296. Leave `VITE_API_BASE_URL` empty
  locally.

## State

- Shared state is the collections context and your own avatar in the header. The collections
  context lives in `collections/types.ts`, its provider in `collection-provider.tsx` and its hook
  in `use-collections.ts`. Keep context, provider and hook in separate files like these, because
  the react-refresh lint rule needs it.
  After changing a collection, call `refresh()`. Your own avatar follows the same split in
  `users/own-avatar-context.ts`; after changing it, call `setAvatarUrl()`.
- Auth state is read from the JWT in localStorage via `src/lib/auth.ts` (`isAuthenticated`, `isTokenExpired`), not from context.

## Routes and layout

- Signed-in pages go inside the protected layout route in `App.tsx`. Only `/auth` is public.
- Tabs in the bottom bar come from the `links` array in `components/bottom-nav.tsx`.
- `Layout` is a full-height (`h-dvh`) column with a header, a scrolling `main` and the bottom nav.
  Design for a phone screen first.

## UI

- Use shadcn components from `components/ui/` and add new ones with the shadcn CLI. Leave the
  generated files in their own style.
- Theme colours are CSS variables in `src/index.css` (`@theme inline`). There is no Tailwind config
  file and no light theme.
- Icons come from `lucide-react`, toasts from `sonner`, animation from `motion/react`, and forms use
  react-hook-form with zod schemas in `src/lib/schemas.ts`.
