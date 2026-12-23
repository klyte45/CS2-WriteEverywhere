using NUnit.Framework;
using System.Reflection;
using Unity.Entities;

namespace BelzontWE.Tests.Systems
{
    [TestFixture]
    public class WEUpdateGroupRegistryTests
    {
        private Assembly WeAssembly => typeof(WEUpdateGroupRegistry).Assembly;

        [SetUp]
        public void SetUp()
        {
            WEUpdateGroupRegistry.ResetForTests();
            WEUpdateGroupRegistry.EnsureSeeded();
        }

        [Test]
        public void RegisterNamespace_WeOwnsZero_Idempotent()
        {
            Assert.IsTrue(WEUpdateGroupRegistry.RegisterNamespace(WeAssembly, 0x0000));
            Assert.IsTrue(WEUpdateGroupRegistry.RegisterNamespace(WeAssembly, 0x0000));
        }

        [Test]
        public void RegisterNamespace_ForbiddenRange_Rejects()
        {
            Assert.IsFalse(WEUpdateGroupRegistry.RegisterNamespace(WeAssembly, 0xF452));
            Assert.IsFalse(WEUpdateGroupRegistry.RegisterNamespace(WeAssembly, 0xF45F));
            Assert.IsFalse(WEUpdateGroupRegistry.RegisterNamespace(WeAssembly, WEUpdateGroupRegistry.NamespaceWeModulesForbiddenStart));
            Assert.IsFalse(WEUpdateGroupRegistry.RegisterNamespace(WeAssembly, WEUpdateGroupRegistry.NamespaceWeModulesForbiddenEnd));
        }

        [Test]
        public void RegisterNamespace_WeModulesRestricted_RejectsWrongAssembly()
        {
            var foreign = typeof(object).Assembly;
            Assert.IsFalse(WEUpdateGroupRegistry.RegisterNamespace(foreign, WEUpdateGroupRegistry.NamespacePtVehiclesModule));
            Assert.IsFalse(WEUpdateGroupRegistry.RegisterNamespace(foreign, WEUpdateGroupRegistry.NamespaceVanillaThemeOverride));
            Assert.IsFalse(WEUpdateGroupRegistry.RegisterNamespace(foreign, WEUpdateGroupRegistry.NamespaceAddressesRoadMarkerBrPack));
            Assert.IsFalse(WEUpdateGroupRegistry.RegisterNamespace(foreign, WEUpdateGroupRegistry.NamespaceTransportFormulaModule));
            Assert.IsFalse(WEUpdateGroupRegistry.RegisterNamespace(WeAssembly, WEUpdateGroupRegistry.NamespacePtVehiclesModule));
            Assert.IsFalse(WEUpdateGroupRegistry.RegisterNamespace(WeAssembly, WEUpdateGroupRegistry.NamespaceVanillaThemeOverride));
            Assert.IsFalse(WEUpdateGroupRegistry.RegisterNamespace(WeAssembly, WEUpdateGroupRegistry.NamespaceAddressesRoadMarkerBrPack));
            Assert.IsFalse(WEUpdateGroupRegistry.RegisterNamespace(WeAssembly, WEUpdateGroupRegistry.NamespaceTransportFormulaModule));
        }

        [Test]
        public void RegisterGroup_RequiresOwnedNamespace()
        {
            Assert.IsTrue(WEUpdateGroupRegistry.RegisterNamespace(WeAssembly, 0x0000));
            Assert.IsFalse(WEUpdateGroupRegistry.RegisterGroup(WeAssembly, 0x12340001, "missing.ns"));
            Assert.IsTrue(WEUpdateGroupRegistry.RegisterGroup(WeAssembly, 0x00000042, "we.test.group"));
            Assert.IsTrue(WEUpdateGroupRegistry.TryGetLocaleKey(0x00000042, out var key));
            Assert.AreEqual("we.test.group", key);
        }

        [Test]
        public void RegisterBuiltins_UnderWeNamespace()
        {
            Assert.IsTrue(WEUpdateGroupRegistry.RegisterNamespace(WeAssembly, 0x0000));
            WEBuiltinUpdateGroupsUtil.RegisterBuiltins(WeAssembly);
            Assert.IsTrue(WEUpdateGroupRegistry.TryGetLocaleKey((uint)WEBuiltinUpdateGroups.NeverUpdating, out var never));
            Assert.AreEqual(WEBuiltinUpdateGroupsUtil.ToLocaleKey(WEBuiltinUpdateGroups.NeverUpdating), never);
            Assert.IsTrue(WEUpdateGroupRegistry.TryGetLocaleKey((uint)WEBuiltinUpdateGroups.DayNightEffect, out var tod));
            Assert.AreEqual("0x00000601", tod);

            foreach (WEBuiltinUpdateGroups group in System.Enum.GetValues(typeof(WEBuiltinUpdateGroups)))
            {
                var id = (uint)group;
                Assert.IsTrue(WEUpdateGroupRegistry.TryGetLocaleKey(id, out var key), $"missing locale for {group}");
                Assert.AreEqual(WEBuiltinUpdateGroupsUtil.ToLocaleKey(id), key);
            }

            Assert.AreEqual(0xFFFFFF00u, WEBuiltinUpdateGroupsUtil.FamilyMask);
        }

