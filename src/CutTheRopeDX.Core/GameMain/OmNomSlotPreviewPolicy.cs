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
        /// Whether a row is far enough outside the wanted range to give its preview back.
        /// </summary>
        /// <param name="row">Row to check.</param>
        /// <param name="wanted">Rows that should hold a live preview.</param>
        /// <param name="releaseDistance">Rows of slack kept beyond the wanted range so small scrolls do not churn.</param>
        /// <returns><see langword="true"/> when the row's preview should be released.</returns>
        public static bool ShouldRelease(int row, (int First, int Last) wanted, int releaseDistance = 2)
        {
            return row < wanted.First - releaseDistance || row > wanted.Last + releaseDistance;
        }

        /// <summary>
        /// Order in which to build the wanted rows: the selected row first when it is inside, then the rest from
        /// the middle of the range outwards (the upper row first on ties).
        /// </summary>
        /// <param name="wanted">Rows that should hold a live preview.</param>
        /// <param name="selectedRow">Row of the selected skin, or any value outside the range.</param>
        /// <returns>Each wanted row once.</returns>
        public static IEnumerable<int> BuildOrder((int First, int Last) wanted, int selectedRow)
        {
            bool selectedInside = selectedRow >= wanted.First && selectedRow <= wanted.Last;
            if (selectedInside)
            {
                yield return selectedRow;
            }

            float center = (wanted.First + wanted.Last) / 2f;
            List<int> rows = [];
            for (int row = wanted.First; row <= wanted.Last; row++)
            {
                if (!selectedInside || row != selectedRow)
                {
                    rows.Add(row);
                }
            }

            rows.Sort((a, b) =>
            {
                int byDistance = MathF.Abs(a - center).CompareTo(MathF.Abs(b - center));
                return byDistance != 0 ? byDistance : a.CompareTo(b);
            });
            foreach (int row in rows)
            {
                yield return row;
            }
        }
    }
}
