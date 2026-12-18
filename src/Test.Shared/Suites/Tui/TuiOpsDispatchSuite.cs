namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Tui.Screens;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Dispatch (W3.5) against a stubbed client: pre-fill from a handoff with its banner, pipeline step captain
    /// assignments seeded from employee defaults, validation, the createVoyage body, the toast, and the delayed
    /// navigation to the voyage.
    /// </summary>
    public sealed class TuiOpsDispatchSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Ops.Dispatch";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "prefill_and_dispatch", "A backlog handoff pre-fills the form; Ctrl+S creates the voyage with the pipeline and step captains", () =>
            {
                StubHttpHandler stub = Stub();
                stub.Json("POST", "/api/v1/voyages", "{\"Id\":\"vyg_9\",\"Title\":\"My voyage\"}");
                string playbooks = Uri.EscapeDataString("[{\"PlaybookId\":\"pbk_1\",\"DeliveryMode\":\"AttachIntoWorktree\"}]");
                using (TuiTestHost host = TuiCase.SignedIn(150, 55, "/dispatch?from=objective&vesselId=vsl_demo&prompt=Fix%20it&voyageTitle=My%20voyage&pipelineName=Reviewed&playbooks=" + playbooks, stub))
                {
                    AssertTrue(host.WaitForText("Prefilled from a backlog item. Review the scoped draft below and dispatch when ready."), "banner\n" + host.Screen());
                    DispatchScreen screen = (DispatchScreen)((HubScreen)host.Tui.Shell.Screen!).Content;
                    AssertTrue(host.PumpUntil(() => screen.Vessel.Value == "vsl_demo" && screen.Pipeline.Value == "Reviewed"), "vessel and pipeline pre-filled");
                    AssertTrue(host.PumpUntil(() => screen.StepCaptains.ContainsKey("Judge")), "pipeline steps");
                    AssertTrue(host.WaitForText("Worker: Preferred Captain"), "step rows\n" + host.Screen());
                    AssertEqual("cpt_1", screen.StepCaptains["Worker"].Value, "employee default captain seeded");
                    TuiCase.Contains(host.Screen(), "style.md (Attach Into Worktree)", "playbooks pre-filled");
                    TuiCase.Contains(host.Screen(), "Vessel Readiness", "readiness");
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/voyages") == 1), "create voyage");
                    StubRequest create = stub.Last("POST", "/api/v1/voyages");
                    Armada.Client.Models.VoyageCreateRequest voyage = create.BodyAs<Armada.Client.Models.VoyageCreateRequest>();
                    AssertEqual("My voyage", voyage.Title, "voyage title: " + create.Body);
                    AssertEqual("Reviewed", voyage.Pipeline, "voyage pipeline: " + create.Body);
                    AssertTrue(voyage.Missions.Any(m => (m.Title == "Fix it" || m.Description == "Fix it") && m.Priority == 100), "mission from the prompt at priority 100: " + create.Body);
                    AssertTrue(voyage.CaptainAssignments != null && voyage.CaptainAssignments.Any(a => a.EmployeeName == "Worker"), "worker step captain: " + create.Body);
                    AssertTrue(voyage.SelectedPlaybooks != null && voyage.SelectedPlaybooks.Any(p => p.PlaybookId == "pbk_1"), "playbook: " + create.Body);
                    AssertFalse(JsonShape.HasPropertyAnywhere(create.Body, "CaptainTarget"), "Default routing sends no captain target: " + create.Body);
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Notifications.ActiveToasts().Any(t => t.Severity == NotificationSeverityEnum.Success && t.Text.Contains("Dispatched voyage with 2 pipeline stages"))), "toast");
                    AssertTrue(host.PumpUntil(() => host.Tui.Context.Router.Current!.Path == "/voyages/vyg_9", 4000), "navigates to the voyage");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "validation_and_failure", "Dispatch needs a description and a vessel; a failure shows the dashboard's message", () =>
            {
                StubHttpHandler stub = Stub();
                stub.On("POST", "/api/v1/voyages", b => StubHttpHandler.Response(System.Net.HttpStatusCode.BadRequest, "{\"Error\":\"BadRequest\",\"Message\":\"Vessel is busy\"}"));
                using (TuiTestHost host = TuiCase.SignedIn(150, 55, "/dispatch", stub))
                {
                    AssertTrue(host.WaitForText("Describe the work you want Armada to dispatch"), "subtitle\n" + host.Screen());
                    DispatchScreen screen = (DispatchScreen)((HubScreen)host.Tui.Shell.Screen!).Content;
                    TuiCase.Contains(host.Screen(), "All steps: Preferred Captain", "inherited pipeline has one row");
                    host.Press("ctrl+s");
                    AssertTrue(host.WaitForText("Describe what you need done."), "description required");
                    screen.Description.Text = "Add tests";
                    host.Press("ctrl+s");
                    AssertTrue(host.WaitForText("Please select a vessel."), "vessel required\n" + host.Screen());
                    AssertTrue(host.PumpUntil(() => screen.Vessel.Options.Count > 0), "vessels loaded");
                    screen.Vessel.Choose(screen.Vessel.Options.First(o => o.Value == "vsl_demo"));
                    screen.StepTiers["*"].Choose(screen.StepTiers["*"].Options.First(o => o.Value == "Premium"));
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => stub.CountFor("POST", "/api/v1/voyages") == 1), "create voyage");
                    Armada.Client.Models.VoyageCreateRequest failed = stub.Last("POST", "/api/v1/voyages").BodyAs<Armada.Client.Models.VoyageCreateRequest>();
                    AssertTrue(failed.CaptainAssignments != null && failed.CaptainAssignments.Any(a => a.EmployeeName == "*" && a.FallbackTier == Armada.Core.Enums.CaptainTierEnum.Premium), "wildcard assignment with fallback tier");
                    AssertTrue(host.WaitForText("Failed: Vessel is busy"), "failure message\n" + host.Screen());
                }
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI dispatch", cases: cases);
        }

        internal static StubHttpHandler Stub()
        {
            StubHttpHandler stub = TuiFixtures.SignedInServer();
            stub.Json("GET", "/api/v1/vessels", "{\"Success\":true,\"Objects\":[{\"Id\":\"vsl_demo\",\"Name\":\"DemoRepo\",\"FleetId\":\"flt_1\",\"DefaultBranch\":\"main\"}],\"TotalRecords\":1}");
            stub.Json("GET", "/api/v1/captains", "{\"Success\":true,\"Objects\":[{\"Id\":\"cpt_1\",\"Name\":\"claude-1\",\"Runtime\":\"ClaudeCode\",\"State\":\"Idle\"},{\"Id\":\"cpt_2\",\"Name\":\"busy-1\",\"Runtime\":\"Codex\",\"State\":\"Working\"}],\"TotalRecords\":2}");
            stub.Json("GET", "/api/v1/fleets", "{\"Success\":true,\"Objects\":[{\"Id\":\"flt_1\",\"Name\":\"Main\"}],\"TotalRecords\":1}");
            stub.Json("GET", "/api/v1/pipelines", "{\"Success\":true,\"Objects\":[{\"Id\":\"ppl_r\",\"Name\":\"Reviewed\",\"Stages\":[{\"Id\":\"s1\",\"Order\":1,\"EmployeeName\":\"Worker\"},{\"Id\":\"s2\",\"Order\":2,\"EmployeeName\":\"Judge\"}]}],\"TotalRecords\":1}");
            stub.Json("POST", "/api/v1/employees/enumerate", "{\"Success\":true,\"Objects\":[{\"Id\":\"emp_w\",\"Name\":\"Worker\",\"PromptTemplateName\":\"w\",\"DefaultCaptainId\":\"cpt_1\"}],\"TotalRecords\":1}");
            stub.Json("GET", "/api/v1/playbooks", "{\"Success\":true,\"Objects\":[{\"Id\":\"pbk_1\",\"FileName\":\"style.md\",\"Content\":\"x\",\"Active\":true}],\"TotalRecords\":1}");
            stub.Json("GET", "/api/v1/vessels/vsl_demo/readiness", "{\"VesselId\":\"vsl_demo\",\"HasWorkingDirectory\":true,\"HasRepositoryContext\":true,\"AvailableCheckTypes\":[\"Build\"],\"Issues\":[],\"ErrorCount\":0,\"WarningCount\":0}");
            stub.Json("GET", "/api/v1/voyages/vyg_9", "{\"Id\":\"vyg_9\",\"Title\":\"Event title\"}");
            return stub;
        }
    }
}
