using Game;
using Game.Buildings;
using Game.Common;
using Game.Objects;
using Game.Rendering;
using Game.Routes;
using Game.Tools;
using Game.Vehicles;
using Unity.Collections;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// FNMAP-obs-0x15: after <see cref="MeshColorSystem"/>, entity
    /// <see cref="WEBuiltinUpdateGroups.MeshColorChannels"/> for meshed subjects
    /// (direct Updated/BatchesUpdated + RentersUpdated / ColorUpdated fan-out).
    /// </summary>
    public partial class WEMeshColorChannelsObserverSystem : GameSystemBase
    {
        private EntityQuery m_directMeshColor;
        private EntityQuery m_rentersUpdated;
        private EntityQuery m_colorUpdated;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_directMeshColor = GetEntityQuery(new EntityQueryDesc
            {
                All = new[]
                {
                    ComponentType.ReadOnly<MeshColor>(),
                },
                Any = new[]
                {
                    ComponentType.ReadOnly<Updated>(),
                    ComponentType.ReadOnly<BatchesUpdated>(),
                },
                None = new[]
                {
                    ComponentType.ReadOnly<Deleted>(),
                    ComponentType.ReadOnly<Temp>(),
                },
            });
            m_rentersUpdated = GetEntityQuery(
                ComponentType.ReadOnly<Event>(),
                ComponentType.ReadOnly<RentersUpdated>());
            m_colorUpdated = GetEntityQuery(
                ComponentType.ReadOnly<Event>(),
                ComponentType.ReadOnly<ColorUpdated>());
            RequireAnyForUpdate(m_directMeshColor, m_rentersUpdated, m_colorUpdated);
        }

        protected override void OnUpdate()
        {
            var ug = WEUpdateGroupSystem.Instance;
            if (ug == null) return;

            // MeshColorSystem schedules RW MeshColor jobs and does not Complete;
            // UpdateAfter only orders OnUpdate — sync before RO buffer walks / HasBuffer.
            EntityManager.CompleteAllTrackedJobs();

            var meshLkp = GetBufferLookup<MeshColor>(true);
            var subLkp = GetBufferLookup<SubObject>(true);
            var routeVehicleLkp = GetBufferLookup<RouteVehicle>(true);
            var layoutLkp = GetBufferLookup<LayoutElement>(true);
            var subjects = new NativeHashSet<Entity>(32, Allocator.Temp);
            try
            {
                if (!m_directMeshColor.IsEmptyIgnoreFilter)
                {
                    var ents = m_directMeshColor.ToEntityArray(Allocator.Temp);
                    try
                    {
                        for (int i = 0; i < ents.Length; i++)
                            subjects.Add(ents[i]);
                    }
                    finally
                    {
                        ents.Dispose();
                    }
                }

                if (!m_rentersUpdated.IsEmptyIgnoreFilter)
                {
                    var events = m_rentersUpdated.ToComponentDataArray<RentersUpdated>(Allocator.Temp);
                    try
                    {
                        for (int i = 0; i < events.Length; i++)
                            AddMeshedWithSubObjects(events[i].m_Property, meshLkp, subLkp, subjects);
                    }
                    finally
                    {
                        events.Dispose();
                    }
                }

                if (!m_colorUpdated.IsEmptyIgnoreFilter)
                {
                    var events = m_colorUpdated.ToComponentDataArray<ColorUpdated>(Allocator.Temp);
                    try
                    {
                        for (int i = 0; i < events.Length; i++)
                            AddRouteVehicles(events[i].m_Route, meshLkp, routeVehicleLkp, layoutLkp, subjects);
                    }
                    finally
                    {
                        events.Dispose();
                    }
                }

                foreach (var subject in subjects)
                    ug.EnqueueExact(subject, (uint)WEBuiltinUpdateGroups.MeshColorChannels);
            }
            finally
            {
                subjects.Dispose();
            }
        }

        private static void AddMeshedWithSubObjects(
            Entity owner,
            BufferLookup<MeshColor> meshLkp,
            BufferLookup<SubObject> subLkp,
            NativeHashSet<Entity> subjects)
        {
            if (owner == Entity.Null) return;
            if (meshLkp.HasBuffer(owner))
                subjects.Add(owner);
            if (!subLkp.TryGetBuffer(owner, out var subs))
                return;
            for (int i = 0; i < subs.Length; i++)
            {
                var sub = subs[i].m_SubObject;
                if (sub != Entity.Null && meshLkp.HasBuffer(sub))
                    subjects.Add(sub);
            }
        }

        private static void AddRouteVehicles(
            Entity route,
            BufferLookup<MeshColor> meshLkp,
            BufferLookup<RouteVehicle> routeVehicleLkp,
            BufferLookup<LayoutElement> layoutLkp,
            NativeHashSet<Entity> subjects)
        {
            if (route == Entity.Null || !routeVehicleLkp.TryGetBuffer(route, out var vehicles))
                return;
            for (int i = 0; i < vehicles.Length; i++)
            {
                var vehicle = vehicles[i].m_Vehicle;
                if (vehicle == Entity.Null) continue;
                if (meshLkp.HasBuffer(vehicle))
                    subjects.Add(vehicle);
                if (!layoutLkp.TryGetBuffer(vehicle, out var layout))
                    continue;
                for (int c = 0; c < layout.Length; c++)
                {
                    var car = layout[c].m_Vehicle;
                    if (car != Entity.Null && meshLkp.HasBuffer(car))
                        subjects.Add(car);
                }
            }
        }

        // SPECIAL CASE: Updated / BatchesUpdated / Event are one-frame — must not use band ≥ 2.
        public override int GetUpdateInterval(SystemUpdatePhase phase) => 1;
    }
}
