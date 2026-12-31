namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Triggers in the TUI (AG-5.23): a GitHub trigger from nothing to its first delivery, the fire log with why something was
    /// refused, and trying one.
    /// </summary>
    public sealed class TuiTriggersSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.Triggers";
        private const string Triggers = "/api/v1/triggers";
        private const string One = "/api/v1/triggers/trg_1";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "github_from_nothing", "An administrator makes a GitHub trigger: it says what it will do, shows the secret once and then how GitHub is set up", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=orders&view=triggers");
                AssertTrue(host.WaitForText("Storefront issues"), "listed\n" + host.Screen());
                host.Press("n");
                FormModal form = TuiOutsideFixtures.Form(host);
                Choose(form, "What should it listen to?", "GitHub");
                TuiOutsideFixtures.Field<InputField>(form, "Name").Value = "Storefront issues";
                TuiOutsideFixtures.Field<MultiSelectField<string>>(form, "Which GitHub events?").SetValues(new[] { "issues" });
                TuiOutsideFixtures.Field<InputField>(form, "Only this repository (optional)").Value = "contoso/storefront";
                Choose(form, "What should it do?", "IntakeRule");
                Choose(form, "Employee", "emp_ada");
                TextAreaField labels = TuiOutsideFixtures.Field<TextAreaField>(form, "Labels that set a kind or priority (optional)");
                labels.Value = "urgent is important";
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => (form.Error ?? "").Contains("does not read as a label", StringComparison.Ordinal)), "labels: " + form.Error);
                labels.Value = "bug = Bug, P1";
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("Create this trigger?"), "confirmation\n" + host.Screen());
                string asked = TuiOutsideFixtures.Flat(host);
                TuiCase.Contains(asked, "contoso/storefront", "where");
                TuiCase.Contains(asked, "Read and report. Everything else waits for a person.", "what it may do");
                AssertEqual(0, stub.CountFor("POST", Triggers), "nothing sent yet");
                host.Press("y");
                AssertTrue(host.WaitForText("whsec_once_only"), "the secret\n" + host.Screen());
                TriggerWriteRequest sent = stub.LastBody<TriggerWriteRequest>("POST", Triggers);
                AssertEqual("contoso/storefront", sent.Filter, "repository");
                AssertEqual(TriggerIntakeActionEnum.CreateObjective, sent.IntakeAction, "what it does");
                AssertEqual(ObjectivePriorityEnum.P1, sent.LabelMappings!.Single().Priority, "label");
                AssertEqual(0, sent.AuthorityKinds!.Count, "nothing without asking");
                host.Press("esc");
                AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen is TriggerScreen), "its page");
                AssertTrue(host.WaitForText("application/json"), "how GitHub is set up\n" + host.Screen());
                TuiCase.NotContains(host.Screen(), "whsec_once_only", "the secret is gone");
            }));

            cases.Add(TuiCase.Sync(Suite, "chat_trigger", "A Chat trigger needs a linked office channel, takes words and a sender, and dispatches no pipeline", () =>
            {
                StubHttpHandler none = TuiStandingFixtures.Server();
                using (TuiTestHost host = TuiEntityFixtures.Open(none, "/organization?tab=orders&view=triggers"))
                {
                    AssertTrue(host.WaitForText("Storefront issues"), "listed\n" + host.Screen());
                    host.Press("n");
                    FormModal form = TuiOutsideFixtures.Form(host);
                    Choose(form, "What should it listen to?", "Chat");
                    TuiOutsideFixtures.Field<InputField>(form, "Name").Value = "Outages";
                    Choose(form, "Employee", "emp_ada");
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => (form.Error ?? "").Contains("No channel is linked", StringComparison.Ordinal)), "no channel: " + form.Error);
                }

                StubHttpHandler stub = TuiStandingFixtures.Server();
                stub.Page("/api/v1/chat/links/enumerate", TuiStandingFixtures.List(
                    new ChatLink { Id = "chl_ops", ConnectionId = "chc_1", ChannelId = "C1", ChannelName = "ops", Kind = ChatLinkKindEnum.Office, EmployeeId = "emp_ada", Listen = ChatListenEnum.Everything },
                    new ChatLink { Id = "chl_dm", ConnectionId = "chc_1", ChannelId = ChatLink.Direct, Kind = ChatLinkKindEnum.Office, EmployeeId = "emp_ada" },
                    new ChatLink { Id = "chl_feed", ConnectionId = "chc_1", ChannelId = "C2", ChannelName = "feed", Kind = ChatLinkKindEnum.TeamFeed, EmployeeId = "emp_ada" }));
                using (TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=orders&view=triggers"))
                {
                    AssertTrue(host.WaitForText("Storefront issues"), "listed\n" + host.Screen());
                    host.Press("n");
                    FormModal form = TuiOutsideFixtures.Form(host);
                    Choose(form, "What should it listen to?", "Chat");
                    SelectField<string> channel = TuiOutsideFixtures.Field<SelectField<string>>(form, "Which channel?");
                    AssertTrue(channel.Visible, "a channel to choose");
                    AssertFalse(TuiOutsideFixtures.Field<InputField>(form, "Which Armada events?").Visible, "no events");
                    AssertEqual("chl_ops", String.Join(",", channel.Options.Where(o => !String.IsNullOrEmpty(o.Value)).Select(o => o.Value)), "only office channels, no direct messages and no feeds");
                    TuiOutsideFixtures.Field<InputField>(form, "Name").Value = "Outages";
                    Choose(form, "Which channel?", "chl_ops");
                    TuiOutsideFixtures.Field<InputField>(form, "Only with one of these words (optional)").Value = " outage, server down ";
                    SelectField<string> target = TuiOutsideFixtures.Field<SelectField<string>>(form, "What should it do?");
                    AssertFalse(target.Options.Any(o => o.Value == nameof(TriggerTargetKindEnum.Pipeline)), "a message dispatches no pipeline, so none is offered");
                    Choose(form, "What should it listen to?", "Webhook");
                    AssertTrue(target.Options.Any(o => o.Value == nameof(TriggerTargetKindEnum.Pipeline)), "other kinds offer a pipeline");
                    Choose(form, "What should it do?", "Pipeline");
                    Choose(form, "What should it listen to?", "Chat");
                    AssertEqual(nameof(TriggerTargetKindEnum.Employee), target.Value, "a chosen pipeline gives way to an employee");
                    AssertFalse(TuiOutsideFixtures.Field<SelectField<string>>(form, "Who does the work").Visible, "and its field goes");
                    Choose(form, "Which channel?", "chl_ops");
                    Choose(form, "What should it do?", "Employee");
                    Choose(form, "Employee", "emp_ada");
                    host.Press("ctrl+s");
                    AssertTrue(host.WaitForText("Create this trigger?"), "confirmation\n" + host.Screen());
                    TuiCase.Contains(TuiOutsideFixtures.Flat(host), "#ops", "which channel");
                    host.Press("y");
                    TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", Triggers) == 1, "sent");
                    TriggerWriteRequest sent = stub.LastBody<TriggerWriteRequest>("POST", Triggers);
                    AssertEqual(TriggerKindEnum.Chat, sent.Kind, "kind");
                    AssertEqual("chl_ops", sent.ChatLinkId, "channel");
                    AssertEqual("outage, server down", sent.Filter, "words");
                    AssertEqual(0, sent.EventTypes!.Count, "no events");
                    AssertTrue(String.IsNullOrEmpty(sent.ChatSender), "everybody whom the link allows");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "worker_choice", "A trigger that dispatches work names an employee, a duty or a pipeline in one field, and says it before it is made", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                stub.Page("/api/v1/employees/enumerate", TuiStandingFixtures.List(TuiStandingFixtures.Ada(), TuiStandingFixtures.DevOps()));
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=orders&view=triggers");
                AssertTrue(host.WaitForText("Storefront issues"), "listed\n" + host.Screen());
                host.Press("n");
                FormModal form = TuiOutsideFixtures.Form(host);
                Choose(form, "What should it listen to?", "Webhook");
                TuiOutsideFixtures.Field<InputField>(form, "Name").Value = "Images";
                Choose(form, "What should it do?", "Pipeline");
                Choose(form, "Employee", "emp_ada");
                Choose(form, "Vessel", "vsl_web");
                SelectField<string> worker = TuiOutsideFixtures.Field<SelectField<string>>(form, "Who does the work");
                AssertEqual("employee:emp_ops,duty:Operate,pipeline:ppl_fix", String.Join(",", worker.Options.Select(o => o.Value)), "an employee that only manages takes no work");
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Choose who does the work and the vessel."), "worker: " + form.Error);
                Choose(form, "Who does the work", "employee:emp_ops");
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("Create this trigger?"), "confirmation\n" + host.Screen());
                TuiCase.Contains(TuiOutsideFixtures.Flat(host), "DevOps Engineer, storefront", "who and where");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", Triggers) == 1, "sent");
                TriggerWriteRequest sent = stub.LastBody<TriggerWriteRequest>("POST", Triggers);
                AssertEqual("emp_ops", sent.WorkEmployee, "who does the work");
                AssertEqual("emp_ada", sent.Employee, "who it acts as");
                AssertTrue(String.IsNullOrEmpty(sent.Pipeline), "no pipeline");
            }));

            cases.Add(TuiCase.Sync(Suite, "fire_log", "The log says what arrived, what came of it and, for a refused one, what to do", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/triggers/trg_1?tab=fires");
                AssertTrue(host.WaitForText("Checkout fails on an empty cart"), "listed\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "Wrong signature", "refused one");
                TuiCase.Contains(host.Screen(), "Sent before", "replayed one");
                TriggerScreen screen = TuiEntityFixtures.Screen<TriggerScreen>(host);
                host.Press("down").Press("enter");
                AssertTrue(host.WaitForText("Make a new signing secret and enter it at the sender."), "advice\n" + host.Screen());
                host.Press("esc").Press("up");
                AssertTrue(screen.VisibleActions().Contains("Open what it started"), "the first one started something");
            }));

            cases.Add(TuiCase.Sync(Suite, "try_shows_the_payload", "Trying a trigger shows what the employee would read and starts nothing unless asked", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/triggers/trg_1");
                AssertTrue(host.WaitForText("Listens to"), "page\n" + host.Screen());
                host.Press("t");
                TuiOutsideFixtures.Form(host);
                host.Press("ctrl+s");
                AssertTrue(host.WaitForText("What would start"), "answer\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "outside text", "what the employee would read");
                AssertFalse(stub.LastBody<TriggerTestRequest>("POST", One + "/test").Fire, "only tried");
            }));

            cases.Add(TuiCase.Sync(Suite, "switch_rotate_delete", "Turning off, a new secret and deleting each ask first and say what stops", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/triggers/trg_1");
                AssertTrue(host.WaitForText("Listens to"), "page");
                host.Press("p");
                AssertTrue(host.WaitForText("Turn this trigger off?"), "off");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("PUT", One) == 1, "sent");
                AssertEqual(false, stub.LastBody<TriggerWriteRequest>("PUT", One).Enabled, "off");
                host.SettleRequests();
                stub.Json("PUT", One, ArmadaJson.Serialize(new TriggerWriteResult { Trigger = TuiStandingFixtures.Trigger(), SigningSecret = "whsec_second" }));
                host.Press("N");
                AssertTrue(host.WaitForText("Make a new signing secret?"), "rotate");
                host.Press("y");
                AssertTrue(host.WaitForText("whsec_second"), "shown once\n" + host.Screen());
                AssertTrue(stub.LastBody<TriggerWriteRequest>("PUT", One).RotateSecret, "asked for a new one");
                host.Press("esc");
                host.SettleRequests();
                host.Press("del");
                AssertTrue(host.WaitForText("Delete this trigger?"), "delete\n" + host.Screen());
                host.Press("n");
                host.SettleRequests();
                AssertEqual(0, stub.CountFor("DELETE", One), "kept");
                host.Press("del");
                AssertTrue(host.WaitForText("Delete this trigger?"), "again");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("DELETE", One) == 1, "deleted");
            }));

            cases.Add(TuiCase.Sync(Suite, "administrators_only", "Somebody who administers nothing reads the triggers and is offered no change", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(TuiStandingFixtures.Server(true), "/organization?tab=orders&view=triggers");
                AssertTrue(host.WaitForText("Storefront issues"), "listed\n" + host.Screen());
                foreach (string key in new[] { "n", "e", "t", "p", "del" })
                {
                    host.Press(key);
                    host.SettleRequests();
                    AssertNull(host.App.Modals.Top, key + " does nothing");
                }

                host.Tui.Context.Navigate("/triggers/trg_1");
                AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen is TriggerScreen s && s.Entity != null), "page");
                AssertFalse(TuiEntityFixtures.Screen<TriggerScreen>(host).VisibleActions().Any(a => a == "Edit" || a == "Turn off" || a == "New signing secret" || a == "Delete" || a == "Try it"), "no acts");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "dashboard_address", "The address the dashboard uses for triggers opens them here too, and /triggers and /wakes lead to the same tab", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(TuiStandingFixtures.Server(), "/organization?tab=orders&view=triggers");
                TuiEntityFixtures.WaitFor(host, () => host.Screen().Contains("Storefront issues", StringComparison.Ordinal), "triggers");
                TuiEntityFixtures.Screen<TriggersScreen>(host);
                host.Tui.Context.Navigate("/wakes");
                host.SettleRequests();
                TuiEntityFixtures.Screen<WakesScreen>(host);
                host.Tui.Context.Navigate("/triggers");
                host.SettleRequests();
                TuiEntityFixtures.Screen<TriggersScreen>(host);
                AssertEqual("triggers", host.Tui.Context.Router.Current!.Query["view"], "the same address");
                host.Tui.Context.Navigate("/organization?tab=orders");
                host.SettleRequests();
                TuiEntityFixtures.Screen<StandingOrdersScreen>(host);
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI triggers", cases: cases);
        }

        private static void Choose(FormModal form, string label, string value)
        {
            SelectField<string> field = TuiOutsideFixtures.Field<SelectField<string>>(form, label);
            field.Choose(field.Options.First(o => o.Value == value));
        }
    }
}
