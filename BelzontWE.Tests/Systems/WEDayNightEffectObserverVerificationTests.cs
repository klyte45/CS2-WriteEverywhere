using NUnit.Framework;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace BelzontWE.Tests.Systems
{
    /// <summary>
    /// FNMAP Effects (feature 0x06): static verification that DayNight stays the Effects reference pattern
    /// and NeverUpdating (feature 0x00) is never treated as an unfreeze signal by WE observers.
    /// </summary>
    [TestFixture]
    public class WEDayNightEffectObserverVerificationTests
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
        public void DayNightObserver_Interval128_EnqueuesOnlyDayNightEffect()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WEDayNightEffectObserverSystem.cs"));
            Assert.That(src, Does.Match(@"GetUpdateInterval[\s\S]*?return\s+128\s*;"));
            Assert.That(src, Does.Contain("WEBuiltinUpdateGroups.DayNightEffect"));
            Assert.That(src, Does.Not.Contain("NeverUpdating"));
            Assert.That(Regex.Matches(src, @"EnqueueExact\s*\(").Count, Is.EqualTo(1));
        }

        [Test]
        public void Mod_RegistersDayNightAfterLightingSystem_PreCulling()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "WriteEverywhereCS2Mod.cs"));
            Assert.That(src, Does.Contain(
                "UpdateAfter<WEDayNightEffectObserverSystem, LightingSystem>(SystemUpdatePhase.PreCulling)"));
        }

        [Test]
        public void ProductionCode_ObserversNeverEnqueueNeverUpdating()
        {
            var systemsDir = Path.Combine(BelzontWERoot, "Systems");
            var offenders = Directory.GetFiles(systemsDir, "*Observer*.cs")
                .Select(path => (path, text: File.ReadAllText(path)))
                .Where(x =>
                    x.text.Contains("EnqueueExact") &&
                    (x.text.Contains("NeverUpdating")
                     || Regex.IsMatch(x.text, @"EnqueueExact\s*\(\s*\(uint\)\s*0\b")
                     || Regex.IsMatch(x.text, @"EnqueueExact\s*\(\s*0\s*u?\s*[,)]")))
                .Select(x => Path.GetFileName(x.path))
                .ToList();

            Assert.That(offenders, Is.Empty,
                "Observer systems must not enqueue NeverUpdating (0): " + string.Join(", ", offenders));
        }

        [Test]
        public void EffectsFeature_OnlyDayNightObserverExists()
        {
            var observers = Directory.GetFiles(Path.Combine(BelzontWERoot, "Systems"), "*Observer*.cs")
                .Select(Path.GetFileName)
                .ToList();
            Assert.That(observers, Does.Contain("WEDayNightEffectObserverSystem.cs"));
            // No second Effects-family observer beyond DayNight (catalog may reserve 0x06 event 0x02+ later).
            Assert.That(observers.Where(n => n.Contains("Effect") || n.Contains("Night")).ToList(),
                Is.EqualTo(new[] { "WEDayNightEffectObserverSystem.cs" }));
        }

        [Test]
        public void BuiltinUpdateGroups_DayNightEffectIsFeature06_NeverUpdatingOwnsFeature00()
        {
            Assert.That((uint)WEBuiltinUpdateGroups.NeverUpdating, Is.EqualTo(0x00000000u));
            Assert.That((uint)WEBuiltinUpdateGroups.DayNightEffect, Is.EqualTo(0x00000601u));
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WEBuiltinUpdateGroups.cs"));
            Assert.That(src, Does.Contain("Feature 0x00 — NeverUpdating"));
            Assert.That(src, Does.Contain("Feature 0x06 — Effects"));
            Assert.That(src, Does.Contain("DayNightEffect = 0x00000601u"));
        }
    }
}
