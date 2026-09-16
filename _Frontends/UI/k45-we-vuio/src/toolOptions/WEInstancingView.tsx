import { LocElementType, VanillaComponentResolver, VanillaWidgets } from "@klyte45/vuio-commons";
import { FormulaeEditRow } from "common/FormulaeEditRow";
import { FocusDisabled } from "cs2/input";
import { Panel, Portal } from "cs2/ui";
import { ObjectTyped } from "object-typed";
import { useEffect, useState } from "react";
import { WESimulationTextType } from "services/WEFormulaeElement";
import { ArrayInstancingAxisOrder, WEPlacementAlignment, WEZPlacementPivot, WorldPickerService } from "services/WorldPickerService";
import { translate } from "utils/translate";
import "../style/floatingPanels.scss";

function getAxisMapping(order: ArrayInstancingAxisOrder): [number, number, number] {
    switch (order) {
        case ArrayInstancingAxisOrder.XYZ: return [0, 1, 2];
        case ArrayInstancingAxisOrder.XZY: return [0, 2, 1];
        case ArrayInstancingAxisOrder.YXZ: return [1, 0, 2];
        case ArrayInstancingAxisOrder.YZX: return [1, 2, 0];
        case ArrayInstancingAxisOrder.ZXY: return [2, 0, 1];
        case ArrayInstancingAxisOrder.ZYX: return [2, 1, 0];
        default: return [0, 1, 2];
    }
}

function decodeInstanceIdx(idx: number, counts: [number, number, number], order: ArrayInstancingAxisOrder): [number, number, number] {
    const [axisM, axisN, axisO] = getAxisMapping(order);
    const countM = counts[axisM];
    const countN = counts[axisN];
    const m = idx % countM;
    const n = Math.floor(idx / countM) % countN;
    const o = Math.floor(idx / (countM * countN));
    const result: [number, number, number] = [0, 0, 0];
    result[axisM] = m;
    result[axisN] = n;
    result[axisO] = o;
    return result;
}

function encodeInstanceIdx(xIdx: number, yIdx: number, zIdx: number, counts: [number, number, number], order: ArrayInstancingAxisOrder): number {
    const [axisM, axisN, axisO] = getAxisMapping(order);
    const xyz = [xIdx, yIdx, zIdx];
    const m = xyz[axisM];
    const n = xyz[axisN];
    const o = xyz[axisO];
    const countM = counts[axisM];
    const countN = counts[axisN];
    return m + n * countM + o * countM * countN;
}



