using Colossal.Entities;
using Unity.Collections;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// One update-group id for Pseudo Static Layout (PSL).
    /// Presence policy (PSL-01): add this buffer when the first id is set; <b>remove</b> the buffer when emptied.
    /// Missing or empty buffer = not PSL. Value <c>0</c> (<c>0x00000000</c>) is a valid membership id.
    /// </summary>
    public struct WEUpdateGroup : IBufferElementData
    {
        public uint Value;

        public static uint[] GetIds(EntityManager em, Entity entity)
        {
            if (!em.TryGetBuffer<WEUpdateGroup>(entity, true, out var buff) || buff.Length == 0)
                return System.Array.Empty<uint>();
            var result = new uint[buff.Length];
            for (int i = 0; i < buff.Length; i++)
                result[i] = buff[i].Value;
            return result;
        }

        public static void SetIds(EntityManager em, Entity entity, uint[] ids)
        {
            if (entity == Entity.Null) return;

            if (ids == null || ids.Length == 0)
            {
                if (em.HasBuffer<WEUpdateGroup>(entity))
                    em.RemoveComponent<WEUpdateGroup>(entity);
                WEUpdateGroupDomain.Clear(em, entity);
                return;
            }

            // Dedupe while preserving first-seen order
            var unique = new NativeList<uint>(ids.Length, Allocator.Temp);
            try
            {
                for (int i = 0; i < ids.Length; i++)
                {
                    var id = ids[i];
                    bool seen = false;
                    for (int j = 0; j < unique.Length; j++)
                    {
                        if (unique[j] == id) { seen = true; break; }
                    }
                    if (!seen) unique.Add(id);
                }

                if (unique.Length == 0)
                {
                    if (em.HasBuffer<WEUpdateGroup>(entity))
                        em.RemoveComponent<WEUpdateGroup>(entity);
                    WEUpdateGroupDomain.Clear(em, entity);
                    return;
                }

                if (!em.TryGetBuffer<WEUpdateGroup>(entity, false, out var buff))
                    buff = em.AddBuffer<WEUpdateGroup>(entity);
                buff.ResizeUninitialized(unique.Length);
                for (int i = 0; i < unique.Length; i++)
                    buff[i] = new WEUpdateGroup { Value = unique[i] };
            }
            finally
            {
                unique.Dispose();
            }
        }

        /// <summary>
        /// ECB spawn path: add buffer only when non-empty (presence policy). Does not remove existing buffers.
        /// </summary>
        public static void SetIds(EntityCommandBuffer cmd, Entity entity, uint[] ids)
        {
            if (entity == Entity.Null || ids == null || ids.Length == 0) return;

            var unique = new NativeList<uint>(ids.Length, Allocator.Temp);
            try
            {
                for (int i = 0; i < ids.Length; i++)
                {
                    var id = ids[i];
                    bool seen = false;
                    for (int j = 0; j < unique.Length; j++)
                    {
                        if (unique[j] == id) { seen = true; break; }
                    }
                    if (!seen) unique.Add(id);
                }
                if (unique.Length == 0) return;

                var buff = cmd.AddBuffer<WEUpdateGroup>(entity);
                for (int i = 0; i < unique.Length; i++)
                    buff.Add(new WEUpdateGroup { Value = unique[i] });
            }
            finally
            {
                unique.Dispose();
            }
        }
    }
}
