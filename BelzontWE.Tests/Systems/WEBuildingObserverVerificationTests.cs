using NUnit.Framework;
using System.IO;

namespace BelzontWE.Tests.Systems
{
    /// <summary>
    /// FNMAP-obs-0x12: BuildingAddress G (road + agg fan-out); BuildingMainRenter E (RentersUpdated).
    /// </summary>
    [TestFixture]
    public class WEBuildingObserverVerificationTests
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
        public void BuildingAddressObserver_RoadConnectionAndAggregateFanOut_Global()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WEBuildingAddressObserverSystem.cs"));
            Assert.That(src, Does.Match(@"GetUpdateInterval[\s\S]*?=>\s*1"));
            Assert.That(src, Does.Contain("RoadConnectionUpdated"));
            Assert.That(src, Does.Contain("ConnectedBuilding"));
            Assert.That(src, Does.Contain("AggregateElement"));
            Assert.That(src, Does.Contain("BuildingAddress"));
            Assert.That(src, Does.Contain("RequireAnyForUpdate(m_roadConnectionEvents, m_aggEdgesTouched, m_aggregatesTouched)"));
            Assert.That(src, Does.Contain("EnqueueExact((uint)WEBuiltinUpdateGroups.BuildingAddress)"));
        }

        [Test]
        public void BuildingMainRenterObserver_RentersUpdated_EntityExact()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WEBuildingMainRenterObserverSystem.cs"));
            Assert.That(src, Does.Match(@"GetUpdateInterval[\s\S]*?=>\s*1"));
            Assert.That(src, Does.Contain("RentersUpdated"));
            Assert.That(src, Does.Contain("RequireForUpdate(m_rentersUpdated)"));
            Assert.That(src, Does.Contain("m_Property"));
            Assert.That(src, Does.Contain("BuildingMainRenter"));
            Assert.That(src, Does.Contain("EnqueueExact(property"));
        }

        [Test]
        public void BuildingGroups_ScopeMatrix()
        {
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.BuildingAddress));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsEntityScoped((uint)WEBuiltinUpdateGroups.BuildingMainRenter));
        }

        [Test]
        public void Mod_RegistersBuildingObservers()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "WriteEverywhereCS2Mod.cs"));
            Assert.That(src, Does.Contain(
                "UpdateAfter<WEBuildingAddressObserverSystem, RoadConnectionSystem>(SystemUpdatePhase.Modification4B)"));
            Assert.That(src, Does.Contain(
                "UpdateAt<WEBuildingMainRenterObserverSystem>(SystemUpdatePhase.PreCulling)"));
        }
    }
}
