using Belzont.Interfaces;
using Belzont.Utils;
using BelzontWE.Font.Utility;
using BelzontWE.Sprites;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;
using Colossal.Entities;
using Game.Common;
using BelzontWE.Utils;
using Game;
using Game.Rendering;
using Game.SceneFlow;
using System;

#if BURST
using Unity.Burst;
using UnityEngine.Scripting;
#endif

namespace BelzontWE
{
    internal enum WERenderPlanKind : byte
    {
        Skip = 0,
        GamePropPickerOnly,
        Draw,
    }

    [Flags]
    internal enum WERenderPlanActions : ushort
    {
        None = 0,
        ValidateBri = 1 << 0,
        WaitingRenderingAddComponent = 1 << 1,
        WaitingRenderingEnable = 1 << 2,
        UseWhiteBriFallback = 1 << 3,
        PlaceholderMaterial = 1 << 4,
        EnableWaitingGamePropRendering = 1 << 5,
        PublishGamePropPickerMatrix = 1 << 6,
        PublishPickerDrawMatrix = 1 << 7,
        DrawProjectionCube = 1 << 8,
    }

    internal struct WERenderPickerSnapshot
    {
        public bool pickerEnabled;
        public bool pickerSelected;
        public Entity currentSubEntity;
        public Entity currentItemMatrixEntity;
        public bool cameraLocked;
        public bool validEditingItem;
        public bool showProjectionCube;
    }

    internal struct WERenderPlanEntry
    {
        public WERenderPlanKind kind;
        public Entity textDataEntity;
        public Entity geometryEntity;
        public Matrix4x4 baseMatrix;
        public WESimulationTextType textType;
        public WEShader shader;
        public bool isBackface;
        public WERenderPlanActions actions;
    }

    public partial class WERendererSystem : GameSystemBase
    {
        private WEWorldPickerController m_pickerController;
        private WEWorldPickerTool m_pickerTool;
        internal static bool dumpNextFrame;
        private WEPreCullingSystem m_wePreCullSys;
        private WERenderingBarrier m_RenderingBarrier;

#if DEBUG
        public uint DrawCallsLastFrame { get; private set; } = 0;
#endif
#if BURST
        [Preserve]
#endif
        protected unsafe override void OnCreate()
        {
            base.OnCreate();
            m_pickerController = World.GetExistingSystemManaged<WEWorldPickerController>();
            m_pickerTool = World.GetExistingSystemManaged<WEWorldPickerTool>();
            m_wePreCullSys = World.GetExistingSystemManaged<WEPreCullingSystem>();
            m_RenderingBarrier = World.GetExistingSystemManaged<WERenderingBarrier>();
        }
#if BURST
        [Preserve]
#endif
        protected override void OnDestroy()
        {
            base.OnDestroy();
        }
#if BURST
        [Preserve]
#endif
        protected override void OnUpdate()
        {
            if (WriteEverywhereCS2Mod.WeData.TempDisableRendering) return;
            if (GameManager.instance.isGameLoading) return;
#if DEBUG
            DrawCallsLastFrame = 0;
#endif
            if (!m_wePreCullSys.m_availToDraw.IsCreated || m_wePreCullSys.m_availToDraw.Length == 0)
                return;

            var count = m_wePreCullSys.m_availToDraw.Length;
            var availToDraw = m_wePreCullSys.m_availToDraw;
            var plan = new NativeArray<WERenderPlanEntry>(count, Allocator.TempJob);
            var picker = new WERenderPickerSnapshot
            {
                pickerEnabled = m_pickerTool.Enabled,
                pickerSelected = m_pickerTool.IsSelected,
                currentSubEntity = m_pickerController.CurrentSubEntity.Value,
                currentItemMatrixEntity = m_pickerController.CurrentItemMatrixEntity,
                cameraLocked = m_pickerController.CameraLocked.Value,
                validEditingItem = m_pickerController.IsValidEditingItem(),
                showProjectionCube = m_pickerController.ShowProjectionCube.Value,
            };

            var meshLookup = GetComponentLookup<WETextDataMesh>(true);
            var mainLookup = GetComponentLookup<WETextDataMain>(true);
            var materialLookup = GetComponentLookup<WETextDataMaterial>(true);
            var transformLookup = GetComponentLookup<WETextDataTransform>(true);
            var waitingRenderingLookup = GetComponentLookup<WEWaitingRendering>(true);
            var gameTransformLookup = GetComponentLookup<Game.Objects.Transform>(true);
            var interpolatedLookup = GetComponentLookup<InterpolatedTransform>(true);
            var deletedLookup = GetComponentLookup<Deleted>(true);
            var entityLookup = GetEntityStorageInfoLookup();

            meshLookup.Update(this);
            mainLookup.Update(this);
            materialLookup.Update(this);
            transformLookup.Update(this);
            waitingRenderingLookup.Update(this);
            gameTransformLookup.Update(this);
            interpolatedLookup.Update(this);
            deletedLookup.Update(this);
            entityLookup.Update(this);

            var buildPlanJob = new WERenderBuildPlanJob
            {
                m_availToDraw = availToDraw,
                m_plan = plan,
                m_meshLookup = meshLookup,
                m_mainLookup = mainLookup,
                m_materialLookup = materialLookup,
                m_transformLookup = transformLookup,
                m_waitingRenderingLookup = waitingRenderingLookup,
                m_gameTransform = gameTransformLookup,
                m_interpolated = interpolatedLookup,
                m_deletedLookup = deletedLookup,
                m_entityLookup = entityLookup,
                m_picker = picker,
            };

            var planHandle = buildPlanJob.Schedule(count, 64, Dependency);
            Dependency = planHandle;
            planHandle.Complete();

            var cmd = m_RenderingBarrier.CreateCommandBuffer();
            for (var j = 0; j < count; j++)
            {
                var entry = plan[j];
                if (entry.kind == WERenderPlanKind.Skip)
                    continue;
                ExecuteRenderPlanEntry(j, entry, cmd);
            }

            plan.Dispose();
            PrimitiveRenderInformation.FlushQueuedDispose();
            dumpNextFrame = false;
        }

