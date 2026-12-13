using Belzont.Utils;
using BelzontWE.Utils;
using Colossal.Entities;
using Game.Common;
using Game.Objects;
using Unity.Entities;

namespace BelzontWE
{
    public static class WELayoutUtility
    {
        /// <summary>
        /// Overridable ECS reader seam. When null (production), uses the EntityManager passed to each method.
        /// Set in tests to a FakeECSReader to control TryGetBuffer results.
        /// </summary>
        internal static IECSReader Reader = null;
        private static IECSReader GetReader(EntityManager em) => Reader ?? new EntityManagerECSReader(em);

        public enum ParentEntityMode
        {
            TARGET_IS_TARGET,
            TARGET_IS_SELF,
            TARGET_IS_SELF_FOR_PARENT,
            TARGET_IS_SELF_PARENT_HAS_TARGET,
            TARGET_IS_PARENT
        }
        public static Entity DoCreateLayoutItem(WETextDataXmlTree toCopy, Entity parentEntity, Entity targetEntity, EntityManager em, ParentEntityMode childTargetMode = ParentEntityMode.TARGET_IS_TARGET)
        {
            var newEntity = em.CreateEntity();
            var childTarget = CommonDataSetup(toCopy, parentEntity, targetEntity, childTargetMode, newEntity, out WETextDataMain weData, out WETextDataMesh mesh, out WETextDataMaterial material, out WETextDataTransform transform);
            var variablesBuffer = em.AddBuffer<WETextDataVariable>(newEntity);
            if (toCopy.variables?.Length > 0)
            {
                foreach (var entry in toCopy.variables)
                {
                    variablesBuffer.Add(new WETextDataVariable
                    {
                        Key = entry.key ?? "",
                        Value = entry.value ?? ""
                    });
                }
            }
            WEUpdateGroup.SetIds(em, newEntity, WEUpdateGroupIdFormatting.ParseMany(toCopy.updateGroup));
            em.AddComponentData(newEntity, weData);
            em.AddComponentData(newEntity, mesh);
            em.AddComponentData(newEntity, material);
            em.AddComponentData(newEntity, transform);
            em.AddComponent<WETextComponentValid>(newEntity);
            if (childTargetMode == ParentEntityMode.TARGET_IS_TARGET)
            {
                if (!GetReader(em).TryGetBuffer<WESubTextRef>(parentEntity, true, out var subRefBuff)) subRefBuff = em.AddBuffer<WESubTextRef>(parentEntity);
                subRefBuff.Add(new WESubTextRef
                {
                    m_weTextData = newEntity
                });
            }
            if (mesh.TextType != WESimulationTextType.Placeholder && toCopy.children?.Length > 0)
            {
                for (int i = 0; i < toCopy.children.Length; i++)
                {
                    DoCreateLayoutItem(toCopy.children[i], newEntity, childTarget, em);
                }
            }
            return newEntity;
        }
        public static Entity DoCreateLayoutItemCmdBuffer(bool fromTemplate, string modSource, WETextDataXmlTree toCopy, Entity parentEntity, Entity targetEntity, ref ComponentLookup<WETextDataMain> tdLookup,
                   ref BufferLookup<WESubTextRef> subTextLookup, EntityCommandBuffer cmd,
                   ParentEntityMode childTargetMode = ParentEntityMode.TARGET_IS_TARGET)
        {
            if (!subTextLookup.TryGetBuffer(parentEntity, out var buff)) buff = childTargetMode == ParentEntityMode.TARGET_IS_TARGET ? cmd.AddBuffer<WESubTextRef>(parentEntity) : default;
            return DoCreateLayoutItemCommandBuffer(fromTemplate, modSource, toCopy, parentEntity, targetEntity, ref tdLookup, ref subTextLookup, cmd, ref buff, childTargetMode);
        }
        public static void DoCreateLayoutItemArray(bool fromTemplate, string modSource, WETextDataXmlTree[] toCopyArray, Entity parentEntity, Entity targetEntity, ref ComponentLookup<WETextDataMain> tdLookup,
                   ref BufferLookup<WESubTextRef> subTextLookup, EntityCommandBuffer cmd,
                   ParentEntityMode childTargetMode = ParentEntityMode.TARGET_IS_TARGET)
        {
            if (!subTextLookup.TryGetBuffer(parentEntity, out var buff)) buff = childTargetMode == ParentEntityMode.TARGET_IS_TARGET ? cmd.AddBuffer<WESubTextRef>(parentEntity) : default;
            foreach (var toCopy in toCopyArray)
            {
                DoCreateLayoutItemCommandBuffer(fromTemplate, modSource, toCopy, parentEntity, targetEntity, ref tdLookup, ref subTextLookup, cmd, ref buff, childTargetMode);
            }
        }

