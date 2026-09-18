using Unity.Entities;

namespace BelzontWE
{
    /// <summary>
    /// Runtime snapshot of <see cref="Game.Routes.CurrentRoute.m_Route"/> for precise change detection.
    /// Non-serializable — also retained briefly after <c>CurrentRoute</c> removal to detect abandon.
    /// </summary>
    public struct WEPreviousCurrentRoute : IComponentData
    {
        public Entity Value;
    }
}
