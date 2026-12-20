using BelzontWE.Font.Utility;
using BelzontWE.Utils;
using Colossal.Entities;
using Colossal.Mathematics;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace BelzontWE
{
    public struct WETextDataMesh : IComponentData, IDisposable, ICleanupComponentData
    {
        private WESimulationTextType textType;

        private GCHandle basicRenderInformation;
        public Colossal.Hash128 BriGuid { get; private set; }
        private FixedString64Bytes atlas;
        public FixedString128Bytes originalName;
        private FixedString64Bytes fontName;
        internal ushort lastUpdateModReplacements;
        private WETextDataValueString valueData;
        private bool dirty;
        private bool templateDirty;
        public bool childrenRefersToFrontFace;

        public WESimulationTextType TextType
        {
            get => textType; set
            {
                textType = value;
                dirty = true;
                templateDirty = true;
                if (value == WESimulationTextType.Placeholder || value == WESimulationTextType.WhiteTexture || value == WESimulationTextType.WhiteCube || value == WESimulationTextType.GameProp || value == WESimulationTextType.NineSlice)
                {
                    ResetBri();
                }
            }
        }
        public WETextDataValueFloat3 OffsetPositionFormulae;
        public WETextDataValueFloat3 OffsetRotationFormulae;
        public WETextDataValueFloat3 ScaleFormulae;
        public FixedString64Bytes Atlas { readonly get => atlas; set { atlas = value; templateDirty = dirty = true; } }
        public FixedString64Bytes FontName { readonly get => fontName; set { fontName = value; templateDirty = dirty = true; } }
        public WETextDataValueString CustomMeshName;
        public WETextDataValueString ValueData { readonly get => valueData; set => valueData = value; }
        public int MinLod { get; set; }
        public float3 LodReferenceScale { get; set; }
        public int LastLod { get; set; }
        public WETextDataValueFloat MaxWidthMeters;
        public bool RescaleHeightOnTextOverflow { get; set; }
        public float PixelsPerMeter
        {
            get => pixelsPerMeter > 0f && !float.IsNaN(pixelsPerMeter) ? pixelsPerMeter : 256f;
            set { pixelsPerMeter = value > 0f && !float.IsNaN(value) ? value : 256f; dirty = templateDirty = true; }
        }
        private float pixelsPerMeter;
        public WETextDataValueUshort4 SliceBorderPixels;
        private bool nineSliceCacheValid;
        private float lastNineSliceSpriteW;
        private float lastNineSliceSpriteH;
        private float lastNineSlicePpm;
        private ushort4 lastNineSliceBorders;
        private float2 lastNineSliceUvMin;
        private float2 lastNineSliceUvMax;
        private float lastNineSliceBakeScaleX;
        private float lastNineSliceBakeScaleY;

        public Bounds3 Bounds { get; private set; }
        public bool HasBRI => basicRenderInformation.IsAllocated;
        public float BriWidthMetersUnscaled { get; private set; }
        public FixedString512Bytes LastErrorStr { get; private set; }
        public int SetFormulae(string value, out string[] cmpErr) => valueData.SetFormulae(value, out cmpErr);

        public void ResetBri()
        {
            if (basicRenderInformation.IsAllocated)
            {
                if (basicRenderInformation.Target is IBasicRenderInformation ibri)
                {
                    if (ibri is PrimitiveRenderInformation pri && pri.IsDynamicNineSliceMesh)
                        ReleaseDynamicNineSliceBri(pri);
                    else if (!ibri.IsValid())
                        ibri.Dispose();
                }
                basicRenderInformation.Free();
            }
            basicRenderInformation = default;
            BriGuid = default;
            MinLod = 0;
            Bounds = new Bounds3(new float3(-.5f, -.5f, 0), new float3(.5f, .5f, 0));
            nineSliceCacheValid = false;
        }
        public void MarkDirty() => dirty = templateDirty = true;
        public void ClearDirty() => dirty = false;
        public readonly string DescribeNineSliceReuseMismatch(float spriteW, float spriteH, float ppm, ushort4 borders, float2 uvMin, float2 uvMax, float2 bakeScale)
        {
            if (!nineSliceCacheValid) return "cacheInvalid";
            if (lastNineSliceSpriteW != spriteW) return $"spriteW {lastNineSliceSpriteW}!={spriteW}";
            if (lastNineSliceSpriteH != spriteH) return $"spriteH {lastNineSliceSpriteH}!={spriteH}";
            if (lastNineSlicePpm != ppm) return $"ppm {lastNineSlicePpm}!={ppm}";
            if (lastNineSliceBorders.x != borders.x || lastNineSliceBorders.y != borders.y
                || lastNineSliceBorders.z != borders.z || lastNineSliceBorders.w != borders.w)
                return $"borders {lastNineSliceBorders}!={borders}";
            if (lastNineSliceUvMin.x != uvMin.x || lastNineSliceUvMin.y != uvMin.y
                || lastNineSliceUvMax.x != uvMax.x || lastNineSliceUvMax.y != uvMax.y)
                return $"uv ({lastNineSliceUvMin},{lastNineSliceUvMax})!({uvMin},{uvMax})";
            if (math.abs(lastNineSliceBakeScaleX - bakeScale.x) > 1e-5f || math.abs(lastNineSliceBakeScaleY - bakeScale.y) > 1e-5f)
                return $"bakeScale ({lastNineSliceBakeScaleX},{lastNineSliceBakeScaleY})!({bakeScale.x},{bakeScale.y})";
            return "ok";
        }
        public readonly bool CanReuseNineSliceMesh(float spriteW, float spriteH, float ppm, ushort4 borders, float2 uvMin, float2 uvMax, float2 bakeScale)
            => nineSliceCacheValid
            && lastNineSliceSpriteW == spriteW
            && lastNineSliceSpriteH == spriteH
            && lastNineSlicePpm == ppm
            && lastNineSliceBorders.x == borders.x
            && lastNineSliceBorders.y == borders.y
            && lastNineSliceBorders.z == borders.z
            && lastNineSliceBorders.w == borders.w
            && lastNineSliceUvMin.x == uvMin.x
            && lastNineSliceUvMin.y == uvMin.y
            && lastNineSliceUvMax.x == uvMax.x
            && lastNineSliceUvMax.y == uvMax.y
            && math.abs(lastNineSliceBakeScaleX - bakeScale.x) <= 1e-5f
            && math.abs(lastNineSliceBakeScaleY - bakeScale.y) <= 1e-5f;
        public void RememberNineSliceMesh(float spriteW, float spriteH, float ppm, ushort4 borders, float2 uvMin, float2 uvMax, float2 bakeScale)
        {
            nineSliceCacheValid = true;
            lastNineSliceSpriteW = spriteW;
            lastNineSliceSpriteH = spriteH;
            lastNineSlicePpm = ppm;
            lastNineSliceBorders = borders;
            lastNineSliceUvMin = uvMin;
            lastNineSliceUvMax = uvMax;
            lastNineSliceBakeScaleX = bakeScale.x;
            lastNineSliceBakeScaleY = bakeScale.y;
        }
        public static WETextDataMesh CreateDefault(Entity target, Entity? parent = null)
            => new()
            {
                ValueData = new()
                {
                    DefaultValue = "NEW TEXT"
                },
                ScaleFormulae = new()
                {
                    defaultValue = new float3(1, 1, 1)
                }
            };

        public readonly bool IsDirty() => dirty;
        public readonly bool IsTemplateDirty() => templateDirty;
        public void ClearTemplateDirty() => templateDirty = false;

        public WETextDataMesh UpdateBRI(IBasicRenderInformation ibri, string text)
        {
            if (ValueData.IsEmpty)
            {
                ResetBri();
                dirty = false;
                return this;
            }
            var previousUnique = basicRenderInformation.IsAllocated
                ? basicRenderInformation.Target as PrimitiveRenderInformation
                : null;
            if (ibri is PrimitiveRenderInformation bri)
            {
                if (bri.m_sizeMetersUnscaled.x < 0 && !bri.IsError && bri.m_refText != "") return this;
                if (basicRenderInformation.IsAllocated) basicRenderInformation.Free();
                basicRenderInformation = default;
                basicRenderInformation = GCHandle.Alloc(bri, GCHandleType.Weak);
                if (bri.IsDynamicNineSliceMesh)
                    bri.AtlasForVT?.RegisterDynamicNineSliceBri(bri);
                BriGuid = bri.Guid;
                Bounds = bri.Bounds;
                BriWidthMetersUnscaled = bri.m_sizeMetersUnscaled.x;
                LastErrorStr = bri.IsError ? (FixedString512Bytes)text : default;
                dirty = false;
                MinLod = 0;
                QueueDisposeReplacedUniqueBri(previousUnique, bri);
                return this;
            }
            else
            {
                if (basicRenderInformation.IsAllocated) basicRenderInformation.Free();
                basicRenderInformation = GCHandle.Alloc(ibri, GCHandleType.Weak);
                BriGuid = ibri.Guid;
                Bounds = ibri.Bounds;
                BriWidthMetersUnscaled = 1;
                LastErrorStr = default;
                dirty = false;
                QueueDisposeReplacedUniqueBri(previousUnique, ibri);
                return this;
            }
        }

        private static void ReleaseDynamicNineSliceBri(PrimitiveRenderInformation pri)
        {
            if (pri is null || !pri.IsDynamicNineSliceMesh) return;
            pri.AtlasForVT?.UnregisterDynamicNineSliceBri(pri);
            PrimitiveRenderInformation.QueueDispose(pri);
        }

        private static void QueueDisposeReplacedUniqueBri(PrimitiveRenderInformation previous, IBasicRenderInformation replacement)
        {
            if (previous != null && previous.IsDynamicNineSliceMesh && !ReferenceEquals(previous, replacement))
                ReleaseDynamicNineSliceBri(previous);
        }

        public void Dispose()
        {
            if (RenderInformation is PrimitiveRenderInformation pri && pri.IsDynamicNineSliceMesh)
                ReleaseDynamicNineSliceBri(pri);
            if (basicRenderInformation.IsAllocated) basicRenderInformation.Free();
            basicRenderInformation = default;
            BriGuid = default;
            nineSliceCacheValid = false;

        }

        public bool UpdateFormulaes(EntityManager em, Entity geometryEntity, Dictionary<string, string> vars, List<IBasicRenderInformation> pendingDispose)
            => UpdateFormulaes(new EntityManagerECSReader(em), geometryEntity, vars, pendingDispose);

        public bool UpdateFormulaes(IECSReader reader, Entity geometryEntity, Dictionary<string, string> vars, List<IBasicRenderInformation> pendingDispose)
        {
            if (HasBRI)
            {
                IBasicRenderInformation ibri = basicRenderInformation.Target as IBasicRenderInformation;
                if (ibri is null || !ibri.IsValid() || ibri.Guid != BriGuid)
                {
                    if (ibri != null && !ibri.IsValid())
                    {
                        // Destroy must not run inside IJobChunk.Execute; caller flushes after Run.
                        pendingDispose.Add(ibri);
                    }
                    basicRenderInformation.Free();
                    basicRenderInformation = default;
                    BriGuid = default;
                    dirty = true;
                    return true;
                }
            }
            bool result = false;
            switch (textType)
            {
                case WESimulationTextType.Text:
                    if (originalName.Length > 0 && lastUpdateModReplacements != WETemplateManager.Instance.SpritesAndLayoutsDataVersion)
                    {
                        lastUpdateModReplacements = WETemplateManager.Instance.SpritesAndLayoutsDataVersion;
                        fontName = WETemplateManager.Instance.GetFontFor(originalName.ToString(), fontName, ref result);
                    }
                    result |= valueData.UpdateEffectiveValue(reader, geometryEntity, vars) | MaxWidthMeters.UpdateEffectiveValue(reader, geometryEntity, vars);
                    break;
                case WESimulationTextType.Image:
                    if (originalName.Length > 0 && lastUpdateModReplacements != WETemplateManager.Instance.SpritesAndLayoutsDataVersion)
                    {
                        lastUpdateModReplacements = WETemplateManager.Instance.SpritesAndLayoutsDataVersion;
                        atlas = WETemplateManager.Instance.GetAtlasFor(originalName.ToString(), atlas, ref result);
                        if (HasBRI && (RenderInformation?.IsError ?? false))
                        {
                            result = true;
                        }
                    }
                    result |= CustomMeshName.UpdateEffectiveValue(reader, geometryEntity, vars) | valueData.UpdateEffectiveValue(reader, geometryEntity, (RenderInformation?.IsError ?? false) ? LastErrorStr.ToString() : valueData.EffectiveValue.ToString(), vars);
                    break;
                case WESimulationTextType.NineSlice:
                    if (originalName.Length > 0 && lastUpdateModReplacements != WETemplateManager.Instance.SpritesAndLayoutsDataVersion)
                    {
                        lastUpdateModReplacements = WETemplateManager.Instance.SpritesAndLayoutsDataVersion;
                        atlas = WETemplateManager.Instance.GetAtlasFor(originalName.ToString(), atlas, ref result);
                        if (HasBRI && (RenderInformation?.IsError ?? false))
                        {
                            result = true;
                        }
                    }
                    result |= valueData.UpdateEffectiveValue(reader, geometryEntity, (RenderInformation?.IsError ?? false) ? LastErrorStr.ToString() : valueData.EffectiveValue.ToString(), vars);
                    result |= SliceBorderPixels.UpdateEffectiveValue(reader, geometryEntity, vars);
                    break;
                case WESimulationTextType.Placeholder:
                    if (originalName.Length > 0 && lastUpdateModReplacements != WETemplateManager.Instance.SpritesAndLayoutsDataVersion)
                    {
                        lastUpdateModReplacements = WETemplateManager.Instance.SpritesAndLayoutsDataVersion;
                        valueData.DefaultValue = WETemplateManager.Instance.GetTemplateFor(originalName.ToString(), valueData.DefaultValue, ref result).ToString();
                    }
                    result |= valueData.UpdateEffectiveValue(reader, geometryEntity, vars);
                    break;
                case WESimulationTextType.GameProp:
                    result |= valueData.UpdateEffectiveValue(reader, geometryEntity, vars);
                    break;
                case WESimulationTextType.WhiteTexture:
                case WESimulationTextType.WhiteCube:
                    templateDirty = dirty = false;
                    return true;
                case WESimulationTextType.MatrixTransform:
                    OffsetPositionFormulae.UpdateEffectiveValue(reader, geometryEntity, vars);
                    OffsetRotationFormulae.UpdateEffectiveValue(reader, geometryEntity, vars);
                    ScaleFormulae.UpdateEffectiveValue(reader, geometryEntity, vars);
                    return true;
                default:
                    return true;
            }
            if (result) templateDirty = dirty = true;
            return result;
        }

        public readonly void CollectFormulaHealth(Dictionary<string, int> result)
        {
            result["mesh.valueData"] = valueData.formulaeCompilationStatus;
            result["mesh.customMeshName"] = CustomMeshName.formulaeCompilationStatus;
            result["mesh.maxWidthMeters"] = MaxWidthMeters.formulaeCompilationStatus;
            result["mesh.offsetPosition"] = OffsetPositionFormulae.formulaeCompilationStatus;
            result["mesh.offsetRotation"] = OffsetRotationFormulae.formulaeCompilationStatus;
            result["mesh.scale"] = ScaleFormulae.formulaeCompilationStatus;
            result["mesh.sliceBorderPixels"] = SliceBorderPixels.formulaeCompilationStatus;
        }

        public static Entity GetTargetEntityEffective(Entity target, EntityManager em, bool fullRecursive = false)
        {
            return em.TryGetComponent<WETextDataMain>(target, out var weDataMain) && em.TryGetComponent<WETextDataMesh>(target, out var weDataMesh)
                ? (fullRecursive || weDataMesh.textType == WESimulationTextType.Archetype) && weDataMain.TargetEntity != target
                    ? GetTargetEntityEffective(weDataMain.TargetEntity, em)
                    : em.TryGetComponent<WETextDataMain>(weDataMain.ParentEntity, out var weDataParent) && weDataMesh.textType == WESimulationTextType.Placeholder
                    ? GetTargetEntityEffective(weDataParent.TargetEntity, em)
                    : weDataMain.TargetEntity
                : target;
        }


        public IBasicRenderInformation RenderInformation
        {
            get
            {
                if (basicRenderInformation.IsAllocated && basicRenderInformation.Target is IBasicRenderInformation bri && bri.IsValid())
                    return bri;
                return null;
            }
        }

        public string Text { readonly get => valueData.DefaultValue.ToString(); set { valueData.DefaultValue = value; valueData.ApplyFixedDefault(); dirty = true; } }
        public readonly FixedString512Bytes EffectiveText => valueData.EffectiveValue;
    }
}