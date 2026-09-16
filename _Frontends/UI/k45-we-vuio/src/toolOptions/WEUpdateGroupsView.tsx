import { LocElementType, VanillaComponentResolver, VanillaWidgets } from "@klyte45/vuio-commons";
import { Panel, Portal, Scrollable } from "cs2/ui";
import { useEffect, useMemo, useState } from "react";
import { WorldPickerService } from "services/WorldPickerService";
import { translate } from "utils/translate";
import "../style/floatingPanels.scss";
import "../style/variablesWindow.scss";
import "../style/updateGroupsWindow.scss";

const i_ExcludeBtnIcon = "coui://uil/Standard/XClose.svg";

function toHex(id: number): string {
    const u = id >>> 0;
    return "0x" + u.toString(16).toUpperCase().padStart(8, "0");
}

function parseHex(text: string): number | null {
    const s = text.trim();
    if (!s) return null;
    const bare = s.toLowerCase().startsWith("0x") ? s.slice(2) : s;
    if (!bare || bare.length > 8 || !/^[0-9a-fA-F]+$/.test(bare)) return null;
    return Number.parseInt(bare, 16) >>> 0;
}

function displayLabelFor(id: number, localeKey: string | undefined): string {
    const hex = toHex(id);
    if (!localeKey) return hex;
    // Registered keys are assembled locale ids; translate vuio-relative keys when possible.
    if (localeKey.startsWith("K45::WE.vuio[")) {
        const inner = localeKey.slice("K45::WE.vuio[".length, -1);
        const tr = translate(inner);
        return tr && tr !== inner ? `${tr} (${hex})` : `${localeKey} (${hex})`;
    }
    // Builtin registry keys are plain 0xXXXXXXXX — resolve via updateGroups.{hex}.
    if (/^0x[0-9A-Fa-f]{1,8}$/.test(localeKey)) {
        const inner = `updateGroups.${hex}`;
        const tr = translate(inner);
        return tr && tr !== inner ? `${tr} (${hex})` : hex;
    }
    return `${localeKey} (${hex})`;
}

