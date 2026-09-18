using Colossal.Entities;
using Game.Common;
using Game.Vehicles;
using System;
using Unity.Collections;
using Unity.Entities;
using Target = Game.Common.Target;

namespace BelzontWE
{
    /// <summary>
    /// Consist fan-out + previous-value filters for vehicle E update groups.
    /// </summary>
    public static class WEVehicleConsistSubjects
    {
        public static void AddSubjects(
            Entity vehicle,
            ComponentLookup<Controller> controllerLkp,
            BufferLookup<LayoutElement> layoutLkp,
            NativeHashSet<Entity> subjects)
        {
            if (vehicle == Entity.Null) return;

            var lead = vehicle;
            if (controllerLkp.TryGetComponent(vehicle, out var c) && c.m_Controller != Entity.Null)
                lead = c.m_Controller;

            subjects.Add(lead);

            if (!layoutLkp.TryGetBuffer(lead, out var layout))
                return;
            for (int j = 0; j < layout.Length; j++)
            {
                var car = layout[j].m_Vehicle;
                if (car == Entity.Null || car == lead)
                    continue;
                subjects.Add(car);
            }
        }

        public static void EnqueueExactForConsist(
            WEUpdateGroupSystem ug,
            NativeArray<Entity> vehicles,
            ComponentLookup<Controller> controllerLkp,
            BufferLookup<LayoutElement> layoutLkp,
            params uint[] updateGroupIds)
        {
            if (ug == null || updateGroupIds == null || updateGroupIds.Length == 0)
                return;
            if (vehicles.Length == 0)
                return;

            var subjects = new NativeHashSet<Entity>(Math.Max(8, vehicles.Length * 2), Allocator.Temp);
            try
            {
                for (int i = 0; i < vehicles.Length; i++)
                    AddSubjects(vehicles[i], controllerLkp, layoutLkp, subjects);

                foreach (var subject in subjects)
                    ug.EnqueueExact(subject, updateGroupIds);
            }
            finally
            {
                subjects.Dispose();
            }
        }

        /// <summary>
        /// Among Updated vehicles, keep those whose <see cref="Target.m_Target"/> changed vs <see cref="WEPreviousTarget"/>.
        /// Seeds previous on first see (no enqueue). Caller must Dispose the returned list.
        /// </summary>
        public static NativeList<Entity> FilterTargetChanged(EntityManager em, NativeArray<Entity> candidates)
        {
            var changed = new NativeList<Entity>(candidates.Length, Allocator.Temp);
            for (int i = 0; i < candidates.Length; i++)
            {
                var e = candidates[i];
                if (!em.TryGetComponent<Target>(e, out var target))
                    continue;
                var cur = target.m_Target;
                if (!em.TryGetComponent<WEPreviousTarget>(e, out var prev))
                {
                    em.AddComponentData(e, new WEPreviousTarget { Value = cur });
                    continue;
                }
                if (prev.Value == cur)
                    continue;
                em.SetComponentData(e, new WEPreviousTarget { Value = cur });
                changed.Add(e);
            }
            return changed;
        }

        /// <summary>
        /// Among candidates with <see cref="Game.Routes.CurrentRoute"/>, keep those whose route entity changed.
        /// Seeds previous on first see. Caller must Dispose the returned list.
        /// </summary>
        public static NativeList<Entity> FilterCurrentRouteChanged(EntityManager em, NativeArray<Entity> candidates)
        {
            var changed = new NativeList<Entity>(candidates.Length, Allocator.Temp);
            for (int i = 0; i < candidates.Length; i++)
            {
                var e = candidates[i];
                if (!em.TryGetComponent<Game.Routes.CurrentRoute>(e, out var curRoute))
                    continue;
                var cur = curRoute.m_Route;
                if (!em.TryGetComponent<WEPreviousCurrentRoute>(e, out var prev))
                {
                    em.AddComponentData(e, new WEPreviousCurrentRoute { Value = cur });
                    continue;
                }
                if (prev.Value == cur)
                    continue;
                em.SetComponentData(e, new WEPreviousCurrentRoute { Value = cur });
                changed.Add(e);
            }
            return changed;
        }

        /// <summary>
        /// Vehicles that lost <see cref="Game.Routes.CurrentRoute"/> but still carry a previous snapshot (abandon).
        /// Clears the previous component after enqueue listing. Caller must Dispose the returned list.
        /// </summary>
        public static NativeList<Entity> FilterCurrentRouteAbandoned(EntityManager em, NativeArray<Entity> candidates)
        {
            var changed = new NativeList<Entity>(candidates.Length, Allocator.Temp);
            for (int i = 0; i < candidates.Length; i++)
            {
                var e = candidates[i];
                if (em.HasComponent<Game.Routes.CurrentRoute>(e))
                    continue;
                if (!em.HasComponent<WEPreviousCurrentRoute>(e))
                    continue;
                em.RemoveComponent<WEPreviousCurrentRoute>(e);
                changed.Add(e);
            }
            return changed;
        }

        public static ulong HashLayout(DynamicBuffer<LayoutElement> layout)
        {
            unchecked
            {
                ulong h = (ulong)layout.Length + 1uL;
                for (int i = 0; i < layout.Length; i++)
                {
                    var v = layout[i].m_Vehicle;
                    h = h * 397uL ^ (((ulong)(uint)v.Index << 32) | (uint)v.Version);
                }
                return h;
            }
        }

        /// <summary>
        /// Layout owners whose buffer hash changed vs <see cref="WEPreviousLayoutHash"/>.
        /// Seeds on first see. Caller must Dispose the returned list.
        /// </summary>
        public static NativeList<Entity> FilterLayoutHashChanged(EntityManager em, NativeArray<Entity> candidates)
        {
            var changed = new NativeList<Entity>(candidates.Length, Allocator.Temp);
            for (int i = 0; i < candidates.Length; i++)
            {
                var e = candidates[i];
                if (!em.TryGetBuffer<LayoutElement>(e, true, out var layout))
                    continue;
                var hash = HashLayout(layout);
                if (!em.TryGetComponent<WEPreviousLayoutHash>(e, out var prev))
                {
                    em.AddComponentData(e, new WEPreviousLayoutHash { Value = hash });
                    // First buffer appearance is a real consist build — treat as change.
                    changed.Add(e);
                    continue;
                }
                if (prev.Value == hash)
                    continue;
                em.SetComponentData(e, new WEPreviousLayoutHash { Value = hash });
                changed.Add(e);
            }
            return changed;
        }
    }
}
