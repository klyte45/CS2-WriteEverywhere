import { LocElementType, replaceArgs, VanillaComponentResolver, VanillaWidgets } from "@klyte45/vuio-commons";
import { Panel, Portal } from "cs2/ui";
import { useCallback, useEffect, useState } from "react";
import { TextureAtlasService } from "services/TextureAtlasService";
import engine from "cohtml/cohtml";
import { WESimulationTextType } from "services/WEFormulaeElement";
import { WorldPickerService } from "services/WorldPickerService";
import { translate } from "utils/translate";
import "../style/floatingPanels.scss";
import { FormulaeEditorRowFloat, FormulaeEditRow } from "../common/FormulaeEditRow";
import { TRANSFORM_SCALE_TYPES, getTransformScaleHelpKey } from "utils/getTransformScaleHelpKey";
import { ObjectTyped } from "object-typed";
import { FocusDisabled } from "cs2/input";
import { CustomMeshService } from "services/CustomMeshService";
import { DropdownItem } from "cs2/bindings";

const i_focus = "coui://uil/Standard/Magnifier.svg";
let cachedPropList: { prefabName: string, localizedName: string }[] | null = null;

export const WETextValueSettings = (props: { initialPosition?: { x: number, y: number } }) => {
    const T_title = translate("textValueSettings.title"); //"Appearance Settings"
    const T_fontFieldTitle = translate("textValueSettings.fontFieldTitle"); //
    const T_fixedText = translate("textValueSettings.fixedText"); //
    const T_contentType = translate("textValueSettings.contentType"); //
    const T_atlas = translate("textValueSettings.atlas"); //
    const T_mesh = translate("textValueSettings.mesh"); //
    const T_defaultPlane = translate("textValueSettings.defaultPlane"); //
    const T_image = translate("textValueSettings.image"); //
    const T_useAbsoluteSize = translate("textValueSettings.useAbsoluteSize"); //
    const T_resizeHeightOnTextOverflow = translate("textValueSettings.resizeHeightOnTextOverflow"); //
    const T_childrenRefersToFrontFace = translate("textValueSettings.childrenRefersToFrontFace"); //
    const T_heightWidthCm = translate("textValueSettings.heightWidthCm"); //
    const T_dimensionsCm = translate("textValueSettings.dimensions"); //
    const T_HeightCm = translate("textValueSettings.heightCm"); //
    const T_widthDistortion = translate("textValueSettings.widthDistortion"); //
    const T_maxWidth = translate("textValueSettings.maxWidth"); //     
    const T_decalAreaThickness = translate("textValueSettings.decalAreaThickness"); //     
    const L_itemNamePlaceholder = translate("toolOption.itemNamePlaceholder"); //"Text #"
    const T_offsetPosition = translate("textValueSettings.offsetPosition"); //
    const T_offsetRotation = translate("textValueSettings.offsetRotation"); //
    const T_scaleByAxis = translate("textValueSettings.scaleByAxis"); //
    const T_flipZ = translate("textValueSettings.flipZ"); //
    const T_gamePropName = translate("textValueSettings.gamePropName"); //
    const T_pixelsPerMeter = translate("textValueSettings.pixelsPerMeter"); //
    const T_sliceBorders = translate("textValueSettings.sliceBorders"); //
    const T_sliceBorderLeft = translate("textValueSettings.sliceBorderLeft"); //
    const T_sliceBorderRight = translate("textValueSettings.sliceBorderRight"); //
    const T_sliceBorderTop = translate("textValueSettings.sliceBorderTop"); //
    const T_sliceBorderBottom = translate("textValueSettings.sliceBorderBottom"); //
    const T_applyImageInfo = translate("textValueSettings.applyImageInfo"); //

    const mesh = WorldPickerService.instance.bindingList.mesh;
    const material = WorldPickerService.instance.bindingList.material;
    const transform = WorldPickerService.instance.bindingList.transform;
    const picker = WorldPickerService.instance.bindingList.picker;
    const [buildIdx, setBuild] = useState(0);

    useEffect(() => { WorldPickerService.instance.registerBindings(() => setBuild(buildIdx + 1)) }, [buildIdx])
    useEffect(() => { TextureAtlasService.listAtlasImages(mesh.ImageAtlasName.value).then(x => setImgOptions(x ?? [])); }, [mesh.ImageAtlasName.value, picker.CurrentSubEntity.value])
    useEffect(() => {
        if (mesh.TextSourceType.value != WESimulationTextType.NineSlice) { setNineSliceInfo(null); return; }
        TextureAtlasService.getNineSliceImageInfo(mesh.ImageAtlasName.value, mesh.ValueText.value).then(x => setNineSliceInfo(x ? { spriteWidth: x.spriteWidth, spriteHeight: x.spriteHeight, hasImageInfo: x.hasImageInfo } : null));
    }, [mesh.TextSourceType.value, mesh.ImageAtlasName.value, mesh.ValueText.value, picker.CurrentSubEntity.value])
    useEffect(() => {
        Promise.all([
            TextureAtlasService.listAvailableLibraries(),
            TextureAtlasService.listModAtlases(),
            CustomMeshService.listAvailableLibraries()
        ]).then(([libs, mods, customMeshList]) => {
            setAtlases([...Object.keys(libs ?? {}), ...mods.flatMap(x => x.Atlases).sort((a, b) => a.localeCompare(b))])
            setMeshes([{ displayName: { __Type: LocElementType.String, value: T_defaultPlane }, value: "" }].concat(Object.entries(customMeshList ?? {})
                .map(([k, v]) => ({
                    displayName: { __Type: LocElementType.String, value: k },
                    value: v
                }))) as DropdownItem<string>[]);
        })

    }, [picker.CurrentSubEntity.value])

    const EditorItemRow = VanillaWidgets.instance.EditorItemRow;
    const DropdownField = VanillaWidgets.instance.DropdownField<string>();
    const NumberDropdownField = VanillaWidgets.instance.DropdownField<number>();
    const StringInputField = VanillaWidgets.instance.StringInputField;
    const PopupSearchField = VanillaWidgets.instance.PopupSearchField;
    const ToggleField = VanillaWidgets.instance.ToggleField;
    const FloatInputField = VanillaWidgets.instance.FloatInputField;
    const Float2InputField = VanillaWidgets.instance.Float2InputField;
    const Float3InputField = VanillaWidgets.instance.Float3InputField;
    const FloatInputStandalone = VanillaWidgets.instance.FloatInputStandalone;
    const IntInputStandalone = VanillaWidgets.instance.IntInputStandalone;
    const editorStyle = VanillaWidgets.instance.editorItemModule;


    const [fixedTextTyping, setFixedTextTyping] = useState(mesh.ValueText.value);
    const [usingFormulae, setUsingFormulae] = useState(!!mesh.ValueTextFormulaeStr.value);

    const [atlases, setAtlases] = useState([] as string[]);
    const [meshes, setMeshes] = useState([] as DropdownItem<string>[]);
    const [imgOptions, setImgOptions] = useState([] as string[]);
    const [gamePropEntries, setGamePropEntries] = useState(cachedPropList ?? []);
    const [allowedItemType, setAllowedItemType] = useState([0, 1, 2, 4, 5, 6, 7, 8] as number[]);
    const [nineSliceInfo, setNineSliceInfo] = useState<{ spriteWidth: number, spriteHeight: number, hasImageInfo: boolean } | null>(null);

    useEffect(() => {
        if (!cachedPropList)
            WorldPickerService.getGamePropEntries().then(entries => {
                cachedPropList = entries;
                setGamePropEntries(entries);
            });
    }, []);

    const [height, setHeight] = useState(transform.CurrentScale.value[1]);
    const [widthDistortion, setWidthDistortion] = useState(transform.CurrentScale.value[0] / transform.CurrentScale.value[1]);


    const [decalAreaThickness, setDecalAreaThickness] = useState(Math.abs(transform.CurrentScale.value[2]));


    useEffect(() => {
        setHeight(transform.CurrentScale.value[1]);
        setWidthDistortion(transform.CurrentScale.value[0] / transform.CurrentScale.value[1]);
        setDecalAreaThickness(Math.abs(transform.CurrentScale.value[2]))
    }, [transform.CurrentScale.value, picker.CurrentSubEntity.value])


    useEffect(() => { setUsingFormulae(!!mesh.ValueTextFormulaeStr.value); }, [picker.CurrentSubEntity.value])

    useEffect(() => { setFixedTextTyping(mesh.ValueText.value); }, [mesh.ValueText.value, picker.CurrentSubEntity.value])
    useEffect(() => { if (usingFormulae) WorldPickerService.instance.setCurrentEditingFormulaeParam("mesh", "") }, [usingFormulae])

    useEffect(() => {
        if (picker.IsMoveableGeometry.value) {
            setAllowedItemType([0, 1, 2, 4, 5, 6, 8]);
        } else {
            setAllowedItemType([0, 1, 2, 4, 5, 6, 7, 8]);
        }
    }, [picker.CurrentEntity.value])
    const saveHeight = (height: number) => {
        const scale = transform.CurrentScale.value;
        if ([WESimulationTextType.Text, WESimulationTextType.Image, WESimulationTextType.NineSlice].includes(mesh.TextSourceType.value)) {
            const proportion = transform.CurrentScale.value[0] / transform.CurrentScale.value[1];
            scale[0] = height * proportion;
        }
        scale[1] = height;
        transform.CurrentScale.set(scale);
    }
    const saveWidthDistortion = (proportion: number) => {
        const scale = transform.CurrentScale.value;
        scale[0] = scale[1] * proportion;
        transform.CurrentScale.set(scale);
    }

    const saveDecalThickness = (value: number) => {
        setDecalAreaThickness(value);
        transform.CurrentScale.set([transform.CurrentScale.value[0], transform.CurrentScale.value[1], (Math.sign(transform.CurrentScale.value[2] + .001) || 1) * value]);
    }

    const defaultPosition = props.initialPosition ?? { x: 1 - 400 / window.innerWidth, y: 1 - 180 / window.innerHeight }

    const alwaysBeAbsolute = [WESimulationTextType.Placeholder, WESimulationTextType.WhiteTexture].includes(mesh.TextSourceType.value);
    const alwaysBeRelative = mesh.TextSourceType.value == WESimulationTextType.Text;
    const mayBeAbsolute = mesh.TextSourceType.value == WESimulationTextType.Image || mesh.TextSourceType.value == WESimulationTextType.NineSlice;
    const is3dEditor = mesh.TextSourceType.value == WESimulationTextType.WhiteCube;


    const valueFormulaeModule = "mesh";
    const valueFormulaeField = "ValueText";
    const formulaeFieldOffsetPosition = "OffsetPosition";
    const formulaeFieldOffsetRotation = "OffsetRotation";
    const formulaeFieldScaler = "Scaler";
    const textType = mesh.TextSourceType.value;
    const usesTransformScaleFormulae = TRANSFORM_SCALE_TYPES.includes(textType);
    const transformScaleHelpKey = getTransformScaleHelpKey(textType);
    const T_transformScale = translate("formulaeTitleName.transform.CurrentScale");

    const derivedSizeFields = <>
        {!is3dEditor && mayBeAbsolute && <ToggleField label={T_useAbsoluteSize} value={transform.UseAbsoluteSizeEditing.value} onChange={(x) => transform.UseAbsoluteSizeEditing.set(x)} />}
        {!is3dEditor && (alwaysBeRelative || (!transform.UseAbsoluteSizeEditing.value && mayBeAbsolute)) && <>
            <FloatInputField label={T_HeightCm} min={.001} max={10000000} value={height * 100} onChange={(x) => saveHeight(x * .01)} onChangeEnd={() => saveHeight(height)} />
            <FloatInputField label={T_widthDistortion} min={.001} max={1000000} value={widthDistortion} onChange={setWidthDistortion} onChangeEnd={() => saveWidthDistortion(widthDistortion)} />
        </>}
        {
            (alwaysBeAbsolute || (transform.UseAbsoluteSizeEditing.value && mayBeAbsolute)) && <Float2InputField
                label={T_heightWidthCm}
                value={{ x: transform.CurrentScale.value[0] * 100, y: transform.CurrentScale.value[1] * 100 }}
                onChange={(x) => transform.CurrentScale.set([x.x * .01, x.y * .01, (Math.sign(transform.CurrentScale.value[2]) || 1) * decalAreaThickness])} />
        }
        {
            is3dEditor && <Float3InputField
                label={T_dimensionsCm}
                value={{ x: transform.CurrentScale.value[0] * 100, y: transform.CurrentScale.value[1] * 100, z: Math.abs(transform.CurrentScale.value[2]) * 100 }}
                onChange={(x) => transform.CurrentScale.set([x.x * .01, x.y * .01, (Math.sign(transform.CurrentScale.value[2]) || 1) * x.z * .01])} />
        }
        {!is3dEditor && material.ShaderType.value == 2 && <FloatInputField label={T_decalAreaThickness} min={.001} max={100} value={decalAreaThickness} onChange={saveDecalThickness} onChangeEnd={() => saveDecalThickness(decalAreaThickness)} />}
        {mesh.TextSourceType.value != WESimulationTextType.MatrixTransform && mesh.TextSourceType.value != WESimulationTextType.GameProp && <>
            <ToggleField label={T_flipZ} value={transform.CurrentScale.value[2] < 0} onChange={(x) => transform.CurrentScale.set([transform.CurrentScale.value[0], transform.CurrentScale.value[1], -transform.CurrentScale.value[2]])} />
        </>}
    </>;

    return <>
        <Portal>
            <Panel draggable header={T_title} className="k45_we_floatingSettingsPanel" initialPosition={defaultPosition} >
                <EditorItemRow label={T_contentType}>
                    <NumberDropdownField
                        value={mesh.TextSourceType.value}
                        items={allowedItemType.map(x => { return { displayName: { __Type: LocElementType.String, value: translate(`textValueSettings.contentType.${x}`) }, value: x! } })}
                        onChange={(x) => mesh.TextSourceType.set(x)}
                        style={{ flexGrow: 1, width: "inherit" }}
                    />
                </EditorItemRow>
                {usesTransformScaleFormulae ?
                    <FormulaeEditRow
                        formulaeModule="transform"
                        formulaeField="CurrentScale"
                        label={T_transformScale}
                        helpContentKey={transformScaleHelpKey}
                        defaultInputField={derivedSizeFields}
                        hideLabelIfNoFormula
                    />
                    : derivedSizeFields}
                {
                    mesh.TextSourceType.value == WESimulationTextType.WhiteCube &&
                    <ToggleField label={T_childrenRefersToFrontFace} value={mesh.ChildrenRefersToFrontFace.value} onChange={(x) => mesh.ChildrenRefersToFrontFace.set(x)} />
                }
                {mesh.TextSourceType.value == WESimulationTextType.Text && <>
                    <FormulaeEditRow formulaeField="MaxWidth" formulaeModule={valueFormulaeModule} label={T_maxWidth}
                        defaultInputField={<FloatInputStandalone className={editorStyle.input} min={.0} max={1000000} value={mesh.MaxWidth.value} onChange={x => mesh.MaxWidth.set(x)} />}
                    />
                    <ToggleField label={T_resizeHeightOnTextOverflow} value={mesh.RescaleHeightOnTextOverflow.value} onChange={(x) => mesh.RescaleHeightOnTextOverflow.set(x)} />
                    <EditorItemRow label={T_fontFieldTitle} styleContent={{ paddingLeft: "34rem" }}>
                        <DropdownField
                            value={mesh.SelectedFont.value}
                            items={picker.FontList.value.map(x => { return { displayName: { __Type: LocElementType.String, value: x == "/DEFAULT/" ? "<DEFAULT>" : x }, value: x } })}
                            onChange={(x) => mesh.SelectedFont.set(x)}
                            style={{ flexGrow: 1, width: "inherit" }}
                        />
                    </EditorItemRow>
                    <FormulaeEditRow formulaeField={valueFormulaeField} formulaeModule={valueFormulaeModule} label={T_fixedText}
                        defaultInputField={<StringInputField
                            value={fixedTextTyping}
                            onChange={(x) => { setFixedTextTyping(x) }}
                            onChangeEnd={() => {
                                mesh.ValueText.set(fixedTextTyping.trim());
                                mesh.ValueTextFormulaeStr.set("");
                            }}
                            maxLength={400}
                        />} />
                </>}
                {mesh.TextSourceType.value == WESimulationTextType.Image && <>
                    <FormulaeEditRow formulaeField={'CustomMeshName'} formulaeModule={valueFormulaeModule} label={T_mesh} defaultInputField={<DropdownField
                        value={mesh.CustomMeshName.value}
                        items={meshes}
                        onChange={(x) => mesh.CustomMeshName.set(x)}
                        style={{ flexGrow: 1, width: "inherit" }}
                    />} />
                    <EditorItemRow label={T_atlas}>
                        <DropdownField
                            value={mesh.ImageAtlasName.value}
                            items={atlases?.map(x => { return { displayName: { __Type: LocElementType.String, value: x || "<DEFAULT>" }, value: x } })}
                            onChange={(x) => mesh.ImageAtlasName.set(x)}
                            style={{ flexGrow: 1, width: "inherit" }}
                        />
                    </EditorItemRow>
                    <FormulaeEditRow formulaeField={valueFormulaeField} formulaeModule={valueFormulaeModule} label={T_image} defaultInputField={<DropdownField
                        value={mesh.ValueText.value}
                        items={imgOptions?.map(x => { return { displayName: { __Type: LocElementType.String, value: x || "<DEFAULT>" }, value: x } })}
                        onChange={(x) => mesh.ValueText.set(x)}
                        style={{ flexGrow: 1, width: "inherit" }}
                    />} />
                </>}
                {mesh.TextSourceType.value == WESimulationTextType.NineSlice && <>
                    <EditorItemRow label={T_atlas}>
                        <DropdownField
                            value={mesh.ImageAtlasName.value}
                            items={atlases?.map(x => { return { displayName: { __Type: LocElementType.String, value: x || "<DEFAULT>" }, value: x } })}
                            onChange={(x) => mesh.ImageAtlasName.set(x)}
                            style={{ flexGrow: 1, width: "inherit" }}
                        />
                    </EditorItemRow>
                    <FormulaeEditRow formulaeField={valueFormulaeField} formulaeModule={valueFormulaeModule} label={T_image} defaultInputField={<DropdownField
                        value={mesh.ValueText.value}
                        items={imgOptions?.map(x => { return { displayName: { __Type: LocElementType.String, value: x || "<DEFAULT>" }, value: x } })}
                        onChange={(x) => mesh.ValueText.set(x)}
                        style={{ flexGrow: 1, width: "inherit" }}
                    />} />
                    <FloatInputField label={T_pixelsPerMeter} min={1} max={100000} value={mesh.PixelsPerMeter.value} onChange={(x) => mesh.PixelsPerMeter.set(x)} onChangeEnd={() => mesh.PixelsPerMeter.set(mesh.PixelsPerMeter.value)} />
                    <FormulaeEditRow formulaeField="SliceBorderPixels" formulaeModule={valueFormulaeModule} label={T_sliceBorders} defaultInputField={
                        <FocusDisabled>
                            <div className="k45_we_sliceBorderInputs">
                                {([
                                    { index: 0, opposite: 1, label: T_sliceBorderLeft, maxSum: nineSliceInfo?.spriteWidth ?? 65535 },
                                    { index: 1, opposite: 0, label: T_sliceBorderRight, maxSum: nineSliceInfo?.spriteWidth ?? 65535 },
                                    { index: 2, opposite: 3, label: T_sliceBorderTop, maxSum: nineSliceInfo?.spriteHeight ?? 65535 },
                                    { index: 3, opposite: 2, label: T_sliceBorderBottom, maxSum: nineSliceInfo?.spriteHeight ?? 65535 },
                                ] as const).map(({ index, opposite, label, maxSum }) => {
                                    const borders = mesh.SliceBorderPixels.value ?? [0, 0, 0, 0];
                                    const max = Math.max(0, maxSum - (borders[opposite] ?? 0));
                                    return <div key={index} className="k45_we_sliceBorderInputsLine">
                                        <div className="k45_we_sliceBorderInputsLabel">{label}</div>
                                        <IntInputStandalone
                                            style={{ flexGrow: 1, flexShrink: 1 }}
                                            className={editorStyle.input}
                                            min={0}
                                            max={max}
                                            value={borders[index] ?? 0}
                                            onChange={(x) => {
                                                const next = [...(mesh.SliceBorderPixels.value ?? [0, 0, 0, 0])];
                                                next[index] = Math.max(0, Math.min(Math.trunc(x), max, 65535));
                                                mesh.SliceBorderPixels.set(next);
                                            }}
                                        />
                                    </div>;
                                })}
                            </div>
                        </FocusDisabled>} />
                    {nineSliceInfo?.hasImageInfo &&
                        <EditorItemRow label={T_applyImageInfo}>
                            <button onClick={() => engine.call("k45::we.dataMesh.applyNineSliceImageInfo")}>{T_applyImageInfo}</button>
                        </EditorItemRow>}
                </>}
                {mesh.TextSourceType.value == WESimulationTextType.Placeholder &&
                    <>
                        <EditorItemRow label={L_itemNamePlaceholder}>
                            <StringInputField
                                value={fixedTextTyping}
                                onChange={(x) => { setFixedTextTyping(x) }}
                                onChangeEnd={() => {
                                    mesh.ValueText.set(fixedTextTyping.trim());
                                }}
                                maxLength={120}
                            />
                        </EditorItemRow>
                    </>}
                {mesh.TextSourceType.value == WESimulationTextType.GameProp && <>
                    <FormulaeEditRow formulaeField={valueFormulaeField} formulaeModule={valueFormulaeModule} label={T_gamePropName}
                        defaultInputField={<PopupSearchField
                            value={fixedTextTyping}
                            suggestions={gamePropEntries
                                .filter(e => {
                                    const q = fixedTextTyping.toLowerCase();
                                    return e.prefabName.toLowerCase().includes(q) || e.localizedName.toLowerCase().includes(q);
                                })
                                .map(e => ({ value: e.prefabName, favorite: false })).slice(0, 100)}
                            onChange={(v) => {
                                setFixedTextTyping(v);
                                mesh.ValueText.set(v);
                                mesh.ValueTextFormulaeStr.set("");
                            }}
                        />} />
                </>}

                {mesh.TextSourceType.value == WESimulationTextType.MatrixTransform &&
                    <>
                        <FormulaeEditRow formulaeField={formulaeFieldOffsetPosition} formulaeModule={valueFormulaeModule} label={T_offsetPosition} defaultInputField={
                            <FocusDisabled>
                                <FloatInputStandalone style={{ flexGrow: 1, flexShrink: 1 }} className={editorStyle.input} value={mesh.OffsetPosition.value[0]} onChange={(x) => mesh.OffsetPosition.set([x, mesh.OffsetPosition.value[1], mesh.OffsetPosition.value[2]])} />
                                <FloatInputStandalone style={{ flexGrow: 1, flexShrink: 1 }} className={editorStyle.input} value={mesh.OffsetPosition.value[1]} onChange={(x) => mesh.OffsetPosition.set([mesh.OffsetPosition.value[0], x, mesh.OffsetPosition.value[2]])} />
                                <FloatInputStandalone style={{ flexGrow: 1, flexShrink: 1 }} className={editorStyle.input} value={mesh.OffsetPosition.value[2]} onChange={(x) => mesh.OffsetPosition.set([mesh.OffsetPosition.value[0], mesh.OffsetPosition.value[1], x])} />
                            </FocusDisabled>} />
                        <FormulaeEditRow formulaeField={formulaeFieldOffsetRotation} formulaeModule={valueFormulaeModule} label={T_offsetRotation} defaultInputField={
                            <FocusDisabled>
                                <FloatInputStandalone style={{ flexGrow: 1, flexShrink: 1 }} className={editorStyle.input} value={mesh.OffsetRotation.value[0]} onChange={(x) => mesh.OffsetRotation.set([x, mesh.OffsetRotation.value[1], mesh.OffsetRotation.value[2]])} />
                                <FloatInputStandalone style={{ flexGrow: 1, flexShrink: 1 }} className={editorStyle.input} value={mesh.OffsetRotation.value[1]} onChange={(x) => mesh.OffsetRotation.set([mesh.OffsetRotation.value[0], x, mesh.OffsetRotation.value[2]])} />
                                <FloatInputStandalone style={{ flexGrow: 1, flexShrink: 1 }} className={editorStyle.input} value={mesh.OffsetRotation.value[2]} onChange={(x) => mesh.OffsetRotation.set([mesh.OffsetRotation.value[0], mesh.OffsetRotation.value[1], x])} />
                            </FocusDisabled>} />
                        <FormulaeEditRow formulaeField={formulaeFieldScaler} formulaeModule={valueFormulaeModule} label={T_scaleByAxis} helpContentKey={getTransformScaleHelpKey(WESimulationTextType.MatrixTransform)} defaultInputField={
                            <FocusDisabled>
                                <FloatInputStandalone style={{ flexGrow: 1, flexShrink: 1 }} className={editorStyle.input} min={0} max={999} value={mesh.Scaler.value[0]} onChange={(x) => mesh.Scaler.set([x, mesh.Scaler.value[1], mesh.Scaler.value[2]])} />
                                <FloatInputStandalone style={{ flexGrow: 1, flexShrink: 1 }} className={editorStyle.input} min={0} max={999} value={mesh.Scaler.value[1]} onChange={(x) => mesh.Scaler.set([mesh.Scaler.value[0], x, mesh.Scaler.value[2]])} />
                                <FloatInputStandalone style={{ flexGrow: 1, flexShrink: 1 }} className={editorStyle.input} min={0} max={999} value={mesh.Scaler.value[2]} onChange={(x) => mesh.Scaler.set([mesh.Scaler.value[0], mesh.Scaler.value[1], x])} />
                            </FocusDisabled>} />
                    </>}
            </Panel>
        </Portal>
    </>
}