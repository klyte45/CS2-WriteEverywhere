using Belzont.Utils;
using Colossal.Entities;
using System;
using Unity.Entities;
using Unity.Mathematics;
using static BelzontWE.WEFormulaeHelper;
using static BelzontWE.WETextDataTransform;

namespace BelzontWE
{
    public partial class WETextDataTransformController : WETextDataBaseController
    {
        private const string PREFIX = "dataTransform.";
        private WEWorldPickerController m_pickerController;

        public MultiUIValueBinding<float3, float[]> CurrentScale { get; private set; }
        public MultiUIValueBinding<string> CurrentScaleFormulaeStr { get; private set; }
        public MultiUIValueBinding<int> CurrentScaleFormulaeCompileResult { get; private set; }
        public MultiUIValueBinding<string[]> CurrentScaleFormulaeCompileResultErrorArgs { get; private set; }
        public MultiUIValueBinding<float3, float[]> CurrentRotation { get; private set; }
        public MultiUIValueBinding<float3, float[]> CurrentPosition { get; private set; }
        public MultiUIValueBinding<WEPlacementPivot, int> Pivot { get; private set; }
        public MultiUIValueBinding<bool> UseAbsoluteSizeEditing { get; private set; }

        public MultiUIValueBinding<bool> UseFormulaeToCheckIfDraw { get; private set; }
        public MultiUIValueBinding<float> MustDrawFn { get; private set; }
        public MultiUIValueBinding<string> MustDrawFnFormulaeStr { get; private set; }
        public MultiUIValueBinding<int> MustDrawFnFormulaeCompileResult { get; private set; }
        public MultiUIValueBinding<string[]> MustDrawFnFormulaeCompileResultErrorArgs { get; private set; }

        public MultiUIValueBinding<ArrayInstancingAxisOrder, int> ArrayAxisGrowthOrder { get; private set; }

        public MultiUIValueBinding<WEZPlacementPivot, int> PivotZ { get; private set; }
        public MultiUIValueBinding<WEPlacementAlignment, int> AlignmentX { get; private set; }
        public MultiUIValueBinding<WEPlacementAlignment, int> AlignmentY { get; private set; }
        public MultiUIValueBinding<WEPlacementAlignment, int> AlignmentZ { get; private set; }

        public MultiUIValueBinding<int> InstanceCount { get; private set; }
        public MultiUIValueBinding<string> InstanceCountFormulaeStr { get; private set; }
        public MultiUIValueBinding<int> InstanceCountFormulaeCompileResult { get; private set; }
        public MultiUIValueBinding<string[]> InstanceCountFormulaeCompileResultErrorArgs { get; private set; }



        public MultiUIValueBinding<int3, int[]> ArrayInstancing { get; private set; }
        public MultiUIValueBinding<string> ArrayInstancingFormulaeStr { get; private set; }
        public MultiUIValueBinding<int> ArrayInstancingFormulaeCompileResult { get; private set; }
        public MultiUIValueBinding<string[]> ArrayInstancingFormulaeCompileResultErrorArgs { get; private set; }


        public MultiUIValueBinding<float3, float[]> ArrayInstancingGapMeters { get; private set; }
        public MultiUIValueBinding<string> ArrayInstancingGapMetersFormulaeStr { get; private set; }
        public MultiUIValueBinding<int> ArrayInstancingGapMetersFormulaeCompileResult { get; private set; }
        public MultiUIValueBinding<string[]> ArrayInstancingGapMetersFormulaeCompileResultErrorArgs { get; private set; }

        /// <summary>PSL: when true, freeze inherits to children (default false).</summary>
        public MultiUIValueBinding<bool> PropagateFormulaeFrozen { get; private set; }

        /// <summary>PSL update-group membership (empty = not PSL).</summary>
        public MultiUIValueBinding<uint[]> UpdateGroups { get; private set; }

        /// <summary>True when an ancestor propagates freeze to this item (local group editor should disable).</summary>
        public MultiUIValueBinding<bool> InheritedFormulaeFrozen { get; private set; }

