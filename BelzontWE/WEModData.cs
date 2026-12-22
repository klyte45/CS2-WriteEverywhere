using Belzont.Interfaces;
using Belzont.Utils;
using BelzontWE.Sprites;
using Colossal;
using Colossal.IO.AssetDatabase;
using Game.Input;
using Game.Modding;
using Game.SceneFlow;
using Game.Settings;
using Game.UI.Widgets;
using System;
using System.Globalization;
using System.Linq;
using Unity.Entities;
using Unity.Mathematics;

namespace BelzontWE
{
    [FileLocation("K45_WE_settings")]
    [SettingsUITabOrder(kPerformanceTab, kSourcesTab, kKeybindingSection, kAboutTab)]
    [SettingsUIShowGroupName(kLogSection, kFontsSection, kSpritesSection, kMeshesSection, kLayoutDefaultSection,
         kToolControlsSection, kItemEditing, kViewPerspectiveSection, kArrayItemViewSection, kItemTreeNavigationSection)]
    [SettingsUIMouseAction(kActionApplyMouse, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new string[] { "K45_WE.Tool" })]
    [SettingsUIMouseAction(kActionCancelMouse, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new string[] { "K45_WE.Tool" })]
    [SettingsUIKeyboardAction(kActionIncreaseMovementStrenght, ActionType.Button, "K45_WE.Tool")]
    [SettingsUIKeyboardAction(kActionReduceMovementStrenght, ActionType.Button, "K45_WE.Tool")]
    [SettingsUIKeyboardAction(kActionAlternateFixedCamera, ActionType.Button, "K45_WE.Tool")]
    [SettingsUIKeyboardAction(kActionPerspectiveXY, ActionType.Button, "K45_WE.Tool")]
    [SettingsUIKeyboardAction(kActionPerspectiveZY, ActionType.Button, "K45_WE.Tool")]
    [SettingsUIKeyboardAction(kActionPerspectiveXZ, ActionType.Button, "K45_WE.Tool")]
    [SettingsUIKeyboardAction(kActionCycleEditAxisLock, ActionType.Button, "K45_WE.Tool")]
    [SettingsUIKeyboardAction(kActionToggleLockCameraRotation, ActionType.Button, "K45_WE.Tool")]
    [SettingsUIKeyboardAction(kActionInstanceNavZNext, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new[] { "K45_WE.Tool" })]
    [SettingsUIKeyboardAction(kActionInstanceNavZPrev, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new[] { "K45_WE.Tool" })]
    [SettingsUIKeyboardAction(kActionInstanceNavXNext, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new[] { "K45_WE.Tool" })]
    [SettingsUIKeyboardAction(kActionInstanceNavXPrev, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new[] { "K45_WE.Tool" })]
    [SettingsUIKeyboardAction(kActionInstanceNavYNext, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new[] { "K45_WE.Tool" })]
    [SettingsUIKeyboardAction(kActionInstanceNavYPrev, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new[] { "K45_WE.Tool" })]
    [SettingsUIKeyboardAction(kActionMoveLeft, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new[] { "K45_WE.Tool" })]
    [SettingsUIKeyboardAction(kActionMoveRight, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new[] { "K45_WE.Tool" })]
    [SettingsUIKeyboardAction(kActionMoveUp, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new[] { "K45_WE.Tool" })]
    [SettingsUIKeyboardAction(kActionMoveDown, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new[] { "K45_WE.Tool" })]
    [SettingsUIKeyboardAction(kActionRotateClockwise, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new[] { "K45_WE.Tool" })]
    [SettingsUIKeyboardAction(kActionRotateCounterClockwise, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new[] { "K45_WE.Tool" })]
    [SettingsUIKeyboardAction(kActionTreeNavNext, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new[] { "K45_WE.Tool" })]
    [SettingsUIKeyboardAction(kActionTreeNavPrev, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new[] { "K45_WE.Tool" })]
    [SettingsUIKeyboardAction(kActionTreeToggleFold, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new[] { "K45_WE.Tool" })]
    [SettingsUIKeyboardAction(kActionTreeDelete, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new[] { "K45_WE.Tool" })]
    [SettingsUIKeyboardAction(kActionTreeFoldAll, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new[] { "K45_WE.Tool" })]
    [SettingsUIKeyboardAction(kActionTreeUnfoldAll, ActionType.Button, RebindOptions.All, ModifierOptions.Allow, usages: new[] { "K45_WE.Tool" })]
    public class WEModData : BasicModData
    {
        const string kFontsSection = "Font";
        const string kKeybindingSection = "Keybinding";
        const string kSpritesSection = "Sprites";
        const string kMeshesSection = "Meshes";
        const string kLayoutDefaultSection = "LayoutDefaults";
        const string kFormattingSection = "Formatting";
        const string kPerformanceTab = "PerformanceTab";
        const string kSourcesTab = "SourcesTab";

