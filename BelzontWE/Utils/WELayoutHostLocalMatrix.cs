using BelzontWE.Utils;
using Game.Prefabs;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace BelzontWE
{
    public struct WELayoutMatrixLookups
    {
        public BufferLookup<WESubTextRef> SubTextRef;
        public BufferLookup<WETemplateUpdater> TemplateUpdater;
        public BufferLookup<WESubObject> SubObject;
        public ComponentLookup<WETextDataMain> Main;
        public ComponentLookup<WETextDataMesh> Mesh;
        public ComponentLookup<WETextDataTransform> Transform;
        public ComponentLookup<WETextDataMaterial> Material;
        public ComponentLookup<WETemplateForPrefab> TemplateForPrefab;
        public ComponentLookup<PrefabRef> PrefabRef;
        public ComponentLookup<ObjectGeometryData> ObjGeom;
        public EntityStorageInfoLookup EntityLookup;

        public static WELayoutMatrixLookups FromSystem(ComponentSystemBase system)
        {
            return new WELayoutMatrixLookups
            {
                SubTextRef = system.GetBufferLookup<WESubTextRef>(true),
                TemplateUpdater = system.GetBufferLookup<WETemplateUpdater>(true),
                SubObject = system.GetBufferLookup<WESubObject>(true),
                Main = system.GetComponentLookup<WETextDataMain>(true),
                Mesh = system.GetComponentLookup<WETextDataMesh>(true),
                Transform = system.GetComponentLookup<WETextDataTransform>(true),
                Material = system.GetComponentLookup<WETextDataMaterial>(true),
                TemplateForPrefab = system.GetComponentLookup<WETemplateForPrefab>(true),
                PrefabRef = system.GetComponentLookup<PrefabRef>(true),
                ObjGeom = system.GetComponentLookup<ObjectGeometryData>(true),
                EntityLookup = system.GetEntityStorageInfoLookup(),
            };
        }

    }

    /// <summary>
    /// Host-local layout matrix at a text node (parity with WEPreCullingSystem.DrawTree prevMatrix chain).
    /// </summary>
    public static class WELayoutHostLocalMatrix
    {
        private const int MaxDepth = 16;

        public static bool TryComputeHostLocalMatrix(
            in WELayoutMatrixLookups lk,
            Entity geometryEntity,
            Entity textEntity,
            out Matrix4x4 hostLocalMatrix)
        {
            hostLocalMatrix = Matrix4x4.identity;
            if (!lk.EntityLookup.Exists(geometryEntity) || !lk.EntityLookup.Exists(textEntity))
                return false;

            CollectRoots(lk, geometryEntity, out var roots);
            for (int i = 0; i < roots.Count; i++)
            {
                if (Walk(lk, roots[i], Matrix4x4.identity, textEntity, false, 0, out hostLocalMatrix))
                    return true;
            }

            hostLocalMatrix = Matrix4x4.identity;
            return false;
        }

        private static void CollectRoots(in WELayoutMatrixLookups lk, Entity geometryEntity, out List<Entity> roots)
        {
            roots = new List<Entity>(4);
            if (lk.TemplateForPrefab.TryGetComponent(geometryEntity, out var prefabLayout)
                && prefabLayout.childEntity != Entity.Null)
            {
                roots.Add(prefabLayout.childEntity);
            }

            if (lk.SubTextRef.TryGetBuffer(geometryEntity, out var hostSubs))
            {
                for (int j = 0; j < hostSubs.Length; j++)
                    roots.Add(hostSubs[j].m_weTextData);
            }
        }

        private static bool Walk(
            in WELayoutMatrixLookups lk,
            Entity nextEntity,
            Matrix4x4 prevMatrix,
            Entity targetEntity,
            bool parentIsPlaceholder,
            int depth,
            out Matrix4x4 targetMatrix)
        {
            targetMatrix = Matrix4x4.identity;
            if (depth >= MaxDepth || !lk.EntityLookup.Exists(nextEntity))
                return false;
            if (!lk.Main.HasComponent(nextEntity) || !lk.Mesh.TryGetComponent(nextEntity, out var mesh))
                return false;

            var transform = lk.Transform[nextEntity];

            if (nextEntity == targetEntity)
            {
                targetMatrix = NodeSelfMatrix(lk, nextEntity, prevMatrix, in mesh, in transform, parentIsPlaceholder);
                return true;
            }

            switch (mesh.TextType)
            {
                case WESimulationTextType.MatrixTransform:
                    if (lk.SubTextRef.TryGetBuffer(nextEntity, out var subLayoutSc))
                    {
                        var matrix = prevMatrix * Matrix4x4.TRS(
                            mesh.OffsetPositionFormulae.EffectiveValue,
                            Quaternion.Euler(mesh.OffsetRotationFormulae.EffectiveValue),
                            mesh.ScaleFormulae.EffectiveValue);
                        for (int j = 0; j < subLayoutSc.Length; j++)
                        {
                            if (Walk(lk, subLayoutSc[j].m_weTextData, matrix, targetEntity, false, depth + 1, out targetMatrix))
                                return true;
                        }
                    }
                    break;

                case WESimulationTextType.Archetype:
                    if (lk.SubTextRef.TryGetBuffer(nextEntity, out var subLayout2))
                    {
                        var matrix = prevMatrix * Matrix4x4.TRS(new Vector3(0, 0, .001f), default, Vector3.one);
                        for (int j = 0; j < subLayout2.Length; j++)
                        {
                            if (Walk(lk, subLayout2[j].m_weTextData, matrix, targetEntity, false, depth + 1, out targetMatrix))
                                return true;
                        }
                    }
                    return false;

                case WESimulationTextType.Placeholder:
                    if (lk.TemplateUpdater.TryGetBuffer(nextEntity, out var updaterBuff) && transform.MustDraw)
                    {
                        var childBaseMatrix = prevMatrix * Matrix4x4.TRS(transform.offsetPosition, transform.offsetRotation, Vector3.one);
                        for (int i = 0; i < updaterBuff.Length; i++)
                        {
                            var child = updaterBuff[i].childEntity;
                            if (child.Index < 0) continue;
                            if (Walk(lk, child, childBaseMatrix, targetEntity, true, depth + 1, out targetMatrix))
                                return true;
                        }
                    }
                    break;

                case WESimulationTextType.WhiteCube:
                    if (TryWalkTextChildren(lk, nextEntity, prevMatrix, in mesh, in transform, targetEntity, false, depth,
                            mesh.childrenRefersToFrontFace ? (math.abs(transform.GetEffectiveScale(mesh.TextType).z) * .5f) + .001f : .001f, out targetMatrix))
                        return true;
                    return false;

                case WESimulationTextType.WhiteTexture:
                    if (lk.Material.TryGetComponent(nextEntity, out var textureMaterial))
                    {
                        var zOffset = textureMaterial.Shader == WEShader.Decal ? .002f : .001f;
                        if (TryWalkTextChildren(lk, nextEntity, prevMatrix, in mesh, in transform, targetEntity, false, depth, zOffset, out targetMatrix))
                            return true;
                    }
                    return false;

                case WESimulationTextType.GameProp:
                    if (TryWalkTextChildren(lk, nextEntity, prevMatrix, in mesh, in transform, targetEntity, false, depth, .001f, out targetMatrix))
                        return true;
                    return false;

                default:
                    if (TryWalkDefaultChildren(lk, nextEntity, prevMatrix, in mesh, in transform, targetEntity, parentIsPlaceholder, depth, out targetMatrix))
                        return true;
                    break;
            }

            return false;
        }

        private static bool TryWalkTextChildren(
            in WELayoutMatrixLookups lk,
            Entity nextEntity,
            Matrix4x4 prevMatrix,
            in WETextDataMesh mesh,
            in WETextDataTransform transform,
            Entity targetEntity,
            bool parentIsPlaceholder,
            int depth,
            float zOffset,
            out Matrix4x4 targetMatrix)
        {
            targetMatrix = Matrix4x4.identity;
            if (!lk.SubTextRef.TryGetBuffer(nextEntity, out var subs))
                return false;

            var effectiveOffsetPosition = WELayoutEffectiveOffset.Get(
                nextEntity, in mesh, in transform, lk.SubObject, lk.PrefabRef, lk.ObjGeom, lk.EntityLookup);
            var itemMatrix = prevMatrix * Matrix4x4.TRS(
                effectiveOffsetPosition + (float3)Matrix4x4.Rotate(transform.offsetRotation).MultiplyPoint(new Vector3(0, 0, zOffset)),
                transform.offsetRotation,
                Vector3.one);

            for (int j = 0; j < subs.Length; j++)
            {
                if (Walk(lk, subs[j].m_weTextData, itemMatrix, targetEntity, parentIsPlaceholder, depth + 1, out targetMatrix))
                    return true;
            }

            return false;
        }

        private static bool TryWalkDefaultChildren(
            in WELayoutMatrixLookups lk,
            Entity nextEntity,
            Matrix4x4 prevMatrix,
            in WETextDataMesh mesh,
            in WETextDataTransform transform,
            Entity targetEntity,
            bool parentIsPlaceholder,
            int depth,
            out Matrix4x4 targetMatrix)
        {
            targetMatrix = Matrix4x4.identity;
            if (!lk.SubTextRef.TryGetBuffer(nextEntity, out var subs))
                return false;

            var scale = transform.GetEffectiveScale(mesh.TextType);
            if (scale.z < 0) scale.z = -scale.z;

            lk.Material.TryGetComponent(nextEntity, out var defaultMaterial);
            var isDecal = defaultMaterial.CheckIsDecal(mesh);
            if (mesh.HasBRI && (mesh.TextType == WESimulationTextType.Image || mesh.TextType == WESimulationTextType.NineSlice))
            {
                var briWidth = mesh.BriWidthMetersUnscaled;
                if (transform.useAbsoluteSizeEditing || isDecal)
                    scale.x /= briWidth;
            }

            var refPos = WELayoutEffectiveOffset.Get(
                nextEntity, in mesh, in transform, lk.SubObject, lk.PrefabRef, lk.ObjGeom, lk.EntityLookup);
            var refRot = parentIsPlaceholder ? default : transform.offsetRotation;
            var zOffset = defaultMaterial.Shader == WEShader.Decal ? .002f : .001f;
            var itemMatrix = prevMatrix * Matrix4x4.TRS(
                refPos + (float3)Matrix4x4.Rotate(refRot).MultiplyPoint(new Vector3(0, 0, zOffset)),
                refRot,
                Vector3.one);

            for (int j = 0; j < subs.Length; j++)
            {
                if (Walk(lk, subs[j].m_weTextData, itemMatrix, targetEntity, parentIsPlaceholder, depth + 1, out targetMatrix))
                    return true;
            }

            return false;
        }

        private static Matrix4x4 NodeSelfMatrix(
            in WELayoutMatrixLookups lk,
            Entity node,
            Matrix4x4 prevMatrix,
            in WETextDataMesh mesh,
            in WETextDataTransform transform,
            bool parentIsPlaceholder)
        {
            var effectiveOffsetPosition = WELayoutEffectiveOffset.Get(
                node, in mesh, in transform, lk.SubObject, lk.PrefabRef, lk.ObjGeom, lk.EntityLookup);

            if (mesh.TextType == WESimulationTextType.GameProp)
                return prevMatrix * Matrix4x4.TRS(effectiveOffsetPosition, transform.offsetRotation, Vector3.one);

            var scale = transform.GetEffectiveScale(mesh.TextType);
            if (scale.z < 0) scale.z = -scale.z;
            lk.Material.TryGetComponent(node, out var material);
            var isDecal = material.CheckIsDecal(mesh);
            var refRot = parentIsPlaceholder ? default : transform.offsetRotation;
            var effRot = (parentIsPlaceholder ? quaternion.identity : (Quaternion)refRot)
                         * (isDecal ? Quaternion.Euler(new Vector3(-90, 180, 0)) : (Quaternion)quaternion.identity);

            Matrix4x4 localScaleMatrix;
            if (mesh.TextType == WESimulationTextType.WhiteCube)
                localScaleMatrix = Matrix4x4.Scale(scale.xyz);
            else if (mesh.TextType == WESimulationTextType.WhiteTexture)
            {
                localScaleMatrix = isDecal
                    ? WEDecalProjection.LocalScaleMatrix(scale.xzy, material.RenderBackface)
                    : Matrix4x4.Scale(new float3(scale.xy, math.sign(scale.z)));
            }
            else
            {
                localScaleMatrix = isDecal
                    ? WEDecalProjection.LocalScaleMatrix(
                        scale.xzy * new float3(mesh.TextType == WESimulationTextType.Image || mesh.TextType == WESimulationTextType.NineSlice ? mesh.BriWidthMetersUnscaled : 1, 1, 1),
                        material.RenderBackface)
                    : Matrix4x4.Scale(new float3(scale.xy, math.sign(scale.z)));
            }

            return prevMatrix * Matrix4x4.TRS(effectiveOffsetPosition, effRot, Vector3.one) * localScaleMatrix;
        }
    }
}