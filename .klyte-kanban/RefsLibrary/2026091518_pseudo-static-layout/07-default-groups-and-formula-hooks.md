# Default groups and formula hooks

*Settled stance: WE is the tool, not the updater intelligence.*

## Settled direction

WE ships the **mechanism only**:

- `updateGroupId` field + **8-digit hex** / picker UI
- `WEFormulaeFrozen` lifecycle
- Registration bridge for picker entries
- `RefreshGroup` thaw API

WE does **not** ship a built-in catalog of default update groups (time-of-day, weather, vehicle events, etc.).

## Why

Most “when should this layout re-eval?” knowledge lives in **gameplay mods** (ADR, transit UIs, weather controllers, etc.). Those mods already know domain events; they should:

1. Register a group id + locale key for authoring convenience.
2. Call `RefreshGroup(id)` when their domain state changes.

Keeping catalogs out of WE avoids:

- Hard-coding game semantics into a text-layout tool
- Version coupling between WE and every consumer domain
- Competing “official” group lists across mods

## Formula conventions (documentation only)

Without shipping ids, docs / wiki may suggest **conventions** for community mods, e.g.:

| Convention idea | Example id (illustrative) | Owner |
|-----------------|---------------------------|-------|
| Clock / TOD | `0x4B450001` | Time/weather mod |
| Line / vehicle | `0x4B450002` | Transit UI mod |
| Building state | `0x4B450003` | Economy / ADR |

These are **not** reserved by WE and are **not** registered unless a mod does so.

## Formulas that “seem to take advantage”

Dynamic formulae that change rarely (building name once, static address, one-shot spawn text) benefit from PSL **when an external event** can thaw. Continuous formulae (seconds clock, flashing) should keep `updateGroupId == 0` or thaw every tick (defeating PSL).

Guidance for layout authors:

- Use PSL when content is event-driven.
- Leave group `0` when content must poll every formulae interval.

## Optional later: WE-owned samples

If WE ever ships sample layouts that demonstrate PSL, prefer:

- Document-only sample ids, or
- A **dev/sample** registration behind an explicit sample assembly

Not a production default catalog in core WE.
