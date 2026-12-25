using Colossal.Entities;
using Game.Rendering;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace BelzontWE.Utils
{
    /// <summary>
    /// Host geometry TRS helpers. Layout trees stay in host-local space; world TRS is applied
    /// only when building a matrix for the renderer / lights / picker (avoids nesting large
    /// absolute positions through offset chains on huge maps).
    /// </summary>
    public static class WEGeometryTransformUtils
    {
        /// <summary>
        /// Above this |translation| (metres), float32 ULP is large enough that
        /// <c>largeT + smallOffset</c> in a float 4x4 multiply drops host-local offsets.
        /// </summary>
        public const float LargeWorldTranslationThreshold = 16384f;

        /// <summary>
        /// Prefer <see cref="InterpolatedTransform"/> when present (smooth movable visuals);
        /// otherwise use simulation <see cref="Game.Objects.Transform"/>.
        /// </summary>
        public static bool TryGetHostWorldMatrix(EntityManager entityManager, Entity geometryEntity, out Matrix4x4 worldMatrix)
        {
            if (entityManager.HasComponent<InterpolatedTransform>(geometryEntity))
            {
                var interpolated = entityManager.GetComponentData<InterpolatedTransform>(geometryEntity);
                worldMatrix = Matrix4x4.TRS(interpolated.m_Position, interpolated.m_Rotation, Vector3.one);
                return true;
            }

            if (entityManager.TryGetComponent(geometryEntity, out Game.Objects.Transform transform))
            {
                worldMatrix = Matrix4x4.TRS(transform.m_Position, transform.m_Rotation, Vector3.one);
                return true;
            }

            worldMatrix = Matrix4x4.identity;
            return false;
        }

        /// <summary>
        /// Ephemeral world matrix for draw/light/picker: <c>hostWorld * hostLocalTree</c>.
        /// Does not mutate the stored local tree. Uses double composition when the host
        /// translation is large so small layout offsets are not erased before the float cast.
        /// </summary>
        public static Matrix4x4 ResolveDrawMatrix(EntityManager entityManager, Entity geometryEntity, Matrix4x4 hostLocalMatrix)
        {
            if (!TryGetHostWorldMatrix(entityManager, geometryEntity, out var worldMatrix))
            {
                return hostLocalMatrix;
            }

            return MultiplyAffine(worldMatrix, hostLocalMatrix);
        }

        /// <summary>
        /// Ephemeral world matrix for spawn/jobs: <c>hostWorld * hostLocalTree</c> using ECS lookups.
        /// </summary>
        public static Matrix4x4 ResolveDrawMatrix(
            Entity geometryEntity,
            Matrix4x4 hostLocalMatrix,
            ComponentLookup<Game.Objects.Transform> gameTransform,
            ComponentLookup<InterpolatedTransform> interpolated,
            EntityStorageInfoLookup entityLookup)
        {
            if (!TryGetHostWorldMatrix(geometryEntity, gameTransform, interpolated, entityLookup, out var worldMatrix))
            {
                return hostLocalMatrix;
            }

            return MultiplyAffine(worldMatrix, hostLocalMatrix);
        }

        public static bool TryGetHostWorldMatrix(
            Entity geometryEntity,
            ComponentLookup<Game.Objects.Transform> gameTransform,
            ComponentLookup<InterpolatedTransform> interpolated,
            EntityStorageInfoLookup entityLookup,
            out Matrix4x4 worldMatrix)
        {
            if (geometryEntity != Entity.Null
                && entityLookup.Exists(geometryEntity)
                && interpolated.HasComponent(geometryEntity))
            {
                var it = interpolated[geometryEntity];
                worldMatrix = Matrix4x4.TRS(it.m_Position, it.m_Rotation, Vector3.one);
                return true;
            }

            if (geometryEntity != Entity.Null
                && entityLookup.Exists(geometryEntity)
                && gameTransform.TryGetComponent(geometryEntity, out var transform))
            {
                worldMatrix = Matrix4x4.TRS(transform.m_Position, transform.m_Rotation, Vector3.one);
                return true;
            }

            worldMatrix = Matrix4x4.identity;
            return false;
        }

        public static void DecomposePositionRotation(Matrix4x4 worldMatrix, out float3 worldPosition, out quaternion worldRotation)
        {
            var col = worldMatrix.GetColumn(3);
            worldPosition = new float3(col.x, col.y, col.z);
            worldRotation = worldMatrix.rotation;
        }

        /// <summary>
        /// Affine 4x4 product. When either matrix translation has a component at/above
        /// <see cref="LargeWorldTranslationThreshold"/>, multiplies in <see cref="double4x4"/>
        /// then casts back so <c>R*small + largeT</c> keeps host-relative offsets.
        /// </summary>
        public static Matrix4x4 MultiplyAffine(Matrix4x4 left, Matrix4x4 right)
        {
            if (HasLargeTranslation(left) || HasLargeTranslation(right))
            {
                return MultiplyAffineDouble(left, right);
            }

            return MultiplyAffineFloat(left, right);
        }

        /// <summary>
        /// <c>left * right</c> when <paramref name="right"/> is a host-local offset (decal cube
        /// translate×scale, etc.) whose translation stays below <see cref="LargeWorldTranslationThreshold"/>.
        /// Skips <see cref="HasLargeTranslation"/> on <paramref name="right"/>; pass a hoisted
        /// <paramref name="leftHasLargeTranslation"/> from the caller.
        /// </summary>
        public static Matrix4x4 MultiplyAffineWithLocalOffset(
            Matrix4x4 left,
            Matrix4x4 right,
            bool leftHasLargeTranslation)
        {
            return leftHasLargeTranslation
                ? MultiplyAffineDouble(left, right)
                : MultiplyAffineFloat(left, right);
        }

        public static bool HasLargeTranslation(in Matrix4x4 matrix)
            => math.abs(matrix.m03) >= LargeWorldTranslationThreshold
            || math.abs(matrix.m13) >= LargeWorldTranslationThreshold
            || math.abs(matrix.m23) >= LargeWorldTranslationThreshold;

        private static Matrix4x4 MultiplyAffineFloat(Matrix4x4 left, Matrix4x4 right)
            => ToMatrix4x4(math.mul(ToFloat4x4(left), ToFloat4x4(right)));

        private static Matrix4x4 MultiplyAffineDouble(Matrix4x4 left, Matrix4x4 right)
            => ToMatrix4x4(math.mul(ToDouble4x4(left), ToDouble4x4(right)));

        private static float4x4 ToFloat4x4(Matrix4x4 m) => new(
            new float4(m.m00, m.m10, m.m20, m.m30),
            new float4(m.m01, m.m11, m.m21, m.m31),
            new float4(m.m02, m.m12, m.m22, m.m32),
            new float4(m.m03, m.m13, m.m23, m.m33));

        private static double4x4 ToDouble4x4(Matrix4x4 m) => new(
            new double4(m.m00, m.m10, m.m20, m.m30),
            new double4(m.m01, m.m11, m.m21, m.m31),
            new double4(m.m02, m.m12, m.m22, m.m32),
            new double4(m.m03, m.m13, m.m23, m.m33));

        private static Matrix4x4 ToMatrix4x4(float4x4 m) => new Matrix4x4(
            new Vector4(m.c0.x, m.c0.y, m.c0.z, m.c0.w),
            new Vector4(m.c1.x, m.c1.y, m.c1.z, m.c1.w),
            new Vector4(m.c2.x, m.c2.y, m.c2.z, m.c2.w),
            new Vector4(m.c3.x, m.c3.y, m.c3.z, m.c3.w));

        private static Matrix4x4 ToMatrix4x4(double4x4 m)
        {
            var result = new Matrix4x4();
            result.m00 = (float)m.c0.x; result.m10 = (float)m.c0.y; result.m20 = (float)m.c0.z; result.m30 = (float)m.c0.w;
            result.m01 = (float)m.c1.x; result.m11 = (float)m.c1.y; result.m21 = (float)m.c1.z; result.m31 = (float)m.c1.w;
            result.m02 = (float)m.c2.x; result.m12 = (float)m.c2.y; result.m22 = (float)m.c2.z; result.m32 = (float)m.c2.w;
            result.m03 = (float)m.c3.x; result.m13 = (float)m.c3.y; result.m23 = (float)m.c3.z; result.m33 = (float)m.c3.w;
            return result;
        }
    }
}
