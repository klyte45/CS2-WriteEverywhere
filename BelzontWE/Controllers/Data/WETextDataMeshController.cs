using Belzont.Utils;
using BelzontWE.Sprites;
using Colossal.Entities;
using Game.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Entities;
using Unity.Mathematics;

using static BelzontWE.WEFormulaeHelper;
namespace BelzontWE
{
    public partial class WETextDataMeshController : WETextDataBaseController
    {
        private const string PREFIX = "dataMesh.";

        private NameSystem m_nameSystem;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_nameSystem = World.GetExistingSystemManaged<NameSystem>();
        }
        public MultiUIValueBinding<string> ValueText { get; private set; }
        public MultiUIValueBinding<string> SelectedFont { get; private set; }
        public MultiUIValueBinding<int> TextSourceType { get; private set; }
        public MultiUIValueBinding<string> ImageAtlasName { get; private set; }
        public MultiUIValueBinding<bool> RescaleHeightOnTextOverflow { get; private set; }
        public MultiUIValueBinding<bool> ChildrenRefersToFrontFace { get; private set; }
        public MultiUIValueBinding<float> PixelsPerMeter { get; private set; }
        public MultiUIValueBinding<ushort4, int[]> SliceBorderPixels { get; private set; }
        public MultiUIValueBinding<string> SliceBorderPixelsFormulaeStr { get; private set; }
        public MultiUIValueBinding<int> SliceBorderPixelsFormulaeCompileResult { get; private set; }
        public MultiUIValueBinding<string[]> SliceBorderPixelsFormulaeCompileResultErrorArgs { get; private set; }


        public MultiUIValueBinding<string> ValueTextFormulaeStr { get; private set; }
        public MultiUIValueBinding<int> ValueTextFormulaeCompileResult { get; private set; }
        public MultiUIValueBinding<string[]> ValueTextFormulaeCompileResultErrorArgs { get; private set; }

        public MultiUIValueBinding<float> MaxWidth { get; private set; }
        public MultiUIValueBinding<string> MaxWidthFormulaeStr { get; private set; }
        public MultiUIValueBinding<int> MaxWidthFormulaeCompileResult { get; private set; }
        public MultiUIValueBinding<string[]> MaxWidthFormulaeCompileResultErrorArgs { get; private set; }



        public MultiUIValueBinding<float3, float[]> Scaler { get; private set; }
        public MultiUIValueBinding<string> ScalerFormulaeStr { get; private set; }
        public MultiUIValueBinding<int> ScalerFormulaeCompileResult { get; private set; }
        public MultiUIValueBinding<string[]> ScalerFormulaeCompileResultErrorArgs { get; private set; }



        public MultiUIValueBinding<float3, float[]> OffsetPosition { get; private set; }
        public MultiUIValueBinding<string> OffsetPositionFormulaeStr { get; private set; }
        public MultiUIValueBinding<int> OffsetPositionFormulaeCompileResult { get; private set; }
        public MultiUIValueBinding<string[]> OffsetPositionFormulaeCompileResultErrorArgs { get; private set; }


        public MultiUIValueBinding<float3, float[]> OffsetRotation { get; private set; }
        public MultiUIValueBinding<string> OffsetRotationFormulaeStr { get; private set; }
        public MultiUIValueBinding<int> OffsetRotationFormulaeCompileResult { get; private set; }
        public MultiUIValueBinding<string[]> OffsetRotationFormulaeCompileResultErrorArgs { get; private set; }


        public MultiUIValueBinding<string> CustomMeshName { get; private set; }
        public MultiUIValueBinding<string> CustomMeshNameFormulaeStr { get; private set; }
        public MultiUIValueBinding<int> CustomMeshNameFormulaeCompileResult { get; private set; }
        public MultiUIValueBinding<string[]> CustomMeshNameFormulaeCompileResultErrorArgs { get; private set; }


        internal struct GamePropEntry
        {
            public string prefabName;
            public string localizedName;
        }

        internal static GamePropEntry[] SortGamePropEntries(IEnumerable<GamePropEntry> entries)
            => entries.OrderBy(x => x.localizedName, StringComparer.InvariantCultureIgnoreCase).ToArray();

        private GamePropEntry[] GetGamePropEntries()
        {
            return SortGamePropEntries(WETemplateManager.Instance.WEGamePropIndex
                .Select(kvp => new GamePropEntry { prefabName = kvp.Key, localizedName = m_nameSystem.GetName(kvp.Value).Translate() }));
        }

