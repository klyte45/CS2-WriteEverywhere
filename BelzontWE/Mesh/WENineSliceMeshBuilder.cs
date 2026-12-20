using Unity.Mathematics;
using UnityEngine;

namespace BelzontWE
{
    public static class WENineSliceMeshBuilder
    {
        public readonly struct BuildResult
        {
            public readonly Vector3[] Vertices;
            public readonly Vector2[] Uv;
            public readonly int[] Triangles;
            public readonly float2 SizeMetersUnscaled;

            public BuildResult(Vector3[] vertices, Vector2[] uv, int[] triangles, float2 sizeMetersUnscaled)
            {
                Vertices = vertices;
                Uv = uv;
                Triangles = triangles;
                SizeMetersUnscaled = sizeMetersUnscaled;
            }
        }

        /// <summary>
        /// World size factors from node transform effective scale (same rules as post-render bake).
        /// </summary>
        public static float2 ComputeBakeScale(in WETextDataTransform transform, float spriteAspectProportion)
        {
            var bakeScale = transform.GetEffectiveScale(WESimulationTextType.NineSlice).xy;
            if (transform.useAbsoluteSizeEditing && spriteAspectProportion > 0f)
                bakeScale.x /= spriteAspectProportion;
            return bakeScale;
        }

        /// <summary>
        /// Builds a 4×4 nine-slice plane matching <see cref="WERenderingHelper"/> image UVs (U inverted).
        /// Corner spans stay <c>borderPx / ppm</c> meters after the node scale is applied.
        /// </summary>
        public static BuildResult Build(
            float2 spritePixelSize,
            float2 uvMin,
            float2 uvMax,
            ushort4 bordersPx,
            float pixelsPerMeter,
            float2 scaleMeters)
        {
            var ppm = pixelsPerMeter > 0f && !float.IsNaN(pixelsPerMeter) ? math.max(pixelsPerMeter, 1f) : 256f;
            var spriteW = math.max(spritePixelSize.x, 1f);
            var spriteH = math.max(spritePixelSize.y, 1f);
            var proportion = spriteW / spriteH;

            var left = (float)bordersPx.x;
            var right = (float)bordersPx.y;
            var top = (float)bordersPx.z;
            var bottom = (float)bordersPx.w;
            if (left + right > spriteW)
            {
                left *= 0.5f;
                right *= 0.5f;
            }
            if (top + bottom > spriteH)
            {
                top *= 0.5f;
                bottom *= 0.5f;
            }

            var sx = math.max(math.abs(scaleMeters.x), 1e-5f);
            var sy = math.max(math.abs(scaleMeters.y), 1e-5f);
            var cL = left / ppm;
            var cR = right / ppm;
            var cT = top / ppm;
            var cB = bottom / ppm;

            var x0 = -0.5f * proportion;
            var x3 = 0.5f * proportion;
            var y0 = -0.5f;
            var y3 = 0.5f;
            var x1 = x0 + cL / sx;
            var x2 = x3 - cR / sx;
            var y1 = y0 + cB / sy;
            var y2 = y3 - cT / sy;
            if (x1 > x2)
            {
                var mid = (x0 + x3) * 0.5f;
                x1 = x2 = mid;
            }
            if (y1 > y2)
            {
                var mid = (y0 + y3) * 0.5f;
                y1 = y2 = mid;
            }

            var uL = left / spriteW;
            var uR = right / spriteW;
            var vB = bottom / spriteH;
            var vT = top / spriteH;
            var uvW = uvMax.x - uvMin.x;
            var uvH = uvMax.y - uvMin.y;
            // Image BRI UVs: left uses uvMax.x, right uses uvMin.x
            var u0 = uvMax.x;
            var u1 = uvMax.x - uL * uvW;
            var u2 = uvMin.x + uR * uvW;
            var u3 = uvMin.x;
            var v0 = uvMin.y;
            var v1 = uvMin.y + vB * uvH;
            var v2 = uvMax.y - vT * uvH;
            var v3 = uvMax.y;

            float[] xs = [x0, x1, x2, x3];
            float[] ys = [y0, y1, y2, y3];
            float[] us = [u0, u1, u2, u3];
            float[] vs = [v0, v1, v2, v3];

            var vertices = new Vector3[16];
            var uv = new Vector2[16];
            for (int row = 0; row < 4; row++)
            {
                for (int col = 0; col < 4; col++)
                {
                    var i = row * 4 + col;
                    vertices[i] = new Vector3(xs[col], ys[row], 0f);
                    uv[i] = new Vector2(us[col], vs[row]);
                }
            }

            var triangles = new int[9 * 6];
            var t = 0;
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    var i0 = row * 4 + col;
                    var i1 = i0 + 1;
                    var i2 = i0 + 4;
                    var i3 = i2 + 1;
                    // Match Image kTriangleIndices (BL, BR, TL / BR, TR, TL) so the front faces +Z.
                    triangles[t++] = i0;
                    triangles[t++] = i1;
                    triangles[t++] = i2;
                    triangles[t++] = i1;
                    triangles[t++] = i3;
                    triangles[t++] = i2;
                }
            }

            return new BuildResult(vertices, uv, triangles, new float2(proportion, 1f));
        }
    }
}
