using NUnit.Framework;
using System.IO;
using System.Text.RegularExpressions;

namespace BelzontWE.Tests.Systems
{
    /// <summary>FNMAP-obs-0x03: live-stats poll + Harmony city config apply paths.</summary>
    [TestFixture]
    public class WECityObserverVerificationTests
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
        public void LiveStatsObserver_Interval64_EnqueuesOnlyLiveStatIds()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WECityLiveStatsObserverSystem.cs"));
            Assert.That(src, Does.Match(@"GetUpdateInterval[\s\S]*?=>\s*64"));
            Assert.That(src, Does.Contain("CityPopulation"));
            Assert.That(src, Does.Contain("CityMoney"));
            Assert.That(src, Does.Contain("CityXP"));
            Assert.That(src, Does.Not.Contain("CityUnlockAll"));
            Assert.That(src, Does.Not.Contain("CityTheme"));
            Assert.That(src, Does.Not.Contain("NeverUpdating"));
            Assert.That(Regex.Matches(src, @"EnqueueExact\s*\(").Count, Is.EqualTo(3));
        }

        [Test]
        public void Mod_RegistersLiveStatsAfterCitySystem_Modification1()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "WriteEverywhereCS2Mod.cs"));
            Assert.That(src, Does.Contain(
                "UpdateAfter<WECityLiveStatsObserverSystem, CitySystem>(SystemUpdatePhase.Modification1)"));
        }

        [Test]
        public void HarmonyPatches_ApplyOptionsAndSetCityName()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Overrides", "WECityConfigRefreshPatches.cs"));
            Assert.That(src, Does.Contain("MenuUISystem"));
            Assert.That(src, Does.Contain("ApplyOptions"));
            Assert.That(src, Does.Contain("BeforeApplyOptions"));
            Assert.That(src, Does.Contain("Priority.First"));
            Assert.That(src, Does.Contain("Priority.Last"));
            Assert.That(src, Does.Contain("ToolbarBottomUISystem"));
            Assert.That(src, Does.Contain("SetCityName"));
            Assert.That(src, Does.Contain("bool __runOriginal"));
            Assert.That(src, Does.Contain("leftHandTraffic"));
            Assert.That(src, Does.Contain("naturalDisasters"));
            Assert.That(src, Does.Contain("unlockMapTiles"));
            Assert.That(src, Does.Contain("unlockAll"));
            Assert.That(src, Does.Contain("unlimitedMoney"));
            // Theme is not written by ApplyOptions — must not be blanket-enqueued there.
            Assert.That(src, Does.Not.Contain("CityTheme"));
            Assert.That(src, Does.Not.Contain("GetUpdateInterval"));
            Assert.That(src, Does.Not.Contain("256"));
        }

        [Test]
        public void CityLiveStatIds_AreGlobalScoped()
        {
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.CityPopulation));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.CityMoney));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.CityXP));
        }
    }
}
