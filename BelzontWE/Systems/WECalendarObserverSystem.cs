using Game;
using Game.Simulation;
using Unity.Mathematics;

namespace BelzontWE
{
    /// <summary>
    /// Refreshes <see cref="WEBuiltinUpdateGroups.CalendarClockMinute"/> / <see cref="WEBuiltinUpdateGroups.CalendarDate"/>
    /// when <see cref="TimeSystem"/> minute-of-day or calendar date changes.
    /// GameSimulation only (no EditorSimulation); culture reformat is <see cref="WEBuiltinUpdateGroups.WeFormatCulture"/>.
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
            // Align with WECalendarFn.GetTimeStringWeLocale minute field (normalizedTime * 24h → minute-of-day).
            var t = m_time.normalizedTime;
            int minute = (int)math.floor(t * 1440f);

            // Same date source as WECalendarFn.GetFormattedDateWeLocale (culture format is WeFormatCulture).
            var dt = m_time.GetCurrentDateTime();
            long dateKey = ((long)dt.Year << 16) | ((long)dt.Month << 8) | (uint)dt.Day;

            if (m_hasSample)
            {
                if (minute != m_prevMinuteOfDay)
                    WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.CalendarClockMinute);
                if (dateKey != m_prevDateKey)
                    WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.CalendarDate);
            }

            m_prevMinuteOfDay = minute;
            m_prevDateKey = dateKey;
            m_hasSample = true;
        }

        public override int GetUpdateInterval(SystemUpdatePhase phase)
        {
            return 64;
        }
    }
}
