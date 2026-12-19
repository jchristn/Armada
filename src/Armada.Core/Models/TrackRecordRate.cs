namespace Armada.Core.Models
{
    using Armada.Core.Services;

    /// <summary>
    /// A measured share, with the counts it comes from and its 95 percent Wilson score interval.
    /// </summary>
    public class TrackRecordRate
    {
        /// <summary>
        /// How many counted.
        /// </summary>
        public long Count { get; set; } = 0;

        /// <summary>
        /// Out of how many.
        /// </summary>
        public long Of { get; set; } = 0;

        /// <summary>
        /// Count over Of, or null when nothing was measured.
        /// </summary>
        public double? Rate { get; set; } = null;

        /// <summary>
        /// Lower end of the interval, or null when nothing was measured.
        /// </summary>
        public double? Lower { get; set; } = null;

        /// <summary>
        /// Upper end of the interval, or null when nothing was measured.
        /// </summary>
        public double? Upper { get; set; } = null;

        /// <summary>
        /// The share of two counts.
        /// </summary>
        /// <param name="count">How many counted.</param>
        /// <param name="of">Out of how many.</param>
        /// <returns>The rate.</returns>
        public static TrackRecordRate From(long count, long of)
        {
            TrackRecordRate rate = new TrackRecordRate { Count = count, Of = of };
            if (of <= 0) return rate;
            rate.Rate = (double)count / of;
            rate.Lower = WilsonScoreInterval.Lower((int)count, (int)of);
            rate.Upper = WilsonScoreInterval.Upper((int)count, (int)of);
            return rate;
        }
    }
}
