using Belzont.Interfaces;
using Belzont.Utils;
using BelzontWE.Font.Utility;
using BelzontWE.Sprites;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;
using UnityEngine.Rendering;
using Colossal.Entities;
using Game.Common;
using Game.Tools;
using BelzontWE.Utils;



#if BURST
using UnityEngine.Scripting;
#else
#endif

namespace BelzontWE
{

    public partial class WERendererSystem : BelzontBasicSystem
    {
        protected override AllowedPhase UpdatePhase => AllowedPhase.EndFrame;
        private WEWorldPickerController m_pickerController;
        private WEWorldPickerTool m_pickerTool;
        internal static bool dumpNextFrame;
        private WEPreCullingSystem m_wePreCullSys;
        private WEAtlasesLibrary m_atlasesLibrary;

#if DEBUG
        public uint DrawCallsLastFrame { get; private set; } = 0;
#endif
#if BURST
        [Preserve]
#endif
        protected unsafe override void OnCreateWithBarrier()
        {
            m_pickerController = World.GetExistingSystemManaged<WEWorldPickerController>();
            m_pickerTool = World.GetExistingSystemManaged<WEWorldPickerTool>();
            m_wePreCullSys = World.GetExistingSystemManaged<WEPreCullingSystem>();
            m_atlasesLibrary = World.GetExistingSystemManaged<WEAtlasesLibrary>();
            RenderPipelineManager.beginContextRendering += Render;
        }
#if BURST
        [Preserve]
#endif
        protected override void OnDestroy()
        {
            base.OnDestroy();
            RenderPipelineManager.beginContextRendering -= Render;
        }
#if BURST
        [Preserve]
#endif
        private void Render(ScriptableRenderContext context, List<Camera> cameras)
        {
            if (WriteEverywhereCS2Mod.WeData.TempDisableRendering) return;
#if DEBUG
            DrawCallsLastFrame = 0;
#endif
            if (m_wePreCullSys.m_availToDraw.Length > 0)
            {
                var count = m_wePreCullSys.m_availToDraw.Length;
                var cmd = new EntityCommandBuffer(Allocator.Temp);
                for (int j = 0; j < count; j++)
                {
                    var item = m_wePreCullSys.m_availToDraw[j];
                    if (!EntityManager.Exists(item.textDataEntity) || EntityManager.HasComponent<Deleted>(item.textDataEntity))
                        continue;
                    if (!EntityManager.TryGetComponent(item.textDataEntity, out WETextDataMesh mesh)
                    || !EntityManager.TryGetComponent(item.textDataEntity, out WETextDataMain main)
                    || !EntityManager.TryGetComponent(item.textDataEntity, out WETextDataMaterial materialData)
                    || !EntityManager.TryGetComponent(item.textDataEntity, out WETextDataTransform transformData)
                    || item.transformMatrix == default) continue;

                    bool allowSelectedGamePropMatrix = mesh.TextType == WESimulationTextType.GameProp
                        && m_pickerTool.Enabled
                        && m_pickerController.CurrentSubEntity.Value == item.textDataEntity;
                    if (main.nextUpdateFrame == 0 && !allowSelectedGamePropMatrix) continue;

                    bool isPlaceholder = false;




                    bool doRender = mesh.TextType switch
                    {
                        WESimulationTextType.Placeholder or WESimulationTextType.GameProp => m_pickerTool.IsSelected,
                        WESimulationTextType.MatrixTransform => false,
                        _ => true,
                    };
                    if (doRender && allowSelectedGamePropMatrix)
                    {
                        var baseMatrix = WEGeometryTransformUtils.ResolveDrawMatrix(EntityManager, item.geometryEntity, item.transformMatrix);
                        if (baseMatrix.ValidTRS())
                        {
                            m_pickerController.SetCurrentTargetMatrix(item.textDataEntity, baseMatrix);
                        }
                        EntityManager.SafeSetComponentEnabled<WEWaitingGamePropRendering>(item.textDataEntity);
                        continue;
                    }
                    if (doRender)
                    {
                        IBasicRenderInformation bri = mesh.RenderInformation;
                        if (bri != null && (!bri.IsValid() || bri.Guid != mesh.BriGuid))
                        {
                            mesh.ResetBri();
                            bri = null;
                            if (EntityManager.Exists(item.textDataEntity) && !EntityManager.HasComponent<Deleted>(item.textDataEntity))
                                EntityManager.SetComponentData(item.textDataEntity, mesh);
                        }
                        if (bri == null)
                        {
                            switch (mesh.TextType)
                            {
                                case WESimulationTextType.Text:
                                case WESimulationTextType.Image:
                                case WESimulationTextType.NineSlice:
                                    if (mesh.ValueData.EffectiveValue.Length > 0 && !EntityManager.HasEnabledComponent<WEWaitingRendering>(item.textDataEntity))
                                    {
                                        if (EntityManager.Exists(item.textDataEntity) && !EntityManager.HasComponent<Deleted>(item.textDataEntity))
                                        {
                                            if (!EntityManager.HasComponent<WEWaitingRendering>(item.textDataEntity))
                                                cmd.AddComponent<WEWaitingRendering>(item.textDataEntity);
                                            else
                                                EntityManager.SetComponentEnabled<WEWaitingRendering>(item.textDataEntity, true);
                                        }
                                        if (dumpNextFrame)
                                        {
                                            LogUtils.DoInfoLog($"DUMP! G = {item.geometryEntity} E =  {item.textDataEntity}; T: {main.TargetEntity} P: {main.ParentEntity}\n{main.ItemName} - {mesh.TextType} - '{mesh.ValueData.EffectiveValue}'\nMARKED TO RE-RENDER");
                                        }
                                    }
                                    goto case WESimulationTextType.Placeholder;
                                case WESimulationTextType.Placeholder:
                                    doRender = m_pickerTool.IsSelected;
                                    isPlaceholder = true;
                                    goto case WESimulationTextType.WhiteTexture;
                                case WESimulationTextType.WhiteTexture:
                                case WESimulationTextType.WhiteCube:
                                    bri = WEAtlasesLibrary.GetWhiteTextureBRI();
                                    break;
                            }
                        }

                        var brii = bri as PrimitiveRenderInformation;
                        bool materialChanged = false;
                        if (doRender && bri != null && (brii is null || brii.m_refText != ""))
                        {
                            Material[] ownMaterial = null;
                            if (isPlaceholder) ownMaterial = WEAtlasesLibrary.DefaultMaterialWhiteTexture();
                            else materialChanged = materialData.GetOwnMaterial(ref mesh, brii?.CubeCharCoordinates, out ownMaterial);

                            var bri2 = bri as PrimitiveRenderInformation;
                            // VT RequestRegion calls are now batched per-atlas in WEVTRequestSystem
                            // instead of per-entity here (O(entities) → O(atlases) reduction).
                            bri.NotifyRendering();
                            var meshCount = bri2 is null || mesh.TextType == WESimulationTextType.WhiteCube ? 1 : bri2.MeshCount(materialData.Shader);

                            // Stored matrix is host-local; world TRS is applied only for this ephemeral draw.
                            var baseMatrix = WEGeometryTransformUtils.ResolveDrawMatrix(EntityManager, item.geometryEntity, item.transformMatrix);
                            if (m_pickerTool.Enabled && (m_pickerController.CameraLocked.Value || m_pickerController.CurrentSubEntity.Value != m_pickerController.CurrentItemMatrixEntity)
                                                     && m_pickerController.CurrentSubEntity.Value == item.textDataEntity
                                                     && item.transformMatrix.ValidTRS())
                            {
                                m_pickerController.SetCurrentTargetMatrix(m_pickerController.CurrentSubEntity.Value, baseMatrix);
                            }
                            var isBackface = transformData.GetEffectiveScale(mesh.TextType).z < 0;
                            for (int i = 0; i < meshCount; i++)
                            {
                                var geomMesh = bri2 is not null ? (mesh.TextType == WESimulationTextType.WhiteCube ? bri2.GetMeshCube(isBackface) : bri2.GetMesh(materialData.Shader, isBackface, i)) : bri.GetMesh(materialData.Shader, isBackface);
                                var effectiveMatrix = bri2 is null
                                    ? baseMatrix
                                    : WEGeometryTransformUtils.MultiplyAffine(baseMatrix, bri2.GetMeshTranslation(materialData.Shader, i));

                                Graphics.DrawMesh(geomMesh, effectiveMatrix, ownMaterial[i], 0, null, 0, null, ShadowCastingMode.TwoSided, true, null, LightProbeUsage.BlendProbes);
                                if (m_pickerController.IsValidEditingItem() && m_pickerController.ShowProjectionCube.Value && m_pickerController.CurrentSubEntity.Value == item.textDataEntity && materialData.Shader == WEShader.Decal)
                                {
                                    if (dumpNextFrame) LogUtils.DoInfoLog($"DUMP! DRAWING Extra mesh");
                                    Graphics.DrawMesh(geomMesh, effectiveMatrix, WEAtlasesLibrary.DefaultMaterialSemiTransparent(), 0, null, 0, null, false, false);
                                }
#if DEBUG
                                DrawCallsLastFrame++;
#endif
                                if (dumpNextFrame) LogUtils.DoInfoLog($"DUMP! G = {item.geometryEntity} E = {item.textDataEntity}; T: {main.TargetEntity} P: {main.ParentEntity}\n{main.ItemName} - {mesh.TextType} - '{mesh.ValueData.EffectiveValue}'\nBRI: {geomMesh?.vertices?.Length} | {bri.IsValid()} | M= {item.transformMatrix}");
                            }

                            if (materialChanged && EntityManager.Exists(item.textDataEntity) && !EntityManager.HasComponent<Deleted>(item.textDataEntity))
                                EntityManager.SetComponentData(item.textDataEntity, materialData);
                        }
                    }

                }

                cmd.Playback(EntityManager);
                cmd.Dispose();
                PrimitiveRenderInformation.FlushQueuedDispose();
                dumpNextFrame = false;
            }
        }

        protected override void OnUpdate()
        {
        }
    }
}