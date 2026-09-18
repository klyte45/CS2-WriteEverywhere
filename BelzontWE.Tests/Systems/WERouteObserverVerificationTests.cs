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
            Assert.That(src, Does.Contain("IsEmptyIgnoreFilter"));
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
            Assert.That(src, Does.Contain("EnqueueExact("));
            Assert.That(src, Does.Not.Contain("EnqueueExact(route"));
            Assert.That(src, Does.Not.Contain("NativeHashSet"));
        }

        [Test]
        public void RouteDestinationVehicleObserver_EntityEnqueue_OnTargetUpdated()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WERouteDestinationVehicleObserverSystem.cs"));
            Assert.That(src, Does.Match(@"GetUpdateInterval[\s\S]*?=>\s*1"));
            Assert.That(src, Does.Contain("Target"));
            Assert.That(src, Does.Contain("Updated"));
            Assert.That(src, Does.Contain("CurrentRoute"));
            Assert.That(src, Does.Contain("Controller"));
            Assert.That(src, Does.Contain("LayoutElement"));
            Assert.That(src, Does.Contain("car == lead"));
            Assert.That(src, Does.Contain("EnqueueExact(subject"));
            Assert.That(src, Does.Contain("RouteDestination"));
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
                "UpdateAt<WERouteDestinationVehicleObserverSystem>(SystemUpdatePhase.GameSimulation)"));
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
        public void Thaw_EntityScoped_MatchesLayoutOwner_NotDomainBuffer()
        {
            var thawSrc = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WEUpdateGroupSystem.cs"));
            Assert.That(thawSrc, Does.Contain("TargetEntity"));
            Assert.That(thawSrc, Does.Contain("layoutOwner == cond.Subject"));
            Assert.That(thawSrc, Does.Not.Contain("PreferController"));
            Assert.That(thawSrc, Does.Not.Contain("BufferLookup"));
            Assert.That(thawSrc, Does.Not.Contain("RebuildAtFreeze"));

            var binderSrc = File.ReadAllText(Path.Combine(BelzontWERoot, "Components", "WETextData", "WEUpdateGroupDomainBinder.cs"));
            Assert.That(binderSrc, Does.Contain("== 0x03u"));
            Assert.That(binderSrc, Does.Not.Contain("ResolveDomain"));
            Assert.That(File.Exists(Path.Combine(BelzontWERoot, "Components", "WETextData", "WEUpdateGroupDomain.cs")), Is.False);
        }
    }
}