export const WEUpdateGroupsView = (props: { initialPosition?: { x: number, y: number } }) => {
    const T_title = translate("updateGroups.title");
    const T_hex = translate("updateGroups.hexColumn");
    const T_label = translate("updateGroups.labelColumn");
    const T_addHex = translate("updateGroups.addHex");
    const T_addRegistered = translate("updateGroups.addRegistered");
    const T_noGroups = translate("updateGroups.noGroupsLbl");
    const T_inherited = translate("updateGroups.inheritedFromParent");
    const T_remove = translate("updateGroups.remove");
    const T_unionSuggest = translate("updateGroups.unionSuggestions");
    const T_invalidHex = translate("updateGroups.invalidHex");

    const wps = WorldPickerService.instance.bindingList;
    const [buildIdx, setBuildIdx] = useState(0);
    const [hexInput, setHexInput] = useState("");
    const [registered, setRegistered] = useState<{ id: number, hex: string, localeKey: string }[]>([]);
    const [hexError, setHexError] = useState(false);
    const [pickedRegistered, setPickedRegistered] = useState<number>(-1);

    const groups = (wps.transform.UpdateGroups.value ?? []).map(x => x >>> 0);
    const inherited = !!wps.transform.InheritedFormulaeFrozen.value;
    const disabled = inherited;

    useEffect(() => {
        wps.picker.CurrentSubEntity.subscribe(async () => setBuildIdx(buildIdx + 1));
        WorldPickerService.listRegisteredUpdateGroups().then(x => setRegistered(x ?? []));
    }, [buildIdx, wps.picker.CurrentSubEntity.value]);

    const labelById = useMemo(() => {
        const map = new Map<number, string>();
        for (const r of registered) map.set(r.id >>> 0, r.localeKey);
        return map;
    }, [registered]);

    const setGroups = (next: number[]) => {
        const unique: number[] = [];
        for (const id of next) {
            const u = id >>> 0;
            if (!unique.includes(u)) unique.push(u);
        }
        wps.transform.UpdateGroups.set(unique);
        setBuildIdx(buildIdx + 1);
    };

    const defaultPosition = props.initialPosition ?? { x: 620 / window.innerWidth, y: 120 / window.innerHeight };
    const StringInput = VanillaWidgets.instance.StringInputField;
    const DropdownField = VanillaWidgets.instance.DropdownField<number>();
    const EditorItemRow = VanillaWidgets.instance.EditorItemRow;
    const EditorItemRowNoFocus = VanillaWidgets.instance.EditorItemRowNoFocus;

    const registeredItems = [
        { displayName: { __Type: LocElementType.String as LocElementType.String, value: T_addRegistered }, value: -1 },
        ...registered
            .filter(r => !groups.includes(r.id >>> 0))
            .map(r => ({
                displayName: { __Type: LocElementType.String as LocElementType.String, value: displayLabelFor(r.id, r.localeKey) },
                value: r.id >>> 0
            }))
    ];

    return <Portal>
        <Panel draggable header={T_title}
            className="k45_we_floatingSettingsPanel k45_contentFillPanel k45_updateGroupsPanel"
            initialPosition={defaultPosition}
            contentClassName="k45_variablesListWindow">
            {inherited && <div className="k45_updateGroupsInherited">{T_inherited}</div>}
            {!!groups.length && <EditorItemRowNoFocus className="k45_variablesRow">
                <div className="k45_varKey">{T_hex}</div>
                <div className="k45_varValue">{T_label}</div>
            </EditorItemRowNoFocus>}
            <Scrollable className="k45_updateGroupsScroll">
                {groups.length
                    ? groups.map((id, i) => (
                        <EditorItemRowNoFocus key={`${id}-${i}`} className="k45_variablesRow">
                            <div className="k45_varKey">{toHex(id)}</div>
                            <div className="k45_varValue k45_updateGroupsRowValue">
                                <span className="k45_updateGroupsRowLabel">{displayLabelFor(id, labelById.get(id))}</span>
                                {!disabled && <VanillaComponentResolver.instance.ToolButton
                                    onSelect={() => setGroups(groups.filter((_, idx) => idx !== i))}
                                    src={i_ExcludeBtnIcon}
                                    focusKey={VanillaComponentResolver.instance.FOCUS_DISABLED}
                                    className={VanillaComponentResolver.instance.toolButtonTheme.button}
                                    tooltip={T_remove} />}
                            </div>
                        </EditorItemRowNoFocus>
                    ))
                    : <div className="k45_variablesEmpty">{T_noGroups}</div>}
            </Scrollable>
            {!disabled && <div className="k45_dialogBtns k45_updateGroupsFooter">
                <div className="k45_updateGroupsAddHexRow">
                    <StringInput value={hexInput} onChange={setHexInput} maxLength={10} />
                    <button className="positiveBtn" onClick={() => {
                        const parsed = parseHex(hexInput);
                        if (parsed == null) { setHexError(true); return; }
                        setHexError(false);
                        setGroups([...groups, parsed]);
                        setHexInput("");
                    }}>{T_addHex}</button>
                </div>
                {hexError && <div className="k45_updateGroupsHexError">{T_invalidHex}</div>}
                {registeredItems.length > 1 && <EditorItemRow label={T_addRegistered}>
                    <div className="k45_updateGroupsRegisteredDropdown">
                        <DropdownField
                            value={pickedRegistered}
                            items={registeredItems}
                            onChange={(x) => {
                                setPickedRegistered(x);
                                if (x >= 0) {
                                    setGroups([...groups, x]);
                                    setPickedRegistered(-1);
                                }
                            }}
                        />
                    </div>
                </EditorItemRow>}
                <button className="neutralBtn k45_fullWidthBtn" onClick={() => {
                    WorldPickerService.suggestUpdateGroupsFromFormulae().then(suggested => {
                        if (!suggested?.length) return;
                        setGroups([...groups, ...suggested]);
                    });
                }}>{T_unionSuggest}</button>
            </div>}
        </Panel>
    </Portal>;
};