        protected override void DoInitValueBindings(Action<string, object[]> EventCaller, Action<string, Delegate> CallBinder)
        {
            CallBinder($"{PREFIX}getGamePropEntries", (Func<GamePropEntry[]>)GetGamePropEntries);
            ValueText = new(default, $"{PREFIX}{nameof(ValueText)}", EventCaller, CallBinder);
            SelectedFont = new(default, $"{PREFIX}{nameof(SelectedFont)}", EventCaller, CallBinder);
            TextSourceType = new(default, $"{PREFIX}{nameof(TextSourceType)}", EventCaller, CallBinder);
            ImageAtlasName = new(default, $"{PREFIX}{nameof(ImageAtlasName)}", EventCaller, CallBinder);
            RescaleHeightOnTextOverflow = new(default, $"{PREFIX}{nameof(RescaleHeightOnTextOverflow)}", EventCaller, CallBinder);
            ChildrenRefersToFrontFace = new(default, $"{PREFIX}{nameof(ChildrenRefersToFrontFace)}", EventCaller, CallBinder);
            PixelsPerMeter = new(default, $"{PREFIX}{nameof(PixelsPerMeter)}", EventCaller, CallBinder);
            SliceBorderPixels = new(default, $"{PREFIX}{nameof(SliceBorderPixels)}", EventCaller, CallBinder,
                (x, _) => new[] { (int)x.x, (int)x.y, (int)x.z, (int)x.w },
                (x, _) => x != null && x.Length == 4
                    ? new ushort4((ushort)math.clamp(x[0], 0, ushort.MaxValue), (ushort)math.clamp(x[1], 0, ushort.MaxValue), (ushort)math.clamp(x[2], 0, ushort.MaxValue), (ushort)math.clamp(x[3], 0, ushort.MaxValue))
                    : default);
            SliceBorderPixelsFormulaeStr = new(default, $"{PREFIX}{nameof(SliceBorderPixelsFormulaeStr)}", EventCaller, CallBinder);
            SliceBorderPixelsFormulaeCompileResult = new(default, $"{PREFIX}{nameof(SliceBorderPixelsFormulaeCompileResult)}", EventCaller, CallBinder);
            SliceBorderPixelsFormulaeCompileResultErrorArgs = new(default, $"{PREFIX}{nameof(SliceBorderPixelsFormulaeCompileResultErrorArgs)}", EventCaller, CallBinder);

            ValueTextFormulaeStr = new(default, $"{PREFIX}{nameof(ValueTextFormulaeStr)}", EventCaller, CallBinder);
            ValueTextFormulaeCompileResult = new(default, $"{PREFIX}{nameof(ValueTextFormulaeCompileResult)}", EventCaller, CallBinder);
            ValueTextFormulaeCompileResultErrorArgs = new(default, $"{PREFIX}{nameof(ValueTextFormulaeCompileResultErrorArgs)}", EventCaller, CallBinder);


            CustomMeshName = new(default, $"{PREFIX}{nameof(CustomMeshName)}", EventCaller, CallBinder);
            CustomMeshNameFormulaeStr = new(default, $"{PREFIX}{nameof(CustomMeshNameFormulaeStr)}", EventCaller, CallBinder);
            CustomMeshNameFormulaeCompileResult = new(default, $"{PREFIX}{nameof(CustomMeshNameFormulaeCompileResult)}", EventCaller, CallBinder);
            CustomMeshNameFormulaeCompileResultErrorArgs = new(default, $"{PREFIX}{nameof(CustomMeshNameFormulaeCompileResultErrorArgs)}", EventCaller, CallBinder);


            MaxWidth = new(default, $"{PREFIX}{nameof(MaxWidth)}", EventCaller, CallBinder);
            MaxWidthFormulaeStr = new(default, $"{PREFIX}{nameof(MaxWidthFormulaeStr)}", EventCaller, CallBinder);
            MaxWidthFormulaeCompileResult = new(default, $"{PREFIX}{nameof(MaxWidthFormulaeCompileResult)}", EventCaller, CallBinder);
            MaxWidthFormulaeCompileResultErrorArgs = new(default, $"{PREFIX}{nameof(MaxWidthFormulaeCompileResultErrorArgs)}", EventCaller, CallBinder);


            Scaler = new(default, $"{PREFIX}{nameof(Scaler)}", EventCaller, CallBinder, (x, _) => new float[] { x.x, x.y, x.z }, (x, _) => x.Length == 3 ? new float3(x[0], x[1], x[2]) : default);
            ScalerFormulaeStr = new(default, $"{PREFIX}{nameof(ScalerFormulaeStr)}", EventCaller, CallBinder);
            ScalerFormulaeCompileResult = new(default, $"{PREFIX}{nameof(ScalerFormulaeCompileResult)}", EventCaller, CallBinder);
            ScalerFormulaeCompileResultErrorArgs = new(default, $"{PREFIX}{nameof(ScalerFormulaeCompileResultErrorArgs)}", EventCaller, CallBinder);


            OffsetPosition = new(default, $"{PREFIX}{nameof(OffsetPosition)}", EventCaller, CallBinder, (x, _) => new float[] { x.x, x.y, x.z }, (x, _) => x.Length == 3 ? new float3(x[0], x[1], x[2]) : default);
            OffsetPositionFormulaeStr = new(default, $"{PREFIX}{nameof(OffsetPositionFormulaeStr)}", EventCaller, CallBinder);
            OffsetPositionFormulaeCompileResult = new(default, $"{PREFIX}{nameof(OffsetPositionFormulaeCompileResult)}", EventCaller, CallBinder);
            OffsetPositionFormulaeCompileResultErrorArgs = new(default, $"{PREFIX}{nameof(OffsetPositionFormulaeCompileResultErrorArgs)}", EventCaller, CallBinder);


            OffsetRotation = new(default, $"{PREFIX}{nameof(OffsetRotation)}", EventCaller, CallBinder, (x, _) => new float[] { x.x, x.y, x.z }, (x, _) => x.Length == 3 ? new float3(x[0], x[1], x[2]) : default);
            OffsetRotationFormulaeStr = new(default, $"{PREFIX}{nameof(OffsetRotationFormulaeStr)}", EventCaller, CallBinder);
            OffsetRotationFormulaeCompileResult = new(default, $"{PREFIX}{nameof(OffsetRotationFormulaeCompileResult)}", EventCaller, CallBinder);
            OffsetRotationFormulaeCompileResultErrorArgs = new(default, $"{PREFIX}{nameof(OffsetRotationFormulaeCompileResultErrorArgs)}", EventCaller, CallBinder);

            Scaler.OnScreenValueChanged += (x) => PickerController.EnqueueModification<float3, WETextDataMesh>(x, (x, currentItem) => { currentItem.ScaleFormulae.defaultValue = x; return currentItem; });
            SetupOnFormulaeChangedAction(PickerController, (ref WETextDataMesh data, string newFormulae, out string[] errorArgs) => data.ScaleFormulae.SetFormulae(newFormulae, out errorArgs), ScalerFormulaeStr, ScalerFormulaeCompileResult, ScalerFormulaeCompileResultErrorArgs);

            OffsetPosition.OnScreenValueChanged += (x) => PickerController.EnqueueModification<float3, WETextDataMesh>(x, (x, currentItem) => { currentItem.OffsetPositionFormulae.defaultValue = x; return currentItem; });
            SetupOnFormulaeChangedAction(PickerController, (ref WETextDataMesh data, string newFormulae, out string[] errorArgs) => data.OffsetPositionFormulae.SetFormulae(newFormulae, out errorArgs), OffsetPositionFormulaeStr, OffsetPositionFormulaeCompileResult, OffsetPositionFormulaeCompileResultErrorArgs);

            OffsetRotation.OnScreenValueChanged += (x) => PickerController.EnqueueModification<float3, WETextDataMesh>(x, (x, currentItem) => { currentItem.OffsetRotationFormulae.defaultValue = x; return currentItem; });
            SetupOnFormulaeChangedAction(PickerController, (ref WETextDataMesh data, string newFormulae, out string[] errorArgs) => data.OffsetRotationFormulae.SetFormulae(newFormulae, out errorArgs), OffsetRotationFormulaeStr, OffsetRotationFormulaeCompileResult, OffsetRotationFormulaeCompileResultErrorArgs);

            ValueText.OnScreenValueChanged += (x) => PickerController.EnqueueModification<string, WETextDataMesh>(x, (x, currentItem) => { currentItem.Text = x.Truncate(500); return currentItem; });

            MaxWidth.OnScreenValueChanged += (x) => PickerController.EnqueueModification<float, WETextDataMesh>(x, (x, currentItem) => { currentItem.MaxWidthMeters.defaultValue = x; return currentItem; });
            SetupOnFormulaeChangedAction(PickerController, (ref WETextDataMesh data, string newFormulae, out string[] errorArgs) => data.MaxWidthMeters.SetFormulae(newFormulae, out errorArgs), MaxWidthFormulaeStr, MaxWidthFormulaeCompileResult, MaxWidthFormulaeCompileResultErrorArgs);

            CustomMeshName.OnScreenValueChanged += (x) => PickerController.EnqueueModification<string, WETextDataMesh>(x, (x, currentItem) => { currentItem.CustomMeshName.DefaultValue = x ?? ""; return currentItem; });
            SetupOnFormulaeChangedAction(PickerController, (ref WETextDataMesh data, string newFormulae, out string[] errorArgs) => data.CustomMeshName.SetFormulae(newFormulae, out errorArgs), CustomMeshNameFormulaeStr, CustomMeshNameFormulaeCompileResult, CustomMeshNameFormulaeCompileResultErrorArgs);

            SelectedFont.OnScreenValueChanged += (x) => PickerController.EnqueueModification<string, WETextDataMesh>(x, (x, currentItem) =>
            {
                if (x.Length > 0)
                {
                    currentItem.originalName = x;
                    WETemplateManager.Instance.GetFontFor(x, out var fontName);
                    currentItem.FontName = FontServer.Instance.TryGetFont(fontName, out var data) ? data.Name : x;
                }
                return currentItem;
            });
            ValueTextFormulaeStr.OnScreenValueChanged += (x) => PickerController.EnqueueModification<string, WETextDataMesh>(x, (x, currentItem) => { ValueTextFormulaeCompileResult.Value = currentItem.SetFormulae(x, out var cmpErr); ValueTextFormulaeCompileResultErrorArgs.Value = cmpErr; return currentItem; });
            TextSourceType.OnScreenValueChanged += (x) =>
            {
                if ((WESimulationTextType)x == WESimulationTextType.GameProp
                    && EntityManager.HasComponent<Game.Rendering.InterpolatedTransform>(PickerController.CurrentEntity.Value))
                {
                    LogUtils.DoWarnLog($"[WE] GameProp type is not supported on Moveable Objects. Ignoring change.");
                    return;
                }
                PickerController.EnqueueModification<int, WETextDataMesh>(x, (x, currentItem) =>
                {
                    currentItem.TextType = (WESimulationTextType)x;
                    PickerController.ReloadTreeDelayed();
                    if (currentItem.TextType == WESimulationTextType.GameProp)
                        PickerController.MarkItemDirtyForRendering(PickerController.CurrentSubEntity.Value);
                    return currentItem;
                }, markForRendering: false);
                if ((WESimulationTextType)x == WESimulationTextType.Placeholder)
                {
                    PickerController.EnqueueModification<string, WETextDataTransform>(string.Empty, (_, currentItem) =>
                    {
                        currentItem.SetFormulaeScale(string.Empty, out var _);
                        return currentItem;
                    }, markForRendering: false);
                }
            };
            ImageAtlasName.OnScreenValueChanged += (x) => PickerController.EnqueueModification<string, WETextDataMesh>(x, (x, currentItem) => { currentItem.Atlas = x ?? ""; return currentItem; });
            RescaleHeightOnTextOverflow.OnScreenValueChanged += (x) => PickerController.EnqueueModification<bool, WETextDataMesh>(x, (x, currentItem) => { currentItem.RescaleHeightOnTextOverflow = x; return currentItem; });
            ChildrenRefersToFrontFace.OnScreenValueChanged += (x) => PickerController.EnqueueModification<bool, WETextDataMesh>(x, (x, currentItem) => { currentItem.childrenRefersToFrontFace = x; return currentItem; });
            PixelsPerMeter.OnScreenValueChanged += (x) => PickerController.EnqueueModification<float, WETextDataMesh>(x, (x, currentItem) => { currentItem.PixelsPerMeter = x; return currentItem; });
            SliceBorderPixels.OnScreenValueChanged += (x) => PickerController.EnqueueModification<ushort4, WETextDataMesh>(x, (x, currentItem) => { currentItem.SliceBorderPixels.defaultValue = x; currentItem.SliceBorderPixels.ApplyFixedDefault(); currentItem.MarkDirty(); return currentItem; });
            SetupOnFormulaeChangedAction(PickerController, (ref WETextDataMesh data, string newFormulae, out string[] errorArgs) => data.SliceBorderPixels.SetFormulae(newFormulae, out errorArgs), SliceBorderPixelsFormulaeStr, SliceBorderPixelsFormulaeCompileResult, SliceBorderPixelsFormulaeCompileResultErrorArgs);
            CallBinder($"{PREFIX}applyNineSliceImageInfo", (Action)ApplyNineSliceImageInfo);

        }

