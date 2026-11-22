using NUnit.Framework;
using System.IO;

namespace BelzontWE.Tests.Systems
{
    /// <summary>
    /// FNMAP-obs-0x15: EntityDisplayName Harmony; MeshColorChannels after MeshColorSystem.
    /// </summary>
    [TestFixture]
    public class WENamedMeshObserverVerificationTests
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
        public void EntityDisplayName_HarmonySetCustomName_GlobalRefresh()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Overrides", "WEEntityDisplayNameRefreshPatches.cs"));
            Assert.That(src, Does.Contain("SetCustomName"));
            Assert.That(src, Does.Contain("bool __runOriginal"));
            Assert.That(src, Does.Contain("Priority.Last"));
            Assert.That(src, Does.Contain("EntityDisplayName"));
            // Global enqueue — street plates TargetEntity is the prop, named entity is the aggregate.
            Assert.That(src, Does.Contain("EnqueueExact((uint)WEBuiltinUpdateGroups.EntityDisplayName)"));
            Assert.That(src, Does.Not.Contain("EnqueueExact(subject"));
            Assert.That(src, Does.Not.Contain("Controller"));
        }

        [Test]
        public void MeshColorChannelsObserver_AfterMeshColorSystem_FanOut()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WEMeshColorChannelsObserverSystem.cs"));
            Assert.That(src, Does.Match(@"GetUpdateInterval[\s\S]*?=>\s*1"));
            Assert.That(src, Does.Contain("RequireAnyForUpdate(m_directMeshColor, m_rentersUpdated, m_colorUpdated)"));
            Assert.That(src, Does.Contain("BatchesUpdated"));
            Assert.That(src, Does.Contain("RentersUpdated"));
            Assert.That(src, Does.Contain("ColorUpdated"));
            Assert.That(src, Does.Contain("MeshColorChannels"));
            Assert.That(src, Does.Not.Contain("GameLocale"));
        }

        [Test]
        public void NamedMeshGroups_AreEntityScoped_LocaleIsGlobal()
        {
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsEntityScoped((uint)WEBuiltinUpdateGroups.EntityDisplayName));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsEntityScoped((uint)WEBuiltinUpdateGroups.MeshColorChannels));
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.GameLocale));
        }

        [Test]
        public void GetEntityName_ListsDisplayNameAndGameLocale()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "BuiltinFn", "WEUtitlitiesFn.cs"));
            Assert.That(src, Does.Contain("EntityDisplayName"));
            Assert.That(src, Does.Contain("GameLocale"));
            Assert.That(src, Does.Contain("MeshColorChannels"));
        }

        [Test]
        public void Mod_RegistersMeshColorObserver_PreCullingAfterMeshColorSystem()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "WriteEverywhereCS2Mod.cs"));
            Assert.That(src, Does.Contain(
                "UpdateAfter<WEMeshColorChannelsObserverSystem, MeshColorSystem>(SystemUpdatePhase.PreCulling)"));
        }
    }
}
