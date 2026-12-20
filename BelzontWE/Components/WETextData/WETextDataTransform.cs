using BelzontWE.Utils;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Mathematics;

namespace BelzontWE
{
    public struct WETextDataTransform : IComponentData
    {
        public float3 offsetPosition;
        public quaternion offsetRotation;
        public WETextDataValueFloat3 scaleFormulae;
        public readonly float3 EffectiveScale => scaleFormulae.EffectiveOrDefault();

        public readonly float3 GetEffectiveScale(WESimulationTextType textType)
            => WESimulationTextTypeExtensions.SupportsTransformScaleFormulae(textType)
                ? scaleFormulae.EffectiveOrDefault()
                : scaleFormulae.defaultValue;
        public WEPlacementPivot pivot;
        public WEZPlacementPivot pivotZ;
        public WEPlacementAlignment alignment;
        public bool useAbsoluteSizeEditing;

        /// <summary>
        /// When true (default), a Frozen visit passes inherited formulae-frozen state to children.
        /// When false, this node may be frozen while children keep independent formulae updates.
        /// </summary>
        public bool propagateFormulaeFrozen;

        public bool useFormulaeToCheckIfDraw;
        private bool lastUpdateUseFormulaeToCheckIfDraw;
        private WETextDataValueFloat mustDrawFn;
        private WETextDataValueInt instanceCount;


        public readonly bool MustDraw => !useFormulaeToCheckIfDraw || mustDrawFn.EffectiveValue > 0;
        public string MustDrawFormulae => mustDrawFn.Formulae;
        public string ScaleFormulae => scaleFormulae.Formulae;
        internal WETextDataValueFloat3 ScaleFormulaeValue => scaleFormulae;
        internal WETextDataValueFloat MustDrawFn { readonly get => mustDrawFn; set => mustDrawFn = value; }
        public WETextDataValueInt InstanceCountFn { readonly get => instanceCount; set => instanceCount = value; }
        public int DefaultInstanceCount
        {
            readonly get => instanceCount.defaultValue;
            set => instanceCount.defaultValue = value;
        }
        public readonly float3 PivotAsFloat3 => new(pivot switch
        {
            WEPlacementPivot.TopLeft => new float2(0, 0),
            WEPlacementPivot.TopCenter => new float2(.5f, 0),
            WEPlacementPivot.TopRight => new float2(1, 0),
            WEPlacementPivot.MiddleLeft => new float2(0, .5f),
            WEPlacementPivot.MiddleCenter => new float2(.5f, .5f),
            WEPlacementPivot.MiddleRight => new float2(1, .5f),
            WEPlacementPivot.BottomLeft => new float2(0, 1),
            WEPlacementPivot.BottomCenter => new float2(.5f, 1),
            WEPlacementPivot.BottomRight => new float2(1, 1),
            _ => default,
        },
            pivotZ switch
            {
                WEZPlacementPivot.Front => 0,
                WEZPlacementPivot.Middle => .5f,
                WEZPlacementPivot.Back => 1,
                _ => 0,
            });
        public enum ArrayInstancingAxisOrder
        {
            XYZ,
            XZY,
            YXZ,
            YZX,
            ZXY,
            ZYX
        }
        public WETextDataValueInt3 arrayInstancingCount;
        public readonly int3 ArrayInstancing => math.clamp(arrayInstancingCount.EffectiveValue, new(1, 1, 1), new(100, 100, 100));
        public WETextDataValueFloat3 arrayInstancingGapMeters;
        public ArrayInstancingAxisOrder arrayAxisGrowthOrder;
        internal readonly float3[] SpacingByAxisOrder
        {
            get
            {
                var spacing = arrayInstancingGapMeters.EffectiveValue;
                return arrayAxisGrowthOrder switch
                {
                    ArrayInstancingAxisOrder.XYZ => new float3[]
                        {
                        new(spacing.x, 0, 0),
                        new(0, spacing.y, 0),
                        new(0, 0, spacing.z),
                        },
                    ArrayInstancingAxisOrder.XZY => new float3[]
                        {
                        new(spacing.x, 0, 0),
                        new(0, 0, spacing.z),
                        new(0, spacing.y, 0),
                        },
                    ArrayInstancingAxisOrder.YXZ => new float3[]
                        {
                        new(0, spacing.y, 0),
                        new(spacing.x, 0, 0),
                        new(0, 0, spacing.z),
                        },
                    ArrayInstancingAxisOrder.YZX => new float3[]
                        {
                        new(0, spacing.y, 0),
                        new(0, 0, spacing.z),
                        new(spacing.x, 0, 0),
                        },
                    ArrayInstancingAxisOrder.ZXY => new float3[]
                        {
                        new(0, 0, spacing.z),
                        new(spacing.x, 0, 0),
                        new(0, spacing.y, 0),
                        },
                    ArrayInstancingAxisOrder.ZYX => new float3[]
                        {
                        new(0, 0, spacing.z),
                        new(0, spacing.y, 0),
                        new(spacing.x, 0, 0),
                        },
                    _ => null,
                };
            }
        }

