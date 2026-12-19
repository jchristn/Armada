namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.Metrics;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Runtime login telemetry (ML-6.6): the login gauge counts by runtime and status, verification and cooldown counters
    /// carry only bounded labels (never an account email, login name or id), the identity mask renders emails per the
    /// display setting, and the provisioned Runtime logins dashboard queries only series the instruments produce.
    /// </summary>
    public sealed class RuntimeLoginTelemetrySuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.RuntimeLoginTelemetry";
        private static readonly HashSet<string> _AllowedTags = new HashSet<string>(StringComparer.Ordinal) { "runtime", "status", "result", "captains" };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("gauge_counts_by_runtime_and_status", "The login gauge counts logins by runtime and status, inactive logins as Inactive", () =>
            {
                RuntimeLoginTelemetry.Publish(new[]
                {
                    new RuntimeLogin { Name = "personal", Runtime = AgentRuntimeEnum.ClaudeCode, Status = RuntimeLoginStatusEnum.SignedIn, AccountEmail = "personal@example.com" },
                    new RuntimeLogin { Name = "foundation", Runtime = AgentRuntimeEnum.ClaudeCode, Status = RuntimeLoginStatusEnum.SignedIn },
                    new RuntimeLogin { Name = "codex-a", Runtime = AgentRuntimeEnum.Codex, Status = RuntimeLoginStatusEnum.SignedOut },
                    new RuntimeLogin { Name = "codex-b", Runtime = AgentRuntimeEnum.Codex, Status = RuntimeLoginStatusEnum.SignedIn, Active = false }
                });
                Dictionary<string, long> counts = RuntimeLoginTelemetry.Snapshot();
                AssertEqual(2L, counts["ClaudeCode|SignedIn"], "two signed-in Claude Code logins");
                AssertEqual(1L, counts["Codex|SignedOut"], "one signed-out Codex login");
                AssertEqual(1L, counts["Codex|Inactive"], "inactive counts apart");
                AssertFalse(counts.Keys.Any(k => k.Contains("example.com", StringComparison.Ordinal) || k.Contains("personal", StringComparison.Ordinal)), "no identity in labels");
                RuntimeLoginTelemetry.Publish(new RuntimeLogin[0]);
                AssertEqual(0, RuntimeLoginTelemetry.Snapshot().Count, "republished empty");
                AssertThrows<ArgumentNullException>(() => RuntimeLoginTelemetry.Publish(null!), "null population");
                return Task.CompletedTask;
            }));

            cases.Add(Case("instruments_use_bounded_tags", "Verification, cooldown and gauge measurements carry only runtime, status, result and captains tags", () =>
            {
                List<string> tags = new List<string>();
                List<string> values = new List<string>();
                using (MeterListener listener = new MeterListener())
                {
                    listener.InstrumentPublished = (instrument, current) =>
                    {
                        if (instrument.Name.StartsWith("armada.runtime_login", StringComparison.Ordinal) || instrument.Name == "armada.login.cooldowns")
                            current.EnableMeasurementEvents(instrument);
                    };
                    listener.SetMeasurementEventCallback<long>((instrument, value, measured, state) =>
                    {
                        foreach (KeyValuePair<string, object?> tag in measured)
                        {
                            lock (tags) { tags.Add(tag.Key); values.Add(tag.Value?.ToString() ?? ""); }
                        }
                    });
                    listener.Start();
                    RuntimeLoginTelemetry.Verification(AgentRuntimeEnum.ClaudeCode, "SignedIn");
                    RuntimeLoginTelemetry.Verification(AgentRuntimeEnum.Codex, "personal@example.com");
                    RuntimeLoginTelemetry.Cooldown(AgentRuntimeEnum.Codex, 3);
                    RuntimeLoginTelemetry.Publish(new[] { new RuntimeLogin { Name = "work", Runtime = AgentRuntimeEnum.Gemini, Status = RuntimeLoginStatusEnum.Expired } });
                    listener.RecordObservableInstruments();
                }
                AssertTrue(tags.Count > 0, "measurements observed");
                foreach (string tag in tags) AssertTrue(_AllowedTags.Contains(tag), "unexpected tag key " + tag);
                AssertFalse(values.Any(v => v.Contains("@", StringComparison.Ordinal)), "free text collapses before it becomes a label");
                AssertTrue(values.Contains("Shared"), "shared cooldown label");
                AssertTrue(values.Contains("Expired"), "gauge status label");
                return Task.CompletedTask;
            }));

            cases.Add(Case("identity_mask", "Account emails render in full by default and masked as first character plus domain", () =>
            {
                AssertEqual("personal@example.com", RuntimeLoginIdentityMask.Display("personal@example.com", RuntimeLoginIdentityDisplayEnum.Full), "full");
                AssertEqual("p***@example.com", RuntimeLoginIdentityMask.Display("personal@example.com", RuntimeLoginIdentityDisplayEnum.Masked), "masked");
                AssertEqual("w***@example.net", RuntimeLoginIdentityMask.Mask(" work@example.net "), "trimmed");
                AssertEqual("n***", RuntimeLoginIdentityMask.Mask("noatsign"), "no domain");
                AssertNull(RuntimeLoginIdentityMask.Display(null, RuntimeLoginIdentityDisplayEnum.Masked), "null stays null");
                RuntimeLoginSummary summary = RuntimeLoginSummary.From(new RuntimeLogin { Name = "foundation", AccountEmail = "foundation@example.org" }, RuntimeLoginIdentityDisplayEnum.Masked, "harbor-one");
                AssertEqual("f***@example.org", summary.AccountEmail, "summary masked");
                AssertEqual("harbor-one", summary.HostName, "host label");
                return Task.CompletedTask;
            }));

            cases.Add(Case("grafana_dashboard_queries_only_emitted_series", "The Runtime logins dashboard explains every panel and queries only series the login and selection instruments produce", () =>
            {
                HashSet<string> series = new HashSet<string>(StringComparer.Ordinal);
                RuntimeLoginTelemetry.Publish(new RuntimeLogin[0]);
                CaptainSelectionTelemetry.Decision(UsageSelectionModeEnum.Observe, "Admitted", "Dispatch");
                // The instruments of a class exist once the class is used, and the name of the meter is a constant.
                AssertEqual("armada.runtime_login.renewals", ArmadaMetrics.RuntimeLoginRenewals.Name, "renewals");
                using (MeterListener listener = new MeterListener())
                {
                    listener.InstrumentPublished = (instrument, current) =>
                    {
                        if (instrument.Meter.Name != ArmadaMetrics.MeterName) return;
                        string baseName = instrument.Name.Replace('.', '_');
                        if (instrument is Counter<long>) series.Add(baseName + "_total");
                        else series.Add(baseName);
                    };
                    listener.Start();
                }
                string file = Path.Combine(DashboardSource.RepoRoot(), "docker", "armada", "observability", "grafana", "dashboards", "armada-runtime-logins.json");
                GrafanaDashboardFile dashboard = JsonSerializer.Deserialize<GrafanaDashboardFile>(File.ReadAllText(file))!;
                AssertEqual("armada-runtime-logins", dashboard.Uid, "uid");
                List<string> referenced = new List<string>();
                foreach (GrafanaPanelFile panel in dashboard.Panels)
                {
                    AssertFalse(String.IsNullOrWhiteSpace(panel.Description), panel.Title + " explains itself");
                    foreach (GrafanaTargetFile target in panel.Targets)
                    {
                        AssertFalse(target.Expr.Contains("email", StringComparison.OrdinalIgnoreCase), "no email label in " + panel.Title);
                        foreach (Match match in Regex.Matches(target.Expr, "armada_[a-z_]+")) referenced.Add(match.Value);
                    }
                }
                AssertTrue(referenced.Contains("armada_runtime_logins"), "login gauge on the dashboard");
                AssertTrue(referenced.Contains("armada_login_cooldowns_total"), "cooldowns on the dashboard");
                foreach (string name in referenced) AssertTrue(series.Contains(name), "dashboard series " + name + " is emitted");
                return Task.CompletedTask;
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Runtime login telemetry", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<Task> body)
            => new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: token => body(), tags: new List<string> { TestTags.Positive });

        #endregion
    }
}
