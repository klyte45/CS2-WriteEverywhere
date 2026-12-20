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

        [WEFormula(typeof(float4), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.NeverUpdating])] public static float4 ToFloat4(int4 v) => v;
        [WEFormula(typeof(int4), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.NeverUpdating])] public static int4 ToInt4(float4 v) => (int4)v;
        [WEFormula(typeof(int4), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.NeverUpdating])] public static int4 ToInt4(float x, float y, float z, float w) => new((int)x, (int)y, (int)z, (int)w);
        [WEFormula(typeof(float4), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.NeverUpdating])] public static float4 ToFloat4(float x, float y, float z, float w) => new(x, y, z, w);

        [WEFormula(typeof(ushort4), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.NeverUpdating])]
        public static ushort4 ToUShort4(int4 v) => new(ClampUShort(v.x), ClampUShort(v.y), ClampUShort(v.z), ClampUShort(v.w));

        [WEFormula(typeof(int4), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.NeverUpdating])]
        public static int4 ToInt4(ushort4 v) => new(v.x, v.y, v.z, v.w);

        [WEFormula(typeof(float4), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.NeverUpdating])]
        public static float4 ToFloat4(ushort4 v) => new(v.x, v.y, v.z, v.w);

        [WEFormula(typeof(ushort4), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.NeverUpdating])]
        public static ushort4 ToUShort4(float4 v) => new(ClampUShort(v.x), ClampUShort(v.y), ClampUShort(v.z), ClampUShort(v.w));

        [WEFormula(typeof(ushort4), RequiredUpdateGroups = [(uint)WEBuiltinUpdateGroups.NeverUpdating])]
        public static ushort4 ToUShort4(float x, float y, float z, float w) => new(ClampUShort(x), ClampUShort(y), ClampUShort(z), ClampUShort(w));

        private static ushort ClampUShort(int v) => (ushort)math.clamp(v, 0, ushort.MaxValue);
        private static ushort ClampUShort(float v) => (ushort)math.clamp((int)math.round(v), 0, ushort.MaxValue);
    }

}