        const string kToolControlsSection = "ToolControls";
        const string kItemEditing = "ItemEditing";
        const string kViewPerspectiveSection = "ViewPerspective";
        const string kArrayItemViewSection = "ArrayItemView";
        const string kItemTreeNavigationSection = "ItemTreeNavigation";

        public const string kActionApplyMouse = "K45_WE_MoveText";
        public const string kActionCancelMouse = "K45_WE_RotateText";
        public const string kActionIncreaseMovementStrenght = "K45_WE_PrecisionHigherNum";
        public const string kActionReduceMovementStrenght = "K45_WE_PrecisionLowerNum";
        public const string kActionEnablePicker = "K45_WE_EnablePicker";

        public const string kActionInstanceNavZNext = "K45_WE_InstanceNavZNext";
        public const string kActionInstanceNavZPrev = "K45_WE_InstanceNavZPrev";
        public const string kActionInstanceNavXNext = "K45_WE_InstanceNavXNext";
        public const string kActionInstanceNavXPrev = "K45_WE_InstanceNavXPrev";
        public const string kActionInstanceNavYNext = "K45_WE_InstanceNavYNext";
        public const string kActionInstanceNavYPrev = "K45_WE_InstanceNavYPrev";

        public const string kActionTreeNavNext = "K45_WE_TreeNavNext";
        public const string kActionTreeNavPrev = "K45_WE_TreeNavPrev";
        public const string kActionTreeToggleFold = "K45_WE_TreeToggleFold";
        public const string kActionTreeDelete = "K45_WE_TreeDelete";
        public const string kActionTreeFoldAll = "K45_WE_TreeFoldAll";
        public const string kActionTreeUnfoldAll = "K45_WE_TreeUnfoldAll";
        public const string kActionMoveLeft = "K45_WE_MoveLeft";
        public const string kActionMoveRight = "K45_WE_MoveRight";
        public const string kActionMoveUp = "K45_WE_MoveUp";
        public const string kActionMoveDown = "K45_WE_MoveDown";
        public const string kActionRotateClockwise = "K45_WE_RotateClockwise";
        public const string kActionRotateCounterClockwise = "K45_WE_RotateCounterClockwise";

        public const string kActionAlternateFixedCamera = "K45_WE_AlternateFixedCamera";
        public const string kActionPerspectiveXY = "K45_WE_PerspectiveXY";
        public const string kActionPerspectiveZY = "K45_WE_PerspectiveZY";
        public const string kActionPerspectiveXZ = "K45_WE_PerspectiveXZ";
        public const string kActionCycleEditAxisLock = "K45_WE_CycleEditAxisLock";
        public const string kActionToggleLockCameraRotation = "K45_WE_ToggleLockCameraRotation";

