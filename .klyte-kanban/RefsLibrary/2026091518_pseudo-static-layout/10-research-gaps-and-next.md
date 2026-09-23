# Research gaps and next steps

*Follow-up after this pack. No Kanban tasks created here. Multi-group + namespace + mask unfreeze revision.*

## Settled by this pack

| Topic | Outcome |
|-------|---------|
| Draw vs dirty | Never early-return DrawTree for Frozen; skip at CheckForUpdates / `formulaeFrozen` |
| Groups storage | Dedicated **`DynamicBuffer`** of `uint` (query-level); **not** on Transform |
| Off | Empty/missing buffer; **`0` is a valid id** |
| Id layout | `(ushort ns << 16) \| local` |
| Multi-group / unfreeze match | Single pass: any buffer `g` with `(g & f) == b`; exact = `(id, 0xffffffff)` |
| Pending set | **`NativeHashSet`** of `(b, f)` (dedupe) |
| Naming | Buffer type (illustrative `WEUpdateGroup`) + `WEFormulaeFrozen` enableable |
| Inheritance | Walk bit + Transform **`propagateFormulaeFrozen`** (default **true**); do not copy buffer |
| Child buffer | Ignored / warn only under **propagating** inherited freeze |
| Index | Reverse index **not** required for v1 |
| Editor | Selection bypass; ModData **unfreeze-all** in `kLayoutDefaultSection`; do **not** disable Frozen on picker ForceReload / MarkItemDirty |
| Namespaces | `RegisterUpdateGroupNamespace(Assembly, ushort)`; map `ushort → Assembly \| null`; **≤ 4** per Assembly; short name **only** for restricted ns |
| Reserved ns | `0x0000` WE; `0xF450` AddressesCS2; `0xF451` ExtendedTransportManager; `0xF452`–`0xF45F` forbidden (`null`) |
| Bridge unfreeze APIs | `RefreshGroup(params uint[])`; **`RefreshGroupByMask(uint b, uint f)`** |
| Defaults | WE builtins under ns **`0x0000`** + formula annotations |
| UI shell | Dedicated floating window for groups; Transform toggle for propagate |
| XML | Repeating **`<updateGroup>0x……</updateGroup>`** (no wrapper / no `<g>`); omit all when empty |

## Remaining technical gaps (spikes)

### 1. First-visit DirtyFormulae vs Frozen

Ensure first-visit DirtyFormulae path respects `formulaeFrozen` / editor bypass ([05](05-skip-and-tree-shortcircuit-design.md)).

### 2. Buffer presence policy

Always-on empty buffer vs add-on-first-id / remove-when-empty — pick for archetype/memory.

### 3. Builtin group id assignment + annotation shape — **locked (PSL-07)**

Concrete WE ids under ns **`0x0000`** as enum `WEBuiltinUpdateGroups` (`NeverUpdating=0` on feature `0x00`; `DayNightEffect=0x00000601` on feature `0x06`); locale key = `0xXXXXXXXX`. Formula metadata: `WEFormulaAttribute.RequiredUpdateGroups`. Autosuggest via `suggestUpdateGroupsFromFormulae` / `WEUpdateGroupFormulaAnnotations`.

### 4. Autosuggest UX when formula removed — **locked (PSL-06)**

**v1:** do **not** auto-remove groups when a formula is cleared. Suggestion-only membership stays until the author removes it manually (no silent drop). PSL-07 may still **union** suggestions into the buffer; cleanup remains manual.

### 5. Selected-subtree definition for editor bypass — **locked (PSL-02)**

**v1:** `isAtWeEditor && nextEntity == m_selectedSubEntity` only (same scope as GameProp `forceEditorRefresh`). Not selected-subtree under `CurrentEntity`.

### 6. Bridge lifecycle

Unregister namespace/group, mid-session picker refresh, locale missing keys, mod unload cleanup, WE `Assembly` instance + short-name constant for ns `0x0000` restricted check.

### 7. Placeholder / template trees

