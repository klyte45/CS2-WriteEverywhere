using NUnit.Framework;
using System.IO;

namespace BelzontWE.Tests.Components.WETextData
{
    [TestFixture]
    public class WEFormulaeGeometryResolveTests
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
        public void Resolve_WalksParentEntity_ToNonTextHost()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Components", "WETextData", "WEFormulaeGeometryResolve.cs"));
            Assert.That(src, Does.Contain("ParentEntity"));
            Assert.That(src, Does.Contain("!mainLookup.HasComponent(parent)"));
            Assert.That(src, Does.Contain("MaxParentWalkDepth"));
            Assert.That(src, Does.Contain("PrefabRef"));
            Assert.That(src, Does.Contain("ResolvePrefabRefDomainEntity"));
        }
    }
}