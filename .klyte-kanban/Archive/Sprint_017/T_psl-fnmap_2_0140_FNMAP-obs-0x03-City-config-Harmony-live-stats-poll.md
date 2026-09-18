**End time:** 2026-09-17 22:25 -0300
**Start time:** 2026-09-17 22:05 -0300
# [0140] FNMAP-obs-0x03-City-config-Harmony-live-stats-poll

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091618_psl-builtin-update-groups/07-observer-placement/feature-0x03-city.md
RefsLibrary/2026091618_psl-builtin-update-groups/04-group-catalog.md
BelzontWE/BuiltinFn/WECityFn.cs

## User Story

> Acting as **a WE layout author**, I want **City* Refresh for live stats via poll and for config via Harmony on apply paths**, so that I **city-driven layouts update when options apply or live stats change without expensive always-on polls for static cheats**.

---

## Background

Global observer FNMAP-obs-0x03 City. Live stats (pop/money/XP) edge-detect poll interval 64. Config: Harmony-only on apply paths; no config safety poll. No gameplay observer for UnlockAll/UnlimitedMoney/Theme mid-session (groups stay for formulae/mod Refresh). LHT/CityName/disasters/unlock tiles → Harmony. Preload ApplyOptions always enqueue.

---

## Definition of Ready (DoR)

- [ ] FNMAP-01 [0134] City* ids 0x301–0x30A
- [ ] FNMAP-02 [0135] city formulae annotated (preferred)
- [ ] feature-0x03-city.md Settled table accepted

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] WECityLiveStatsObserverSystem (or equiv) edge-detects CityPopulation/CityMoney/CityXP at interval 64; EnqueueExact only on change
- [x] Harmony on ApplyOptions / known apply paths for LHT, CityName, disasters, unlock tiles; always enqueue on preload ApplyOptions
- [x] No mid-session gameplay observer for UnlockAll, UnlimitedMoney, Theme; no config safety poll @256
- [x] Groups remain registered for formulae / mod RefreshGroup
- [x] Compile succeeds after user builds solution

---

## Implementation Notes

1. Single live-stats poll system preferred
2. Harmony postfix MenuUISystem.ApplyOptions / ToolbarBottomUISystem.SetCityName / related
3. Interval policy table in 07 README
4. WECityLiveStatsObserverSystem: interval 64 after CitySystem Modification1; EnqueueExact pop/money/XP on change
5. WECityConfigRefreshPatches: Harmony ApplyOptions always enqueues 0x301–0x307; SetCityName → CityName; Redirector IRedirectableWorldless
6. No config safety poll @256; no mid-session UnlockAll/UnlimitedMoney/Theme observers beyond ApplyOptions
7. Remaining: compile + playtest live stats / apply options / rename
8. ApplyOptions: prefix snapshots override* + name; postfix enqueues only effectively changed keys (leftHandTraffic/naturalDisasters/unlockAll/unlimitedMoney/unlockMapTiles + cityName); CityTheme removed (not written by ApplyOptions)

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Mod writes city config without Refresh | medium | Document mod Refresh; Harmony covers first-party apply |

---

## Related Tasks

### Depends on

- #0134
- #0135

### Is dependent for



### Is related to

- #0147

### Groups with

- FNMAP-obs-G

## Other Notes

Epic psl-fnmap. Size L. Global. Order G3. Backlog N.
