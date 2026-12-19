namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// How much of a budget is used.
    /// </summary>
    public class BudgetStatus
    {
        /// <summary>
        /// Tokens, US dollars, or percent of the login's window, or null when it cannot be measured now. Note says why.
        /// </summary>
        public decimal? Used { get; set; } = null;

        /// <summary>
        /// The limit in force. Each release of a freeze by this budget adds one more allowance until the period ends.
        /// </summary>
        public decimal Limit { get; set; } = 0;

        /// <summary>
        /// Whether Used is an estimate. Cost under a subscription always is one: the subscription bills no tokens, so it is what the same tokens cost at published API prices.
        /// </summary>
        public bool Estimated { get; set; } = false;

        /// <summary>
        /// What to know about the number, in a sentence, or null.
        /// </summary>
        public string? Note { get; set; } = null;

        /// <summary>
        /// Start of the period (UTC), or null for a budget that never starts again.
        /// </summary>
        public DateTime? PeriodStartUtc { get; set; } = null;

        /// <summary>
        /// When it starts again at zero (UTC), or null.
        /// </summary>
        public DateTime? PeriodEndUtc { get; set; } = null;

        /// <summary>
        /// Whether the limit is reached.
        /// </summary>
        public bool Reached { get; set; } = false;

        /// <summary>
        /// The freeze it holds now (frz_), or null.
        /// </summary>
        public string? FreezeId { get; set; } = null;
    }
}
