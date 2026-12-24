using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// Groups pending PSL conditions by <c>(Base, Flags)</c> and merges entity subjects for the second unfreeze filter.
    /// </summary>
    public static class WEUpdateGroupUnfreezeGrouping
    {
        public struct Batch
        {
            public uint Base;
            public uint Flags;
            /// <summary>When true, any buffer id match under this mask unfreezes without subject filter.</summary>
            public bool AnyGlobalSubject;
        }

        public struct GroupedUnfreeze
        {
            public NativeList<Batch> Batches;
            public NativeParallelMultiHashMap<int, Entity> SubjectsByBatchIndex;

            public void Dispose()
            {
                if (Batches.IsCreated)
                    Batches.Dispose();
                if (SubjectsByBatchIndex.IsCreated)
                    SubjectsByBatchIndex.Dispose();
            }
        }

        public static GroupedUnfreeze Build(NativeArray<WEUpdateGroupMaskCondition> conditions, Allocator allocator)
        {
            var merged = new Dictionary<(uint Base, uint Flags), (bool AnyGlobal, HashSet<Entity> Subjects)>();
            for (int i = 0; i < conditions.Length; i++)
            {
                var cond = conditions[i];
                var key = (cond.Base, cond.Flags);
                if (!merged.TryGetValue(key, out var entry))
                    entry = (false, new HashSet<Entity>());

                if (cond.Subject == Entity.Null)
                    entry.AnyGlobal = true;
                else
                    entry.Subjects.Add(cond.Subject);

                merged[key] = entry;
            }

            var grouped = new GroupedUnfreeze
            {
                Batches = new NativeList<Batch>(merged.Count, allocator),
                SubjectsByBatchIndex = new NativeParallelMultiHashMap<int, Entity>(
                    EstimateSubjectCount(merged),
                    allocator),
            };

            int batchIndex = 0;
            var frame = UnityEngine.Time.frameCount;
            foreach (var kv in merged)
            {
                grouped.Batches.Add(new Batch
                {
                    Base = kv.Key.Base,
                    Flags = kv.Key.Flags,
                    AnyGlobalSubject = kv.Value.AnyGlobal || kv.Value.Subjects.Count > 64,
                });
#if DEBUG_UNFREEZE_PSL
                LogUtils.DoInfoLog($"UNFREEZE ITEMS ADDED [{frame}]: 0x{kv.Key.Base:X8}/0x{kv.Key.Flags:X8} [{(kv.Value.AnyGlobal ||  kv.Value.Subjects.Count > 64 ? "<ANY>" : string.Join("; ", kv.Value.Subjects.Select(x => $"{x.Index}:{x.Version}")))}]");
#endif
                if (kv.Value.Subjects.Count <= 64)
                {
                    foreach (var subject in kv.Value.Subjects)
                        grouped.SubjectsByBatchIndex.Add(batchIndex, subject);
                }

                batchIndex++;
            }
            return grouped;
        }

        public static bool SubjectMatches(
            int batchIndex,
            in Batch batch,
            Entity domainEntity,
            Entity explicitTarget,
            Entity textEntity,
            NativeParallelMultiHashMap<int, Entity>.ReadOnly subjectsByBatch,
            in WEEntitySubjectAffiliation.Lookups affiliationLookups)
        {
            if (batch.AnyGlobalSubject)
                return true;
            if (domainEntity != Entity.Null
                && WEEntitySubjectAffiliation.MatchesAnySubjectInAffiliation(
                    batchIndex, domainEntity, subjectsByBatch, in affiliationLookups))
                return true;
            if (explicitTarget != textEntity
                && explicitTarget != Entity.Null
                && explicitTarget != domainEntity
                && WEEntitySubjectAffiliation.MatchesAnySubjectInAffiliation(
                    batchIndex, explicitTarget, subjectsByBatch, in affiliationLookups))
                return true;
            return false;
        }

        internal static bool ContainsSubject(
            int batchIndex,
            Entity subject,
            NativeParallelMultiHashMap<int, Entity>.ReadOnly subjectsByBatch)
        {
            if (!subjectsByBatch.TryGetFirstValue(batchIndex, out var candidate, out var it))
                return false;
            do
            {
                if (candidate == subject)
                    return true;
            }
            while (subjectsByBatch.TryGetNextValue(out candidate, ref it));
            return false;
        }

        private static int EstimateSubjectCount(Dictionary<(uint Base, uint Flags), (bool, HashSet<Entity>)> merged)
        {
            int count = 0;
            foreach (var kv in merged)
                count += kv.Value.Item2.Count;
            return Math.Max(1, count);
        }
    }
}