        private static readonly int[] m_qualityArray = new[] { 50, 75, 100, 125, 150, 200, 400, 800 };
        private static readonly int[] m_framesUpdate = new[] { 0x4, 0x8, 0xf, 0x1f, 0x3f, 0x7f, 0xff, 0x1ff, 0x3ff, 0x7ff };
        private static readonly int[] m_templatesQueueItemsPerFrame = new[] { 8, 16, 32, 64, 128, 256, 512, 1024, 2048, 4096 };
        /// <summary>Powers of two: 1 … 512 (index → value).</summary>
        private static readonly int[] m_framesUntilUpdatePowers = new[] { 1, 2, 4, 8, 16, 32, 64, 128, 256, 512 };
        /// <summary>Powers of two: 128 … 65536 (index → value).</summary>
        private static readonly int[] m_stringRenderingQueuePerFramePowers = new[] { 128, 256, 512, 1024, 2048, 4096, 8192, 16384, 32768, 65536 };

        internal const float MaxRequiredLodForFormulaesUpdate = 145f;
        private const float DefaultRequiredLodForFormulaesUpdateV2 = 135f;

        public static WEModData InstanceWE => Instance as WEModData;
        public WEModData(IMod mod) : base(mod)
        {
            RequiredLodForFormulaesUpdateV2 = DefaultRequiredLodForFormulaesUpdateV2;
            FramesCheckUpdate = 1;
            FramesUntilUpdate = DefaultFramesUntilUpdateIndex;
            StringRenderingQueuePerFrame = DefaultStringRenderingQueuePerFrameIndex;
        }
        public override void OnSetDefaults()
        {
            RequiredLodForFormulaesUpdateV2 = DefaultRequiredLodForFormulaesUpdateV2;
            FramesCheckUpdate = 1;
            FramesUntilUpdate = DefaultFramesUntilUpdateIndex;
            StringRenderingQueuePerFrame = DefaultStringRenderingQueuePerFrameIndex;
        }

        private const int DefaultFramesUntilUpdateIndex = 5;
        private const int DefaultStringRenderingQueuePerFrameIndex = 1;
        [SettingsUISection(kPerformanceTab, null)]
        public bool TempDisableRendering { get; set; } = false;

        private bool useVT;
        [SettingsUISection(kPerformanceTab, null)]
        public bool UseVT
        {
            get => useVT;
            set
            {
                if (useVT == value) return;
                useVT = value;
                WEAtlasesLibrary.Instance?.OnUseVTChanged(value);
            }
        }

        [SettingsUISection(kPerformanceTab, null)]
        [SettingsUIDropdown(typeof(WEModData), nameof(RenderingDividerValues))]
        public int RenderingDivider { get; set; } = 8;

        private DropdownItem<int>[] RenderingDividerValues() =>
            [.. new int[24].Select((_, x) => new DropdownItem<int> { value = x + 2, displayName = math.pow(2, (x / 2f) + 1).ToString("0") })];
        internal float RenderingDividerValue => math.pow(2, RenderingDivider / 2f);

        [SettingsUIDropdown(typeof(WEModData), nameof(FramesUntilUpdateValues))]
        [SettingsUISection(kPerformanceTab, null)]
        public int FramesUntilUpdate { get; set; } = DefaultFramesUntilUpdateIndex;

        internal int FramesUntilUpdateValue => m_framesUntilUpdatePowers[math.clamp(FramesUntilUpdate, 0, m_framesUntilUpdatePowers.Length - 1)];

        private DropdownItem<int>[] FramesUntilUpdateValues() =>
            [.. m_framesUntilUpdatePowers.Select((frames, i) => new DropdownItem<int>
            {
                value = i,
                displayName = i == DefaultFramesUntilUpdateIndex ? $"{frames} (Default)" : $"{frames}",
            })];

        [SettingsUIDropdown(typeof(WEModData), nameof(StringRenderingQueuePerFrameValues))]
        [SettingsUISection(kPerformanceTab, null)]
        public int StringRenderingQueuePerFrame { get; set; } = DefaultStringRenderingQueuePerFrameIndex;

        internal int StringRenderingQueuePerFrameValue =>
            m_stringRenderingQueuePerFramePowers[math.clamp(StringRenderingQueuePerFrame, 0, m_stringRenderingQueuePerFramePowers.Length - 1)];

