using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// Runtime hash of the <see cref="Game.Vehicles.LayoutElement"/> buffer on a consist lead.
    /// Non-serializable — Enqueue <see cref="WEBuiltinUpdateGroups.VehicleConsist"/> only when the hash changes.
    /// </summary>
    public struct WEPreviousLayoutHash : IComponentData
    {
        public ulong Value;
    }
}
