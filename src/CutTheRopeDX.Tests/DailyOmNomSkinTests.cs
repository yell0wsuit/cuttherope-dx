using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;

using CutTheRopeDX.Framework.Core;
using CutTheRopeDX.Framework.Helpers;
using CutTheRopeDX.Framework.Visual;
using CutTheRopeDX.GameMain;

using Xunit;

namespace CutTheRopeDX.Tests
{
    /// <summary>
    /// Guards the Daily Om Nom skins: appended after the existing skins, each building only its own layer
    /// groups, and able to fall asleep with the sleep timelines converted from Daily's frames.
    /// Logic only; how they look on screen is checked by eye.
    /// </summary>
    public sealed class DailyOmNomSkinTests
    {
        private static readonly string[] ExistingIdsInOrder =
        [
            "OM_NOM_ORIGINAL_FLASH", "OM_NOM_HALLOWEEN", "OM_NOM_XMAS", "OM_NOM_SUPERPOWERS", "OM_NOM_VIKING",
            "OM_NOM_PAINTER", "OM_NOM_PIRATE", "OM_NOM_PHARAON", "OM_NOM_CAESAR", "OM_NOM_PREHISTORIC",
            "OM_NOM_DISCO", "OM_NOM_SHERIF", "OM_NOM_EMPEROR", "OM_NOM_INVENTOR", "OM_NOM_CYBORG",
        ];

        private static OmNomSkinDefinition Skin(string id)
        {
            return OmNomSkinRegistry.XmlSkins.Single(s => s.Id == id);
        }

        private static FlashXmlTargetAnimationBackend Backend(string id)
        {
            _ = HeadlessGame.Boot();
            return new FlashXmlTargetAnimationBackend(Skin(id));
        }

        [Fact]
        public void FortyFourSkinsWithDailyAppended()
        {
            Assert.Equal(44, OmNomSkinRegistry.TotalSkinCount);
            Assert.Equal(ExistingIdsInOrder, OmNomSkinRegistry.XmlSkins.Take(15).Select(s => s.Id));
            Assert.Equal("OM_NOM_DAILY", OmNomSkinRegistry.XmlSkins[15].Id);
            Assert.All(OmNomSkinRegistry.XmlSkins.Skip(15), s => Assert.StartsWith("OM_NOM_DAILY", s.Id, StringComparison.Ordinal));
        }

        [Fact]
        public void SavedSelectionBeyondRangeFallsBackToClassic()
        {
            int previous = Preferences.GetIntForKey("PREFS_SELECTED_OMNOM");
            try
            {
                Preferences.SetIntForKey(44, "PREFS_SELECTED_OMNOM", false);
                Assert.Equal(0, OmNomSkinRegistry.GetSelectedSkinIndex());
                Preferences.SetIntForKey(43, "PREFS_SELECTED_OMNOM", false);
                Assert.Equal(43, OmNomSkinRegistry.GetSelectedSkinIndex());
            }
            finally
            {
                Preferences.SetIntForKey(previous, "PREFS_SELECTED_OMNOM", false);
            }
        }

        [Fact]
        public void DailyPirateBuildsOnlyBodyAndItsHat()
        {
            OmNomSkinDefinition pirate = Skin("OM_NOM_DAILY_PIRATE");
            string[] names = [.. FlashXmlImporter.ParseFile(pirate.AnimationXmlPath).Parts.Select(p => p.Name)];
            int body = names.Count(n => !n.Contains('/', StringComparison.Ordinal));
            int hat = names.Count(n => n.StartsWith("Skin14Pirate/", StringComparison.Ordinal));
            Assert.True(hat > 0);
            Assert.True(names.Length > body + hat, "the XML holds other groups the Pirate must not build");

            Assert.Equal(body + hat, Backend("OM_NOM_DAILY_PIRATE").TargetObject.ChildsCount());
        }

