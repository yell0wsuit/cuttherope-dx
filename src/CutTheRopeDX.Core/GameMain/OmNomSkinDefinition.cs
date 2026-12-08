using System;
using System.Collections.Generic;

namespace CutTheRopeDX.GameMain
{
    /// <summary>
    /// Immutable definition of a single Om Nom skin loaded from the skins manifest.
    /// </summary>
    internal sealed class OmNomSkinDefinition(
        string id,
        string name,
        string animationXmlPath,
        IReadOnlyDictionary<TargetAnimationState, int> timelineMappings,
        IReadOnlyDictionary<int, int> followups,
        int[] idleVariants,
        int idleToSleepTrimFrames,
        int[] slowTimelineIds,
        bool startWithGreeting,
        string[] uniqueSounds,
        IReadOnlyList<string> atlases,
        IReadOnlyList<string> layers,
        string soundSet = null)
    {
        /// <summary>Atlas used when a skin declares none.</summary>
        public const string DefaultAtlas = "char_animations_smooth";

        /// <summary>Identifier for the skin.</summary>
        public string Id { get; } = id;

        /// <summary>Skin name/prefix.</summary>
        public string Name { get; } = name;

        /// <summary>Absolute path to the animation XML file.</summary>
        public string AnimationXmlPath { get; } = animationXmlPath;

        /// <summary>Maps animation states to timeline IDs in the XML.</summary>
        public IReadOnlyDictionary<TargetAnimationState, int> TimelineMappings { get; } = timelineMappings;

        /// <summary>Maps finished timeline ID to the next timeline ID to play.</summary>
        public IReadOnlyDictionary<int, int> Followups { get; } = followups;

        /// <summary>Timeline IDs to randomly pick from for idle variations.</summary>
        public int[] IdleVariants { get; } = idleVariants;

        /// <summary>Whether to play the greeting animation immediately on initialization.</summary>
        public bool StartWithGreeting { get; } = startWithGreeting;

        /// <summary>Frames to skip from the start of the idle-to-sleep transition.</summary>
        public int IdleToSleepTrimFrames { get; } = idleToSleepTrimFrames;

        /// <summary>Timeline IDs that should run at the slowed iOS Flash playback rate.</summary>
        public int[] SlowTimelineIds { get; } = slowTimelineIds;

        /// <summary>Classic Om Nom sounds that this skin overrides or explicitly uses.</summary>
        public string[] UniqueSounds { get; } = uniqueSounds;

        /// <summary>Atlases the skin's animation draws from; never empty.</summary>
        public IReadOnlyList<string> Atlases { get; } = atlases is { Count: > 0 } ? atlases : [DefaultAtlas];

        /// <summary>
        /// Layer groups to build: images named <c>group/part</c> are built only when their group is listed.
        /// <see langword="null"/> builds every image.
        /// </summary>
        public IReadOnlyList<string> Layers { get; } = layers;

        /// <summary>
        /// Prefix of the sound identifiers for the skin's own recordings, shared by skins that share a voice.
        /// <see langword="null"/> uses <c>TT</c> plus the skin name.
        /// </summary>
        public string SoundSet { get; } = string.IsNullOrWhiteSpace(soundSet) ? null : soundSet.Trim();

        /// <summary>Gets the timeline ID for a given state, or -1 if unmapped.</summary>
        /// <param name="state">Animation state to resolve.</param>
        /// <returns>The timeline ID mapped to <paramref name="state"/>, or -1 when unmapped.</returns>
        public int GetTimelineId(TargetAnimationState state)
        {
            return TimelineMappings.TryGetValue(state, out int id) ? id : -1;
        }

        /// <summary>Whether this skin declares a unique behavior for the given Om Nom sound.</summary>
        /// <param name="soundResourceName">Sound resource name to check.</param>
        /// <returns><see langword="true"/> when the sound is explicitly listed as unique; otherwise <see langword="false"/>.</returns>
        public bool HasUniqueSound(string soundResourceName)
        {
            return Array.IndexOf(UniqueSounds, soundResourceName) >= 0;
        }

    }
}