        [Test]
        public void MaskCondition_ExactAndMask()
        {
            var exact = WEUpdateGroupMaskCondition.Exact(0xA1B20005);
            Assert.IsTrue(exact.Matches(0xA1B20005));
            Assert.IsFalse(exact.Matches(0xA1B20006));
            Assert.AreEqual(Entity.Null, exact.Subject);

            var mask = new WEUpdateGroupMaskCondition { Base = 0xA1B20000, Flags = 0xFFFF0000 };
            Assert.IsTrue(mask.Matches(0xA1B20005));
            Assert.IsFalse(mask.Matches(0x00B20005));
        }

        [Test]
        public void MaskCondition_UnsafeMask_RejectsZeroFlagNeverUpdatingAndSystemBand()
        {
            Assert.IsTrue(WEUpdateGroupMaskCondition.IsUnsafeMask(0, 0));
            Assert.IsTrue(WEUpdateGroupMaskCondition.IsUnsafeMask(0xA1B20000, 0));
            Assert.IsTrue(WEUpdateGroupMaskCondition.IsUnsafeMask(0, WEBuiltinUpdateGroupsUtil.FamilyMask));
            Assert.IsTrue(WEUpdateGroupMaskCondition.MatchesNeverUpdating(0, WEBuiltinUpdateGroupsUtil.FamilyMask));

            // Calendar / Simulation family bases sit in 0x00000XXX — blocked for modules / ByMask.
            Assert.IsTrue(WEUpdateGroupMaskCondition.IsWeSystemProtectedGroup(0x00000100));
            Assert.IsTrue(WEUpdateGroupMaskCondition.IsUnsafeMask(0x00000100, WEBuiltinUpdateGroupsUtil.FamilyMask));
            Assert.IsTrue(WEUpdateGroupMaskCondition.MaskAffectsWeSystemProtectedGroups(0x00000100, WEBuiltinUpdateGroupsUtil.FamilyMask));
            Assert.IsTrue(WEUpdateGroupMaskCondition.IsWeSystemProtectedGroup((uint)WEBuiltinUpdateGroups.SimulationFrame));
            Assert.IsTrue(WEUpdateGroupMaskCondition.IsWeSystemProtectedGroup(0x00000FFF));

            // Route+ feature bases are allowed.
            Assert.IsFalse(WEUpdateGroupMaskCondition.IsWeSystemProtectedGroup((uint)WEBuiltinUpdateGroups.RouteNumber));
            Assert.IsFalse(WEUpdateGroupMaskCondition.IsUnsafeMask(0x00001000, WEBuiltinUpdateGroupsUtil.FamilyMask));
            Assert.IsFalse(WEUpdateGroupMaskCondition.MaskAffectsWeSystemProtectedGroups(0x00001000, WEBuiltinUpdateGroupsUtil.FamilyMask));
            Assert.IsFalse(WEUpdateGroupMaskCondition.IsUnsafeMask(0xA1B20000, 0xFFFF0000));
        }

        [Test]
        public void MaskCondition_ExactWithSubject_PreservesEntity()
        {
            var subject = new Entity { Index = 42, Version = 7 };
            var exact = WEUpdateGroupMaskCondition.Exact(subject, 0x00001001);
            Assert.AreEqual(subject, exact.Subject);
            Assert.IsTrue(exact.Matches(0x00001001));
            Assert.IsFalse(exact.Equals(WEUpdateGroupMaskCondition.Exact(0x00001001)));
        }

        [Test]
        public void DomainBinder_FeatureBands()
        {
            Assert.IsFalse(WEUpdateGroupDomainBinder.IsEntityScoped((uint)WEBuiltinUpdateGroups.DayNightEffect));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.SimulationFrame));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.RouteNumber));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsEntityScoped((uint)WEBuiltinUpdateGroups.RouteDestination));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.BuildingAddress));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsEntityScoped((uint)WEBuiltinUpdateGroups.BuildingMainRenter));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.CompanyTradeCost));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.VehicleIdentity));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsEntityScoped((uint)WEBuiltinUpdateGroups.VehicleTarget));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsEntityScoped((uint)WEBuiltinUpdateGroups.MeshColorChannels));
        }

        [Test]
        public void RegisterNamespace_NonWeAssembly_CannotClaimZero()
        {
            var foreign = typeof(object).Assembly;
            Assert.IsFalse(WEUpdateGroupRegistry.RegisterNamespace(foreign, WEUpdateGroupRegistry.NamespaceWe));
            Assert.IsTrue(WEUpdateGroupRegistry.RegisterNamespace(WeAssembly, WEUpdateGroupRegistry.NamespaceWe));
        }

        [Test]
        public void RegisterNamespace_FifthClaim_Rejected()
        {
            Assert.IsTrue(WEUpdateGroupRegistry.RegisterNamespace(WeAssembly, 0x0000));
            Assert.IsTrue(WEUpdateGroupRegistry.RegisterNamespace(WeAssembly, 0x0100));
            Assert.IsTrue(WEUpdateGroupRegistry.RegisterNamespace(WeAssembly, 0x0101));
            Assert.IsTrue(WEUpdateGroupRegistry.RegisterNamespace(WeAssembly, 0x0102));
            Assert.AreEqual(4, WEUpdateGroupRegistry.MaxNamespacesPerAssembly);
            Assert.IsFalse(WEUpdateGroupRegistry.RegisterNamespace(WeAssembly, 0x0103));
        }
    }
}
