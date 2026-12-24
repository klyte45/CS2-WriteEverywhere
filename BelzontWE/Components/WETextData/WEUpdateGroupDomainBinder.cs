namespace BelzontWE
{
    /// <summary>
    /// Catalog scope helpers for WE builtin update groups.
    /// Mixed bands:
    /// <c>0x10</c> — only <see cref="WEBuiltinUpdateGroups.RouteDestination"/> is E;
    /// <c>0x11</c> — <see cref="WEBuiltinUpdateGroups.VehicleIdentity"/> is G (never changes individually);
    /// <c>0x12</c> — only <see cref="WEBuiltinUpdateGroups.BuildingMainRenter"/> is E;
    /// <c>0x13</c> — all G (slow global band for <see cref="WEBuiltinUpdateGroups.CompanyTradeCost"/>).
    /// Features <c>0x14</c>, <c>0x15</c> are entity-bounded.
    /// Entity unfreeze matches formulae geometry host (<see cref="WEFormulaeGeometryResolve"/>), not raw <see cref="WETextDataMain.TargetEntity"/>.
    /// </summary>
    public static class WEUpdateGroupDomainBinder
    {
        public static bool IsEntityScoped(uint groupId)
        {
            var feature = (groupId >> 8) & 0xFFu;
            var eventId = groupId & 0xFFu;
            return feature switch
            {
                // 0x10: only RouteDestination (event 0x03).
                0x10u => eventId == 0x03u,
                // 0x11: VehicleIdentity (0x02) is G; Target / Consist / AssignedLine are E.
                0x11u => eventId is not 0x02u,
                // 0x12: only BuildingMainRenter (event 0x02); BuildingAddress is G.
                0x12u => eventId == 0x02u,
                // 0x13: CompanyTradeCost is global (slow band observer).
                0x13u => false,
                0x14u or 0x15u => true,
                _ => false,
            };
        }

        public static bool IsGlobalScoped(uint groupId) => !IsEntityScoped(groupId);
    }
}