        private void ExecuteRenderPlanEntry(int availIndex, WERenderPlanEntry entry, EntityCommandBuffer cmd)
        {
            var entity = entry.textDataEntity;
            if (!EntityManager.Exists(entity) || EntityManager.HasComponent<Deleted>(entity))
                return;

            if ((entry.actions & WERenderPlanActions.EnableWaitingGamePropRendering) != 0)
                EntityManager.SafeSetComponentEnabled<WEWaitingGamePropRendering>(entity);

            if ((entry.actions & WERenderPlanActions.PublishGamePropPickerMatrix) != 0
                && entry.baseMatrix.ValidTRS())
            {
                m_pickerController.SetCurrentTargetMatrix(entity, entry.baseMatrix);
            }

            if (entry.kind == WERenderPlanKind.GamePropPickerOnly)
                return;

            ApplyWaitingRenderingActions(entity, entry.actions, cmd);

            if (!EntityManager.TryGetComponent(entity, out WETextDataMesh mesh)
                || !EntityManager.TryGetComponent(entity, out WETextDataMaterial materialData)
                || !EntityManager.TryGetComponent(entity, out WETextDataMain main))
                return;

            IBasicRenderInformation bri = null;
            var isPlaceholder = (entry.actions & WERenderPlanActions.PlaceholderMaterial) != 0;

            if ((entry.actions & WERenderPlanActions.ValidateBri) != 0)
            {
                bri = mesh.RenderInformation;
                if (bri != null && (!bri.IsValid() || bri.Guid != mesh.BriGuid))
                {
                    mesh.ResetBri();
                    bri = null;
                    if (EntityManager.Exists(entity) && !EntityManager.HasComponent<Deleted>(entity))
                        EntityManager.SetComponentData(entity, mesh);
                }
            }

            if (bri == null)
                bri = ResolveMissingBri(entry, ref mesh, entity, main, cmd, ref isPlaceholder);

            if (bri == null)
                return;

            var brii = bri as PrimitiveRenderInformation;
            if (brii is not null && brii.m_refText == "")
                return;

            Material[] ownMaterial = null;
            var materialChanged = false;
            if (isPlaceholder)
                ownMaterial = WEAtlasesLibrary.DefaultMaterialWhiteTexture();
            else
                materialChanged = materialData.GetOwnMaterial(ref mesh, brii?.CubeCharCoordinates, out ownMaterial);

            bri.NotifyRendering();
            var bri2 = bri as PrimitiveRenderInformation;
            var meshCount = bri2 is null || mesh.TextType == WESimulationTextType.WhiteCube ? 1 : bri2.MeshCount(materialData.Shader);
            var baseMatrix = entry.baseMatrix;

            if ((entry.actions & WERenderPlanActions.PublishPickerDrawMatrix) != 0
                && m_wePreCullSys.m_availToDraw[availIndex].transformMatrix.ValidTRS()
                && baseMatrix.ValidTRS())
            {
                m_pickerController.SetCurrentTargetMatrix(m_pickerController.CurrentSubEntity.Value, baseMatrix);
            }

            var isBackface = entry.isBackface;
            var applyDecalMeshOffset = bri2 is not null && materialData.Shader == WEShader.Decal;
            var baseHasLargeTranslation = applyDecalMeshOffset
                && WEGeometryTransformUtils.HasLargeTranslation(baseMatrix);
            for (var i = 0; i < meshCount; i++)
            {
                var geomMesh = bri2 is not null
                    ? mesh.TextType == WESimulationTextType.WhiteCube
                        ? bri2.GetMeshCube(isBackface)
                        : bri2.GetMesh(materialData.Shader, isBackface, i)
                    : bri.GetMesh(materialData.Shader, isBackface);
                var effectiveMatrix = applyDecalMeshOffset
                    ? WEGeometryTransformUtils.MultiplyAffineWithLocalOffset(
                        baseMatrix,
                        bri2.GetMeshTranslation(materialData.Shader, i),
                        baseHasLargeTranslation)
                    : baseMatrix;

                Graphics.DrawMesh(geomMesh, effectiveMatrix, ownMaterial[i], 0, null, 0, null, ShadowCastingMode.TwoSided, true, null, LightProbeUsage.BlendProbes);
                if ((entry.actions & WERenderPlanActions.DrawProjectionCube) != 0)
                {
                    if (dumpNextFrame) LogUtils.DoInfoLog("DUMP! DRAWING Extra mesh");
                    Graphics.DrawMesh(geomMesh, effectiveMatrix, WEAtlasesLibrary.DefaultMaterialSemiTransparent(), 0, null, 0, null, false, false);
                }
#if DEBUG
                DrawCallsLastFrame++;
#endif
                if (dumpNextFrame)
                {
                    LogUtils.DoInfoLog(
                        $"DUMP! E = {entity}; T: {main.TargetEntity} P: {main.ParentEntity}\n{main.ItemName} - {mesh.TextType} - '{mesh.ValueData.EffectiveValue}'\nBRI: {geomMesh?.vertices?.Length} | {bri.IsValid()}");
                }
            }

            if (materialChanged && EntityManager.Exists(entity) && !EntityManager.HasComponent<Deleted>(entity))
                EntityManager.SetComponentData(entity, materialData);
        }

