namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Activity;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Tasks tab and a task's page (AG-4.27): who asked what, where it stands in words, its steps, and cancelling after a confirmation.
    /// </summary>
    public sealed class TuiAgentTasksSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.AgentTasks";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "list_and_filters", "The list shows employee and caller by name and sends the filters", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/activity?source=tasks&lineage=lin_1");
                AssertTrue(host.WaitForText("Compare the two proposals"), "listed\n" + host.Screen());
                AssertTrue(host.PumpUntil(() => host.Screen().Contains("Researcher", StringComparison.Ordinal)), "employee by name");
                TuiCase.Contains(host.Screen(), "A peer", "caller");
                AssertEqual("lin_1", stub.LastBody<AgentTaskEnumerateRequest>("POST", "/api/v1/agent-tasks/enumerate").LineageId, "from the address");
                AgentTasksScreen screen = TuiEntityFixtures.Screen<AgentTasksScreen>(host);
                screen.EmployeeFilter.Value = "researcher";
                screen.KindFilter.Choose(screen.KindFilter.Options.First(o => o.Value == "Question"));
                screen.StateFilter.Choose(screen.StateFilter.Options.First(o => o.Value == "AuthRequired"));
                // Each change starts a load on the thread pool and cancels the one before. A cancelled load can still reach the
                // stub after the newest one, so the newest request is looked for among all of them, not as the last.
                Func<AgentTaskEnumerateRequest?> filtered = () => stub.BodiesFor<AgentTaskEnumerateRequest>("POST", "/api/v1/agent-tasks/enumerate").LastOrDefault(b => b.Status == "AuthRequired" && b.Kind == AgentTaskKindEnum.Question);
                TuiEntityFixtures.WaitFor(host, () => filtered() != null, "filtered", 30000);
                AgentTaskEnumerateRequest sent = filtered()!;
                AssertEqual("emp_open", sent.EmployeeId, "a name becomes the id");
                AssertEqual("lin_1", sent.LineageId, "the lineage stays");
            }));

            cases.Add(TuiCase.Sync(Suite, "page", "A task's page links what it belongs to, and its history opens an artifact in full", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(TuiOutsideFixtures.Server(), "/agent-tasks/tsk_1");
                AssertTrue(host.WaitForText("Say which one costs less."), "instructions\n" + host.Screen());
                foreach (string shown in new[] { "Working", "Cost table", "lin_1", "vyg_1", "msn_1" }) TuiCase.Contains(host.Screen(), shown, shown);
                AgentTaskScreen screen = TuiEntityFixtures.Screen<AgentTaskScreen>(host);
                AssertFalse(screen.VisibleActions().Contains("Open Needs You"), "nothing waits for a person");
                screen.ShowPanel("history");
                host.Pump();
                AssertEqual("tev_1,tev_2,tev_3", String.Join(",", screen.Steps.Rows.Select(r => r.Id)), "oldest first");
                screen.Read(screen.Steps.Rows.Last());
                AssertTrue(host.WaitForText("rows"), "the artifact\n" + host.Screen());
            }));

            cases.Add(TuiCase.Sync(Suite, "waits_for_approval", "A task that waits for approval says who decides and leads to Needs You", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                stub.Json("GET", "/api/v1/agent-tasks/tsk_1", ArmadaJson.Serialize(TuiOutsideFixtures.Detail(AgentTaskStateEnum.AuthRequired)));
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/agent-tasks/tsk_1");
                AssertTrue(host.WaitForText("The caller cannot approve this."), "who decides\n" + host.Screen());
                host.Press("n");
                AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen?.GetType().Name == "InboxScreen"), "Needs You opens");
            }));

            cases.Add(TuiCase.Sync(Suite, "cancel_confirms_first", "Cancelling asks first and says what else stops; a task that ended offers no cancelling", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                using (TuiTestHost host = TuiEntityFixtures.Open(stub, "/agent-tasks/tsk_1"))
                {
                    AssertTrue(host.WaitForText("Say which one costs less."), "loaded");
                    host.Press("X");
                    AssertTrue(host.WaitForText("Cancel this task?"), "confirmation\n" + host.Screen());
                    TuiCase.Contains(TuiOutsideFixtures.Flat(host), "Its voyage and the missions of it that still run are cancelled too.", "what else");
                    AssertEqual(0, stub.CountFor("POST", "/api/v1/agent-tasks/tsk_1/cancel"), "nothing yet");
                    host.Press("y");
                    TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/agent-tasks/tsk_1/cancel") == 1, "cancelled");
                }

                stub.Json("GET", "/api/v1/agent-tasks/tsk_1", ArmadaJson.Serialize(TuiOutsideFixtures.Detail(AgentTaskStateEnum.Completed)));
                using (TuiTestHost host = TuiEntityFixtures.Open(stub, "/agent-tasks/tsk_1"))
                {
                    AssertTrue(host.WaitForText("Completed"), "ended\n" + host.Screen());
                    AssertFalse(TuiEntityFixtures.Screen<AgentTaskScreen>(host).VisibleActions().Contains("Cancel Task"), "nothing to cancel");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "failure_and_empty", "A list that cannot be read says so; an empty one says where tasks come from", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                stub.Json("POST", "/api/v1/agent-tasks/enumerate", "{\"Error\":\"Busy\",\"Message\":\"The store is busy.\"}", HttpStatusCode.InternalServerError);
                using (TuiTestHost host = TuiEntityFixtures.Open(stub, "/activity?source=tasks")) AssertTrue(host.WaitForText("The store is busy."), "why\n" + host.Screen());
                stub.Page("/api/v1/agent-tasks/enumerate", "[]");
                using (TuiTestHost host = TuiEntityFixtures.Open(stub, "/activity?source=tasks")) AssertTrue(host.WaitForText("No task here yet."), "empty\n" + host.Screen());
            }, TestTags.Negative));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI agent tasks", cases: cases);
        }
    }
}
