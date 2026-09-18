# Feature `0x02` — Locale / culture (observer placement)

**Task:** `FNMAP-obs-0x02` ([0139])  
**Catalog:** [04-group-catalog.md](../04-group-catalog.md) · **Matrix:** [05-formula-to-groups.md](../05-formula-to-groups.md)

**Implemented (2026-09-17):** `GameLocale` via direct `onActiveDictionaryChanged` enqueue in `WriteEverywhereCS2Mod` (subscribe DoOnLoad / unsubscribe OnDispose). `WeFormatCulture` via `WEModData.LocaleFomatting` / `FormatCulture` setters (dedupe on string/name; enqueue on change including invalid→en-US path). No FormatCulture↔game locale auto-sync.

## Events

| Enum (proposed) | Id | Scope | Hook | Placement verdict |
|-----------------|-----|-------|------|-------------------|
| `GameLocale` | `0x00000201` | G | `LocalizationManager.onActiveDictionaryChanged` | **Subscribe** (system + deferred enqueue); do **not** poll |
| `WeFormatCulture` | `0x00000202` | G | `WEModData` `LocaleFomatting` / `FormatCulture` writers | **Direct hook** in settings setters; no ECS poll system |

Both are **global** `EnqueueExact` only (no entity subject).

---

## Summary

- Vanilla fires `Colossal.Localization.LocalizationManager.onActiveDictionaryChanged` from `NotifyActiveDictionaryChanged` on main thread after `SetActiveLocale`, `ReloadActiveLocale`, and source-rebuild paths.
- **`GameLocale`:** **`EnqueueExact` directly in `onActiveDictionaryChanged`** — no observer system. **Always** enqueue (including rebuild without locale id change).
- **`WeFormatCulture`:** setter hook in `WEModData`; **dedupe when culture string changes**; enqueue even on invalid-culture fallback. **Do not** auto-sync FormatCulture when game locale changes.
- Do **not** conflate the two ids: dictionary reload can change translated names without changing `CultureInfo` formatting, and vice versa.

---

## `GameLocale` (`0x00000201`)

### What changes

Strings that resolve through the **game active localization dictionary** / `activeLocaleId`:

- `WELocalizationFn.Translate` / `TranslateWithArgs`
- Name / destination formulae that also take `EntityDisplayName` (`GetEntityName`, static/dynamic destination names, waypoint destination names) — see [05](../05-formula-to-groups.md)

Does **not** by itself update `WEModData.FormatCulture` (separate id).

### Vanilla source (kcs2m)

| Item | Location |
|------|----------|
| Event | `Colossal.Localization.dll` → `Colossal/Localization/LocalizationManager.cs` ~L43: `public event Action onActiveDictionaryChanged;` |
| Invoke | `NotifyActiveDictionaryChanged()` ~L101–109 — skips if `m_SuppressEvents`; otherwise `MainThreadDispatcher.RunOnMainThread(… Invoke())` |
| Locale switch | `SetActiveLocale(string)` ~L206–233 → rebuilds `activeDictionary` then notifies (no-op if same id) |
| Reload | `ReloadActiveLocale()` ~L236–248 → clears/reloads then notifies |
| Access | `GameManager.instance.localizationManager` (`Game.SceneFlow`) |
| Vanilla consumer pattern | `Game/Rendering/LocaleMeshStateSystem.cs`: `+=` in `OnCreate`, `-=` in `OnDestroy`, handler sets `m_LocaleChanged`, work in `OnUpdate` |
| UI apply | `Game/Settings/InterfaceSettings.cs` → `SetActiveLocale`; also `LocalizationBindings`, `SharedSettings` |

Also fires when dictionary **sources** rebuild for the active locale (AddSource/RemoveSource paths that call `NotifyActiveDictionaryChanged`) — useful for WE i18n hot-reload side effects, but still unfreeze `GameLocale` membership.

### Recommendation: subscribe via thin system (not poll)

| Option | Verdict |
|--------|---------|
| Poll `activeLocaleId` each N frames | **Reject** — event exists, rare, already main-thread marshalled |
| Subscribe on mod class only | Possible, but weaker lifecycle vs systems that appear/destroy with world |
| **`EnqueueExact` inside `onActiveDictionaryChanged`** | **Preferred** — no observer system / no interval |
| **`WEGameLocaleObserverSystem`** (dirty flag + `OnUpdate`) | OK if enqueue must stay on system path; **`GetUpdateInterval` = 16** (not `1`) |

Phase: any quiet phase is fine (no sim dependency). e.g. register with `UpdateAt`/`UpdateAfter` on `SystemUpdatePhase.MainLoop` or alongside other WE EndFrame-adjacent observers. No `UpdateAfter` on a lighting/sim system required.

### Code sketch

```csharp
// BelzontWE/Systems/WEGameLocaleObserverSystem.cs (sketch)
using Colossal.Localization;
using Game;
using Game.SceneFlow;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// Unfreezes GameLocale (0x00000201) when the active localization dictionary changes.
    /// </summary>
    public partial class WEGameLocaleObserverSystem : GameSystemBase
    {
        private bool m_localeChanged;

        protected override void OnCreate()
        {
            base.OnCreate();
            var lm = GameManager.instance?.localizationManager;
            if (lm != null)
                lm.onActiveDictionaryChanged += OnActiveDictionaryChanged;
        }

        protected override void OnDestroy()
        {
            var lm = GameManager.instance?.localizationManager;
            if (lm != null)
                lm.onActiveDictionaryChanged -= OnActiveDictionaryChanged;
            base.OnDestroy();
        }

        protected override void OnUpdate()
        {
            if (!m_localeChanged) return;
            m_localeChanged = false;
            WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.GameLocale);
            // After FNMAP-01: cast / use 0x00000201u if enum not yet expanded.
        }

        private void OnActiveDictionaryChanged() => m_localeChanged = true;

        // REQUIRED: never leave default interval 1 for a drain system.
        public override int GetUpdateInterval(SystemUpdatePhase phase) => 16;
    }
}
```

