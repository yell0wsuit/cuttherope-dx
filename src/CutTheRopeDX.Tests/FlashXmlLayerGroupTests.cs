using System.Collections.Generic;
using System.Linq;

using CutTheRopeDX.Framework.Helpers;
using CutTheRopeDX.Framework.Visual;
using CutTheRopeDX.GameMain;

using Xunit;

namespace CutTheRopeDX.Tests
{
    /// <summary>
    /// Guards that a skin builds only the layer groups it lists: parts named <c>group/part</c> from other groups
    /// are never created, so a skin with many optional groups costs only what it shows.
    /// </summary>
    public sealed class FlashXmlLayerGroupTests
    {
        [Theory]
        [InlineData("leg_left", null, true)]
        [InlineData("Skin14Pirate/HatB", null, true)]
        [InlineData("OmNomIdle1", new[] { "Sprout" }, true)]
        [InlineData("Sprout/OmNomIdle1_1", new[] { "Sprout" }, true)]
        [InlineData("Skin14Pirate/HatB", new[] { "Sprout" }, false)]
        [InlineData("Skin14Pirate/HatB", new[] { "Sprout", "Skin14Pirate" }, true)]
        [InlineData("skin14pirate/HatB", new[] { "Skin14Pirate" }, false)]
        public void IsPartIncluded(string name, string[] groups, bool expected)
        {
            Assert.Equal(expected, FlashXmlTargetAnimationBackend.IsPartIncluded(name, groups));
        }

        [Fact]
        public void ExcludedGroupsAreNotBuiltAndCrossTargetsDoNotThrow()
        {
            _ = HeadlessGame.Boot();
            List<Image> parts = [];
            GameObject root = new();

            FlashXmlTargetAnimationBackend.BuildParts(SyntheticDefinition(), root, parts, 0, -1, ["G1"]);

            // Body "B" (quad 0) and "G1/x" (quad 1) are built; "G2/y" (quad 2) is not.
            Assert.Equal([0, 1], parts.Select(p => p.quadToDraw));
            Assert.Equal(2, root.ChildsCount());
            Assert.NotNull(parts[0].GetTimeline(0));
        }

        [Fact]
        public void NoLayerGroupsBuildsEveryPart()
        {
            _ = HeadlessGame.Boot();
            List<Image> parts = [];

            FlashXmlTargetAnimationBackend.BuildParts(SyntheticDefinition(), new GameObject(), parts, 0, -1);

            Assert.Equal([0, 1, 2], parts.Select(p => p.quadToDraw));
        }

        private static FlashXmlAnimationDefinition SyntheticDefinition()
        {
            static FlashXmlPartDefinition Part(string name, int quad, string crossTarget = null)
            {
                List<FlashXmlActionCommand> actions =
                [
                    new FlashXmlActionCommand { Command = "AC_SV", Target = "self", Param1 = "0", Param2 = "1" },
                ];
                if (crossTarget != null)
                {
                    actions.Add(new FlashXmlActionCommand { Command = "AC_SV", Target = crossTarget, Param1 = "0", Param2 = "1" });
                }

                FlashXmlTimelineDefinition timeline = new()
                {
                    Id = 0,
                    ActionKeyFrames = [new FlashXmlActionGroupKeyFrame { TimeOffset = 0f, Actions = actions }],
                };
                return new FlashXmlPartDefinition
                {
                    Name = name,
                    TextureResourceName = Resources.Img.CharAnimationsSmooth,
                    QuadToDraw = quad,
                    Timelines = new Dictionary<int, FlashXmlTimelineDefinition> { [0] = timeline },
                };
            }

            return new FlashXmlAnimationDefinition
            {
                StageWidth = 550,
                StageHeight = 400,
                TextureResourceName = Resources.Img.CharAnimationsSmooth,
                Parts = [Part("B", 0, crossTarget: "G2/y"), Part("G1/x", 1), Part("G2/y", 2)],
                RootTimelineDefinitions = new Dictionary<int, FlashXmlRootTimelineDefinition>(),
            };
        }
    }
}
