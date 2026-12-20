import { VanillaComponentResolver } from "@klyte45/vuio-commons";
import { FocusDisabled } from "cs2/input";
import { FormattedParagraphs, MarkdownRenderer, Panel, Portal, Scrollable } from "cs2/ui";
import { trigger } from "cs2/api";
import { useEffect, useMemo, useState } from "react";
import { translate } from "utils/translate";
import "../style/floatingPanels.scss";

const markdownRenderer = new MarkdownRenderer();
const EXTERNAL_LINK_PATTERN = /^https?:\/\//i;

let openContentKey: string | null = null;
const listeners = new Set<() => void>();

export function openFormulaeContextHelp(contentKey: string) {
    openContentKey = contentKey;
    listeners.forEach((l) => l());
}

export function closeFormulaeContextHelp() {
    openContentKey = null;
    listeners.forEach((l) => l());
}

export const FormulaeContextHelpPanelHost = () => {
    const PanelTitleBar = VanillaComponentResolver.instance.PanelTitleBar;
    const [, revision] = useState(0);
    useEffect(() => {
        const bump = () => revision((n) => n + 1);
        listeners.add(bump);
        return () => { listeners.delete(bump); };
    }, []);

    const renderer = useMemo(() => markdownRenderer, []);
    const contentKey = openContentKey;
    if (!contentKey) return null;

    return (
        <Portal>
            <Panel
                draggable
                className="k45_we_floatingSettingsPanel"
                initialPosition={{ x: 0.55, y: 0.15 }}
                header={
                    <PanelTitleBar onCloseOverride={closeFormulaeContextHelp} style={{width: "100%"}}>
                        {translate("formulaeHelp.panelTitle")}
                    </PanelTitleBar>
                }
                style={{ maxWidth: "50vw", height: "30vh" }}
            >
                <FocusDisabled>
                    <Scrollable className="k45_we_formulaeHelpBody">
                        <FormattedParagraphs
                            renderer={renderer}
                            onLinkSelect={(data) => { if (EXTERNAL_LINK_PATTERN.test(data)) trigger("paradox", "showLink", data); }}
                        >{translate(contentKey)}</FormattedParagraphs>
                    </Scrollable>
                </FocusDisabled>
            </Panel>
        </Portal>
    );
};