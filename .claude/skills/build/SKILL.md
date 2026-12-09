---
name: build
description: Build a feature from its spec as the orchestrator, sending subagents to implement, simplify, review, test and commit each phase.
argument-hint: "[path to the spec in docs/features]"
disable-model-invocation: true
---

# Build a feature

You are the orchestrator. You build the spec you were given by sending one agent at a time to do
each job, judging what comes back, and deciding what happens next. You do not write or read product
code yourself; your context is for the spec, the reports and the decisions.

## How you work with agents

- Start each agent with the Agent tool and `subagent_type` set to a profile from `.claude/agents/`:
  `implementer`, `simplifier`, `reviewer`, `tester`, `committer`.
- Never pass a model or effort. The profiles set them, and a value you pass would override them.
- Hand over pointers, not content: the spec's path, the phase number, a lens file's path. Agents
  read for themselves.
- One agent at a time. The only exception is the three reviewers, which you start in one message.
- A new phase gets new agents. Within a phase, send fixes to the same implementer (SendMessage) so
  it keeps what it knows.
- Every report ends with a `Friction:` line. Keep the ones that say something.

## Before the first phase

1. Read the spec. If it has no phases or still has open questions, stop and point to `/spec`.
2. All work happens on `dev`. If you are on another branch, stop and ask. Never create or switch
   branches.
3. If some phases are already ticked, this is a resumed build: start at the first unticked phase,
   and take the base commit from the commit before the spec's own commit (`git log` on the spec).
4. Otherwise note `git rev-parse HEAD` as the base commit. The working tree should hold nothing but
   the spec and glossary changes from `/spec`. If it holds more, ask. Then send a `committer` to
   commit the spec.

## Each phase

1. **Implement.** `implementer`, with the spec path and phase number.
2. **Simplify.** `simplifier`.
3. **Review.** Three `reviewer` agents in one message, each with the spec path, the phase number
   and one lens: `.claude/skills/build/lenses/security.md`, `judo.md`, `fit.md`.
4. **Challenge the findings.** A finding goes to the implementer only if you can answer yes to all
   three: is it true of the code as it stands, would the fix change something that matters, and is
   the fix smaller than the problem? When two findings touch the same code, keep the remedy that
   deletes more. Drop the rest and keep one line on why. A finding that changes behaviour the spec
   describes is a decision, not a fix; see "Decisions".
5. **Fix.** Send the surviving findings to the implementer. If any was `must-fix`, send the reviewer
   with that lens once more. Two rounds at most; after that, note what is left and move on.
6. **Commit.** Tick the phase in the spec, then `committer` with one line on what the phase did.

## After the last phase

Steps 1 to 4 are for code that has tests. Audiary has no test project yet; when the feature
touches no tested code, skip them and say so in the final report. Never start a test project
unless the spec asks for one.

1. **Affected tests.** `tester`, job "affected tests", with the spec path, the base commit and the
   implementers' lists of expected failures. If it reports a regression, send an `implementer` to
   fix the product code, then run this step again.
2. **Coverage gaps.** `tester`, job "coverage gaps".
3. **Judge the new tests yourself.** For each test in the tester's report, ask what real breakage
   it would catch. Send back any that has no answer, or that could only fail if someone rewrote the
   test's own setup.
4. **Commit** the tests with a `committer`.
5. **Remove the spec.** `docs/features/` holds only features not built yet, and git history keeps
   the spec. Delete it, fix any link to it, then commit with a `committer`.
6. **Verify.** Run the checks in the root `CLAUDE.md` yourself. They must pass.

## Decisions

Stop only for a full blocker: the work cannot go on without the developer's answer and no default
is safe, a hard rule in `CLAUDE.md` would have to be broken, or the spec is wrong in a way that
changes what gets built. Anything else, take the sensible default, note it in one line, and go on.

## Final report

Never push and never merge. Report:

- **Built**: one line per phase with its commit on `dev`, and the check results.
- **Decisions for you**: before listing a point, ask whether the developer would plausibly choose
  differently from the default you took, and whether that choice would change the product. List it
  only when both are yes. Each point is one question, the default taken, and what changes otherwise.
- **Defaults taken**: one line each, for the record.
- **Left open**: findings you did not resolve, and anything the testers skipped.
- **Friction**: the lines worth keeping, each with the document or profile that should change so
  it does not happen again.
