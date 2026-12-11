using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;

using CutTheRopeDX.Framework.Core;
using CutTheRopeDX.Framework.Helpers;
using CutTheRopeDX.Framework.Visual;
using CutTheRopeDX.GameMain;

using Xunit;

namespace CutTheRopeDX.Tests
{
    /// <summary>
    /// Covers the Om Nom picker's preview window in the real menu: slots open as spinner shells, rows get a live
    /// preview as they near the visible ones, and keep it once built. Logic only; how the spinner
    /// and previews look is checked by eye.
    /// </summary>
    public sealed class OmNomPickerPreviewWindowTests
    {
        private const string SelectedKey = "PREFS_SELECTED_OMNOM";

        [Fact]
        public void TopOfTheGridGetsPreviewsAndTheBottomKeepsSpinners()
        {
            WithOmNomPicker(selected: 0, (window, slots) =>
            {
                Tick(60);

                Assert.True(HasPreview(slots[0]));
                Assert.True(HasSpinner(slots[^1]));
                Assert.False(HasPreview(slots[^1]));
            });
        }

        [Fact]
        public void ScrollingToTheBottomBuildsThereAndKeepsTheTop()
        {
            // The top skins are the heaviest to build, so a built preview stays rather than stalling the next
            // scroll back over it.
            WithOmNomPicker(selected: 0, (window, slots) =>
            {
                Tick(60);
                window.SetScroll(new Vector(0f, window.GetMaxScroll().Y));
                Tick(60);

                Assert.True(HasPreview(slots[^1]));
                Assert.True(HasPreview(slots[0]));
                Assert.False(HasSpinner(slots[0]));
            });
        }

        [Fact]
        public void EveryPreviewIsNearTheWindow()
        {
            WithOmNomPicker(selected: 0, (window, slots) =>
            {
                Tick(120);

                int built = slots.Count(HasPreview);
                Assert.InRange(built, 1, slots.Count - 1);
                Assert.All(slots, s => Assert.True(HasPreview(s) ^ HasSpinner(s)));
            });
        }

        [Fact]
        public void OpeningFillsTheTopRowFirst()
        {
            // The saved pick sits at the bottom, off screen, so nothing jumps the queue.
            WithOmNomPicker(selected: OmNomSkinRegistry.TotalSkinCount - 1, (window, slots) =>
            {
                Tick(1);

                Assert.True(HasPreview(slots[0]));
                Assert.Equal(1, slots.Count(HasPreview));
            });
        }

        [Fact]
        public void SelectingAShellBuildsItAtOnce()
        {
            WithOmNomPicker(selected: 0, (window, slots) =>
            {
                Tick(60);
                int last = slots.Count - 1;
                Assert.False(HasPreview(slots[last]));

                // The menu saves the choice before it tells the view, as MenuController does.
                Preferences.SetIntForKey(last, SelectedKey, false);
                CandySelectionView.SelectOmNomSlot(last);

                Assert.True(HasPreview(slots[last]));
                Assert.False(HasSpinner(slots[last]));
                Preferences.SetIntForKey(0, SelectedKey, false);
                CandySelectionView.SelectOmNomSlot(0);
            });
        }

        [Fact]
        public void ASavedDailySelectionIsBuiltWhenScrolledTo()
        {
            int last = OmNomSkinRegistry.TotalSkinCount - 1;
            WithOmNomPicker(selected: last, (window, slots) =>
            {
                window.SetScroll(new Vector(0f, window.GetMaxScroll().Y));
                Tick(60);

                Assert.True(HasPreview(slots[last]));
                Assert.True(HasPreview(slots[last], down: true));
            });
        }

        private static void Tick(int frames)
        {
            // Previews wait for the background XML preparse, which real frames give time to finish and
            // instant headless ticks do not.
            FieldInfo preparse = typeof(CandySelectionView).GetField(
                "omNomXmlPreparseTask", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(preparse);
            (preparse.GetValue(null) as Task)?.Wait();

            for (int i = 0; i < frames; i++)
            {
                CandySelectionView.Update(1f / 60f);
            }
        }

        private static BaseElement Face(BaseElement slot, bool down)
        {
            return slot.GetChild(down ? 1 : 0);
        }

        private static bool HasPreview(BaseElement slot)
        {
            return HasPreview(slot, down: false);
        }

        private static bool HasPreview(BaseElement slot, bool down)
        {
            return Face(slot, down).GetChilds().Values.Any(c => c is GameObject);
        }

        private static bool HasSpinner(BaseElement slot)
        {
            return Face(slot, down: false).GetChilds().Values.Any(c => c is Image and not GameObject);
        }

        private static void WithOmNomPicker(int selected, Action<ScrollableContainer, List<BaseElement>> body)
        {
            _ = HeadlessGame.Boot();
            int previous = Preferences.GetIntForKey(SelectedKey);
            Preferences.SetIntForKey(selected, SelectedKey, false);

            LayoutSurfaces.WithSurface(2560, 1440, () =>
            {
                MenuController controller = new(Application.SharedRootController());
                try
                {
                    controller.ShowView(MenuController.VIEW_CANDY_SELECT);
                    CandySelectionView.SwitchToOmNomMode();
                    ScrollableContainer window = FindScroller(controller.GetView(MenuController.VIEW_CANDY_SELECT));
                    Assert.NotNull(window);
                    window.SetScroll(new Vector(0f, 0f));

                    BaseElement grid = window.GetChild(0);
                    List<BaseElement> slots = [];
                    for (int r = 0; r < grid.ChildsCount(); r++)
                    {
                        BaseElement row = grid.GetChild(r);
                        for (int c = 0; c < row.ChildsCount(); c++)
                        {
                            slots.Add(row.GetChild(c));
                        }
                    }

                    Assert.Equal(OmNomSkinRegistry.TotalSkinCount, slots.Count);
                    body(window, slots);
                }
                finally
                {
                    CandySelectionView.SwitchToCandyMode();
                    controller.Dispose();
                    Preferences.SetIntForKey(previous, SelectedKey, false);
                }
            });
        }

        private static ScrollableContainer FindScroller(BaseElement element)
        {
            if (element is ScrollableContainer scroller)
            {
                return scroller;
            }

            foreach (BaseElement child in element.GetChilds().Values)
            {
                ScrollableContainer found = child == null ? null : FindScroller(child);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }
    }
}
