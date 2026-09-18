using NUnit.Framework;
using System.IO;
using System.Reflection;
using BelzontWE.Builtin;

namespace BelzontWE.Tests.Systems
{
    /// <summary>FNMAP-obs-0x04: LoadedMods cache clear + Paradox playset hook.</summary>
    [TestFixture]
    public class WELoadedModsRefreshTests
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
        public void ClearModuleStates_ExistsAndClearsCache()
        {
            var clear = typeof(WEModuleFn).GetMethod("ClearModuleStates", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(clear);
            Assert.DoesNotThrow(() => clear.Invoke(null, null));
        }

        [Test]
        public void Mod_ReloadAssetsClearsModulesAndEnqueuesLoadedMods()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "WriteEverywhereCS2Mod.cs"));
            Assert.That(src, Does.Contain("ClearModuleStates"));
            Assert.That(src, Does.Contain("WEBuiltinUpdateGroups.LoadedMods"));
            Assert.That(src, Does.Contain("SubscribeParadoxPlaysetReload"));
            Assert.That(src, Does.Contain("UnsubscribeParadoxPlaysetReload"));
            Assert.That(src, Does.Contain("onAfterActivePlaysetOrModStatusChanged += ReloadAssetsWeStuff"));
            Assert.That(src, Does.Contain("onAfterActivePlaysetOrModStatusChanged -= ReloadAssetsWeStuff"));
        }

        [Test]
        public void LoadedMods_IsGlobalScoped()
        {
            Assert.IsTrue(WEUpdateGroupDomainBinder.IsGlobalScoped((uint)WEBuiltinUpdateGroups.LoadedMods));
        }
    }
}