        private DropdownItem<int>[] StringRenderingQueuePerFrameValues() =>
            [.. m_stringRenderingQueuePerFramePowers.Select((count, i) => new DropdownItem<int>
            {
                value = i,
                displayName = i == DefaultStringRenderingQueuePerFrameIndex ? $"{count} (Default)" : $"{count}",
            })];

        [SettingsUISection(kPerformanceTab, null)]
        [SettingsUIDropdown(typeof(WEModData), nameof(LightDistanceMultiplierValues))]
        public int LightDistanceMultiplier { get; set; } = 0;

        private DropdownItem<int>[] LightDistanceMultiplierValues() =>
            [.. new int[12].Select((_, x) => new DropdownItem<int> { value = x, displayName = math.pow(2, x / 4f).ToString("0.0") })];

        internal float LightDistanceMultiplierValue => LightDistanceMultiplier;


        [SettingsUISlider(min = 110, max = 145, step = 2.5f, unit = "floatTwoFractions", scalarMultiplier = 1)]
        [SettingsUISection(kPerformanceTab, null)]
        public float RequiredLodForFormulaesUpdateV2 { get; set; } = DefaultRequiredLodForFormulaesUpdateV2;

        internal float RequiredLodForFormulaesUpdateClamped =>
            math.min(RequiredLodForFormulaesUpdateV2, MaxRequiredLodForFormulaesUpdate);


        [SettingsUIDropdown(typeof(WEModData), nameof(StartTextureSizeFontValues))]
        [SettingsUISection(kPerformanceTab, kFontsSection)]
        public int StartTextureSizeFont
        {
            get => startTextureSizeFont; set
            {
                startTextureSizeFont = value;
                FontServer.Instance?.OnChangeSizeParam();
            }
        }
        private DropdownItem<int>[] StartTextureSizeFontValues() => new int[5].Select((_, i) => new DropdownItem<int> { value = i, displayName = $"{512 << i}x{512 << i}" }).ToArray();


        private int fontQualityIdx = 2;
        [SettingsUIDropdown(typeof(WEModData), nameof(FontQualityValues))]
        [SettingsUISection(kPerformanceTab, kFontsSection)]
        public int FontQuality
        {
            get => fontQualityIdx; set
            {
                fontQualityIdx = value;
                FontServer.QualitySize = m_qualityArray[value];
                FontServer.Instance?.OnChangeSizeParam();
            }
        }
        private DropdownItem<int>[] FontQualityValues() => m_qualityArray.Select((x, i) => new DropdownItem<int> { value = i, displayName = $"{x:0}%{(x >= 200 ? $" ({new string('!', x / 200)})" : "")}" }).ToArray();


        [SettingsUIDropdown(typeof(WEModData), nameof(ItemsPerFrameValues))]
        [SettingsUISection(kPerformanceTab, kLayoutDefaultSection)]
        public int TemplateItemsPerFrame
        {
            get => WETemplateManager.ItemsPerFrame2n - 3; set
            {
                WETemplateManager.ItemsPerFrame2n = value + 3;
            }
        }
        private DropdownItem<int>[] ItemsPerFrameValues() => m_templatesQueueItemsPerFrame.Select((x, i) => new DropdownItem<int> { value = i, displayName = $"{x:0}" }).ToArray();

        [SettingsUIDropdown(typeof(WEModData), nameof(FramesCheckUpdateValues))]
        [SettingsUISection(kPerformanceTab, null)]
        public int FramesCheckUpdate { get; set; } = 1;
        public int FramesCheckUpdateVal => m_framesUpdate[FramesCheckUpdate + 2];
        private DropdownItem<int>[] FramesCheckUpdateValues() => m_framesUpdate.Select((x, i) => new DropdownItem<int> { value = i - 2, displayName = i == 0 ? "8 Frames (Fixed)" : $"{x + 1:0} ~ {(x + 1) * 2:0} Frames {(i == 3 ? $" (Default)" : "")}" }).ToArray();

        [SettingsUIButton]
        [SettingsUISection(kSourcesTab, kFontsSection)]
        public bool FontsFolder
        {
            set => RemoteProcess.OpenFolder(FontServer.FontFilesPath);
        }

