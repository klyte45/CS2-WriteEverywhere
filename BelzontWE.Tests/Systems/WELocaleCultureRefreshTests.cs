using NUnit.Framework;
using System.IO;
using System.Text.RegularExpressions;

namespace BelzontWE.Tests.Systems
{
    /// <summary>FNMAP-obs-0x02: GameLocale event + WeFormatCulture setter hooks.</summary>
    [TestFixture]
    public class WELocaleCultureRefreshTests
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
        public void Mod_SubscribesGameLocale_AndUnsubscribesOnDispose()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "WriteEverywhereCS2Mod.cs"));
            Assert.That(src, Does.Contain("onActiveDictionaryChanged += OnActiveDictionaryChanged"));
            Assert.That(src, Does.Contain("onActiveDictionaryChanged -= OnActiveDictionaryChanged"));
            Assert.That(src, Does.Contain("SubscribeGameLocaleRefresh"));
            Assert.That(src, Does.Contain("UnsubscribeGameLocaleRefresh"));
            Assert.That(src, Does.Contain("WEBuiltinUpdateGroups.GameLocale"));
            // Handler must not enqueue WeFormatCulture (FormatCulture stays independent of game locale).
            Assert.That(src, Does.Not.Contain("WEBuiltinUpdateGroups.WeFormatCulture"));
        }

        [Test]
        public void GameLocale_HandlerAlwaysEnqueuesExact()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "WriteEverywhereCS2Mod.cs"));
            Assert.That(src, Does.Match(
                @"OnActiveDictionaryChanged\s*\(\s*\)\s*=>\s*WEUpdateGroupSystem\.Instance\?\.EnqueueExact\(\(uint\)WEBuiltinUpdateGroups\.GameLocale\)"));
        }

        [Test]
        public void WeFormatCulture_LocaleFomattingSetter_DedupesAndNotifies()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "WEModData.cs"));
            Assert.That(src, Does.Contain("NotifyWeFormatCultureChanged"));
            Assert.That(src, Does.Contain("WEBuiltinUpdateGroups.WeFormatCulture"));
            Assert.That(src, Does.Match(@"LocaleFomatting[\s\S]*?if\s*\(\s*localeFomatting\s*==\s*value\s*\)\s*return"));
            Assert.That(src, Does.Match(@"FormatCulture[\s\S]*?string\.Equals\(m_cachedCulture\.Name,\s*value\.Name"));
            // No auto-sync from game locale into FormatCulture writers.
            Assert.That(Regex.IsMatch(src, @"FormatCulture\s*\{[\s\S]*activeLocaleId"), Is.False);
        }
    }
}