export const WEInstancingView = (props: { initialPosition?: { x: number, y: number } }) => {
    const T_title = translate("instancingSettings.title");
    const T_showWhenLabel = translate("instancingSettings.showWhenLabel");
    const T_showWhenTooltip = translate("instancingSettings.showWhenTooltip");
    const T_showWhenAlways = translate("instancingSettings.showWhenAlways");
    const T_arraysOnlyForTemplates = translate("instancingSettings.arraysOnlyForTemplates");
    const T_arrayTitle = translate("instancingSettings.arrayTitle");
    const T_arrayInstances = translate("instancingSettings.arrayInstances");
    const T_arrayDistanceCm = translate("instancingSettings.arrayDistanceCm");
    const T_arrayGrowthOrder = translate("instancingSettings.arrayGrowthOrder");
    const T_arrayInfo = translate("instancingSettings.arrayInfo");

    const T_totalInstancesCount = translate("instancingSettings.totalInstancesCount");
    const T_zPivot = translate("instancingSettings.zPivot");
    const T_alignmentByAxis = translate("instancingSettings.axisAlignment");
    const T_propagateFormulaeFrozen = translate("instancingSettings.propagateFormulaeFrozen");
    const T_propagateFormulaeFrozenTooltip = translate("instancingSettings.propagateFormulaeFrozenTooltip");



    const [buildIdx, setBuildIdx] = useState(0);


    const EditorItemRow = VanillaWidgets.instance.EditorItemRow;
    const IntInput = VanillaWidgets.instance.IntInputStandalone;
    const editorModule = VanillaWidgets.instance.editorItemModule;
    const DropdownFieldAxisOrder = VanillaWidgets.instance.DropdownField<ArrayInstancingAxisOrder>();
    const DropdownFieldPivotZ = VanillaWidgets.instance.DropdownField<WEZPlacementPivot>();
    const DropdownFieldAlignment = VanillaWidgets.instance.DropdownField<WEPlacementAlignment>();
    const FloatInputStandalone = VanillaWidgets.instance.FloatInputStandalone;
    const IntInputStandalone = VanillaWidgets.instance.IntInputStandalone;
    const ToggleField = VanillaWidgets.instance.ToggleField;
    const wps = WorldPickerService.instance.bindingList;

    useEffect(() => {
        wps.picker.CurrentSubEntity.subscribe(async () => setBuildIdx(buildIdx + 1))
    }, [buildIdx, wps.picker.CurrentSubEntity.value])

    const defaultPosition = props.initialPosition ?? { x: 600 / window.innerWidth, y: (window.innerHeight - 300) / window.innerHeight }
    const arrayToXYZ = (x: number[]) => ({ x: x[0], y: x[1], z: x[2] })
    const xyzToArray = (x: { x: number, y: number, z: number }): [number, number, number] => [x.x, x.y, x.z]
    return <Portal>
        <Panel draggable header={T_title} className="k45_we_floatingSettingsPanel k45_contentFillPanel" initialPosition={defaultPosition} style={{ height: "450rem", display: "flex", flexDirection: "column" }}
            contentClassName="k45_variablesListWindow">
            <FormulaeEditRow
                formulaeModule="transform" formulaeField="MustDrawFn" label={T_showWhenLabel} defaultInputField={T_showWhenAlways}
                isUsingFormulae={wps.transform.UseFormulaeToCheckIfDraw.value} onToggleFormulaeUse={(x) => wps.transform.UseFormulaeToCheckIfDraw.set(x)}
            />
            {wps.transform.UseFormulaeToCheckIfDraw.value && <div style={{ color: "var(--textColorDim)", fontSize: "var(--fontSizeXS)", textAlign: "center", display: "flex", alignContent: "center", justifyContent: "center" }}>{T_showWhenTooltip}</div>}
            <ToggleField
                label={T_propagateFormulaeFrozen}
                value={wps.transform.PropagateFormulaeFrozen.value}
                onChange={(x) => wps.transform.PropagateFormulaeFrozen.set(x)}
            />
            <div style={{ color: "var(--textColorDim)", fontSize: "var(--fontSizeXS)", textAlign: "center", padding: "0 8rem 4rem" }}>{T_propagateFormulaeFrozenTooltip}</div>
            <hr />
            <h4>{T_arrayTitle}</h4>
            {![WESimulationTextType.GameProp, WESimulationTextType.Placeholder].includes(wps.mesh.TextSourceType.value) ? <>
                {T_arraysOnlyForTemplates}
            </> : <>
                <FormulaeEditRow
                    formulaeModule="transform" formulaeField="InstanceCount" label={T_totalInstancesCount} defaultInputField={<IntInput
                        className={editorModule.input}
                        min={-1}
                        max={256}
                        value={wps.transform.InstanceCount.value}
                        onChange={(x) => { wps.transform.InstanceCount.set(x) }}
                    />}
                />
                <FormulaeEditRow
                    formulaeModule="transform" formulaeField="ArrayInstancing" label={T_arrayInstances} defaultInputField={<FocusDisabled>
                        <IntInputStandalone style={{ flexGrow: 1, flexShrink: 1 }} className={editorModule.input} min={1} max={999} value={wps.transform.ArrayInstancing.value[0]} onChange={(x) => wps.transform.ArrayInstancing.set([x, wps.transform.ArrayInstancing.value[1], wps.transform.ArrayInstancing.value[2]])} />
                        <IntInputStandalone style={{ flexGrow: 1, flexShrink: 1 }} className={editorModule.input} min={1} max={999} value={wps.transform.ArrayInstancing.value[1]} onChange={(x) => wps.transform.ArrayInstancing.set([wps.transform.ArrayInstancing.value[0], x, wps.transform.ArrayInstancing.value[2]])} />
                        <IntInputStandalone style={{ flexGrow: 1, flexShrink: 1 }} className={editorModule.input} min={1} max={999} value={wps.transform.ArrayInstancing.value[2]} onChange={(x) => wps.transform.ArrayInstancing.set([wps.transform.ArrayInstancing.value[0], wps.transform.ArrayInstancing.value[1], x])} />
                    </FocusDisabled>}
                />
                <FormulaeEditRow formulaeModule="transform" formulaeField="ArrayInstancingGapMeters" label={T_arrayDistanceCm} defaultInputField={<FocusDisabled>
                    <FloatInputStandalone style={{ flexGrow: 1, flexShrink: 1 }} className={editorModule.input} value={wps.transform.ArrayInstancingGapMeters.value[0]} onChange={(x) => wps.transform.ArrayInstancingGapMeters.set([x, wps.transform.ArrayInstancingGapMeters.value[1], wps.transform.ArrayInstancingGapMeters.value[2]])} />
                    <FloatInputStandalone style={{ flexGrow: 1, flexShrink: 1 }} className={editorModule.input} value={wps.transform.ArrayInstancingGapMeters.value[1]} onChange={(x) => wps.transform.ArrayInstancingGapMeters.set([wps.transform.ArrayInstancingGapMeters.value[0], x, wps.transform.ArrayInstancingGapMeters.value[2]])} />
                    <FloatInputStandalone style={{ flexGrow: 1, flexShrink: 1 }} className={editorModule.input} value={wps.transform.ArrayInstancingGapMeters.value[2]} onChange={(x) => wps.transform.ArrayInstancingGapMeters.set([wps.transform.ArrayInstancingGapMeters.value[0], wps.transform.ArrayInstancingGapMeters.value[1], x])} />
                </FocusDisabled>}
                />
                <EditorItemRow label={T_arrayGrowthOrder}>
                    <DropdownFieldAxisOrder
                        value={wps.transform.ArrayAxisGrowthOrder.value}
                        items={ObjectTyped.entries(ArrayInstancingAxisOrder).filter(x => typeof x[1] == "number")?.map(x => { return { displayName: { __Type: LocElementType.String, value: translate("instancingSettings.arrayGrowthOrder." + x[0]) || "<DEFAULT>" }, value: x[1] } })}
                        onChange={(x) => wps.transform.ArrayAxisGrowthOrder.set(x)}
                        style={{ flexGrow: 1, width: "inherit" }}
                    />
                </EditorItemRow>
                <EditorItemRow label={T_zPivot}>
                    <DropdownFieldPivotZ
                        value={wps.transform.PivotZ.value}
                        items={ObjectTyped.entries(WEZPlacementPivot).filter(x => typeof x[1] == "number")?.map(x => { return { displayName: { __Type: LocElementType.String, value: translate("instancingSettings.pivotZ." + x[0]) || "<DEFAULT>" }, value: x[1] } })}
                        onChange={(x) => wps.transform.PivotZ.set(x)}
                        style={{ flexGrow: 1, width: "inherit" }}
                    />
                </EditorItemRow>
                <EditorItemRow label={T_alignmentByAxis} className="buttonShrink">
                    <FocusDisabled>
                        <DropdownFieldAlignment
                            value={wps.transform.AlignmentX.value}
                            items={ObjectTyped.entries(WEPlacementAlignment).filter(x => typeof x[1] == "number")?.map(x => { return { displayName: { __Type: LocElementType.String, value: translate("instancingSettings.placingAlignment." + x[0]) || "<DEFAULT>" }, value: x[1] } })}
                            onChange={(x) => wps.transform.AlignmentX.set(x)}
                        />
                        <DropdownFieldAlignment
                            value={wps.transform.AlignmentY.value}
                            items={ObjectTyped.entries(WEPlacementAlignment).filter(x => typeof x[1] == "number")?.map(x => { return { displayName: { __Type: LocElementType.String, value: translate("instancingSettings.placingAlignment." + x[0]) || "<DEFAULT>" }, value: x[1] } })}
                            onChange={(x) => wps.transform.AlignmentY.set(x)}
                        />
                        <DropdownFieldAlignment
                            value={wps.transform.AlignmentZ.value}
                            items={ObjectTyped.entries(WEPlacementAlignment).filter(x => typeof x[1] == "number")?.map(x => { return { displayName: { __Type: LocElementType.String, value: translate("instancingSettings.placingAlignment." + x[0]) || "<DEFAULT>" }, value: x[1] } })}
                            onChange={(x) => wps.transform.AlignmentZ.set(x)}
                        />
                    </FocusDisabled>
                </EditorItemRow>

                <EditorItemRow>{T_arrayInfo}</EditorItemRow>
            </>}
        </Panel>
    </Portal>;
}
/*
    PivotZ: MultiUIValueBinding<WEZPlacementPivot>,
    AlignmentX: MultiUIValueBinding<WEPlacementAlignment>,
    AlignmentY: MultiUIValueBinding<WEPlacementAlignment>,
    AlignmentZ: MultiUIValueBinding<WEPlacementAlignment>,
    InstanceCount: MultiUIValueBinding<number>,
    InstanceCountFormulaeStr: MultiUIValueBinding<string>,
    InstanceCountFormulaeCompileResult: MultiUIValueBinding<number>,
    InstanceCountFormulaeCompileResultErrorArgs: MultiUIValueBinding<string[]>,
    */