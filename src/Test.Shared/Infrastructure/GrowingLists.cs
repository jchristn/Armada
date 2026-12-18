namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;

    /// <summary>
    /// Every list read by keyset, with the least a row of it needs. Each reads within one tenant, mission, harbor or message, so
    /// rows of other cases on a shared server database stay out.
    /// </summary>
    public static class GrowingLists
    {
        /// <summary>
        /// The lists by name, in the order the tests run.
        /// </summary>
        public static IReadOnlyList<string> Names { get; } = new List<string>
        {
            "events", "signals", "request_history", "token_usage", "usage_snapshots", "harbor_jobs", "stage_outcomes",
            "captain_selection_decisions", "conversation_tool_calls", "blackbox_entries", "model_probe_runs"
        };

        /// <summary>
        /// Build one list over a fresh tenant.
        /// </summary>
        /// <param name="name">One of <see cref="Names"/>.</param>
        /// <param name="db">Database.</param>
        /// <returns>The list.</returns>
        public static async Task<GrowingList> CreateAsync(string name, DatabaseDriver db)
        {
            string tenant = (await db.Tenants.CreateAsync(new TenantMetadata("growing-" + name)).ConfigureAwait(false)).Id;
            switch (name)
            {
                case "events":
                    return new GrowingList(name,
                        async time => (await db.Events.CreateAsync(new ArmadaEvent("paging.test", "row") { TenantId = tenant, CreatedUtc = time }).ConfigureAwait(false)).Id,
                        async (max, skip, token) => GrowingListPage.Of(await db.Events.EnumerateAsync(tenant, Query(max, skip, token)).ConfigureAwait(false), row => row.Id));
                case "signals":
                    return new GrowingList(name,
                        async time => (await db.Signals.CreateAsync(new Signal(SignalTypeEnum.Nudge, "row") { TenantId = tenant, CreatedUtc = time }).ConfigureAwait(false)).Id,
                        async (max, skip, token) => GrowingListPage.Of(await db.Signals.EnumerateAsync(tenant, Query(max, skip, token)).ConfigureAwait(false), row => row.Id));
                case "request_history":
                    return new GrowingList(name,
                        async time =>
                        {
                            RequestHistoryEntry entry = new RequestHistoryEntry { TenantId = tenant, Method = "GET", Route = "/x", StatusCode = 200, CreatedUtc = time };
                            await db.RequestHistory.CreateAsync(entry, null).ConfigureAwait(false);
                            return entry.Id;
                        },
                        async (max, skip, token) => GrowingListPage.Of(await db.RequestHistory.EnumerateAsync(new RequestHistoryQuery { TenantId = tenant, MaxResults = max, Skip = skip, ContinuationToken = token }).ConfigureAwait(false), row => row.Id));
                case "token_usage":
                    return new GrowingList(name,
                        async time => (await db.TokenUsage.CreateAsync(new TokenUsageRecord { TenantId = tenant, Model = "m", Source = "mission", CreatedUtc = time }).ConfigureAwait(false)).Id,
                        async (max, skip, token) => GrowingListPage.Of(await db.TokenUsage.EnumerateAsync(new TokenUsageQuery { TenantId = tenant, MaxResults = max, Skip = skip, ContinuationToken = token }).ConfigureAwait(false), row => row.Id));
                case "usage_snapshots":
                    return new GrowingList(name,
                        async time => (await db.UsageSnapshots.CreateAsync(new UsageSnapshot { TenantId = tenant, HostId = "host", AccountKey = "account", CapturedUtc = time, Status = UsageSnapshotStatusEnum.Ok }, null).ConfigureAwait(false)).Id,
                        async (max, skip, token) => GrowingListPage.Of(await db.UsageSnapshots.EnumerateAsync(new UsageSnapshotQuery { TenantId = tenant, MaxResults = max, Skip = skip, ContinuationToken = token }).ConfigureAwait(false), row => row.Id));
                case "harbor_jobs":
                    string harbor = "hbr_" + tenant;
                    return new GrowingList(name,
                        async time => (await db.HarborJobs.CreateAsync(new HarborJobRecord { JobId = "job_" + Guid.NewGuid().ToString("N"), HarborId = harbor, Runtime = "Codex", LaunchedUtc = time }).ConfigureAwait(false)).Id,
                        async (max, skip, token) =>
                        {
                            // As the service does: the default range is counted from the time the walk began.
                            EnumerationQuery query = Query(max, skip, token);
                            return GrowingListPage.Of(await db.HarborJobs.EnumeratePageAsync(harbor, true, query.ClockUtc.AddDays(-7), query.ClockUtc.AddMinutes(1), query).ConfigureAwait(false), row => row.Id);
                        });
                case "stage_outcomes":
                    return new GrowingList(name,
                        async time => (await db.StageOutcomes.CreateAsync(new StageOutcome { TenantId = tenant, MissionId = "msn_growing", EndedUtc = time }).ConfigureAwait(false)).Id,
                        async (max, skip, token) => GrowingListPage.Of(await db.StageOutcomes.EnumerateAsync(new StageOutcomeQuery { TenantId = tenant, MaxResults = max, Skip = skip, ContinuationToken = token }).ConfigureAwait(false), row => row.Id));
                case "captain_selection_decisions":
                    return new GrowingList(name,
                        async time => (await db.CaptainSelections.CreateDecisionAsync(Decision(tenant, time)).ConfigureAwait(false)).Id,
                        async (max, skip, token) => GrowingListPage.Of(await db.CaptainSelections.EnumerateHistoryAsync(tenant, "msn_growing", null, new CaptainSelectionHistoryQuery { MaxResults = max, Skip = skip, ContinuationToken = token }).ConfigureAwait(false), row => row.Id));
                case "conversation_tool_calls":
                    Conversation thread = await db.Conversations.CreateAsync(new Conversation { TenantId = tenant, UserId = "usr_growing" }).ConfigureAwait(false);
                    ConversationMessage message = await db.ConversationMessages.CreateAsync(new ConversationMessage { TenantId = tenant, UserId = "usr_growing", ConversationId = thread.Id, ContentText = "x" }, false).ConfigureAwait(false);
                    return new GrowingList(name,
                        async time =>
                        {
                            ConversationToolCall call = new ConversationToolCall { TenantId = tenant, UserId = "usr_growing", ConversationId = thread.Id, MessageId = message.Id, CallId = Guid.NewGuid().ToString("N"), ToolName = "t", CreatedUtc = time };
                            await db.ConversationToolCalls.CreateManyAsync(new List<ConversationToolCall> { call }).ConfigureAwait(false);
                            return call.Id;
                        },
                        async (max, skip, token) => GrowingListPage.Of(await db.ConversationToolCalls.EnumeratePageByMessageAsync(tenant, thread.Id, message.Id, Query(max, skip, token)).ConfigureAwait(false), row => row.Id));
                case "blackbox_entries":
                    return new GrowingList(name,
                        async time => (await db.BlackBoxEntries.CreateAsync(new BlackBoxEntry { TenantId = tenant, MissionId = "msn_growing", Fingerprint = "fp", CreatedUtc = time }).ConfigureAwait(false)).Id,
                        async (max, skip, token) => GrowingListPage.Of(await db.BlackBoxEntries.EnumerateAsync(new BlackBoxEnumerateRequest { TenantId = tenant, MaxResults = max, Skip = skip, ContinuationToken = token }).ConfigureAwait(false), row => row.Id));
                case "model_probe_runs":
                    return new GrowingList(name,
                        async time => (await db.ModelProbeRuns.CreateAsync(new ModelProbeRun { TenantId = tenant, CreatedUtc = time }).ConfigureAwait(false)).Id,
                        async (max, skip, token) => GrowingListPage.Of(await db.ModelProbeRuns.EnumerateAsync(new ModelProbeRunQuery { TenantId = tenant, MaxResults = max, Skip = skip, ContinuationToken = token }).ConfigureAwait(false), row => row.Id));
                default:
                    throw new ArgumentOutOfRangeException(nameof(name), name, "Unknown list.");
            }
        }

        private static EnumerationQuery Query(int? max, int? skip, string? token)
        {
            return new EnumerationQuery { MaxResults = max, Skip = skip, ContinuationToken = token };
        }

        private static CaptainSelectionRecordSet Decision(string tenant, DateTime time)
        {
            CaptainSelectionRecordSet records = new CaptainSelectionRecordSet();
            records.Policy = CaptainSelectionPolicyRevision.FromSettings(tenant, new UsageSelectionSettings());
            CaptainSelectionDecision decision = records.Decision;
            decision.TenantId = tenant;
            decision.UserId = "usr_growing";
            decision.MissionId = "msn_growing";
            decision.ExecutionAttemptId = decision.Id;
            decision.Mode = UsageSelectionModeEnum.Observe;
            decision.Outcome = "Admitted";
            decision.Trigger = "Dispatch";
            decision.SelectedCaptainId = "cpt_growing";
            decision.PolicyRevisionId = records.Policy.Id;
            decision.AlgorithmVersion = UsageSelectionPolicy.AlgorithmVersion;
            decision.EvidenceFingerprint = "evidence";
            decision.EvaluatedUtc = time;
            decision.PrimaryReasonCode = "SelectedForHeadroom";
            return records;
        }
    }
}