        private void ApplyWaitingRenderingActions(Entity entity, WERenderPlanActions actions, EntityCommandBuffer cmd)
        {
            if ((actions & WERenderPlanActions.WaitingRenderingAddComponent) != 0)
            {
                if (EntityManager.Exists(entity) && !EntityManager.HasComponent<Deleted>(entity))
                    cmd.AddComponent<WEWaitingRendering>(entity);
            }
            else if ((actions & WERenderPlanActions.WaitingRenderingEnable) != 0)
            {
                if (EntityManager.Exists(entity) && !EntityManager.HasComponent<Deleted>(entity))
                    EntityManager.SetComponentEnabled<WEWaitingRendering>(entity, true);
            }
        }

        private IBasicRenderInformation ResolveMissingBri(
            WERenderPlanEntry entry,
            ref WETextDataMesh mesh,
            Entity entity,
            WETextDataMain main,
            EntityCommandBuffer cmd,
            ref bool isPlaceholder)
        {
            if ((entry.actions & WERenderPlanActions.UseWhiteBriFallback) != 0)
                return GetWhiteFallbackBri(entry, mesh, entity, main);

            var doRender = true;
            switch (mesh.TextType)
            {
                case WESimulationTextType.Text:
                case WESimulationTextType.Image:
                case WESimulationTextType.NineSlice:
                    if (mesh.ValueData.EffectiveValue.Length > 0 && !EntityManager.HasEnabledComponent<WEWaitingRendering>(entity))
                    {
                        if (EntityManager.Exists(entity) && !EntityManager.HasComponent<Deleted>(entity))
                        {
                            if (!EntityManager.HasComponent<WEWaitingRendering>(entity))
                                cmd.AddComponent<WEWaitingRendering>(entity);
                            else
                                EntityManager.SetComponentEnabled<WEWaitingRendering>(entity, true);
                        }
                        if (dumpNextFrame)
                        {
                            LogUtils.DoInfoLog(
                                $"DUMP! G = {entry.geometryEntity} E = {entity}; T: {main.TargetEntity} P: {main.ParentEntity}\n{main.ItemName} - {mesh.TextType} - '{mesh.ValueData.EffectiveValue}'\nMARKED TO RE-RENDER");
                        }
                    }

                    doRender = m_pickerTool.IsSelected;
                    isPlaceholder = true;
                    break;
                case WESimulationTextType.Placeholder:
                    doRender = m_pickerTool.IsSelected;
                    isPlaceholder = true;
                    break;
                case WESimulationTextType.WhiteTexture:
                case WESimulationTextType.WhiteCube:
                    break;
                default:
                    return null;
            }

            return doRender ? WEAtlasesLibrary.GetWhiteTextureBRI() : null;
        }

