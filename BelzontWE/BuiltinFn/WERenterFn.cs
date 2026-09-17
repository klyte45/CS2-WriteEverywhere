using Colossal.Entities;
using Game.Companies;
using System.Collections.Generic;
using Unity.Entities;

namespace BelzontWE.Builtin
{
    [WEBuiltinFunction(WEFormulaCategoryI18n.Renter)]
    public class WERenterFn
    {
        [WEFormula(typeof(TradeCost), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.CompanyTradeCost])]
        public static TradeCost GetTradeCost(Entity reference, Dictionary<string, string> vars) => vars.TryGetValue("_tradeCost#", out var tradeCostIdx)
            && ushort.TryParse(tradeCostIdx, out var tradeIdxUint)
            && World.DefaultGameObjectInjectionWorld.EntityManager.TryGetBuffer<TradeCost>(reference, true, out var costs) && costs.Length > 0 && costs.Length > tradeIdxUint ? costs[tradeIdxUint] : default;
        [WEFormula(typeof(TradeCost), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.CompanyTradeCost])]
        public static TradeCost GetTradeCost0(Entity reference) => World.DefaultGameObjectInjectionWorld.EntityManager.TryGetBuffer<TradeCost>(reference, true, out var costs) && costs.Length > 0 ? costs[0] : default;
        [WEFormula(typeof(TradeCost), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.CompanyTradeCost])]
        public static TradeCost GetTradeCost1(Entity reference) => World.DefaultGameObjectInjectionWorld.EntityManager.TryGetBuffer<TradeCost>(reference, true, out var costs) && costs.Length > 1 ? costs[1] : default;
        [WEFormula(typeof(TradeCost), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.CompanyTradeCost])]
        public static TradeCost GetTradeCost2(Entity reference) => World.DefaultGameObjectInjectionWorld.EntityManager.TryGetBuffer<TradeCost>(reference, true, out var costs) && costs.Length > 2 ? costs[2] : default;
        [WEFormula(typeof(TradeCost), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.CompanyTradeCost])]
        public static TradeCost GetTradeCost3(Entity reference) => World.DefaultGameObjectInjectionWorld.EntityManager.TryGetBuffer<TradeCost>(reference, true, out var costs) && costs.Length > 3 ? costs[3] : default;
        [WEFormula(typeof(TradeCost), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.CompanyTradeCost])]
        public static TradeCost GetTradeCost4(Entity reference) => World.DefaultGameObjectInjectionWorld.EntityManager.TryGetBuffer<TradeCost>(reference, true, out var costs) && costs.Length > 4 ? costs[4] : default;
    }
}