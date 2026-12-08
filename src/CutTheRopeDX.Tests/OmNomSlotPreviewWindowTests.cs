using System.Linq;

using CutTheRopeDX.GameMain;

using Xunit;

namespace CutTheRopeDX.Tests
{
    /// <summary>
    /// Guards the Om Nom picker's preview window: only rows near the visible ones get a live preview, rows far
    /// outside it give theirs back, and the selected row is built first.
    /// </summary>
    public sealed class OmNomSlotPreviewWindowTests
    {
        private static readonly int[] ReleasedRows = [0, 1, 2, 3, 4];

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
        public void JumpReleasesEverythingFromTheTop()
        {
            (int First, int Last) wanted = OmNomSlotPreviewPolicy.WantedRows(3500, 900, 400, 11);

            Assert.All(ReleasedRows, r => Assert.True(OmNomSlotPreviewPolicy.ShouldRelease(r, wanted)));
            Assert.False(OmNomSlotPreviewPolicy.ShouldRelease(5, wanted));
            Assert.False(OmNomSlotPreviewPolicy.ShouldRelease(10, wanted));
        }

        [Fact]
        public void SelectedRowBuildsFirst()
        {
            Assert.Equal(9, OmNomSlotPreviewPolicy.BuildOrder((7, 10), 9).First());
        }

        [Fact]
        public void BuildOrderCoversTheWindowOnceFromTheCenterOut()
        {
            Assert.Equal([5, 4, 6, 3, 7], OmNomSlotPreviewPolicy.BuildOrder((3, 7), -1));
            Assert.Equal([3, 5, 4, 6, 7], OmNomSlotPreviewPolicy.BuildOrder((3, 7), 3));
            Assert.Equal([5, 4, 6, 3, 7], OmNomSlotPreviewPolicy.BuildOrder((3, 7), 9));
        }
    }
}