        internal readonly int3 InstanceCountByAxisOrder
            => arrayAxisGrowthOrder switch
            {
                ArrayInstancingAxisOrder.XYZ => ArrayInstancing,
                ArrayInstancingAxisOrder.XZY => ArrayInstancing.xzy,
                ArrayInstancingAxisOrder.YXZ => ArrayInstancing.yxz,
                ArrayInstancingAxisOrder.YZX => ArrayInstancing.yzx,
                ArrayInstancingAxisOrder.ZXY => ArrayInstancing.zxy,
                ArrayInstancingAxisOrder.ZYX => ArrayInstancing.zyx,
                _ => default,
            };
        internal (WEPlacementAlignment m, WEPlacementAlignment n, WEPlacementAlignment o) AlignmentByAxisOrder
            => arrayAxisGrowthOrder switch
            {
                ArrayInstancingAxisOrder.XYZ => (alignment.GetX(), alignment.GetY(), alignment.GetZ()),
                ArrayInstancingAxisOrder.XZY => (alignment.GetX(), alignment.GetZ(), alignment.GetY()),
                ArrayInstancingAxisOrder.YXZ => (alignment.GetY(), alignment.GetX(), alignment.GetZ()),
                ArrayInstancingAxisOrder.YZX => (alignment.GetY(), alignment.GetZ(), alignment.GetX()),
                ArrayInstancingAxisOrder.ZXY => (alignment.GetZ(), alignment.GetX(), alignment.GetY()),
                ArrayInstancingAxisOrder.ZYX => (alignment.GetZ(), alignment.GetY(), alignment.GetX()),
                _ => default,
            };


        public int SetFormulaeMustDraw(string value, out string[] cmpErr) => mustDrawFn.SetFormulae(value, out cmpErr);
        public int SetFormulaeScale(string value, out string[] cmpErr) => scaleFormulae.SetFormulae(value, out cmpErr);
        public int SetFormulaeInstanceCount(string value, out string[] cmpErr) => instanceCount.SetFormulae(value, out cmpErr);
        public int SetFormulaeArrayInstancingCount(string value, out string[] cmpErr) => arrayInstancingCount.SetFormulae(value, out cmpErr);
        public int SetFormulaeArrayInstancingGapMeters(string value, out string[] cmpErr) => arrayInstancingGapMeters.SetFormulae(value, out cmpErr);

        public bool UpdateFormulae(EntityManager em, Entity geometryEntity, Dictionary<string, string> vars, bool updateCounter, WESimulationTextType textType)
            => UpdateFormulae(new EntityManagerECSReader(em), geometryEntity, vars, updateCounter, textType);

        public bool UpdateFormulae(IECSReader reader, Entity geometryEntity, Dictionary<string, string> vars, bool updateCounter, WESimulationTextType textType)
        {
            var changed = lastUpdateUseFormulaeToCheckIfDraw != useFormulaeToCheckIfDraw;
            lastUpdateUseFormulaeToCheckIfDraw = useFormulaeToCheckIfDraw;
            changed |= useFormulaeToCheckIfDraw && mustDrawFn.UpdateEffectiveValue(reader, geometryEntity, vars);
            if (WESimulationTextTypeExtensions.SupportsTransformScaleFormulae(textType))
                changed |= scaleFormulae.UpdateEffectiveValue(reader, geometryEntity, vars);
            if (updateCounter)
            {
                changed |= instanceCount.UpdateEffectiveValue(reader, geometryEntity, vars) | arrayInstancingGapMeters.UpdateEffectiveValue(reader, geometryEntity, vars) | arrayInstancingCount.UpdateEffectiveValue(reader, geometryEntity, vars);
            }
            return changed;
        }

        public readonly void CollectFormulaHealth(Dictionary<string, int> result, WESimulationTextType textType)
        {
            result["transform.mustDraw"] = mustDrawFn.formulaeCompilationStatus;
            result["transform.instanceCount"] = instanceCount.formulaeCompilationStatus;
            if (WESimulationTextTypeExtensions.SupportsTransformScaleFormulae(textType))
                result["transform.scale"] = scaleFormulae.formulaeCompilationStatus;
        }

        public static WETextDataTransform CreateDefault(Entity target, Entity? parent = null)
            => new()
            {
                offsetPosition = new(0, 0, 0),
                offsetRotation = new(0, 0, 0, 1),
                scaleFormulae = new()
                {
                    defaultValue = new float3(1, 1, 1)
                },
                pivot = WEPlacementPivot.MiddleCenter,
                propagateFormulaeFrozen = false,
                mustDrawFn = new WETextDataValueFloat
                {
                    defaultValue = 1
                },
                arrayInstancingCount = new()
                {
                    defaultValue = new int3(1, 1, 1)
                },
                instanceCount = new()
                {
                    defaultValue = -1
                },
                pivotZ = WEZPlacementPivot.Middle
            };

    }
}