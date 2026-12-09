# Spec template

A spec records decisions. It holds no code and no file-by-file steps: the implementer works those
out from the codebase, and paths written here go stale. Name things by their glossary term. Leave
out any section that has nothing to say.

```markdown
# <Feature name>

## Why

The problem, from the point of view of the person who has it. Two to five lines.

## What

What a user or operator can do or see when this ships. Describe behaviour, including what happens
when things go wrong.

## Decisions

- One line per decision made in the interview, with its reason when the reason is not obvious.
- Include the ones that say no: what was considered and turned down, and why.

## Out of scope

- What this spec does not do. Link the brief of anything that was cut off.

## What goes when this ships

- Code, scripts, docs and UI text that become wrong or unused, so they are removed in the same
  work.

## Phases

- [ ] **1. <Name>**: what this slice delivers, in one or two sentences. Done when: something a
  reviewer can check by running or reading.
- [ ] **2. <Name>**: ...
```

## Rules for phases

- Two to five. Each one is a slice through every layer it needs (data, API, UI), not a layer on its
  own, so the application works after every phase and each phase is one commit.
- Order them so the riskiest decision is tested first.
- Everything under "What goes when this ships" belongs to a phase.
- A spec is ready when it has no open questions. If one remains, the interview is not finished.
