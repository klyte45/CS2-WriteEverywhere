# Default groups and formula hooks

*Settled revision: WE may ship built-in groups + formula annotations; mods claim namespaces then register ids.*

## Role split

| Actor | Owns |
|-------|------|
| **WE** | Buffer + Frozen mechanism; **namespace `0x0000`**; **built-in group constants**; **annotations** on those formulae for UI autosuggest; register/refresh APIs; may `RefreshGroup` for domains WE already observes |
| **Other mods** | `RegisterUpdateGroupNamespace` then domain ids; call `RefreshGroup` when those domains change |

## Why multi-group + builtins

Different formulae on the same node can depend on different variables (e.g. day/night vs line vehicle destination). A single id cannot express that cleanly.

WE builtin formulae can declare which update groups they need so the frontend can **union** those ids into the node’s buffer when the user uses those formulae.

## Built-in / default groups (design)

WE’s namespace is **`0x0000`** → internal ids **`0x00000000`–`0x0000FFFF`**. Other mods cannot claim that namespace or register groups under it ([06](06-refresh-group-command-and-bridge.md)).

Also reserved (claim still required with the owning **`Assembly`** before group register; short name only gates who may claim):

| Namespace | Restricted short name check |
|-----------|-----------------------------|
| `0xF450` | `AddressesCS2` |
| `0xF451` | `ExtendedTransportManager` |
| `0xF452`–`0xF45F` | **Nobody** (map value `null`) |

Other mods pick any **unclaimed, non-forbidden** `ushort` namespace(s) (**up to 4** per **`Assembly`**), register them with that assembly object, then use ids `(ns << 16) | local`.

WE may document and register builtins under `0x0000`, and refresh them when applicable.

**Locked builtin ids** (PSL-07 / `WEBuiltinUpdateGroups` enum — value == group id; do not renumber silently):

| Member | Id | Locale key (= `0xXXXXXXXX`) | Typical refresh |
|--------|----|-----------------------------|-----------------|
| `NeverUpdating` | `0x00000000` | `0x00000000` | Never (no routine RefreshGroup) |
| `DayNightTod` | `0x00000601` | `0x00000601` | When lighting/TOD band changes |

Annotated WE formulae (v1):

| Formula | Required groups |
|---------|-----------------|
| `WECalendarFn.GetTimeStringWeLocale` | DayNightTod |

Id **`0x00000000`** (`NeverUpdating`) is a valid WE-builtin membership value; it is not “off.” Off remains an **empty buffer**.

WE does **not** yet observe TOD/destination domain events itself; `RefreshGroup` for these ids is for mods / future WE observers.

## Formula annotations

Builtin (and later mod-exposed) formulae carry metadata such as `RequiredUpdateGroups: uint[]` on `WEFormulaAttribute`.

Frontend behaviour (design):

1. User assigns / edits a formula that has annotations.
2. Floating update-groups window **offers or auto-unions** those group ids into the branch’s buffer (deduped) via `suggestUpdateGroupsFromFormulae` ([09](09-serialization-and-xml.md)).
3. Clear which entries were auto-suggested vs user-authored (i18n later).
4. Removing a formula may offer to drop groups that were only suggested by that formula — **locked no silent remove** (gap #4 / PSL-06).

Custom free-form formulae without annotations → no autosuggest.

## Author guidance

- Use PSL (non-empty buffer) when content is **event-driven** across one or more domains.
- Leave buffer **empty** when content must poll every formulae interval.
- Prefer annotated builtins / registered groups over raw hex when available.
- Mod authors: **claim namespace(s) first** (**≤ 4**), then register group ids under those high-16 bits.

## Non-goals

- Encoding multiple **modes** in one `uint` via opaque prefixes ([08](08-id-prefix-special-cases.md) deferred) — **namespaces** are settled in [06](06-refresh-group-command-and-bridge.md).
- Reverse-index unfreeze as a v1 requirement ([03](03-update-group-id-type-tradeoffs.md)).
