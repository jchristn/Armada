namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Configuration;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Adding an agent that runs somewhere else, accepting an announced one and its changed card (AG-4.27): where Armada connects and what leaves it is shown first.
    /// </summary>
    public sealed class TuiRemoteEmployeesSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.RemoteEmployees";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "add_confirms_first", "Adding says what Armada connects to, what leaves, who can use it and what it does; nothing is sent before yes", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=directory");
                AssertTrue(host.WaitForText("Researcher"), "loaded");
                host.Press("n");
                FormModal form = TuiOutsideFixtures.Form(host);
                SelectField<string> secret = TuiOutsideFixtures.Field<SelectField<string>>(form, "Credential");
                AssertTrue(host.PumpUntil(() => secret.Options.Count == 2), "secrets read");
                SelectField<string> manager = TuiOutsideFixtures.Field<SelectField<string>>(form, "Reports to");
                AssertTrue(host.PumpUntil(() => manager.Options.Count == 3), "managers read");
                AssertFalse(manager.Options.Any(o => o.Value == "emp_remote"), "an agent elsewhere manages nobody");
                AssertFalse(TuiOutsideFixtures.Field<MultiSelectField<DutyEnum>>(form, "Duties").Options.Any(o => o.Value == DutyEnum.Build), "it changes no repository");
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Enter the agent's address, starting with https:// or http://."), "an address is needed");
                TuiOutsideFixtures.Field<InputField>(form, "Address").Value = TuiOutsideFixtures.RemoteAddress;
                secret.Choose(secret.Options.First(o => o.Value == "sec_1"));
                manager.Choose(manager.Options.First(o => o.Value == "emp_open"));
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("Add this remote employee?"), "confirmation\n" + host.Screen());
                string frame = TuiOutsideFixtures.Flat(host);
                TuiCase.Contains(frame, "Armada connects to " + TuiOutsideFixtures.RemoteAddress + " now", "where");
                TuiCase.Contains(frame, "the secret partner-token as its credential. No other secret is sent.", "what leaves");
                TuiCase.Contains(frame, "Who can give it work: you and other people here.", "by whom");
                TuiCase.Contains(frame, "Reports to: Researcher", "manager");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/remote-employees"), "nothing sent before yes");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/remote-employees") == 1, "sent");
                RemoteEmployeeRequest sent = stub.LastBody<RemoteEmployeeRequest>("POST", "/api/v1/remote-employees");
                AssertEqual(TuiOutsideFixtures.RemoteAddress, sent.Endpoint, "address");
                AssertEqual("sec_1", sent.CredentialSecretId, "credential");
                AssertEqual("emp_open", sent.ParentEmployeeId, "manager");
                AssertNull(sent.Name, "the card names it");
                AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen is EmployeeScreen), "its page opens");
            }));

            cases.Add(TuiCase.Sync(Suite, "add_declined", "No sends nothing", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                using TuiTestHost host = TuiCase.SignedIn(140, 44, "/organization?tab=peers", stub);
                FormModal form = new RemoteEmployeeDialogs(host.Tui.Context).Add();
                host.Pump();
                TuiOutsideFixtures.Field<InputField>(form, "Address").Value = "http://10.0.0.5/agent";
                form.RunSubmit();
                AssertTrue(host.WaitForText("Add this remote employee?"), "confirmation\n" + host.Screen());
                string frame = TuiOutsideFixtures.Flat(host);
                TuiCase.Contains(frame, "The address is http, not https", "unencrypted");
                TuiCase.Contains(frame, "No secret is sent.", "no credential");
                host.Press("n");
                host.SettleRequests();
                AssertEqual(0, stub.CountFor("POST", "/api/v1/remote-employees"), "not sent");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "form_rules", "A password in the address, a tool server without a tool or name, and no duty are refused in the form", () =>
            {
                using TuiTestHost host = TuiCase.SignedIn(140, 44, "/organization?tab=peers", TuiOutsideFixtures.Server());
                FormModal form = new RemoteEmployeeDialogs(host.Tui.Context).Add();
                host.Pump();
                InputField address = TuiOutsideFixtures.Field<InputField>(form, "Address");
                address.Value = "https://me:pass@example.com/agent";
                form.RunSubmit();
                AssertTrue(form.Error!.StartsWith("Leave the user name and password out", StringComparison.Ordinal), "user information");
                address.Value = "https://example.com/mcp";
                AssertFalse(TuiOutsideFixtures.Field<InputField>(form, "Tool to call").Visible, "no tool for A2A");
                SelectField<RemoteProtocolEnum> protocol = TuiOutsideFixtures.Field<SelectField<RemoteProtocolEnum>>(form, "How it is reached");
                protocol.Choose(protocol.Options.First(o => o.Value == RemoteProtocolEnum.Mcp));
                form.RunSubmit();
                AssertEqual("Enter the tool to call.", form.Error, "tool");
                TuiOutsideFixtures.Field<InputField>(form, "Tool to call").Value = "review";
                form.RunSubmit();
                AssertEqual("Enter a name.", form.Error, "a tool server has no card to take a name from");
                TuiOutsideFixtures.Field<InputField>(form, "Name").Value = "Reviewer";
                TuiOutsideFixtures.Field<MultiSelectField<DutyEnum>>(form, "Duties").SetValues(Array.Empty<DutyEnum>());
                form.RunSubmit();
                AssertEqual("Choose at least one duty.", form.Error, "duty");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "page_shows_the_agent", "The page of a remote employee shows its address, state and whether its card's signature verified", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_remote", 160, 60);
                AssertTrue(host.WaitForText("Signed, and the signature is verified."), "signature\n" + host.Screen());
                TuiCase.Contains(host.Screen(), TuiOutsideFixtures.RemoteAddress, "address");
                TuiCase.Contains(host.Screen(), "Available", "state");
                EmployeeScreen screen = TuiEntityFixtures.Screen<EmployeeScreen>(host);
                AssertFalse(screen.VisibleActions().Contains("Accept the changed card"), "nothing to accept");
                AssertFalse(screen.VisibleActions().Contains("Accept into the organization"), "accepted before");
                AssertTrue(screen.RunAction("fetch-card"), "read again");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/remote-employees/emp_remote/refresh") == 1, "read");
                AssertTrue(TuiToasts.WaitForSuccess(host, "The card is unchanged."), "said");
            }));

            cases.Add(TuiCase.Sync(Suite, "send_a_task", "A task is written, sent to the remote employee and opened; an empty one and a refused one stay in the form", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_remote", 80, 24);
                EmployeeScreen screen = TuiEntityFixtures.Screen<EmployeeScreen>(host);
                TuiEntityFixtures.WaitFor(host, () => screen.VisibleActions().Contains("Send a task"), "offered");
                FormModal form = new RemoteEmployeeDialogs(host.Tui.Context).SendTask(TuiOutsideFixtures.Remote());
                AssertTrue(host.WaitForText("Send a task to Partner Reviewer"), "title\n" + host.Screen());
                TuiCase.Contains(TuiOutsideFixtures.Flat(host), "leaves Armada", "says where the text goes");
                form.RunSubmit();
                TuiEntityFixtures.WaitFor(host, () => form.Error == "Write what it should do.", "empty");
                TuiOutsideFixtures.Field<TextAreaField>(form, "What should it do or answer?").Value = "Is it ready?";
                form.RunSubmit();
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/agent-tasks") == 1, "sent");
                AgentTaskCreateRequest sent = stub.LastBody<AgentTaskCreateRequest>("POST", "/api/v1/agent-tasks");
                AssertEqual("emp_remote", sent.Employee);
                AssertEqual("Is it ready?", sent.Text);
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("GET", "/api/v1/agent-tasks/tsk_1") > 0, "the task opens");
            }));

            cases.Add(TuiCase.Sync(Suite, "changed_card_accepted_after_reading", "A changed card lists what changed and is accepted only after yes", () =>
            {
                RemoteEmployee record = TuiOutsideFixtures.RemoteRecord();
                record.Agent.State = RemoteAgentStateEnum.CardChanged;
                record.Agent.PendingCardJson = "{}";
                record.PendingCardHash = "abc";
                record.CardChanges = Enumerable.Range(1, 11).Select(i => "skill " + i + " was added").ToList();
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                stub.Json("GET", "/api/v1/remote-employees/emp_remote", ArmadaJson.Serialize(record));
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_remote", 160, 60);
                AssertTrue(host.WaitForText("skill 11 was added"), "every change on the page\n" + host.Screen());
                AssertTrue(TuiEntityFixtures.Screen<EmployeeScreen>(host).RunAction("accept-card"), "offered");
                AssertTrue(host.WaitForText("Accept the changed Agent Card?"), "confirmation");
                string frame = TuiOutsideFixtures.Flat(host);
                TuiCase.Contains(frame, "The new card: Not signed, so nothing proves who wrote it.", "signature");
                TuiCase.Contains(frame, "And 3 more, on the employee's page.", "long lists are cut");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/remote-employees/emp_remote/accept-card"), "nothing yet");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/remote-employees/emp_remote/accept-card") == 1, "accepted");
                AssertEqual("abc", stub.LastBody<RemoteCardAcceptRequest>("POST", "/api/v1/remote-employees/emp_remote/accept-card").PendingCardHash, "the card that was shown");
            }));

            cases.Add(TuiCase.Sync(Suite, "announced_agent_accepted", "An announced agent is accepted with a manager and duties after a confirmation", () =>
            {
                RemoteEmployee record = TuiOutsideFixtures.RemoteRecord();
                record.Agent.State = RemoteAgentStateEnum.Draft;
                record.Agent.AcceptedUtc = null;
                record.Agent.CredentialSecretId = null;
                record.Agent.AnnouncedByPeerId = "per_1";
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                stub.Json("GET", "/api/v1/remote-employees/emp_remote", ArmadaJson.Serialize(record));
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_remote", 160, 60);
                AssertTrue(host.WaitForText("Waiting to be accepted"), "draft\n" + host.Screen());
                host.Press("a");
                TuiOutsideFixtures.Form(host);
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("Accept this agent as an employee?"), "confirmation\n" + host.Screen());
                TuiCase.Contains(TuiOutsideFixtures.Flat(host), "Partner Reviewer can get work from now on, at " + TuiOutsideFixtures.RemoteAddress, "what changes");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/remote-employees/emp_remote/hire"), "nothing yet");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/remote-employees/emp_remote/hire") == 1, "accepted");
                AssertEqual(DutyEnum.Judge, stub.LastBody<RemoteHireRequest>("POST", "/api/v1/remote-employees/emp_remote/hire").Duties!.Single(), "duties");
            }));

            cases.Add(TuiCase.Sync(Suite, "agent_record_unreadable", "A remote employee whose record cannot be read says why and keeps its page", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                stub.Json("GET", "/api/v1/remote-employees/emp_remote", "{\"Error\":\"Busy\",\"Message\":\"The record is busy.\"}", HttpStatusCode.InternalServerError);
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_remote", 160, 60);
                AssertTrue(host.WaitForText("The record is busy."), "why\n" + host.Screen());
                AssertFalse(TuiEntityFixtures.Screen<EmployeeScreen>(host).VisibleActions().Contains("Read its card again"), "no act on what is unknown");
            }, TestTags.Negative));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI remote employees", cases: cases);
        }
    }
}
