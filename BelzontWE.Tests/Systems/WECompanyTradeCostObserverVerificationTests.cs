using NUnit.Framework;
using System.IO;
using System.Text.RegularExpressions;

namespace BelzontWE.Tests.Systems
{
    /// <summary>FNMAP-obs-0x13: CompanyTradeCost global band observer (interval 1024, GameSimulation, pause early-out).</summary>
    [TestFixture]
    public class WECompanyTradeCostObserverVerificationTests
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
        public void Observer_Interval1024_EnqueuesCompanyTradeCost_WithPauseGuard()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WECompanyTradeCostObserverSystem.cs"));
            Assert.That(src, Does.Contain("kTradeCostBand = 1024"));
            Assert.That(src, Does.Match(@"GetUpdateInterval[\s\S]*?=>\s*kTradeCostBand"));
            Assert.That(src, Does.Contain("selectedSpeed == 0f"));
            Assert.That(src, Does.Contain("CompanyTradeCost"));
            Assert.That(src, Does.Not.Contain("SimulationFrame"));
            Assert.That(src, Does.Not.Contain("SetChangedVersionFilter"));
            Assert.That(src, Does.Not.Match(@"GetUpdateInterval[\s\S]*?=>\s*1\b"));
            Assert.That(Regex.Matches(src, @"EnqueueExact\s*\(").Count, Is.EqualTo(1));
        }

        [Test]
        public void Mod_RegistersObserver_GameSimulationOnly()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "WriteEverywhereCS2Mod.cs"));
            Assert.That(src, Does.Contain(
                "UpdateAt<WECompanyTradeCostObserverSystem>(SystemUpdatePhase.GameSimulation)"));
            Assert.That(src, Does.Not.Match(
                @"WECompanyTradeCostObserverSystem[\s\S]{0,80}EditorSimulation"));
        }

        [Test]
        public void CompanyTradeCostId_IsGlobalScoped()
        {
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.CompanyTradeCost));
            Assert.AreEqual(0x00001301u, (uint)WEBuiltinUpdateGroups.CompanyTradeCost);
        }

        [Test]
        public void TradeCostBandConstant_IsPowerOfTwo_NotOne()
        {
            Assert.AreEqual(1024, WECompanyTradeCostObserverSystem.kTradeCostBand);
            Assert.That(WECompanyTradeCostObserverSystem.kTradeCostBand, Is.GreaterThan(1));
            Assert.That((WECompanyTradeCostObserverSystem.kTradeCostBand & (WECompanyTradeCostObserverSystem.kTradeCostBand - 1)) == 0);
        }

        [Test]
        public void GetTradeCostFormulae_KeepCompanyTradeCostGroup()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "BuiltinFn", "WERenterFn.cs"));
            Assert.That(src, Does.Contain("RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.CompanyTradeCost]"));
            Assert.That(src, Does.Contain("GetTradeCost0"));
            Assert.That(src, Does.Not.Contain("SimulationFrame"));
        }
    }
}
