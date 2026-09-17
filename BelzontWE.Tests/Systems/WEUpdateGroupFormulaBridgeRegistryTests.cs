using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Reflection;
using Unity.Entities;
using BelzontWE.Builtin;

namespace BelzontWE.Tests.Systems
{
    [TestFixture]
    public class WEUpdateGroupFormulaBridgeRegistryTests
    {
        [SetUp]
        public void SetUp()
        {
            WEUpdateGroupFormulaBridgeRegistry.ResetForTests();
        }

        [TearDown]
        public void TearDown()
        {
            WEUpdateGroupFormulaBridgeRegistry.ResetForTests();
        }

        public static class BridgeFormulaHost
        {
            public static string OneArg(Entity e) => "";
            public static string TwoArg(Entity e, Dictionary<string, string> vars) => "";
            public static void VoidReturn(Entity e) { }
            public static string BadSecondParam(Entity e, int x) => "";
        }

        public class BridgeFormulaInstanceHost
        {
            public string InstanceMethod(Entity e) => "";
        }

        [Test]
        public void IsRegisterable_AcceptsValidSignatures()
        {
            Assert.IsTrue(WEFormulaeHelper.IsRegisterableFormulaMethod(
                typeof(BridgeFormulaHost).GetMethod(nameof(BridgeFormulaHost.OneArg))));
            Assert.IsTrue(WEFormulaeHelper.IsRegisterableFormulaMethod(
                typeof(BridgeFormulaHost).GetMethod(nameof(BridgeFormulaHost.TwoArg))));
        }

        [Test]
        public void IsRegisterable_RejectsInvalidSignatures()
        {
            Assert.IsFalse(WEFormulaeHelper.IsRegisterableFormulaMethod(null));
            Assert.IsFalse(WEFormulaeHelper.IsRegisterableFormulaMethod(
                typeof(BridgeFormulaHost).GetMethod(nameof(BridgeFormulaHost.VoidReturn))));
            Assert.IsFalse(WEFormulaeHelper.IsRegisterableFormulaMethod(
                typeof(BridgeFormulaInstanceHost).GetMethod(nameof(BridgeFormulaInstanceHost.InstanceMethod))));
            Assert.IsFalse(WEFormulaeHelper.IsRegisterableFormulaMethod(
                typeof(BridgeFormulaHost).GetMethod(nameof(BridgeFormulaHost.BadSecondParam))));
        }

        [Test]
        public void RegisterMethod_RequiresPriorClassRegistration()
        {
            var mi = typeof(BridgeFormulaHost).GetMethod(nameof(BridgeFormulaHost.OneArg));
            Assert.IsFalse(WEUpdateGroupFormulaBridgeRegistry.RegisterFormulaRequiredUpdateGroups(mi, new uint[] { 0x11 }));
            Assert.IsTrue(WEUpdateGroupFormulaBridgeRegistry.RegisterUtilityClass(typeof(BridgeFormulaHost), "bridge.test"));
            Assert.IsTrue(WEUpdateGroupFormulaBridgeRegistry.RegisterFormulaRequiredUpdateGroups(mi, new uint[] { 0x11, 0x22 }));
            Assert.IsTrue(WEUpdateGroupFormulaBridgeRegistry.TryGetRequiredGroups(mi, out var groups));
            Assert.AreEqual(new uint[] { 0x11, 0x22 }, groups);
        }

        [Test]
        public void RegisterMethod_OverwriteReplacesGroups()
        {
            var mi = typeof(BridgeFormulaHost).GetMethod(nameof(BridgeFormulaHost.OneArg));
            Assert.IsTrue(WEUpdateGroupFormulaBridgeRegistry.RegisterUtilityClass(typeof(BridgeFormulaHost), "bridge.test"));
            Assert.IsTrue(WEUpdateGroupFormulaBridgeRegistry.RegisterFormulaRequiredUpdateGroups(mi, new uint[] { 0x1 }));
            Assert.IsTrue(WEUpdateGroupFormulaBridgeRegistry.RegisterFormulaRequiredUpdateGroups(mi, new uint[] { 0x2, 0x3 }));
            Assert.IsTrue(WEUpdateGroupFormulaBridgeRegistry.TryGetRequiredGroups(mi, out var groups));
            Assert.AreEqual(new uint[] { 0x2, 0x3 }, groups);
        }

