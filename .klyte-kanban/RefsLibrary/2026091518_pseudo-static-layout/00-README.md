# Pseudo Static Layout (PSL) — research pack

*Researched: 2026-09-15 · Multi-group buffer revision: 2026-09-15 · In-repo formulae pipeline + bridge patterns*

Reference pack for **Pseudo Static Layout**: layouts that skip formulae recalculation after one successful eval (via a non-serializable freeze tag), then re-enter eval only when a mod/tool **unfreezes** matching **update groups** — while **continuing to draw** every frame.

This pack is **documentation only** for research/design. Do **not** create Kanban board items from this pack unless explicitly asked.

## Scope

| In scope | Out of scope |
|----------|--------------|
| Current formulae dirty/eval/draw pipeline facts | Implementing C# components / systems / UI |
| PSL concept, lifecycle, inheritance rules | Creating Kanban board items via MCP |
| Multi-group buffer component, id type, naming | Editing `i18n.csv` / locale CSVs |
| Skip placement (`CheckForUpdates`, not DrawTree early-return) | Compiling the solution |
| Refresh / register / **namespace** bridge sketch | Shipping product code |
| WE built-in groups + formula annotations (design) | Prefix / special-**mode** implementation (deferred; namespaces are in scope) |
| Serialization / XML / UI inheritance warnings | Reverse-index unfreeze optimization (optional later) |
| Gaps + suggested later epic shape (text only) | |

## Confirmed decisions

| Decision | Choice |
|----------|--------|
| Product name | **Pseudo Static Layout (PSL)** |
| Groups storage | Dedicated **`DynamicBuffer`** component (not on `WETextDataTransform`) — query-level |
| Element type | Arbitrary **`uint`** per entry; UI/XML as **8-digit hex** (`0x……`) |
| Off / always-update | Buffer **missing or empty** — never enable Frozen |
| Id `0` (`0x00000000`) | **Valid** group id (not a sentinel) |
| Multi-group | One branch may list **several** ids; unfreeze if **any** exact pending id ∈ buffer **or** mask `(g & f) == b` |
| Freeze tag | **`WEFormulaeFrozen`** — enableable; **branch only**; unfreeze = disable |
| Skip placement | Gate at `CheckForUpdates` / visit `formulaeFrozen`; **never** early-return DrawTree for Frozen |
| Inheritance | Walk bit `formulaeFrozen`; **`WETextDataTransform.propagateFormulaeFrozen`** default **true**; may opt out so freeze does not reach children |
| Child buffer under ancestor | Ignored only under **propagating** inherited freeze; UI shows inherited; XML load **warns** |
| Unfreeze | Enqueue `(b, f)` conditions (`RefreshGroup` → `(id, 0xffffffff)`; `RefreshGroupByMask`) → **single-pass** ScheduleParallel; **not** phase-locked; private JobHandle; no immediate DirtyFormulae |
| Unfreeze indexing | **Full Frozen query scan** is enough for v1 — reverse index **not** required |
| Editor | Selection bypass; do not disable Frozen on ForceReload / MarkItemDirty / EnqueueModification; **ModData button** in layout-defaults section force-unfreezes all |
| UI authorship | **Dedicated floating window** (list/add/remove groups); hex and/or registered picker; formula annotations can **auto-union** needed groups |
| Id layout | `uint` = **`(ushort ns << 16) \| local`**; ns owned via bridge |
| Namespace register | `RegisterUpdateGroupNamespace(Assembly, ushort)` **before** any group under that ns; map `ushort → Assembly \| null`; ownership by **Assembly reference**; short name **only** for restricted-ns checks; **max 4 namespaces per Assembly** |
| Group register | `(uint, locale entry, Assembly)` — ns must belong to caller; first wins, duplicate → warn |
| Default groups | WE builtins under ns **`0x0000`** + formula annotations; mods use **claimed** namespaces |
| Reserved namespaces | **`0x0000`** WE; **`0xF450`** AddressesCS2; **`0xF451`** ExtendedTransportManager; **`0xF452`–`0xF45F`** forbidden (`null` in map) |
| RefreshGroup APIs | `RefreshGroup` → `(id, 0xffffffff)`; **`RefreshGroupByMask(b, f)`**; pending in **`NativeHashSet`**; job single pass `(g & f) == b` |
| Prefix / special **modes** | **Deferred** (≠ namespace ushort; ≠ settled mask unfreeze) |

## Reading order

1. [01-current-formulae-update-pipeline.md](01-current-formulae-update-pipeline.md) — PreCulling → dirty → formulae job
2. [02-psl-concept-and-lifecycle.md](02-psl-concept-and-lifecycle.md) — PSL + multi-group lifecycle + inheritance
3. [03-update-group-id-type-tradeoffs.md](03-update-group-id-type-tradeoffs.md) — buffer of `uint`; hex; empty = off
4. [04-naming-conventions.md](04-naming-conventions.md) — PSL / buffer type / `WEFormulaeFrozen`
5. [05-skip-and-tree-shortcircuit-design.md](05-skip-and-tree-shortcircuit-design.md) — DrawTree + unfreeze scheduling
6. [06-refresh-group-command-and-bridge.md](06-refresh-group-command-and-bridge.md) — namespace + register + RefreshGroup
7. [07-default-groups-and-formula-hooks.md](07-default-groups-and-formula-hooks.md) — WE builtins + formula annotations
8. [08-id-prefix-special-cases.md](08-id-prefix-special-cases.md) — deferred special **modes** (not namespaces / mask unfreeze)
9. [09-serialization-and-xml.md](09-serialization-and-xml.md) — XML buffer + all representations; Frozen non-persistent
10. [10-research-gaps-and-next.md](10-research-gaps-and-next.md) — gaps + epic shape

## Success criteria (this research pack)

- [x] Folder exists under `.klyte-kanban/RefsLibrary/2026091518_pseudo-static-layout/`
- [x] Current formulae pipeline documented
- [x] PSL lifecycle + **multi-group buffer** + inheritance / propagate flag documented
- [x] Empty buffer = off; `0` valid id; hex display/XML
- [x] Naming settled (buffer component + `WEFormulaeFrozen`)
- [x] Skip placement + chunked non-phase-locked unfreeze documented (single-pass conditions)
- [x] Bridge namespace + register + `RefreshGroup` / `RefreshGroupByMask` sketched
- [x] WE default groups + formula annotation design documented
- [x] Special **modes** deferred (namespaces + mask unfreeze settled)
- [x] Serialization / UI checklist for buffer host documented
- [x] Gaps + later epic shape listed without creating board items

## Related packs

- [2026033023_CodeStructureAnalysis/02_Formulaes](../2026033023_CodeStructureAnalysis/02_Formulaes/01_ArchitectureAndDataFlow.md) — formulae architecture vocabulary
- [2026033023_CodeStructureAnalysis/04_OverallModStructure/03_RenderingPipelineEndToEnd.md](../2026033023_CodeStructureAnalysis/04_OverallModStructure/03_RenderingPipelineEndToEnd.md) — PreCulling → render path
