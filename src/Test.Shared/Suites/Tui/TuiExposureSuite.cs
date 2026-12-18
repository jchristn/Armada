namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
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
    /// Who outside can reach an employee, in the Directory and on its page (AG-4.27): what opens and by whom is shown before anything is sent.
    /// </summary>
    public sealed class TuiExposureSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Exposure";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "directory_shows_who_reaches", "The Directory says who can reach each employee from outside and marks the ones that run somewhere else", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(TuiOutsideFixtures.Server(), "/organization?tab=directory");
                AssertTrue(host.WaitForText("Partner Reviewer (remote)"), "remote marked\n" + host.Screen());
                string[] rows = host.Screen().Split('\n');
                TuiCase.Contains(rows.First(r => r.Contains("Researcher", StringComparison.Ordinal)), "Tenant", "open");
                TuiCase.Contains(rows.First(r => r.Contains("Code reviewer", StringComparison.Ordinal)), "Nobody", "closed");
            }));

            cases.Add(TuiCase.Sync(Suite, "directory_without_employees", "When the employees cannot be read, the Directory still lists and says nothing it does not know", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                stub.Json("POST", "/api/v1/employees/enumerate", "{\"Error\":\"Busy\",\"Message\":\"later\"}", HttpStatusCode.InternalServerError);
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=directory");
                AssertTrue(host.WaitForText("Researcher"), "listed\n" + host.Screen());
                TuiCase.NotContains(host.Screen(), "Nobody", "not guessed");
                host.Press("o");
                host.Pump();
                AssertNull(host.App.Modals.Top, "no change is offered");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "raise_confirms_first", "Opening an employee says what becomes reachable, at which address and by which peers, and sends it only after yes", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=directory");
                AssertTrue(host.WaitForText("Partner Reviewer (remote)"), "loaded");
                host.Press("o");
                FormModal form = TuiOutsideFixtures.Form(host);
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "That is how it is now. Choose a different answer."), "no change");
                SelectField<EmployeeExposureEnum> who = TuiOutsideFixtures.Field<SelectField<EmployeeExposureEnum>>(form, "Open to");
                who.Choose(who.Options.First(o => o.Value == EmployeeExposureEnum.Public));
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("Open it to the outside?"), "confirmation\n" + host.Screen());
                string frame = TuiOutsideFixtures.Flat(host);
                TuiCase.Contains(frame, "Reviewer: Nobody -> Anybody", "what changes");
                TuiCase.Contains(frame, "Anyone who has the address can read its Agent Card without signing in.", "who can reach it");
                TuiCase.Contains(frame, "https://armada.example.com/a2a/ten_default/reviewer", "the address");
                TuiCase.Contains(frame, "Reads changes and says what is wrong with them", "what the card shows");
                TuiCase.Contains(frame, "Peers that can send it tasks: Northwind agents", "the peer whose duty covers it");
                AssertEqual(0, stub.CountFor("PUT", "/api/v1/employees/emp_closed/exposure"), "nothing sent before yes");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("PUT", "/api/v1/employees/emp_closed/exposure") == 1, "sent");
                TuiCase.Contains(stub.Last("PUT", "/api/v1/employees/emp_closed/exposure").Body, "Public", "the setting");
                AssertTrue(TuiToasts.WaitForSuccess(host, "Reviewer is open to: Anybody."), "said");
            }));

            cases.Add(TuiCase.Sync(Suite, "raise_declined", "No keeps the employee closed", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                using TuiTestHost host = TuiCase.SignedIn(140, 44, "/organization?tab=peers", stub);
                Ask(host, TuiOutsideFixtures.Closed(), EmployeeExposureEnum.Tenant);
                AssertTrue(host.WaitForText("Open it to the outside?"), "confirmation");
                host.Press("n");
                host.SettleRequests();
                AssertEqual(0, stub.CountFor("PUT", "/api/v1/employees/emp_closed/exposure"), "not sent");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "lower_names_who_loses_it", "Closing an employee names the peers that lose it and what happens to their tasks", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                using TuiTestHost host = TuiCase.SignedIn(140, 44, "/organization?tab=peers", stub);
                Ask(host, TuiOutsideFixtures.Open(), EmployeeExposureEnum.None);
                AssertTrue(host.WaitForText("Close it to the outside?"), "confirmation\n" + host.Screen());
                string frame = TuiOutsideFixtures.Flat(host);
                TuiCase.Contains(frame, "Peers that can no longer reach it: Northwind agents", "who loses it");
                TuiCase.Contains(frame, "Tasks it already has go on.", "its tasks");
            }));

            cases.Add(TuiCase.Sync(Suite, "unread_peers_said", "When the peers cannot be read, the confirmation says so instead of saying there are none", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                stub.Json("POST", "/api/v1/a2a/peers/enumerate", "{\"Error\":\"Busy\",\"Message\":\"later\"}", HttpStatusCode.InternalServerError);
                using TuiTestHost host = TuiCase.SignedIn(140, 44, "/organization?tab=peers", stub);
                Ask(host, TuiOutsideFixtures.Closed(), EmployeeExposureEnum.Tenant);
                AssertTrue(host.WaitForText("The peers could not be read."), "said\n" + host.Screen());
                TuiCase.NotContains(TuiOutsideFixtures.Flat(host), "No peer has it in its scope", "not claimed");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "person_only_refusal_shown", "A refusal of the server is shown and nothing is said to have changed", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                stub.Json("PUT", "/api/v1/employees/emp_closed/exposure", "{\"Error\":\"PersonOnly\",\"Message\":\"Raising an employee's exposure is a person's act.\"}", HttpStatusCode.Forbidden);
                using TuiTestHost host = TuiCase.SignedIn(140, 44, "/organization?tab=peers", stub);
                Ask(host, TuiOutsideFixtures.Closed(), EmployeeExposureEnum.Tenant);
                AssertTrue(host.WaitForText("Open it to the outside?"), "confirmation");
                host.Press("y");
                AssertTrue(host.WaitForText("is a person's act"), "why\n" + host.Screen());
                AssertFalse(TuiToasts.Has(host, Armada.Tui.Services.NotificationSeverityEnum.Success, "is open to"), "no success");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "owner_or_administrator", "Only the owner or an administrator is offered the change, and never for a retired employee", () =>
            {
                using (TuiTestHost host = TuiCase.SignedIn(140, 44, "/organization?tab=peers", TuiOutsideFixtures.Server(true)))
                {
                    Employee mine = TuiOutsideFixtures.Closed();
                    mine.OwnerUserId = "usr_user";
                    Employee others = TuiOutsideFixtures.Closed();
                    others.OwnerUserId = "usr_other";
                    others.CreatedByUserId = "usr_user";
                    AssertTrue(ExposureDialogs.CanChange(host.Tui.Context.Session, mine), "the owner");
                    AssertFalse(ExposureDialogs.CanChange(host.Tui.Context.Session, others), "the owner decides, not who made it");
                }

                using (TuiTestHost host = TuiCase.SignedIn(140, 44, "/organization?tab=peers", TuiOutsideFixtures.Server()))
                {
                    Employee retired = TuiOutsideFixtures.Closed();
                    AssertTrue(ExposureDialogs.CanChange(host.Tui.Context.Session, retired), "an administrator");
                    retired.Status = EmployeeStatusEnum.Retired;
                    AssertFalse(ExposureDialogs.CanChange(host.Tui.Context.Session, retired), "a retired one stays closed");
                }
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "employee_page", "The employee's page says who reaches it and where; a closed one asks the server nothing more", () =>
            {
                StubHttpHandler stub = TuiOutsideFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_open", 160, 60);
                AssertTrue(host.WaitForText("https://armada.example.com/a2a/ten_default/researcher"), "address\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "Callers of this tenant", "who");
                host.Tui.Context.Navigate("/employees/emp_closed");
                AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen is EmployeeScreen s && s.Entity?.Id == "emp_closed"), "closed one");
                host.SettleRequests();
                AssertEqual(0, stub.CountFor("GET", "/api/v1/employees/emp_closed/agent-card"), "no card read");
                host.Press("o");
                TuiOutsideFixtures.Form(host);
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI who can reach an employee", cases: cases);
        }

        private static void Ask(TuiTestHost host, Employee employee, EmployeeExposureEnum exposure)
        {
            FormModal form = new ExposureDialogs(host.Tui.Context).Change(employee);
            host.Pump();
            SelectField<EmployeeExposureEnum> who = TuiOutsideFixtures.Field<SelectField<EmployeeExposureEnum>>(form, "Open to");
            who.Choose(who.Options.First(o => o.Value == exposure));
            form.RunSubmit();
        }
    }
}
