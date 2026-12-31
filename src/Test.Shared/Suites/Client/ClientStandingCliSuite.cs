namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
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
                Case("worker", "Orders and triggers take --work-employee and --work-duty, and show who does the work", WorkerAsync),
                Case("tried", "Trying a trigger shows the text the employee would read and that nothing started", TriedAsync),
                Case("one_time", "A one-time wake is set, listed, shown and cancelled, and an employee says what wakes it", OneTimeAsync),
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
            using HelmStubServer bridge = new HelmStubServer(stub);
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
            using HelmStubServer bridge = new HelmStubServer(TuiStandingFixtures.Empty());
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
            using HelmStubServer bridge = new HelmStubServer(TuiStandingFixtures.Server());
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

        private static async Task WorkerAsync()
        {
            StubHttpHandler stub = TuiStandingFixtures.Server();
            stub.Page("/api/v1/employees/enumerate", TuiStandingFixtures.List(TuiStandingFixtures.Ada(), TuiStandingFixtures.DevOps()));
            StandingOrder order = TuiStandingFixtures.Order();
            order.Definition.WorkEmployeeId = "emp_ops";
            order.Definition.WorkDuty = DutyEnum.Operate;
            stub.Json("POST", "/api/v1/standing-orders", ArmadaJson.Serialize(order));
            stub.Json("GET", "/api/v1/standing-orders/sor_1", ArmadaJson.Serialize(TuiStandingFixtures.Detail(order, new List<Wake>())));
            Trigger trigger = TuiStandingFixtures.Trigger();
            trigger.WorkDuty = DutyEnum.Operate;
            stub.Json("POST", "/api/v1/triggers", ArmadaJson.Serialize(new TriggerWriteResult { Trigger = trigger }));
            using HelmStubServer bridge = new HelmStubServer(stub);
            HelmCliRun made = await bridge.RunAsync("order-worker", "order", "create", "--employee", "Ada", "--objective", "Build the image", "--vessel", "vsl_web", "--work-employee", "DevOps Engineer", "--work-duty", "Operate").ConfigureAwait(false);
            AssertEqual(0, made.ExitCode, made.StandardError + made.Output);
            StandingOrderRequest sent = stub.LastBody<StandingOrderRequest>("POST", "/api/v1/standing-orders");
            AssertEqual("DevOps Engineer", sent.WorkEmployee);
            AssertEqual(DutyEnum.Operate, sent.WorkDuty);
            AssertEqual("Ada", sent.EmployeeId, "who keeps it is separate");
            AssertNull(sent.Pipeline);
            AssertContains("Work done by: DevOps Engineer, duty Operate", Flat(await bridge.FitsAsync("order-shown", "order", "show", "sor_1").ConfigureAwait(false)));
            HelmCliRun fires = await bridge.RunAsync("trigger-worker", "trigger", "create", "--name", "Images", "--kind", "Webhook", "--target", "Pipeline", "--employee", "Ada", "--vessel", "vsl_web", "--work-duty", "Operate").ConfigureAwait(false);
            AssertEqual(0, fires.ExitCode, fires.StandardError + fires.Output);
            AssertEqual(DutyEnum.Operate, stub.LastBody<TriggerWriteRequest>("POST", "/api/v1/triggers").WorkDuty);
            AssertContains("Work done by: whoever holds the duty Operate", Flat(fires.Output + fires.StandardOutput));
        }

        private static async Task TriedAsync()
        {
            using HelmStubServer bridge = new HelmStubServer(TuiStandingFixtures.Server());
            string tried = await bridge.FitsAsync("tried", "trigger", "test", "trg_1").ConfigureAwait(false);
            AssertContains("What the employee would read", tried);
            AssertContains("[end of outside text]", tried);
            AssertContains("Nothing was started", tried);
        }

        private static async Task OneTimeAsync()
        {
            StubHttpHandler stub = TuiStandingFixtures.Server();
            Wake waiting = TuiStandingFixtures.Waiting(DateTime.UtcNow.AddHours(2));
            stub.Json("POST", "/api/v1/wakes", ArmadaJson.Serialize(waiting));
            stub.Json("POST", "/api/v1/wakes/wak_once/cancel", ArmadaJson.Serialize(waiting));
            stub.Json("GET", "/api/v1/wakes/wak_once", ArmadaJson.Serialize(waiting));
            stub.Page("/api/v1/wakes/enumerate", TuiStandingFixtures.List(waiting));
            stub.Json("POST", TuiStandingFixtures.Employee + "/authority/preview", "{\"Lines\":[],\"NotCovered\":[]}");
            stub.Json("GET", TuiStandingFixtures.Employee + "/track-record", "{}");
            using HelmStubServer bridge = new HelmStubServer(stub);
            AssertContains("armada wake cancel wak_once", Flat(await bridge.FitsAsync("wake-schedule", "wake", "schedule", "Ada", "Check release 4.", "--after", "2h").ConfigureAwait(false)));
            AssertEqual(120, stub.LastBody<ScheduleWakeRequest>("POST", "/api/v1/wakes").AfterMinutes);
            AssertContains("Waiting", await bridge.FitsAsync("wake-waiting", "wake", "list").ConfigureAwait(false));
            AssertContains("Check release 4.", Flat(await bridge.FitsAsync("wake-once", "wake", "show", "wak_once").ConfigureAwait(false)));
            await bridge.FitsAsync("wake-cancel", "wake", "cancel", "wak_once", "--yes").ConfigureAwait(false);
            AssertEqual(1, stub.CountFor("POST", "/api/v1/wakes/wak_once/cancel"));
            string shown = Flat(await bridge.FitsAsync("employee-wakes", "employee", "show", "emp_ada").ConfigureAwait(false));
            AssertContains("Nothing wakes it. It works only when somebody asks.", shown);
            AssertContains("Standing orders: 1 not started. See them with: armada order list --employee emp_ada", shown);
        }

        private static async Task RefusedAsync()
        {
            StubHttpHandler stub = TuiStandingFixtures.Server();
            stub.Json("POST", "/api/v1/standing-orders", "{\"Error\":\"IntervalTooShort\",\"Message\":\"It may wake at most every 5 minutes, and you asked for 1 min.\"}", HttpStatusCode.BadRequest);
            using HelmStubServer bridge = new HelmStubServer(stub);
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
    }
}
