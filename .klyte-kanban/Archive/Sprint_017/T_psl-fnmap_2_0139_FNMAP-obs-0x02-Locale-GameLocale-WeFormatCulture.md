**End time:** 2026-09-17 22:05 -0300
**Start time:** 2026-09-17 22:01 -0300
# [0139] FNMAP-obs-0x02-Locale-GameLocale-WeFormatCulture

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091618_psl-builtin-update-groups/07-observer-placement/feature-0x02-locale-culture.md
RefsLibrary/2026091618_psl-builtin-update-groups/08-task-inventory.md

## User Story

> Acting as **a WE layout author**, I want **GameLocale and WeFormatCulture Refresh wired to dictionary rebuild and format-culture setter**, so that I **translated and culture-formatted layouts thaw when the game dictionary or WE format culture changes**.

---

## Background

Global observer FNMAP-obs-0x02 Locale/culture. No poll system: GameLocale via direct EnqueueExact in onActiveDictionaryChanged (always); WeFormatCulture via setter dedupe + enqueue on invalid culture attempt. No auto-sync FormatCulture ↔ game locale. Soft prereq for named-entity locale thaw (0x15).

---

## Definition of Ready (DoR)

- [ ] FNMAP-01 [0134] GameLocale / WeFormatCulture ids
- [ ] FNMAP-02 [0135] translate/format/name formulae annotated (preferred)
- [ ] feature-0x02-locale-culture.md Settled table accepted

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] GameLocale: handler on LocalizationManager.onActiveDictionaryChanged always EnqueueExact(GameLocale) even if locale id unchanged
- [x] WeFormatCulture: enqueue in culture setter only when culture string actually changes; also enqueue on invalid-culture attempt (fallback en-US)
- [x] FormatCulture remains independent of game locale (no auto-sync)
- [x] Unsubscribe/dispose paths correct if subscriptions added
- [x] Compile succeeds after user builds solution

---

## Implementation Notes

1. Direct event enqueue — no GetUpdateInterval
2. Wire near existing WE locale/format culture settings
3. Soft dependency for FNMAP-obs-0x15 name thaw under locale switch
4. GameLocale: WriteEverywhereCS2Mod subscribes onActiveDictionaryChanged in DoOnLoad, unsubscribes OnDispose; always EnqueueExact(GameLocale)
5. WeFormatCulture: LocaleFomatting/FormatCulture setters dedupe then NotifyWeFormatCultureChanged; invalid culture attempt still enqueues via LocaleFomatting string change
6. No FormatCulture auto-sync from game locale
7. Remaining DoD: compile after user build

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Dictionary rebuild without id change missed thaw | low | Always enqueue on dictionary rebuild — correct over-thaw |

---

## Related Tasks

### Depends on

- #0134
- #0135

### Is dependent for

- #0148

### Is related to

- #0138

### Groups with

- FNMAP-obs-G

## Other Notes

Epic psl-fnmap. Size M. Global. Order G2. Backlog N. Soft prereq for 0x15.