        private static Entity DoCreateLayoutItemCommandBuffer(bool fromTemplate, string modSource, WETextDataXmlTree toCopy, Entity parentEntity, Entity targetEntity, ref ComponentLookup<WETextDataMain> tdLookup,
        ref BufferLookup<WESubTextRef> subTextLookup, EntityCommandBuffer cmd,
        ref DynamicBuffer<WESubTextRef> parentSubRefArray, ParentEntityMode childTargetMode)
        {
            var newEntity = cmd.CreateEntity();
            var childTarget = CommonDataSetup(toCopy, parentEntity, targetEntity, childTargetMode, newEntity, out WETextDataMain weData, out WETextDataMesh mesh, out WETextDataMaterial material, out WETextDataTransform transform);
            cmd.AddComponent(newEntity, weData);
            cmd.AddComponent(newEntity, mesh);
            cmd.AddComponent(newEntity, material);
            cmd.AddComponent(newEntity, transform);
            cmd.AddComponent<WETextComponentValid>(newEntity);
            var buffVars = cmd.AddBuffer<WETextDataVariable>(newEntity);
            if (toCopy.variables?.Length > 0)
            {
                foreach (var item in toCopy.variables)
                {
                    buffVars.Add(new()
                    {
                        Key = item.key,
                        Value = item.value
                    });
                }
            }
            WEUpdateGroup.SetIds(cmd, newEntity, WEUpdateGroupIdFormatting.ParseMany(toCopy.updateGroup));

            if (childTargetMode == ParentEntityMode.TARGET_IS_TARGET)
            {
                parentSubRefArray.Add(new WESubTextRef
                {
                    m_weTextData = newEntity
                });
            }

            if (mesh.TextType != WESimulationTextType.Placeholder && toCopy.children?.Length > 0)
            {
                var buff = cmd.AddBuffer<WESubTextRef>(newEntity);
                for (int i = 0; i < toCopy.children.Length; i++)
                {
                    DoCreateLayoutItemCommandBuffer(fromTemplate, modSource, toCopy.children[i], newEntity, childTarget, ref tdLookup, ref subTextLookup, cmd, ref buff, ParentEntityMode.TARGET_IS_TARGET);
                }
            }
            return newEntity;
        }

        internal static Entity CommonDataSetup(WETextDataXmlTree toCopy, Entity parentEntity, Entity targetEntity, ParentEntityMode childTargetMode, Entity newEntity, out WETextDataMain main, out WETextDataMesh mesh, out WETextDataMaterial material, out WETextDataTransform transform)
        {
            var parentTarget = ParentEntityMode.TARGET_IS_SELF_FOR_PARENT == childTargetMode || ParentEntityMode.TARGET_IS_SELF_PARENT_HAS_TARGET == childTargetMode ? newEntity : targetEntity;
            FromXml(toCopy.self, parentEntity, parentTarget, out main, out mesh, out material, out transform);
            var childTarget = childTargetMode switch
            {
                ParentEntityMode.TARGET_IS_SELF => newEntity,
                ParentEntityMode.TARGET_IS_SELF_FOR_PARENT => parentEntity,
                ParentEntityMode.TARGET_IS_PARENT => parentEntity,
                ParentEntityMode.TARGET_IS_SELF_PARENT_HAS_TARGET => newEntity,
                _ => targetEntity
            };
            return childTarget;
        }

