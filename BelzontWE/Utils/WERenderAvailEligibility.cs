using Unity.Entities;

#if BURST
using Unity.Burst;
#endif

namespace BelzontWE.Utils
{
    /// <summary>
    /// Shared rules for whether a <see cref="WEPreCullingSystem.WERenderData"/> row should stay in
    /// <c>m_availToDraw</c> (renderer + emissive consumers). Matches <see cref="WERendererSystem"/> plan skips.
    /// </summary>
#if BURST
    [BurstCompile]
#endif
    internal static class WERenderAvailEligibility
    {
        public static bool ShouldKeep(
            in WEPreCullingSystem.WERenderData item,
            in WETextDataMesh mesh,
            in WETextDataMain main,
            in WERenderPickerSnapshot picker)
        {
            if (item.transformMatrix == default)
                return false;

            var textEntity = item.textDataEntity;
            var allowSelectedGamePropMatrix = mesh.TextType == WESimulationTextType.GameProp
                                              && picker.pickerEnabled
                                              && picker.currentSubEntity == textEntity;
            if (main.nextUpdateFrame == 0 && !allowSelectedGamePropMatrix)
                return false;

            var doRender = mesh.TextType switch
            {
                WESimulationTextType.Placeholder or WESimulationTextType.GameProp => picker.pickerSelected,
                WESimulationTextType.MatrixTransform => false,
                _ => true,
            };

            if (doRender && allowSelectedGamePropMatrix)
                return true;

            if (!doRender)
                return false;

            if (!mesh.HasBRI)
                doRender = ApplyNoBriDoRender(in mesh, picker.pickerSelected);

            return doRender;
        }

        private static bool ApplyNoBriDoRender(in WETextDataMesh mesh, bool pickerSelected)
            => mesh.TextType switch
            {
                WESimulationTextType.Text or WESimulationTextType.Image or WESimulationTextType.NineSlice
                    or WESimulationTextType.Placeholder => pickerSelected,
                _ => true,
            };
    }
}