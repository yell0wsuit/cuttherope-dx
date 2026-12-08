using System.Linq;

using CutTheRopeDX.GameMain;

using Xunit;

namespace CutTheRopeDX.Tests
{
    /// <summary>
    /// Guards the Om Nom picker's preview window: only rows near the visible ones get a live preview built, and
    /// the selected row is built first.
    /// </summary>
    public sealed class OmNomSlotPreviewWindowTests
    {
        [Fact]
        public void TopOfGrid()
        {
            Assert.Equal((0, 3), OmNomSlotPreviewPolicy.WantedRows(0, 900, 400, 11));
        }

        [Fact]
        public void MiddleOfGrid()
        {
            Assert.Equal((3, 7), OmNomSlotPreviewPolicy.WantedRows(1700, 900, 400, 11));
        }

        [Fact]
        public void BottomClamps()
        {
            Assert.Equal((7, 10), OmNomSlotPreviewPolicy.WantedRows(3500, 900, 400, 11));
        }

        [Fact]
        public void OverscrollClamps()
        {
            Assert.Equal((0, 1), OmNomSlotPreviewPolicy.WantedRows(-500, 900, 400, 11));
            Assert.Equal((10, 10), OmNomSlotPreviewPolicy.WantedRows(9000, 900, 400, 11));
        }

        [Fact]
        public void SingleRowGrid()
        {
            Assert.Equal((0, 0), OmNomSlotPreviewPolicy.WantedRows(0, 900, 400, 1));
        }

        [Fact]
        public void VisibleRowsOnlyWithoutAMargin()
        {
            Assert.Equal((0, 2), OmNomSlotPreviewPolicy.WantedRows(0, 900, 400, 11, margin: 0));
        }

        [Fact]
        public void SelectedRowBuildsFirst()
        {
            Assert.Equal(9, OmNomSlotPreviewPolicy.BuildOrder((7, 10), (8, 10), 9, scrollDirection: 0).First());
            Assert.Equal([5, 4, 6, 7, 3], OmNomSlotPreviewPolicy.BuildOrder((3, 7), (4, 6), 5, scrollDirection: 1));
        }

        [Fact]
        public void TopOfTheGridBuildsInReadingOrder()
        {
            Assert.Equal([0, 1, 2, 3], OmNomSlotPreviewPolicy.BuildOrder((0, 3), (0, 2), -1, scrollDirection: 0));
        }

        [Fact]
        public void VisibleRowsBuildTopToBottomThenTheRowAhead()
        {
            Assert.Equal([4, 5, 6, 7, 3], OmNomSlotPreviewPolicy.BuildOrder((3, 7), (4, 6), -1, scrollDirection: 1));
            Assert.Equal([4, 5, 6, 7, 3], OmNomSlotPreviewPolicy.BuildOrder((3, 7), (4, 6), 9, scrollDirection: 0));
        }

        [Fact]
        public void ScrollingUpBuildsTheRowAboveFirst()
        {
            Assert.Equal([4, 5, 6, 3, 7], OmNomSlotPreviewPolicy.BuildOrder((3, 7), (4, 6), -1, scrollDirection: -1));
        }

        [Fact]
        public void WiderMarginsBuildNearestFirst()
        {
            Assert.Equal([4, 5, 7, 8, 3, 2, 1],
                OmNomSlotPreviewPolicy.BuildOrder((1, 8), (4, 6), 6, scrollDirection: 1).Skip(1));
        }
    }
}
