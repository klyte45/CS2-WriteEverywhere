# Feature `0x13` — Company / trade cost (global band 1024)

*Part of pack `2026091618_psl-builtin-update-groups` → [00-README](00-README.md). Docs only.*

| Field | Value |
|-------|--------|
| Feature | `0x13` Company / renter trade cost |
| Scope | **G** — [02](../02-global-vs-entity-bounded.md), [04](../04-group-catalog.md) |
| Domain subject | N/A (layout-owner thaw unused for G) |
| Formulae | `WERenterFn.GetTradeCost*` — [05](../05-formula-to-groups.md) |
| Future board task | `FNMAP-obs-0x13` |
| Vanilla research | kcs2m `Game.dll` (buildGuid `d124bec16c0748da9ebf48366d9c1d68`) |

**Scope lock (2026-09-17):** Keep **`CompanyTradeCost`** as its own global group. Primary observer: `GetUpdateInterval` **1024** → `EnqueueExact(CompanyTradeCost)` on `GameSimulation` (pause early-out like SimulationFrame). Do **not** fold into `SimulationFrame`. Avoid city-wide E ChangeFilter as the primary path.

**Update interval:** **1024** (power-of-2; display-tolerant prices).

---

## Catalog events

| Enum | Id | Scope | Formulae | What changes |
|------|-----|-------|----------|--------------|
| `CompanyTradeCost` | `0x00001301` | **G** | `GetTradeCost*` | Trade cost slots — global thaw every **1024** sim ticks |

`0x00001300` reserved (feature base).

---

## Summary recommendation

| Approach | Verdict |
|----------|---------|
| **Global band observer `CompanyTradeCost` @ 1024** | **Preferred** |
| **Fold into `SimulationFrame`** | **Do not** — keep a dedicated id / slower cadence |
| **Global `RefreshGroup(CompanyTradeCost)`** | Optional rare / mod path |
| **ChangeFilter + entity Enqueue over all TradeCost** | **Avoid** as primary |
| **Harmony on `EconomyUtils.SetTradeCost`** | **Avoid** (Burst) |

Building ↔ company occupancy remains `BuildingMainRenter` (`0x12`).

---

## WE surface (in-repo)

```11:24:BelzontWE/BuiltinFn/WERenterFn.cs
        [WEFormula(typeof(TradeCost))]
        public static TradeCost GetTradeCost(Entity reference, Dictionary<string, string> vars) => ...
        public static TradeCost GetTradeCost0(Entity reference) => ... // buffer[0]
        // GetTradeCost1 … GetTradeCost4 → buffer[1]…[4]
```

- Reads `DynamicBuffer<TradeCost>` on `reference` (typically the company from `WEBuildingFn.GetBuildingMainRenter`).
- Index helpers use **buffer slot**, while vanilla `EconomyUtils.GetTradeCost` / `SetTradeCost` key by **`Resource`**. New `costs.Add` can shift slot indices → Refresh on any buffer mutate (including Add) is required for `GetTradeCost0`…`4`.

Domain at freeze: **none** for this G id. Formulae keep `RequiredUpdateGroups = CompanyTradeCost`; observer thaws globally on the 1024 band.

---

## Vanilla: `TradeCost` buffer

### Type (kcs2m `Game/Companies/TradeCost.cs`)

`IBufferElementData`: `m_Resource`, `m_BuyCost`, `m_SellCost`, `m_LastTransferRequestTime`.

### Who gets the buffer (prefabs)

| Prefab / archetype | Path |
|--------------------|------|
| `ProcessingCompany` | adds `TradeCost` |
| `StorageCompany` | adds `TradeCost` |
| `CargoTransportStation` | adds `TradeCost` |
| `OutsideConnection` | adds `TradeCost` |
| City entity | `CitySystem` migration / `AddBuffer<TradeCost>(m_City)` |

Serialization gap-fill: `RequiredComponentSystem` adds missing `TradeCost` on `ProcessingCompany`; `TradeCostFixSystem` RW-migrates existing buffers.

### Shared write helper

`EconomyUtils.SetTradeCost(resource, newcost, costs, keepLastTime, buyLerp, sellLerp)` (`Game/Economy/EconomyUtils.cs` ~266): update matching `m_Resource` row or `costs.Add`. This is the choke point for **value** writes — but not for `.Clear()`.

### Writers (SetTradeCost call sites)

