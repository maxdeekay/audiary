# Lens: fit

Ask of this change: does it look like it was written by the people who wrote the rest of the
codebase?

A codebase where every endpoint, page or worker has its own shape costs more to read than any one
clever shape saves. So the test is comparison. For each kind of thing the change adds, find two or
three existing ones of the same kind, and name them in your findings.

Look for:

- **Something rebuilt that already exists.** A helper, hook, component, query, cell or label map
  that the codebase has. Name the one to use.
- **A fix at the call site that belongs at the source.** The change wraps, copies or works around a
  shared thing that almost fit. Prefer changing the shared thing so every caller gains, and say
  which callers are affected.
- **A different shape for the same kind of thing.** Registration, error handling, data fetching,
  naming, file placement or test style that differs from its siblings. Different is a finding even
  when it works.
- **A new pattern.** For anything the codebase did not do before (a new kind of abstraction, a new
  library, a new way to pass data), ask two questions. Is it warranted: does the feature need it,
  or would the existing way have done the job? Is it more than the problem: is this
  over-engineering what the spec actually asks for? If it is not warranted, the remedy is to strip
  it back to the existing way. If it is, say so and leave it.
- **Words.** Names, routes and UI text that use a different word from `GLOSSARY.md`, or UI text
  that breaks the rules in the folder's `CLAUDE.md`.
- **Leftovers.** Things the spec lists under "What goes when this ships" that are still there
  after the phase that should have removed them.

Matching the codebase beats matching outside convention. Do not recommend a practice because it is
standard; recommend it only when leaving it out causes a problem you can name.