        [SettingsUIButton]
        [SettingsUISection(kSourcesTab, kSpritesSection)]
        public bool SpritesFolder
        {
            set => RemoteProcess.OpenFolder(WEAtlasesLibrary.IMAGES_FOLDER);
        }

        [SettingsUIButton]
        [SettingsUISection(kSourcesTab, kSpritesSection)]
        public bool SpritesRefresh
        {
            set
            {
                WEAtlasesLibrary.Instance?.LoadImagesFromMods();
                WEAtlasesLibrary.Instance?.LoadImagesFromLocalFolders();
            }
        }

        [SettingsUIButton]
        [SettingsUISection(kSourcesTab, kMeshesSection)]
        public bool MeshesFolder
        {
            set => RemoteProcess.OpenFolder(WECustomMeshLibrary.MESHES_FOLDER);
        }

        [SettingsUIButton]
        [SettingsUISection(kSourcesTab, kMeshesSection)]
        public bool MeshesRefresh
        {
            set
            {
                WECustomMeshLibrary.Instance?.LoadMeshesFromLocalFolders();
            }
        }


        [SettingsUIButton]
        [SettingsUISection(kSourcesTab, kLayoutDefaultSection)]
        public bool PrefabLayoutsRefresh
        {
            set => WETemplateManager.Instance?.MarkPrefabsDirty();
        }

        [SettingsUIButton]
        [SettingsUISection(kSourcesTab, kLayoutDefaultSection)]
        public bool ModulesSublayoutsRefresh
        {
            set => WETemplateManager.Instance?.ReloadSubtemplates();
        }

        [SettingsUIButton]
        [SettingsUISection(kSourcesTab, kLayoutDefaultSection)]
        public bool FormulaeUnfreezeAll
        {
            set
            {
                var world = World.DefaultGameObjectInjectionWorld;
                world?.GetExistingSystemManaged<WEUpdateGroupSystem>()?.UnfreezeAll();
            }
        }

        [SettingsUISection(kSourcesTab, kFormattingSection)]
        [SettingsUITextInput]
        public string LocaleFomatting
        {
            get => localeFomatting;
            set
            {
                // FNMAP-obs-0x02: enqueue WeFormatCulture when the culture string changes
                // (including invalid values that later fall back to en-US in FormatCulture).
                if (localeFomatting == value) return;
                localeFomatting = value;
                m_cachedCulture = null;
                NotifyWeFormatCultureChanged();
            }
        }
        [SettingsUISection(kSourcesTab, kFormattingSection)] public string LocaleName => FormatCulture.DisplayName;
        [SettingsUISection(kSourcesTab, kFormattingSection)] public string LocaleDateFormat => new DateTime().ToString(FormatCulture);
        [SettingsUISection(kSourcesTab, kFormattingSection)] public string LocaleNumberFormat => 1234567.7869.ToString("#,##.000", FormatCulture);

        private CultureInfo m_cachedCulture;
        private string localeFomatting = GameManager.instance.localizationManager.activeLocaleId;
        private int startTextureSizeFont = 1;

        internal CultureInfo FormatCulture
        {
            get
            {
                if (m_cachedCulture is null)
                {
                    if (BasicIMod.DebugMode) LogUtils.DoDebugLog($"Updating WE Locale to: {localeFomatting}");
                    try
                    {
                        m_cachedCulture = CultureInfo.GetCultureInfo(localeFomatting);
                        if (m_cachedCulture.IsNeutralCulture)
                        {
                            if (BasicIMod.DebugMode) LogUtils.DoDebugLog($"Falling back because it's neutral");
                            m_cachedCulture = CultureInfo.GetCultureInfo("en-US");
                        }
                    }
                    catch (Exception e)
                    {
                        if (BasicIMod.DebugMode) LogUtils.DoDebugLog($"FALLING BACK BY ERROR! {e}");
                        m_cachedCulture = CultureInfo.GetCultureInfo("en-US");
                    }
                }
                return m_cachedCulture;
            }
            set
            {
                if (BasicIMod.DebugMode) LogUtils.DoDebugLog($"Setting WE Locale to: {value?.TwoLetterISOLanguageName} ({value?.DisplayName})");
                if (value == null || value.IsNeutralCulture) return;
                if (m_cachedCulture != null
                    && string.Equals(m_cachedCulture.Name, value.Name, StringComparison.Ordinal))
                    return;
                m_cachedCulture = value;
                localeFomatting = value.ToString();
                NotifyWeFormatCultureChanged();
            }
        }

