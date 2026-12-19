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
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Screens.Publishing;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Publishing in the terminal (AG-8.29): the Vault with its grants and uses, the registries, the release pipeline, and the three kinds of Needs You.
    /// </summary>
    public sealed class TuiPublishingSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Publishing";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "vault_names_only", "The Vault shows names, places, ends, who uses a secret and when, opens one from its address, and reads no value", () =>
            {
                StubHttpHandler stub = TuiPublishingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/server?tab=vault");
                AssertTrue(host.WaitForText("nuget-push-key"), "listed\n" + host.Screen());
                host.SettleRequests();
                foreach (string text in new[] { "HashiCorp", "in 6 days", "Who uses them", "Uses" }) TuiCase.Contains(host.Screen(), text, "the list");
                host.Press("down");
                host.Press("v");
                host.Press("e");
                host.SettleRequests();
                AssertTrue(!(host.App.Modals.Top is FormModal), "a value kept elsewhere is neither shown nor replaced here");
                host.Press("esc");
                // The address the Admiral and the dashboard use for an expiring key.
                host.Tui.Context.Navigate("/server?tab=vault&secret=sec_key");
                AssertTrue(host.WaitForText("Who may use it"), "details of the secret in the address\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "nuget-push-key", "that one");
                foreach (string id in new[] { "sec_key", "sec_far" }) AssertEqual(0, stub.CountFor("POST", "/api/v1/secrets/" + id + "/reveal"), "no value was read");
            }));

            cases.Add(TuiCase.Sync(Suite, "grant_previewed_then_given", "A grant is previewed, its warnings stand above the question, and only the yes sends it; taking it back asks first", () =>
            {
                StubHttpHandler stub = TuiPublishingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/server?tab=vault&section=grants");
                AssertTrue(host.WaitForText("Researcher"), "listed\n" + host.Screen());
                host.Press("n");
                FormModal form = TuiOutsideFixtures.Form(host);
                host.SettleRequests();
                TuiOutsideFixtures.Field<SelectField<string>>(form, "Secret").SetValue("sec_key");
                TuiOutsideFixtures.Field<SelectField<string>>(form, "Employee").SetValue("emp_open");
                TuiOutsideFixtures.Field<MultiSelectField<string>>(form, "On which vessels").SetValues(new[] { "vsl_lib" });
                TuiOutsideFixtures.Field<InputField>(form, "Name of the variable").Value = "NUGET_API_KEY";
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => host.App.Modals.Top is ConfirmDialog), "the preview\n" + host.Screen());
                string question = ((ConfirmDialog)host.App.Modals.Top!).Message;
                TuiCase.Contains(question, "send it anywhere", "the warning");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/secret-grants"), "nothing granted yet");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/secret-grants") == 1, "granted");
                host.SettleRequests();
                host.Press("home");
                host.Press("del");
                AssertTrue(host.PumpUntil(() => host.App.Modals.Top is ConfirmDialog), "asked\n" + host.Screen());
                AssertEqual(0, stub.CountFor("DELETE", "/api/v1/secret-grants/grt_1"), "not yet");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("DELETE", "/api/v1/secret-grants/grt_1") == 1, "taken back");
            }));

            cases.Add(TuiCase.Sync(Suite, "registry_and_probe", "A registry shows its packages and how its key stands, the probe says what the registry has, and the key is named, never asked for", () =>
            {
                StubHttpHandler stub = TuiPublishingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/registries");
                AssertTrue(host.WaitForText("nuget.org"), "listed\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "Billing.Core", "packages");
                host.Press("enter");
                AssertTrue(host.WaitForText("nuget-push-key"), "the key by name\n" + host.Screen());
                host.Press("k");
                FormModal form = TuiOutsideFixtures.Form(host);
                TuiOutsideFixtures.Field<InputField>(form, "Version").Value = "2.3.0";
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("billing.core.2.3.0.nupkg"), "what it has\n" + host.Screen());
                host.Press("esc");
                host.Press("del");
                AssertTrue(host.PumpUntil(() => host.App.Modals.Top is ConfirmDialog), "asked");
                AssertEqual(0, stub.CountFor("DELETE", "/api/v1/registries/reg_nuget"), "not yet");
            }));

            cases.Add(TuiCase.Sync(Suite, "stages_move", "A release opens at its stages, the stages move when the Admiral says so, and the rest of the page is not read again", () =>
            {
                StubHttpHandler stub = TuiPublishingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/releases/" + TuiPublishingFixtures.WaitingId);
                AssertTrue(host.WaitForText("Waits for a person to approve 2.4.0."), "waits\n" + host.Screen());
                int reads = stub.CountFor("GET", "/api/v1/releases/" + TuiPublishingFixtures.WaitingId);
                TuiPublishingFixtures.SetRun(stub, TuiPublishingFixtures.Building());
                host.Tui.Context.Events.Inject(AskFixtures.EventJson("release.progress", "{\"id\":\"" + TuiPublishingFixtures.WaitingId + "\"}"));
                AssertTrue(host.WaitForText("Builds and tests 2.4.0."), "moved\n" + host.Screen());
                AssertEqual(reads, stub.CountFor("GET", "/api/v1/releases/" + TuiPublishingFixtures.WaitingId), "the form of the page is not read again");
                host.Press("c");
                AssertTrue(host.PumpUntil(() => host.App.Modals.Top is ConfirmDialog), "cancel asks");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/releases/" + TuiPublishingFixtures.WaitingId + "/cancel"), "not yet");
                host.Press("esc");
                TuiPublishingFixtures.SetRun(stub, TuiPublishingFixtures.Stopped());
                host.Tui.Context.Events.Inject(AskFixtures.EventJson("release.intent", "{}"));
                AssertTrue(host.WaitForText("its file is not the one this release built"), "why it stopped\n" + host.Screen());
                host.Tui.Context.Navigate("/releases/" + TuiPublishingFixtures.ShippedId);
                AssertTrue(host.WaitForText("Billing.Core.2.3.0.nupkg"), "files\n" + host.Screen());
                foreach (string text in new[] { TuiPublishingFixtures.Hash, "Billing.Tools", "GitHub workflow", "Verified" }) TuiCase.Contains(host.Screen(), text, "shipped");
            }));

            cases.Add(TuiCase.Sync(Suite, "accept_needs_the_version", "Going on after the registry held something else needs the version typed", () =>
            {
                StubHttpHandler stub = TuiPublishingFixtures.Server();
                using TuiTestHost host = TuiCase.SignedIn(140, 44, "/releases", stub);
                new ReleaseRunDialogs(host.Tui.Context).Accept(TuiPublishingFixtures.Stopped());
                host.Pump();
                foreach (string key in new[] { "y", "enter" }) host.Press(key);
                host.SettleRequests();
                AssertEqual(0, stub.CountFor("POST", "/api/v1/releases/" + TuiPublishingFixtures.WaitingId + "/retry"), "no stray key");
                host.Press("backspace");
                host.Type("2.4.0");
                host.Press("enter");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/releases/" + TuiPublishingFixtures.WaitingId + "/retry") == 1, "sent");
                AssertTrue(stub.LastBody<ReleaseResumeRequest>("POST", "/api/v1/releases/" + TuiPublishingFixtures.WaitingId + "/retry").Accept, "accepted");
            }));

            cases.Add(TuiCase.Sync(Suite, "approval_needs_the_number", "No key approves a release: what cannot be undone stands there, and the version has to be typed", () =>
            {
                StubHttpHandler stub = TuiPublishingFixtures.Server();
                string approve = "/api/v1/release-approvals/" + TuiPublishingFixtures.ApprovalId + "/approve";
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/inbox");
                Choose(host, "Approve Billing.Core 2.4.0");
                host.Press("a");
                FormModal form = TuiOutsideFixtures.Form(host);
                foreach (string text in new[] { "2.3.0 -> 2.4.0", "nuget.org", "cannot be called back", "can never be replaced" }) TuiCase.Contains(TuiOutsideFixtures.Flat(host), text, "the question");
                foreach (string key in new[] { "a", "y", "enter", "space", "ctrl+s", "enter" }) host.Press(key);
                host.SettleRequests();
                AssertEqual(0, stub.CountFor("POST", approve), "no stray key publishes");
                AssertTrue(host.App.Modals.Top == form, "still asking");
                TuiOutsideFixtures.Field<SelectField<string>>(form, "Version").SetValue("3.0.0");
                TuiOutsideFixtures.Field<InputField>(form, "Type the version").Value = "2.4.0";
                form.RunSubmit();
                AssertTrue(host.PumpUntil(() => form.Error != null && form.Error.Contains("3.0.0", StringComparison.Ordinal)), "the typed number is the chosen one");
                AssertEqual(0, stub.CountFor("POST", approve), "not sent");
                TuiOutsideFixtures.Field<InputField>(form, "Type the version").Value = "3.0.0";
                form.RunSubmit();
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", approve) == 1, "sent");
                AssertEqual("3.0.0", stub.LastBody<ReleaseAnswerRequest>("POST", approve).Version, "the chosen number");
            }));

            cases.Add(TuiCase.Sync(Suite, "approval_moved", "When more landed since, the refusal is read on the form and the queue is read again", () =>
            {
                StubHttpHandler stub = TuiPublishingFixtures.Server();
                string approve = "/api/v1/release-approvals/" + TuiPublishingFixtures.ApprovalId + "/approve";
                stub.Json("POST", approve, "{\"Error\":\"Conflict\",\"Message\":\"More changes landed since this was asked. Look at the new question.\"}", HttpStatusCode.Conflict);
                using TuiTestHost host = TuiCase.SignedIn(140, 44, "/releases", stub);
                bool again = false;
                FormModal form = new ReleaseApprovalDialogs(host.Tui.Context).Approve(TuiPublishingFixtures.Approval(), () => again = true);
                TuiOutsideFixtures.Field<InputField>(form, "Type the version").Value = "2.4.0";
                form.RunSubmit();
                AssertTrue(host.WaitForText("More changes landed"), "why\n" + host.Screen());
                AssertTrue(!again, "not while it is read");
                host.Press("esc");
                AssertTrue(host.PumpUntil(() => again), "read again");
                ReleaseApproval answered = TuiPublishingFixtures.Approval();
                answered.State = ReleaseApprovalStateEnum.Approved;
                stub.Json("GET", "/api/v1/release-approvals/" + TuiPublishingFixtures.ApprovalId, ArmadaJson.Serialize(answered));
                new ReleaseApprovalDialogs(host.Tui.Context).Ask(TuiPublishingFixtures.ApprovalId);
                AssertTrue(host.WaitForText("This question is answered already."), "answered elsewhere\n" + host.Screen());
                AssertNull(host.App.Modals.Top, "no form");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "inbox_kinds", "A withdrawal, a key that ends and dependents left for a person are answered from Needs You, each after a question", () =>
            {
                StubHttpHandler stub = TuiPublishingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/inbox");
                Choose(host, "Approve Billing.Core 2.4.0");
                foreach (string text in new[] { "Release approval", "Registry key expires", "Update by hand" }) TuiCase.Contains(host.Screen(), text, "named");
                host.Press("x");
                AssertTrue(host.WaitForText("Export invoices as a table"), "every change\n" + host.Screen());
                host.Press("esc");
                host.Press("d");
                TuiOutsideFixtures.Form(host);
                AssertEqual(0, stub.CountFor("POST", "/api/v1/release-approvals/" + TuiPublishingFixtures.ApprovalId + "/reject"), "asked");
                host.Press("ctrl+s");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/release-approvals/" + TuiPublishingFixtures.ApprovalId + "/reject") == 1, "rejected");
                host.SettleRequests();
                Choose(host, "The key nuget-push-key ends in 6 days");
                host.Press("e");
                FormModal form = TuiOutsideFixtures.Form(host);
                TuiOutsideFixtures.Field<InputField>(form, "New value").Value = "a-new-registry-key";
                host.Pump();
                TuiCase.NotContains(host.Screen(), "a-new-registry-key", "masked");
                host.Press("esc");
                host.SettleRequests();
                while (host.App.Modals.Top != null) host.Press("y");
                Choose(host, "Billing.Core 2.3.0: update by hand");
                host.Press("a");
                AssertTrue(host.PumpUntil(() => host.App.Modals.Top is ConfirmDialog), "asked\n" + host.Screen());
                TuiCase.Contains(TuiOutsideFixtures.Flat(host), "Billing.Tools", "which are left");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/propagations/" + TuiPublishingFixtures.PropagationId + "/settle"), "not yet");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/propagations/" + TuiPublishingFixtures.PropagationId + "/settle") == 1, "settled");
            }));

            cases.Add(TuiCase.Sync(Suite, "plan_then_start", "A release starts after its plan was read; when something is missing the dry run is proposed", () =>
            {
                StubHttpHandler stub = TuiPublishingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/releases");
                AssertTrue(host.WaitForText("Billing.Core 2.3.0"), "listed\n" + host.Screen());
                host.Press("P");
                AssertTrue(host.PumpUntil(() => host.App.Modals.Top is PickerModal<Vessel>), "vessel\n" + host.Screen());
                host.Press("enter");
                AssertTrue(host.PumpUntil(() => host.App.Modals.Top is ReleasePlanModal), "plan\n" + host.Screen());
                foreach (string text in new[] { "2.3.0 -> 2.4.0", "Researcher may not use nuget-push-key.", "can never be replaced" }) TuiCase.Contains(host.Screen(), text, "the plan");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/releases/start"), "nothing started");
                host.Press("s");
                FormModal form = TuiOutsideFixtures.Form(host);
                AssertEqual("dry", TuiOutsideFixtures.Field<SelectField<string>>(form, "What should happen?").Value, "the dry run is proposed");
                form.RunSubmit();
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/releases/start") == 1, "started");
                AssertTrue(stub.LastBody<ReleaseStartRequest>("POST", "/api/v1/releases/start").DryRun, "dry");
                AssertTrue(host.PumpUntil(() => host.Tui.Context.Router.Current?.Path == "/releases/" + TuiPublishingFixtures.WaitingId), "its page");
            }));

            cases.Add(TuiCase.Sync(Suite, "records", "Who did what and the posts are read from a release; a dialog for a withdrawal needs a reason", () =>
            {
                StubHttpHandler stub = TuiPublishingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/releases/" + TuiPublishingFixtures.ShippedId);
                AssertTrue(host.WaitForText("Billing.Core.2.3.0.nupkg"), "shown\n" + host.Screen());
                host.Press("w");
                AssertTrue(host.WaitForText("Approved 2.3.0"), "record\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "No record of the release notes.", "what is missing");
                host.Press("esc");
                host.Press("p");
                AssertTrue(host.WaitForText("Version 2.3.0 is out."), "posts\n" + host.Screen());
                host.Press("esc");
                FormModal form = new ReleaseRunDialogs(host.Tui.Context).Withdraw(TuiPublishingFixtures.Shipped());
                form.RunSubmit();
                AssertTrue(host.PumpUntil(() => form.Error == "A reason is required."), "a reason first");
                TuiOutsideFixtures.Field<InputField>(form, "Why?").Value = "It loses invoices.";
                form.RunSubmit();
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/releases/" + TuiPublishingFixtures.ShippedId + "/withdraw") == 1, "asked");
            }));

            cases.Add(TuiCase.Sync(Suite, "around_it", "An employee's secrets, a fleet's dependencies, a vessel's release settings and the tools of each host", () =>
            {
                StubHttpHandler stub = TuiPublishingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_open?tab=secrets");
                AssertTrue(host.WaitForText("nuget-push-key"), "employee\n" + host.Screen());
                AssertTrue(host.WaitForText("nuget-push-key"), "its secrets\n" + host.Screen());
                host.Tui.Context.Navigate("/fleets/flt_1");
                AssertTrue(host.WaitForText("Billing.Web"), "fleet\n" + host.Screen());
                for (int i = 0; i < 2; i++) host.Press("]");
                AssertTrue(host.WaitForText("Published by"), "dependencies\n" + host.Screen());
                host.Press("s");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/fleets/flt_1/dependencies/scan") == 1, "scanned");
                FormModal form = new VesselPublishingDialogs(host.Tui.Context).Form("Billing.Core", new VesselReleaseSettings { VesselId = "vsl_lib", TagPattern = "v{version}" });
                TuiOutsideFixtures.Field<TextAreaField>(form, "Where the version is written").Value = "src/a.csproj";
                form.RunSubmit();
                AssertTrue(host.PumpUntil(() => form.Error != null && form.Error.Contains("src/a.csproj", StringComparison.Ordinal)), "a line without a pattern");
                TuiOutsideFixtures.Field<TextAreaField>(form, "Where the version is written").Value = "src/a.csproj = <V>(.*)</V>";
                form.RunSubmit();
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("PUT", "/api/v1/vessels/vsl_lib/release-settings") == 1, "saved");
                AssertEqual("<V>(.*)</V>", stub.LastBody<VesselReleaseSettings>("PUT", "/api/v1/vessels/vsl_lib/release-settings").Locations[0].Pattern, "pattern");
                ToolchainsDialog.Show(host.Tui.Context);
                AssertTrue(host.WaitForText("twine"), "tools\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "Missing", "what is missing");
            }));

            cases.Add(TuiCase.Sync(Suite, "regular_user", "Somebody who administers nothing sees names, registries and stages, and is offered no change of them", () =>
            {
                StubHttpHandler stub = TuiPublishingFixtures.Server(true);
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/server?tab=vault&section=grants");
                AssertTrue(host.WaitForText("Researcher"), "grants\n" + host.Screen());
                foreach (string key in new[] { "n", "del" })
                {
                    host.Press(key);
                    host.SettleRequests();
                    AssertNull(host.App.Modals.Top, key + " does nothing");
                }

                host.Tui.Context.Navigate("/registries/reg_nuget");
                AssertTrue(host.WaitForText("nuget-push-key"), "registry\n" + host.Screen());
                foreach (string key in new[] { "e", "r", "n", "del" })
                {
                    host.Press(key);
                    host.SettleRequests();
                    AssertNull(host.App.Modals.Top, key + " does nothing on a registry");
                }
            }, TestTags.Negative));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI publishing: Vault, registries, releases", cases: cases);
        }

        private static void Choose(TuiTestHost host, string title)
        {
            AssertTrue(host.WaitForText(title), title + "\n" + host.Screen());
            InboxScreen screen = (InboxScreen)host.Tui.Shell.Screen!;
            host.Press("home");
            for (int i = 0; i < 10 && screen.Current()?.Title != title; i++) host.Press("down");
            AssertEqual(title, screen.Current()?.Title, "the item");
        }
    }
}
