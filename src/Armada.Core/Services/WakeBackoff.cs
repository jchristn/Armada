namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// The backoff rule of standing orders (Persistence, AG-5.6): Quiet doubles the interval up to the order's maximum, Acted
    /// leaves it, Failed backs off like Quiet, Unreported and Skipped leave it, and Attention or Escalated hold the order at its
    /// maximum until the item they raised is answered. Three Failed or Unreported in a row pause the order.
    /// </summary>
    public static class WakeBackoff
    {
        #region Public-Members

        /// <summary>
        /// Failed or Unreported outcomes in a row that pause an order.
        /// </summary>
        public const int PauseAfter = 3;

        /// <summary>
        /// The largest share of an interval added as jitter.
        /// </summary>
        public const double MaxJitter = 0.10;

        #endregion

        #region Public-Methods

        /// <summary>
        /// The interval after an outcome.
        /// </summary>
        /// <param name="outcome">The outcome.</param>
        /// <param name="currentMinutes">The interval the wake was planned with.</param>
        /// <param name="minMinutes">The order's minimum.</param>
        /// <param name="maxMinutes">The order's maximum.</param>
        /// <returns>The next interval, inside the bounds.</returns>
        public static int Next(WakeOutcomeEnum outcome, int currentMinutes, int minMinutes, int maxMinutes)
        {
            int current = Math.Clamp(currentMinutes, minMinutes, maxMinutes);
            switch (outcome)
            {
                case WakeOutcomeEnum.Quiet:
                case WakeOutcomeEnum.Failed:
                    return (int)Math.Min((long)current * 2, maxMinutes);
                case WakeOutcomeEnum.Attention:
                case WakeOutcomeEnum.Escalated:
                    return maxMinutes;
                default:
                    return current;
            }
        }

        /// <summary>
        /// Whether an outcome counts toward the pause.
        /// </summary>
        /// <param name="outcome">The outcome.</param>
        /// <returns>True for Failed and Unreported.</returns>
        public static bool CountsAsFailure(WakeOutcomeEnum outcome)
        {
            return outcome == WakeOutcomeEnum.Failed || outcome == WakeOutcomeEnum.Unreported;
        }

        /// <summary>
        /// Whether an outcome holds the order until its item is answered.
        /// </summary>
        /// <param name="outcome">The outcome.</param>
        /// <returns>True for Attention and Escalated.</returns>
        public static bool Holds(WakeOutcomeEnum outcome)
        {
            return outcome == WakeOutcomeEnum.Attention || outcome == WakeOutcomeEnum.Escalated;
        }

        /// <summary>
        /// The jitter to add to an interval: up to <see cref="MaxJitter"/> of it.
        /// </summary>
        /// <param name="intervalMinutes">The interval.</param>
        /// <param name="sample">A number in [0, 1).</param>
        /// <returns>The jitter.</returns>
        public static TimeSpan Jitter(int intervalMinutes, double sample)
        {
            double share = Math.Clamp(sample, 0, 1) * MaxJitter;
            return TimeSpan.FromSeconds(Math.Floor(intervalMinutes * 60.0 * share));
        }

        #endregion
    }
}
