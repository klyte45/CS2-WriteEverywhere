using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// Resolves the <c>geometryEntity</c> host passed to formula eval (<see cref="WETextDataDirtyFormulae.geometry"/> / PreCulling DrawTree).
    /// Entity-scoped PSL refresh matches this host, not raw <see cref="WETextDataMain.TargetEntity"/> (which may be a placeholder WE node).
    /// </summary>
    public static class WEFormulaeGeometryResolve
    {
        public const int MaxParentWalkDepth = 16;

        /// <summary>
        /// Walk <see cref="WETextDataMain.ParentEntity"/> until the parent is not a WE text node — that entity is the geometry host.
        /// </summary>
        public static Entity ResolveGeometryHost(Entity textEntity, ComponentLookup<WETextDataMain> mainLookup)
        {
            if (textEntity == Entity.Null || !mainLookup.HasComponent(textEntity))
                return Entity.Null;

            var current = textEntity;
            for (int depth = 0; depth < MaxParentWalkDepth; depth++)
            {
                if (!mainLookup.TryGetComponent(current, out var main))
                    return Entity.Null;

                var parent = main.ParentEntity;
                if (parent == Entity.Null)
                    return Entity.Null;

                if (!mainLookup.HasComponent(parent))
                    return parent;

                if (parent == current)
                    return Entity.Null;

                current = parent;
            }

            return Entity.Null;
        }

        /// <summary>Geometry host for entity-scoped unfreeze; falls back to <see cref="WETextDataMain.TargetEntity"/> when the walk fails.</summary>
        public static Entity ResolveEntityScopedSubject(
            Entity textEntity,
            in WETextDataMain main,
            ComponentLookup<WETextDataMain> mainLookup)
        {
            var geometry = ResolveGeometryHost(textEntity, mainLookup);
            return geometry != Entity.Null ? geometry : main.TargetEntity;
        }
    }
}