| System | Job (Burst) | Interval | Subjects written |
|--------|-------------|----------|------------------|
| `ResourceBuyerSystem` | `BuyJob` **Burst** | `16` | Seller + buyer company buffers (skips OC seller sell-side / OC buyer in some branches) |
| `ResourceExporterSystem` | `HandleExportsJob` **Burst** | `16` | Buyer / seller / OC export partners |
| `StorageTransferSystem` | `HandleTransfersJob` **Burst** | `16` | Source, destination, **and city** `TradeCost` |
| `StorageCompanySystem` | `StorageJob` (+ helpers) **RW** | `64` | Storage / station / OC station companies; also `.Clear()` on some entities |
| `TradeSystem` | `TradeJob` **Burst** | `262144 / 128` (~128/day) | Outside-connection `StorageCompany` buffers from cached OC prices |
| `CitySystem` | managed deserialize | once | City buffer seed (version migration) |

Debug: `DebugSystem` can `.Clear()` TradeCost buffers — ignore for production observer unless needed.

**No** `Event` + `TradeCostUpdated`-style component found (unlike `RentersUpdated` for `0x12`).

### Readers (no Refresh)

Pathfind / AI / UI read-only: `BuyingCompanySystem`, `ResourcePathfindSetup`, `ResourceAvailabilitySystem`, `CommercialAISystem`, `ProfitabilitySection`, `DeveloperInfoUISystem`, happiness helpers, etc.

---

## Harmony vs ChangeFilter vs poll

| Approach | Why |
|----------|-----|
| **Harmony `EconomyUtils.SetTradeCost`** | Hot callers are Burst → postfix **does not run** on the real write path. |
| **Harmony multi-system `OnUpdate`** | Many systems; still need entity list of what changed → reinvent ChangeFilter. |
| **`EntityQuery` + `SetChangedVersionFilter(TradeCost)`** | Catches buffer writes/Clear from any system after last complete; subject = changed entity. Vanilla already uses this pattern (`CountHouseholdDataSystem`). |
| **Poll domain subjects** | Safer / cheaper if city-wide ChangeFilter is noisy (OC + city + every storage). Prefer intersect ChangeFilter results with known `WEUpdateGroupDomain` subjects for `0x1301`. |

---

## Recommended observer (design)

### `WECompanyTradeCostObserverSystem` (shipped shape)

Register in `WriteEverywhereCS2Mod` on `SystemUpdatePhase.GameSimulation` (same phase family as `WESimulationFrameObserverSystem`).

```csharp
public partial class WECompanyTradeCostObserverSystem : GameSystemBase
{
    public const int kTradeCostBand = 1024;
    SimulationSystem m_simulation;

    protected override void OnUpdate()
    {
        if (m_simulation.selectedSpeed == 0f)
            return;
        WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.CompanyTradeCost);
    }

    public override int GetUpdateInterval(SystemUpdatePhase phase) => kTradeCostBand;
}
```

Thaw drain remains `WEUpdateGroupSystem` — observer only enqueues. **No** ChangeFilter / entity subject for this G id.

### Mod Refresh

Other mods that need an immediate thaw (outside the 1024 band) should call:

```csharp
UpdateGroupBridge.RefreshGroup(WEBuiltinUpdateGroups.CompanyTradeCost);
```

---

## Domain binder (FNMAP-03)

Not used for catalog-G `CompanyTradeCost`. Formulae still list `RequiredUpdateGroups = CompanyTradeCost`; thaw is city-wide on the band.

---

## Cross-feature

| Related | Interaction |
|---------|-------------|
| `BuildingMainRenter` `0x1202` | Occupancy change → new company on next eval; does **not** replace TradeCost band thaw for prices |
| `SimulationFrame` `0x05` | Separate faster band — do not fold TradeCost into it |

---

## Dependencies

| Task | Why |
|------|-----|
| FNMAP-01 | Enum / register `CompanyTradeCost = 0x00001301` |
| (optional) FNMAP-obs-0x12 | Building→renter binding; not a hard blocker |

---

## Open questions

**Settled (review — 2026-09-17 scope lock):**

| Topic | Decision |
|-------|----------|
| E vs G | **G** — keep dedicated id; not city-wide E observe |
| Primary path | Global observer **`CompanyTradeCost` @ interval 1024** |
| Fold into `SimulationFrame` | **No** — slower dedicated band |
| Dedicated ChangeFilter E observer | **Do not ship** as primary |
| Mod Refresh | Optional `RefreshGroup(CompanyTradeCost)` |