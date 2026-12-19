namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Hiring;
    using Armada.Core.Services.Triggers;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Telemetry of turns, decisions, attention, guards, freezes and lineages (AG-2.43): the services record it, labels come
    /// from short lists and never hold an id, a turn has one root span, and the shipped dashboards and alert rules query only
    /// series that exist.
    /// </summary>
    public sealed class ControlTelemetrySuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.ControlTelemetry";
        private static readonly string[] _Prefixes = { "armada.turns.", "armada.authority.", "armada.proposals.", "armada.approvals.", "armada.reveals.", "armada.elevations.", "armada.attention.", "armada.guards.", "armada.freezes.", "armada.lineages.", "armada.hires.", "armada.consults.", "armada.messages." };
        private static readonly HashSet<string> _Keys = new HashSet<string>(StringComparer.Ordinal) { "kind", "outcome", "result", "class", "actor", "via", "what", "client", "guard", "action", "scope", "origin", "root", "source", "urgency", "level", "severity", "target", "disposition", "verification" };
        // The A2A series have their own bounded labels (docs/TELEMETRY.md).
        private static readonly HashSet<string> _A2AKeys = new HashSet<string>(StringComparer.Ordinal) { "method", "protocol", "state", "reason" };
        private static readonly string[] _PublishKeys = { "state", "stage", "dry_run", "condition", "kind", "settlement", "answer", "mode", "reason", "armada_publish_state" };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("label_is_bounded", "A label is the snake case name of an enum value, and anything else is Other", () =>
            {
                AssertEqual("freeze_lineage", TelemetryLabel.Of<GuardActionEnum>(GuardActionEnum.FreezeLineage), "two words");
                AssertEqual("Other", TelemetryLabel.Of<GuardActionEnum>((GuardActionEnum)99), "outside the enum");
                AssertEqual("Other", TelemetryLabel.Of<GuardActionEnum>(null), "no value");
                return Task.CompletedTask;
            }));

            cases.Add(Case("turn_has_one_span", "A turn has one span from when it runs to its end, with ids on the span and none on the metrics", async () =>
            {
                using EmployeeFixture fx = await EmployeeFixture.CreateAsync().ConfigureAwait(false);
                using MeasurementLog log = new MeasurementLog("armada.turns.");
                List<Activity> stopped = new List<Activity>();
                using ActivityListener listener = new ActivityListener
                {
                    ShouldListenTo = source => source.Name == ArmadaMetrics.MeterName,
                    Sample = (ref ActivityCreationOptions<ActivityContext> options) => ActivitySamplingResult.AllDataAndRecorded,
                    ActivityStopped = activity => { lock (stopped) stopped.Add(activity); }
                };
                ActivitySource.AddActivityListener(listener);
                using Activity request = new Activity("request").Start();

                Turn turn = await RunTokenFixture.StartTurnAsync(fx.Db, EmployeeFixture.TenantA, fx.AdminA.UserId!, "conversation").ConfigureAwait(false);
                AssertNull(HeldSpans.Find(turn.Id), "a turn in the queue holds no span");
                TurnTelemetry.Started(turn);
                AssertTrue(ReferenceEquals(request, Activity.Current), "the caller keeps its own span");
                Activity span = HeldSpans.Find(turn.Id)!;
                AssertNotNull(span, "span of a running turn");
                AssertNull(span.ParentId, "not under the request that asked for it");
                AssertEqual(ActivityIdFormat.W3C, span.IdFormat, "W3C trace context");

                TurnService turns = new TurnService(fx.Db, Quiet());
                AssertTrue(await turns.EndAsync(turn.Id, TurnStateEnum.Failed, "a private reason").ConfigureAwait(false), "ended");
                await turns.EndAsync(turn.Id, TurnStateEnum.Finished, null).ConfigureAwait(false);
                AssertTrue(ReferenceEquals(request, Activity.Current), "the caller keeps its own span at the end too");
                AssertNull(HeldSpans.Find(turn.Id), "the span is let go");
                Activity ended = stopped.Single(a => (a.GetTagItem("armada.turn.id") as string) == turn.Id);
                AssertEqual("failed", ended.GetTagItem("outcome") as string, "outcome on the span");
                AssertFalse(ended.TagObjects.Any(t => (t.Value as string ?? "").Contains("private", StringComparison.Ordinal)), "no reason on the span");

                foreach (string name in new[] { "armada.turns.total", "armada.turns.duration", "armada.turns.queue_wait" })
                    AssertTrue(log.Entries.Any(e => e.Name == name && e.Tags.SequenceEqual(new[] { "kind=office", "outcome=failed" })), name);
                AssertBounded(log, turn.Id, EmployeeFixture.TenantA);
            }));

            cases.Add(Case("services_record_controls", "Authority decisions, freezes, releases and closed lineages are recorded by the services that make them", async () =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                LineageContext lineages = new LineageContext(fx.Db, new ArmadaSettings(), Quiet());
                using MeasurementLog log = new MeasurementLog(_Prefixes);

                AuthorityDecision refused = await fx.DispatchAsync(fx.Builder, fx.Vessel1.Id).ConfigureAwait(false);
                AssertFalse(refused.Outcome == AuthorityOutcomeEnum.Allowed, "no grant yet");
                AssertTrue(log.Sum("armada.authority.decisions.total", "class=act", "actor=employee", "result=" + TelemetryLabel.Of<AuthorityOutcomeEnum>(refused.Outcome)) >= 1, "counted");

                Lineage lineage = await lineages.OpenAsync(new LineageOpening { TenantId = EmployeeFixture.TenantA, RootKind = LineageRootKindEnum.Objective }).ConfigureAwait(false);
                Freeze freeze = await lineages.Freezes.PlaceAsync(new Freeze { TenantId = EmployeeFixture.TenantA, Scope = FreezeScopeEnum.Lineage, ScopeId = lineage.Id, Reason = "private reason", PlacedBy = FreezePlacerEnum.Guard, Guard = GuardEnum.LineageWork }).ConfigureAwait(false);
                AssertTrue(log.Sum("armada.freezes.total", "scope=lineage", "origin=guard") >= 1, "freeze");

                ControlTelemetry gauges = new ControlTelemetry(fx.Db);
                DateTime now = DateTime.UtcNow;
                AssertTrue(await gauges.RefreshAsync(now).ConfigureAwait(false), "first read");
                AssertFalse(await gauges.RefreshAsync(now.AddSeconds(30)).ConfigureAwait(false), "not again within a minute");
                log.ReadGauges();
                AssertTrue(log.Entries.Any(e => e.Name == "armada.guards.frozen_lineages"), "frozen lineages");
                AssertTrue(log.Entries.Any(e => e.Name == "armada.freezes.active" && e.Tags.Contains("scope=server") && e.Tags.Contains("origin=person")), "zeros are reported");
                AssertTrue(log.Entries.Any(e => e.Name == "armada.lineages.open" && e.Tags.Contains("root=objective")), "open lineages");
                AssertTrue(log.Entries.Any(e => e.Name == "armada.lineages.frozen_longest" && e.Tags.Count == 0 && e.Value >= 0), "the age of the oldest lineage freeze");
                foreach (string kind in new[] { "proposal", "command", "mission_review", "deployment", "model_alert" })
                    AssertTrue(log.Entries.Any(e => e.Name == "armada.attention.open" && e.Tags.Contains("kind=" + kind)), "waiting " + kind);

                AssertTrue(await lineages.Freezes.ReleaseAsync(freeze, fx.Admin.UserId, null, null).ConfigureAwait(false), "released");
                AssertTrue(log.Entries.Any(e => e.Name == "armada.guards.release.duration" && e.Tags.Count == 0), "release time without labels");
                lineage = (await fx.Db.Lineages.ReadAsync(lineage.Id).ConfigureAwait(false))!;
                await lineages.CloseAsync(lineage, fx.Admin.UserId).ConfigureAwait(false);
                AssertTrue(log.Sum("armada.lineages.closed.total", "root=objective", "outcome=closed_by_person") >= 1, "closed");
                foreach (string name in new[] { "armada.lineages.hops", "armada.lineages.work_items", "armada.lineages.duration" })
                    AssertTrue(log.Entries.Any(e => e.Name == name && e.Tags.SequenceEqual(new[] { "root=objective" })), name);
                AssertBounded(log, lineage.Id, freeze.Id, EmployeeFixture.TenantA, "private");
            }));

            cases.Add(Case("answers_are_counted_once_by_route", "An answer counts its proposal, its approval and its route, and a harness's answer takes no attention", () =>
            {
                using MeasurementLog log = new MeasurementLog(_Prefixes);
                DecisionTelemetry.Answered(Answer(AttentionItemKindEnum.Proposal, AttentionActEnum.Approved, CredentialKindEnum.Session, true));
                DecisionTelemetry.Answered(Answer(AttentionItemKindEnum.Proposal, AttentionActEnum.Rejected, CredentialKindEnum.Session, true));
                DecisionTelemetry.Answered(Answer(AttentionItemKindEnum.CliPermission, AttentionActEnum.Approved, CredentialKindEnum.Harness, false));
                DecisionTelemetry.ProposalStale(DateTime.UtcNow.AddHours(-2), DateTime.UtcNow);
                AssertTrue(log.Sum("armada.proposals.total", "outcome=approved") >= 1 && log.Sum("armada.proposals.total", "outcome=denied") >= 1 && log.Sum("armada.proposals.total", "outcome=stale") >= 1, "proposals");
                AssertTrue(log.Entries.Any(e => e.Name == "armada.proposals.wait" && e.Tags.Contains("outcome=stale") && e.Value >= 7199), "a stale proposal waited two hours");
                AssertTrue(log.Sum("armada.approvals.total", "kind=proposal", "via=session") >= 1 && log.Sum("armada.approvals.total", "kind=command", "via=harness") >= 1, "approvals by route");
                AssertTrue(log.Sum("armada.attention.items.total", "kind=proposal", "outcome=rejected") >= 1, "attention");
                AssertEqual(0.0, log.Sum("armada.attention.items.total", "kind=command"), "a harness takes no attention");

                DecisionTelemetry.Elevation(CredentialClientEnum.Dashboard, true);
                DecisionTelemetry.Elevation(null, false);
                DecisionTelemetry.CredentialReveal(CredentialKindEnum.Session, RevealOutcomeEnum.Revealed);
                DecisionTelemetry.CredentialReveal(CredentialKindEnum.Personal, RevealOutcomeEnum.Refused);
                DecisionTelemetry.SecretReveal(CredentialKindEnum.Personal, RevealOutcomeEnum.Revealed);
                DecisionTelemetry.SecretReveal(CredentialKindEnum.Session, RevealOutcomeEnum.NotRevealable);
                LineageTelemetry.Tripped(new GuardEvent { Guard = GuardEnum.RootsOpened, Action = GuardActionEnum.Refuse });
                LineageTelemetry.Tripped(new GuardEvent { Guard = GuardEnum.RunsPerDay, Action = GuardActionEnum.FreezeOrganization });
                LineageTelemetry.Tripped(new GuardEvent { Guard = GuardEnum.HireRate, Action = GuardActionEnum.RequestApproval });
                HiringTelemetry.Hired(true, HireOutcomeEnum.Requested);
                HiringTelemetry.Hired(false, HireOutcomeEnum.Hired);
                AssertTrue(log.Sum("armada.elevations.total", "client=dashboard", "outcome=issued") >= 1 && log.Sum("armada.elevations.total", "client=Other", "outcome=refused") >= 1, "elevations");
                AssertTrue(log.Sum("armada.reveals.total", "what=credential", "via=session", "outcome=revealed") >= 1 && log.Sum("armada.reveals.total", "via=token", "outcome=refused") >= 1, "reveals");
                AssertTrue(log.Sum("armada.reveals.total", "what=secret", "via=token", "outcome=revealed") >= 1 && log.Sum("armada.reveals.total", "what=secret", "via=session", "outcome=not_revealable") >= 1, "secret reveals");
                AssertTrue(log.Sum("armada.hires.total", "origin=executive", "outcome=requested") >= 1 && log.Sum("armada.hires.total", "origin=person", "outcome=created") >= 1, "hires");
                AssertTrue(log.Sum("armada.guards.trips.total", "guard=hire_rate", "action=escalated") >= 1, "a hire guard asks a person");
                AssertTrue(log.Sum("armada.guards.trips.total", "guard=roots_opened", "action=refused") >= 1 && log.Sum("armada.guards.trips.total", "guard=runs_per_day", "action=frozen") >= 1, "trips");
                AssertBounded(log);
                return Task.CompletedTask;
            }));

            cases.Add(Case("organization_series_are_counted", "Directory lookups, retunes, trials and assignments are counted with bounded labels, and a directory search counts itself", async () =>
            {
                using EmployeeFixture fx = await EmployeeFixture.CreateAsync().ConfigureAwait(false);
                using MeasurementLog log = new MeasurementLog("armada.directory.", "armada.retunes.", "armada.trials.", "armada.assignments.");
                Employee lead = await fx.HireAsync(fx.AdminA, "Lead").ConfigureAwait(false);
                await fx.HireAsync(fx.AdminA, "Worker A", lead).ConfigureAwait(false);
                EmployeeDirectoryService directory = new EmployeeDirectoryService(fx.Db);
                EnumerationResult<DirectoryEntry> found = await directory.SearchAsync(fx.AdminA, new DirectorySearchRequest { Text = "Worker" }).ConfigureAwait(false);
                AssertTrue(found.TotalRecords >= 1, "the search finds the worker");
                await directory.SearchAsync(fx.AdminA, new DirectorySearchRequest { Text = "nobody by this name" }).ConfigureAwait(false);
                AssertTrue(log.Sum("armada.directory.lookups.total", "actor=person", "outcome=found") >= 1 && log.Sum("armada.directory.lookups.total", "actor=person", "outcome=none") >= 1, "lookups");
                RetuneTelemetry.Retuned(EmployeeRevisionOriginEnum.SelfInitiated, RetuneClassEnum.Instructions, "activated");
                RetuneTelemetry.TrialEnded(RetuneTrialKindEnum.Shadow, RetuneTrialOutcomeEnum.Better);
                AgentTaskTelemetry.Count(AgentTaskTelemetry.Accepted);
                AssertTrue(log.Sum("armada.retunes.total", "origin=self_initiated", "class=instructions", "outcome=activated") >= 1, "retunes");
                AssertTrue(log.Sum("armada.trials.total", "kind=shadow", "outcome=better") >= 1, "trials");
                AssertTrue(log.Sum("armada.assignments.total", "outcome=accepted") >= 1, "assignments");
                AssertBounded(log, lead.Id, EmployeeFixture.TenantA, "Worker", "nobody");
            }));

            cases.Add(Case("escalations_are_counted", "Escalations, their answers and disputes are counted with bounded labels (AG-7.29)", async () =>
            {
                using EscalationRig rig = await EscalationRig.CreateAsync().ConfigureAwait(false);
                using MeasurementLog log = new MeasurementLog("armada.escalations.", "armada.disputes.");
                Escalation raised = await rig.Escalations.RaiseAsync(rig.Fx.RunOf(rig.Fx.Builder), new EscalateRequest { Question = "A private question?" }).ConfigureAwait(false);
                await rig.Escalations.AnswerAsync(rig.Fx.RunOf(rig.Fx.Director), raised.Id, new EscalationAnswerRequest { Answer = "A private answer" }).ConfigureAwait(false);
                await rig.Disputes.OpenAsync(new DisputeOpening { FindingId = "fnd_metric", TenantId = EmployeeFixture.TenantA, Subject = "A private finding", Author = new DisputePosition { Text = "A private view" }, Addressee = new DisputePosition { Text = "A private rebuttal" } }).ConfigureAwait(false);
                await rig.Disputes.DecideAsync(rig.Fx.Admin, "fnd_metric", new DisputeDecisionRequest { Decision = DisputeDecisionEnum.Uphold, Reason = "A private reason" }).ConfigureAwait(false);
                AssertTrue(log.Sum("armada.escalations.total", "kind=question", "level=manager", "outcome=raised") >= 1, "raised");
                AssertTrue(log.Sum("armada.escalations.total", "level=manager", "outcome=answered") >= 1, "answered");
                AssertTrue(log.Sum("armada.disputes.total", "outcome=opened") >= 1 && log.Sum("armada.disputes.total", "outcome=upheld") >= 1, "disputes");
                AssertBounded(log, raised.Id, EmployeeFixture.TenantA, "private", "fnd_");
            }));

            cases.Add(Case("dashboards_and_rules_query_emitted_series", "The dashboards explain every panel, and they and the alert rules query only series and labels that exist", () =>
            {
                HashSet<string> series = Series();
                string folder = Path.Combine(DashboardSource.RepoRoot(), "docker", "armada", "observability");
                foreach (string uid in new[] { "armada-attention", "armada-guards", "armada-organization", "armada-agent-traffic", "armada-wakes", "armada-a2a", "armada-publishing" })
                {
                    GrafanaDashboardFile dashboard = JsonSerializer.Deserialize<GrafanaDashboardFile>(File.ReadAllText(Path.Combine(folder, "grafana", "dashboards", uid + ".json")))!;
                    AssertEqual(uid, dashboard.Uid, "uid");
                    AssertTrue(dashboard.Panels.Count > 0, "panels");
                    foreach (GrafanaPanelFile panel in dashboard.Panels)
                    {
                        AssertFalse(String.IsNullOrWhiteSpace(panel.Description), panel.Title + " explains itself");
                        foreach (GrafanaTargetFile target in panel.Targets) AssertQueries(target.Expr, series, uid + " " + panel.Title);
                    }
                }

                string rules = File.ReadAllText(Path.Combine(folder, "prometheus-rules.yml"));
                List<string> expressions = Regex.Matches(rules, "expr: (.+)").Select(m => m.Groups[1].Value).ToList();
                AssertTrue(expressions.Count > 0, "a rule");
                foreach (string expression in expressions) AssertQueries(expression, series, "rules");
                AssertContains("armada_lineages_frozen_longest_seconds) > 3600", rules, "a lineage frozen for more than an hour");
                AssertContains("armada_wakes_lag_seconds_bucket[10m]))) > 60", rules, "wakes late by more than a minute");
                AssertContains("armada_a2a_auth_failures_total[15m])) > 20", rules, "refused A2A credentials");
                AssertContains("/etc/prometheus/prometheus-rules.yml", File.ReadAllText(Path.Combine(folder, "prometheus.yml")), "Prometheus loads the rules");
                foreach (string compose in new[] { "compose.yaml", "compose.split.yaml" })
                    AssertContains("./observability/prometheus-rules.yml:/etc/prometheus/prometheus-rules.yml", File.ReadAllText(Path.Combine(folder, "..", compose)), compose + " mounts the rules");
                return Task.CompletedTask;
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Control telemetry", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static AttentionEvent Answer(AttentionItemKindEnum kind, AttentionActEnum act, CredentialKindEnum credential, bool counts)
        {
            return new AttentionEvent { Class = AttentionClassEnum.Answer, ItemKind = kind, Act = act, CredentialKind = credential, CountsAsAttention = counts, WaitedMs = 5000, ItemId = "item_private" };
        }

        private static void AssertBounded(MeasurementLog log, params string[] forbidden)
        {
            foreach (MeasurementLogEntry entry in log.Entries)
            {
                foreach (string tag in entry.Tags)
                {
                    AssertTrue(_Keys.Contains(tag.Split('=')[0]), entry.Name + " has the label " + tag);
                    AssertTrue(Regex.IsMatch(tag, "^[a-z]+=([a-z_]+|Other)$"), entry.Name + " label value " + tag);
                    foreach (string value in forbidden) AssertFalse(tag.Contains(value, StringComparison.Ordinal), entry.Name + " shows " + value);
                }
            }
        }

        private static void AssertQueries(string expression, HashSet<string> series, string where)
        {
            foreach (Match match in Regex.Matches(expression, "armada_[a-z0-9_]+").Where(m => !_PublishKeys.Contains(m.Value))) AssertTrue(series.Contains(match.Value), where + " queries " + match.Value + ", which nothing emits");
            foreach (Match match in Regex.Matches(expression, "by \\(([a-z,_]+)\\)"))
                foreach (string label in match.Groups[1].Value.Split(','))
                    AssertTrue(label == "le" || label == "service" || _Keys.Contains(label) || (expression.Contains("armada_a2a_", StringComparison.Ordinal) && _A2AKeys.Contains(label)) || (Regex.IsMatch(expression, "armada_(publish|vault)_") && _PublishKeys.Contains(label)), where + " groups by " + label);
        }

        // The names the collector gives the instruments: dots become underscores, seconds become a suffix, a histogram has buckets.
        private static HashSet<string> Series()
        {
            DecisionTelemetry.Elevation(null, false);
            LineageTelemetry.Tripped(new GuardEvent());
            HiringTelemetry.Hired(false, HireOutcomeEnum.Hired);
            TurnTelemetry.Ended(new Turn(), TurnStateEnum.Finished, DateTime.UtcNow);
            foreach (Type instruments in new[] { typeof(RetuneTelemetry), typeof(AgentTaskTelemetry), typeof(DirectoryTelemetry), typeof(OrganizationTelemetry), typeof(WakeTelemetry), typeof(TriggerTelemetry), typeof(InboxTelemetry), typeof(ConsultTelemetry), typeof(MessageTelemetry), typeof(FindingTelemetry), typeof(EscalationTelemetry), typeof(Armada.Core.Services.Peers.PeerTelemetry), typeof(Armada.Server.A2A.A2ATelemetry), typeof(Armada.Core.Services.Releases.PublishTelemetry), typeof(Armada.Core.Services.Publishing.PublishingTelemetry), typeof(Armada.Core.Services.Secrets.VaultTelemetry), typeof(Armada.Core.Services.Secrets.SecretDeliveryTelemetry) })
                System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(instruments.TypeHandle);
            using TestDatabase unused = TestDatabaseHelper.CreateDatabaseAsync().GetAwaiter().GetResult();
            _ = new ControlTelemetry(unused.Driver);
            System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(ControlTelemetry).TypeHandle);
            HashSet<string> series = new HashSet<string>(StringComparer.Ordinal);
            using MeterListener listener = new MeterListener();
            listener.InstrumentPublished = (instrument, current) =>
            {
                if (instrument.Meter.Name != ArmadaMetrics.MeterName) return;
                string name = instrument.Name.Replace('.', '_') + (instrument.Unit == "s" ? "_seconds" : "");
                series.Add(instrument is Histogram<double> || instrument is Histogram<long> ? name + "_bucket" : name);
            };
            listener.Start();
            return series;
        }

        private static LoggingModule Quiet()
        {
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<Task> body)
            => new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: token => body(), tags: new List<string> { TestTags.Positive });

        #endregion
    }
}
