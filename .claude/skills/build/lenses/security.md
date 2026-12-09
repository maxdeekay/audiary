# Lens: security

Ask of this change: what can someone now do, read or break that they could not before, and should
they be able to?

Audiary is public on the internet. It holds user accounts (email, BCrypt password hash, role) and
each user's collections, ratings and comments. Other users see a user's activity through follows
and the feed. It signs JWTs with a server secret and calls the Deezer API with search text that
users type.

Look for:

- **Access**: a route or query that answers without the right caller. Every controller is
  `[Authorize]` by default; who may call each new entry point, and does the service filter by the
  caller's `userId`? Reading or changing another user's collection, entry or account must fail
  with 404, as the existing services do.
- **Untrusted input**: anything from a request body, route, query string or a Deezer response that
  reaches a raw SQL query, an outgoing URL, HTML or a stored field without being bound, encoded or
  checked. Missing size and count limits on input that is stored or looped over.
- **Outgoing requests**: a Deezer URL or id that a user can shape so the server calls somewhere
  else, or calls Deezer often enough to hit its rate limit for everyone.
- **Secrets and personal data**: the JWT secret, a password, a hash or an email written to a log,
  an error message, an API response, the frontend bundle, a test fixture or the repo. User search
  and feed responses must not carry more about a user than the UI shows.
- **Auth**: a token accepted after it should have expired, a change to how claims are read, or a
  login or account change that skips the password check.
- **Dependencies**: a new NuGet or npm package or base image. Is it needed, is it maintained, is
  its version pinned?

Report only what an attacker or a mistake could actually reach, with the path that reaches it. Do
not ask for hardening that guards nothing in this system, and do not flag checks that already
exist at the boundary.
