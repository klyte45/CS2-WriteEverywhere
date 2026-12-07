using Unity.Mathematics;
using UnityEngine;

namespace BelzontWE.Utils
{
    /// <summary>
    /// Geometric 180° / 360° projection volume for WE mesh decals.
    /// Driven by <see cref="WETextDataMaterial.RenderBackface"/>:
    /// false = 180° (front-only slab), true = 360° (centered cube).
    /// </summary>
    public static class WEDecalProjection
    {
        /// <summary>
        /// After <c>scale.xzy</c>, user depth (Z) lands on mesh-local Y — the cube's projection axis
        /// from <see cref="BelzontWE.Commons.Utils.AssetPipeline.KGeometryHelper.DecalCubeFromPlanes"/>.
        /// </summary>
        public const int DepthComponentIndex = 1;

        /// <summary>Linear scale on mesh X/Z so front-only contact face area is 2× (√2 per axis).</summary>
        public static readonly float FrontOnlyContactLinearScale = math.sqrt(2f);

        /// <summary>
        /// Adjusts an already <c>xzy</c>-swizzled decal scale for 180 vs 360 volume.
        /// 360 leaves scale unchanged and offset zero.
        /// 180 halves depth, shifts the pivot so the slab keeps the same front reach
        /// on one side of the placement plane (mesh-local Y), and doubles contact-face area (X×Z).
        /// </summary>
        public static void ApplyVolumeMode(float3 decalScaleXzy, bool renderBackface, out float3 scale, out float3 localOffset)
        {
            scale = decalScaleXzy;
            localOffset = default;
            if (renderBackface)
            {
                return;
            }

            var depth = decalScaleXzy.y;
            scale.x = decalScaleXzy.x * FrontOnlyContactLinearScale;
            scale.y = depth * 0.5f;
            scale.z = decalScaleXzy.z * FrontOnlyContactLinearScale;
            localOffset.y = depth * -0.25f;
        }

        /// <summary>
        /// Local matrix applied after <c>TRS(pos, decalRotation, 1)</c> in place of a bare <c>Scale</c>.
        /// </summary>
        public static Matrix4x4 LocalScaleMatrix(float3 decalScaleXzy, bool renderBackface)
        {
            ApplyVolumeMode(decalScaleXzy, renderBackface, out var scale, out var localOffset);
            return Matrix4x4.TRS((Vector3)localOffset, Quaternion.identity, (Vector3)scale);
        }
    }
}
