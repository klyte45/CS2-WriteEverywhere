using NUnit.Framework;
using System.IO;
using System.Text.RegularExpressions;

namespace BelzontWE.Tests.Systems
{
    /// <summary>FNMAP-obs-0x05: SimulationFrame band observer (interval 32, GameSimulation, pause early-out).</summary>
    [TestFixture]
    public class WESimulationFrameObserverVerificationTests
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
        public void Observer_Interval32_EnqueuesSimulationFrame_WithPauseGuard()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WESimulationFrameObserverSystem.cs"));
            Assert.That(src, Does.Contain("kFrameBand = 32"));
            Assert.That(src, Does.Match(@"GetUpdateInterval[\s\S]*?=>\s*kFrameBand"));
            Assert.That(src, Does.Contain("selectedSpeed == 0f"));
            Assert.That(src, Does.Contain("SimulationFrame"));
            Assert.That(src, Does.Not.Contain("NeverUpdating"));
            Assert.That(src, Does.Not.Contain("EditorSimulation"));
            // Forbid interval 1 as product cadence.
            Assert.That(src, Does.Not.Match(@"GetUpdateInterval[\s\S]*?=>\s*1\b"));
            Assert.That(Regex.Matches(src, @"EnqueueExact\s*\(").Count, Is.EqualTo(1));
        }

        [Test]
        public void Mod_RegistersObserver_GameSimulationOnly()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "WriteEverywhereCS2Mod.cs"));
            Assert.That(src, Does.Contain(
                "UpdateAt<WESimulationFrameObserverSystem>(SystemUpdatePhase.GameSimulation)"));
            Assert.That(src, Does.Not.Match(
                @"WESimulationFrameObserverSystem[\s\S]{0,80}EditorSimulation"));
        }

        [Test]
        public void SimulationFrameId_IsGlobalScoped()
        {
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.SimulationFrame));
            Assert.AreEqual(0x00000501u, (uint)WEBuiltinUpdateGroups.SimulationFrame);
        }

        [Test]
        public void FrameBandConstant_IsPowerOfTwo_NotOne()
        {
            Assert.AreEqual(32, WESimulationFrameObserverSystem.kFrameBand);
            Assert.That(WESimulationFrameObserverSystem.kFrameBand, Is.GreaterThan(1));
            Assert.That((WESimulationFrameObserverSystem.kFrameBand & (WESimulationFrameObserverSystem.kFrameBand - 1)) == 0);
        }
    }
}