        public override void OnCurrentItemChanged(Entity entity)
        {
            EntityManager.TryGetComponent<WETextDataMesh>(entity, out var mesh);
            ValueText.Value = mesh.ValueData.DefaultValue;
            SelectedFont.Value = mesh.originalName.ToString().Contains(":") ? mesh.originalName.ToString() : FontServer.Instance.TryGetFont(mesh.FontName, out var fsd) ? fsd.Name : "";
            ValueTextFormulaeStr.Value = mesh.ValueData.Formulae;
            TextSourceType.Value = (int)mesh.TextType;
            ImageAtlasName.Value = mesh.Atlas.ToString();
            RescaleHeightOnTextOverflow.Value = mesh.RescaleHeightOnTextOverflow;
            ChildrenRefersToFrontFace.Value = mesh.childrenRefersToFrontFace;

            MaxWidth.Value = mesh.MaxWidthMeters.defaultValue;
            ResetScreenFormulaeValue(mesh.MaxWidthMeters.Formulae, MaxWidthFormulaeStr, MaxWidthFormulaeCompileResult, MaxWidthFormulaeCompileResultErrorArgs);

            Scaler.Value = mesh.ScaleFormulae.defaultValue;
            ResetScreenFormulaeValue(mesh.ScaleFormulae.Formulae, ScalerFormulaeStr, ScalerFormulaeCompileResult, ScalerFormulaeCompileResultErrorArgs);
            OffsetPosition.Value = mesh.OffsetPositionFormulae.defaultValue;
            ResetScreenFormulaeValue(mesh.OffsetPositionFormulae.Formulae, OffsetPositionFormulaeStr, OffsetPositionFormulaeCompileResult, OffsetPositionFormulaeCompileResultErrorArgs);
            OffsetRotation.Value = mesh.OffsetRotationFormulae.defaultValue;
            ResetScreenFormulaeValue(mesh.OffsetRotationFormulae.Formulae, OffsetRotationFormulaeStr, OffsetRotationFormulaeCompileResult, OffsetRotationFormulaeCompileResultErrorArgs);

            CustomMeshName.Value = mesh.CustomMeshName.DefaultValue;
            ResetScreenFormulaeValue(mesh.CustomMeshName.Formulae, CustomMeshNameFormulaeStr, CustomMeshNameFormulaeCompileResult, CustomMeshNameFormulaeCompileResultErrorArgs);

            PixelsPerMeter.Value = mesh.PixelsPerMeter > 0f ? mesh.PixelsPerMeter : 256f;
            SliceBorderPixels.Value = mesh.SliceBorderPixels.defaultValue;
            ResetScreenFormulaeValue(mesh.SliceBorderPixels.Formulae, SliceBorderPixelsFormulaeStr, SliceBorderPixelsFormulaeCompileResult, SliceBorderPixelsFormulaeCompileResultErrorArgs);
        }

