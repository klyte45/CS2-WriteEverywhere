import { Entity, replaceArgs, VanillaComponentResolver, VanillaFnResolver } from "@klyte45/vuio-commons";
import { BaseStringInputDialog, StringInputDialog, StringInputWithOverrideDialog, FilePickerDialog, ListActionTypeArray, ListWithPreviewTab } from "@klyte45/vuio-commons";
import { ConfirmationDialog, Portal } from "cs2/ui";
import { useEffect, useState } from "react";
import { CityDetailResponse, LayoutsService } from "services/LayoutsService";
import { translate } from "utils/translate";
import { FileService } from "services/FileService";
import { ModFolder } from "utils/ModFolder";

type Props = {}

enum Modals {
    NONE,
    CONFIRMING_DELETE,
    EXPORTING_TEMPLATE,
    SUCCESS_EXPORTING_TEMPLATE,
}

export const CityLayoutsTab = (props: Props) => {
    const i_addItem = "coui://uil/Standard/Plus.svg";
    const i_bookmarkMods = "coui://uil/Standard/Puzzle.svg";

    const T_addItem = translate("cityLayoutsTab.addTemplateFromXml")
    const T_usages = translate("cityLayoutsTab.usages")
    const T_rename = translate("cityLayoutsTab.rename")
    const T_duplicate = translate("cityLayoutsTab.duplicate")
    const T_delete = translate("cityLayoutsTab.delete")
    const T_export = translate("cityLayoutsTab.exportXml")
    const T_confirmDeleteText = translate("cityLayoutsTab.confirmDeleteText")
    const T_renameDialogTitle = translate("cityLayoutsTab.renameDialog.title")
    const T_renameDialogText = translate("cityLayoutsTab.renameDialog.text")
    const T_confirmOverrideText = translate("cityLayoutsTab.confirmOverrideOnRename")
    const T_duplicateDialogTitle = translate("cityLayoutsTab.duplicateDialog.title")
    const T_duplicateDialogText = translate("cityLayoutsTab.duplicateDialog.text")
    const T_exportXmlDialogTitle = translate("cityLayoutsTab.exportXml.title")
    const T_exportXmlDialogText = translate("cityLayoutsTab.exportXml.text")
    const T_successMessage = translate("cityLayoutsTab.exportXml.successMessage")
    const T_goToFileFolder = translate("cityLayoutsTab.exportXml.goToFileFolder")
    const T_back = translate("cityLayoutsTab.exportXml.back")


    const T_addDialogTitle = translate("cityLayoutsTab.addTemplateXmlDialog.title")
    const T_addDialogText = translate("cityLayoutsTab.addTemplateXmlDialog.text")
    const T_addDialogErrorGeneric = translate("cityLayoutsTab.addTemplateXmlDialog.errorLoadingFontMsg")
    const T_templateFromMods = translate("cityLayoutsTab.addTemplateXmlDialog.templateFromMods")

    const units = VanillaFnResolver.instance.unit.Unit;
    const formatInteger = VanillaFnResolver.instance.localizedNumber.useNumberFormat(units.Integer, false);
    const FocusDisabled = VanillaComponentResolver.instance.FOCUS_DISABLED;
    const buttonClass = VanillaComponentResolver.instance.toolButtonTheme.button;

    const [selectedTemplate, setSelectedTemplate] = useState(null as null | string);
    const [layoutList, setLayoutList] = useState({} as Record<string, any>);
    const [selectedTemplateDetails, setSelectedTemplateDetails] = useState(null as null | CityDetailResponse);
    const [currentModal, setCurrentModal] = useState(Modals.NONE);
    const [lastXmlExportedLayoutName, setLastXmlExportedLayoutName] = useState("");
    const [buildIdx, setBuildIdx] = useState(0);


    const [layoutFolder, setLayoutFolder] = useState("")
    const [extensionsImport, setExtensionsImport] = useState("")


    const [modsLayoutsFolder, setModsLayoutsFolder] = useState([] as ModFolder[])

    useEffect(() => {
        FileService.getLayoutFolder().then(setLayoutFolder);
        (async () => {
            const storedLayoutExt = await FileService.getStoredLayoutExtension()
            return "*." + storedLayoutExt
        })().then(setExtensionsImport)
        LayoutsService.listModsLoadableTemplates().then(setModsLayoutsFolder)
    }, [])

    useEffect(() => { LayoutsService.listCityTemplates().then(setLayoutList) }, [selectedTemplate])
    useEffect(() => {
        LayoutsService.getCityTemplateDetail(selectedTemplate!).then((x) => {
            setSelectedTemplateDetails(x)
            if (selectedTemplate) setTimeout(() => setBuildIdx(buildIdx + 1), 600);
        })
    }, [selectedTemplate, buildIdx])



    const actions = [
        { className: "negativeBtn", action() { setCurrentModal(Modals.CONFIRMING_DELETE) }, text: T_delete },
        { className: "neutralBtn", action() { setIsRenamingLayout(true) }, text: T_rename },
        { className: "neutralBtn", action() { setIsDuplicatingLayout(true) }, text: T_duplicate },
        null,
        { className: "neutralBtn", action() { setCurrentModal(Modals.EXPORTING_TEMPLATE) }, text: T_export },

    ]
    const detailsFields = selectedTemplateDetails ? [{ key: T_usages, value: formatInteger(selectedTemplateDetails.usages) }, { key: "GUID", value: layoutList[selectedTemplate!] }] : undefined

    const exportTemplateCallback = async (fileName?: string) => {
        if (!fileName || !selectedTemplate) return;
        const filepath = await LayoutsService.exportCityLayoutAsXml(selectedTemplate, fileName);
        setLastXmlExportedLayoutName(filepath)
        setCurrentModal(Modals.SUCCESS_EXPORTING_TEMPLATE);
    }

    const displayingModal = () => {
        switch (currentModal) {
            case Modals.CONFIRMING_DELETE: return <ConfirmationDialog onConfirm={() => { setCurrentModal(0); LayoutsService.deleteTemplate(selectedTemplate!); setSelectedTemplate(null) }} onCancel={() => setCurrentModal(0)} message={T_confirmDeleteText} />
            case Modals.EXPORTING_TEMPLATE: return <BaseStringInputDialog onConfirm={exportTemplateCallback} dialogTitle={T_exportXmlDialogTitle} dialogPromptText={T_exportXmlDialogText} initialValue={selectedTemplate!} translate={translate} />
            case Modals.SUCCESS_EXPORTING_TEMPLATE: return <ConfirmationDialog onConfirm={() => { LayoutsService.openExportedFilesFolder(); setCurrentModal(0) }} onCancel={() => setCurrentModal(0)} confirm={T_goToFileFolder} cancel={T_back} message={replaceArgs(T_successMessage, { "name": lastXmlExportedLayoutName })} />
        }
    }


    const [isRenamingLayout, setIsRenamingLayout] = useState(false);
    const onRenameLayout = (x: string) => {
        LayoutsService.renameCityTemplate(selectedTemplate!, x!);
        setSelectedTemplate(x!);
    }
    const [isDuplicatingLayout, setIsDuplicatingLayout] = useState(false);
    const onDuplicateLayout = (x: string) => {
        LayoutsService.duplicateCityTemplate(selectedTemplate!, x!);
        setSelectedTemplate(x!);
    }

    const [alertToDisplay, setAlertToDisplay] = useState(undefined as string | undefined)
    const [isAskingPathAdd, setIsAskingPathAdd] = useState(false);
    const onAskPathAdd = async (paths?: string[]) => {
        if (!paths?.length) return;
        const imported = await LayoutsService.importAsCityTemplatesFromXml(paths);
        if (imported?.length) {
            setSelectedTemplate(imported[imported.length - 1]);
            if (imported.length < paths.length) {
                setAlertToDisplay(T_addDialogErrorGeneric);
            }
        } else {
            setAlertToDisplay(T_addDialogErrorGeneric);
        }
    }

    const listActions: ListActionTypeArray = [
        {
            isContext: false,
            onSelect: () => setIsAskingPathAdd(true),
            src: i_addItem,
            tooltip: T_addItem,
            focusKey: FocusDisabled,
            className: buttonClass
        }
    ]
    return <>
        <ListWithPreviewTab listActions={listActions} itemActions={actions} detailsFields={detailsFields} listItems={Object.keys(layoutList ?? {})} selectedKey={selectedTemplate!} onChangeSelection={setSelectedTemplate} >
            <div className="k45_we_tabWithPreview_previewControls">

            </div>
        </ListWithPreviewTab>
        <StringInputWithOverrideDialog dialogTitle={T_renameDialogTitle} dialogPromptText={T_renameDialogText} dialogOverrideText={T_confirmOverrideText} initialValue={selectedTemplate!}
            translate={translate}
            isActive={isRenamingLayout} setIsActive={setIsRenamingLayout}
            isShortCircuitCheckFn={(x) => !x || x == selectedTemplate}
            checkIfExistsFn={LayoutsService.checkCityTemplateExists}
            actionOnSuccess={onRenameLayout}
        />
        <StringInputWithOverrideDialog dialogTitle={T_duplicateDialogTitle} dialogPromptText={T_duplicateDialogText} dialogOverrideText={T_confirmOverrideText} initialValue={selectedTemplate!}
            translate={translate}
            isActive={isDuplicatingLayout} setIsActive={setIsDuplicatingLayout}
            isShortCircuitCheckFn={(x) => !x || x == selectedTemplate}
            checkIfExistsFn={LayoutsService.checkCityTemplateExists}
            actionOnSuccess={onDuplicateLayout}
        />
        <FilePickerDialog dialogTitle={T_addDialogTitle} dialogPromptText={T_addDialogText} isActive={isAskingPathAdd} setIsActive={setIsAskingPathAdd}
            allowMultiple
            actionOnSuccess={onAskPathAdd} allowedExtensions={extensionsImport} initialFolder={layoutFolder} bookmarks={modsLayoutsFolder.sort((a, b) => a.ModName.localeCompare(b.ModName)).map(x => {
                return {
                    name: x.ModName,
                    targetPath: x.Location
                }
            })} bookmarksTitle={T_templateFromMods} bookmarksIcon={i_bookmarkMods} generateDataProvider={FileService.generateDataProvider} translate={translate} />

        <Portal>
            {alertToDisplay && <ConfirmationDialog onConfirm={() => { setAlertToDisplay(void 0); }} cancellable={false} dismissible={false} message={alertToDisplay} confirm={"OK"} />}
            {displayingModal()}
        </Portal>
    </>
};