        [Test]
        public void RegisterMethod_RejectsInvalidMethodInfo()
        {
            Assert.IsTrue(WEUpdateGroupFormulaBridgeRegistry.RegisterUtilityClass(typeof(BridgeFormulaHost), "bridge.test"));
            Assert.IsFalse(WEUpdateGroupFormulaBridgeRegistry.RegisterFormulaRequiredUpdateGroups(
                typeof(BridgeFormulaHost).GetMethod(nameof(BridgeFormulaHost.VoidReturn)), new uint[] { 1 }));
            Assert.IsFalse(WEUpdateGroupFormulaBridgeRegistry.RegisterFormulaRequiredUpdateGroups(
                typeof(BridgeFormulaInstanceHost).GetMethod(nameof(BridgeFormulaInstanceHost.InstanceMethod)), new uint[] { 1 }));
        }

        [Test]
        public void TryResolveRequiredGroups_PrefersAttributeOverBridge()
        {
            var mi = typeof(WEColorsFn).GetMethod(nameof(WEColorsFn.GetContrastColor));
            Assert.IsNotNull(mi);
            Assert.IsTrue(WEUpdateGroupFormulaBridgeRegistry.RegisterUtilityClass(typeof(WEColorsFn), "hijack"));
            Assert.IsTrue(WEUpdateGroupFormulaBridgeRegistry.RegisterFormulaRequiredUpdateGroups(mi, new uint[] { 0xDEAD }));
            Assert.IsTrue(WEUpdateGroupFormulaAnnotations.TryResolveRequiredGroups(mi, out var groups));
            Assert.AreEqual(new uint[] { (uint)WEBuiltinUpdateGroups.NeverUpdating }, groups);
        }

        [Test]
        public void TryResolveRequiredGroups_UsesBridgeWhenAttributeEmpty()
        {
            var mi = typeof(BridgeFormulaHost).GetMethod(nameof(BridgeFormulaHost.OneArg));
            Assert.IsTrue(WEUpdateGroupFormulaBridgeRegistry.RegisterUtilityClass(typeof(BridgeFormulaHost), "bridge.test"));
            Assert.IsTrue(WEUpdateGroupFormulaBridgeRegistry.RegisterFormulaRequiredUpdateGroups(mi, new uint[] { 0x42 }));
            Assert.IsTrue(WEUpdateGroupFormulaAnnotations.TryResolveRequiredGroups(mi, out var groups));
            Assert.AreEqual(new uint[] { 0x42 }, groups);
        }

        [Test]
        public void UnregisterClass_ClearsMethodEntries()
        {
            var mi = typeof(BridgeFormulaHost).GetMethod(nameof(BridgeFormulaHost.OneArg));
            Assert.IsTrue(WEUpdateGroupFormulaBridgeRegistry.RegisterUtilityClass(typeof(BridgeFormulaHost), "bridge.test"));
            Assert.IsTrue(WEUpdateGroupFormulaBridgeRegistry.RegisterFormulaRequiredUpdateGroups(mi, new uint[] { 0x42 }));
            Assert.IsTrue(WEUpdateGroupFormulaBridgeRegistry.UnregisterUtilityClass(typeof(BridgeFormulaHost)));
            Assert.IsFalse(WEUpdateGroupFormulaBridgeRegistry.TryGetRequiredGroups(mi, out _));
            Assert.IsFalse(WEUpdateGroupFormulaBridgeRegistry.IsUtilityClassRegistered(typeof(BridgeFormulaHost)));
        }

        [Test]
        public void TryGetCategory_ReturnsRegisteredCategory()
        {
            Assert.IsTrue(WEUpdateGroupFormulaBridgeRegistry.RegisterUtilityClass(typeof(BridgeFormulaHost), "mod.category"));
            Assert.IsTrue(WEUpdateGroupFormulaBridgeRegistry.TryGetCategory(typeof(BridgeFormulaHost), out var cat));
            Assert.AreEqual("mod.category", cat);
        }

        [Test]
        public void BridgeApi_ExposesClassThenMethodRegistration()
        {
            // UpdateGroupBridge is Obsolete(error: true) for soft-dep callers — resolve by name only.
            var bridge = Type.GetType("BelzontWE.Bridge.UpdateGroupBridge, BelzontWE", throwOnError: true);
            Assert.IsNotNull(bridge.GetMethod("RegisterFormulaUtilityClass"));
            Assert.IsNotNull(bridge.GetMethod("RegisterFormulaRequiredUpdateGroups"));
            Assert.IsNotNull(bridge.GetMethod("UnregisterFormulaUtilityClass"));
        }
    }
}