        [Fact]
        public void DailyPirateGetsNoBubbleOverlay()
        {
            FieldInfo bubbles = typeof(FlashXmlTargetAnimationBackend).GetField(
                "_bubbleOverlayDefinition", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(bubbles);
            Assert.Null(bubbles.GetValue(Backend("OM_NOM_DAILY_PIRATE")));
        }

        [Fact]
        public void DailyOmNomStartsAsleepInANightLevel()
        {
            // Before he has done anything else, sleep skips the transition, as for every skin.
            FlashXmlTargetAnimationBackend backend = Backend("OM_NOM_DAILY");
            backend.Initialize(null);
            backend.PlaySleeping(trimIdleToSleepTransition: false);

            Assert.True(backend.IsPlaying(TargetAnimationState.Sleeping));
        }

        [Fact]
        public void DailyOmNomFallsAsleepAfterEating()
        {
            FlashXmlTargetAnimationBackend backend = Backend("OM_NOM_DAILY");
            backend.Initialize(null);
            backend.Play(TargetAnimationState.Chewing);
            backend.PlaySleeping(trimIdleToSleepTransition: false);

            // The eyes-shut transition (0.4 s) plays first, then hands over to the sleeping loop.
            Assert.Equal(11, backend.TargetObject.CurrentTimelineIndex);
            int frames = 0;
            for (; frames < 60 && !backend.IsPlaying(TargetAnimationState.Sleeping); frames++)
            {
                backend.TargetObject.Update(1f / 60f);
            }

            Assert.True(backend.IsPlaying(TargetAnimationState.Sleeping));
            Assert.InRange(frames, 20, 30);
        }

        [Theory]
        [InlineData("OM_NOM_DAILY_PIRATE")]
        [InlineData("OM_NOM_DAILY_CINEMA_GLASSES")]
        public void ChewingMovesNothingBetweenFrames(string id)
        {
            // Daily's Chew is stepped: hats and glasses take a new pose only when the body takes a new frame.
            FlashXmlTargetAnimationBackend backend = Backend(id);
            backend.Initialize(null);
            backend.Play(TargetAnimationState.Chewing);

            string previousFrame = null;
            string previousPose = null;
            for (int tick = 0; tick < 60; tick++)
            {
                (string frame, string pose) = Snapshot(backend.TargetObject);
                if (frame == previousFrame)
                {
                    Assert.True(pose == previousPose, $"{id} tick {tick}: moved without a frame change\n{previousPose}\n{pose}");
                }

                previousFrame = frame;
                previousPose = pose;
                backend.TargetObject.Update(1f / 60f);
            }
        }

        private static (string Frame, string Pose) Snapshot(GameObject root)
        {
            StringBuilder frame = new();
            StringBuilder pose = new();
            for (int i = 0; i < root.ChildsCount(); i++)
            {
                if (root.GetChild(i) is Image image && image.visible)
                {
                    _ = frame.Append(CultureInfo.InvariantCulture, $"{image.quadToDraw} ");
                    _ = pose.Append(CultureInfo.InvariantCulture,
                        $"[{image.quadToDraw} {image.x:F2},{image.y:F2} {image.scaleX:F3},{image.scaleY:F3} {image.rotation:F2}] ");
                }
            }

            return (frame.ToString(), pose.ToString());
        }

        [Fact]
        public void EveryDailyMappedTimelineExistsInTheXml()
        {
            foreach (OmNomSkinDefinition skin in OmNomSkinRegistry.XmlSkins.Where(s => s.Id.StartsWith("OM_NOM_DAILY", StringComparison.Ordinal)))
            {
                FlashXmlAnimationDefinition xml = FlashXmlImporter.ParseFile(skin.AnimationXmlPath);
                Assert.All(skin.TimelineMappings.Values, id => Assert.True(xml.RootTimelineDefinitions.ContainsKey(id), $"{skin.Id} {id}"));
                Assert.All(skin.Followups, f => Assert.True(xml.RootTimelineDefinitions.ContainsKey(f.Value), $"{skin.Id} {f.Key}->{f.Value}"));
                Assert.Equal(["char_animations_daily"], skin.Atlases);
            }
        }
    }
}
