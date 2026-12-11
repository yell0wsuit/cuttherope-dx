using System;
using System.Collections.Generic;

namespace CutTheRopeDX.GameMain
{
    /// <summary>
    /// Preview rendering modes for Om Nom skin selection slots.
    /// </summary>
    internal enum OmNomSlotPreviewMode
    {
        /// <summary>Static classic Om Nom preview.</summary>
        ClassicStatic,

        /// <summary>Animated classic Om Nom preview.</summary>
        ClassicAnimated,

        /// <summary>Flash XML-backed Om Nom skin preview.</summary>
        Xml,
    }

    /// <summary>
    /// Chooses the preview mode for Om Nom skin selection slots.
    /// </summary>
    internal static class OmNomSlotPreviewPolicy
    {
        /// <summary>
        /// Resolves the preview mode for a skin slot.
        /// </summary>
        /// <param name="skinIndex">Skin slot index.</param>
        /// <param name="selectedIndex">Currently selected skin index.</param>
        /// <returns>The preview mode to use for the slot.</returns>
        public static OmNomSlotPreviewMode Resolve(int skinIndex, int selectedIndex)
        {
            return skinIndex == 0
                ? selectedIndex == 0
                    ? OmNomSlotPreviewMode.ClassicAnimated
                    : OmNomSlotPreviewMode.ClassicStatic
                : OmNomSlotPreviewMode.Xml;
        }

        /// <summary>
        /// Rows that should hold a live preview: those that intersect the visible band, widened by a margin.
        /// </summary>
        /// <param name="scrollY">Top of the visible band in grid coordinates.</param>
        /// <param name="windowHeight">Height of the visible band.</param>
        /// <param name="rowPitch">Distance between the tops of two consecutive rows.</param>
        /// <param name="rowCount">Number of rows in the grid.</param>
        /// <param name="margin">Extra rows kept on each side of the visible ones.</param>
        /// <returns>The inclusive row range, clamped to the grid; empty (<c>Last &lt; First</c>) for an empty grid.</returns>
        public static (int First, int Last) WantedRows(float scrollY, float windowHeight, float rowPitch, int rowCount,
            int margin = 1)
        {
            if (rowCount <= 0)
            {
                return (0, -1);
            }

            int last = rowCount - 1;
            if (rowPitch <= 0f)
            {
                return (0, last);
            }

            int first = (int)MathF.Floor(scrollY / rowPitch) - margin;
            int end = (int)MathF.Ceiling((scrollY + windowHeight) / rowPitch) - 1 + margin;
            return (Math.Clamp(first, 0, last), Math.Clamp(end, 0, last));
        }

        /// <summary>
        /// Order in which to build the wanted rows: the selected row first when it is inside, then the visible rows
        /// top to bottom, then the margin rows nearest first, those ahead in the scroll direction before those
        /// behind.
        /// </summary>
        /// <param name="wanted">Rows that should hold a live preview.</param>
        /// <param name="visible">Rows that intersect the visible band, inside <paramref name="wanted"/>.</param>
        /// <param name="selectedRow">Row of the selected skin, or any value outside the range.</param>
        /// <param name="scrollDirection">Positive while scrolling down the grid, negative while scrolling up; zero
        /// counts as down.</param>
        /// <returns>Each wanted row once.</returns>
        public static IEnumerable<int> BuildOrder((int First, int Last) wanted, (int First, int Last) visible,
            int selectedRow, int scrollDirection)
        {
            bool selectedInside = selectedRow >= wanted.First && selectedRow <= wanted.Last;
            if (selectedInside)
            {
                yield return selectedRow;
            }

            List<int> rows = [];
            for (int row = Math.Max(wanted.First, visible.First); row <= Math.Min(wanted.Last, visible.Last); row++)
            {
                rows.Add(row);
            }

            List<int> above = [];
            for (int row = Math.Min(wanted.Last, visible.First - 1); row >= wanted.First; row--)
            {
                above.Add(row);
            }

            List<int> below = [];
            for (int row = Math.Max(wanted.First, visible.Last + 1); row <= wanted.Last; row++)
            {
                below.Add(row);
            }

            rows.AddRange(scrollDirection < 0 ? above : below);
            rows.AddRange(scrollDirection < 0 ? below : above);
            foreach (int row in rows)
            {
                if (!selectedInside || row != selectedRow)
                {
                    yield return row;
                }
            }
        }
    }
}