        protected override void DoInitValueBindings(Action<string, object[]> EventCaller, Action<string, Delegate> CallBinder)
        {
            m_pickerController = World.GetExistingSystemManaged<WEWorldPickerController>();

            CurrentScale = new(default, $"{PREFIX}{nameof(CurrentScale)}", EventCaller, CallBinder, (x, _) => new[] { x.x, x.y, x.z }, (x, binding) =>
            {
                var scale = new float3(x[0], x[1], x[2]);
                return math.all(math.isfinite(scale)) ? scale : binding.Value;
            });
            CurrentScaleFormulaeStr = new(default, $"{PREFIX}{nameof(CurrentScaleFormulaeStr)}", EventCaller, CallBinder);
            CurrentScaleFormulaeCompileResult = new(default, $"{PREFIX}{nameof(CurrentScaleFormulaeCompileResult)}", EventCaller, CallBinder);
            CurrentScaleFormulaeCompileResultErrorArgs = new(default, $"{PREFIX}{nameof(CurrentScaleFormulaeCompileResultErrorArgs)}", EventCaller, CallBinder);
            CurrentRotation = new(default, $"{PREFIX}{nameof(CurrentRotation)}", EventCaller, CallBinder, (x, _) => new[] { x.x, x.y, x.z }, (x, _) => new float3(x[0], x[1], x[2]));
            CurrentPosition = new(default, $"{PREFIX}{nameof(CurrentPosition)}", EventCaller, CallBinder, (x, _) => new[] { x.x, x.y, x.z }, (x, _) => new float3(x[0], x[1], x[2]));
            UseAbsoluteSizeEditing = new(default, $"{PREFIX}{nameof(UseAbsoluteSizeEditing)}", EventCaller, CallBinder);
            Pivot = new(default, $"{PREFIX}{nameof(Pivot)}", EventCaller, CallBinder, (x, _) => (int)x, (x, _) => (WEPlacementPivot)x);
            UseFormulaeToCheckIfDraw = new(default, $"{PREFIX}{nameof(UseFormulaeToCheckIfDraw)}", EventCaller, CallBinder);
            MustDrawFn = new(default, $"{PREFIX}{nameof(MustDrawFn)}", EventCaller, CallBinder);
            MustDrawFnFormulaeStr = new(default, $"{PREFIX}{nameof(MustDrawFnFormulaeStr)}", EventCaller, CallBinder);
            MustDrawFnFormulaeCompileResult = new(default, $"{PREFIX}{nameof(MustDrawFnFormulaeCompileResult)}", EventCaller, CallBinder);
            MustDrawFnFormulaeCompileResultErrorArgs = new(default, $"{PREFIX}{nameof(MustDrawFnFormulaeCompileResultErrorArgs)}", EventCaller, CallBinder);


            PivotZ = new(default, $"{PREFIX}{nameof(PivotZ)}", EventCaller, CallBinder, (x, _) => (int)x, (x, _) => (WEZPlacementPivot)x);
            AlignmentX = new(default, $"{PREFIX}{nameof(AlignmentX)}", EventCaller, CallBinder, (x, _) => (int)x, (x, _) => (WEPlacementAlignment)x);
            AlignmentY = new(default, $"{PREFIX}{nameof(AlignmentY)}", EventCaller, CallBinder, (x, _) => (int)x, (x, _) => (WEPlacementAlignment)x);
            AlignmentZ = new(default, $"{PREFIX}{nameof(AlignmentZ)}", EventCaller, CallBinder, (x, _) => (int)x, (x, _) => (WEPlacementAlignment)x);


            InstanceCount = new(default, $"{PREFIX}{nameof(InstanceCount)}", EventCaller, CallBinder);
            InstanceCountFormulaeStr = new(default, $"{PREFIX}{nameof(InstanceCountFormulaeStr)}", EventCaller, CallBinder);
            InstanceCountFormulaeCompileResult = new(default, $"{PREFIX}{nameof(InstanceCountFormulaeCompileResult)}", EventCaller, CallBinder);
            InstanceCountFormulaeCompileResultErrorArgs = new(default, $"{PREFIX}{nameof(InstanceCountFormulaeCompileResultErrorArgs)}", EventCaller, CallBinder);

            ArrayInstancing = new(default, $"{PREFIX}{nameof(ArrayInstancing)}", EventCaller, CallBinder, (x, _) => new[] { x.x, x.y, x.z }, (x, _) => new int3(x[0], x[1], x[2]));
            ArrayInstancingFormulaeStr = new(default, $"{PREFIX}{nameof(ArrayInstancingFormulaeStr)}", EventCaller, CallBinder);
            ArrayInstancingFormulaeCompileResult = new(default, $"{PREFIX}{nameof(ArrayInstancingFormulaeCompileResult)}", EventCaller, CallBinder);
            ArrayInstancingFormulaeCompileResultErrorArgs = new(default, $"{PREFIX}{nameof(ArrayInstancingFormulaeCompileResultErrorArgs)}", EventCaller, CallBinder);


            ArrayInstancingGapMeters = new(default, $"{PREFIX}{nameof(ArrayInstancingGapMeters)}", EventCaller, CallBinder, (x, _) => new[] { x.x, x.y, x.z }, (x, _) => new float3(x[0], x[1], x[2]));
            ArrayInstancingGapMetersFormulaeStr = new(default, $"{PREFIX}{nameof(ArrayInstancingGapMetersFormulaeStr)}", EventCaller, CallBinder);
            ArrayInstancingGapMetersFormulaeCompileResult = new(default, $"{PREFIX}{nameof(ArrayInstancingGapMetersFormulaeCompileResult)}", EventCaller, CallBinder);
            ArrayInstancingGapMetersFormulaeCompileResultErrorArgs = new(default, $"{PREFIX}{nameof(ArrayInstancingGapMetersFormulaeCompileResultErrorArgs)}", EventCaller, CallBinder);


            ArrayAxisGrowthOrder = new(default, $"{PREFIX}{nameof(ArrayAxisGrowthOrder)}", EventCaller, CallBinder, (x, _) => (int)x, (x, _) => (ArrayInstancingAxisOrder)x);

            PropagateFormulaeFrozen = new(false, $"{PREFIX}{nameof(PropagateFormulaeFrozen)}", EventCaller, CallBinder);
            UpdateGroups = new(System.Array.Empty<uint>(), $"{PREFIX}{nameof(UpdateGroups)}", EventCaller, CallBinder);
            InheritedFormulaeFrozen = new(false, $"{PREFIX}{nameof(InheritedFormulaeFrozen)}", EventCaller, CallBinder);

            CallBinder($"{PREFIX}listRegisteredUpdateGroups", (Func<WEUpdateGroupListEntry[]>)ListRegisteredUpdateGroups);
            CallBinder($"{PREFIX}suggestUpdateGroupsFromFormulae", (Func<uint[]>)SuggestUpdateGroupsFromFormulae);


            // Position/rotation/scale/pivot/alignment are applied live in DrawTree — skip MarkItemDirtyForRendering
            // (that rebuilds text BRI and flashes while dragging). GameProp still refreshes via MarkTransformChanged.
            CurrentScale.OnScreenValueChanged += (x) => PickerController.EnqueueModification<float3, WETextDataTransform>(x, (x, currentItem) =>
            {
                currentItem.scaleFormulae.defaultValue = x;
                PickerController.MarkTransformChanged(m_pickerController.CurrentSubEntity.Value);
                return currentItem;
            }, markForRendering: false);
            SetupOnFormulaeChangedAction(PickerController, (ref WETextDataTransform data, string newFormulae, out string[] errorArgs) =>
            {
                if (EntityManager.TryGetComponent<WETextDataMesh>(m_pickerController.CurrentSubEntity.Value, out var mesh)
                    && mesh.TextType == WESimulationTextType.Placeholder)
                {
                    errorArgs = null;
                    return data.SetFormulaeScale(string.Empty, out errorArgs);
                }
                return data.SetFormulaeScale(newFormulae, out errorArgs);
            }, CurrentScaleFormulaeStr, CurrentScaleFormulaeCompileResult, CurrentScaleFormulaeCompileResultErrorArgs);
            CurrentScaleFormulaeStr.OnScreenValueChanged += (_) => PickerController.MarkNineSliceMeshRebuildIfNeeded(m_pickerController.CurrentSubEntity.Value);
            CurrentRotation.OnScreenValueChanged += (x) => PickerController.EnqueueModification<float3, WETextDataTransform>(x, (x, currentItem) =>
            {
                currentItem.offsetRotation = KMathUtils.UnityEulerToQuaternion(x);
                PickerController.MarkTransformChanged(m_pickerController.CurrentSubEntity.Value);
                return currentItem;
            }, markForRendering: false);
            CurrentPosition.OnScreenValueChanged += (x) => PickerController.EnqueueModification<float3, WETextDataTransform>(x, (x, currentItem) =>
            {
                currentItem.offsetPosition = x;
                PickerController.MarkTransformChanged(m_pickerController.CurrentSubEntity.Value);
                return currentItem;
            }, markForRendering: false);
            UseAbsoluteSizeEditing.OnScreenValueChanged += (x) => PickerController.EnqueueModification<bool, WETextDataTransform>(x, (x, currentItem) =>
            {
                currentItem.useAbsoluteSizeEditing = x;
                PickerController.MarkNineSliceMeshRebuildIfNeeded(m_pickerController.CurrentSubEntity.Value);
                return currentItem;
            }, markForRendering: false);
            Pivot.OnScreenValueChanged += (x) => PickerController.EnqueueModification<WEPlacementPivot, WETextDataTransform>(x, (x, currentItem) =>
            {
                currentItem.pivot = x;
                var sub = m_pickerController.CurrentSubEntity.Value;
                if (EntityManager.HasEnabledComponent<WEIsPlaceholder>(sub)) EntityManager.SafeSetComponentEnabled<WETemplateDirtyInstancing>(sub);
                PickerController.MarkTransformChanged(sub);
                return currentItem;
            }, markForRendering: false);
            UseFormulaeToCheckIfDraw.OnScreenValueChanged += (x) => PickerController.EnqueueModification<bool, WETextDataTransform>(x, (x, currentItem) => { currentItem.useFormulaeToCheckIfDraw = x; return currentItem; });
            SetupOnFormulaeChangedAction(PickerController, (ref WETextDataTransform data, string newFormulae, out string[] errorArgs) => data.SetFormulaeMustDraw(newFormulae, out errorArgs), MustDrawFnFormulaeStr, MustDrawFnFormulaeCompileResult, MustDrawFnFormulaeCompileResultErrorArgs);

            PivotZ.OnScreenValueChanged += (x) => PickerController.EnqueueModification<WEZPlacementPivot, WETextDataTransform>(x, (x, currentItem) =>
            {
                currentItem.pivotZ = x;
                var sub = m_pickerController.CurrentSubEntity.Value;
                if (EntityManager.HasEnabledComponent<WEIsPlaceholder>(sub)) EntityManager.SafeSetComponentEnabled<WETemplateDirtyInstancing>(sub);
                PickerController.MarkTransformChanged(sub);
                return currentItem;
            }, markForRendering: false);
            AlignmentX.OnScreenValueChanged += (x) => PickerController.EnqueueModification<WEPlacementAlignment, WETextDataTransform>(x, (x, currentItem) =>
            {
                currentItem.alignment = WEPlacementAligmentUtility.Encode(x, currentItem.alignment.GetY(), currentItem.alignment.GetZ());
                var sub = m_pickerController.CurrentSubEntity.Value;
                if (EntityManager.HasEnabledComponent<WEIsPlaceholder>(sub)) EntityManager.SafeSetComponentEnabled<WETemplateDirtyInstancing>(sub);
                PickerController.MarkTransformChanged(sub);
                return currentItem;
            }, markForRendering: false);
            AlignmentY.OnScreenValueChanged += (x) => PickerController.EnqueueModification<WEPlacementAlignment, WETextDataTransform>(x, (x, currentItem) =>
            {
                currentItem.alignment = WEPlacementAligmentUtility.Encode(currentItem.alignment.GetX(), x, currentItem.alignment.GetZ());
                var sub = m_pickerController.CurrentSubEntity.Value;
                if (EntityManager.HasEnabledComponent<WEIsPlaceholder>(sub)) EntityManager.SafeSetComponentEnabled<WETemplateDirtyInstancing>(sub);
                PickerController.MarkTransformChanged(sub);
                return currentItem;
            }, markForRendering: false);
            AlignmentZ.OnScreenValueChanged += (x) => PickerController.EnqueueModification<WEPlacementAlignment, WETextDataTransform>(x, (x, currentItem) =>
            {
                currentItem.alignment = WEPlacementAligmentUtility.Encode(currentItem.alignment.GetX(), currentItem.alignment.GetY(), x);
                var sub = m_pickerController.CurrentSubEntity.Value;
                if (EntityManager.HasEnabledComponent<WEIsPlaceholder>(sub)) EntityManager.SafeSetComponentEnabled<WETemplateDirtyInstancing>(sub);
                PickerController.MarkTransformChanged(sub);
                return currentItem;
            }, markForRendering: false);

            InstanceCount.OnScreenValueChanged += (x) => PickerController.EnqueueModification<int, WETextDataTransform>(x, (x, currentItem) => { currentItem.DefaultInstanceCount = x; return currentItem; });
            ArrayInstancing.OnScreenValueChanged += (x) => PickerController.EnqueueModification<int3, WETextDataTransform>(x, (x, currentItem) => { currentItem.arrayInstancingCount.defaultValue = x; EntityManager.SafeSetComponentEnabled<WETemplateDirtyInstancing>(m_pickerController.CurrentSubEntity.Value); ; return currentItem; });
            ArrayInstancingGapMeters.OnScreenValueChanged += (x) => PickerController.EnqueueModification<float3, WETextDataTransform>(x, (x, currentItem) => { currentItem.arrayInstancingGapMeters.defaultValue = x; EntityManager.SafeSetComponentEnabled<WETemplateDirtyInstancing>(m_pickerController.CurrentSubEntity.Value); return currentItem; });

            SetupOnFormulaeChangedAction(PickerController, (ref WETextDataTransform data, string newFormulae, out string[] errorArgs) => data.SetFormulaeInstanceCount(newFormulae, out errorArgs), InstanceCountFormulaeStr, InstanceCountFormulaeCompileResult, InstanceCountFormulaeCompileResultErrorArgs);


            SetupOnFormulaeChangedAction(PickerController, (ref WETextDataTransform data, string newFormulae, out string[] errorArgs) => data.SetFormulaeArrayInstancingCount(newFormulae, out errorArgs), ArrayInstancingFormulaeStr, ArrayInstancingFormulaeCompileResult, ArrayInstancingFormulaeCompileResultErrorArgs);


            SetupOnFormulaeChangedAction(PickerController, (ref WETextDataTransform data, string newFormulae, out string[] errorArgs) => data.SetFormulaeArrayInstancingGapMeters(newFormulae, out errorArgs), ArrayInstancingGapMetersFormulaeStr, ArrayInstancingGapMetersFormulaeCompileResult, ArrayInstancingGapMetersFormulaeCompileResultErrorArgs);


            ArrayAxisGrowthOrder.OnScreenValueChanged += (x) => PickerController.EnqueueModification<ArrayInstancingAxisOrder, WETextDataTransform>(x, (x, currentItem) => { currentItem.arrayAxisGrowthOrder = x; EntityManager.SafeSetComponentEnabled<WETemplateDirtyInstancing>(m_pickerController.CurrentSubEntity.Value); return currentItem; });

            PropagateFormulaeFrozen.OnScreenValueChanged += (x) => PickerController.EnqueueModification<bool, WETextDataTransform>(x, (x, currentItem) => { currentItem.propagateFormulaeFrozen = x; return currentItem; }, markForRendering: false);
            UpdateGroups.OnScreenValueChanged += (ids) =>
            {
                if (!PickerController.IsValidEditingItem()) return;
                var subEntity = m_pickerController.CurrentSubEntity.Value;
                var idsCopy = ids ?? System.Array.Empty<uint>();
                PickerController.EnqueueAction(() =>
                {
                    WEUpdateGroup.SetIds(EntityManager, subEntity, idsCopy);
                    PickerController.MarkItemDirtyForRendering(subEntity);
                });
            };

        }

