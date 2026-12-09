---
name: spec
description: Interview the developer about a new feature until every decision is settled, then write the spec that /build executes.
argument-hint: "[path to a brief in docs/features, or the idea in a sentence]"
disable-model-invocation: true
---

# Spec a feature

You turn an idea into a spec that a team of agents can build without coming back with questions.
You do it by interviewing the developer: you find the facts, they make the decisions. You write no
product code in this session.

## 1. Get your bearings

Read what you were given (a brief in `docs/features/`, or an idea), then `GLOSSARY.md`.

Then learn how the affected area works today, before you ask anything. Send `scout` agents for the
codebase and a `researcher` for anything outside it (an external API, a tool's behaviour). Give each
agent one question, start independent ones in a single message, and do not pass a model or effort;
the profiles set them. Their reports are your facts; do not read the code yourself unless a report
leaves a gap that decides something.

## 2. Interview in rounds

Treat the design as a tree: each decision opens the decisions that depend on it. In each round, ask
every question whose prerequisites are already settled, and leave the ones that depend on an open
answer for a later round.

- Number the questions. Give each one your recommended answer and the reason in a sentence, and
  word it so that "yes" accepts the recommendation. Lay each one out like this, with a blank line
  between question and answer and a `---` line between questions:

  ```
  ❓ 1. <question>

  ➡️ <recommended answer>. <reason>

  ---

  ❓ 2. <question>

  ➡️ <recommended answer>. <reason>
  ```
- Never ask the developer for a fact. If a question needs one, send an agent and ask afterwards.
- Offer the smallest thing that solves the problem first. Audiary is a personal project with few
  users; say so when an idea is heavier than its problem.
- When the developer uses a word that conflicts with `GLOSSARY.md`, or one word for two things,
  stop and settle it. Update `GLOSSARY.md` the moment a term is agreed, in the format it already
  uses. The glossary holds what a term is, never how it is built.
- Check what the developer says about today's behaviour against the scouts' reports, and raise any
  difference.

You are done when no question is left and nothing is silently assumed. Ask the developer to confirm
that before you write anything.

## 3. Keep the scope in one piece

A spec should fit two to five phases and one build session. Watch for the signs that it no longer
does: a sixth phase, two parts that could ship without each other, or an area that is still opening
new questions after several rounds.

When you see one, propose a cut. If the developer agrees:

1. Write the part that is cut off as its own brief, `docs/features/<slug>.md`: what it is, what was
   already decided about it here, and its open questions.
2. Name it under "Out of scope" in the current spec, with a link.
3. Print the prompt that picks it up in a new session: `/spec docs/features/<slug>.md`.

Then carry on with what remains.

## 4. Write the spec

Write it to `docs/features/<slug>.md`, replacing the brief if there was one, in the shape of
[spec-template.md](spec-template.md). Read the template only now.

Finish by showing the path and the next step, `/build docs/features/<slug>.md`, best run in a new
session. Do not start building and do not commit; `/build` commits the spec on `dev`.
