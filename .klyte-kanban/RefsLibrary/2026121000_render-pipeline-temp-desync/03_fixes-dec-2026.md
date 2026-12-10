# Fixes shipped (Dec 2026)

Snapshot of code as investigated ~**2026-12-10**. Verify line numbers in-repo before relying on citations.

## Summary table

| Issue | File | Change |
|-------|------|--------|
| Font batching delay | `BelzontWE/Font/System/FontSystem.cs` | 1-frame debounce then drain queue; cap per frame |
| Font batching delay | `BelzontWE/Utils/WEConstants.cs` | `STRING_RENDERING_QUEUE_PER_FRAME = 256` |
| Deadlock + first paint | `BelzontWE/Systems/WEPreCullingSystem.cs` | **`return`** after first-visit `DirtyFormulae` add |
| Stagger flash | `BelzontWE/Systems/WEPreCullingSystem.cs` | `ShouldForceDrawTreeRecalc` + `LayoutSubtreeNeedsPipelineRecalc` |
| Deadlock | `BelzontWE/Templates/WETemplateUpdateSystem.cs` | **`WEWaitingRendering` removed** from `m_textDataDirtyQuery` `None`; **`Temp`** in `None` |
| Latency path | `BelzontWE/Templates/WETemplateUpdateSystem.cs` | `WEWaitingRendering` on Text/Image when **`meshChanged`** in formulae job |
| BRI recovery | `BelzontWE/Systems/WERendererSystem.cs` | Always enable waiting when BRI missing (no frame-check gate) |
| Tool ghosts | `WEPreCullingSystem`, `WETemplateUpdateSystem`, `WERendererSystem`, `WEEmissiveLightSystem` | Skip / exclude **`Game.Tools.Temp`** (see checklist) |
| Unchanged | `BelzontWE/Systems/WEPostRendererSystem.cs` | Already excluded `Temp` from post-render query |

## FontSystem

- Empty queue resets debounce counter.
- Non-empty: `++framesBuffering < 2` → wait one Rendering frame; then dequeue up to **`STRING_RENDERING_QUEUE_PER_FRAME`** (or full queue if smaller).
- Batch overflow path (`STRING_RENDERING_BATCH`) retained for huge queues.

## WETemplateUpdateSystem — dirty query

`m_textDataDirtyQuery` `None` is only:

- `Deleted`
- `Temp` (tool ghost)

**Not** `WEWaitingRendering`.

## WEPreCullingSystem — stagger bypass

Host fast-path skip (unchanged mask) is suppressed when:

- Any layout child under host has **enabled** `WEWaitingRendering`, or
- Any layout child has **enabled** `WETextDataDirtyFormulae`

Walk depth capped at 16 (same as `DrawTree`).

## WEPreCullingSystem — Temp

- Cull job `Execute`: `if (m_tempLookup.HasComponent(entity)) return;`
- `AssertPass`: skip Temp hosts/dependents
- `DrawTree`: return if `Temp` on `nextEntity` or `geometryEntity`

## WERendererSystem / WEEmissiveLightSystem

Skip entries when `textDataEntity` or `geometryEntity` has `Temp`.

## Builds verified (agent session)

`kcs2m_build_verify` succeeded after these changes (e.g. mod versions **65534.2026.1208.2027**, **65534.2026.1209.0131**, **65534.2026.1210.0030**). Cities2 running can block MCP build.

## In-game acceptance (from flash plan)

1. **First cull** — new label on visible prop appears without permanent missing.
2. **New layout** — place/edit layout; no multi-second flash loop on stable camera.
3. **Observer / distance** — LOD may still hide distant labels; near camera should not alternate every frame.

Optional: if sub-frame flash remains, try font debounce `framesBuffering < 2` → `0` (trade CPU).