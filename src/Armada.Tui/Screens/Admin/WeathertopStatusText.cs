namespace Armada.Tui.Screens.Admin
{
    using System;
    using System.Collections.Generic;
    using Armada.Client.Localization;
    using Armada.Core.Models;
    using Armada.Tui.Services;

    /// <summary>
    /// Status readout of the Server settings Usage Cost (Weathertop) section (dashboard <c>WeathertopSettings.tsx</c>):
    /// the state in words, then the last refresh, the priced model count, and the last error while enabled. Already
    /// translated; display with translation off.
    /// </summary>
    public static class WeathertopStatusText
    {
        #region Public-Methods

        /// <summary>
        /// Build the readout.
        /// </summary>
        /// <param name="status">Status, or null before it loads.</param>
        /// <param name="loc">Localizer.</param>
        /// <returns>Lines joined with newlines ("-" before the status loads).</returns>
        /// <exception cref="ArgumentNullException">When <paramref name="loc"/> is null.</exception>
        public static string Build(UsagePricingStatus? status, LocalizationService loc)
        {
            if (loc == null) throw new ArgumentNullException(nameof(loc));
            if (status == null) return "-";
            List<string> lines = new List<string> { loc.T("Status") + ": " + StateText(status.State, loc) };
            if (status.Enabled && status.LastSuccessUtc.HasValue) lines.Add(loc.T("Last refresh") + ": " + loc.FormatDateTime(status.LastSuccessUtc.Value));
            if (status.Enabled && status.ModelCount > 0) lines.Add(loc.T("Priced models") + ": " + loc.FormatNumber(status.ModelCount));
            if (status.Enabled && !String.IsNullOrEmpty(status.LastError)) lines.Add(loc.T("Last error") + ": " + status.LastError);
            return String.Join("\n", lines);
        }

        /// <summary>
        /// The state in words.
        /// </summary>
        /// <param name="state">Disabled, Pending, Ready, Stale, or Error.</param>
        /// <param name="loc">Localizer.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">When <paramref name="loc"/> is null.</exception>
        public static string StateText(string? state, LocalizationService loc)
        {
            if (loc == null) throw new ArgumentNullException(nameof(loc));
            switch (state)
            {
                case "Disabled": return loc.T("Off. No requests are made to Weathertop.");
                case "Pending": return loc.T("Waiting for the first refresh.");
                case "Ready": return loc.T("Rates loaded.");
                case "Stale": return loc.T("The last refresh failed; the previous rates are still used.");
                case "Error": return loc.T("No rates could be fetched yet.");
                default: return state ?? "";
            }
        }

        #endregion
    }
}
