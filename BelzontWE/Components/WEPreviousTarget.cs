using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// Runtime snapshot of <see cref="Game.Common.Target.m_Target"/> for precise change detection.
    /// Non-serializable — seeds on first see, then Enqueue only when the entity value changes.
    /// </summary>
    public struct WEPreviousTarget : IComponentData
    {
        public Entity Value;
    }
}
