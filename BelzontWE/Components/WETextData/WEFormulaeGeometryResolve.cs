using Game.Prefabs;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// Maps a formulae layout row to the ECS entity used for entity-scoped unfreeze (<see cref="WEUpdateGroupSystem"/>).
    /// Burst-safe: no managed logging on this path.
    /// </summary>
    public static class WEFormulaeGeometryResolve
    {
        private const int MaxParentWalkDepth = 64;

        /// <summary>
        /// PrefabRef-bearing host via target/parent <see cref="WETextDataMain"/> walk (entity-scoped PSL unfreeze).
        /// </summary>
        public static Entity ResolveEntityScopedSubject(
            Entity textEntity,
            in WETextDataMain main,
            ComponentLookup<WETextDataMain> mainLookup,
            ComponentLookup<PrefabRef> prefabRefLookup)
            => ResolvePrefabRefDomainEntity(textEntity, in main, mainLookup, prefabRefLookup);

        /// <summary>
        /// Walk from layout row: self-<see cref="WETextDataMain.TargetEntity"/> starts at parent; else at row.
        /// First entity with <see cref="PrefabRef"/> on the chain is the domain entity.
        /// </summary>
        public static Entity ResolvePrefabRefDomainEntity(
            Entity textEntity,
            in WETextDataMain main,
            ComponentLookup<WETextDataMain> mainLookup,
            ComponentLookup<PrefabRef> prefabRefLookup)
        {
            var start = main.TargetEntity == textEntity ? main.ParentEntity : textEntity;
            if (start == Entity.Null)
                return FallbackToTargetOrSelf(in main, textEntity);

            if (prefabRefLookup.HasComponent(start))
                return start;

            var current = start;
            for (var depth = 0; depth < MaxParentWalkDepth; depth++)
            {
                if (!mainLookup.HasComponent(current))
                    return FallbackToTargetOrSelf(in main, textEntity);

                var curMain = mainLookup[current];
                var parent = curMain.ParentEntity;
                if (parent == Entity.Null)
                    return FallbackToTargetOrSelf(in main, textEntity);

                if (prefabRefLookup.HasComponent(parent))
                    return parent;

                if (!mainLookup.HasComponent(parent))
                {
                    return prefabRefLookup.HasComponent(parent)
                        ? parent
                        : FallbackToTargetOrSelf(in main, textEntity);
                }

                current = parent;
                if (prefabRefLookup.HasComponent(current))
                    return current;
            }

            return FallbackToTargetOrSelf(in main, textEntity);
        }

        private static Entity FallbackToTargetOrSelf(in WETextDataMain main, Entity textEntity)
            => main.TargetEntity != Entity.Null ? main.TargetEntity : textEntity;
    }
}