using Colossal.Entities;
using Game.Common;
using Game.Net;
using Game.Routes;
using Game.Vehicles;
using Unity.Entities;
using Target = Game.Common.Target;

namespace BelzontWE
{
    /// <summary>
    /// Resolves domain entities for entity-scoped WE builtin update groups at freeze time (FNMAP-03).
    /// Feature bands <c>0x10</c>…<c>0x15</c> are entity-bounded; others are global.
    /// </summary>
    public static class WEUpdateGroupDomainBinder
    {
        public static bool IsEntityScoped(uint groupId)
        {
            var feature = (groupId >> 8) & 0xFFu;
            return feature is >= 0x10u and <= 0x15u;
        }

        public static bool IsGlobalScoped(uint groupId) => !IsEntityScoped(groupId);

        public static Entity ResolveDomain(EntityManager em, Entity geometry, uint groupId)
        {
            if (geometry == Entity.Null || !em.Exists(geometry)) return Entity.Null;
            var feature = (groupId >> 8) & 0xFFu;
            return feature switch
            {
                0x10 => ResolveRoute(em, geometry),
                0x11 => ResolveVehicle(em, geometry, groupId),
                0x12 => ResolveBuilding(em, geometry),
                0x13 => ResolveCompany(em, geometry),
                0x14 => ResolveRoadNet(em, geometry, groupId),
                0x15 => geometry,
                _ => Entity.Null
            };
        }

        private static Entity ResolveRoute(EntityManager em, Entity geometry)
        {
            if (em.HasComponent<RouteNumber>(geometry))
                return geometry;

            if (em.TryGetComponent<Target>(geometry, out var target) && target.m_Target != Entity.Null
                && em.TryGetComponent<Owner>(target.m_Target, out var ownerRoute)
                && ownerRoute.m_Owner != Entity.Null)
                return ownerRoute.m_Owner;

            if (em.TryGetComponent<Owner>(geometry, out var owner) && owner.m_Owner != Entity.Null)
            {
                if (em.HasComponent<RouteNumber>(owner.m_Owner))
                    return owner.m_Owner;
                if (em.TryGetComponent<Target>(owner.m_Owner, out var t2) && t2.m_Target != Entity.Null
                    && em.TryGetComponent<Owner>(t2.m_Target, out var or2))
                    return or2.m_Owner;
            }

            return Entity.Null;
        }

        private static Entity ResolveVehicle(EntityManager em, Entity geometry, uint groupId)
        {
            var vehicle = geometry;
            // Prefer owner when geometry is a child layout of a vehicle.
            if (em.TryGetComponent<Owner>(geometry, out var owner)
                && (em.HasComponent<Controller>(owner.m_Owner) || em.HasComponent<Target>(owner.m_Owner)))
                vehicle = owner.m_Owner;

            var eventId = groupId & 0xFFu;

            // VehicleAssignedLine domain is the route (via Target→Owner).
            if (eventId == 0x04u)
                return ResolveRoute(em, vehicle);

            // Consist-wide events prefer Controller when present.
            if (eventId == 0x03u
                && em.TryGetComponent<Controller>(vehicle, out var controller)
                && controller.m_Controller != Entity.Null)
                return controller.m_Controller;

            return vehicle;
        }

        private static Entity ResolveBuilding(EntityManager em, Entity geometry)
        {
            if (em.HasComponent<Game.Buildings.Building>(geometry))
                return geometry;
            if (em.TryGetComponent<Owner>(geometry, out var owner) && em.HasComponent<Game.Buildings.Building>(owner.m_Owner))
                return owner.m_Owner;
            return geometry;
        }

        private static Entity ResolveCompany(EntityManager em, Entity geometry)
        {
            if (em.HasBuffer<Game.Companies.TradeCost>(geometry))
                return geometry;
            if (em.TryGetBuffer<Game.Buildings.Renter>(geometry, true, out var renters) && renters.Length > 0
                && renters[0].m_Renter != Entity.Null)
                return renters[0].m_Renter;
            return geometry;
        }

        private static Entity ResolveRoadNet(EntityManager em, Entity geometry, uint groupId)
        {
            var eventId = groupId & 0xFFu;
            // RoadAggregation → Aggregated edge / self
            if (eventId == 0x02u)
            {
                if (em.TryGetComponent<Aggregated>(geometry, out _))
                    return geometry;
                if (em.TryGetComponent<Owner>(geometry, out var owner)
                    && em.TryGetComponent<Aggregated>(owner.m_Owner, out _))
                    return owner.m_Owner;
                return geometry;
            }

            // Node extra / attached parent: Owner net node when present
            if (em.TryGetComponent<Owner>(geometry, out var o) && o.m_Owner != Entity.Null)
                return o.m_Owner;
            return geometry;
        }
    }
}
