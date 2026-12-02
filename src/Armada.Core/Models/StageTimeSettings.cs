namespace Armada.Core.Models
{
    using System;
    using System.Globalization;
    using Armada.Core.Enums;

    /// <summary>
    /// The effective time settings of one stage run and the level each came from (R17-4.2).
    /// </summary>
    public sealed class StageTimeSettings
    {
        #region Public-Members

        /// <summary>First-response timeout in milliseconds, or null for none.</summary>
        public int? FirstResponseTimeoutMs { get; set; } = null;

        /// <summary>Where the first-response timeout came from.</summary>
        public StageTimeSourceEnum FirstResponseTimeoutSource { get; set; } = StageTimeSourceEnum.None;

        /// <summary>Stage budget in minutes, or null for none.</summary>
        public int? StageBudgetMinutes { get; set; } = null;

        /// <summary>Where the stage budget came from.</summary>
        public StageTimeSourceEnum StageBudgetSource { get; set; } = StageTimeSourceEnum.None;

        /// <summary>The overrun action.</summary>
        public StageOverrunActionEnum OverrunAction { get; set; } = StageOverrunActionEnum.RerouteThenEscalate;

        /// <summary>Where the overrun action came from.</summary>
        public StageTimeSourceEnum OverrunActionSource { get; set; } = StageTimeSourceEnum.Server;

        /// <summary>Whether nothing is set anywhere, so the stage behaves as in 1.6.0.</summary>
        public bool IsUnset => !FirstResponseTimeoutMs.HasValue && !StageBudgetMinutes.HasValue;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Describe the settings with their sources, for events and logs, for example
        /// "first response 300000 ms (Captain), budget 20 min (Stage), on overrun RerouteThenEscalate (Server)".
        /// </summary>
        /// <returns>The description.</returns>
        public override string ToString()
        {
            string first = FirstResponseTimeoutMs.HasValue
                ? "first response " + FirstResponseTimeoutMs.Value.ToString(CultureInfo.InvariantCulture) + " ms (" + FirstResponseTimeoutSource + ")"
                : "no first-response timeout";
            string budget = StageBudgetMinutes.HasValue
                ? "budget " + StageBudgetMinutes.Value.ToString(CultureInfo.InvariantCulture) + " min (" + StageBudgetSource + ")"
                : "no stage budget";
            return first + ", " + budget + ", on overrun " + OverrunAction + " (" + OverrunActionSource + ")";
        }

        #endregion
    }
}
