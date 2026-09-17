using Colossal.Entities;
using Unity.Collections;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// Freeze-time binding of an entity-scoped update-group id to its domain Entity (FNMAP-03).
    /// Multiple rows with the same <see cref="GroupId"/> and different <see cref="Domain"/> are allowed.
    /// </summary>
    public struct WEUpdateGroupDomain : IBufferElementData
    {
        public uint GroupId;
        public Entity Domain;

        /// <summary>
        /// Rebuild domain rows for every entity-scoped membership on the WE node using <paramref name="geometryEntity"/>.
        /// Removes the buffer when there are no E-scoped bindings.
        /// </summary>
        public static void RebuildAtFreeze(EntityManager em, Entity weNode, Entity geometryEntity)
        {
            if (weNode == Entity.Null || !em.Exists(weNode)) return;

            if (!em.TryGetBuffer<WEUpdateGroup>(weNode, true, out var groups) || groups.Length == 0)
            {
                Clear(em, weNode);
                return;
            }

            var rows = new NativeList<WEUpdateGroupDomain>(groups.Length, Allocator.Temp);
            try
            {
                for (int i = 0; i < groups.Length; i++)
                {
                    var id = groups[i].Value;
                    if (!WEUpdateGroupDomainBinder.IsEntityScoped(id)) continue;
                    var domain = WEUpdateGroupDomainBinder.ResolveDomain(em, geometryEntity, id);
                    if (domain == Entity.Null) continue;
                    rows.Add(new WEUpdateGroupDomain { GroupId = id, Domain = domain });
                }

                if (rows.Length == 0)
                {
                    Clear(em, weNode);
                    return;
                }

                if (!em.HasBuffer<WEUpdateGroupDomain>(weNode))
                    em.AddBuffer<WEUpdateGroupDomain>(weNode);
                var buff = em.GetBuffer<WEUpdateGroupDomain>(weNode);
                buff.Clear();
                for (int i = 0; i < rows.Length; i++)
                    buff.Add(rows[i]);
            }
            finally
            {
                rows.Dispose();
            }
        }

        public static void Clear(EntityManager em, Entity weNode)
        {
            if (weNode == Entity.Null || !em.Exists(weNode)) return;
            if (em.HasBuffer<WEUpdateGroupDomain>(weNode))
                em.RemoveComponent<WEUpdateGroupDomain>(weNode);
        }
    }
}
