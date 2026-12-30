namespace Armada.Core.Services.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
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
            [InsightCatalog.AttentionHandling] = "Handling", [InsightCatalog.AttentionWait] = "Waited", [InsightCatalog.HarnessApprovals] = "By harness", [InsightCatalog.AutonomyRate] = "Autonomy",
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
            [InsightCatalog.WindowResetsIn] = "Resets in", [InsightCatalog.RetunesApplied] = "Retunes", [InsightCatalog.ObjectiveLeadTime] = "Lead time", [InsightCatalog.RemoteAuthFailures] = "Refused", [InsightCatalog.WindowRunsOutIn] = "Runs out in"
        };

        private static readonly Dictionary<string, string> _Parts = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["CliPermission"] = "CLI permission", ["Deployment"] = "Deployment approval", ["OrgAlert"] = "Organization alert", ["FirstPass"] = "First pass",
            ["direct"] = "Direct", ["unattributed"] = "Before attribution"
        };

        // Notes that the Admiral words for readers of its API, in the words of a screen.
        private static readonly Dictionary<string, string> _Notes = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["The first-pass rate is that of the revision itself within the range. GET /api/v1/employees/{id}/revisions/{n}/effect compares it with the revision before."] = "The first-pass rate is that of the revision itself. The history of the employee compares it with the revision before.",
            ["A reading of this moment. The range and the filters other than loginId do not change it."] = "A reading of this moment. Of the filters, only the login changes it.",
            ["A reading of this moment. The range and the filters other than loginId do not change it. It lists the logins that your organization used in the range."] = "A reading of this moment, for the logins that your organization used in this time. Of the filters, only the login changes it."
        };

        // The words of the parts that a table counts, by the table without "_trend". The dashboard's lib/insights.ts has the same.
        private static readonly Dictionary<string, Dictionary<string, string>> _Tables = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal)
        {
            ["by_kind"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Proposal"] = "Proposals", ["CliPermission"] = "Command permissions", ["MissionReview"] = "Mission reviews", ["Deployment"] = "Deployments",
                ["ModelAlert"] = "Model alerts", ["Mission"] = "Missions", ["Voyage"] = "Voyages", ["Conversation"] = "Conversations", ["MergeEntry"] = "Merges",
                ["Employee"] = "Employees", ["Freeze"] = "Freezes", ["Lineage"] = "Lineages", ["ReleaseApproval"] = "Release approvals", ["Propagation"] = "Dependent updates",
                ["StandingOrder"] = "Standing Orders", ["Escalation"] = "Escalations", ["Dispute"] = "Disputes", ["Finding"] = "Findings", ["OrgAlert"] = "Organization alerts",
                ["Question"] = "Questions"
            },
            ["by_disposition"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Fixed"] = "Fixed", ["Rejected"] = "Rejected", ["Deferred"] = "Put off", ["Duplicate"] = "Already reported", ["Open"] = "No answer yet"
            },
            ["by_level"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Manager"] = "A manager", ["Executive"] = "The root executive", ["Person"] = "A person"
            },
            ["by_guard"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["LineageWork"] = "Limit: too much work from one start", ["LineageAge"] = "Limit: one piece of work ran too long",
                ["RootsOpened"] = "Limit: too many new pieces of work in a short time", ["RunsPerDay"] = "Limit: too many runs in one day",
                ["DelegationDepth"] = "Limit: assignments nested too deep", ["HopLimit"] = "Limit: handed on too many times",
                ["FanOutWidth"] = "Limit: too many assignments at once", ["ConsultStack"] = "Limit: questions nested too deep", ["ConsultTime"] = "Limit: a question took too long",
                ["RepeatEscalation"] = "Limit: the same question again", ["ReviewRounds"] = "Limit: too many review rounds", ["NoProgress"] = "Limit: reviews with nothing new",
                ["PingPong"] = "Limit: back and forth with nothing new", ["ThreadSize"] = "Limit: too many messages in one thread",
                ["SendRate"] = "Limit: too many messages in a minute", ["WakeRate"] = "Limit: woken too often",
                ["EscalationServiceTime"] = "Limit: a manager did not answer in time", ["ReEscalation"] = "Limit: a question came back too often",
                ["InboundPeerRate"] = "Limit: too many tasks from another organization", 
                ["ChatPostRate"] = "Limit: too many posts in one chat channel", ["ChatReplies"] = "Limit: employees post in a chat thread with no person in it",
                ["TreeDepth"] = "Limit: too many levels of managers",
                ["Span"] = "Limit: too many direct reports", ["Headcount"] = "Limit: too many employees", ["HireRate"] = "Limit: too many hires in one day",
                ["RetuneInterval"] = "Limit: an employee changed again too soon", ["RetuneOscillation"] = "Limit: an employee changed back",
                ["ShadowReplays"] = "Limit: too many replays in a trial", ["Budget"] = "A budget is used up"
            },
            ["by_outcome"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Quiet"] = "Nothing found", ["Acted"] = "Acted", ["Attention"] = "Needs a person", ["Escalated"] = "Passed up", ["Failed"] = "Failed", ["Skipped"] = "Skipped",
                ["Unreported"] = "Not reported"
            },
            ["state"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Submitted"] = "Received", ["Working"] = "Working", ["InputRequired"] = "Needs an answer", ["AuthRequired"] = "Needs approval", ["Completed"] = "Completed",
                ["Failed"] = "Failed", ["Canceled"] = "Cancelled", ["Rejected"] = "Refused"
            },
            ["by_direction"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Inbound"] = "From other teams", ["Outbound"] = "To other teams"
            },
            ["tier_regret"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["FirstPass"] = "Passed the first time", ["Reworked"] = "Passed after rework", ["TieredUp"] = "Moved up a tier", ["Failed"] = "Failed"
            },
            ["by_gate"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["CaptainSlot"] = "A free captain", ["EndpointSlot"] = "A free endpoint", ["RuntimeSlot"] = "A free seat of the runtime",
                ["GlobalSlot"] = "A free seat on the server", ["VesselVoyageSlot"] = "A free voyage on the vessel", ["VoyageMissionSlot"] = "A free mission in the voyage",
                ["Placement"] = "A computer to run on", ["BranchLock"] = "The branch", ["Dependency"] = "Earlier work", ["Parent"] = "Its parent",
                ["IntegrationBarrier"] = "Slices to be joined", ["BroadScope"] = "A wide change", ["LaunchBackoff"] = "A pause after a failed start", ["Other"] = "Other"
            },
            ["releases"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["Completed"] = "Live", ["Failed"] = "Failed", ["Cancelled"] = "Cancelled"
            },
            ["allowance"] = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["FiveHours"] = "5-hour window", ["Week"] = "Weekly window"
            }
        };

        /// <summary>
        /// Every word here, each once, for the check that each has a translation.
        /// </summary>
        public static IReadOnlyCollection<string> All
        {
            get { return new SortedSet<string>(_Short.Values.Concat(_Parts.Values).Concat(_Tables.Values.SelectMany(t => t.Values)).Concat(_Notes.Values), StringComparer.Ordinal); }
        }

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
        /// A note of a report for a person at a screen: without a route of the API or the name of a query field.
        /// </summary>
        /// <param name="note">Note in English.</param>
        /// <returns>The note in screen words, or the note as it is.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the note is null.</exception>
        public static string Note(string note)
        {
            ArgumentNullException.ThrowIfNull(note);
            return _Notes.GetValueOrDefault(note, note);
        }

        /// <summary>
        /// The words for a part that a table counts, such as "Nothing found" for a quiet wake.
        /// </summary>
        /// <param name="table">Table id, such as "by_outcome_trend". "state" stands for the state of a task.</param>
        /// <param name="code">Code of the part: the key of a row, or the group of a row over time.</param>
        /// <returns>Words; empty for no code.</returns>
        public static string Part(string? table, string? code)
        {
            string id = (table ?? "").Replace("_trend", "", StringComparison.Ordinal);
            int colon = code?.IndexOf(':') ?? -1;
            if (id == "by_state" && colon > 0) return Part("by_direction", code!.Substring(0, colon)) + ": " + Part("state", code.Substring(colon + 1));
            return code != null && _Tables.TryGetValue(id, out Dictionary<string, string>? words) && words.TryGetValue(code, out string? word) ? word : Part(code);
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
