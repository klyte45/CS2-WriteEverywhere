using Belzont.Utils;
using Game;
using Game.Common;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace BelzontWE
{
    public partial class WETemplateManager
    {
        #region Entity Processing
        // Methods for processing entities in the main thread


        /// <summary>
        /// Calculates spacing and offset for array instancing based on alignment settings.
        /// Used for justified, centered, and right-aligned layout patterns.
        /// </summary>
        internal static void GetSpacingAndOffset(uint totalSlotsRow, int originalTotalSlots, WEPlacementAlignment axisAlignment, ref float3 spacing, out float3 offset)
        {
            offset = float3.zero;
            if (totalSlotsRow <= originalTotalSlots && axisAlignment != WEPlacementAlignment.Left)
            {
                var lineWidth = (totalSlotsRow - 1) * spacing;
                var originalWidth = (originalTotalSlots - 1) * spacing;
                switch (axisAlignment)
                {
                    case WEPlacementAlignment.Center:
                        offset = (originalWidth - lineWidth) / 2;
                        break;
                    case WEPlacementAlignment.Right:
                        offset = originalWidth - lineWidth;
                        break;
                    case WEPlacementAlignment.Justified:
                        spacing = totalSlotsRow == 1 ? 0 : originalWidth / (totalSlotsRow - 1);
                        break;
                }
            }
        }

        /// <summary>
        /// Enqueues a material to be destroyed on the next frame.
        /// Used for cleanup of dynamically created materials.
        /// </summary>
        public void EnqueueToBeDestructed(Material m)
        {
            m_executionQueue.Enqueue((x) =>
            {
                GameObject.Destroy(m);
                return 1;
            });
        }

        #endregion
    }
}
