namespace Test.Shared.Suites.Harbor
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Metrics;
    using Armada.Core.Connectivity;
    using Armada.Core.Harbor;
    using Armada.Core.Hosting;
    using Armada.Core.Metrics.Charts;
    using Armada.Core.Models;
    using Armada.Core.Services.Localization;
    using Armada.Harbor;
    using Avalonia.Automation;
    using Avalonia.Controls;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Harbor app's translation hook itself (<see cref="HarborText"/>), on a headless Avalonia platform: text is
    /// translated as a control's property is set, data marked verbatim is left alone, a language change translates the
    /// text on screen again without touching text the code replaced, and messages from Core are worded with their values.
    /// </summary>
    public sealed class HarborTextHookSuite : IArmadaTestSuite
    {
        private const string Suite = "Harbor.TextHook";
        private static readonly BlockingCollection<Action> _Work = new BlockingCollection<Action>();
        private static readonly object _Lock = new object();
        private static Thread? _Platform = null;

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            cases.Add(TuiCase.Async(Suite, "hook_translates_and_retranslates", "Set text is translated, verbatim text is not, a language change re-translates what is shown, and Core messages are worded", () => RunAsync(Check)));
            cases.Add(TuiCase.Async(Suite, "probe_chart_and_notice_text_is_worded", "URL validation steps, chart hover text and summaries, employee cells, metrics notices, the local Admiral reason and runtime details read in German and Japanese", () => RunAsync(CheckWorded)));
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Harbor app: the translation hook", cases: cases);
        }

        private static Task RunAsync(Action check)
        {
            // Avalonia binds its dispatcher to the thread that sets it up, and it is set up once per process, so every
            // case runs on one platform thread of its own.
            Exception? failure = null;
            string step = "queued";
            using (ManualResetEventSlim done = new ManualResetEventSlim(false))
            {
                _Work.Add(() =>
                {
                    try
                    {
                        step = "checks";
                        check();
                        step = "done";
                    }
                    catch (Exception ex)
                    {
                        failure = ex;
                    }
                    finally
                    {
                        done.Set();
                    }
                });
                StartPlatform();
                if (!done.Wait(TimeSpan.FromMinutes(2))) throw new AssertionException("the hook test did not finish; last step: " + step);
            }

            if (failure != null) throw new AssertionException("the hook test failed in " + step + ": " + failure);
            return Task.CompletedTask;
        }

        private static void StartPlatform()
        {
            lock (_Lock)
            {
                if (_Platform != null) return;
                _Platform = new Thread(() =>
                {
                    try
                    {
                        HarborTextTestApp.BuildAvaloniaApp().SetupWithoutStarting();
                    }
                    catch (Exception ex)
                    {
                        _Work.Add(() => throw new InvalidOperationException("Avalonia setup failed", ex));
                    }

                    foreach (Action work in _Work.GetConsumingEnumerable()) work();
                });
                _Platform.IsBackground = true;
                _Platform.Start();
            }
        }

        private static void Check()
        {
            HarborText.Install();
            try
            {
                AssertEqual("de", HarborText.Apply("de"), "German chosen");

                TextBlock label = new TextBlock { Text = "Settings" };
                AssertEqual("Einstellungen", label.Text, "a label is translated when set");
                Button button = new Button { Content = "Settings" };
                AssertEqual("Einstellungen", button.Content as string, "button content");
                ToolTip.SetTip(button, "Settings");
                AssertEqual("Einstellungen", ToolTip.GetTip(button) as string, "tooltip");
                AutomationProperties.SetName(label, "Settings");
                AssertEqual("Einstellungen", AutomationProperties.GetName(label), "accessible name");
                TextBox box = new TextBox { PlaceholderText = "Settings" };
                AssertEqual("Einstellungen", box.PlaceholderText, "placeholder");

                TextBlock data = new TextBlock();
                HarborText.SetVerbatim(data, true);
                data.Text = "Settings";
                AssertEqual("Settings", data.Text, "a verbatim control shows data as it is");

                TextBlock unknown = new TextBlock { Text = "zzq not a catalog text" };
                AssertEqual("zzq not a catalog text", unknown.Text, "text the catalog lacks stays as written");

                TextBlock replaced = new TextBlock { Text = "Settings" };
                replaced.Text = "Status";
                AssertEqual(HarborText.T("Status"), replaced.Text, "a second text is translated too");

                AssertEqual("ja", HarborText.Apply("ja"), "Japanese chosen");
                AssertEqual(HarborText.T("Settings"), label.Text, "a language change re-translates the label");
                AssertTrue(label.Text != "Einstellungen" && label.Text != "Settings", "Japanese label: " + label.Text);
                AssertEqual(HarborText.T("Settings"), button.Content as string, "and the button");
                AssertEqual("Settings", data.Text, "verbatim text stays after a change");
                AssertEqual(HarborText.T("Status"), replaced.Text, "the replaced text is re-translated from its own English");

                HarborText.Apply("de");
                HarborFreezeNotice? notice = HarborFreezeNotice.For(new List<HarborJobInfo>(), true, null);
                AssertTrue(notice != null, "a freeze notice");
                AssertEqual("Alle Arbeit ist eingefroren", HarborText.Say(notice!.TitleMessage), "freeze title in German");
                AssertEqual("All work is frozen", notice.Title, "the English text stays for logs");
                ServerMessage detail = HarborRefusalText.DetailMessage(null, TimeSpan.FromSeconds(10));
                string worded = HarborText.Say(detail, "delay", HarborText.Say(HarborReconnectPolicy.DescribeMessage(TimeSpan.FromSeconds(10))));
                AssertTrue(worded.StartsWith(HarborText.T(HarborMessages.NoReason), StringComparison.Ordinal), "a fixed phrase value is translated: " + worded);
                AssertTrue(worded.Contains("10 Sekunden", StringComparison.Ordinal) && worded.Contains("Trennen", StringComparison.Ordinal), "refusal detail in German: " + worded);
                AssertEqual("Could not copy the log: none", HarborText.English("Could not copy the {{what}}: {{error}}", "what", "log", "error", "none"), "records stay English");
                AssertEqual(String.Empty, HarborText.Say(null), "no message, no text");
            }
            finally
            {
                HarborText.Apply("en");
            }
        }

        private static void CheckWorded()
        {
            HarborText.Install();
            try
            {
                HarborText.Apply("de");
                UrlProbeResult scheme = UrlProbe.ProbeAsync("ftp://example.invalid/").GetAwaiter().GetResult();
                AssertEqual("ftp URLs cannot be tested; use http, https, ws, or wss", scheme.Summary, "the English summary stays for logs");
                string schemeText = UrlProbeDialog.SummaryText(scheme);
                AssertEqual("Fehlgeschlagen: ftp-URLs können nicht getestet werden; verwenden Sie http, https, ws oder wss.", schemeText, "a parse failure in German");

                int port = FreePort();
                UrlProbeResult refused = UrlProbe.ProbeAsync("http://127.0.0.1:" + port + "/health").GetAwaiter().GetResult();
                AssertEqual(UrlProbeFailureEnum.ConnectionRefused, refused.Failure, refused.Summary);
                foreach (UrlProbeStep step in refused.Steps) AssertTrue(step.DetailMessage != null, "every step of a refused test has words: " + step.Step);
                AssertEqual("HTTP zu 127.0.0.1, Port " + port + ", Pfad /health", UrlProbeDialog.StepDetail(refused.Steps[0]), "the parse step in German");
                AssertEqual("127.0.0.1 ist eine IP-Adresse; keine Auflösung nötig", UrlProbeDialog.StepDetail(refused.Steps[1]), "the DNS step in German");
                AssertTrue(UrlProbeDialog.SummaryText(refused).Contains("abgelehnt", StringComparison.Ordinal), "the refusal in German: " + UrlProbeDialog.SummaryText(refused));

                DateTime start = new DateTime(2026, 12, 19, 13, 0, 0, DateTimeKind.Utc);
                StatusStripPart part = new StatusStripPart { State = Armada.Core.Enums.HarborLinkSegmentStateEnum.Connected, StartUtc = start, EndUtc = start.AddMinutes(185) };
                string tip = HarborChartText.StripTooltip(part);
                AssertTrue(tip.StartsWith("Verbunden\n", StringComparison.Ordinal) && tip.EndsWith("3 Std. 5 Min.", StringComparison.Ordinal), "link hover text in German: " + tip);
                AssertEqual("17,7 %", HarborChartText.Percent(17.66), "a German percentage");
                AssertEqual("4,2 s", HarborChartText.Duration(4200), "German seconds");
                AssertEqual("1,5K", HarborChartText.Tokens(1500), "German tokens");

                BucketChartModel jobs = new BucketChartModel { Title = "Jobs over time", RangeName = "last 24 hours", Kind = BucketChartKindEnum.StackedBar, BucketMinutes = 30, BucketStartsUtc = new List<DateTime> { start } };
                jobs.Series.Add(new ChartSeriesData("missionsFinished", "Missions finished", ChartColorEnum.Success, new List<double?> { 3 }));
                jobs.Series.Add(new ChartSeriesData("missionsFailed", "Missions failed", ChartColorEnum.Danger, new List<double?> { 1 }));
                string bucket = HarborChartText.BucketTooltip(jobs, 0);
                AssertTrue(bucket.Contains("Missionen abgeschlossen: 3", StringComparison.Ordinal) && bucket.Contains("Gesamt: 4", StringComparison.Ordinal), "bucket hover text in German: " + bucket);
                string summary = HarborChartText.BucketSummary(jobs);
                AssertTrue(summary.StartsWith("Jobs im Zeitverlauf, letzte 24 Stunden: ", StringComparison.Ordinal), "chart summary in German: " + summary);
                ChartReferenceLine max = new ChartReferenceLine(4, "Max slots (4)", ChartColorEnum.Danger);
                AssertEqual("Max. Slots (4)", HarborChartText.ReferenceLabel(max), "reference line in German");

                HarborEmployeeMetrics others = new HarborEmployeeMetrics { EmployeeName = "Others", IsOther = true, EmployeeCount = 3, FirstOutputCount = 2 };
                string[] cells = HarborChartText.EmployeeCells(others);
                AssertEqual("Andere (3)", cells[0], "the others row in German");
                AssertEqual("Nicht gemessen", cells[6], "no median in German");
                AssertEqual("Zu wenige (2)", cells[7], "too few in German");

                ServerMessage? notice = HarborMetricsFeed.WordsFor(HarborMetricsLoadStateEnum.Offline, "hbr_1", 0, false);
                AssertEqual("Der Admiral ist nicht erreichbar. Die Diagramme werden wieder geladen, sobald er zurück ist.", HarborText.Say(notice), "a metrics notice in German");
                HarborCapability missing = new HarborCapability { Name = "ClaudeCode", Available = false, Detail = "'claude' was not found on PATH" };
                AssertEqual("'claude' wurde im PATH nicht gefunden", HarborText.Say(HarborRuntimeDetector.DetailMessage(missing)), "a missing runtime in German");
                HarborCapability other = new HarborCapability { Name = "ClaudeCode", Available = false, Detail = "'/usr/bin/claude' is not the ClaudeCode CLI" };
                AssertEqual("'/usr/bin/claude' ist nicht die ClaudeCode-CLI", HarborText.Say(HarborRuntimeDetector.DetailMessage(other)), "another program in German");
                LocalAdmiralInfo remote = LocalAdmiralInfo.ResolveAsync("ws://admiral.example.invalid:17999", System.IO.Path.GetTempPath()).GetAwaiter().GetResult();
                AssertEqual("Der Admiral läuft auf einem anderen Rechner; nutzen Sie das Dashboard für seine Einstellungen und Logs.", HarborText.Say(remote.ReasonMessage), "the remote Admiral in German");

                HarborText.Apply("ja");
                AssertEqual("3 分 5 秒", HarborChartText.Duration(185000), "Japanese minutes and seconds");
                string japanese = UrlProbeDialog.SummaryText(scheme);
                AssertTrue(japanese.EndsWith("\u3002", StringComparison.Ordinal) && !japanese.Contains("cannot", StringComparison.Ordinal), "a Japanese sentence ends with a Japanese full stop: " + japanese);
                AssertTrue(HarborChartText.StripTooltip(part).StartsWith(HarborText.T("Connected") + "\n12月19日(", StringComparison.Ordinal) || HarborChartText.StripTooltip(part).Contains("12月19日(", StringComparison.Ordinal), "Japanese date: " + HarborChartText.StripTooltip(part));
            }
            finally
            {
                HarborText.Apply("en");
            }
        }

        private static int FreePort()
        {
            System.Net.Sockets.TcpListener listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            listener.Start();
            int port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }
    }
}
