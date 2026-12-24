using NUnit.Framework;
using System.IO;

namespace BelzontWE.Tests.Components.WETextData
{
    [TestFixture]
    public class WEEntitySubjectAffiliationTests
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
        public void Affiliation_WalksOwnerAttachedParentsOnlyForSubjectMatch()
        {
            var affiliationSrc = File.ReadAllText(Path.Combine(BelzontWERoot, "Components", "WETextData", "WEEntitySubjectAffiliation.cs"));
            Assert.That(affiliationSrc, Does.Contain("MatchesOwnerAttachedChain"));
            Assert.That(affiliationSrc, Does.Contain("owner.m_Owner"));
            Assert.That(affiliationSrc, Does.Contain("attached.m_Parent"));
            Assert.That(affiliationSrc, Does.Contain("Both components may be present on the same entity"));
            Assert.That(affiliationSrc, Does.Not.Contain("SubObject"));
            Assert.That(affiliationSrc, Does.Not.Contain("goto startLoop"));

            var groupingSrc = File.ReadAllText(Path.Combine(BelzontWERoot, "Components", "WETextData", "WEUpdateGroupUnfreezeGrouping.cs"));
            Assert.That(groupingSrc, Does.Contain("WEEntitySubjectAffiliation.MatchesAnySubjectInAffiliation"));

            var unfreezeSrc = File.ReadAllText(Path.Combine(BelzontWERoot, "Systems", "WEUpdateGroupSystem.cs"));
            Assert.That(unfreezeSrc, Does.Contain("m_affiliationLookups"));
            Assert.That(unfreezeSrc, Does.Contain("GetComponentLookup<Owner>"));
            Assert.That(unfreezeSrc, Does.Contain("GetComponentLookup<Attached>"));
            Assert.That(unfreezeSrc, Does.Not.Contain("GetBufferLookup<SubObject>"));
        }
    }
}