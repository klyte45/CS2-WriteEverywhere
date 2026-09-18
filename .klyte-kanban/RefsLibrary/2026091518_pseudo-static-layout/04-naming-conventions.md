# Naming conventions

*Settled (multi-group revision).*

## Product / docs

| Name | Use |
|------|-----|
| **Pseudo Static Layout** | Feature / layout kind name |
| **PSL** | Short form in docs and commit messages |
| **Update group(s)** | UI for the set of refresh ids |

Avoid “static layout” alone — implies never updating; PSL is **pseudo**-static (unfreezeable).

## Code identifiers

| Identifier | Kind | Notes |
|------------|------|-------|
| `WEUpdateGroup` | `IBufferElementData` | One `uint` id per element; dedicated buffer — **not** on Transform. **Locked PSL-01.** |
| Buffer on entity | `DynamicBuffer<WEUpdateGroup>` | Empty/missing = not PSL; may contain `0`; WE builtins use ns `0x0000` → `0x0000XXXX` |
| `WEFormulaeFrozen` | Empty **enableable** tag | Non-serializable; branch only; unfreeze = disable |
| `inheritedFormulaeFrozen` / `formulaeFrozen` | DrawTree locals/params | Walk state — not ECS fields |
| `FormulaeUnfreezeAll` (illustrative) | `WEModData` SettingsUIButton | `kSourcesTab` / `kLayoutDefaultSection` — force-disable all `WEFormulaeFrozen` |
| `RefreshGroup` | Bridge API | Unfreeze by exact ids (`params uint[]`) |
| `RefreshGroupByMask` | Bridge API | Unfreeze where `(g & f) == b` for buffer ids `g` |
| `RegisterUpdateGroupNamespace` | Bridge API | Claim `ushort` ns for an **`Assembly` object**; **max 4** per Assembly |
| `RegisterUpdateGroup` | Bridge API | Register id + locale for picker; ns must be owned by that **Assembly** reference |

Final buffer type name may be `WETextDataUpdateGroup` / `WELayoutUpdateGroup` — pick one at implementation and keep consistent.

### Id / namespace vocabulary

| Term | Meaning |
|------|---------|
| **Namespace** | High 16 bits of group id (`ushort`); claimed via `RegisterUpdateGroupNamespace` |
| **Local id** | Low 16 bits within a namespace |
| **Ownership map** | `ushort` → **`Assembly`** (owner), or `null` = forbidden; **≤ 4** ns per Assembly reference |
| **Short assembly name** | `AssemblyName.Name` — **only** to validate restricted namespaces (`0x0000` / `0xF450` / `0xF451`), not for ownership |

### Rejected / superseded

| Old | Why dropped |
|-----|-------------|
| `updateGroupId` on `WETextDataTransform` | Host moved to dedicated buffer; multi-group |
| `0` = off sentinel | Off is **empty buffer**; `0` is a valid id |
| Flat “mods ≥ `0x00010000`” only | Replaced by **namespace claim** + reserved ns list |
| Ownership by short assembly name | Replaced by **`Assembly` reference**; short name only for restricted-ns checks |
| `WETextGroupFrozen` | Freeze is formulae-scoped |
| Copying groups onto children | Inheritance is state-only (+ optional non-propagate) |
| Always-propagate freeze | Replaced by Transform **`propagateFormulaeFrozen`** (default true) |

## UI copy (product vs code)

| Surface | Suggested language |
|---------|-------------------|
| Tool options toggle | “Update groups” / “Pseudo static” (opens floating panel) |
| Floating window title | “Update groups” (membership only: list / add / remove) |
| Transform | “Propagate freeze to children” (default on) |
| Inherited indicator | “Inherited from parent branch” |
| Autosuggest from formulae | “Suggested by formula” / similar i18n |
| Context menu (registered) | Locale key via `translate` — no fallback for new keys |

UI shell: new `k45_we_floatingSettingsPanel` window under tool options, peer to Variables / Instancing / Appearance ([09](09-serialization-and-xml.md)).

## Bridge class sketch name

Illustrative: `UpdateGroupBridge` / `PseudoStaticLayoutBridge` under `BelzontWE.Bridge`, same reverse-patch / Obsolete pattern as `TemplatesManagementBridge`.
