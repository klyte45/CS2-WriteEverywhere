# Feature `0x05` — Simulation (observer / Refresh placement)

*Part of [07-observer-placement](00-README.md). Board task: **`FNMAP-obs-0x05`** ([0142]).*

**Implemented (2026-09-17):** `WESimulationFrameObserverSystem` — `GetUpdateInterval` → `kFrameBand = 32`; `UpdateAt(GameSimulation)` only; `OnUpdate` early-out when `selectedSpeed == 0`, else `EnqueueExact(SimulationFrame)`.

## Groups in scope

| Enum (proposed) | Id | Scope | Refresh |
|-----------------|-----|-------|---------|
| `SimulationFrame` | `0x00000501` | City-wide |  Global `EnqueueExact` / `RefreshGroup` |

Catalog: [04-group-catalog.md](../04-group-catalog.md) § Feature `0x05`.  
Primary consumer: `WEVehicleFn.GetTargetDestinationDynamic` ([05-formula-to-groups.md](../05-formula-to-groups.md)) — union with entity groups `VehicleTarget` / `EntityDisplayName` / `GameLocale` for discrete Target/Name/locale changes; **this** group covers continuous sim-time drift when no discrete event fired.

`0x00000500` reserved (feature base; do not enqueue).

---

## Vanilla facts (kcs2m)

### `SimulationSystem.frameIndex`

`Game.Simulation.SimulationSystem` exposes:

```csharp
public uint frameIndex { get; private set; }
```

*(kcs2m: `Game.dll` → `Game/Simulation/SimulationSystem.cs` ≈ L68.)*

Each sim step (when `selectedSpeed != 0` and step budget `num > 0`):

1. `frameIndex++`
2. `m_UpdateSystem.Update(SystemUpdatePhase.GameSimulation, frameIndex, i)` (game mode)
3. Editor path uses `EditorSimulation` similarly

*(≈ L277–286 same file. Pause → `num = 0` → no advance, no GameSimulation pass.)*

Also: `frameTime`, serialize/deserialize of `frameIndex`, loading loop increments frames under `LoadSimulation`.

### Power-of-2 interval mask (not render FPS)

`GameSystemBase.GetUpdateInterval` default is `1`. `UpdateSystem.GetInterval` **requires** `math.ispow2(interval)` or throws.

When SimulationSystem drives a phase with a frame index:

```csharp
// UpdateSystem.Update(phase, updateIndex, iterationIndex)
if ((updateIndex & (uint)(systemData.m_Interval - 1)) != (uint)systemData.m_Offset)
    continue; // skip this system this sim frame
```

*(kcs2m: `Game.dll` → `Game/UpdateSystem.cs` ≈ L206–234, L277–289.)*

So interval `N` (power of 2) ⇒ system `OnUpdate` runs about every **N simulation frames**, with optional `GetUpdateOffset` band. This is **independent of render / PreCulling / MainLoop** cadence.

Examples: `AircraftMoveSystem` → `16`; WE `WEDayNightEffectObserverSystem` → `128` (but that one is registered on **PreCulling**, not GameSimulation).

---

## Recommendation

| Item | Choice |
|------|--------|
| Hook type | New WE `GameSystemBase` observer (same family as `WEDayNightEffectObserverSystem`) |
| Phase | **`SystemUpdatePhase.GameSimulation`** |
| Ordering | `UpdateAt<…>(GameSimulation)` — no hard dependency on a specific AI system; runs after `SimulationSystem` has already bumped `frameIndex` for this step |
| Cadence | Override `GetUpdateInterval` → **32** (locked power-of-2; **forbid `1`** — [interval policy](00-README.md)) |
| Action | `WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.SimulationFrame)` (id `0x00000501`) |
| Not | Every render frame; PreCulling/Rendering-only registration; `interval = 1` on GameSimulation |

**Why GameSimulation:** Destination-dynamic text tracks **sim** progression. Registering on PreCulling/MainLoop would either miss pause semantics or unfreeze on display FPS (defeats PSL). Vanilla already gates GameSimulation systems with the frameIndex mask.

**Why band, not every sim frame:** City-wide unfreeze scans all Frozen nodes with matching membership ([03](../03-entity-refresh-api.md) / `WEUpdateGroupSystem`). Interval `1` ≈ continuous unfreeze while any layout uses `GetTargetDestinationDynamic` — PSL becomes a no-op for those nodes.

**Discrete vs continuous:** Binding overrides / Target / Name / locale changes should still Refresh their **entity / locale** groups ([04](../04-group-catalog.md) vehicle/name/locale). `SimulationFrame` only covers values that keep changing while the sim runs without those events.

---

## Code sketch (not implemented)

### Observer system

