using NUnit.Framework;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace BelzontWE.Tests.Systems
{
    /// <summary>FNMAP-obs-0x01: static checks for calendar minute/date observer wiring.</summary>
    [TestFixture]
    public class WECalendarObserverSystemTests
    {
        private static string BelzontWERoot
        {
            get
            {
                var dir = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
                while (dir != null)
                {
                    var candidate = Path.Combine(dir.FullName, "BelzontWE");
                    if (Directory.Exists(candidate) && File.Exists(Path.Combine(candidate, "WriteEverywhereCS2Mod.cs")))
                        return candidate;
                    dir = dir.Parent;
                }
                Assert.Fail("Could not locate BelzontWE project root from " + TestContext.CurrentContext.TestDirectory);
                return null;
            }
        }

        [Test]
        public void CalendarObserver_Interval64_EnqueuesMinuteAndDateOnly()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WECalendarObserverSystem.cs"));
            Assert.That(src, Does.Match(@"GetUpdateInterval[\s\S]*?return\s+64\s*;"));
            Assert.That(src, Does.Contain("WEBuiltinUpdateGroups.CalendarClockMinute"));
            Assert.That(src, Does.Contain("WEBuiltinUpdateGroups.CalendarDate"));
            Assert.That(src, Does.Contain("GetCurrentDateTime"));
            Assert.That(src, Does.Contain("1440f"));
            Assert.That(src, Does.Not.Contain("WeFormatCulture"));
            Assert.That(src, Does.Not.Contain("NeverUpdating"));
            Assert.That(src, Does.Not.Contain("EditorSimulation"));
            Assert.That(Regex.Matches(src, @"EnqueueExact\s*\(").Count, Is.EqualTo(2));
        }

        [Test]
        public void Mod_RegistersCalendarAfterTimeSystem_GameSimulationOnly()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "WriteEverywhereCS2Mod.cs"));
            Assert.That(src, Does.Contain(
                "UpdateAfter<WECalendarObserverSystem, TimeSystem>(SystemUpdatePhase.GameSimulation)"));
            Assert.That(src, Does.Not.Contain(
                "UpdateAfter<WECalendarObserverSystem, TimeSystem>(SystemUpdatePhase.EditorSimulation)"));
        }

        [Test]
        public void CalendarIds_AreGlobalScoped()
        {
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.CalendarClockMinute));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.CalendarDate));
            Assert.IsFalse(WEUpdateGroupDomainBinder.IsEntityScoped((uint)WEBuiltinUpdateGroups.CalendarClockMinute));
        }
    }
}
