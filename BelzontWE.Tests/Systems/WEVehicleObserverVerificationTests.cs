using NUnit.Framework;
using System.IO;

namespace BelzontWE.Tests.Systems
{
    /// <summary>
    /// FNMAP-obs-0x11: VehicleTarget / AssignedLine / Consist with WEPrevious* filters; Identity G.
    /// </summary>
    [TestFixture]
    public class WEVehicleObserverVerificationTests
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
        public void VehicleTargetObserver_FiltersWithWEPreviousTarget_EnqueuesTargetAndDestination()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WEVehicleTargetObserverSystem.cs"));
            Assert.That(src, Does.Match(@"GetUpdateInterval[\s\S]*?=>\s*kTargetPollBand"));
            Assert.That(src, Does.Contain("kTargetPollBand = 256"));
            Assert.That(src, Does.Contain("WEFilterTargetChangedJob"));
            Assert.That(src, Does.Contain("ScheduleParallel"));
            Assert.That(src, Does.Not.Contain("CompleteAllTrackedJobs"));
            Assert.That(src, Does.Contain("RequireForUpdate(m_vehicleWithTarget)"));
            Assert.That(src, Does.Not.Contain("ComponentType.ReadOnly<Updated>()"));
            Assert.That(src, Does.Contain("VehicleTarget"));
            Assert.That(src, Does.Contain("RouteDestination"));
            Assert.That(src, Does.Contain("EntityCommandBuffer"));
            Assert.That(src, Does.Contain("PlaybackCommandBuffer"));
            Assert.That(File.Exists(Path.Combine(BelzontWERoot, "Components", "WEPreviousTarget.cs")), Is.True);
        }

        [Test]
        public void VehicleAssignedLineObserver_PreviousCurrentRoute_AndAbandon()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WEVehicleAssignedLineObserverSystem.cs"));
            Assert.That(src, Does.Match(@"GetUpdateInterval[\s\S]*?=>\s*1"));
            Assert.That(src, Does.Contain("WEFilterCurrentRouteChangedJob"));
            Assert.That(src, Does.Contain("WEFilterCurrentRouteAbandonedJob"));
            Assert.That(src, Does.Not.Contain("CompleteAllTrackedJobs"));
            Assert.That(src, Does.Contain("RequireAnyForUpdate(m_currentRoutePresent, m_routeAbandoned)"));
            Assert.That(src, Does.Contain("WEPreviousCurrentRoute"));
            Assert.That(src, Does.Contain("VehicleAssignedLine"));
            Assert.That(File.Exists(Path.Combine(BelzontWERoot, "Components", "WEPreviousCurrentRoute.cs")), Is.True);
        }

        [Test]
        public void VehicleConsistObserver_LayoutHash_And_ControllerDeleted()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WEVehicleConsistObserverSystem.cs"));
            Assert.That(src, Does.Match(@"GetUpdateInterval[\s\S]*?=>\s*1"));
            Assert.That(src, Does.Contain("WEFilterLayoutHashChangedJob"));
            Assert.That(src, Does.Not.Contain("CompleteAllTrackedJobs"));
            Assert.That(src, Does.Contain("RequireAnyForUpdate(m_layoutTouched, m_controllerDeleted)"));
            Assert.That(src, Does.Contain("Deleted"));
            Assert.That(src, Does.Contain("VehicleConsist"));
            Assert.That(File.Exists(Path.Combine(BelzontWERoot, "Components", "WEPreviousLayoutHash.cs")), Is.True);
        }

        [Test]
        public void VehicleIdentity_IsGlobalScoped()
        {
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.VehicleIdentity));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsEntityScoped((uint)WEBuiltinUpdateGroups.VehicleTarget));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsEntityScoped((uint)WEBuiltinUpdateGroups.VehicleConsist));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsEntityScoped((uint)WEBuiltinUpdateGroups.VehicleAssignedLine));
        }

        [Test]
        public void Mod_RegistersVehicleObservers_GameSimulation()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "WriteEverywhereCS2Mod.cs"));
            Assert.That(src, Does.Contain(
                "UpdateAt<WEVehicleTargetObserverSystem>(SystemUpdatePhase.GameSimulation)"));
            Assert.That(src, Does.Contain(
                "UpdateAt<WEVehicleAssignedLineObserverSystem>(SystemUpdatePhase.GameSimulation)"));
            Assert.That(src, Does.Contain(
                "UpdateAt<WEVehicleConsistObserverSystem>(SystemUpdatePhase.GameSimulation)"));
            Assert.That(src, Does.Not.Contain("WERouteDestinationVehicleObserverSystem"));
        }

        [Test]
        public void ConsistSubjects_SkipsLeadInLayoutElement()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WEVehicleConsistSubjects.cs"));
            Assert.That(src, Does.Contain("car == lead"));
            Assert.That(src, Does.Contain("HashLayout"));
        }

        [Test]
        public void VehicleObserverJobs_DefinesBurstFilters()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WEVehicleObserverJobs.cs"));
            Assert.That(src, Does.Contain("WEFilterTargetChangedJob"));
            Assert.That(src, Does.Contain("WEFilterCurrentRouteChangedJob"));
            Assert.That(src, Does.Contain("WEFilterCurrentRouteAbandonedJob"));
            Assert.That(src, Does.Contain("WEFilterLayoutHashChangedJob"));
        }
    }
}