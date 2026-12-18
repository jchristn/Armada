namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics.Metrics;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Server;
    using Armada.Server.WebSocket;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-1.33: WebSocket commands are counted and timed by command and outcome, and what a client sends never becomes a label.
    /// </summary>
    public sealed class WebSocketCommandMetricsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.WebSocketCommandMetrics";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "counts_and_times_commands", "A result, a refusal and unknown names are counted and timed once each, unknown names as Other",
                    ct => CountsAndTimesCommandsAsync(), tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "every_code_has_an_outcome", "Faults of the server are Failed, faults of the request are Refused",
                    ct => EveryCodeHasAnOutcome(), tags: new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "series_names_as_documented", "A Prometheus scrape shows the organization and command series under the names in docs/TELEMETRY.md",
                    ct => SeriesNamesAsDocumentedAsync(), tags: new List<string> { TestTags.Positive })
            };
            return new TestSuiteDescriptor(SuiteId, "WebSocket command metrics (AG-1.33)", cases);
        }

        private async Task CountsAndTimesCommandsAsync()
        {
            E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
            List<MetricMeasurement> seen = new List<MetricMeasurement>();
            using (WebSocketTestClient client = await WebSocketTestClient.ConnectAsync(fx.RestPort, null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + fx.AdminToken }).ConfigureAwait(false))
            using (MeterListener listener = new MeterListener())
            {
                listener.InstrumentPublished = (instrument, current) =>
                {
                    if (instrument.Meter.Name == ArmadaMetrics.MeterName && instrument.Name.StartsWith("armada.websocket.", StringComparison.Ordinal)) current.EnableMeasurementEvents(instrument);
                };
                listener.SetMeasurementEventCallback<long>((instrument, value, tags, state) => { lock (seen) seen.Add(new MetricMeasurement(instrument.Name, value, tags)); });
                listener.SetMeasurementEventCallback<double>((instrument, value, tags, state) => { lock (seen) seen.Add(new MetricMeasurement(instrument.Name, value, tags)); });
                listener.Start();

                string unknown = "no_such_command_" + Guid.NewGuid().ToString("N");
                AssertEqual("command.result", (await CommandReplyFrame.CallAsync(client, "list_fleets").ConfigureAwait(false)).Type, "a command that works");
                AssertEqual("command.error", (await CommandReplyFrame.CallAsync(client, "get_fleet", new Dictionary<string, object> { ["id"] = "flt_missing" }).ConfigureAwait(false)).Type, "a fleet that is not there");
                AssertEqual("UnknownAction", (await CommandReplyFrame.CallAsync(client, unknown).ConfigureAwait(false)).Code, "an unknown command");
                AssertEqual("UnknownAction", (await CommandReplyFrame.CallAsync(client, "emp_0123456789").ConfigureAwait(false)).Code, "an id sent as a command");
            }

            List<MetricMeasurement> all;
            lock (seen) all = seen.ToList();
            foreach (string instrument in new[] { "armada.websocket.commands.total", "armada.websocket.commands.duration" })
            {
                AssertEqual(1, Count(all, instrument, "list_fleets", "Succeeded"), instrument + " of the result");
                AssertEqual(1, Count(all, instrument, "get_fleet", "Refused"), instrument + " of the refusal");
                AssertEqual(2, Count(all, instrument, "Other", "Refused"), instrument + " of both unknown names");
            }

            foreach (MetricMeasurement measurement in all)
            {
                AssertEqual("command,outcome", String.Join(",", measurement.Tags.Keys.OrderBy(k => k, StringComparer.Ordinal)), "labels");
                AssertTrue(measurement.Tags["command"] == "Other" || WebSocketSurface.FindCommand(measurement.Tags["command"]) != null, "a name from the catalog: " + measurement.Tags["command"]);
                AssertTrue(measurement.Value >= 0, "value");
            }
        }

        private static Task EveryCodeHasAnOutcome()
        {
            AssertEqual(WebSocketCommandOutcomeEnum.Succeeded, WebSocketCommandMeasurement.OutcomeOf(null), "no code");
            List<WebSocketCommandErrorCodeEnum> failed = Enum.GetValues<WebSocketCommandErrorCodeEnum>()
                .Where(c => WebSocketCommandMeasurement.OutcomeOf(c) == WebSocketCommandOutcomeEnum.Failed).ToList();
            AssertEqual("GatewayTimeout,InternalError,RequestTimeout,ServiceUnavailable,Unavailable", String.Join(",", failed.Select(c => c.ToString()).OrderBy(c => c, StringComparer.Ordinal)), "faults of the server");
            AssertTrue(Enum.GetValues<WebSocketCommandErrorCodeEnum>().Except(failed).All(c => WebSocketCommandMeasurement.OutcomeOf(c) == WebSocketCommandOutcomeEnum.Refused), "the rest is the request");
            return Task.CompletedTask;
        }

        private static async Task SeriesNamesAsDocumentedAsync()
        {
            string docs = File.ReadAllText(Path.Combine(DashboardSource.RepoRoot(), "docs", "TELEMETRY.md"));
            await TestPorts.StartOnFreePortsAsync(1, async ports =>
            {
                LoggingModule logging = new LoggingModule();
                logging.Settings.EnableConsole = false;
                using (ArmadaTelemetryHost host = new ArmadaTelemetryHost(logging))
                using (HttpClient client = new HttpClient())
                {
                    host.Start(new TelemetrySettings { Enabled = true, PrometheusPort = ports[0] });
                    AssertTrue(host.IsRunning, "the telemetry host runs");
                    EmployeeCensus census = new EmployeeCensus { Depth = 1 };
                    census.Groups.Add(new EmployeeCensusGroup { Employees = 2 });
                    census.Spans.Add(new ManagerSpan { DirectReports = 1, Managers = 1 });
                    OrganizationTelemetry.Publish(census);
                    new WebSocketCommandMeasurement().Record(WebSocketCommandOutcomeEnum.Refused);
                    string scrape = await client.GetStringAsync("http://localhost:" + ports[0] + "/metrics").ConfigureAwait(false);
                    foreach (string series in new[] { "armada_employees_count", "armada_org_depth", "armada_org_span", "armada_websocket_commands_total", "armada_websocket_commands_duration_seconds" })
                    {
                        AssertContains("# TYPE " + series + " ", scrape, series);
                        AssertContains("`" + series + "`", docs, series + " in the docs");
                    }
                }

                return true;
            }).ConfigureAwait(false);
        }

        private static int Count(List<MetricMeasurement> all, string instrument, string command, string outcome)
        {
            return all.Count(m => m.Name == instrument && m.Tags["command"] == command && m.Tags["outcome"] == outcome);
        }
    }
}
