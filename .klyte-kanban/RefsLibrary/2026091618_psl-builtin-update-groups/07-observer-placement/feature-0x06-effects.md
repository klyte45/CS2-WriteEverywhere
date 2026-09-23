# Feature `0x06` — Effects observer / Refresh placement

Board task: **`FNMAP-obs-0x00`** (historical id; feature band is now `0x06`)

*Part of [07-observer-placement](00-README.md). Catalog: [04-group-catalog.md](../04-group-catalog.md).*

**FNMAP-obs-0x00 [0137] verification (2026-09-17):** DayNight observer remains interval **128**, `UpdateAfter LightingSystem` PreCulling, edge → `EnqueueExact(DayNightEffect)` only. No second Effects observer. `NeverUpdating` not enqueued by any `*Observer*` system (regression tests in `WEDayNightEffectObserverVerificationTests`). Playtest day↔night / load still manual before close.

---

## Events table

| Enum | Id | Scope | Recommended placement |
|------|-----|-------|------------------------|
| `DayNightEffect` | `0x00000601` | G | **Keep** existing `WEDayNightEffectObserverSystem`: `UpdateAfter<…, LightingSystem>(PreCulling)`, poll `GetUpdateInterval` **128**, edge-detect night-light on/off → `EnqueueExact(DayNightEffect)` |

`NeverUpdating` (`0x00000000`) is **not** an Effects event — it lives on feature `0x00` alone (see [04](../04-group-catalog.md)). Never register an observer or `EnqueueExact` / `RefreshGroup` for that id.

---

## Recommendation summary

- **Feature `0x06` (Effects)** needs no new observer work beyond DayNight; **feature `0x00`** is NeverUpdating-only.
- `NeverUpdating` is a deliberate no-op for domain observers: annotate constant / pure-transform formulae so membership is explicit, but **do not** enqueue `0`.
- `DayNightEffect` is already wired end-to-end (formula annotation → observer → city-wide unfreeze). Treat FNMAP-obs-0x00 as **documentation / playtest confirmation**, not a greenfield hook.
- Placement is correct because vanilla **`LightingSystem`** (not `PlanetarySystem` alone) writes `NightLight.additionalData.intensity` that WE’s threshold samples. Ordering after `LightingSystem` in `PreCulling` matches that write.

---

## Per-event

### `NeverUpdating` (`0x00000000`) — feature `0x00` (not Effects)

#### Mechanism

**None.** No system, poll, Harmony patch, or C# event.

Policy ([04](../04-group-catalog.md)): use on pure transforms / constant-output helpers. Union with other groups still applies when the formula also calls domain methods; observers must never treat `0` as an unfreeze signal.

#### UpdateAfter / phase

N/A.

#### Vanilla / WE touchpoints (evidence)

| Location | Role |
|----------|------|
| `BelzontWE/Systems/WEBuiltinUpdateGroups.cs` | Enum member `NeverUpdating = 0x00000000u`; registered with other builtins |
| `WEUpdateGroupSystem.EnqueueExact` | Would unfreeze layouts that list `0` if called — **callers must not** enqueue this id |
| Catalog policy | Constant-output → annotate `NeverUpdating`; domain “usually static” values keep their **domain** ids instead |

#### Code sketch

```csharp
// Do not add an observer. Call sites that Refresh must skip 0:
public static void SafeEnqueueExact(params uint[] ids)
{
    if (ids == null) return;
    for (int i = 0; i < ids.Length; i++)
    {
        var id = ids[i];
        if (id == (uint)WEBuiltinUpdateGroups.NeverUpdating) continue;
        WEUpdateGroupSystem.Instance?.EnqueueExact(id);
    }
}
```

Observers for other features should enqueue **exact domain ids** only. Prefer not using `RefreshGroupByMask(0x00000000, 0xFFFFFF00)` for “all Effects” — that mask also matches `NeverUpdating` ([01](../01-id-layout-feature-event.md)).

#### Alternatives rejected

| Alternative | Why rejected |
|-------------|--------------|
| Empty buffer instead of annotating `0` | Empty = “off”; `NeverUpdating` is intentional membership for tooling / suggest-groups |
| Periodic poll that “refreshes NeverUpdating” | Contradicts id semantics; would mass-unfreeze frozen constants |
| Family mask unfreeze with base `0` | Collides with NeverUpdating; Effects use `ByMask(0x00000600, FamilyMask)` or exact `DayNightEffect` |

