# Feature `0x01` — Calendar observer / Refresh placement

**Suggested task:** `FNMAP-obs-0x01`  
**Epic (future):** `psl-fnmap`  
**Scope:** Docs only — no product code / Kanban in this pack.

---

## Events

| Enum name (proposed) | Id | Scope | Formula consumers | Detect |
|----------------------|-----|-------|-------------------|--------|
| `CalendarClockMinute` | `0x00000101` | G | `WECalendarFn.GetTimeStringWeLocale` | Minute-of-day bucket from `TimeSystem.normalizedTime` |
| `CalendarDate` | `0x00000102` | G | `WECalendarFn.GetFormattedDateWeLocale` | Date components from `TimeSystem.GetCurrentDateTime()` |

`0x00000100` reserved (feature base). Culture / AM-PM format strings are **`WeFormatCulture` (`0x00000202`)**, not these events.

**Not this feature:** `EffectFlagSystem` day/night (`kDayBegin` / `kNightBegin`) — that is lighting/behavior TOD, not the displayed clock/date. Do **not** hitch Calendar to EffectFlagSystem or `DayNightEffect`.

---

## Summary

| Topic | Recommendation |
|-------|----------------|
| Mechanism | **Poll** — clean public APIs on `TimeSystem`; **no Harmony** |
| System | One `WECalendarObserverSystem` (mirror `WEDayNightEffectObserverSystem`) |
| Phase | `SystemUpdatePhase.GameSimulation` |
| Ordering | `UpdateAfter<WECalendarObserverSystem, TimeSystem>(GameSimulation)` |
| Cadence | `GetUpdateInterval` → **32** (locked; power-of-2 ≥ 2 — [interval policy](00-README.md)); **enqueue only on bucket/date change** |
| Thaw today | `WEUpdateGroupSystem.Instance.EnqueueExact(id)` (global) |
| Harmony | **None** — `normalizedTime` / `GetCurrentDateTime()` are sufficient; `DebugAdvanceTime` is caught on next poll |

Vanilla `TimeSystem` (`Game.Simulation`) updates at `GameSimulation` / `EditorSimulation` (`SystemOrder`), recomputing `m_Time` / `m_Date` / `m_Year` from `SimulationSystem.frameIndex` + `TimeData` / `TimeSettingsData`. WE formulae already call the same surface (`WECalendarFn`).

---

## Vanilla APIs (kcs2m)

`Game/Simulation/TimeSystem.cs` + `ITimeSystem`:

| API | Role for Calendar |
|-----|-------------------|
| `float normalizedTime` | TOD in `[0,1)` — source for clock minute bucket |
| `float normalizedDate` | Year fraction — optional cheaper date key with `year` / `daysPerYear` |
| `int year` / `int daysPerYear` | Calendar year / length |
| `DateTime GetCurrentDateTime()` | Same path formulae use for date strings (hour/minute/day from normalized fields) |
| `void DebugAdvanceTime(int minutes)` | Mutates `TimeData.m_FirstFrame`; next `OnUpdate` refreshes fields — poll covers it |

`GetCurrentDateTime()` builds hour/minute the same way the clock formula does (`Floor(24 * normalizedTime)`, `Floor(60 * (24 * t − hour))`). Minute bucket from `normalizedTime` alone is enough for `CalendarClockMinute` and avoids allocating `DateTime` on every poll.

Registration: `updateSystem.UpdateAt<TimeSystem>(SystemUpdatePhase.GameSimulation)` (also `EditorSimulation`).

---

## Per-event detail

### `CalendarClockMinute` (`0x00000101`)

**Why:** `GetTimeStringWeLocale` formats `normalizedTime * 24` with minute resolution (`math.floor(time * 60 % 60)`). PSL freeze after first eval needs thaw when the **displayed minute** changes — not every render/sim frame.

**Detect:**

```csharp
// Align with WECalendarFn.GetTimeStringWeLocale minute field
int MinuteOfDay(float normalizedTime)
    => (int)math.floor(normalizedTime * 1440f); // 24*60; t in [0,1) → 0..1439
```

On change vs previous sample → `EnqueueExact(0x00000101u)` (or enum once FNMAP-01 lands).

**Do not:** enqueue every observer tick; do not use EffectFlag night bands.

---

### `CalendarDate` (`0x00000102`)

**Why:** `GetFormattedDateWeLocale` reads `GetCurrentDateTime()` (then applies author `dateFormat` / WE FormatCulture). Default format is month+year; custom formats may include day — key on full date components.

**Detect (preferred, matches formula source):**

```csharp
var dt = m_time.GetCurrentDateTime();
// Stable date key without culture
long dateKey = ((long)dt.Year << 16) | ((long)dt.Month << 8) | (uint)dt.Day;
```

