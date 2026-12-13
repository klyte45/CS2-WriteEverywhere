using Belzont.Utils;
using Colossal.Entities;
using Game.Common;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// GameProp spawned prop validation and parent <see cref="WESubObject"/> buffer repair.
    /// </summary>
    public static class WEGamePropSubObjectUtility
    {
        public static bool IsValidSpawnedGamePropSub(EntityManager em, Entity textNode, Entity sub)
        {
            if (sub == Entity.Null || !em.Exists(sub) || em.HasComponent<Deleted>(sub))
                return false;
            if (!em.HasComponent<WEChild>(sub) || !em.HasComponent<WEOwner>(sub))
                return false;
            var owner = em.GetComponentData<WEOwner>(sub);
            return owner.m_weOwnerEntity == textNode;
        }

        public static bool IsGamePropTextNode(EntityManager em, Entity textNode)
        {
            return textNode != Entity.Null
                   && em.Exists(textNode)
                   && !em.HasComponent<Deleted>(textNode)
                   && em.TryGetComponent(textNode, out WETextDataMesh mesh)
                   && mesh.TextType == WESimulationTextType.GameProp;
        }

        /// <summary>
        /// Removes <paramref name="subToRemove"/> from the parent's buffer (if present). Returns whether a row was removed.
        /// </summary>
        public static bool PruneSubObjectEntry(EntityManager em, Entity textNode, Entity subToRemove)
        {
            if (!em.TryGetBuffer(textNode, true, out DynamicBuffer<WESubObject> buf) || buf.Length == 0)
                return false;

            var wrote = false;
            for (int j = buf.Length - 1; j >= 0; j--)
            {
                if (buf[j].m_SubObject != subToRemove)
                    continue;
                buf.RemoveAt(j);
                wrote = true;
            }

            return wrote;
        }

        public static void PruneSubObjectEntry(EntityCommandBuffer cmd, EntityManager em, Entity textNode, Entity subToRemove)
        {
            if (!em.TryGetBuffer(textNode, true, out DynamicBuffer<WESubObject> existing) || existing.Length == 0)
                return;

            var newBuf = cmd.SetBuffer<WESubObject>(textNode);
            for (int j = 0; j < existing.Length; j++)
            {
                if (existing[j].m_SubObject == subToRemove)
                    continue;
                newBuf.Add(existing[j]);
            }
        }

        public static void ScheduleGamePropRespawn(EntityManager em, Entity textNode)
        {
            if (!IsGamePropTextNode(em, textNode))
                return;
            em.SafeSetComponentEnabled<WEWaitingGamePropRendering>(textNode);
        }

        public static void ScheduleGamePropRespawn(EntityCommandBuffer cmd, EntityManager em, Entity textNode)
        {
            if (!IsGamePropTextNode(em, textNode))
                return;
            if (!em.HasComponent<WEWaitingGamePropRendering>(textNode))
                cmd.AddComponent<WEWaitingGamePropRendering>(textNode);
            cmd.SetComponentEnabled<WEWaitingGamePropRendering>(textNode, true);
        }

        /// <summary>
        /// Parent buffer prune + respawn when a spawned prop is torn down (ICleanupComponentData / contract violation).
        /// </summary>
        public static void HandlePropOwnerTeardown(EntityManager em, Entity propEntity, in WEOwner owner)
        {
            var parent = owner.m_weOwnerEntity;
            PruneSubObjectEntry(em, parent, propEntity);
            ScheduleGamePropRespawn(em, parent);
        }

        public static void HandlePropOwnerTeardown(EntityCommandBuffer cmd, EntityManager em, Entity propEntity, in WEOwner owner)
        {
            var parent = owner.m_weOwnerEntity;
            PruneSubObjectEntry(cmd, em, parent, propEntity);
            ScheduleGamePropRespawn(cmd, em, parent);
        }
    }
}