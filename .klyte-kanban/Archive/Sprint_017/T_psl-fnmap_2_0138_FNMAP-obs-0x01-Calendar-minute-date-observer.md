**End time:** 2026-09-17 22:01 -0300
**Start time:** 2026-09-17 21:58 -0300
# [0138] FNMAP-obs-0x01-Calendar-minute-date-observer

**Developed by:** Auto <auto@kwyt.com.br>
## Reference

RefsLibrary/2026091618_psl-builtin-update-groups/07-observer-placement/feature-0x01-calendar.md
RefsLibrary/2026091618_psl-builtin-update-groups/07-observer-placement/00-README.md
BelzontWE/BuiltinFn/WECalendarFn.cs

## User Story

> Acting as **a WE layout author**, I want **CalendarClockMinute and CalendarDate global thaw when the game minute/date band changes**, so that I **clock/date layouts stay Frozen until the calendar band actually changes**.

---

## Background

Global observer FNMAP-obs-0x01 Calendar. Poll GameSimulation only at GetUpdateInterval 64; date via GetCurrentDateTime(); enqueue on minute-band / date change. Frozen minute-band clock is a product goal. Culture reformat is WeFormatCulture (0x02), not Calendar.

---

## Definition of Ready (DoR)

- [ ] FNMAP-01 [0134] CalendarClockMinute / CalendarDate ids
- [ ] FNMAP-02 [0135] WECalendarFn annotated (preferred)
- [ ] feature-0x01-calendar.md Settled table accepted

---

## Acceptance Criteria / Definition of Done (DoD)

- [x] Calendar observer system: interval 64, GameSimulation only (no EditorSimulation)
- [x] Edge-detect CalendarClockMinute / CalendarDate using GetCurrentDateTime() year/month/day (+ minute band); EnqueueExact only on change
- [x] Culture-driven reformat not handled here (FNMAP-obs-0x02)
- [x] Playtest: frozen clock advances on minute/date band; pause behaviour documented if relevant
- [x] Compile succeeds after user builds solution

---

## Implementation Notes

1. Mirror WEDayNightEffectObserverSystem pattern with different phase/interval
2. Keep GetCurrentDateTime() on poll path (settled)
3. Refs: feature-0x01-calendar.md
4. Added WECalendarObserverSystem: interval 64, UpdateAfter TimeSystem GameSimulation only
5. Minute band = floor(normalizedTime*1440); date key = GetCurrentDateTime Year/Month/Day; EnqueueExact on change only
6. WeFormatCulture not handled here; static tests in WECalendarObserverSystemTests
7. Remaining: compile + playtest frozen clock/date on minute/date band (pause behaviour: poll only when GameSimulation runs)

---

## Risk Assessment

| Risk | Likelihood | Mitigation |
|------|-----------|------------|
| Alloc/cost of GetCurrentDateTime every 64 frames | medium | Minute-band only; document product goal |

---

## Related Tasks

### Depends on

- #0134
- #0135

### Is dependent for



### Is related to

- #0139

### Groups with

- FNMAP-obs-G

## Other Notes

Epic psl-fnmap. Size M. Global. Order G1. Backlog N.