**Cheaper alternate (no `DateTime` alloc):**

```csharp
int dayIndex = Mathf.FloorToInt(m_time.daysPerYear * m_time.normalizedDate) % m_time.daysPerYear;
long dateKey = ((long)m_time.year << 16) | (uint)dayIndex;
```

Prefer the `GetCurrentDateTime` key unless profiling shows alloc pressure; poll interval is already low-rate.

On change → `EnqueueExact(0x00000102u)`.

**Note:** Formula also does `time.AddMonths(time.Day - time.Month)` before format. Observer keys **raw** `GetCurrentDateTime` date parts (catalog). If that transform ever desyncs displayed month from raw components, revisit — open question below.

---

## Code sketch — `WECalendarObserverSystem`

Pattern: `BelzontWE/Systems/WEDayNightEffectObserverSystem.cs` (change-detect + `EnqueueExact` + `GetUpdateInterval`).

```csharp
using Game;
using Game.Simulation;
using Unity.Mathematics;
using UnityEngine;

namespace BelzontWE
{
    /// <summary>
    /// Refreshes CalendarClockMinute / CalendarDate when TimeSystem TOD minute or date changes.
    /// </summary>
    public partial class WECalendarObserverSystem : GameSystemBase
    {
        private TimeSystem m_time;
        private bool m_hasSample;
        private int m_prevMinuteOfDay;
        private long m_prevDateKey;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_time = World.GetOrCreateSystemManaged<TimeSystem>();
        }

        protected override void OnUpdate()
        {
            var t = m_time.normalizedTime;
            int minute = (int)math.floor(t * 1440f);

            var dt = m_time.GetCurrentDateTime();
            long dateKey = ((long)dt.Year << 16) | ((long)dt.Month << 8) | (uint)dt.Day;

            if (m_hasSample)
            {
                if (minute != m_prevMinuteOfDay)
                    WEUpdateGroupSystem.Instance?.EnqueueExact(0x00000101u); // CalendarClockMinute
                if (dateKey != m_prevDateKey)
                    WEUpdateGroupSystem.Instance?.EnqueueExact(0x00000102u); // CalendarDate
            }

            m_prevMinuteOfDay = minute;
            m_prevDateKey = dateKey;
            m_hasSample = true;
        }

        public override int GetUpdateInterval(SystemUpdatePhase phase)
        {
            // Locked: minute/date edge-detect. Not 1 (default). DayNight uses 128; clock wants snappier catch-up.
            return 32;
        }
    }
}
```

**Registration** (`WriteEverywhereCS2Mod`, beside DayNight wiring):

```csharp
updateSystem.UpdateAfter<WECalendarObserverSystem, TimeSystem>(
    SystemUpdatePhase.GameSimulation);
```

Optional mirror for editor time scrubbing:

```csharp
updateSystem.UpdateAfter<WECalendarObserverSystem, TimeSystem>(
    SystemUpdatePhase.EditorSimulation);
```

(Only if calendar text is shown/evaluated in editor play — open question.)

**Harmony:** not recommended. No private event or sealed path required; poll after `TimeSystem` is the clean hook.

---

## Dependencies

| Dep | Why |
|-----|-----|
| **FNMAP-01** | Enum members `CalendarClockMinute` / `CalendarDate` + registry / i18n keys |
| **FNMAP-02** | Annotate `WECalendarFn` formulae (`RequiredUpdateGroups`) per [05](../05-formula-to-groups.md) |
| Existing thaw | `WEUpdateGroupSystem.EnqueueExact` — already global; no FNMAP-03 |
| Vanilla | `TimeSystem` on `GameSimulation` (kcs2m: `SystemOrder` ~L359) |
| Pattern ref | `WEDayNightEffectObserverSystem` + `UpdateAfter<…, LightingSystem>(PreCulling)` |

Culture-driven reformat of the same minute/date → **`WeFormatCulture` observer** (`FNMAP-obs-0x02`), not Calendar.

---

## Open questions

1. **Sim-speed lag** — at max speed, interval 32 may miss a displayed minute for a fraction of a real-time second; raise to 16 only if playtest complains (still ≥ 2).
2. **EditorSimulation** — register the same observer there for editor TOD tools, or game-only like current DayNight PreCulling wiring?
3. **Date key vs formula `AddMonths` quirk** — should the observer replicate `GetFormattedDateWeLocale`’s `AddMonths(Day - Month)` so thaw matches the string authors see?
4. **Product: frozen ticking clock** — still the [06](../06-research-gaps.md) spike: is minute-band PSL desirable, or should clock stay unannotated / live?
5. **Alloc** — keep `GetCurrentDateTime()` on the poll path, or switch date detection to `year` + floored `normalizedDate` day index?
