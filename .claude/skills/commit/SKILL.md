---
name: commit
description: Use when creating a git commit in the audiary repo, or when writing or reviewing a commit message for it
---

# Commit

One commit per reviewed piece of work. In a `/build` run that is one per phase. All commits go
straight on `dev`. Never push and never switch branch.

## Message

```
<type>: <Subject>
```

| Type | For |
|---|---|
| `feat` | Behaviour a user or operator can see that was not there before |
| `fix` | Behaviour that was wrong and is now right |
| `refactor` | Code changed, behaviour the same |
| `test` | Tests only |
| `docs` | Documentation and specs only |
| `chore` | Build, CI, dependencies, configuration, agent setup |

- The subject is imperative and capitalised, with no trailing period. The whole line is 72
  characters or fewer.
- Say what changed, naming the thing. No filler ("various", "some", "improve", "update code"), no
  adjectives, no phase or plan numbers.
- The message is the subject line and nothing else. Never add a body. Pass it with `-m`, never
  with a heredoc or `-F`. When one line cannot name the work, it is more than one commit.

```
feat: Show favourite tracks on the album page
fix: Keep collection order after removing an album
refactor: Share the rating input between album pages
chore: Add agent workflow
```

Not:

```
feat: implemented the new rating feature as per phase 2
Various improvements and fixes
```

The `commit-msg` hook in `.githooks/` rejects a subject in another format and any message with a
body. Fix the message; do not bypass the hook. Before the first commit, check that
`git config core.hooksPath` prints `.githooks`; if not, set it.

## Staging

- Stage the work's files by path. Check `git status` first; do not use `git add -A`.
- Never stage `.env` files, secrets, `bin/`, `obj/` or `dist/`.
- Do not amend or rewrite earlier commits.
