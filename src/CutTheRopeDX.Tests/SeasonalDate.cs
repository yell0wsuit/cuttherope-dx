using System;
using System.Runtime.CompilerServices;

using CutTheRopeDX.GameMain;

namespace CutTheRopeDX.Tests
{
    /// <summary>
    /// Fixes the date seasonal events are judged by, so seasonal dressing is decided by the test
    /// rather than by the day the suite runs.
    /// </summary>
    /// <remarks>
    /// Linked into every test assembly that reaches the game code. Pinning is process-wide, which
    /// relies on each of those assemblies running its tests serially.
    /// </remarks>
    internal static class SeasonalDate
    {
        /// <summary>A date outside every seasonal event.</summary>
        public static readonly DateTime NoEvent = new(2026, 6, 15);

        /// <summary>A date in the Halloween event.</summary>
        public static readonly DateTime Halloween = new(2026, 10, 15);

        /// <summary>A date in the Christmas event.</summary>
        public static readonly DateTime Christmas = new(2026, 12, 15);

        /// <summary>
        /// Pins every test in the assembly to <see cref="NoEvent"/> before any of them runs. A
        /// test that forgets to pin a date would otherwise pass for most of the year and fail
        /// only in the event months.
        /// </summary>
        [ModuleInitializer]
        internal static void PinOutsideEveryEvent()
        {
            SpecialEvents.PinnedDate = NoEvent;
        }

        /// <summary>Runs <paramref name="body"/> with the events judged on <paramref name="date"/>.</summary>
        /// <param name="date">Date to judge the events on.</param>
        /// <param name="body">Test body.</param>
        public static void With(DateTime date, Action body)
        {
            DateTime? previous = SpecialEvents.PinnedDate;
            SpecialEvents.PinnedDate = date;
            try
            {
                body();
            }
            finally
            {
                SpecialEvents.PinnedDate = previous;
            }
        }
    }
}