        private IBasicRenderInformation GetWhiteFallbackBri(
            WERenderPlanEntry entry,
            WETextDataMesh mesh,
            Entity entity,
            WETextDataMain main)
        {
            if (dumpNextFrame
                && mesh.TextType is WESimulationTextType.Text or WESimulationTextType.Image or WESimulationTextType.NineSlice)
            {
                LogUtils.DoInfoLog(
                    $"DUMP! G = {entry.geometryEntity} E = {entity}; T: {main.TargetEntity} P: {main.ParentEntity}\n{main.ItemName} - {mesh.TextType} - '{mesh.ValueData.EffectiveValue}'\nMARKED TO RE-RENDER");
            }

            return WEAtlasesLibrary.GetWhiteTextureBRI();
        }

#if BURST
        [BurstCompile]
#endif
        private struct WERenderBuildPlanJob : IJobParallelFor
        {
            [ReadOnly] public NativeArray<WEPreCullingSystem.WERenderData> m_availToDraw;
            public NativeArray<WERenderPlanEntry> m_plan;
            [ReadOnly] public ComponentLookup<WETextDataMesh> m_meshLookup;
            [ReadOnly] public ComponentLookup<WETextDataMain> m_mainLookup;
            [ReadOnly] public ComponentLookup<WETextDataMaterial> m_materialLookup;
            [ReadOnly] public ComponentLookup<WETextDataTransform> m_transformLookup;
            [ReadOnly] public ComponentLookup<WEWaitingRendering> m_waitingRenderingLookup;
            [ReadOnly] public ComponentLookup<Game.Objects.Transform> m_gameTransform;
            [ReadOnly] public ComponentLookup<InterpolatedTransform> m_interpolated;
            [ReadOnly] public ComponentLookup<Deleted> m_deletedLookup;
            [ReadOnly] public EntityStorageInfoLookup m_entityLookup;
            public WERenderPickerSnapshot m_picker;

            private bool IsAlive(Entity e)
                => e != Entity.Null && m_entityLookup.Exists(e) && !m_deletedLookup.HasComponent(e);

            private static bool HasEnabledWaitingRendering(
                Entity entity,
                in ComponentLookup<WEWaitingRendering> waitingRenderingLookup)
                => waitingRenderingLookup.HasComponent(entity) && waitingRenderingLookup.IsComponentEnabled(entity);

