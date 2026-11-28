namespace Armada.Tui.Screens.Activity
{
    using System;
    using System.Globalization;
    using Armada.Core.Models;
    using Armada.Core.Settings;

    /// <summary>
    /// Cost display helpers for Weathertop pricing (the dashboard's <c>lib/usageCost.ts</c>). The server prices each
    /// record locally from Weathertop rate cards; these helpers only format what it returns. Unpriced usage is never
    /// shown as zero.
    /// </summary>
    public static class UsageCostFormat
    {
        #region Public-Members

        /// <summary>
        /// One honest label for the estimate everywhere: subscription logins do not pay per token.
        /// </summary>
        public const string ApiEquivalentLabel = "API-equivalent cost";

        /// <summary>
        /// Tooltip text that explains the label.
        /// </summary>
        public const string ApiEquivalentTooltip = "What this usage would cost at the provider's published API rates (from Weathertop). Captains on a subscription login such as Claude Max or ChatGPT Plus do not pay per token, so this is a comparison, not a bill. Where a harness reported its own USD cost, that cost is used instead.";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Format a USD amount. Small amounts keep enough digits to be non-zero; larger ones use two decimals.
        /// </summary>
        /// <param name="amount">Amount, or null when unknown.</param>
        /// <param name="culture">Culture for the digit grouping and decimal separator.</param>
        /// <returns>Text such as "$0.0123", or null when the amount is unknown.</returns>
        public static string? Usd(decimal? amount, CultureInfo culture)
        {
            if (!amount.HasValue) return null;
            decimal abs = Math.Abs(amount.Value);
            int digits = abs == 0 ? 2 : abs < 0.01m ? 4 : abs < 1m ? 3 : 2;
            string number = abs.ToString("N" + digits.ToString(CultureInfo.InvariantCulture), culture ?? CultureInfo.InvariantCulture);
            return (amount.Value < 0 ? "-" : "") + "$" + number;
        }

        /// <summary>
        /// The displayed amount of a cost, formatted, or null when nothing was priced.
        /// </summary>
        /// <param name="cost">Cost, or null.</param>
        /// <param name="culture">Culture.</param>
        /// <returns>Text, or null.</returns>
        public static string? Cost(UsageCost? cost, CultureInfo culture)
        {
            return cost != null ? Usd(cost.Amount, culture) : null;
        }

        /// <summary>
        /// Coverage as a whole percent (0 to 100).
        /// </summary>
        /// <param name="cost">Cost, or null.</param>
        /// <returns>Percent.</returns>
        public static int CoveragePercent(UsageCost? cost)
        {
            if (cost == null) return 0;
            return Math.Max(0, Math.Min(100, (int)Math.Round(cost.Coverage * 100, MidpointRounding.AwayFromZero)));
        }

        /// <summary>
        /// True when a base URL is acceptable to the server (<see cref="WeathertopSettings.NormalizeBaseUrl"/>): blank
        /// (the default), or absolute http or https with a host and no query or fragment.
        /// </summary>
        /// <param name="value">Text.</param>
        /// <returns>True when valid.</returns>
        public static bool IsValidBaseUrl(string? value)
        {
            try
            {
                WeathertopSettings.NormalizeBaseUrl(value);
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        #endregion
    }
}
