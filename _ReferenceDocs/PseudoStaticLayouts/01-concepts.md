# 01 — Concepts

## What Pseudo-Static Layouts do

1. A text item lists one or more **update group ids** on its `WEUpdateGroup` buffer (author UI, XML, and/or formula annotations).
2. After a successful formula evaluation, WE may enable **`WEFormulaeFrozen`** on that item so it stops re-evaluating every frame.
3. When something important changes, code calls **`RefreshGroup`** (via the bridge). WE enqueues an unfreeze condition.
4. At **EndFrame**, `WEUpdateGroupSystem` disables Frozen on matching items so they evaluate again next frame.

If a layout lists **no** update groups, it does not participate in freeze (legacy continuous eval behavior for that item).

## Membership vs Refresh

| Term | Meaning |
|------|---------|
| **Membership** | The set of group ids on the layout item. “I care about these signals.” |
| **Refresh / unfreeze** | A runtime signal that one or more of those groups changed (optionally for one **subject** entity). |

Membership without Refresh → frozen forever after first eval (usually wrong for live data).  
Refresh without membership → no unfreeze for that item (signal ignored by that layout).

## WE builtin bands (ns `0x0000`)

Under Write Everywhere’s namespace, the **feature** nibble is ownership — not a “global vs entity” taxonomy:

| Feature band | Role | Module Refresh |
|--------------|------|----------------|
| **`0x0X`** (`0x00`–`0x0F`) | **Systemwide** — WE observers / internal systems own the signal | **Blocked** at the bridge |
| **`0x1X`+** (`0x10`…) | **Externally overridable** — WE observes vanilla paths; modules may Refresh when they bypass those paths | **Allowed** |

Details: [02](02-update-group-ids.md), [07](07-when-to-refresh-builtins.md).

## Refresh overloads (API)

Independent of the WE band naming above — for **your** groups and for overridable WE ids, choose the overload that matches the signal:

| Call | Who unfreezes |
|------|----------------|
| `RefreshGroup(ids…)` | Every Frozen item that lists the id |
| `RefreshGroup(subjectEntity, ids…)` | Only items whose layout **TargetEntity** equals `subjectEntity` |

Full rules: [02](02-update-group-ids.md), [05](05-refreshing-groups.md).

## What PSL is not

- Not a substitute for correct formula arguments / target entities.
- Not a render-FPS ticker — prefer rare events or coarse sim bands.
- Not automatic for **your** custom data — you must Refresh when you mutate it (unless you only reuse overridable WE builtins that WE already observes).

## Typical module flows

### A. Custom setting / option toggled

Register your group → on option change → `RefreshGroup(yourGroupId)`.

### B. Custom formula reading an ECS component you own

Register formula + RequiredUpdateGroups → when you write that component → `RefreshGroup(entity, yourGroupId)` or city-wide `RefreshGroup(yourGroupId)` as your signal requires.

### C. You mutate route / vehicle / building / … data without going through vanilla

Call the matching **overridable** WE builtin Refresh (`0x1X`+) — see [07](07-when-to-refresh-builtins.md). Do **not** Refresh systemwide (`0x0X`) ids.

### D. A text node that is pure static, and does not contain any formula

Use the special group `0x00000000` (`NeverUpdating`) on that text node. WE will not treat it as a live unfreeze target, which helps performance.

**Alongside other groups, `NeverUpdating` is a no-op for keep frozen.** Membership is OR’d: any non-zero listed id that matches a Refresh still unfreezes the item. `NeverUpdating` is never enqueued as a Refresh signal, and it does **not** veto other groups (e.g. `NeverUpdating` + `VehicleTarget` still unfreeze on `VehicleTarget`). Use it alone when the node should stay frozen after first eval.