            public void Execute(int index)
            {
                m_plan[index] = default;
                var item = m_availToDraw[index];
                var entity = item.textDataEntity;
                if (!IsAlive(entity))
                    return;
                if (!m_meshLookup.HasComponent(entity)
                    || !m_mainLookup.HasComponent(entity)
                    || !m_materialLookup.HasComponent(entity)
                    || !m_transformLookup.HasComponent(entity)
                    || item.transformMatrix == default)
                    return;

                var mesh = m_meshLookup[entity];
                var main = m_mainLookup[entity];
                if (!WERenderAvailEligibility.ShouldKeep(in item, in mesh, in main, in m_picker))
                    return;

                var material = m_materialLookup[entity];
                var transform = m_transformLookup[entity];

                var allowSelectedGamePropMatrix = mesh.TextType == WESimulationTextType.GameProp
                                                    && m_picker.pickerEnabled
                                                    && m_picker.currentSubEntity == entity;

                var doRender = mesh.TextType switch
                {
                    WESimulationTextType.Placeholder or WESimulationTextType.GameProp => m_picker.pickerSelected,
                    WESimulationTextType.MatrixTransform => false,
                    _ => true,
                };

                var baseMatrix = WEGeometryTransformUtils.ResolveDrawMatrix(
                    item.geometryEntity,
                    item.transformMatrix,
                    m_gameTransform,
                    m_interpolated,
                    m_entityLookup);

                if (doRender && allowSelectedGamePropMatrix)
                {
                    m_plan[index] = new WERenderPlanEntry
                    {
                        kind = WERenderPlanKind.GamePropPickerOnly,
                        textDataEntity = entity,
                        geometryEntity = item.geometryEntity,
                        baseMatrix = baseMatrix,
                        actions = WERenderPlanActions.EnableWaitingGamePropRendering
                                  | WERenderPlanActions.PublishGamePropPickerMatrix,
                    };
                    return;
                }

                if (!doRender)
                    return;

                var actions = WERenderPlanActions.None;
                if (mesh.HasBRI)
                    actions |= WERenderPlanActions.ValidateBri;
                else
                    actions |= ClassifyNoBriActions(in mesh, entity, ref doRender);

                if (!doRender)
                    return;

                if (m_picker.pickerEnabled
                    && (m_picker.cameraLocked || m_picker.currentSubEntity != m_picker.currentItemMatrixEntity)
                    && m_picker.currentSubEntity == entity)
                {
                    actions |= WERenderPlanActions.PublishPickerDrawMatrix;
                }

                if (m_picker.validEditingItem
                    && m_picker.showProjectionCube
                    && m_picker.currentSubEntity == entity
                    && material.Shader == WEShader.Decal)
                {
                    actions |= WERenderPlanActions.DrawProjectionCube;
                }

                m_plan[index] = new WERenderPlanEntry
                {
                    kind = WERenderPlanKind.Draw,
                    textDataEntity = entity,
                    geometryEntity = item.geometryEntity,
                    baseMatrix = baseMatrix,
                    textType = mesh.TextType,
                    shader = material.Shader,
                    isBackface = transform.GetEffectiveScale(mesh.TextType).z < 0,
                    actions = actions,
                };
            }

            private WERenderPlanActions ClassifyNoBriActions(
                in WETextDataMesh mesh,
                Entity entity,
                ref bool doRender)
            {
                var actions = WERenderPlanActions.None;
                switch (mesh.TextType)
                {
                    case WESimulationTextType.Text:
                    case WESimulationTextType.Image:
                    case WESimulationTextType.NineSlice:
                        if (mesh.ValueData.EffectiveValue.Length > 0 && !HasEnabledWaitingRendering(entity, m_waitingRenderingLookup))
                        {
                            if (m_waitingRenderingLookup.HasComponent(entity))
                                actions |= WERenderPlanActions.WaitingRenderingEnable;
                            else
                                actions |= WERenderPlanActions.WaitingRenderingAddComponent;
                        }

                        doRender = m_picker.pickerSelected;
                        actions |= WERenderPlanActions.PlaceholderMaterial;
                        actions |= WERenderPlanActions.UseWhiteBriFallback;
                        break;
                    case WESimulationTextType.Placeholder:
                        doRender = m_picker.pickerSelected;
                        actions |= WERenderPlanActions.PlaceholderMaterial;
                        actions |= WERenderPlanActions.UseWhiteBriFallback;
                        break;
                    case WESimulationTextType.WhiteTexture:
                    case WESimulationTextType.WhiteCube:
                        actions |= WERenderPlanActions.UseWhiteBriFallback;
                        break;
                }

                return actions;
            }
        }
    }
}