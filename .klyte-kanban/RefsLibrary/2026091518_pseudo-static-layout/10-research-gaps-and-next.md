# Research gaps and next steps

*Follow-up inputs after this documentation pack. No Kanban tasks created here.*

## Settled by this pack

| Topic | Outcome |
|-------|---------|
| Draw vs dirty | Never early-return DrawTree for Frozen; skip at CheckForUpdates / visit `formulaeFrozen` |
| Id type | Arbitrary `uint`; UI/XML as `0x` + 8 hex digits; `0` = off |
| Naming | PSL; `updateGroupId`; `WEFormulaeFrozen` (**enableable**) |
| Inheritance | State-only via DrawTree param; id not copied |
| Thaw | Disable Frozen via pending queue + chunked parallel job; **not** phase-locked; natural re-dirty |
| Editor | Selection bypass; do not disable Frozen on picker dirty/reload |
| Defaults | No WE-owned group catalog |
| Prefix modes | Deferred |
| Bridge | Register (uint, locale key, assembly); RefreshGroup enqueues ids; chunked parallel thaw (not phase-locked) |

## Remaining technical gaps (spikes)

### 1. First-visit DirtyFormulae vs Frozen

Today, missing `WETextDataDirtyFormulae` causes add + early return before children. Need an explicit rule so PSL does not leave holes:

- Always ensure component exists once, then honour `formulaeFrozen` on later frames; or
- Skip first-visit enable when `formulaeFrozen` but still create disabled component for archetype stability.

### 2. Host component final choice

Working: `WETextDataTransform`. Spike whether Main or a dedicated serializable component is cleaner for XML + queries.

### 3. Id coordination convention

Optional community/mod docs for picking non-colliding `uint` ranges — WE does not assign or hash ids.

### 4. Selected-subtree definition for editor bypass

Exact rule: only `m_selectedSubEntity`, or any node under `CurrentEntity` layout tree while picker open? Recommend: selected sub-entity **or** ancestors/descendants of selection as needed for live edit of child under frozen parent.

### 5. Bridge lifecycle gaps

Deferred:

- Unregister update group
- Picker refresh cadence when mods register mid-session
- Locale ownership / missing key behaviour
- Mod unload cleanup of registrations

### 6. Query performance for RefreshGroup

Pending-id set + `ScheduleParallel` IJobChunk over enabled Frozen; optional per-tick budget for city-scale drip. Avoid full tree walk on thaw.

### 7. Placeholder / template instance trees

Confirm inherited `formulaeFrozen` correctly flows into `WETemplateUpdater` children and GameProp sub-objects.

## Suggested shape of a follow-up implementation epic

**Text-only catalog** (do not create board items unless asked):

| ID | Slice | Notes |
|----|-------|-------|
| PSL-01 | Components: `updateGroupId` on Transform **all representations** + `WEFormulaeFrozen` as **enableable** non-serializable | See [09](09-serialization-and-xml.md) / [05](05-skip-and-tree-shortcircuit-design.md); zero-guard |
| PSL-02 | DrawTree param + CheckForUpdates / first-visit / GameProp edges | [05](05-skip-and-tree-shortcircuit-design.md) |
| PSL-03 | WEUpdateFormulaesJob add Frozen on branch after success | |
| PSL-04 | XML + WEXmlExtensions + deserialize warn | [09](09-serialization-and-xml.md) |
| PSL-05 | Bridge register + RefreshGroup pending queue + chunked parallel thaw system | [06](06-refresh-group-command-and-bridge.md) / [05](05-skip-and-tree-shortcircuit-design.md) |
| PSL-06 | VUIO: arbitrary string + picker + inherited UI | i18n via `*_entries.txt` |
| PSL-07 | Playtest smoke: freeze / thaw / editor bypass / load | |

Order: PSL-01 → PSL-02/03 → PSL-04 → PSL-05 → PSL-06 → PSL-07.

**Explicitly deferred:** prefix special modes ([08](08-id-prefix-special-cases.md)); WE default group catalog ([07](07-default-groups-and-formula-hooks.md)).

## MCP / sources used

- In-repo C#: `WEPreCullingSystem`, `WETemplateUpdateSystem`, `WEWorldPickerController`, `WETextData*`, `BelzontWE/Bridge/*`
- Prior RefsLibrary: `2026033023_CodeStructureAnalysis/02_Formulaes`
- Structure template: BelzontAdr `2026090907_custom-road-name-aggregation` (format only)

No kcs2m vanilla research required for this pack (feature is WE-owned).
