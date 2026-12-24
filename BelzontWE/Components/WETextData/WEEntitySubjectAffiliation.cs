using Game.Common;
using Game.Objects;
using Unity.Collections;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// Walks upward through <see cref="Owner"/> and <see cref="Attached"/> parent links when matching PSL unfreeze subjects.
    /// Both components may be present on the same entity; each link is followed (order-independent graph walk).
    /// </summary>
    public static class WEEntitySubjectAffiliation
    {
        /// <summary>Max distinct entities visited per seed (cycle guard).</summary>
        public const int MaxOwnerAttachedSteps = 64;

        public struct Lookups
        {
            public ComponentLookup<Owner> Owner;
            public ComponentLookup<Attached> Attached;
        }

        public static bool MatchesAnySubjectInAffiliation(
            int batchIndex,
            Entity seed,
            NativeParallelMultiHashMap<int, Entity>.ReadOnly subjectsByBatch,
            in Lookups lookups)
        {
            if (seed == Entity.Null)
                return false;
            if (WEUpdateGroupUnfreezeGrouping.ContainsSubject(batchIndex, seed, subjectsByBatch))
                return true;
            return MatchesOwnerAttachedChain(batchIndex, seed, subjectsByBatch, in lookups);
        }

        /// <summary>
        /// DFS upward: from each visited entity, follow <see cref="Owner.m_Owner"/> and <see cref="Attached.m_Parent"/> when present.
        /// </summary>
        public static bool MatchesOwnerAttachedChain(
            int batchIndex,
            Entity start,
            NativeParallelMultiHashMap<int, Entity>.ReadOnly subjectsByBatch,
            in Lookups lookups)
        {
            var pending = new FixedList512Bytes<Entity>();
            var visited = new FixedList512Bytes<Entity>();
            pending.Add(start);

            while (pending.Length > 0)
            {
                var current = pending[pending.Length - 1];
                pending.RemoveAt(pending.Length - 1);

                if (VisitedContains(in visited, current))
                    continue;
                if (visited.Length >= MaxOwnerAttachedSteps)
                    continue;

                visited.Add(current);

                if (WEUpdateGroupUnfreezeGrouping.ContainsSubject(batchIndex, current, subjectsByBatch))
                    return true;

                if (lookups.Owner.TryGetComponent(current, out var owner) && owner.m_Owner != Entity.Null)
                    PushIfNew(ref pending, in visited, owner.m_Owner);
                if (lookups.Attached.TryGetComponent(current, out var attached) && attached.m_Parent != Entity.Null)
                    PushIfNew(ref pending, in visited, attached.m_Parent);
            }

            return false;
        }

        private static bool VisitedContains(in FixedList512Bytes<Entity> visited, Entity entity)
        {
            for (int i = 0; i < visited.Length; i++)
            {
                if (visited[i] == entity)
                    return true;
            }
            return false;
        }

        private static void PushIfNew(ref FixedList512Bytes<Entity> pending, in FixedList512Bytes<Entity> visited, Entity entity)
        {
            if (entity == Entity.Null || VisitedContains(in visited, entity))
                return;
            pending.Add(entity);
        }
    }
}