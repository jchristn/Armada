namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Settings, Auto-approve in the TUI: the list says what it allows, turning one on asks in sentences before anything is
    /// sent, and revoking asks once. Set ARMADA_TUI_UX_DIR to keep the frames (80x24 and 120x40, English and German).
    /// </summary>
    public sealed class TuiStandingApprovalsSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.StandingApprovals";

        private const string Path = "/server?tab=auto-approve";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                TuiCase.Sync(Suite, "turn_on_asks_first", "Turning auto-approve on says what it allows and asks before it is sent", TurnOn),
                TuiCase.Sync(Suite, "revoke", "Revoking asks once and sends the revoke", Revoke)
            };
            foreach (int[] size in new[] { new[] { 80, 24 }, new[] { 120, 40 } })
            {
                foreach (string locale in new[] { "en", "de" })
                {
                    int width = size[0];
                    int height = size[1];
                    string name = width + "x" + height + "-" + locale;
                    cases.Add(TuiCase.Sync(Suite, "frames_" + name.Replace("-", "_", StringComparison.Ordinal), "The list, the form and the question at " + name, () => Frames(width, height, locale, name)));
                }
            }

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI auto-approve", cases: cases);
        }

        private static StubHttpHandler Server(bool empty = false)
        {
            StubHttpHandler stub = TuiFeedbackFixtures.Server();
            stub.Page("/api/v1/standing-approvals/enumerate", empty ? "[]" : TuiFeedbackFixtures.List(Approval(), new StandingApproval { Id = "sap_2", TenantId = "ten_default", Scope = StandingApprovalScopeEnum.Tenant, Acts = new List<HostCommandActKindEnum> { HostCommandActKindEnum.CheckCommand }, GrantedByUserId = "usr_admin", RevokedUtc = DateTime.UtcNow.AddDays(-1), RevokedByUserId = "usr_admin" }));
            stub.Json("POST", "/api/v1/standing-approvals", ArmadaJson.Serialize(Approval()));
            stub.Json("DELETE", "/api/v1/standing-approvals/sap_1", ArmadaJson.Serialize(Approval()));
            return stub;
        }

        private static StandingApproval Approval()
        {
            return new StandingApproval
            {
                Id = "sap_1",
                TenantId = "ten_default",
                Scope = StandingApprovalScopeEnum.Team,
                EmployeeId = "emp_lead",
                Acts = new List<HostCommandActKindEnum> { HostCommandActKindEnum.StoreCommand, HostCommandActKindEnum.FleetActionCommand },
                Reason = "Build scripts change often",
                GrantedByUserId = "usr_admin",
                UseCount = 3,
                LastUsedUtc = DateTime.UtcNow.AddHours(-2)
            };
        }

        private static void TurnOn()
        {
            StubHttpHandler stub = Server(true);
            using TuiTestHost host = TuiCase.SignedIn(120, 40, Path, stub);
            AssertTrue(host.WaitForText("waits for a person"), "the empty list says requests wait\n" + host.Screen());
            Form(host, "n");
            TuiCase.Contains(host.Screen(), "approved at once in your name", "the form says what it allows");
            host.Press("ctrl+s");
            AssertTrue(host.WaitForText("Choose an employee."), "an employee scope needs the employee\n" + host.Screen());
            AssertEqual(0, stub.CountFor("POST", "/api/v1/standing-approvals"), "nothing sent");
        }

        private static void Revoke()
        {
            StubHttpHandler stub = Server();
            using TuiTestHost host = TuiCase.SignedIn(120, 40, Path, stub);
            AssertTrue(host.WaitForText("Lead"), "the list\n" + host.Screen());
            Form(host, "x");
            TuiCase.Contains(host.Screen(), "wait for a person again", "the question says what happens");
            host.Press("y");
            AssertTrue(host.PumpUntil(() => stub.Saw("DELETE", "/api/v1/standing-approvals/sap_1")), "revoked\n" + host.Screen());
        }

        private static void Frames(int width, int height, string locale, string name)
        {
            using TuiTestHost host = TuiCase.SignedIn(width, height, Path, Server());
            host.Tui.Context.Loc.SetCatalog(ArmadaJson.Deserialize<I18nCatalog>(File.ReadAllText(System.IO.Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "src", "Armada.Core", "Resources", "i18n", "armada.json"))));
            host.Tui.Context.Loc.SetLocale(locale);
            host.Tui.Context.Navigate("/server?tab=guards");
            host.SettleRequests();
            host.Tui.Context.Navigate(Path);
            host.SettleRequests();
            host.Pump();
            AssertTrue(host.WaitForText("Lead"), "the list\n" + host.Screen());
            string list = TuiUxCaptureSuite.Save(host, "auto-approve-list-" + name);
            if (locale == "de") TuiCase.NotContains(list, "Whose requests", "German list");
            Form(host, "n");
            string form = TuiUxCaptureSuite.Save(host, "auto-approve-form-" + name);
            if (locale == "de") TuiCase.NotContains(form, "Store commands", "German form");
            host.Press("esc");
            AssertTrue(host.PumpUntil(() => host.App.Modals.Top == null), "the form closes\n" + host.Screen());
            Form(host, "w");
            TuiUxCaptureSuite.Save(host, "auto-approve-explain-" + name);
        }

        private static void Form(TuiTestHost host, string key)
        {
            host.Press(key).SettleRequests();
            AssertTrue(host.PumpUntil(() => host.App.Modals.Top != null), key + " opens a dialog\n" + host.Screen());
        }
    }
}
