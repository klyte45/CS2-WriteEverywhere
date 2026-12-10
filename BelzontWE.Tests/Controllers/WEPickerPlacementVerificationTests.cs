using NUnit.Framework;
using System.IO;

namespace BelzontWE.Tests.Controllers
{
    [TestFixture]
    public class WEPickerPlacementVerificationTests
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
        public void PickerDelete_UsesRecursiveLayoutMarkDeleted()
        {
            var picker = File.ReadAllText(Path.Combine(BelzontWERoot, "Controllers", "WEWorldPickerController.cs"));
            Assert.That(picker, Does.Contain("MarkLayoutSubtreeDeleted"));

            var layout = File.ReadAllText(Path.Combine(BelzontWERoot, "Utils", "WELayoutUtility.cs"));
            Assert.That(layout, Does.Contain("MarkLayoutSubtreeDeleted"));
            Assert.That(layout, Does.Contain("IsEntityAlive"));
        }

        [Test]
        public void PostRenderer_InvalidTarget_ContinuesChunk()
        {
            var post = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WEPostRendererSystem.cs"));
            Assert.That(post, Does.Match(@"Target doesntExists[\s\S]*?continue;"));
        }

        [Test]
        public void PostRenderer_InvalidPlaceholderTarget_ReturnsFalseNotDestroyEntity()
        {
            var post = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WEPostRendererSystem.cs"));
            Assert.That(post, Does.Contain("UpdatePlaceholder"));
            Assert.That(post, Does.Match(@"UpdatePlaceholder[\s\S]*?return false;"));
            Assert.That(post, Does.Not.Match(@"UpdatePlaceholder[\s\S]*?cmd\.DestroyEntity\(unfilteredChunkIndex, e\)"));
        }

        [Test]
        public void PreCull_CheckForUpdates_AddsDirtyWhenMissing()
        {
            var pre = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WEPreCullingSystem.cs"));
            Assert.That(pre, Does.Match(@"CheckForUpdates[\s\S]*?m_weDirtyFormulae\.HasComponent\(nextEntity\)[\s\S]*?AddComponent"));
        }

        [Test]
        public void TemplateUpdate_EndFrameEcb_GuardsWaitingRenderingAdd()
        {
            var tpl = File.ReadAllText(Path.Combine(BelzontWERoot, "Templates", "WETemplateUpdateSystem.cs"));
            Assert.That(tpl, Does.Match(@"needsWaitingRendering[\s\S]*?!em\.HasComponent<WEWaitingRendering>"));
        }

        [Test]
        public void TemplateUpdate_DirtyInstancing_SetBufferOnlyWhenUpdaterBufferExists()
        {
            var tpl = File.ReadAllText(Path.Combine(BelzontWERoot, "Templates", "WETemplateUpdateSystem.cs"));
            Assert.That(tpl, Does.Match(@"m_dirtyInstancingWeQuery[\s\S]*?EntityManager\.HasBuffer<WETemplateUpdater>\(e\)[\s\S]*?SetBuffer<WETemplateUpdater>"));
        }

        [Test]
        public void FormulaeJob_StaleTarget_UsesImmediateMarkDeleted()
        {
            var tpl = File.ReadAllText(Path.Combine(BelzontWERoot, "Templates", "WETemplateUpdateSystem.cs"));
            Assert.That(tpl, Does.Contain("TryMarkDeletedImmediate"));
            Assert.That(tpl, Does.Match(@"IsEntityAlive\(main\.TargetEntity[\s\S]*?TryMarkDeletedImmediate"));
        }

        [Test]
        public void PostRenderer_StaleTarget_ImmediateDeleteAfterJob()
        {
            var post = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WEPostRendererSystem.cs"));
            Assert.That(post, Does.Contain("staleLayoutEntities"));
            Assert.That(post, Does.Match(@"TryMarkDeletedImmediate\(staleLayoutEntities"));
        }
    }
}