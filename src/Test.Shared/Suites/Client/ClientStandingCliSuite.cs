namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Phase 5 CLI commands as a person reads them in a terminal of 80 columns (AG-5.31): with data, empty, long and
    /// refused. Output is written to ARMADA_TUI_UX_DIR when it is set.
    /// </summary>
    public sealed class ClientStandingCliSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.StandingCli";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(Suite, "CLI standing orders, wakes, triggers and reports", new List<TestCaseDescriptor>
            {
                Case("lists", "Every list fits 80 columns, keeps each ID whole and says order titles, not IDs", ListsAsync),
                Case("empty", "An empty list says so and how to fill it", EmptyAsync),
                Case("records", "A wake, a trigger and a brief read as text, and each counted figure says where its records are", RecordsAsync),
                Case("tried", "Trying a trigger shows the text the employee would read and that nothing started", TriedAsync),
                Case("refused", "A refusal prints the server's words and fails", RefusedAsync)
            });
        }

        private static async Task ListsAsync()
        {
            const string OrderId = "sor_mwe83s6ol4katy2mgcbx0001";
            StubHttpHandler stub = TuiStandingFixtures.Server();
            StandingOrder order = TuiStandingFixtures.Order();
            order.Id = OrderId;
            order.Definition.Title = "Watch the nightly build of the storefront and the warehouse, and say which change broke it";
            stub.Page("/api/v1/standing-orders/enumerate", TuiStandingFixtures.List(order));
            List<Wake> wakes = TuiStandingFixtures.Night();
            for (int i = 0; i < wakes.Count; i++)
            {
                wakes[i].Id = "wak_mwe83s6ol4katy2mgcbx000" + i;
                wakes[i].StandingOrderId = OrderId;
            }

            stub.Page("/api/v1/wakes/enumerate", TuiStandingFixtures.List(wakes.ToArray()));
            using Bridge bridge = new Bridge(stub);
            string orders = await bridge.FitsAsync("orders", "order", "list").ConfigureAwait(false);
            AssertContains(OrderId, orders);
            string nights = await bridge.FitsAsync("wakes", "wake", "list").ConfigureAwait(false);
            foreach (Wake wake in wakes) AssertContains(wake.Id, nights);
            AssertContains("Watch the", nights);
            AssertFalse(nights.Contains(OrderId, StringComparison.Ordinal), "the order is named, not numbered\n" + nights);
            AssertContains("trg_1", await bridge.FitsAsync("triggers", "trigger", "list").ConfigureAwait(false));
            string fires = await bridge.FitsAsync("fires", "trigger", "fires", "trg_1").ConfigureAwait(false);
            AssertContains("obj_7", fires);
            AssertContains("Make a new signing secret", Flat(fires));
            AssertContains("rpt_1", await bridge.FitsAsync("reports", "report", "list").ConfigureAwait(false));
            AssertContains("eii_3", await bridge.FitsAsync("incoming", "employee", "inbox", "emp_ada").ConfigureAwait(false));
            AssertContains("(untrusted)", await bridge.FitsAsync("memory", "employee", "memory", "list", "emp_ada").ConfigureAwait(false));
            AssertContains("nep_1", await bridge.FitsAsync("endpoints", "notify", "list").ConfigureAwait(false));
            await bridge.FitsAsync("order", "order", "show", "sor_1").ConfigureAwait(false);
        }

        private static async Task EmptyAsync()
        {
            using Bridge bridge = new Bridge(TuiStandingFixtures.Empty());
            AssertContains("armada order create", Flat(await bridge.FitsAsync("empty-orders", "order", "list").ConfigureAwait(false)));
            AssertContains("armada order wake", Flat(await bridge.FitsAsync("empty-wakes", "wake", "list").ConfigureAwait(false)));
            AssertContains("armada trigger create", Flat(await bridge.FitsAsync("empty-triggers", "trigger", "list").ConfigureAwait(false)));
            AssertContains("armada trigger test", Flat(await bridge.FitsAsync("empty-fires", "trigger", "fires", "trg_1").ConfigureAwait(false)));
            AssertContains("root executive", Flat(await bridge.FitsAsync("empty-reports", "report", "list").ConfigureAwait(false)));
            AssertContains("Leave out the filters", Flat(await bridge.FitsAsync("empty-reports-filtered", "report", "list", "--kind", "Brief").ConfigureAwait(false)));
            AssertContains("armada employee memory add", Flat(await bridge.FitsAsync("empty-memory", "employee", "memory", "list", "emp_ada").ConfigureAwait(false)));
            AssertContains("armada notify add", Flat(await bridge.FitsAsync("empty-endpoints", "notify", "list").ConfigureAwait(false)));
        }

        private static async Task RecordsAsync()
        {
            using Bridge bridge = new Bridge(TuiStandingFixtures.Server());
            string wake = await bridge.FitsAsync("wake", "wake", "show", "wak_2").ConfigureAwait(false);
            AssertContains("Nightly build", wake);
            AssertContains("It had waited 15m", wake);
            string trigger = await bridge.FitsAsync("trigger", "trigger", "show", "trg_1").ConfigureAwait(false);
            AssertContains("Ada", trigger);
            HelmCliRun brief = await bridge.RunAsync("brief", "brief", "show").ConfigureAwait(false);
            AssertEqual(0, brief.ExitCode, brief.StandardError);
            AssertContains("/dashboard/inbox?tier=Decision", brief.Output);
            AssertContains("81.5 % (reported)", brief.Output);
        }

        private static async Task TriedAsync()
        {
            using Bridge bridge = new Bridge(TuiStandingFixtures.Server());
            string tried = await bridge.FitsAsync("tried", "trigger", "test", "trg_1").ConfigureAwait(false);
            AssertContains("What the employee would read", tried);
            AssertContains("[end of outside text]", tried);
            AssertContains("Nothing was started", tried);
        }

        private static async Task RefusedAsync()
        {
            StubHttpHandler stub = TuiStandingFixtures.Server();
            stub.Json("POST", "/api/v1/standing-orders", "{\"Error\":\"IntervalTooShort\",\"Message\":\"It may wake at most every 5 minutes, and you asked for 1 min.\"}", HttpStatusCode.BadRequest);
            using Bridge bridge = new Bridge(stub);
            HelmCliRun run = await bridge.RunAsync("refused", "order", "create", "--employee", "Ada", "--objective", "Watch", "--min-minutes", "1").ConfigureAwait(false);
            AssertTrue(run.ExitCode != 0, "it fails");
            AssertContains("at most every 5 minutes", Flat(run.StandardError + run.Output));
        }

        private static TestCaseDescriptor Case(string id, string name, Func<Task> body)
        {
            return new TestCaseDescriptor(Suite, id, name, _ => body(), tags: new[] { TestTags.Positive });
        }

        private static string Flat(string text)
        {
            return String.Join(" ", text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        }

        /// <summary>
        /// The stubbed server behind a real port, for a CLI that opens its own connection.
        /// </summary>
        private sealed class Bridge : IDisposable
        {
            private readonly HttpListener _Listener;
            private readonly HttpMessageInvoker _Stub;
            private readonly string _Url;

            public Bridge(StubHttpHandler stub)
            {
                stub.Json("GET", "/api/v1/status/health", "{\"Status\":\"healthy\"}");
                _Stub = new HttpMessageInvoker(stub);
                _Listener = TestPorts.StartHttpListener(p => new[] { "http://127.0.0.1:" + p + "/" }, out int port);
                _Url = "http://127.0.0.1:" + port;
                _ = Task.Run(ServeAsync);
            }

            public async Task<HelmCliRun> RunAsync(string name, params string[] args)
            {
                HelmCliRun run = await HelmCliHarness.RunHandledAsync(args.Concat(new[] { "--server", _Url, "--token", "stub" }).ToArray()).ConfigureAwait(false);
                string? folder = Environment.GetEnvironmentVariable("ARMADA_TUI_UX_DIR");
                if (!String.IsNullOrEmpty(folder)) await File.WriteAllTextAsync(Path.Combine(folder, "cli-" + name + ".txt"), run.Output + run.StandardOutput + run.StandardError).ConfigureAwait(false);
                return run;
            }

            // Runs a command that must succeed and stay within 80 columns.
            public async Task<string> FitsAsync(string name, params string[] args)
            {
                HelmCliRun run = await RunAsync(name, args).ConfigureAwait(false);
                AssertEqual(0, run.ExitCode, name + ": " + run.StandardError + run.Output);
                foreach (string line in run.Output.Split('\n')) AssertTrue(line.TrimEnd().Length <= 80, name + ": over 80 columns: " + line);
                return run.Output;
            }

            public void Dispose()
            {
                _Listener.Close();
                _Stub.Dispose();
            }

            private async Task ServeAsync()
            {
                while (true)
                {
                    HttpListenerContext context;
                    try
                    {
                        context = await _Listener.GetContextAsync().ConfigureAwait(false);
                    }
                    catch (Exception e) when (e is HttpListenerException || e is ObjectDisposedException || e is InvalidOperationException)
                    {
                        return;
                    }

                    using HttpRequestMessage request = new HttpRequestMessage(new HttpMethod(context.Request.HttpMethod), context.Request.Url);
                    using StreamReader reader = new StreamReader(context.Request.InputStream, Encoding.UTF8);
                    request.Content = new StringContent(await reader.ReadToEndAsync().ConfigureAwait(false), Encoding.UTF8, "application/json");
                    using HttpResponseMessage response = await _Stub.SendAsync(request, CancellationToken.None).ConfigureAwait(false);
                    byte[] body = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                    context.Response.StatusCode = (int)response.StatusCode;
                    context.Response.ContentType = "application/json";
                    await context.Response.OutputStream.WriteAsync(body).ConfigureAwait(false);
                    context.Response.Close();
                }
            }
        }
    }
}
