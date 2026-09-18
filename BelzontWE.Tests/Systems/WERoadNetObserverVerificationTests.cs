using NUnit.Framework;
using System.IO;

namespace BelzontWE.Tests.Systems
{
    /// <summary>
    /// FNMAP-obs-0x14: RoadNodeExtraData inline; RoadAggregation / AttachedParentNet EntityQuery observers.
    /// </summary>
    [TestFixture]
    public class WERoadNetObserverVerificationTests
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
        public void RoadNodeExtraData_EnqueueOnRebuildAndErase()
        {
            var rebuild = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WENodeExtraDataUpdater.cs"));
            Assert.That(rebuild, Does.Contain("RoadNodeExtraData"));
            Assert.That(rebuild, Does.Contain("EnqueueExact(rebuiltNodes[i]"));

            var erase = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WENodeExtraDataUpdater2B.cs"));
            Assert.That(erase, Does.Contain("RoadNodeExtraData"));
            Assert.That(erase, Does.Contain("m_erasedNodes"));
            Assert.That(erase, Does.Contain("edge.m_Start"));
        }

        [Test]
        public void RoadAggregationObserver_AfterAggregate_ExpandMemberEdges()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WERoadAggregationObserverSystem.cs"));
            Assert.That(src, Does.Match(@"GetUpdateInterval[\s\S]*?=>\s*1"));
            Assert.That(src, Does.Contain("RequireAnyForUpdate(m_aggregatedEdgesTouched, m_aggregatesTouched)"));
            Assert.That(src, Does.Contain("AggregateElement"));
            Assert.That(src, Does.Contain("RoadAggregation"));
        }

        [Test]
        public void AttachedParentNetObserver_CompositionAndCurve()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WEAttachedParentNetObserverSystem.cs"));
            Assert.That(src, Does.Match(@"GetUpdateInterval[\s\S]*?=>\s*1"));
            Assert.That(src, Does.Contain("RequireAnyForUpdate(m_compositionUpdated, m_curveUpdated)"));
            Assert.That(src, Does.Contain("Composition"));
            Assert.That(src, Does.Contain("Curve"));
            Assert.That(src, Does.Contain("AttachedParentNet"));
            Assert.That(src, Does.Not.Contain("CityLeftHandTraffic"));
        }

        [Test]
        public void RoadGroups_AreEntityScoped()
        {
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsEntityScoped((uint)WEBuiltinUpdateGroups.RoadNodeExtraData));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsEntityScoped((uint)WEBuiltinUpdateGroups.RoadAggregation));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsEntityScoped((uint)WEBuiltinUpdateGroups.AttachedParentNet));
        }

        [Test]
        public void Mod_RegistersRoadObservers()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "WriteEverywhereCS2Mod.cs"));
            Assert.That(src, Does.Contain(
                "UpdateAfter<WERoadAggregationObserverSystem, AggregateSystem>(SystemUpdatePhase.Modification2B)"));
            Assert.That(src, Does.Contain(
                "UpdateAfter<WEAttachedParentNetObserverSystem, CompositionSelectSystem>(SystemUpdatePhase.Modification3)"));
            Assert.That(src, Does.Contain(
                "UpdateAfter<WEAttachedParentNetObserverSystem, Game.Net.GeometrySystem>(SystemUpdatePhase.Modification4)"));
        }
    }
}
