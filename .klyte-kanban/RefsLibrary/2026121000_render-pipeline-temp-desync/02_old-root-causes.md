# Pre-fix failure modes (Dec 2026 investigation)

## A. Formulae deadlock — “never appear” (regression from latency experiment)

**Symptom:** Label stays invisible forever; `WEWaitingRendering` enabled; BRI never attached.

**Mechanism:**

1. `WEPreCullingSystem.DrawTree` first visit adds **`WETextDataDirtyFormulae`** and, in the broken intermediate build, **continued** to `CheckMesh`, which enabled **`WEWaitingRendering`** on dirty mesh in the **same** PreCull pass.
2. `m_textDataDirtyQuery` had **`WEWaitingRendering` in `None`** → entities with both flags **never** entered `WEUpdateFormulaesJob`.
3. PostRenderer only builds BRI for **`WEWaitingRendering`** entities → permanent stall.

**Invariant:** Do not exclude “waiting” entities from the dirty-formulae query unless another guaranteed path clears `DirtyFormulae` and produces mesh/BRI.

## B. Font latency — “indexed but undrawn for ~60 frames”

**Symptom:** String already in `FontSystem.m_textCache` / atlas index known; draw still delayed many frames.

**Mechanism:** `FontSystem.ScheduleJobs` only drained `itemsQueue` when `framesBuffering > 60` or queue ≥ `STRING_RENDERING_BATCH` (65536). Cache hit still left `LOADING_PLACEHOLDER` / invalid BRI until jobs ran.

## C. Host stagger flash — stale `m_availToDraw`

**Symptom:** Text flickers or appears one frame late when host was “unmodified” last frame.

**Mechanism:**

- `RENDERER_FRAME_CHECK_MASK` → ~1/32 hosts skip full `DrawTree` and reuse prior enqueue assumptions.
- While a child had **`WEWaitingRendering`** or enabled **`WETextDataDirtyFormulae`**, stagger could skip matrix/enqueue updates → renderer drew with stale queue row or missed wait state.

**Mitigation pattern:** `ShouldForceDrawTreeRecalc` / `LayoutSubtreeNeedsPipelineRecalc` — force full host recalc when any layout child is waiting or dirty-formulae.

## D. Renderer re-queue throttle

**Symptom:** BRI null with waiting flag; recovery only on sparse frames.

**Mechanism:** `WERendererSystem` re-enabled `WEWaitingRendering` only when `willCheckUpdate` (frame-check) was true for missing BRI.

**Fix pattern:** Always re-enable waiting when BRI is missing and effective string is non-empty (Text/Image).

## E. `Game.Tools.Temp` split-brain (historical)

**Symptom:** Odd state after tool commit; “blow up” **perceived** at ModificationEnd / placement confirm; flags on entities that never got PostRenderer BRI.

**Mechanism:**

| Stage | Pre-fix |
|-------|---------|
| `WEPostRendererSystem` | Query **`None` included `Temp`** — no BRI work on ghosts |
| `WEPreCullingSystem` | Could set dirty/waiting and enqueue draw rows for ghosts |
| `WETemplateUpdateSystem` | Formulae could run on ghosts |
| `WERendererSystem` | Could attempt draw paths for ghost rows |

Ghosts accumulated **dirty + waiting** without completing PostRenderer → on **`Temp` removal**, permanent entity inherited stuck pipeline state.

**Not the same as:** structural ECB bugs in picker at ModificationEnd (those can hard-fail independently).

## F. First-visit `DrawTree` policy (intentional trade-off)

After fixes, first visit **still `return`s`** after adding `DirtyFormulae` so formulae run in **Rendering** before PreCull enqueues final draw rows (`WEPreCullingSystem` ~495–507).

Latency work briefly removed that `return`, which combined with (A) to create deadlock. **Restoring the `return` is required** unless formulae query and mesh gating are redesigned together.