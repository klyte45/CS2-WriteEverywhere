using Unity.Mathematics;

namespace BelzontWE.Builtin
{
    [WEBuiltinFunction(WEFormulaCategoryI18n.Vectors)]
    public class WEVectorsFn
    {
        [WEFormula(typeof(float3), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.NeverUpdating])] public static float3 ToX00(float f) => new(f, 0, 0);
        [WEFormula(typeof(float3), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.NeverUpdating])] public static float3 ToX11(float f) => new(f, 1, 1);
        [WEFormula(typeof(int3), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.NeverUpdating])] public static int3 ToInt3(float3 f) => (int3)f;
        [WEFormula(typeof(float3), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.NeverUpdating])] public static float3 ToFloat3(int3 f) => f;
    }

}
