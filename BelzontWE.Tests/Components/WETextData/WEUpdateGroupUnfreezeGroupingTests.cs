using NUnit.Framework;
using System.Collections.Generic;
using System.IO;
using Unity.Collections;
using Unity.Entities;

namespace BelzontWE.Tests.Components.WETextData
{
    [TestFixture]
    public class WEUpdateGroupUnfreezeGroupingTests
    {
        private const uint kEntityScopedGroup = 0x00001001u;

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

        private static NativeArray<WEUpdateGroupMaskCondition> ConditionsForDistinctSubjects(int subjectCount)
        {
            var list = new List<WEUpdateGroupMaskCondition>(subjectCount);
            for (int i = 0; i < subjectCount; i++)
            {
                var subject = new Entity { Index = i + 1, Version = 1 };
                list.Add(WEUpdateGroupMaskCondition.Exact(subject, kEntityScopedGroup));
            }

            var array = new NativeArray<WEUpdateGroupMaskCondition>(list.Count, Allocator.Temp);
            for (int i = 0; i < list.Count; i++)
                array[i] = list[i];
            return array;
        }

        private static int CountSubjectsInBatch(in WEUpdateGroupUnfreezeGrouping.GroupedUnfreeze grouped, int batchIndex)
        {
            var map = grouped.SubjectsByBatchIndex.AsReadOnly();
            if (!map.TryGetFirstValue(batchIndex, out _, out var it))
                return 0;
            int count = 1;
            while (map.TryGetNextValue(out _, ref it))
                count++;
            return count;
        }

        [Test]
        public void Build_Source_TreatsBatchesWithMoreThan64SubjectsAsGlobal()
        {
            var src = File.ReadAllText(Path.Combine(BelzontWERoot, "Components", "WETextData", "WEUpdateGroupUnfreezeGrouping.cs"));
            Assert.That(src, Does.Contain("AnyGlobalSubject = kv.Value.AnyGlobal || kv.Value.Subjects.Count > 64"));
            Assert.That(src, Does.Contain("if (kv.Value.Subjects.Count <= 64)"));
        }

        [Test]
        public void Build_UpTo64DistinctSubjects_KeepsEntityScopedBatchAndSubjectMap()
        {
            var conditions = ConditionsForDistinctSubjects(64);
            var grouped = WEUpdateGroupUnfreezeGrouping.Build(conditions, Allocator.Temp);
            try
            {
                Assert.AreEqual(1, grouped.Batches.Length);
                Assert.IsFalse(grouped.Batches[0].AnyGlobalSubject);
                Assert.AreEqual(64, CountSubjectsInBatch(grouped, 0));

                var listed = new Entity { Index = 1, Version = 1 };
                var unlisted = new Entity { Index = 9999, Version = 1 };
                var batch = grouped.Batches[0];
                var subjects = grouped.SubjectsByBatchIndex.AsReadOnly();
                var affiliation = default(WEEntitySubjectAffiliation.Lookups);

                Assert.IsTrue(WEUpdateGroupUnfreezeGrouping.SubjectMatches(0, batch, listed, Entity.Null, Entity.Null, subjects, in affiliation));
                Assert.IsFalse(WEUpdateGroupUnfreezeGrouping.SubjectMatches(0, batch, unlisted, Entity.Null, Entity.Null, subjects, in affiliation));
            }
            finally
            {
                conditions.Dispose();
                grouped.Dispose();
            }
        }

        [Test]
        public void Build_MoreThan64DistinctSubjects_TreatsBatchAsGlobalAndSkipsSubjectMap()
        {
            var conditions = ConditionsForDistinctSubjects(65);
            var grouped = WEUpdateGroupUnfreezeGrouping.Build(conditions, Allocator.Temp);
            try
            {
                Assert.AreEqual(1, grouped.Batches.Length);
                Assert.IsTrue(grouped.Batches[0].AnyGlobalSubject);
                Assert.AreEqual(0, CountSubjectsInBatch(grouped, 0));

                var unlisted = new Entity { Index = 9999, Version = 1 };
                var batch = grouped.Batches[0];
                var subjects = grouped.SubjectsByBatchIndex.AsReadOnly();
                var affiliation = default(WEEntitySubjectAffiliation.Lookups);

                Assert.IsTrue(WEUpdateGroupUnfreezeGrouping.SubjectMatches(0, batch, unlisted, Entity.Null, Entity.Null, subjects, in affiliation));
            }
            finally
            {
                conditions.Dispose();
                grouped.Dispose();
            }
        }
    }
}