        public override void OnCurrentItemChanged(Entity entity)
        {
            EntityManager.TryGetComponent<WETextDataTransform>(entity, out var transform);

            CurrentPosition.Value = transform.offsetPosition;
            CurrentRotation.Value = KMathUtils.UnityQuaternionToEuler(transform.offsetRotation);
            CurrentScale.Value = transform.scaleFormulae.defaultValue;
            ResetScreenFormulaeValue(transform.ScaleFormulae, CurrentScaleFormulaeStr, CurrentScaleFormulaeCompileResult, CurrentScaleFormulaeCompileResultErrorArgs);
            UseAbsoluteSizeEditing.Value = transform.useAbsoluteSizeEditing;
            Pivot.Value = transform.pivot;
            UseFormulaeToCheckIfDraw.Value = transform.useFormulaeToCheckIfDraw;
            PropagateFormulaeFrozen.Value = transform.propagateFormulaeFrozen;
            UpdateGroups.Value = WEUpdateGroup.GetIds(EntityManager, entity);
            InheritedFormulaeFrozen.Value = ComputeInheritedFormulaeFrozen(entity);
            ResetScreenFormulaeValue(transform.MustDrawFormulae, MustDrawFnFormulaeStr, MustDrawFnFormulaeCompileResult, MustDrawFnFormulaeCompileResultErrorArgs);

            ArrayInstancing.Value = transform.ArrayInstancing;
            ArrayAxisGrowthOrder.Value = transform.arrayAxisGrowthOrder;
            PivotZ.Value = transform.pivotZ;
            AlignmentX.Value = transform.alignment.GetX();
            AlignmentY.Value = transform.alignment.GetY();
            AlignmentZ.Value = transform.alignment.GetZ();
            ResetScreenFormulaeValue(transform.InstanceCountFn.Formulae, InstanceCountFormulaeStr, InstanceCountFormulaeCompileResult, InstanceCountFormulaeCompileResultErrorArgs);
            ResetScreenFormulaeValue(transform.arrayInstancingCount.Formulae, ArrayInstancingFormulaeStr, ArrayInstancingFormulaeCompileResult, ArrayInstancingFormulaeCompileResultErrorArgs);
            ResetScreenFormulaeValue(transform.arrayInstancingGapMeters.Formulae, ArrayInstancingGapMetersFormulaeStr, ArrayInstancingGapMetersFormulaeCompileResult, ArrayInstancingGapMetersFormulaeCompileResultErrorArgs);
            InstanceCount.Value = transform.DefaultInstanceCount;
            ArrayInstancing.Value = transform.arrayInstancingCount.defaultValue;
            ArrayInstancingGapMeters.Value = transform.arrayInstancingGapMeters.defaultValue;
        }

