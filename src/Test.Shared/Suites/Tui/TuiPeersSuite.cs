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
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Peers tab and a peer's page (AG-4.27): registering, changing, pausing and removing, each confirmed with the employees it reaches.
    /// </summary>
    public sealed class TuiPeersSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Peers";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "list", "The list says in words what each peer may ask for, and filters by state", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=peers");
                AssertTrue(host.WaitForText("Northwind agents"), "listed\n" + host.Screen());
                AssertTrue(host.WaitForText("Researcher; any with the duty"), "names, not ids\n" + host.Screen());
                PeersScreen screen = TuiEntityFixtures.Screen<PeersScreen>(host);
                AssertNull(stub.LastBody<A2APeerEnumerateRequest>("POST", "/api/v1/a2a/peers/enumerate").State, "removed ones only when asked");
                screen.StateFilter.Choose(screen.StateFilter.Options.First(o => o.Value == "Removed"));
                TuiEntityFixtures.WaitFor(host, () => stub.LastBody<A2APeerEnumerateRequest>("POST", "/api/v1/a2a/peers/enumerate").State == A2APeerStateEnum.Removed, "filtered");
            }));

            cases.Add(TuiCase.Sync(Suite, "register_confirms_then_shows_once", "Registering names who the peer reaches and who stays closed; the credential is shown once, until it is closed", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=peers");
                AssertTrue(host.WaitForText("Northwind agents"), "listed");
                host.Press("n");
                FormModal form = TuiOutsideFixtures.Form(host);
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Enter a name."), "name");
                TuiOutsideFixtures.Field<InputField>(form, "Name").Value = "Contoso agents";
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Choose at least one employee or one duty."), "scope");
                TuiOutsideFixtures.Field<MultiSelectField<string>>(form, "Employees it may ask").SetValues(new[] { "emp_open" });
                TuiOutsideFixtures.Field<MultiSelectField<DutyEnum>>(form, "Or anyone by duty").SetValues(new[] { DutyEnum.Judge });
                InputField hour = TuiOutsideFixtures.Field<InputField>(form, "Tasks an hour");
                hour.Value = "0";
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Tasks an hour is a whole number from 1 to 10000."), "rate: " + form.Error);
                hour.Value = "30";
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("Register this peer?"), "confirmation\n" + host.Screen());
                string frame = TuiOutsideFixtures.Flat(host);
                TuiCase.Contains(frame, "Contoso agents can send tasks to: Researcher", "who it reaches");
                TuiCase.Contains(frame, "closed until you open them to the outside: Partner Reviewer, Reviewer", "who stays closed");
                TuiCase.Contains(frame, "At most 30 tasks an hour, 5 unfinished at once, 500 a day.", "rates");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/a2a/peers"), "nothing sent before yes");
                host.Press("y");
                AssertTrue(host.WaitForText("peer_once_only"), "the credential\n" + host.Screen());
                TuiCase.Contains(TuiOutsideFixtures.Flat(host), "It is not shown again.", "said");
                A2APeerRequest sent = stub.LastBody<A2APeerRequest>("POST", "/api/v1/a2a/peers");
                AssertEqual("Contoso agents", sent.Name, "name");
                AssertEqual(30, sent.TasksPerHour, "rate");
                host.Press("esc");
                AssertTrue(host.PumpUntil(() => host.App.Modals.Top == null), "closed by the person");
                TuiCase.NotContains(host.Screen(), "peer_once_only", "gone");
            }));

            cases.Add(TuiCase.Sync(Suite, "unread_employees_stop_it", "When the employees cannot be read, no form opens that could not say who the peer reaches", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                stub.Json("POST", "/api/v1/employees/enumerate", "{\"Error\":\"Busy\",\"Message\":\"later\"}", HttpStatusCode.InternalServerError);
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=peers");
                AssertTrue(host.WaitForText("Northwind agents"), "listed");
                host.Press("n");
                AssertTrue(host.WaitForText("The list could not be loaded."), "said\n" + host.Screen());
                AssertFalse(host.App.Modals.Top is FormModal, "no form");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "page_and_acts", "A peer's page lists who it reaches now and who is closed; pause and remove ask first", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/peers/per_1");
                AssertTrue(host.WaitForText("In its scope, but closed to the outside"), "closed ones\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "Researcher", "open one");
                host.Press("p");
                AssertTrue(host.WaitForText("Pause this peer?"), "pause");
                AssertEqual(0, stub.CountFor("PUT", "/api/v1/a2a/peers/per_1"), "nothing yet");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("PUT", "/api/v1/a2a/peers/per_1") == 1, "paused");
                AssertEqual(A2APeerStateEnum.Suspended, stub.LastBody<A2APeerRequest>("PUT", "/api/v1/a2a/peers/per_1").State, "state");
                host.SettleRequests();
                host.Press("del");
                AssertTrue(host.WaitForText("Remove this peer?"), "remove\n" + host.Screen());
                TuiCase.Contains(TuiOutsideFixtures.Flat(host), "a removed peer does not come back", "for good");
                host.Press("n");
                host.SettleRequests();
                AssertEqual(0, stub.CountFor("DELETE", "/api/v1/a2a/peers/per_1"), "kept");
                host.Press("del");
                AssertTrue(host.WaitForText("Remove this peer?"), "again");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("DELETE", "/api/v1/a2a/peers/per_1") == 1, "removed");
            }));

            cases.Add(TuiCase.Sync(Suite, "paused_peer_resumes", "Letting a paused peer call again says who it reaches first", () =>
            {
                A2APeer paused = TuiOutsideFixtures.Peer();
                paused.State = A2APeerStateEnum.Suspended;
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                stub.Json("GET", "/api/v1/a2a/peers/per_1", ArmadaJson.Serialize(paused));
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/peers/per_1");
                AssertTrue(host.WaitForText("None while it cannot call."), "reaches nobody\n" + host.Screen());
                host.Press("r");
                AssertTrue(host.WaitForText("Let this peer call again?"), "confirmation");
                TuiCase.Contains(TuiOutsideFixtures.Flat(host), "Northwind agents can send tasks to: Researcher", "who");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("PUT", "/api/v1/a2a/peers/per_1") == 1, "resumed");
                AssertEqual(A2APeerStateEnum.Active, stub.LastBody<A2APeerRequest>("PUT", "/api/v1/a2a/peers/per_1").State, "state");
            }));

            cases.Add(TuiCase.Sync(Suite, "administrators_only", "Somebody who administers nothing reads the peers and is offered no change", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(TuiOutsideFixtures.Server(true), "/organization?tab=peers");
                AssertTrue(host.WaitForText("Northwind agents"), "listed\n" + host.Screen());
                TuiCase.NotContains(host.Screen(), "Register a peer", "no button");
                foreach (string key in new[] { "n", "e", "p", "del" })
                {
                    host.Press(key);
                    host.SettleRequests();
                    AssertNull(host.App.Modals.Top, key + " does nothing");
                }

                host.Tui.Context.Navigate("/peers/per_1");
                AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen is PeerScreen s && s.Entity != null), "page");
                AssertFalse(TuiEntityFixtures.Screen<PeerScreen>(host).VisibleActions().Any(a => a == "edit" || a == "pause" || a == "remove"), "no acts");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "empty", "An empty list says what a peer is for", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                stub.Page("/api/v1/a2a/peers/enumerate", "[]");
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=peers");
                AssertTrue(host.WaitForText("No peer is registered."), "said\n" + host.Screen());
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI peers", cases: cases);
        }
    }
}