**Preferred alternative (no system):** enqueue in the event handler itself:

```csharp
lm.onActiveDictionaryChanged += () =>
    WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.GameLocale);
```

Registration sketch (`WriteEverywhereCS2Mod`) if the dirty-flag system is used:

```csharp
updateSystem.UpdateAt<WEGameLocaleObserverSystem>(SystemUpdatePhase.MainLoop);
// or UpdateAfter a stable UI/main system — phase is non-critical for a flag drain
```

Bridge / debug equivalent (already exists for arbitrary ids):

```csharp
WEUpdateGroupSystem.Instance?.EnqueueExact(0x00000201u);
// UpdateGroupBridge.RefreshGroup(0x00000201u);
```

### Dependencies

- FNMAP-01: enum member `GameLocale = 0x00000201` + registry / i18n key
- FNMAP-02: annotations on `Translate*`, name/destination formulae that list `GameLocale`
- Existing city-wide unfreeze: `WEUpdateGroupSystem.EnqueueExact` (PSL-05) — **no** entity Refresh API

---

## `WeFormatCulture` (`0x00000202`)

### What changes

Number / date formatting driven by WE’s `CultureInfo`:

- All `WENumberFormattingFn` (`To3/4DigitsValue*`) via `GetCurrentCulture` → `WEModData.FormatCulture`
- `WECalendarFn.GetTimeStringWeLocale` / `GetFormattedDateWeLocale` (AM/PM, date pattern) via `FormatCulture.DateTimeFormat`
- Bridge: `LocalizationBridge.GetWeCultureInfo()`

Settings surface: `WEModData.LocaleFomatting` (`SettingsUITextInput`, section `kFormattingSection`), plus internal `FormatCulture` get/set with `m_cachedCulture` / `localeFomatting` field. Default seed: `GameManager.instance.localizationManager.activeLocaleId` at field init — **not** kept in sync when the game locale later changes.

### Recommendation: direct setter hook (not system)

| Option | Verdict |
|--------|---------|
| ECS system polling `localeFomatting` / `FormatCulture.Name` | **Reject** — only changes on settings write |
| Subscribe game locale and also enqueue `WeFormatCulture` | **Reject by default** — would falsely unfreeze formatters when only dictionary text changed; open question if product wants auto-sync |
| **Call `EnqueueExact` from `LocaleFomatting` / `FormatCulture` setters** | **Preferred** |

No new system; optional tiny helper `WEFormatCultureRefresh.Notify()` if both setters should share one call site.

### Code sketch

```csharp
// Inside WEModData — LocaleFomatting setter (sketch)
[SettingsUISection(kSourcesTab, kFormattingSection)]
[SettingsUITextInput]
public string LocaleFomatting
{
    get => localeFomatting;
    set
    {
        if (localeFomatting == value) return;
        localeFomatting = value;
        m_cachedCulture = null;
        // Prefer clear cache without forcing getter side effects:
        // FormatCulture.ClearCachedData() only if CultureInfo instance already existed.
        World.DefaultGameObjectInjectionWorld?
            .GetExistingSystemManaged<WEUpdateGroupSystem>()?
            .EnqueueExact((uint)WEBuiltinUpdateGroups.WeFormatCulture);
        // or: WEUpdateGroupSystem.Instance?.EnqueueExact(0x00000202u);
    }
}

internal CultureInfo FormatCulture
{
    // get: unchanged (lazy CultureInfo.GetCultureInfo(localeFomatting) + neutral/error fallback)
    set
    {
        if (value == null || value.IsNeutralCulture) return;
        if (m_cachedCulture != null
            && string.Equals(m_cachedCulture.Name, value.Name, StringComparison.Ordinal))
            return;
        m_cachedCulture = value;
        localeFomatting = value.ToString();
        WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.WeFormatCulture);
    }
}
```

Mods using bridge that mutate culture should either go through `FormatCulture` set or call:

```csharp
UpdateGroupBridge.RefreshGroup(0x00000202u);
```

### Dependencies

- FNMAP-01: enum `WeFormatCulture = 0x00000202`
- FNMAP-02: annotate all `WENumberFormattingFn` + calendar WE-locale formatters
- `WEUpdateGroupSystem` may be null early in mod lifecycle — null-conditional enqueue is required (settings UI usually post-world)

---

## Shared notes

- **Enqueue API today:** `WEUpdateGroupSystem.EnqueueExact(params uint[])` → exact mask conditions; drained EndFrame. Bridge: `UpdateGroupBridge.RefreshGroup`.
- **Do not** use `EnqueueMask` with feature base `0x00000200` unless intentionally unfreezing the whole family — catalog events are exact ids.
- **DayNight contrast:** `WEDayNightEffectObserverSystem` is a **poll** system because there is no discrete vanilla event for night-light threshold; locale/culture **do** have discrete hooks — prefer those.

---

## Open questions

**Settled (review):**

| Topic | Decision |
|-------|----------|
| Auto-sync FormatCulture on game locale | **No** — keep independent |
| Dictionary rebuild without id change | **Always enqueue GameLocale** |
| GameLocale hook | **Direct enqueue in handler** (no system) |
| WeFormatCulture timing | **Dedupe in setter** when culture string actually changes |
| Invalid culture / fallback | **Enqueue on change attempt** (even if fallback en-US) |