        /// <summary>FNMAP-obs-0x02 — does not sync from game locale; FormatCulture stays independent.</summary>
        private static void NotifyWeFormatCultureChanged()
            => WEUpdateGroupSystem.Instance?.EnqueueExact((uint)WEBuiltinUpdateGroups.WeFormatCulture);

        #region Keybinding
        [SettingsUISection(kKeybindingSection, kToolControlsSection)][SettingsUIKeyboardBinding(BindingKeyboard.W, kActionEnablePicker, ctrl: true, shift: true)] public ProxyBinding EnableTool { get; set; }

        [SettingsUISection(kKeybindingSection, kToolControlsSection)][SettingsUIMouseBinding(BindingMouse.Left, kActionApplyMouse)] public ProxyBinding MouseToolMove { get; set; }
        [SettingsUISection(kKeybindingSection, kToolControlsSection)][SettingsUIMouseBinding(BindingMouse.Right, kActionCancelMouse)] public ProxyBinding MouseToolRotate { get; set; }
        [SettingsUISection(kKeybindingSection, kToolControlsSection)][SettingsUIKeyboardBinding(BindingKeyboard.NumpadPeriod, kActionIncreaseMovementStrenght)] public ProxyBinding ToolIncreaseMovementStrenght { get; set; }
        [SettingsUISection(kKeybindingSection, kToolControlsSection)][SettingsUIKeyboardBinding(BindingKeyboard.Numpad0, kActionReduceMovementStrenght)] public ProxyBinding ToolReduceMovementStrenght { get; set; }

        [SettingsUISection(kKeybindingSection, kViewPerspectiveSection)][SettingsUIKeyboardBinding(BindingKeyboard.NumpadEnter, kActionAlternateFixedCamera)] public ProxyBinding AlternateFixedCamera { get; set; }
        [SettingsUISection(kKeybindingSection, kViewPerspectiveSection)][SettingsUIKeyboardBinding(BindingKeyboard.NumpadDivide, kActionToggleLockCameraRotation)] public ProxyBinding ToggleLockCameraRotation { get; set; }
        [SettingsUISection(kKeybindingSection, kViewPerspectiveSection)][SettingsUIKeyboardBinding(BindingKeyboard.Numpad1, kActionPerspectiveXY)] public ProxyBinding ActionPerspectiveXY { get; set; }
        [SettingsUISection(kKeybindingSection, kViewPerspectiveSection)][SettingsUIKeyboardBinding(BindingKeyboard.Numpad2, kActionPerspectiveZY)] public ProxyBinding ActionPerspectiveZY { get; set; }
        [SettingsUISection(kKeybindingSection, kViewPerspectiveSection)][SettingsUIKeyboardBinding(BindingKeyboard.Numpad3, kActionPerspectiveXZ)] public ProxyBinding ActionPerspectiveXZ { get; set; }
        [SettingsUISection(kKeybindingSection, kViewPerspectiveSection)][SettingsUIKeyboardBinding(BindingKeyboard.NumpadMultiply, kActionCycleEditAxisLock)] public ProxyBinding ActionCycleAxisLock { get; set; }