```csharp
// BelzontWE/Systems/WESimulationFrameObserverSystem.cs (sketch)
using Game;
using Game.Simulation;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// City-wide unfreeze for SimulationFrame (0x00000501) on an N-frame GameSimulation band.
    /// Driven by SimulationSystem.frameIndex via UpdateSystem interval mask — not render FPS.
    /// </summary>
    public partial class WESimulationFrameObserverSystem : GameSystemBase
    {
        /// <summary>Locked power-of-2 band. Never use 1 — that defeats PSL for every SimulationFrame member.</summary>
        public const int kFrameBand = 32;

        public override int GetUpdateInterval(SystemUpdatePhase phase)
        {
            // Only meaningful for GameSimulation; UpdateSystem still stores the value per registration phase.
            return kFrameBand;
        }

        protected override void OnUpdate()
        {
            // Interval mask already selected this sim frame; enqueue once.
            WEUpdateGroupSystem.Instance?.EnqueueExact(
                (uint)WEBuiltinUpdateGroups.SimulationFrame); // 0x00000501 after FNMAP-01
        }
    }
}
```

Optional hardening: early-out if `World.GetExistingSystemManaged<SimulationSystem>().selectedSpeed == 0` — **required** (explicit pause guard; do not rely on phase skip alone).

### Mod registration

Mirror day/night registration, but on **GameSimulation**:

```csharp
// WriteEverywhereCS2Mod OnLoad / update wiring (sketch)
updateSystem.UpdateAt<WESimulationFrameObserverSystem>(SystemUpdatePhase.GameSimulation);
```

Do **not** `UpdateAfter<…, LightingSystem>(PreCulling)` for this feature.

### Enum / annotation (FNMAP-01 / FNMAP-02 prerequisites)

```csharp
// WEBuiltinUpdateGroups — after FNMAP-01
SimulationFrame = 0x00000501,

// WEVehicleFn.GetTargetDestinationDynamic — RequiredUpdateGroups includes SimulationFrame
// (+ VehicleTarget, EntityDisplayName, GameLocale per 05-formula-to-groups)
```

---

## PSL cost note

| Interval | Approx rate @ 1× (~60 sim Hz) | Risk |
|----------|-------------------------------|------|
| `1` | Every sim frame | **Avoid** — city-wide unfreeze spam; defeats Frozen for all `SimulationFrame` members |
| `16` | ~4 Hz | Aggressive; OK only if few layouts use the group |
| **`32` (recommended start)** | ~2 Hz | Balanced for destination blinds |
| `64` / `128` | ~1 Hz / ~0.5 Hz | Safer under heavy city + many WE nodes; slightly laggy blinds |

Each successful band tick enqueues **one global** condition; `WEUpdateGroupSystem` (EndFrame) then disables Frozen on **every** matching node. Cost scales with Frozen membership count, not with vehicle count. Prefer raising `kFrameBand` over adding per-entity SimulationFrame observers.

City live stats ([06](../06-research-gaps.md) §11) should use **their own** poll bands / groups — do not pile every live number onto `SimulationFrame` unless the formula truly has no better event.

---

## Placement checklist (`FNMAP-obs-0x05`)

1. FNMAP-01: register `SimulationFrame = 0x00000501` + locale key.
2. FNMAP-02: annotate `GetTargetDestinationDynamic` (and any future live-sim helpers).
3. Add `WESimulationFrameObserverSystem` + `UpdateAt(GameSimulation)`.
4. `GetUpdateInterval` → power-of-2 constant (`32` default); document tuning.
5. `OnUpdate` → `EnqueueExact(SimulationFrame)` only.
6. Verify pause: **explicit `selectedSpeed == 0` early-out**; resume resumes band.
7. Perf smoke: many Frozen nodes with `SimulationFrame` — raise band if EndFrame unfreeze dominates.

---

## Open questions

**Settled (review):**

| Topic | Decision |
|-------|----------|
| `GetUpdateInterval` | **32** (locked) |
| Pause | **Explicit early-out** when `selectedSpeed == 0` |
| EditorSimulation | **GameSimulation only** |

## Sources

| Source | Use |
|--------|-----|
| kcs2m `SimulationSystem.cs` | `frameIndex`; GameSimulation step loop |
| kcs2m `UpdateSystem.cs` | `(frameIndex & (interval-1)) != offset`; pow2 requirement |
| kcs2m `GameSystemBase.cs` | `GetUpdateInterval` / `GetUpdateOffset` |
| In-repo `WEDayNightEffectObserverSystem` | Observer + `EnqueueExact` pattern (different phase) |
| In-repo `WEUpdateGroupSystem` | City-wide unfreeze drain |
| In-repo `WriteEverywhereCS2Mod` | Where to register update phases |
| Pack [04](../04-group-catalog.md), [05](../05-formula-to-groups.md), [06](../06-research-gaps.md) §5 | Id + consumers + cadence gap |
