namespace Armada.Core.Services.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The definition of every Insights value, in one place. GET /api/v1/insights/definitions serves them and docs/INSIGHTS.md
    /// repeats them word for word (Services.InsightsNumbers compares the two).
    /// </summary>
    internal static class InsightCatalog
    {
        internal const int SmallestDenominator = 5;

        internal const string NoPrice = "None of these tokens has a known price. Turn on Weathertop pricing in the settings.";

        internal const string AttentionPerChange = "attentionPerChange";
        internal const string AttentionActs = "attentionActs";
        internal const string AttentionBacklog = "attentionBacklog";
        internal const string AttentionOldest = "attentionOldest";
        internal const string AttentionHandling = "attentionHandling";
        internal const string AttentionWait = "attentionWait";
        internal const string HarnessApprovals = "harnessApprovals";
        internal const string AutonomyRate = "autonomyRate";
        internal const string LineagesClosed = "lineagesClosed";
        internal const string ChangesLanded = "changesLanded";
        internal const string ChangesShipped = "changesShipped";
        internal const string MissionsFinished = "missionsFinished";
        internal const string FailureRate = "failureRate";
        internal const string FirstPassRate = "firstPassRate";
        internal const string ReworkRounds = "reworkRounds";
        internal const string ReworkLimitRate = "reworkLimitRate";
        internal const string ReviewerPrecision = "reviewerPrecision";
        internal const string ReviewerCatchRate = "reviewerCatchRate";
        internal const string DisputeRate = "disputeRate";
        internal const string DispositionTime = "dispositionTime";
        internal const string FindingsUpheld = "findingsUpheld";
        internal const string FindingsRaised = "findingsRaised";
        internal const string FindingsReceived = "findingsReceived";
        internal const string EscalationRate = "escalationRate";
        internal const string Escalations = "escalations";
        internal const string EscalationsToPerson = "escalationsToPerson";
        internal const string EscalationAnswerTime = "escalationAnswerTime";
        internal const string GuardTrips = "guardTrips";
        internal const string LineagesFrozen = "lineagesFrozen";
        internal const string FalseTripRate = "falseTripRate";
        internal const string Wakes = "wakes";
        internal const string WakeYield = "wakeYield";
        internal const string WakeLag = "wakeLag";
        internal const string FitRate = "fitRate";
        internal const string TierRegret = "tierRegret";
        internal const string ObjectiveLeadTime = "objectiveLeadTime";
        internal const string ReleaseDelay = "releaseDelay";
        internal const string ReleaseDuration = "releaseDuration";
        internal const string ReleaseSuccess = "releaseSuccess";
        internal const string DependentsUpdated = "dependentsUpdated";
        internal const string SeatTime = "seatTime";
        internal const string AllowanceUsed = "allowanceUsed";
        internal const string AllowanceShare = "allowanceShare";
        internal const string CapacityWait = "capacityWait";
        internal const string RetunesApplied = "retunesApplied";
        internal const string RemoteTasks = "remoteTasks";
        internal const string RemoteLatency = "remoteLatency";
        internal const string RemoteAuthFailures = "remoteAuthFailures";
        internal const string Consults = "consults";
        internal const string Messages = "messages";
        internal const string Tokens = "tokens";
        internal const string CoordinationShare = "coordinationShare";
        internal const string Cost = "cost";
        internal const string UnpricedTokens = "unpricedTokens";
        internal const string Employees = "employees";
        internal const string LowerTierSlices = "lowerTierSlices";
        internal const string WindowResetsIn = "windowResetsIn";
        internal const string WindowRunsOutIn = "windowRunsOutIn";

        /// <summary>
        /// Wait gates that only a free seat or more allowance opens.
        /// </summary>
        internal static readonly string[] CapacityGates = new[] { "CaptainSlot", "EndpointSlot", "RuntimeSlot", "GlobalSlot", "VesselVoyageSlot", "VoyageMissionSlot", "Placement" };

        private static readonly Lazy<Dictionary<string, InsightMeasure>> _All = new Lazy<Dictionary<string, InsightMeasure>>(() => Build().ToDictionary(m => m.Definition.Id, StringComparer.Ordinal));

        internal static IReadOnlyList<InsightMeasure> All => _All.Value.Values.ToList();

        internal static InsightMeasure Get(string id)
        {
            return _All.Value[id];
        }

        private static List<InsightMeasure> Build()
        {
            InsightTerm acts = new InsightTerm(InsightMeasures.Attention);
            InsightTerm landed = new InsightTerm(InsightMeasures.Landed);
            InsightTerm released = new InsightTerm(InsightMeasures.Releases, "Completed");
            InsightTerm finished = new InsightTerm(InsightMeasures.MissionsFinished);
            InsightTerm raised = new InsightTerm(InsightMeasures.FindingsRaised);
            InsightTerm escalations = new InsightTerm(InsightMeasures.Escalations);
            InsightTerm tokens = new InsightTerm(InsightMeasures.Tokens);
            List<InsightMeasure> all = new List<InsightMeasure>
            {
                // Attention
                Define(AttentionPerChange, "Human attention per shipped change", InsightKindEnum.Ratio, InsightUnitEnum.Ratio, false, "attention_events, missions, release_runs",
                    "Needs You items a person resolved, plus a person's interventions in open work (a message, a retry, a cancellation or an edit after the first dispatch, a retune rolled back, a freeze released), divided by the changes that landed and the releases that went live. Read it beside the open backlog and the median handling time, because ignored items would otherwise flatter it.",
                    "Acts of people that answer an item or intervene in open work", "Changes landed and releases that went live", new[] { acts }, new[] { landed, released }),
                Define(AttentionActs, "Acts of people", InsightKindEnum.Count, InsightUnitEnum.Count, false, "attention_events",
                    "Needs You items a person resolved and a person's interventions in open work. An approval that a harness gave by itself under a person's policy is no act of a person and is counted as a harness approval.", "Acts", null, new[] { acts }),
                Define(AttentionBacklog, "Open backlog", InsightKindEnum.Count, InsightUnitEnum.Count, false, "the Needs You list",
                    "Items that wait for the caller now. It is a reading of this moment, so it has no history and no filter.", "Items", null, live: true),
                Define(AttentionOldest, "Longest wait now", InsightKindEnum.Count, InsightUnitEnum.Milliseconds, false, "the Needs You list",
                    "How long the first item of the open backlog has waited for the caller. It is a reading of this moment, so it has no history and no filter.", "Milliseconds", null, live: true),
                Define(AttentionHandling, "Handling time", InsightKindEnum.Median, InsightUnitEnum.Milliseconds, false, "attention_events",
                    "How long an item was open on a screen before the person answered it: the median and the 90th percentile. Clients that do not report it are left out.", "Acts with a reported time", null, duration: DurationSources.AttentionHandling),
                Define(AttentionWait, "Attention wait", InsightKindEnum.Median, InsightUnitEnum.Milliseconds, false, "attention_events",
                    "How long an item waited for its answer: the median and the 90th percentile.", "Answered items", null, duration: DurationSources.AttentionWait),
                Define(HarnessApprovals, "Harness approvals", InsightKindEnum.Count, InsightUnitEnum.Count, null, "attention_events",
                    "Approvals that arrived on a harness credential. They are no attention of a person, and they are shown so that a low attention number can be told from approvals that nobody looked at.", "Approvals", null, new[] { new InsightTerm(InsightMeasures.HarnessApprovals) }),
                Define(AutonomyRate, "Autonomy rate", InsightKindEnum.Proportion, InsightUnitEnum.Rate, true, "lineage_summaries",
                    "Lineages closed with no human attention other than a release approval, over lineages closed. Only roots count, each with everything that was opened under it.", "Lineages that needed nobody", "Lineages closed",
                    new[] { new InsightTerm(InsightMeasures.LineagesClosed, "Autonomous:") }, new[] { new InsightTerm(InsightMeasures.LineagesClosed) }),
                Define(LineagesClosed, "Lineages closed", InsightKindEnum.Count, InsightUnitEnum.Count, null, "lineage_summaries", "Root lineages that closed.", "Lineages", null, new[] { new InsightTerm(InsightMeasures.LineagesClosed) }),

                // Work
                Define(ChangesLanded, "Changes landed", InsightKindEnum.Count, InsightUnitEnum.Count, true, "missions",
                    "Branches whose last stage completed with a commit and landed. The stages of a pipeline share a branch and count once, for the first stage that committed.", "Changes", null, new[] { landed }),
                Define(ChangesShipped, "Changes landed or released", InsightKindEnum.Count, InsightUnitEnum.Count, true, "missions, release_runs", "Changes that landed and releases that went live.", "Changes and releases", null, new[] { landed, released }),
                Define(MissionsFinished, "Missions finished", InsightKindEnum.Count, InsightUnitEnum.Count, null, "missions", "Missions that ended, whatever their end. Evaluation runs are left out.", "Missions", null, new[] { finished }),
                Define(FailureRate, "Failure rate", InsightKindEnum.Proportion, InsightUnitEnum.Rate, false, "missions", "Missions that failed, or whose landing failed, over missions finished.", "Missions that failed", "Missions finished",
                    new[] { new InsightTerm(InsightMeasures.MissionsFinished, "Failed", "LandingFailed") }, new[] { finished }),
                Define(FirstPassRate, "First-pass rate", InsightKindEnum.Proportion, InsightUnitEnum.Rate, true, "stage_outcomes",
                    "Missions whose work passed its first review, with no rework, over missions reviewed. It belongs to the employee, the captain and the revision whose attempt was reviewed, on the day of the first review.", "Missions that passed the first review", "Missions reviewed",
                    new[] { new InsightTerm(InsightMeasures.MissionsVerified, "FirstPass") }, new[] { new InsightTerm(InsightMeasures.MissionsVerified) }),
                Define(ReworkRounds, "Rework rounds", InsightKindEnum.Mean, InsightUnitEnum.Ratio, false, "missions, stage_outcomes", "Rework rounds per reviewed mission that ended: the mean.", "Rounds", "Reviewed missions that ended",
                    new[] { new InsightTerm(InsightMeasures.ReworkRounds) }, new[] { new InsightTerm(InsightMeasures.ReworkItems) }),
                Define(ReworkLimitRate, "Reached the rework limit", InsightKindEnum.Proportion, InsightUnitEnum.Rate, false, "missions, stage_outcomes", "Reviewed missions that used every rework round they were allowed, over reviewed missions that ended.", "Missions at the limit", "Reviewed missions that ended",
                    new[] { new InsightTerm(InsightMeasures.ReworkItems, "AtLimit") }, new[] { new InsightTerm(InsightMeasures.ReworkItems) }),

                // Feedback
                Define(ReviewerPrecision, "Reviewer precision", InsightKindEnum.Proportion, InsightUnitEnum.Rate, true, "findings", "Findings upheld over findings raised, per reviewing employee. A finding that nobody has settled yet counts as raised.", "Findings upheld", "Findings raised",
                    new[] { new InsightTerm(InsightMeasures.FindingsRaised, "Upheld") }, new[] { raised }),
                Define(ReviewerCatchRate, "Reviewer catch rate", InsightKindEnum.Proportion, InsightUnitEnum.Rate, true, "review_detections", "Seeded defects a reviewer reported, over seeded defects that were there, from battery tasks.", "Seeded defects reported", "Seeded defects present",
                    new[] { new InsightTerm(InsightMeasures.DefectsDetected) }, new[] { new InsightTerm(InsightMeasures.DefectsSeeded) }),
                Define(DisputeRate, "Dispute rate", InsightKindEnum.Proportion, InsightUnitEnum.Rate, false, "findings, finding_events", "Findings that were rejected and then reopened, over findings raised.", "Findings reopened", "Findings raised",
                    new[] { new InsightTerm(InsightMeasures.FindingsDisputed) }, new[] { raised }),
                Define(DispositionTime, "Time to disposition", InsightKindEnum.Median, InsightUnitEnum.Milliseconds, false, "findings", "From a finding being filed to its addressee answering it: the median and the 90th percentile.", "Findings answered", null, duration: DurationSources.Disposition),
                Define(FindingsRaised, "Findings raised", InsightKindEnum.Count, InsightUnitEnum.Count, null, "findings", "Findings that reviewers filed.", "Findings", null, new[] { raised }),
                Define(FindingsReceived, "Findings received", InsightKindEnum.Count, InsightUnitEnum.Count, null, "findings", "Findings filed about an employee's work.", "Findings", null, new[] { new InsightTerm(InsightMeasures.FindingsReceived) }),
                Define(FindingsUpheld, "Findings upheld", InsightKindEnum.Count, InsightUnitEnum.Count, false, "findings", "Findings filed about an employee's work that were right.", "Findings", null, new[] { new InsightTerm(InsightMeasures.FindingsUpheld) }),

                // Escalations and guards
                Define(EscalationRate, "Escalations per hundred missions", InsightKindEnum.Ratio, InsightUnitEnum.Ratio, null, "escalations, missions", "Questions that employees sent up, for every hundred missions finished.", "Escalations", "Missions finished", new[] { escalations }, new[] { finished }, scale: 100),
                Define(Escalations, "Escalations", InsightKindEnum.Count, InsightUnitEnum.Count, null, "escalations", "Questions that employees sent up.", "Escalations", null, new[] { escalations }),
                Define(EscalationsToPerson, "Escalations that reached a person", InsightKindEnum.Proportion, InsightUnitEnum.Rate, false, "escalations", "Escalations that no manager and no root executive settled, over escalations.", "Escalations at a person", "Escalations",
                    new[] { new InsightTerm(InsightMeasures.Escalations, "Person") }, new[] { escalations }),
                Define(EscalationAnswerTime, "Time to answer an escalation", InsightKindEnum.Median, InsightUnitEnum.Milliseconds, false, "escalations", "From an escalation being filed to its answer: the median and the 90th percentile.", "Escalations answered", null, duration: DurationSources.EscalationAnswer),
                Define(GuardTrips, "Guard trips", InsightKindEnum.Count, InsightUnitEnum.Count, false, "guard_events", "Times a guard stopped or slowed work.", "Trips", null, new[] { new InsightTerm(InsightMeasures.GuardTrips) }),
                Define(LineagesFrozen, "Lineages frozen", InsightKindEnum.Count, InsightUnitEnum.Count, false, "freezes", "Lineages that a guard froze.", "Lineages", null, new[] { new InsightTerm(InsightMeasures.LineagesFrozen) }),
                Define(FalseTripRate, "False trips", InsightKindEnum.Proportion, InsightUnitEnum.Rate, false, "freezes, guard_limits, lineages", "Freezes of a guard that a person released with no change, over freezes of a guard released. A raised limit or a closed lineage is a change.", "Released with no change", "Freezes of a guard released",
                    new[] { new InsightTerm(InsightMeasures.GuardReleases, "Unchanged") }, new[] { new InsightTerm(InsightMeasures.GuardReleases) }),

                // Wakes and plans
                Define(Wakes, "Wakes", InsightKindEnum.Count, InsightUnitEnum.Count, null, "wakes", "Wakes of standing orders that ended, whatever their end.", "Wakes", null, new[] { new InsightTerm(InsightMeasures.Wakes) }),
                Define(WakeYield, "Wake yield", InsightKindEnum.Proportion, InsightUnitEnum.Rate, true, "wakes", "Wakes that ended Acted, Attention or Escalated, over wakes. A low yield says that an order wakes too often.", "Wakes that found something", "Wakes",
                    new[] { new InsightTerm(InsightMeasures.Wakes, "Acted", "Attention", "Escalated") }, new[] { new InsightTerm(InsightMeasures.Wakes) }),
                Define(WakeLag, "Wake lag", InsightKindEnum.Median, InsightUnitEnum.Milliseconds, false, "wakes", "From the time a wake was due to its start: the median and the 90th percentile.", "Wakes that started", null, duration: DurationSources.WakeLag),
                Define(FitRate, "Fit rate", InsightKindEnum.Proportion, InsightUnitEnum.Rate, true, "plan_slices", "Plan slices that fit an employee's envelope when they were first planned, over slices planned with an estimate.", "Slices that fit", "Slices planned with an estimate",
                    new[] { new InsightTerm(InsightMeasures.SlicesPlanned, "Fits") }, new[] { new InsightTerm(InsightMeasures.SlicesPlanned, "Fits", "TooLarge", "NoCandidate") }),
                Define(TierRegret, "Tier regret", InsightKindEnum.Proportion, InsightUnitEnum.Rate, false, "plan_slices, missions", "Slices that tiered up, over finished slices first sent to the Economy or the Standard tier.", "Slices that tiered up", "Slices first sent to a lower tier",
                    new[] { new InsightTerm(InsightMeasures.SlicesLowerTier, ":TieredUp") }, new[] { new InsightTerm(InsightMeasures.SlicesLowerTier) }),
                Define(LowerTierSlices, "Slices first sent to a lower tier", InsightKindEnum.Count, InsightUnitEnum.Count, null, "plan_slices, missions", "Finished plan slices that were first sent to the Economy or the Standard tier, by how they ended.", "Slices", null, new[] { new InsightTerm(InsightMeasures.SlicesLowerTier) }),
                Define(RetunesApplied, "Retunes", InsightKindEnum.Count, InsightUnitEnum.Count, null, "employee_revisions", "Revisions of employee definitions after the first one.", "Revisions", null, new[] { new InsightTerm(InsightMeasures.Retunes) }),

                // Delivery
                Define(ObjectiveLeadTime, "Lead time of objectives", InsightKindEnum.Median, InsightUnitEnum.Milliseconds, false, "objectives", "From an objective being accepted into the backlog to its completion: the median and the 90th percentile.", "Objectives completed", null, duration: DurationSources.ObjectiveLead),
                Define(ReleaseDelay, "Landed to released", InsightKindEnum.Median, InsightUnitEnum.Milliseconds, false, "missions, release_runs", "From a change landing to the release that took it going live: the median and the 90th percentile.", "Changes released", null, duration: DurationSources.LandedToReleased),
                Define(ReleaseDuration, "Duration of a release", InsightKindEnum.Median, InsightUnitEnum.Milliseconds, false, "release_runs", "From the start of a release to the registry confirming it: the median and the 90th percentile.", "Releases that went live", null, duration: DurationSources.ReleaseLead),
                Define(ReleaseSuccess, "Release success", InsightKindEnum.Proportion, InsightUnitEnum.Rate, true, "release_runs", "Releases confirmed live over releases attempted that ended. Dry runs are left out.", "Releases confirmed live", "Releases attempted", new[] { released }, new[] { new InsightTerm(InsightMeasures.Releases) }),
                Define(DependentsUpdated, "Dependents updated", InsightKindEnum.Proportion, InsightUnitEnum.Rate, true, "propagation_targets", "Dependent repositories that were updated after a release, over dependent repositories found.", "Dependents updated", "Dependents found",
                    new[] { new InsightTerm(InsightMeasures.Dependents, "Updated") }, new[] { new InsightTerm(InsightMeasures.Dependents) }),

                // Capacity
                Define(SeatTime, "Seat time", InsightKindEnum.Count, InsightUnitEnum.Milliseconds, null, "stage_outcomes, turns", "Time that captains spent on stages and turns.", "Milliseconds", null, new[] { new InsightTerm(InsightMeasures.SeatMs) }),
                Define(AllowanceUsed, "Allowance used", InsightKindEnum.Share, InsightUnitEnum.Rate, null, "usage_snapshots", "The part of a login's usage window that is used now, as the provider reports it.", null, null, live: true),
                Define(WindowResetsIn, "Window resets in", InsightKindEnum.Count, InsightUnitEnum.Milliseconds, null, "usage_snapshots", "Time until the usage window of a login starts again.", "Milliseconds", null, live: true),
                Define(WindowRunsOutIn, "Window runs out in", InsightKindEnum.Count, InsightUnitEnum.Milliseconds, true, "usage_snapshots", "Time until the window is used up at the rate at which it was used since it started. It is an estimate, and it is unavailable when the window starts again first.", "Milliseconds", null, live: true),
                Define(AllowanceShare, "Share of a login", InsightKindEnum.Share, InsightUnitEnum.Rate, null, "token_usage", "The part of the tokens recorded under a login in the range that an organization, a subtree or an employee used.", "Its tokens under the login", "All tokens under the login", live: true),
                Define(CapacityWait, "Capacity wait", InsightKindEnum.Count, InsightUnitEnum.Milliseconds, false, "mission_wait_intervals", "Time that missions waited for a free seat or for allowance. Waiting for other work, such as a dependency, is left out.", "Milliseconds", null, new[] { new InsightTerm(InsightMeasures.WaitMs, CapacityGates) }),

                // Between teams
                Define(RemoteTasks, "A2A tasks", InsightKindEnum.Count, InsightUnitEnum.Count, null, "agent_tasks", "Tasks that peers sent and tasks that employees sent to remote agents.", "Tasks", null, new[] { new InsightTerm(InsightMeasures.RemoteTasks) }),
                Define(RemoteLatency, "A2A latency", InsightKindEnum.Median, InsightUnitEnum.Milliseconds, false, "agent_tasks", "From a task being sent to its end: the median and the 90th percentile.", "Tasks that ended", null, duration: DurationSources.RemoteLatency),
                Define(RemoteAuthFailures, "A2A authentication failures", InsightKindEnum.Count, InsightUnitEnum.Count, false, "none", "Requests of peers with no valid credential. Armada keeps no row of them, so they are a metric only: see the A2A dashboard in Grafana.", "Requests", null, live: true),
                Define(Consults, "Consults", InsightKindEnum.Count, InsightUnitEnum.Count, null, "consults", "Questions that employees asked one another.", "Consults", null, new[] { new InsightTerm(InsightMeasures.Consults) }),
                Define(Messages, "Messages", InsightKindEnum.Count, InsightUnitEnum.Count, null, "agent_messages", "Messages that employees sent one another.", "Messages", null, new[] { new InsightTerm(InsightMeasures.Messages) }),

                // Tokens and cost
                Define(Tokens, "Tokens", InsightKindEnum.Count, InsightUnitEnum.Tokens, null, "token_usage", "Tokens that captains used. A part that a runtime did not report is estimated.", "Tokens", null, new[] { tokens }),
                Define(CoordinationShare, "Coordination share", InsightKindEnum.Share, InsightUnitEnum.Rate, null, "token_usage", "Tokens spent in turns (office, management, consult, wake) over all tokens: what managing costs beside what the work costs.", "Tokens in turns", "Tokens",
                    new[] { new InsightTerm(InsightMeasures.Tokens, DayRollup.Coordination) }, new[] { tokens }),
                Define(Cost, "API-equivalent cost", InsightKindEnum.Count, InsightUnitEnum.Usd, null, "token_usage, the price catalog", "What the priced tokens would cost at published API prices. A subscription does not bill them. Tokens with no known price are left out and listed as unpriced.", "Millionths of a US dollar", null, new[] { new InsightTerm(InsightMeasures.CostMicros) }, missing: new InsightTerm(InsightMeasures.TokensUnpriced)),
                Define(UnpricedTokens, "Unpriced tokens", InsightKindEnum.Count, InsightUnitEnum.Tokens, null, "token_usage, the price catalog", "Tokens with no known price, which the API-equivalent cost leaves out.", "Tokens", null, new[] { new InsightTerm(InsightMeasures.TokensUnpriced) }),
                Define(Employees, "Employees", InsightKindEnum.Count, InsightUnitEnum.Count, null, "employees", "Employees that were not retired on the last day of the range that was rolled up.", "Employees", null, new[] { new InsightTerm(InsightMeasures.Present) })
            };
            return all;
        }

        private static InsightMeasure Define(string id, string name, InsightKindEnum kind, InsightUnitEnum unit, bool? higherIsBetter, string from, string text, string? numerator, string? denominator, InsightTerm[]? top = null, InsightTerm[]? bottom = null, double scale = 1,
            Func<bool, DurationSource>? duration = null, bool live = false, InsightTerm? missing = null)
        {
            List<RollupSource> sources = duration != null ? new List<RollupSource> { duration(true).Rows } : new List<RollupSource>();
            foreach (InsightTerm term in (top ?? Array.Empty<InsightTerm>()).Concat(bottom ?? Array.Empty<InsightTerm>())) sources.AddRange(SourcesOf(term.Measure));
            List<InsightDimensionEnum> filters = live ? new List<InsightDimensionEnum>() : Enum.GetValues<InsightDimensionEnum>().Where(d => sources.All(s => s.Supports(d))).ToList();
            return new InsightMeasure(new InsightDefinition
            {
                Id = id, Name = name, Kind = kind, Unit = unit, HigherIsBetter = higherIsBetter, CountedFrom = from, Text = text, Numerator = numerator, Denominator = denominator, Filters = filters,
                SmallestDenominator = kind == InsightKindEnum.Proportion || kind == InsightKindEnum.Ratio || kind == InsightKindEnum.Mean ? SmallestDenominator : 0
            })
            {
                Top = top ?? Array.Empty<InsightTerm>(), Bottom = bottom ?? Array.Empty<InsightTerm>(), Scale = scale, Duration = duration, Missing = missing, MissingReason = missing == null ? null : NoPrice
            };
        }

        private static List<RollupSource> SourcesOf(string measure)
        {
            // Usage and presence are not collected by a source: usage has every column, presence only the employee.
            if (measure == InsightMeasures.Tokens || measure == InsightMeasures.CostMicros || measure == InsightMeasures.TokensUnpriced)
                return new List<RollupSource> { new RollupSource(measure, "", "") { Duty = "x", Captain = "x", Login = "x", Vessel = "x", Revision = "x" } };
            if (measure == InsightMeasures.Present) return new List<RollupSource> { new RollupSource(measure, "", "") };
            return RollupSources.All(true).Where(s => s.Measure == measure).ToList();
        }
    }
}
