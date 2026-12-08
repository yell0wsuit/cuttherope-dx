using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

using CutTheRopeDX.GameMain;

using Xunit;

namespace CutTheRopeDX.Tests
{
    /// <summary>
    /// Guards the Daily Om Nom voice: every Daily skin shares Daily's own recordings, the greeting is one of its
    /// four hellos, it stays silent when excited, and the sleep sounds Daily never recorded stay classic.
    /// </summary>
    public sealed class DailyOmNomSoundTests
    {
        private static readonly string[] DailyHellos =
            ["Daily_greeting01", "Daily_greeting02", "Daily_greeting03", "Daily_greeting04"];

        private static OmNomSkinDefinition Skin(string id)
        {
            return OmNomSkinRegistry.XmlSkins.Single(s => s.Id == id);
        }

        [Theory]
        [InlineData("OM_NOM_DAILY")]
        [InlineData("OM_NOM_DAILY_PIRATE")]
        [InlineData("OM_NOM_DAILY_CAMP")]
        public void DailySkinsShareDailysRecordings(string id)
        {
            OmNomSkinDefinition skin = Skin(id);

            Assert.Equal("Daily_chewing", OmNomSoundResolver.ResolveSoundResource(skin, Resources.Snd.MonsterChewing));
            Assert.Equal("Daily_mouthClose", OmNomSoundResolver.ResolveSoundResource(skin, Resources.Snd.MonsterClose));
            Assert.Equal("Daily_mouthOpen", OmNomSoundResolver.ResolveSoundResource(skin, Resources.Snd.MonsterOpen));
            Assert.Equal("Daily_sad", OmNomSoundResolver.ResolveSoundResource(skin, Resources.Snd.MonsterSad));
        }

        [Fact]
        public void DailyGreetingIsOneOfItsFourHellos()
        {
            OmNomSkinDefinition skin = Skin("OM_NOM_DAILY_PIRATE");

            Assert.Equal(DailyHellos, OmNomSoundResolver.ResolveSoundResources(skin, Resources.Snd.MonsterGreeting));

            HashSet<string> heard = [];
            for (int i = 0; i < 400; i++)
            {
                _ = heard.Add(OmNomSoundResolver.ResolveSoundResource(skin, Resources.Snd.MonsterGreeting));
            }

            Assert.Equal(DailyHellos, heard.Order());
        }

        [Fact]
        public void DailyIsSilentWhenExcited()
        {
            Assert.Empty(OmNomSoundResolver.ResolveSoundResources(Skin("OM_NOM_DAILY"), Resources.Snd.MonsterExcited));
        }

        [Fact]
        public void DailyKeepsTheClassicSleepSounds()
        {
            OmNomSkinDefinition skin = Skin("OM_NOM_DAILY");

            Assert.Equal(Resources.Snd.MonsterSleep1, OmNomSoundResolver.ResolveSoundResource(skin, Resources.Snd.MonsterSleep1));
        }

        [Fact]
        public void TimeTravelSkinsKeepTheirOwnRecordings()
        {
            OmNomSkinDefinition prehistoric = Skin("OM_NOM_PREHISTORIC");

            Assert.Equal(Resources.Snd.TTPrehistoricChewing, OmNomSoundResolver.ResolveSoundResource(prehistoric, Resources.Snd.MonsterChewing));
            Assert.Equal([Resources.Snd.TTPrehistoricGreeting], OmNomSoundResolver.ResolveSoundResources(prehistoric, Resources.Snd.MonsterGreeting));
            Assert.Empty(OmNomSoundResolver.ResolveSoundResources(Skin("OM_NOM_PIRATE"), Resources.Snd.MonsterGreeting));
        }

        [Fact]
        public void ADailyTargetWarmsEveryHello()
        {
            int slot = OmNomSkinRegistry.XmlSkins.ToList().FindIndex(s => s.Id == "OM_NOM_DAILY_PIRATE") + 1;
            string[] resources = LevelResourceScanner.GetRequiredResources(
                XElement.Parse($"<map><gameDesign><target targetType=\"{slot + 1}\" /></gameDesign></map>"), 0);

            Assert.All(DailyHellos, hello => Assert.Contains(hello, resources));
            Assert.Contains("Daily_chewing", resources);
            Assert.DoesNotContain(Resources.Snd.MonsterChewing, resources);
        }
    }
}