Confirm `formulaeFrozen` inheritance (with propagate on/off) into `WETemplateUpdater` / GameProp children.

### 8. Optional later: reverse index

Only if profiling shows Frozen scans hurt under frequent tiny RefreshGroup / ByMask drains.

## Suggested shape of a follow-up implementation epic

**Text-only catalog** (do not create board items unless asked).

**Verdict:** still **valid** as an 8-slice epic. Order and boundaries match current design. Notes below tightened for post-revision facts (repeating XML tags, HashSet conditions, propagate gate, ModData button, namespace map).

| ID | Slice | Notes |
|----|-------|-------|
| PSL-01 | ECS: buffer component + `WEFormulaeFrozen` enableable + Transform **`propagateFormulaeFrozen`** (default true); controller / picker bindings stubs | Empty/missing = off; gap #2 presence policy |
| PSL-02 | DrawTree `inheritedFormulaeFrozen` + **propagate gate** + CheckForUpdates / first-visit / GameProp edges | [05](05-skip-and-tree-shortcircuit-design.md), [02](02-psl-concept-and-lifecycle.md); gaps #1, #5, #7 |
| PSL-03 | Formulae job: enable Frozen after success when buffer non-empty | |
| PSL-04 | XML/binary: repeating **`<updateGroup>`**; TransformXml propagate; round-trip; child-under-**propagating**-ancestor warn | [09](09-serialization-and-xml.md) |
| PSL-05 | Bridge: namespace map (≤4, reserved/`null`, Assembly ownership) + `RegisterUpdateGroup` + `RefreshGroup` / **`RefreshGroupByMask`** → HashSet `(b,f)` + single-pass unfreeze; **ModData unfreeze-all** button (+ settings i18n `*_entries.txt`) | [06](06-refresh-group-command-and-bridge.md), [02](02-psl-concept-and-lifecycle.md) |
| PSL-06 | VUIO **floating update-groups window** + Transform propagate toggle + inherited disable + annotation union | [09](09-serialization-and-xml.md), [07](07-default-groups-and-formula-hooks.md); VUIO i18n `*_entries.txt`; gap #4 |
| PSL-07 | WE claim ns `0x0000` + builtin groups + formula annotations (as scoped) | [07](07-default-groups-and-formula-hooks.md); gap #3 |
| PSL-08 | Playtest: multi-group, mask, exact-as-full-mask, ModData unfreeze-all, propagate on/off, empty buffer, id `0`, ns reject/cap, editor bypass, XML load/omit | |

Order: **PSL-01 → PSL-02/03 → PSL-04 → PSL-05 → PSL-06 → PSL-07 → PSL-08**.

| Check | Result |
|-------|--------|
| Covers all settled product surfaces? | **Yes** — ECS, walk, job, XML, bridge/unfreeze, ModData, VUIO, builtins, playtest |
| Missing slice needed? | **No** — ModData unfreeze fits PSL-05 (same disable path as unfreeze); propagate UI split Transform (PSL-06) vs field (PSL-01/04) is fine |
| Overlap PSL-01 vs PSL-04? | Intentional: 01 = ECS/bindings; 04 = serialize/round-trip |
| Deferred still correct? | **Yes** — special **modes** ([08](08-id-prefix-special-cases.md)); reverse-index. Namespaces + `RefreshGroupByMask` are **in** PSL-05 |

**Explicitly deferred:** special **modes** ([08](08-id-prefix-special-cases.md)); reverse-index unfreeze. Namespace ownership and mask unfreeze are **not** deferred.

## MCP / sources used

- In-repo C#: `WEPreCullingSystem`, `WETemplateUpdateSystem`, `WEWorldPickerController`, `WETextData*`, `WEModData`, `BelzontWE/Bridge/*`
- Prior RefsLibrary: `2026033023_CodeStructureAnalysis/02_Formulaes`
- Structure template: BelzontAdr `2026090907_custom-road-name-aggregation` (format only)

No kcs2m vanilla research required for this pack (feature is WE-owned).
