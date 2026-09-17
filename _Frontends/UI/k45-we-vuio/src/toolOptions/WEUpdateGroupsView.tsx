import { VanillaComponentResolver, VanillaWidgets } from "@klyte45/vuio-commons";
import { Panel, Portal, Scrollable } from "cs2/ui";
import { useEffect, useMemo, useState } from "react";
import { WorldPickerService } from "services/WorldPickerService";
import { translate } from "utils/translate";
import "../style/floatingPanels.scss";
import "../style/variablesWindow.scss";
import "../style/updateGroupsWindow.scss";

const i_ExcludeBtnIcon = "coui://uil/Standard/XClose.svg";

type RegisteredGroup = { id: number, hex: string, localeKey: string };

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

/** Table / row label — no id (id lives in the hex column). Unregistered → unset placeholder. */
function displayLabelFor(id: number, localeKey: string | undefined, unsetLabel: string): string {
    const hex = toHex(id);
    if (!localeKey) return unsetLabel;
    if (localeKey.startsWith("K45::WE.vuio[")) {
        const inner = localeKey.slice("K45::WE.vuio[".length, -1);
        const tr = translate(inner);
        return tr && tr !== inner ? tr : hex;
    }
    if (/^0x[0-9A-Fa-f]{1,8}$/.test(localeKey)) {
        const inner = `updateGroups.${hex}`;
        const tr = translate(inner);
        return tr && tr !== inner ? tr : hex;
    }
    return localeKey;
}

/** Popup suggestion — label + hex so both are searchable. */
function suggestionTextFor(id: number, localeKey: string | undefined, unsetLabel: string): string {
    return `${displayLabelFor(id, localeKey, unsetLabel)} ${toHex(id)}`;
}

function idFromSuggestionText(text: string, registered: RegisteredGroup[], unsetLabel: string): number | null {
    const trimmed = text.trim();
    for (const r of registered) {
        if (suggestionTextFor(r.id, r.localeKey, unsetLabel) === trimmed) return r.id >>> 0;
    }
    const trailing = trimmed.match(/(0x[0-9A-Fa-f]{1,8})\s*$/i);
    if (trailing) return parseHex(trailing[1]);
    return parseHex(trimmed);
}

export const WEUpdateGroupsView = (props: { initialPosition?: { x: number, y: number } }) => {
    const T_title = translate("updateGroups.title");
    const T_hex = translate("updateGroups.hexColumn");
    const T_label = translate("updateGroups.labelColumn");
    const T_addHex = translate("updateGroups.addHex");
    const T_noGroups = translate("updateGroups.noGroupsLbl");
    const T_inherited = translate("updateGroups.inheritedFromParent");
    const T_remove = translate("updateGroups.remove");
    const T_unionSuggest = translate("updateGroups.unionSuggestions");
    const T_invalidHex = translate("updateGroups.invalidHex");
    const T_unsetGroup = translate("updateGroups.unsetGroup");

    const wps = WorldPickerService.instance.bindingList;
    const [buildIdx, setBuildIdx] = useState(0);
    const [query, setQuery] = useState("");
    const [registered, setRegistered] = useState<RegisteredGroup[]>([]);
    const [hexError, setHexError] = useState(false);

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

    const tryAddFromText = (text: string, clearOnSuccess: boolean) => {
        const id = idFromSuggestionText(text, registered, T_unsetGroup);
        if (id == null) {
            setHexError(true);
            return false;
        }
        setHexError(false);
        setGroups([...groups, id]);
        if (clearOnSuccess) setQuery("");
        return true;
    };

    const defaultPosition = props.initialPosition ?? { x: 620 / window.innerWidth, y: 120 / window.innerHeight };
    const PopupSearchField = VanillaWidgets.instance.PopupSearchField;
    const EditorItemRowNoFocus = VanillaWidgets.instance.EditorItemRowNoFocus;

    const availableRegistered = registered.filter(r => !groups.includes(r.id >>> 0));
    const q = query.trim().toLowerCase();
    const suggestions = availableRegistered
        .filter(r => {
            if (!q) return true;
            const label = displayLabelFor(r.id, r.localeKey, T_unsetGroup).toLowerCase();
            const hex = toHex(r.id).toLowerCase();
            const suggestion = suggestionTextFor(r.id, r.localeKey, T_unsetGroup).toLowerCase();
            return label.includes(q) || hex.includes(q) || suggestion.includes(q) || String(r.id >>> 0).includes(q);
        })
        .map(r => ({
            value: suggestionTextFor(r.id, r.localeKey, T_unsetGroup),
            favorite: false
        }))
        .sort((a, b) => a.value.localeCompare(b.value, undefined, { sensitivity: "base" }))
        .slice(0, 100);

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
                                <span className="k45_updateGroupsRowLabel">{displayLabelFor(id, labelById.get(id), T_unsetGroup)}</span>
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
                    <PopupSearchField
                        value={query}
                        suggestions={suggestions}
                        onChange={(v) => {
                            const exact = availableRegistered.find(
                                r => suggestionTextFor(r.id, r.localeKey, T_unsetGroup) === v
                            );
                            if (exact) {
                                setHexError(false);
                                setGroups([...groups, exact.id >>> 0]);
                                setQuery("");
                                return;
                            }
                            setQuery(v);
                            if (hexError) setHexError(false);
                        }}
                    />
                    <button className="positiveBtn" onClick={() => tryAddFromText(query, true)}>{T_addHex}</button>
                </div>
                {hexError && <div className="k45_updateGroupsHexError">{T_invalidHex}</div>}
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