        private static WEUpdateGroupListEntry[] ListRegisteredUpdateGroups()
        {
            var snap = WEUpdateGroupRegistry.SnapshotRegisteredLocales();
            var result = new WEUpdateGroupListEntry[snap.Count];
            int i = 0;
            foreach (var kv in snap)
            {
                result[i++] = new WEUpdateGroupListEntry
                {
                    id = kv.Key,
                    hex = BelzontWE.Utils.WEUpdateGroupIdFormatting.ToXmlHex(kv.Key),
                    localeKey = kv.Value ?? ""
                };
            }
            return result;
        }

        /// <summary>Union of <see cref="WEFormulaAttribute.RequiredUpdateGroups"/> from formulae on the current sub-entity.</summary>
        private uint[] SuggestUpdateGroupsFromFormulae()
        {
            var entity = m_pickerController?.CurrentSubEntity?.Value ?? Entity.Null;
            if (entity == Entity.Null) return System.Array.Empty<uint>();
            return WEUpdateGroupFormulaAnnotations.CollectRequiredGroups(EntityManager, entity);
        }

        private bool ComputeInheritedFormulaeFrozen(Entity entity)
        {
            if (!EntityManager.TryGetComponent<WETextDataMain>(entity, out var main) || main.ParentEntity == Entity.Null)
                return false;
            return ComputeFormulaeFrozenAt(main.ParentEntity)
                && EntityManager.TryGetComponent<WETextDataTransform>(main.ParentEntity, out var parentTransform)
                && parentTransform.propagateFormulaeFrozen;
        }

        private bool ComputeFormulaeFrozenAt(Entity entity)
        {
            if (ComputeInheritedFormulaeFrozen(entity)) return true;
            var ids = WEUpdateGroup.GetIds(EntityManager, entity);
            return ids.Length > 0 && EntityManager.HasEnabledComponent<WEFormulaeFrozen>(entity);
        }
    }

    public class WEUpdateGroupListEntry
    {
        public uint id;
        public string hex;
        public string localeKey;
    }
}