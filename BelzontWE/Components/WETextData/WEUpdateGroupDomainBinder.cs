namespace BelzontWE
{
    /// <summary>
    /// Catalog scope helpers for WE builtin update groups.
    /// Features <c>0x11</c>…<c>0x15</c> are entity-bounded. Feature <c>0x10</c> is mixed:
    /// only <see cref="WEBuiltinUpdateGroups.RouteDestination"/> is E;
    /// <c>RouteNumber</c> / <c>RouteWaypoints</c> / <c>RouteColor</c> are global.
    /// Entity thaw matches <see cref="WETextDataMain.TargetEntity"/> (layout owner), not a domain buffer.
    /// </summary>
    public static class WEUpdateGroupDomainBinder
    {
        public static bool IsEntityScoped(uint groupId)
        {
            var feature = (groupId >> 8) & 0xFFu;
            if (feature is < 0x10u or > 0x15u) return false;
            // 0x10: only RouteDestination (event 0x03) is entity-scoped.
            if (feature == 0x10u)
                return (groupId & 0xFFu) == 0x03u;
            return true;
        }

        public static bool IsGlobalScoped(uint groupId) => !IsEntityScoped(groupId);
    }
}
