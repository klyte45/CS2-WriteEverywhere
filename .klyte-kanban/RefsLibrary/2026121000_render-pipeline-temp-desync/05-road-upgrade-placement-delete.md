# Road upgrade, placement, and delete hardening

> **Delivered (Dec 2026):** Picker queue guards, recursive layout delete, dirty `geometry` refresh, PostRenderer chunk `continue`, stale selection invalidation. **Temp preview still off** — see prerequisites below.

## Road upgrade storm (unchanged behavior)

Road upgrade still triggers observer refreshes (`WERoadAggregationObserverSystem`, `WENodeExtraDataUpdater`, `WENodeExtraDataUpdater2B`) and bulk formula unfreeze via `WEUpdateGroupSystem`. This pack does **not** retarget `WETextDataMain.TargetEntity` when vanilla replaces net entities — follow-up work.

## What was fixed in code

| Risk | Mitigation |
|------|------------|
| Picker queue touching dead entities after net replace | `WELayoutUtility.IsEntityAlive`; skip `DoWithBuffer` / `EnqueueModification` / `AddItem` when parent or sub is dead |
| Shallow tree delete | `WELayoutUtility.MarkLayoutSubtreeDeleted` from `RemoveSubItemRef` |
| Stale `DirtyFormulae.geometry` on UI dirty | `MarkItemDirtyForRendering` **sets** component data with `geometry = main.TargetEntity` |
| WE tool holds dead `CurrentEntity` after upgrade | `InvalidateEditingSelectionIfStale` after each queue action |
| PostRenderer chunk abort on missing target | `continue` instead of `return` in waiting-entities loop |
| UI tree reads dead refs | `GetTextTreeForEntity` / `GetItemsAvailable` skip non-alive `m_weTextData` |

**Code:** `BelzontWE/Utils/WELayoutUtility.cs`, `BelzontWE/Controllers/WEWorldPickerController.cs`, `BelzontWE/Systems/WEPostRendererSystem.cs`.

## Temp preview (still disabled)

`Game.Tools.Temp` draw skips in PreCull / renderer / PostRenderer query are **unchanged**. Stale-selection clear when the edit host is `Deleted` also covers **tool commit** and **road upgrade with picker open**.

**Before re-enabling Temp preview**, complete:

1. This picker hardening (shipped).
2. [04_temp-reactivation-checklist.md](04_temp-reactivation-checklist.md) — align PostRenderer + formulae + PreCull under a dev flag.

## EndFrameBarrier crash (Player.log, Dec 2026)

`[SceneFlow] [CRITICAL] MainLoop->EndFrameBarrier` + `SetComponentDataRaw` NRE during ECB playback, then cascades in `ApplyNetSystem` / `OriginalDeletedSystem`.

**Likely WE cause:** `WEPostRendererSystem.UpdatePlaceholder` called `DestroyEntity` then returned `true`, so the chunk job still recorded `SetComponent` on the same entity. Road upgrade invalidates `TargetEntity` → teardown while waiting flags still set.

**Mitigations shipped:** `UpdatePlaceholder` → `Deleted` + `return false`; exists guards on post-render entity; renderer skips dead/deleted rows; PreCull no longer `DestroyRecursive` when `WETextDataMain` still present but mesh missing.

**Follow-up (Dec 10, still EndFrameBarrier):** `SetComponentDataRaw` + `GetIndexInTypeArray` NRE ⇒ ECB `SetComponent` / `SetComponentEnabled` on a type the entity archetype no longer has. Fixes: `CheckForUpdates` uses `AddComponent` when `WETextDataDirtyFormulae` missing (frozen branch skipped first-visit add); `WETemplateUpdateSystem` skips deleted entities and avoids duplicate `AddComponent<WEWaitingRendering>`; PostRenderer guards enableable ECB ops with `HasComponent`; `WERoadFn` / node-cache eraser guard stale targets.

**Follow-up (Dec 10 r201, `SetBufferRaw`):** ECB playback NRE when `SetBuffer<T>` runs on an entity without that buffer (e.g. `WETemplateDirtyInstancing` refresh with no `WETemplateUpdater` yet). Fixes: dirty-instancing EndFrame path only `SetBuffer` when `HasBuffer`; `UpdateLayouts` uses `AddBuffer` when missing; PostRenderer `WESubObject` clear guarded.

**Cross-phase race (community diagnostic, Dec 2026):** `WEPostRendererSystem` recorded `SetComponent<WETextDataMesh>` + `SetComponentEnabled<WEWaitingRendering>` into `EndFrameBarrier`, completed the job in `OnUpdate`, but playback waited until the **next** MainLoop `EndFrameBarrier`. Same frame **Cleanup** `WETemplateDisposalSystem` can `DestroyEntity` children still named in `WETemplateUpdater` / `WESubTextRef` / `WESubObject` while the text row still had `WEWaitingRendering` (e.g. camera move after unpause). Record-time `Exists` / `Deleted` / `HasComponent` guards do not cover destroys after the job finishes.

**Fix shipped:** Post-renderer and renderer re-queue paths use a **local** `EntityCommandBuffer`, `Complete()` the producer job, then `Playback(EntityManager)` in the same update (same pattern as `WEPreCullingSystem`). No longer defer those mesh/waiting writes to the shared EndFrameBarrier. Prior Dec same-job placeholder fixes and enable guards remain necessary but were insufficient for this window.

**PreCull ECB (Player.log Dec 2026):** `PreCulling->WEPreCullingSystem` + `SetComponentDataRaw` NRE at local `Playback` (`WEPreCullingSystem.cs` ~138) — not the EndFrameBarrier deferral; stale `WESubTextRef` / **GameProp `WESubObject`** / template children after bulldozing a road-owned prop with a layout. Job recorded `SetComponent` / `SetComponentEnabled` on entities that no longer exist or lack the target type.

**Fix shipped:** `WERenderingJob` `IsAlive` gate (`Exists` + not `Deleted`) before every ECB write; skip dead children in layout walks; filter `m_availToDraw` to alive `textDataEntity` rows.

**GameProp on road rebuild (Dec 2026):** Road/node edits move host `Transform` without enabling `WEWaitingRendering` / `WETextDataDirtyFormulae`, so PreCull’s unmodified-host fast-path skipped `DrawTree` and reused stale draw rows; editor selection forced full recalc (symptom: props vanish until node click). **Fix shipped:** per-host TRS snapshot map invalidates the fast-path when the geometry host moves; `LayoutSubtreeNeedsPipelineRecalc` treats `GameProp` nodes as pipeline-sensitive; `WETemplateUpdateSystem` enables `WEWaitingGamePropRendering` (not `WEWaitingRendering`) after dirty formulae for GameProp.

**GameProp vanish — stale `WESubObject` (Dec 2026):** Spawned props deleted or stripped without respawn left invalid buffer rows; spawn could hit reposition-only with dead refs. **Fix:** `WEOwner` + `ICleanupComponentData`; `WECleanupSystem` handles `WEOwner`∧¬`WEChild` and `CleanupEntity`+`WEOwner` (parent buffer prune + `WEWaitingGamePropRendering`); `WETemplateDisposalSystem` runs same parent repair on `WEOwner` cleanup remnants; `WEGamePropSubObjectUtility` shared validity for spawn sanitize.

## Follow-ups (not in this change)

- Observer to retarget or delete WE layouts when net `TargetEntity` is destroyed/recreated.
- Filter `m_availToDraw` by `Exists` on `textDataEntity`.
- `WERoadFn.GetRoadCache` deferred ECB vs same-frame read.
- `WECleanupSystem` barrier-only teardown in Modification1.