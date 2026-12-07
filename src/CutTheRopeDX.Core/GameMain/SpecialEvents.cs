using System;

namespace CutTheRopeDX.GameMain
{
    /// <summary>
    /// Provides helper properties to determine whether seasonal events
    /// should be active based on the current system date.
    /// </summary>
    internal static class SpecialEvents
    {
        /// <summary>
        /// Date the events are judged by, or <see langword="null"/> for today. Every test assembly
        /// pins it process-wide on load, so no test depends on the day it runs; a test that wants
        /// a season pins that date explicitly. Process-wide rather than per-thread so the pin also
        /// reaches code that runs off the test's own thread.
        /// </summary>
        internal static DateTime? PinnedDate;

        /// <summary>Gets the date the events are judged by.</summary>
        private static DateTime Today => PinnedDate ?? DateTime.Now;

        #region Christmas event

        /// <summary>
        /// Gets a value indicating whether the current month is January.
        /// </summary>
        public static bool IsJanuary => Today.Month == 1;

        /// <summary>
        /// Gets a value indicating whether the Christmas event period is active.
        /// Includes December and January.
        /// </summary>
        public static bool IsXmas => Today.Month is 12 or 1;

        #endregion

        #region Halloween event

        /// <summary>
        /// Gets a value indicating whether the Halloween event period is active.
        /// </summary>
        public static bool IsHalloween => Today.Month is 10;

        #endregion
    }
}