        private static void FromXml(WETextDataXml xml, Entity parent, Entity target, out WETextDataMain main, out WETextDataMesh mesh, out WETextDataMaterial material, out WETextDataTransform transform)
        {
            xml.ToComponents(out main, out mesh, out material, out transform);
            main.ParentEntity = parent;
            main.TargetEntity = target;

        }

        public static bool IsEntityAlive(Entity entity, EntityManager em)
            => entity != Entity.Null && em.Exists(entity) && !em.HasComponent<Deleted>(entity);

        /// <summary>
        /// Marks a layout text subtree <see cref="Deleted"/> (picker delete). Disables render pipeline flags so disposal can finish later.
        /// </summary>
        public static void MarkLayoutSubtreeDeleted(Entity root, EntityManager em, int depth = 0)
        {
            if (depth > 256 || !IsEntityAlive(root, em))
                return;

            if (em.TryGetBuffer<WESubTextRef>(root, true, out var subRefs))
            {
                for (int i = 0; i < subRefs.Length; i++)
                {
                    var child = subRefs[i].m_weTextData;
                    if (child != Entity.Null && child != root)
                        MarkLayoutSubtreeDeleted(child, em, depth + 1);
                }
            }

            MarkGamePropSubObjectsDeleted(root, em);

            if (!em.HasComponent<Deleted>(root))
                em.AddComponent<Deleted>(root);
            if (em.HasComponent<WETextComponentValid>(root))
                em.RemoveComponent<WETextComponentValid>(root);
            if (em.HasComponent<WEWaitingRendering>(root) && em.IsComponentEnabled<WEWaitingRendering>(root))
                em.SetComponentEnabled<WEWaitingRendering>(root, false);
            if (em.HasComponent<WEWaitingGamePropRendering>(root) && em.IsComponentEnabled<WEWaitingGamePropRendering>(root))
                em.SetComponentEnabled<WEWaitingGamePropRendering>(root, false);
            if (em.HasComponent<WETextDataDirtyFormulae>(root) && em.IsComponentEnabled<WETextDataDirtyFormulae>(root))
                em.SetComponentEnabled<WETextDataDirtyFormulae>(root, false);
        }

        /// <summary>
        /// Marks spawned GameProp object entities for vanilla teardown (object search / quadtree), without <c>DestroyEntity</c>.
        /// </summary>
        public static void MarkGamePropSubObjectsDeleted(Entity textNode, EntityManager em)
        {
            if (!em.TryGetBuffer<WESubObject>(textNode, true, out var objs))
                return;
            for (int j = 0; j < objs.Length; j++)
            {
                var child = objs[j].m_SubObject;
                if (child == Entity.Null || !em.Exists(child))
                    continue;
                if (!em.HasComponent<Deleted>(child))
                    em.AddComponent<Deleted>(child);
                if (em.HasComponent<Transform>(child) && !em.HasComponent<Updated>(child))
                    em.AddComponent<Updated>(child);
            }
        }

        /// <summary>
        /// Schedules GameProp spawn refresh for every alive GameProp node in a layout subtree.
        /// </summary>
        public static void MarkGamePropRefreshInSubtree(Entity root, EntityManager em, int depth = 0)
        {
            if (depth > 256 || !IsEntityAlive(root, em))
                return;

            if (em.TryGetComponent(root, out WETextDataMesh mesh) && mesh.TextType == WESimulationTextType.GameProp)
            {
                if (em.TryGetComponent(root, out WETextDataMain main))
                {
                    main.nextUpdateFrame = 0;
                    em.SetComponentData(root, main);
                }

                em.SafeSetComponentEnabled<WEWaitingGamePropRendering>(root);
            }

            if (!em.TryGetBuffer<WESubTextRef>(root, true, out var subRefs))
                return;
            for (int i = 0; i < subRefs.Length; i++)
            {
                var child = subRefs[i].m_weTextData;
                if (child != Entity.Null && child != root)
                    MarkGamePropRefreshInSubtree(child, em, depth + 1);
            }
        }
    }
}
