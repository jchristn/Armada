namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// Ranges of the stage time settings (R17-4.1), shared by every level that carries them.
    /// </summary>
    public static class StageTimeLimits
    {
        #region Public-Members

        /// <summary>Smallest first-response timeout, in milliseconds.</summary>
        public const int MinFirstResponseTimeoutMs = 1000;

        /// <summary>Largest first-response timeout, in milliseconds (30 minutes).</summary>
        public const int MaxFirstResponseTimeoutMs = 1800000;

        /// <summary>Smallest stage budget, in minutes.</summary>
        public const int MinStageBudgetMinutes = 1;

        /// <summary>Largest stage budget, in minutes (24 hours).</summary>
        public const int MaxStageBudgetMinutes = 1440;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Check a first-response timeout.
        /// </summary>
        /// <param name="value">Value in milliseconds, or null for unset.</param>
        /// <param name="name">Property name for the exception.</param>
        /// <returns>The value.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside [1000, 1800000].</exception>
        public static int? CheckFirstResponseTimeoutMs(int? value, string name)
        {
            if (value.HasValue && (value.Value < MinFirstResponseTimeoutMs || value.Value > MaxFirstResponseTimeoutMs))
                throw new ArgumentOutOfRangeException(name, "Must be in range [" + MinFirstResponseTimeoutMs + ", " + MaxFirstResponseTimeoutMs + "] milliseconds.");
            return value;
        }

        /// <summary>
        /// Check a stage budget.
        /// </summary>
        /// <param name="value">Value in minutes, or null for unset.</param>
        /// <param name="name">Property name for the exception.</param>
        /// <returns>The value.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the value is outside [1, 1440].</exception>
        public static int? CheckStageBudgetMinutes(int? value, string name)
        {
            if (value.HasValue && (value.Value < MinStageBudgetMinutes || value.Value > MaxStageBudgetMinutes))
                throw new ArgumentOutOfRangeException(name, "Must be in range [" + MinStageBudgetMinutes + ", " + MaxStageBudgetMinutes + "] minutes.");
            return value;
        }

        #endregion
    }
}
