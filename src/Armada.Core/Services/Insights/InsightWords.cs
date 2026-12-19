namespace Armada.Core.Services.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Text;

    /// <summary>
    /// Words of Insights for places with little room, in English: the short name of a value for a column of a terminal, and
    /// the name of a part, such as an outcome or a kind of item. The full name of a value is in its definition.
    /// </summary>
    public static class InsightWords
    {
        private static readonly Dictionary<string, string> _Short = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [InsightCatalog.AttentionPerChange] = "Acts per change", [InsightCatalog.AttentionActs] = "Acts", [InsightCatalog.AttentionBacklog] = "Backlog", [InsightCatalog.AttentionOldest] = "Longest wait",
            [InsightCatalog.AttentionHandling] = "Handling", [InsightCatalog.AttentionWait] = "Wait", [InsightCatalog.HarnessApprovals] = "By harness", [InsightCatalog.AutonomyRate] = "Autonomy",
            [InsightCatalog.LineagesClosed] = "Closed", [InsightCatalog.ChangesLanded] = "Landed", [InsightCatalog.ChangesShipped] = "Shipped", [InsightCatalog.MissionsFinished] = "Missions",
            [InsightCatalog.FailureRate] = "Failed", [InsightCatalog.FirstPassRate] = "First pass", [InsightCatalog.ReworkRounds] = "Rework", [InsightCatalog.ReworkLimitRate] = "At the limit",
            [InsightCatalog.ReviewerPrecision] = "Precision", [InsightCatalog.ReviewerCatchRate] = "Caught", [InsightCatalog.DisputeRate] = "Disputed", [InsightCatalog.DispositionTime] = "Answered in",
            [InsightCatalog.FindingsUpheld] = "Upheld", [InsightCatalog.FindingsRaised] = "Raised", [InsightCatalog.FindingsReceived] = "Findings", [InsightCatalog.EscalationRate] = "Per 100",
            [InsightCatalog.Escalations] = "Escalations", [InsightCatalog.EscalationsToPerson] = "To a person", [InsightCatalog.EscalationAnswerTime] = "Answered in", [InsightCatalog.GuardTrips] = "Trips",
            [InsightCatalog.LineagesFrozen] = "Frozen", [InsightCatalog.FalseTripRate] = "False trips", [InsightCatalog.Wakes] = "Wakes", [InsightCatalog.WakeYield] = "Yield", [InsightCatalog.WakeLag] = "Lag",
            [InsightCatalog.FitRate] = "Fit", [InsightCatalog.TierRegret] = "Tiered up", [InsightCatalog.ReleaseDelay] = "Since landing", [InsightCatalog.ReleaseDuration] = "Took",
            [InsightCatalog.ReleaseSuccess] = "Released", [InsightCatalog.DependentsUpdated] = "Dependents", [InsightCatalog.SeatTime] = "Seat time", [InsightCatalog.AllowanceUsed] = "Used",
            [InsightCatalog.AllowanceShare] = "Share", [InsightCatalog.CapacityWait] = "Waited", [InsightCatalog.RemoteTasks] = "Tasks", [InsightCatalog.RemoteLatency] = "Latency",
            [InsightCatalog.Consults] = "Consults", [InsightCatalog.Messages] = "Messages", [InsightCatalog.Tokens] = "Tokens", [InsightCatalog.CoordinationShare] = "Coordination",
            [InsightCatalog.Cost] = "Cost", [InsightCatalog.UnpricedTokens] = "Unpriced", [InsightCatalog.Employees] = "Employees", [InsightCatalog.LowerTierSlices] = "Slices",
            [InsightCatalog.WindowResetsIn] = "Resets in", [InsightCatalog.WindowRunsOutIn] = "Runs out in"
        };

        private static readonly Dictionary<string, string> _Parts = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["CliPermission"] = "CLI permission", ["Deployment"] = "Deployment approval", ["OrgAlert"] = "Organization alert", ["FiveHours"] = "5 hours", ["Week"] = "Week", ["FirstPass"] = "First pass",
            ["direct"] = "Direct", ["unattributed"] = "Before attribution"
        };

        /// <summary>
        /// The short name of a value.
        /// </summary>
        /// <param name="definitionId">Definition id.</param>
        /// <returns>Short name, or the id of a value that this version does not know.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the id is null.</exception>
        public static string Short(string definitionId)
        {
            ArgumentNullException.ThrowIfNull(definitionId);
            return _Short.TryGetValue(definitionId, out string? name) ? name : definitionId;
        }

        /// <summary>
        /// The words for a part that a report names by a code, such as "MissionReview" or "Inbound:Completed".
        /// </summary>
        /// <param name="code">Code of the part.</param>
        /// <returns>Words; empty for no code.</returns>
        public static string Part(string? code)
        {
            if (String.IsNullOrEmpty(code)) return "";
            if (_Parts.TryGetValue(code, out string? known)) return known;
            int colon = code.IndexOf(':');
            if (colon > 0 && colon < code.Length - 1) return Part(code.Substring(0, colon)) + ", " + Part(code.Substring(colon + 1)).ToLowerInvariant();
            // An id, a date or a name is no code.
            foreach (char c in code)
                if (!Char.IsAsciiLetter(c)) return code;

            StringBuilder words = new StringBuilder();
            for (int i = 0; i < code.Length; i++)
            {
                bool starts = i > 0 && Char.IsUpper(code[i]) && Char.IsLower(code[i - 1]);
                if (starts) words.Append(' ');
                words.Append(starts ? Char.ToLowerInvariant(code[i]) : code[i]);
            }

            return words.ToString();
        }
    }
}
