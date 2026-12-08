using System.Collections.Generic;
using System.Globalization;

using CutTheRopeDX.Framework.Helpers;

namespace CutTheRopeDX.GameMain
{
    /// <summary>
    /// Resolves classic Om Nom sound resources to skin-specific variants when a skin declares them.
    /// </summary>
    internal static class OmNomSoundResolver
    {
        /// <summary>
        /// Maps classic Om Nom sound resource names to themed resource identifier suffixes.
        /// </summary>
        private static readonly Dictionary<string, string> ThemedIdentifierSuffixesByClassicSound = new()
        {
            [Resources.Snd.MonsterChewing] = "Chewing",
            [Resources.Snd.MonsterClose] = "MouthClose",
            [Resources.Snd.MonsterOpen] = "MouthOpen",
            [Resources.Snd.MonsterSad] = "Sad",
            [Resources.Snd.MonsterExcited] = "Excited",
            [Resources.Snd.MonsterGreeting] = "Greeting",
            [Resources.Snd.MonsterSleep1] = "Sleep01",
            [Resources.Snd.MonsterSleep2] = "Sleep02",
            [Resources.Snd.MonsterSleep3] = "Sleep03",
        };

        /// <summary>
        /// Resolves a classic Om Nom sound to a themed replacement when the selected skin supports it, picking
        /// one at random when the skin recorded several takes.
        /// </summary>
        /// <param name="skinDefinition">Skin definition to resolve against, or <see langword="null" /> for the classic skin.</param>
        /// <param name="classicSoundResourceName">Classic sound resource name.</param>
        /// <returns>The themed sound resource, the original classic resource, or <see langword="null" /> when an opt-in-only sound is unavailable.</returns>
        public static string ResolveSoundResource(OmNomSkinDefinition skinDefinition, string classicSoundResourceName)
        {
            IReadOnlyList<string> candidates = ResolveSoundResources(skinDefinition, classicSoundResourceName);
            return candidates.Count switch
            {
                0 => null,
                1 => candidates[0],
                _ => candidates[MathHelper.RND_RANGE(0, candidates.Count - 1)],
            };
        }

        /// <summary>
        /// Every sound a skin may play for a classic Om Nom sound: its themed takes, or the classic sound.
        /// </summary>
        /// <param name="skinDefinition">Skin definition to resolve against, or <see langword="null" /> for the classic skin.</param>
        /// <param name="classicSoundResourceName">Classic sound resource name.</param>
        /// <returns>The resources playback picks from; empty when an opt-in-only sound is unavailable.</returns>
        public static IReadOnlyList<string> ResolveSoundResources(OmNomSkinDefinition skinDefinition, string classicSoundResourceName)
        {
            if (string.IsNullOrWhiteSpace(classicSoundResourceName))
            {
                return [classicSoundResourceName];
            }

            bool isOptInOnlySound = classicSoundResourceName is Resources.Snd.MonsterExcited or Resources.Snd.MonsterGreeting;
            if (skinDefinition == null || !skinDefinition.HasUniqueSound(classicSoundResourceName))
            {
                return isOptInOnlySound ? [] : [classicSoundResourceName];
            }

            List<string> themed = ResolveThemedSoundResourceNames(
                skinDefinition.SoundSet ?? ("TT" + skinDefinition.Name), classicSoundResourceName);
            return themed.Count > 0 ? themed : [classicSoundResourceName];
        }

        /// <summary>
        /// Resolves a classic Om Nom sound using the currently selected skin.
        /// </summary>
        /// <param name="classicSoundResourceName">Classic sound resource name.</param>
        /// <returns>The selected skin's themed sound resource, the original classic resource, or <see langword="null" /> for unavailable opt-in-only sounds.</returns>
        public static string ResolveSelectedSkinSoundResource(string classicSoundResourceName)
        {
            return ResolveSoundResource(GetSelectedXmlSkinDefinition(), classicSoundResourceName);
        }

        /// <summary>
        /// Gets the XML-backed selected skin definition, excluding the classic skin.
        /// </summary>
        /// <returns>The selected XML skin definition, or <see langword="null" /> when the classic skin is selected.</returns>
        private static OmNomSkinDefinition GetSelectedXmlSkinDefinition()
        {
            int skinIndex = OmNomSkinRegistry.GetSelectedSkinIndex();
            return OmNomSkinRegistry.IsClassicSkin(skinIndex)
                ? null
                : OmNomSkinRegistry.GetXmlSkinDefinition(skinIndex);
        }

        /// <summary>
        /// Resolves a skin's takes of a classic sound: <c>&lt;set&gt;&lt;suffix&gt;</c>, then
        /// <c>&lt;set&gt;&lt;suffix&gt;02</c>, <c>03</c> and so on while they exist.
        /// </summary>
        /// <param name="soundSet">Identifier prefix of the skin's recordings.</param>
        /// <param name="classicSoundResourceName">Classic sound resource name.</param>
        /// <returns>The themed sound resource names; empty when the skin recorded none.</returns>
        private static List<string> ResolveThemedSoundResourceNames(string soundSet, string classicSoundResourceName)
        {
            List<string> takes = [];
            if (string.IsNullOrWhiteSpace(soundSet)
                || !ThemedIdentifierSuffixesByClassicSound.TryGetValue(classicSoundResourceName, out string suffix))
            {
                return takes;
            }

            string identifier = soundSet + suffix;
            if (!Resources.TryResolveSoundIdentifier(identifier, out string first))
            {
                return takes;
            }

            takes.Add(first);
            for (int take = 2; Resources.TryResolveSoundIdentifier(
                identifier + take.ToString("D2", CultureInfo.InvariantCulture), out string next); take++)
            {
                takes.Add(next);
            }

            return takes;
        }
    }
}
