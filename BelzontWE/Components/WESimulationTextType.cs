namespace BelzontWE
{
    public enum WESimulationTextType
    {
        Text = 0,
        Image = 1,
        Placeholder = 2,
        Archetype = 3,
        WhiteTexture = 4,
        MatrixTransform = 5,
        WhiteCube = 6,
        GameProp = 7,
        NineSlice = 8,
    }

    public static class WESimulationTextTypeExtensions
    {
        /// <summary>Layout placeholders use fixed transform scale only (no scale formulae).</summary>
        public static bool SupportsTransformScaleFormulae(WESimulationTextType type)
            => type is WESimulationTextType.Text
                or WESimulationTextType.Image
                or WESimulationTextType.NineSlice
                or WESimulationTextType.WhiteTexture
                or WESimulationTextType.WhiteCube;
    }
}