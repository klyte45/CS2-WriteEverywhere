using NUnit.Framework;
using System.IO;
using System.Text.RegularExpressions;

namespace BelzontWE.Tests.Systems
{
    /// <summary>
    /// FNMAP-obs-0x10: RouteNumber/Waypoints/Color global; RouteDestination vehicle-entity + topology global.
    /// </summary>
    [TestFixture]
    public class WERouteObserverVerificationTests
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
        public void RouteNumberObserver_GlobalEnqueue_Only()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WERouteNumberObserverSystem.cs"));
            Assert.That(src, Does.Match(@"GetUpdateInterval[\s\S]*?=>\s*1"));
            Assert.That(src, Does.Contain("Created"));
            Assert.That(src, Does.Contain("RequireForUpdate(m_createdRoutes)"));
            Assert.That(src, Does.Contain("EnqueueExact((uint)WEBuiltinUpdateGroups.RouteNumber)"));
            // Assigned line is CurrentRoute on the vehicle (0x11), not route Created.
            Assert.That(src, Does.Not.Contain("VehicleAssignedLine"));
        }

        [Test]
        public void RouteColorObserver_GlobalEnqueue_OnColorUpdated()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WERouteColorObserverSystem.cs"));
            Assert.That(src, Does.Match(@"GetUpdateInterval[\s\S]*?=>\s*1"));
            Assert.That(src, Does.Contain("ColorUpdated"));
            Assert.That(src, Does.Contain("RequireForUpdate(m_colorUpdated)"));
            Assert.That(src, Does.Contain("EnqueueExact((uint)WEBuiltinUpdateGroups.RouteColor)"));
            Assert.That(Regex.Matches(src, @"EnqueueExact\s*\(").Count, Is.EqualTo(1));
        }

        [Test]
        public void RouteTopologyObserver_GlobalWaypointsAndDestination()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WERouteTopologyObserverSystem.cs"));
            Assert.That(src, Does.Match(@"GetUpdateInterval[\s\S]*?=>\s*1"));
            Assert.That(src, Does.Contain("RouteWaypoints"));
            Assert.That(src, Does.Contain("RouteDestination"));
            Assert.That(src, Does.Contain("RequireAnyForUpdate(m_routesTopologyChanged, m_waypointsUpdated)"));
            Assert.That(src, Does.Contain("EnqueueExact("));
            Assert.That(src, Does.Not.Contain("EnqueueExact(route"));
            Assert.That(src, Does.Not.Contain("NativeHashSet"));
        }

        [Test]
        public void RouteDestination_EnqueuedFromVehicleTargetObserver_WithPreviousFilter()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WEVehicleTargetObserverSystem.cs"));
            Assert.That(src, Does.Match(@"GetUpdateInterval[\s\S]*?=>\s*kTargetPollBand"));
            Assert.That(src, Does.Contain("WEFilterTargetChangedJob"));
            Assert.That(src, Does.Contain("RequireForUpdate(m_vehicleWithTarget)"));
            Assert.That(src, Does.Contain("VehicleTarget"));
            Assert.That(src, Does.Contain("RouteDestination"));
            Assert.That(File.Exists(Path.Combine(BelzontWERoot, "Systems", "WERouteDestinationVehicleObserverSystem.cs")), Is.False);
        }

        [Test]
        public void Mod_RegistersRouteObservers_CorrectPhases()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "WriteEverywhereCS2Mod.cs"));
            Assert.That(src, Does.Contain(
                "UpdateAfter<WERouteNumberObserverSystem, Game.Routes.InitializeSystem>(SystemUpdatePhase.Modification4)"));
            Assert.That(src, Does.Contain(
                "UpdateAfter<WERouteTopologyObserverSystem, WaypointConnectionSystem>(SystemUpdatePhase.Modification5)"));
            Assert.That(src, Does.Contain(
                "UpdateAt<WERouteColorObserverSystem>(SystemUpdatePhase.PreCulling)"));
            Assert.That(src, Does.Contain(
                "UpdateAt<WEVehicleTargetObserverSystem>(SystemUpdatePhase.GameSimulation)"));
        }

        [Test]
        public void RouteScope_NumberWaypointsColorGlobal_DestinationEntity()
        {
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.RouteNumber));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.RouteWaypoints));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.RouteColor));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsEntityScoped((uint)WEBuiltinUpdateGroups.RouteDestination));
            Assert.IsFalse(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.RouteDestination));
        }

        [Test]
        public void Unfreeze_EntityScoped_MatchesFormulaeGeometryHost_NotDomainBuffer()
        {
            var unfreezeSrc = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WEUpdateGroupSystem.cs"));
            Assert.That(unfreezeSrc, Does.Contain("WEFormulaeGeometryResolve"));
            Assert.That(unfreezeSrc, Does.Contain("WEUpdateGroupUnfreezeGrouping"));
            Assert.That(unfreezeSrc, Does.Contain("SubjectMatches"));
            Assert.That(unfreezeSrc, Does.Contain("m_affiliationLookups"));
            Assert.That(unfreezeSrc, Does.Contain("PrefabRef"));
            Assert.That(unfreezeSrc, Does.Not.Contain("formulaeGeometry == cond.Subject"));
            Assert.That(unfreezeSrc, Does.Not.Contain("PreferController"));
            Assert.That(unfreezeSrc, Does.Not.Contain("BufferLookup"));
            Assert.That(unfreezeSrc, Does.Not.Contain("RebuildAtFreeze"));

            var binderSrc = File.ReadAllText(Path.Combine(BelzontWERoot, "Components", "WETextData", "WEUpdateGroupDomainBinder.cs"));
            Assert.That(binderSrc, Does.Contain("== 0x03u"));
            Assert.That(binderSrc, Does.Not.Contain("ResolveDomain"));
            Assert.That(File.Exists(Path.Combine(BelzontWERoot, "Components", "WETextData", "WEUpdateGroupDomain.cs")), Is.False);

            var groupingSrc = File.ReadAllText(Path.Combine(BelzontWERoot, "Components", "WETextData", "WEUpdateGroupUnfreezeGrouping.cs"));
            Assert.That(groupingSrc, Does.Contain("Subjects.Count > 64"));
            Assert.That(groupingSrc, Does.Contain("AnyGlobalSubject"));
            Assert.That(groupingSrc, Does.Contain("Subjects.Count <= 64"));
        }
    }
}
