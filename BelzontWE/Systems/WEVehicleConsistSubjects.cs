using Game.Vehicles;
using System;
using Unity.Collections;
using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// Consist fan-out for vehicle E update groups.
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

        public static ulong HashLayout(DynamicBuffer<LayoutElement> layout)
            => WEVehicleObserverJobs.HashLayout(in layout);
    }
}