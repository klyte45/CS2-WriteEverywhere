# Pseudo Static Layout (PSL) — research pack

*Researched: 2026-09-15 · Design locked via plan AskQuestions · In-repo formulae pipeline + bridge patterns*

Reference pack for **Pseudo Static Layout**: layouts that skip formulae recalculation after one successful eval (via a non-serializable freeze tag), then re-enter eval only when a mod/tool **thaws** matching update groups — while **continuing to draw** every frame.

This pack is **documentation only** for research/design. Do **not** create Kanban board items from this pack unless explicitly asked.

## Scope

| In scope | Out of scope |
|----------|--------------|
| Current formulae dirty/eval/draw pipeline facts | Implementing C# components / systems / UI |
| PSL concept, lifecycle, inheritance rules | Creating Kanban board items via MCP |
| `updateGroupId` type (arbitrary `uint`), naming | Editing `i18n.csv` / locale CSVs |
| Skip placement (`CheckForUpdates`, not DrawTree early-return) | Compiling the solution |
| Refresh / register bridge sketch | Shipping product code |
| Serialization / XML / UI inheritance warnings | Prefix / special-mode implementation (deferred) |
| Gaps + suggested later epic shape (text only) | WE-owned default group catalog |

## Confirmed decisions

| Decision | Choice |
|----------|--------|
| Product name | **Pseudo Static Layout (PSL)** |
| Field | `updateGroupId` — **arbitrary `uint`**; display as **8 hex digits**; XML writes `0x……` when ≠ 0, **omits when 0**; **`0` = off** |
| Freeze tag | **`WEFormulaeFrozen`** — non-serializable **`IEnableableComponent`**; **branch only**; thaw = disable, not remove |
| Host field (working) | `WETextDataTransform` (revisit in `03` / `09` if Main / dedicated component fits better) |
| Skip placement | Gate formulae dirty at **`CheckForUpdates`** / visit-local `formulaeFrozen`; **never** early-return `DrawTree` for Frozen |
| Inheritance | **State only** (`formulaeFrozen` bool via DrawTree param) — **do not** copy `updateGroupId` to children |
| Child id under ancestor | Ignored; UI shows inherited; XML load **warns** |
| Zero id | Never add Frozen; stray Frozen **ignored** |
| Thaw | Enqueue ids → chunked **ScheduleParallel** disable; **not** phase-locked; no immediate DirtyFormulae |
| Editor | **Selection bypass** (extend `forceEditorRefresh`); do **not** disable Frozen on ForceReload / MarkItemDirty / EnqueueModification |
| UI authorship | 8-digit hex (optional `0x` on input) **or** pick mod-registered group |
| Register bridge | `(uint value, locale entry string, Assembly)` — **first wins**, duplicate → warn |
| RefreshGroup | `params uint[]` — enqueue exact ids; chunked parallel disable (not phase-locked) |
| Default groups | **None in WE** — mods own catalogs + refresh intelligence |
| Prefix / special modes | **Deferred** (v1 docs default mode only) |

## Reading order

1. [01-current-formulae-update-pipeline.md](01-current-formulae-update-pipeline.md) — PreCulling → dirty → formulae job
2. [02-psl-concept-and-lifecycle.md](02-psl-concept-and-lifecycle.md) — PSL definition + freeze/thaw lifecycle + inheritance
3. [03-update-group-id-type-tradeoffs.md](03-update-group-id-type-tradeoffs.md) — arbitrary `uint`; **8-digit hex** display / XML `0x……`
4. [04-naming-conventions.md](04-naming-conventions.md) — PSL / `updateGroupId` / `WEFormulaeFrozen`
5. [05-skip-and-tree-shortcircuit-design.md](05-skip-and-tree-shortcircuit-design.md) — DrawTree param + CheckForUpdates gates
6. [06-refresh-group-command-and-bridge.md](06-refresh-group-command-and-bridge.md) — register + RefreshGroup
7. [07-default-groups-and-formula-hooks.md](07-default-groups-and-formula-hooks.md) — WE as tool, not updater intelligence
8. [08-id-prefix-special-cases.md](08-id-prefix-special-cases.md) — deferred prefixes / future modes
9. [09-serialization-and-xml.md](09-serialization-and-xml.md) — XML + **all Transform representations**; non-persistent Frozen; UI
10. [10-research-gaps-and-next.md](10-research-gaps-and-next.md) — gaps + suggested epic shape

## Success criteria (this research pack)

- [x] Folder exists under `.klyte-kanban/RefsLibrary/2026091518_pseudo-static-layout/`
- [x] Current formulae pipeline documented from in-repo systems
- [x] PSL lifecycle + inheritance rules documented
- [x] Group id type settled (arbitrary `uint`) with tradeoff notes
- [x] Naming settled (PSL / `updateGroupId` / `WEFormulaeFrozen`)
- [x] Skip placement rejects DrawTree early-return; documents DrawTree bool + CheckForUpdates
- [x] Bridge register + RefreshGroup sketched
- [x] Default-groups stance: mechanism only
- [x] Prefix modes deferred with follow-up note
- [x] Serialization / XML / UI inheritance documented + **all Transform representations checklist** in [09](09-serialization-and-xml.md)
- [x] Gaps + later epic shape listed without creating board items

## Related packs

- [2026033023_CodeStructureAnalysis/02_Formulaes](../2026033023_CodeStructureAnalysis/02_Formulaes/01_ArchitectureAndDataFlow.md) — formulae architecture vocabulary
- [2026033023_CodeStructureAnalysis/04_OverallModStructure/03_RenderingPipelineEndToEnd.md](../2026033023_CodeStructureAnalysis/04_OverallModStructure/03_RenderingPipelineEndToEnd.md) — PreCulling → render path
