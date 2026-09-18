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
    /// Features <c>0x11</c>…<c>0x15</c> are entity-bounded. Feature <c>0x10</c> is mixed:
    /// only <see cref="WEBuiltinUpdateGroups.RouteDestination"/> is E (vehicle domain);
    /// <c>RouteNumber</c> / <c>RouteWaypoints</c> / <c>RouteColor</c> are global.
    /// </summary>
    public static class WEUpdateGroupDomainBinder
    {
        public static bool IsEntityScoped(uint groupId)
        {
            var feature = (groupId >> 8) & 0xFFu;
            if (feature is < 0x10u or > 0x15u) return false;
            // 0x10: only RouteDestination (event 0x03) is entity-scoped (vehicle domain).
            if (feature == 0x10u)
                return (groupId & 0xFFu) == 0x03u;
            return true;
        }

        public static bool IsGlobalScoped(uint groupId) => !IsEntityScoped(groupId);

        public static Entity ResolveDomain(EntityManager em, Entity geometry, uint groupId)
        {
            if (geometry == Entity.Null || !em.Exists(geometry)) return Entity.Null;
            var feature = (groupId >> 8) & 0xFFu;
            return feature switch
            {
                0x10 => ResolveRouteDestinationVehicle(em, geometry),
                0x11 => ResolveVehicle(em, geometry, groupId),
                0x12 => ResolveBuilding(em, geometry),
                0x13 => ResolveCompany(em, geometry),
                0x14 => ResolveRoadNet(em, geometry, groupId),
                0x15 => geometry,
                _ => Entity.Null
            };
        }

        /// <summary>
        /// <see cref="WEBuiltinUpdateGroups.RouteDestination"/> domain is the transport <b>vehicle</b>
        /// (consist lead via <see cref="Controller"/> when present), not the Route entity.
        /// </summary>
        private static Entity ResolveRouteDestinationVehicle(EntityManager em, Entity geometry)
        {
            var probe = PreferControllerVehicle(em, geometry);
            if (IsTransportVehicleProbe(em, probe))
                return probe;

            if (em.TryGetComponent<Owner>(geometry, out var owner) && owner.m_Owner != Entity.Null)
            {
                probe = PreferControllerVehicle(em, owner.m_Owner);
                if (IsTransportVehicleProbe(em, probe))
                    return probe;
            }

            return Entity.Null;
        }

        private static bool IsTransportVehicleProbe(EntityManager em, Entity entity)
            => entity != Entity.Null
               && (em.HasComponent<Target>(entity)
                   || em.HasComponent<Controller>(entity)
                   || em.HasComponent<CurrentRoute>(entity));

        /// <summary>
        /// Resolve a <see cref="Route"/> from vehicle/layout geometry (for <see cref="WEBuiltinUpdateGroups.VehicleAssignedLine"/>).
        /// <see cref="RouteNumber"/> is route payload only — never on vehicles.
        /// </summary>
        private static Entity ResolveRoute(EntityManager em, Entity geometry)
        {
            if (IsRouteEntity(em, geometry))
                return geometry;

            var probe = PreferControllerVehicle(em, geometry);
            if (TryRouteFromVehicleLinks(em, probe, out var fromProbe))
                return fromProbe;

            if (em.TryGetComponent<Owner>(geometry, out var owner) && owner.m_Owner != Entity.Null)
            {
                var parent = PreferControllerVehicle(em, owner.m_Owner);
                if (IsRouteEntity(em, parent))
                    return parent;
                if (TryRouteFromVehicleLinks(em, parent, out var fromParent))
                    return fromParent;
            }

            return Entity.Null;
        }

        private static bool IsRouteEntity(EntityManager em, Entity entity)
            => entity != Entity.Null && em.HasComponent<Route>(entity);

        /// <summary>If <paramref name="entity"/> has <see cref="Controller"/>, probe the lead vehicle instead.</summary>
        private static Entity PreferControllerVehicle(EntityManager em, Entity entity)
        {
            if (entity != Entity.Null
                && em.TryGetComponent<Controller>(entity, out var controller)
                && controller.m_Controller != Entity.Null)
                return controller.m_Controller;
            return entity;
        }

        private static bool TryRouteFromVehicleLinks(EntityManager em, Entity vehicle, out Entity route)
        {
            if (TryRouteFromCurrentRoute(em, vehicle, out route))
                return true;
            if (TryRouteFromTargetOwner(em, vehicle, out route))
                return true;
            route = Entity.Null;
            return false;
        }

        /// <summary>Vanilla vehicle↔line link while assigned (<see cref="CurrentRoute.m_Route"/>).</summary>
        private static bool TryRouteFromCurrentRoute(EntityManager em, Entity entity, out Entity route)
        {
            route = Entity.Null;
            if (!em.TryGetComponent<CurrentRoute>(entity, out var cur) || cur.m_Route == Entity.Null)
                return false;
            if (!IsRouteEntity(em, cur.m_Route))
                return false;
            route = cur.m_Route;
            return true;
        }

        /// <summary>
        /// <c>Target.m_Target</c> → <c>Owner.m_Owner</c> when that owner is a <see cref="Route"/>
        /// (matches <c>WEVehicleFn</c> transport-line number binding).
        /// </summary>
        private static bool TryRouteFromTargetOwner(EntityManager em, Entity entity, out Entity route)
        {
            route = Entity.Null;
            if (!em.TryGetComponent<Target>(entity, out var target) || target.m_Target == Entity.Null)
                return false;
            if (!em.TryGetComponent<Owner>(target.m_Target, out var owner) || owner.m_Owner == Entity.Null)
                return false;
            if (!IsRouteEntity(em, owner.m_Owner))
                return false;
            route = owner.m_Owner;
            return true;
        }

        private static Entity ResolveVehicle(EntityManager em, Entity geometry, uint groupId)
        {
            var vehicle = geometry;
            // Prefer owner when geometry is a child layout of a vehicle.
            if (em.TryGetComponent<Owner>(geometry, out var owner)
                && (em.HasComponent<Controller>(owner.m_Owner) || em.HasComponent<Target>(owner.m_Owner)))
                vehicle = owner.m_Owner;

            var eventId = groupId & 0xFFu;

            // Consist + assigned line: domain is the consist lead (CurrentRoute / LayoutElement live there).
            if (eventId is 0x03u or 0x04u)
                return PreferControllerVehicle(em, vehicle);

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
