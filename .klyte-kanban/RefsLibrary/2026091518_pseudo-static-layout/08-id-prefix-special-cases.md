# Id prefix / special cases

*v1: deferred. Default Frozen behaviour is already “skip formulae, continue draw/tree”.*

## Why prefixes were considered

Early brainstorming suggested encoding special modes in high bits / first characters of `updateGroupId`, e.g.:

- Skip local formulae but **do not** early-return the tree
- Skip local formulae but allow children to keep their own groups
- Family thaw by prefix match

## Settled default makes the first example redundant

PSL v1 default:

- Skip formulae dirty/eval when frozen
- **Always** continue DrawTree draw + child recursion
- Inheritance via `formulaeFrozen` walk state (child authored ids ignored under ancestor)

So “skip local but continue tree” is **not** a special prefix mode — it **is** Frozen.

## v1 decision

**Defer** reserved prefix / flag-bit schemes. Doc default mode only in implementation epic.

## Future research topics (not designed)

| Idea | Open questions |
|------|----------------|
| High-bit flags on `uint` | Collision with free-form author ids; registration clarity |
| Explicit flags enum beside id | Cleaner than prefixes; extra field / XML |
| Prefix family thaw | `RefreshGroup` matching rules; accidental mass thaw |
| Child override under parent | Conflicts with settled “child id useless” rule |

If revisited, prefer an **explicit flags enum** over opaque prefixes so UI/bridge can show modes without bit-twiddling docs.

## Collision note for free-form ids

Authors and mods pick arbitrary `uint` values. Reserving numeric ranges for prefixes would shrink usable space and confuse mod authors hard-coding constants. Another reason to defer.

## Follow-up

Track under [10](10-research-gaps-and-next.md) as optional future design pack — not a blocker for PSL v1 coding.
