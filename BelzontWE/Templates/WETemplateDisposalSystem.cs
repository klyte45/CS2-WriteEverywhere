using BelzontWE.Font.Utility;
using Colossal.Entities;
using Game;
using Game.Common;
using Game.Prefabs;
using Game.SceneFlow;
using Game.Tools;
using System;
using Unity.Collections;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// Disposes WE entities/components marked for removal, and finishes ECS cleanup archetypes
    /// left after <c>DestroyEntity</c> on <see cref="ICleanupComponentData"/> hosts.
    /// Runs at <see cref="SystemUpdatePhase.Cleanup"/> so leftovers clear on city unload / main-menu
    /// (no Deserialize) as well as mid-session deletes.
    /// </summary>
    public partial class WETemplateDisposalSystem : GameSystemBase
    {
        private const int MaxImmediateFlushPasses = 256;

        private WETemplateManager m_manager;

        // Live teardown: already marked Deleted (avoids in-flight layout ECB).
        private EntityQuery m_componentsToDispose;
        private EntityQuery m_templateUpdaterToDispose;
        private EntityQuery m_templatesToDispose;

        // Post-DestroyEntity leftovers: CleanupEntity + WE cleanup components (unload / hot reload).
        private EntityQuery m_templateCleanupRemnants;
        private EntityQuery m_textCleanupRemnants;

        private ComponentType m_cleanupEntityType;

        protected override void OnCreate()
        {
            base.OnCreate();

            m_manager = World.GetExistingSystemManaged<WETemplateManager>();
            m_cleanupEntityType = ResolveCleanupEntityType();

            // Intentional orphans: Deleted + WE text stack without Valid (WECleanup / dirty teardown strip Valid after Deleted).
            m_componentsToDispose = GetEntityQuery(new EntityQueryDesc[]
            {
                new()
                {
                    All = new ComponentType[]
                    {
                        ComponentType.ReadOnly<Deleted>(),
                        ComponentType.ReadOnly<WETextDataMain>(),
                        ComponentType.ReadOnly<WETextDataMesh>(),
                    },
                    None = new ComponentType[]
                    {
                        ComponentType.ReadOnly<WETextComponentValid>(),
                    }
                },
            });
            // Updater buffer on orphan text only — strip children; do not destroy host (components pass handles text entity).
            m_templateUpdaterToDispose = GetEntityQuery(new EntityQueryDesc[]
            {
                new()
                {
                    All = new ComponentType[]
                    {
                        ComponentType.ReadOnly<Deleted>(),
                        ComponentType.ReadOnly<WETextDataMain>(),
                        ComponentType.ReadOnly<WETemplateUpdater>(),
                    },
                    None = new ComponentType[]
                    {
                        ComponentType.ReadOnly<WETextComponentValid>(),
                    }
                }
            });
            // Layout host remnants after instance delete (no PrefabRef); skip temps and live instances.
            m_templatesToDispose = GetEntityQuery(new EntityQueryDesc[]
            {
                new()
                {
                    All = new ComponentType[]
                    {
                        ComponentType.ReadOnly<Deleted>(),
                        ComponentType.ReadOnly<WETemplateForPrefab>(),
                    },
                    None = new ComponentType[]
                    {
                        ComponentType.ReadOnly<PrefabRef>(),
                        ComponentType.ReadOnly<Temp>(),
                    }
                }
            });

            // Prefab layout hosts after DestroyEntity → [WETemplateForPrefab, CleanupEntity].
            m_templateCleanupRemnants = GetEntityQuery(new EntityQueryDesc
            {
                All = new ComponentType[]
                {
                    ComponentType.ReadOnly<WETemplateForPrefab>(),
                    m_cleanupEntityType,
                },
            });
            // Text / buffer cleanup leftovers after DestroyEntity (Main/Deleted already stripped).
            m_textCleanupRemnants = GetEntityQuery(new EntityQueryDesc
            {
                All = new ComponentType[]
                {
                    m_cleanupEntityType,
                },
                Any = new ComponentType[]
                {
                    ComponentType.ReadOnly<WETextDataMesh>(),
                    ComponentType.ReadOnly<WETextDataMaterial>(),
                    ComponentType.ReadOnly<WETemplateUpdater>(),
                    ComponentType.ReadOnly<WESubTextRef>(),
                    ComponentType.ReadOnly<WESubObject>(),
                    ComponentType.ReadOnly<WEOwner>(),
                },
            });

            RequireAnyForUpdate(
                m_componentsToDispose,
                m_templatesToDispose,
                m_templateUpdaterToDispose,
                m_templateCleanupRemnants,
                m_textCleanupRemnants);
        }

        private static ComponentType ResolveCleanupEntityType()
        {
            var type = typeof(Entity).Assembly.GetType("Unity.Entities.CleanupEntity")
                ?? throw new InvalidOperationException("Unity.Entities.CleanupEntity type not found.");
            return ComponentType.ReadOnly(type);
        }

        public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;

        protected override void OnUpdate()
        {
            Dependency.Complete();

            // Always: strip CleanupEntity leftovers (main-menu unload never hits Deserialize).
            FlushCleanupRemnantsImmediate();

            // Deleted-path intentional orphans — skip while layouts/load are mutating the world.
            if (GameManager.instance.isGameLoading || m_manager.IsLoadingLayouts)
            {
                PrimitiveRenderInformation.FlushQueuedDispose();
                return;
            }

            DisposeDeletedTemplateUpdaters();
            DisposeDeletedTextComponents();
            DisposeDeletedTemplateHosts();
            PrimitiveRenderInformation.FlushQueuedDispose();
        }

        /// <summary>
        /// Immediate EntityManager drain so SubTextRef / child cascades finish in the Cleanup phase.
        /// </summary>
        private void FlushCleanupRemnantsImmediate()
        {
            for (var pass = 0; pass < MaxImmediateFlushPasses; pass++)
            {
                var hadTemplate = FlushTemplateCleanupRemnantsImmediate();
                var hadText = FlushTextCleanupRemnantsImmediate();
                if (!hadTemplate && !hadText)
                    return;
            }
        }

        private bool FlushTemplateCleanupRemnantsImmediate()
        {
            if (m_templateCleanupRemnants.IsEmptyIgnoreFilter)
                return false;

            using var entities = m_templateCleanupRemnants.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
            {
                var entity = entities[i];
                if (!EntityManager.Exists(entity))
                    continue;

                if (EntityManager.TryGetComponent<WETemplateForPrefab>(entity, out var templateData)
                    && templateData.childEntity != Entity.Null
                    && EntityManager.Exists(templateData.childEntity))
                {
                    EntityManager.DestroyEntity(templateData.childEntity);
                }

                if (EntityManager.HasComponent<WETemplateForPrefab>(entity))
                    EntityManager.RemoveComponent<WETemplateForPrefab>(entity);
                if (EntityManager.Exists(entity))
                    EntityManager.DestroyEntity(entity);
            }
            return true;
        }

        private bool FlushTextCleanupRemnantsImmediate()
        {
            if (m_textCleanupRemnants.IsEmptyIgnoreFilter)
                return false;

            using var entities = m_textCleanupRemnants.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
            {
                var entity = entities[i];
                if (!EntityManager.Exists(entity))
                    continue;

                if (EntityManager.HasComponent<WEOwner>(entity))
                    WEGamePropSubObjectUtility.HandlePropOwnerTeardown(EntityManager, entity, EntityManager.GetComponentData<WEOwner>(entity));

                if (EntityManager.HasBuffer<WETemplateUpdater>(entity))
                {
                    var updaterBuffer = EntityManager.GetBuffer<WETemplateUpdater>(entity);
                    for (var j = 0; j < updaterBuffer.Length; j++)
                    {
                        var child = updaterBuffer[j].childEntity;
                        if (child != Entity.Null && EntityManager.Exists(child))
                            EntityManager.DestroyEntity(child);
                    }
                    updaterBuffer.Clear();
                    EntityManager.RemoveComponent<WETemplateUpdater>(entity);
                }

                if (EntityManager.HasBuffer<WESubTextRef>(entity))
                {
                    var refs = EntityManager.GetBuffer<WESubTextRef>(entity);
                    for (var j = 0; j < refs.Length; j++)
                    {
                        var child = refs[j].m_weTextData;
                        if (child != Entity.Null && EntityManager.Exists(child))
                            EntityManager.DestroyEntity(child);
                    }
                    refs.Clear();
                    EntityManager.RemoveComponent<WESubTextRef>(entity);
                }

                if (EntityManager.HasBuffer<WESubObject>(entity))
                {
                    WELayoutUtility.MarkGamePropSubObjectsDeleted(entity, EntityManager);
                    var objs = EntityManager.GetBuffer<WESubObject>(entity);
                    objs.Clear();
                    EntityManager.RemoveComponent<WESubObject>(entity);
                }

                if (EntityManager.TryGetComponent<WETextDataMesh>(entity, out var mesh))
                {
                    mesh.Dispose();
                    EntityManager.RemoveComponent<WETextDataMesh>(entity);
                }
                if (EntityManager.TryGetComponent<WETextDataMaterial>(entity, out var material))
                {
                    material.Dispose();
                    EntityManager.RemoveComponent<WETextDataMaterial>(entity);
                }

                if (EntityManager.Exists(entity))
                    EntityManager.DestroyEntity(entity);
            }
            return true;
        }

        private void DisposeDeletedTemplateUpdaters()
        {
            if (m_templateUpdaterToDispose.IsEmptyIgnoreFilter)
                return;

            using var entities = m_templateUpdaterToDispose.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
            {
                var entity = entities[i];
                if (!EntityManager.Exists(entity) || !EntityManager.HasBuffer<WETemplateUpdater>(entity))
                    continue;

                var updaterBuffer = EntityManager.GetBuffer<WETemplateUpdater>(entity);
                for (var j = 0; j < updaterBuffer.Length; j++)
                {
                    var child = updaterBuffer[j].childEntity;
                    if (child != Entity.Null && EntityManager.Exists(child))
                        EntityManager.DestroyEntity(child);
                }
                updaterBuffer.Clear();
                EntityManager.RemoveComponent<WETemplateUpdater>(entity);
            }
        }

        private void DisposeDeletedTextComponents()
        {
            if (m_componentsToDispose.IsEmptyIgnoreFilter)
                return;

            using var entities = m_componentsToDispose.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
            {
                var entity = entities[i];
                if (!EntityManager.Exists(entity))
                    continue;

                if (EntityManager.TryGetComponent<WETextDataMesh>(entity, out var mesh))
                {
                    mesh.Dispose();
                    EntityManager.RemoveComponent<WETextDataMesh>(entity);
                }
                if (EntityManager.TryGetComponent<WETextDataMaterial>(entity, out var material))
                {
                    material.Dispose();
                    EntityManager.RemoveComponent<WETextDataMaterial>(entity);
                }
                if (EntityManager.Exists(entity))
                    EntityManager.DestroyEntity(entity);
            }
        }

        private void DisposeDeletedTemplateHosts()
        {
            if (m_templatesToDispose.IsEmptyIgnoreFilter)
                return;

            using var entities = m_templatesToDispose.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
            {
                var entity = entities[i];
                if (!EntityManager.Exists(entity))
                    continue;

                if (EntityManager.TryGetComponent<WETemplateForPrefab>(entity, out var templateData)
                    && templateData.childEntity != Entity.Null
                    && EntityManager.Exists(templateData.childEntity))
                {
                    EntityManager.DestroyEntity(templateData.childEntity);
                }

                if (EntityManager.HasComponent<WETemplateForPrefab>(entity))
                    EntityManager.RemoveComponent<WETemplateForPrefab>(entity);
                if (EntityManager.Exists(entity))
                    EntityManager.DestroyEntity(entity);
            }
        }
    }
}
