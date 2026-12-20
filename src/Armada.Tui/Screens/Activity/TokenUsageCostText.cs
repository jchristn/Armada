namespace Armada.Tui.Screens.Activity
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Services;
    using Armada.Tui.Text;

    /// <summary>
    /// Text of the Token Usage cost panel (dashboard <c>UsageCostPanel.tsx</c>): with Weathertop pricing on, the
    /// "API-equivalent cost" heading with the Weathertop attribution and last refresh, the basis and partial notes, and
    /// cost by provider and by model; with pricing off, the one-line note that points administrators to Server settings.
    /// Already translated; display with translation off.
    /// </summary>
    public static class TokenUsageCostText
    {
        #region Private-Members

        private const int _NameWidth = 30;
        private const int _TokensWidth = 10;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the panel text.
        /// </summary>
        /// <param name="data">Summary, or null before the first load (empty text).</param>
        /// <param name="modelRows">Model rows as the page shows them (top models plus the "(other)" aggregate).</param>
        /// <param name="loc">Localizer.</param>
        /// <returns>Lines joined with newlines, or empty.</returns>
        /// <exception cref="ArgumentNullException">When <paramref name="loc"/> is null.</exception>
        public static string Build(TokenUsageSummaryResult? data, IReadOnlyList<TokenUsageModelBreakdown> modelRows, LocalizationService loc)
        {
            if (loc == null) throw new ArgumentNullException(nameof(loc));
            if (data == null) return "";
            if (data.Pricing == null || data.Cost == null)
                return loc.T("Cost is not shown. An administrator can turn on Weathertop pricing in Server settings to show the API-equivalent cost of this usage.");

            UsagePricingAttribution pricing = data.Pricing;
            UsageCost cost = data.Cost;
            List<string> lines = new List<string>();
            string head = loc.T(UsageCostFormat.ApiEquivalentLabel) + "   " + loc.T("Prices from") + " Weathertop";
            if (!String.IsNullOrEmpty(pricing.SourceUrl)) head += " (" + pricing.SourceUrl + ")";
            if (pricing.RetrievedUtc.HasValue) head += " " + loc.T("refreshed {{time}}", LocalizationArgs.Of("time", loc.FormatDateTime(pricing.RetrievedUtc.Value)));
            if (pricing.State == "Stale") head += "   [" + loc.T("Stale") + "]";
            lines.Add(head);
            if (!pricing.RetrievedUtc.HasValue)
            {
                lines.Add(loc.T("Waiting for Weathertop rates. Cost appears after the first refresh."));
                return String.Join("\n", lines);
            }

            if (cost.Basis == "Mixed") lines.Add(loc.T("Records whose harness reported a USD cost use that cost; the rest are estimated from published rates."));
            if (cost.Basis == "Reported") lines.Add(loc.T("Every priced record uses the USD cost its harness reported."));
            if (cost.Partial)
            {
                string partial = loc.T("Partial: {{percent}}% of tokens could be priced. The total leaves out the rest rather than guessing.", LocalizationArgs.Of("percent", UsageCostFormat.CoveragePercent(cost)));
                List<string> unpriced = cost.UnpricedModels ?? new List<string>();
                if (unpriced.Count > 0) partial += " " + loc.T("Not priced: {{models}}", LocalizationArgs.Of("models", String.Join(", ", unpriced)));
                lines.Add(partial);
            }

            lines.Add(Row(loc.T("Cost by provider"), loc.T("Tokens"), loc.T("Cost")));
            foreach (UsageProviderCost row in data.CostByProvider ?? new List<UsageProviderCost>())
            {
                string name = row.Provider == "unknown" ? loc.T("Unknown provider") : row.Provider;
                lines.Add(Row(name, TokenUsageFormat.Tokens(row.TotalTokens), Cell(row.Cost, loc)));
            }

            lines.Add(Row(loc.T("Cost by model"), loc.T("Tokens"), loc.T("Cost")));
            foreach (TokenUsageModelBreakdown row in modelRows ?? new List<TokenUsageModelBreakdown>())
            {
                string name = row.Model == TokenUsageSummaryBuilder.OtherModelName ? loc.T("Other models") : row.Model;
                lines.Add(Row(name, TokenUsageFormat.Tokens(row.TotalTokens), Cell(row.Cost, loc)));
            }

            return String.Join("\n", lines);
        }

        /// <summary>
        /// The window total for the totals bar: the amount, or "-" when nothing was priced.
        /// </summary>
        /// <param name="cost">Window cost.</param>
        /// <param name="loc">Localizer.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">When <paramref name="loc"/> is null.</exception>
        public static string Total(UsageCost cost, LocalizationService loc)
        {
            if (loc == null) throw new ArgumentNullException(nameof(loc));
            return UsageCostFormat.Cost(cost, loc.Culture) ?? "-";
        }

        #endregion

        #region Private-Methods

        private static string Cell(UsageCost? cost, LocalizationService loc)
        {
            string? text = UsageCostFormat.Cost(cost, loc.Culture);
            if (text == null) return loc.T("Not priced");
            return cost != null && cost.Partial ? text + " [" + loc.T("Partial") + "]" : text;
        }

        private static string Row(string name, string tokens, string cost)
        {
            return TextCells.PadRight(TextCells.Truncate(name, _NameWidth), _NameWidth) + " " + TextCells.PadLeft(tokens, _TokensWidth) + "  " + cost;
        }

        #endregion
    }
}
