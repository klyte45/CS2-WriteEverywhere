# Refresh group command and bridge

*v1 sketch. Fuller API details deferred to [10](10-research-gaps-and-next.md).*

## Role split

| Actor | Owns |
|-------|------|
| **WE** | Mechanism: store `updateGroupId`, freeze tag, DrawTree skip, register picker list, RefreshGroup thaw |
| **Other mods** | Intelligence: when to thaw, which ids, locale labels, registration timing |

Pattern matches existing bridges (`TemplatesManagementBridge.RegisterCustomTemplates(Assembly, …)`, mesh/font/atlas register with `Assembly`).

## Registration

Minimum signature (illustrative):

```csharp
// BelzontWE.Bridge — reverse-patch / Obsolete pattern like TemplatesManagementBridge
public static bool RegisterUpdateGroup(
    Assembly mainAssembly,
    uint updateGroupId,
    string localeEntryKey);
```

| Parameter | Role |
|-----------|------|
| `mainAssembly` | Source tracking (like layout/atlas registration via `ModManagementUtils.GetModDataFromMainAssembly`) |
| `updateGroupId` | Arbitrary `uint` applied when user picks this entry (`0` rejected / no-op) |
| `localeEntryKey` | Assembled locale id for context-menu / picker label via `translate` — **not** a baked display string |

### Duplicate policy (settled)

- **First register wins** for a given id in the picker.
- Later registration of the **same `uint`** → **warn**-level log (include both mod sources if known).
- Do not replace the first entry’s locale key silently.

## RefreshGroup (thaw)

```csharp
public static void RefreshGroup(params uint[] updateGroupIds);
```

| Rule | Behaviour |
|------|-----------|
| Match | **Exact** `uint` on entities that **own** that `updateGroupId` and have **enabled** `WEFormulaeFrozen` |
| Action | **`SetComponentEnabled<WEFormulaeFrozen>(false)`** — do not remove the component |
| DirtyFormulae | **Do not** enable / add |
| `nextUpdateFrame` | **Do not** force to `0` |
| Id `0` | No-op (or reject) |
| Batch | `params` allows many ids in one call |
| Execution | **Enqueue** ids into a pending set; a thaw system drains with **chunked `ScheduleParallel`** — **not** phase-locked to formulae/PreCulling; may span frames with a budget ([05](05-skip-and-tree-shortcircuit-design.md)) |

After thaw disables, a later natural `DrawTree` → `CheckForUpdates` (when due / LOD / etc.) re-enables dirty; job re-evals; job re-**enables** Frozen if id still non-zero.

### Query / worker sketch

- Pending id set from `RefreshGroup`.
- Job: entities with **enabled** `WEFormulaeFrozen` + host transform where `updateGroupId` ∈ pending; parallel chunk disable.
- Descendants without the tag need no query row — they unfreeze via walk state when the branch tag is disabled.

## UI authorship

Users set the group on a branch in either way:

1. **Arbitrary id** — type/paste **8-digit hex** (`0x` optional on input) → parse to `uint` → store on component.
2. **Picker / context menu** → list registered entries (locale label → apply registered `uint`).

Inherited children: field disabled; show inherited indicator ([09](09-serialization-and-xml.md)).

## Non-goals for this bridge (v1)

- Unregister API (gap in [10](10-research-gaps-and-next.md))
- Prefix / family thaw
- Immediate force-dirty thaw
- WE shipping a built-in registered catalog
- String→hash derivation of ids

## Related existing bridges

- `BelzontWE/Bridge/TemplatesManagementBridge.cs` — `RegisterCustomTemplates(Assembly, folder)`
- `BelzontWE/Bridge/ImageManagementBridge.cs` — register with assembly + validation
- `BelzontWE/Bridge/FontManagementBridge.cs` / `MeshManagementBridge.cs` — same assembly pattern
