import { WESimulationTextType } from "services/WEFormulaeElement";

const TRANSFORM_SCALE_HELP: Partial<Record<WESimulationTextType, string>> = {
    [WESimulationTextType.Text]: "glossary.content.formulae.scale.text",
    [WESimulationTextType.Image]: "glossary.content.formulae.scale.image",
    [WESimulationTextType.NineSlice]: "glossary.content.formulae.scale.nineSlice",
    [WESimulationTextType.WhiteTexture]: "glossary.content.formulae.scale.whiteTexture",
    [WESimulationTextType.WhiteCube]: "glossary.content.formulae.scale.whiteCube",
    [WESimulationTextType.MatrixTransform]: "glossary.content.formulae.scale.matrixTransform",
};

export function getTransformScaleHelpKey(textType: WESimulationTextType): string | undefined {
    return TRANSFORM_SCALE_HELP[textType];
}

/** Types that size via transform scale (not GameProp / not matrix-only). */
export const TRANSFORM_SCALE_TYPES: WESimulationTextType[] = [
    WESimulationTextType.Text,
    WESimulationTextType.Image,
    WESimulationTextType.NineSlice,
    WESimulationTextType.WhiteTexture,
    WESimulationTextType.WhiteCube,
];