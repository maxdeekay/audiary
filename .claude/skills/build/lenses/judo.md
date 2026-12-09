# Lens: judo

Ask of this change: is there a different way to frame it that makes most of this code unnecessary?

A judo move uses what the codebase already has so that whole branches, helpers, modes or layers
disappear. You are not looking at how the lines are written; another step has tidied them. You are
looking at the shape the change commits to: its state model, where its logic lives, what it adds
that has to be understood from now on. If a finding could be written by someone who only saw the
changed lines, it is not yours.

Look for:

- **State that forces conditionals.** Flags, modes and nullable fields that every reader must
  branch on. Could a different model make the special case the normal case?
- **Logic in the wrong home.** Feature logic added to a shared path, or a rule re-stated at call
  sites when the thing that owns the concept could enforce it once.
- **A layer that transforms nothing.** A wrapper, mapper, interface or helper that passes through.
  What breaks if it is deleted?
- **Special cases bolted onto a flow.** One more `if` in a busy method. Would a simpler default
  flow, or one small type, remove the need for it?
- **A second way to do something.** The change adds a mechanism next to an existing one that
  nearly fits. Could the existing one be extended, or replaced, so there is still one?
- **An existing thing made simpler by this change.** Sometimes the new feature shows that older
  code was a special case of it. Say so.

Prefer remedies that delete. A remedy that moves code without lowering the number of things a
reader has to hold is not an improvement. Be ambitious: do not drop a finding because the change is
broad. State instead what it touches and whether behaviour stays the same.

If the shape holds up, say so and return nothing.
