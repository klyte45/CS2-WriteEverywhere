# Id prefix / special **modes**

*v1: deferred. Do **not** confuse with settled **namespace** ushort ownership in [06](06-refresh-group-command-and-bridge.md).*

## Settled separately: namespaces + `RefreshGroupByMask`

- High 16 bits = **registration namespace** — [06](06-refresh-group-command-and-bridge.md) / [07](07-default-groups-and-formula-hooks.md).
- Family-style unfreeze via **`RefreshGroupByMask(uint b, uint f)`** with `(g & f) == b` is **settled** in [06](06-refresh-group-command-and-bridge.md). Exact ids share the same **`NativeHashSet`** as `(id, 0xffffffff)` — **single job pass**, deduped conditions. Distinct API name from `RefreshGroup(params uint[])`.

This file is only about extra **behaviour modes** (flags / opaque prefixes beyond ownership and that mask API).

## Why mode-prefixes were considered

Early brainstorming suggested encoding special modes in high bits / first characters of `updateGroupId`, e.g.:

- Skip local formulae but **do not** early-return the tree
- Skip local formulae but allow children to keep their own groups
- Family unfreeze by prefix match

## Settled default makes the first example redundant

PSL v1 default:

- Skip formulae dirty/eval when frozen
- **Always** continue DrawTree draw + child recursion
- Inheritance via `formulaeFrozen` walk state when Transform **`propagateFormulaeFrozen`** is true (default)

So “skip local but continue tree” is **not** a special prefix mode — it **is** Frozen.

“Skip local formulae but allow children to keep their own groups” is covered by **`propagateFormulaeFrozen = false`** on Transform ([02](02-psl-concept-and-lifecycle.md)) — not a deferred mode-prefix.
## v1 decision

**Defer** reserved mode / flag-bit schemes on top of the namespace layout. Doc default mode only in implementation epic.

## Future research topics (not designed)

| Idea | Open questions |
|------|----------------|
| Extra high-bit flags inside a namespace’s local space | Collision with free-form local ids; registration clarity |
| Explicit flags enum beside id | Cleaner than modes-in-bits; extra field / XML |
| Prefix / namespace family unfreeze | Largely covered by settled `RefreshGroupByMask`; further mode schemes still open |
| Child override under parent | Use **`propagateFormulaeFrozen = false`**; child buffers ignored only under **propagating** ancestors |

If revisited, prefer an **explicit flags enum** over opaque mode-prefixes so UI/bridge can show modes without bit-twiddling docs.

## Collision note

- Ownership / reserved namespaces: [06](06-refresh-group-command-and-bridge.md).
- Accidental same full `uint` across layouts still unfreeze together — coordinate via namespaces.
- Mode schemes on top would further shrink local space — another reason to defer.

## Follow-up

Track under [10](10-research-gaps-and-next.md) as optional future design pack — not a blocker for PSL v1 coding.