        private void ApplyNineSliceImageInfo()
        {
            var entity = PickerController.CurrentSubEntity.Value;
            if (!EntityManager.TryGetComponent<WETextDataMesh>(entity, out var mesh) || mesh.TextType != WESimulationTextType.NineSlice)
                return;
            var info = WEAtlasesLibrary.Instance.GetNineSliceImageInfo(mesh.Atlas.ToString(), mesh.ValueData.EffectiveValue.ToString());
            if (info == null || !info.hasImageInfo) return;
            PickerController.EnqueueModification<WEAtlasesLibrary.NineSliceImageInfo, WETextDataMesh>(info, (x, currentItem) =>
            {
                var ppm = x.pixelsPerMeters;
                currentItem.PixelsPerMeter = !(ppm > 0f) || float.IsNaN(ppm) ? 256f : math.max(ppm, 1f);
                currentItem.MarkDirty();
                currentItem.SliceBorderPixels.defaultValue = new ushort4(
                    (ushort)math.clamp(x.borderLeft, 0, ushort.MaxValue),
                    (ushort)math.clamp(x.borderRight, 0, ushort.MaxValue),
                    (ushort)math.clamp(x.borderTop, 0, ushort.MaxValue),
                    (ushort)math.clamp(x.borderBottom, 0, ushort.MaxValue));
                currentItem.SliceBorderPixels.ApplyFixedDefault();
                return currentItem;
            });
        }
    }
}