        [SettingsUISection(kKeybindingSection, kItemEditing)][SettingsUIKeyboardBinding(BindingKeyboard.Numpad4, kActionMoveLeft)] public ProxyBinding ActionMoveLeft { get; set; }
        [SettingsUISection(kKeybindingSection, kItemEditing)][SettingsUIKeyboardBinding(BindingKeyboard.Numpad6, kActionMoveRight)] public ProxyBinding ActionMoveRight { get; set; }
        [SettingsUISection(kKeybindingSection, kItemEditing)][SettingsUIKeyboardBinding(BindingKeyboard.Numpad8, kActionMoveUp)] public ProxyBinding ActionMoveUp { get; set; }
        [SettingsUISection(kKeybindingSection, kItemEditing)][SettingsUIKeyboardBinding(BindingKeyboard.Numpad5, kActionMoveDown)] public ProxyBinding ActionMoveDown { get; set; }
        [SettingsUISection(kKeybindingSection, kItemEditing)][SettingsUIKeyboardBinding(BindingKeyboard.Numpad9, kActionRotateClockwise)] public ProxyBinding ActionRotateClockwise { get; set; }
        [SettingsUISection(kKeybindingSection, kItemEditing)][SettingsUIKeyboardBinding(BindingKeyboard.Numpad7, kActionRotateCounterClockwise)] public ProxyBinding ActionRotateCounterClockwise { get; set; }

        [SettingsUISection(kKeybindingSection, kItemTreeNavigationSection)][SettingsUIKeyboardBinding(BindingKeyboard.PageDown, kActionTreeNavNext)] public ProxyBinding ActionTreeNavNext { get; set; }
        [SettingsUISection(kKeybindingSection, kItemTreeNavigationSection)][SettingsUIKeyboardBinding(BindingKeyboard.PageUp, kActionTreeNavPrev)] public ProxyBinding ActionTreeNavPrev { get; set; }
        [SettingsUISection(kKeybindingSection, kItemTreeNavigationSection)][SettingsUIKeyboardBinding(BindingKeyboard.Space, kActionTreeToggleFold)] public ProxyBinding ActionTreeToggleFold { get; set; }
        [SettingsUISection(kKeybindingSection, kItemTreeNavigationSection)][SettingsUIKeyboardBinding(BindingKeyboard.Delete, kActionTreeDelete)] public ProxyBinding ActionTreeDelete { get; set; }
        [SettingsUISection(kKeybindingSection, kItemTreeNavigationSection)][SettingsUIKeyboardBinding(BindingKeyboard.Home, kActionTreeFoldAll)] public ProxyBinding ActionTreeFoldAll { get; set; }
        [SettingsUISection(kKeybindingSection, kItemTreeNavigationSection)][SettingsUIKeyboardBinding(BindingKeyboard.End, kActionTreeUnfoldAll)] public ProxyBinding ActionTreeUnfoldAll { get; set; }

        [SettingsUISection(kKeybindingSection, kArrayItemViewSection)][SettingsUIKeyboardBinding(BindingKeyboard.RightArrow, kActionInstanceNavXNext)] public ProxyBinding ActionInstanceNavXNext { get; set; }
        [SettingsUISection(kKeybindingSection, kArrayItemViewSection)][SettingsUIKeyboardBinding(BindingKeyboard.LeftArrow, kActionInstanceNavXPrev)] public ProxyBinding ActionInstanceNavXPrev { get; set; }
        [SettingsUISection(kKeybindingSection, kArrayItemViewSection)][SettingsUIKeyboardBinding(BindingKeyboard.UpArrow, kActionInstanceNavYNext)] public ProxyBinding ActionInstanceNavYNext { get; set; }
        [SettingsUISection(kKeybindingSection, kArrayItemViewSection)][SettingsUIKeyboardBinding(BindingKeyboard.DownArrow, kActionInstanceNavYPrev)] public ProxyBinding ActionInstanceNavYPrev { get; set; }
        [SettingsUISection(kKeybindingSection, kArrayItemViewSection)][SettingsUIKeyboardBinding(BindingKeyboard.NumpadPlus, kActionInstanceNavZNext)] public ProxyBinding ActionInstanceNavZNext { get; set; }
        [SettingsUISection(kKeybindingSection, kArrayItemViewSection)][SettingsUIKeyboardBinding(BindingKeyboard.NumpadMinus, kActionInstanceNavZPrev)] public ProxyBinding ActionInstanceNavZPrev { get; set; }


        #endregion
    }

}