#### Risks

- Accidental `EnqueueExact(0)` or mask with base `0` unfreezes every layout that listed `NeverUpdating`.
- Authors confusing “usually static in vanilla” domains with `NeverUpdating` — keep domain ids for mod Refresh ([04](../04-group-catalog.md)).

---

### `DayNightEffect` (`0x00000601`) — **existing placement (authoritative)**

#### Mechanism

**Existing ECS system + edge poll** (not Harmony, not a vanilla C# event).

1. Sample planetary night-light on/off with the same helper as the formula.
2. On boolean change (after first sample), call `WEUpdateGroupSystem.Instance.EnqueueExact((uint)WEBuiltinUpdateGroups.DayNightEffect)`.
3. `WEUpdateGroupSystem` drains pending conditions at **EndFrame** and disables matching enabled `WEFormulaeFrozen`.

#### UpdateAfter / phase

| Item | Value |
|------|--------|
| Registration | `WriteEverywhereCS2Mod`: `updateSystem.UpdateAfter<WEDayNightEffectObserverSystem, LightingSystem>(SystemUpdatePhase.PreCulling);` |
| Interval | `GetUpdateInterval` → **128** (power-of-2; **≥ 2 required** — see [00-README interval policy](00-README.md)) |
| Drain | `WEUpdateGroupSystem` — `AllowedPhase.EndFrame` (enqueue is phase-agnostic; unfreeze runs EndFrame) |

#### Vanilla / WE touchpoints (evidence)

**WE (in-repo)**

| Path | Evidence |
|------|----------|
| `BelzontWE/Systems/WEDayNightEffectObserverSystem.cs` | Holds `PlanetarySystem`; `OnUpdate` → `WENightLightSampling.IsNightLightOn`; edge → `EnqueueExact(DayNightEffect)`; `GetUpdateInterval` = 128 |
| `BelzontWE/Utils/WENightLightSampling.cs` | `NightLightOnThreshold = 0.5f`; `nightLight.isValid && intensity > 0.5f` |
| `BelzontWE/BuiltinFn/WEEffectsFn.cs` | `GetNightLight01` annotated `RequiredUpdateGroups = [DayNightEffect]`; same sampling helper |
| `BelzontWE/WriteEverywhereCS2Mod.cs` | Comment block + `UpdateAfter<WEDayNightEffectObserverSystem, LightingSystem>(PreCulling)` (line ~92) |
| `BelzontWE/Systems/WEUpdateGroupSystem.cs` | `EnqueueExact` → pending `WEUpdateGroupMaskCondition.Exact` |

**Vanilla (kcs2m `Game.dll`)**

| Touchpoint | Evidence |
|------------|----------|
| `Game/Common/SystemOrder.cs` ~640–645 | Both `PlanetarySystem` and `LightingSystem` registered `UpdateAt<>(SystemUpdatePhase.PreCulling)`; **Planetary before Lighting** in the registration list |
| `Game/Simulation/PlanetarySystem.cs` | Owns `NightLight` (`LightData`); exposes `NightLight => m_NightLight`; `LightData.additionalData` is `HDAdditionalLightData` (has `.intensity`) |
| `Game/Rendering/LightingSystem.cs` | `OnCreate`: `m_PlanetarySystem = GetOrCreateSystemManaged<PlanetarySystem>()`; `OnUpdate` reads `m_PlanetarySystem.NightLight` and **assigns** `night.additionalData.intensity` per dawn/day/dusk/night branches (e.g. full night intensity, lerps, or `0f` in day) |
| `LightingSystem` | No `GetUpdateInterval` override (runs on default PreCulling cadence); WE’s 128 interval is WE-local |

**Why after `LightingSystem`:** Planetary updates light **transforms**; Lighting writes the **intensity** WE thresholds. Sampling before Lighting would see stale intensity for the current frame’s day/night state.

```text
PreCulling (vanilla SystemOrder excerpt):
  … → PlanetarySystem → … → LightingSystem → …
       (positions)              (writes NightLight.intensity)

WE registration:
  UpdateAfter<WEDayNightEffectObserverSystem, LightingSystem>(PreCulling)
       → sample intensity → maybe EnqueueExact(0x00000601)

EndFrame:
  WEUpdateGroupSystem drains → unfreeze Frozen layouts with DayNightEffect membership
```

#### Code sketch (existing — keep; illustrative)

```csharp
// BelzontWE/Systems/WEDayNightEffectObserverSystem.cs (current shape)
public partial class WEDayNightEffectObserverSystem : GameSystemBase
{
    private PlanetarySystem m_planetary;
    private bool m_hasPreviousSample;
    private bool m_previousNightLightOn;

    protected override void OnCreate()
    {
        base.OnCreate();
        m_planetary = World.GetOrCreateSystemManaged<PlanetarySystem>();
    }

    protected override void OnUpdate()
    {
        var on = WENightLightSampling.IsNightLightOn(m_planetary);
        if (m_hasPreviousSample)
        {
            if (m_previousNightLightOn == on) return;
            WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.DayNightEffect);
        }
        m_previousNightLightOn = on;
        m_hasPreviousSample = true;
    }

    public override int GetUpdateInterval(SystemUpdatePhase phase) => 128;
}

// WriteEverywhereCS2Mod.OnCreateSystems (registration)
updateSystem.UpdateAfter<WEDayNightEffectObserverSystem, LightingSystem>(SystemUpdatePhase.PreCulling);
```

Sampling helper (shared with formula):

```csharp
// BelzontWE/Utils/WENightLightSampling.cs
public static bool IsNightLightOn(PlanetarySystem planetarySystem)
{
    if (planetarySystem == null) return false;
    var nightLight = planetarySystem.NightLight;
    return nightLight.isValid && (nightLight.additionalData?.intensity ?? 0f) > NightLightOnThreshold; // 0.5f
}
```

#### Alternatives rejected

| Alternative | Why rejected |
|-------------|--------------|
| Observe `LightingSystem.state` (Dawn/Day/Night/…) | Formula is **binary** night-light intensity threshold, not full TOD state; would over-unfreeze |
| Poll `TimeSystem` / calendar minute | Wrong domain for `GetNightLight01`; calendar is feature `0x01` |
| Harmony postfix on `LightingSystem.OnUpdate` | Heavier than UpdateAfter; edge poll at 128 already cheap |
| `UpdateAfter` `PlanetarySystem` only | Intensity written later by Lighting; risk of one-band lag / wrong edge |
| Every-frame PreCulling poll | Unnecessary; night/day edge is rare; 128 matches other WE banding habits |
| Subject Refresh | Global effect; no domain entity ([02](../02-systemwide-vs-overridable.md)) |

#### Risks

- **Latency:** up to ~128 frames between intensity cross and observer sample; plus unfreeze only at EndFrame — acceptable for night-light UI, not for per-frame emissive sync.
- **First sample:** no enqueue on first OnUpdate (establishes baseline only) — correct to avoid load-time mass unfreeze; layouts evaluate once then freeze until a real edge.
- **Invalid lights:** `isValid == false` → treated as off; when lights become valid mid-session, a false→true edge can fire (desired).
- **Comment drift:** mod comment says “reads LightingSystem / PlanetarySystem”; code only holds `PlanetarySystem` but **depends on Lighting’s prior write** via UpdateAfter ordering.
- **Photo-mode / `overrideTime`:** Lighting forces state handling when `PlanetarySystem.overrideTime` — intensity still updated; edges should still fire; worth a playtest row if photo mode toggles night lighting abruptly.

---

## Dependencies

| Slice | Relation to FNMAP-obs-0x00 |
|-------|----------------------------|
| **FNMAP-01** | Keep enum ids `0` / `1`; locale keys. No observer change. |
| **FNMAP-02** | Annotate other builtins; Effects formula already has `DayNightEffect`. |
| **FNMAP-03** | **Not required** for this feature (global only). |
| **FNMAP-obs-0x0*** | Sibling global observer tasks — DayNight is the **reference pattern** for other G polls. |
| **FNMAP-obs-0x00** | Docs + optional playtest (day↔night, time override, load). Likely **no code** unless bugs found. |

---

## Open questions

**Settled (review):**

| Topic | Decision |
|-------|----------|
| DayNight `GetUpdateInterval` | **128** (keep current) |
| Photo-mode / `overrideTime` playtest | **No** — optional manual only |
| Future Effects events (`0x02`+) | **Maybe later** — reserve catalog only; no second observer design now |
| `EnqueueExact(0)` guard | **Convention only** — no debug guard in system/bridge |

~~1. Is **128** still the desired band…~~ ~~2. Should photo-mode…~~ ~~3. Any second Effects event…~~ ~~4. Harden against accidental…~~
