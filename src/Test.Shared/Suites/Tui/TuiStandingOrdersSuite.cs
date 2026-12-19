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
    /// Standing orders and wakes in the TUI (AG-5.23): writing an order in one's own words, the five-minute floor, pausing,
    /// waking by hand, why a wake happened and what it found.
    /// </summary>
    public sealed class TuiStandingOrdersSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.StandingOrders";
        private const string Orders = "/api/v1/standing-orders";
        private const string One = "/api/v1/standing-orders/sor_1";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "list", "The list says what each order looks after, when it looks next and what it found, and filters by state", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=orders");
                AssertTrue(host.WaitForText("Nightly build"), "listed\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "in 3 h", "next look");
                TuiCase.Contains(host.Screen(), "Nothing found", "what it found");
                StandingOrdersScreen screen = TuiEntityFixtures.Screen<StandingOrdersScreen>(host);
                screen.StateFilter.Choose(screen.StateFilter.Options.First(o => o.Value == "Paused"));
                TuiEntityFixtures.WaitFor(host, () => stub.LastBody<StandingOrderEnumerateRequest>("POST", Orders + "/enumerate").Status == "Paused", "filtered");
            }));

            cases.Add(TuiCase.Sync(Suite, "write_one", "An order is written with a keyboard in the person's own words; only what was filled in is sent", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=orders");
                AssertTrue(host.WaitForText("Nightly build"), "listed");
                host.Press("n");
                FormModal form = TuiOutsideFixtures.Form(host);
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Choose an employee."), "employee: " + form.Error);
                SelectField<string> who = TuiOutsideFixtures.Field<SelectField<string>>(form, "Who keeps an eye on it?");
                who.Choose(who.Options.First(o => o.Value == "emp_ada"));
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Say what it should keep an eye on."), "objective: " + form.Error);
                TuiOutsideFixtures.Field<TextAreaField>(form, "What should it keep an eye on?").Value = "Keep the nightly build green and tell me when it breaks.";
                host.Press("ctrl+s");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", Orders) == 1, "created");
                StandingOrderRequest sent = stub.LastBody<StandingOrderRequest>("POST", Orders);
                AssertEqual("emp_ada", sent.EmployeeId, "employee");
                AssertEqual("Keep the nightly build green and tell me when it breaks.", sent.Objective, "words");
                AssertNull(sent.MinIntervalMinutes, "the server's setting");
                AssertEqual(StandingOrderStateEnum.Active, sent.State, "started");
                AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen is StandingOrderScreen), "opens the order\n" + host.Screen());
            }));

            cases.Add(TuiCase.Sync(Suite, "every_minute_is_stopped", "An order for every minute is stopped in the form with the reason and what to do instead", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/standing-orders/sor_1");
                AssertTrue(host.WaitForText("Keep the nightly build green"), "page\n" + host.Screen());
                host.Press("e");
                FormModal form = TuiOutsideFixtures.Form(host);
                TuiOutsideFixtures.Field<InputField>(form, "At most every").Value = "1m";
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => !String.IsNullOrEmpty(form.Error)), "stopped");
                TuiCase.Contains(form.Error ?? "", "at most every 5 minutes, and you asked for 1 min", "the floor");
                TuiCase.Contains(form.Error ?? "", "costs tokens", "why");
                TuiCase.Contains(form.Error ?? "", "add a trigger instead", "what to do");
                foreach (string[] bad in new[] { new[] { "* * * * *", "less than 5 minutes apart" }, new[] { "0 0 30 2 *", "These times never come" }, new[] { "every morning", "not a cron expression" } })
                {
                    SelectField<string> schedule = TuiOutsideFixtures.Field<SelectField<string>>(form, "When does it look?");
                    schedule.Choose(schedule.Options.First(o => o.Value == "Cron"));
                    TuiOutsideFixtures.Field<InputField>(form, "Cron expression").Value = bad[0];
                    host.Press("ctrl+s");
                    AssertTrue(host.PumpUntil(() => (form.Error ?? "").Contains(bad[1], StringComparison.Ordinal)), bad[0] + ": " + form.Error);
                }

                AssertEqual(0, stub.CountFor("PUT", One), "nothing was sent");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "pause_wake_resume", "Pausing and waking by hand send what the person wrote; a held order says what it waits for", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/standing-orders/sor_1");
                AssertTrue(host.WaitForText("Keep the nightly build green"), "page");
                host.Press("k");
                FormModal form = TuiOutsideFixtures.Form(host);
                TuiOutsideFixtures.Field<InputField>(form, "What should it know? (optional)").Value = "The runner is back.";
                host.Press("ctrl+s");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", One + "/wake") == 1, "woken");
                TuiCase.Contains(stub.Last("POST", One + "/wake").Body, "The runner is back.", "told");
                host.SettleRequests();
                host.Press("p");
                form = TuiOutsideFixtures.Form(host);
                TuiOutsideFixtures.Field<InputField>(form, "Reason (optional)").Value = "Holidays";
                host.Press("ctrl+s");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", One + "/pause") == 1, "paused");
                TuiCase.Contains(stub.Last("POST", One + "/pause").Body, "Holidays", "reason");

                StandingOrder held = TuiStandingFixtures.Order();
                held.HeldByWakeId = "wak_2";
                held.HeldCondition = "May I raise the runner limit?";
                held.LastOutcome = WakeOutcomeEnum.Attention;
                stub.Json("GET", One, ArmadaJson.Serialize(TuiStandingFixtures.Detail(held, TuiStandingFixtures.Night())));
                host.Tui.Context.Navigate("/");
                host.Tui.Context.Navigate("/standing-orders/sor_1");
                AssertTrue(host.WaitForText("May I raise the runner limit?"), "what it asks\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "None until somebody answers it in Needs You", "why it does not look");
                host.Press("p");
                form = TuiOutsideFixtures.Form(host);
                TuiOutsideFixtures.Field<InputField>(form, "Answer (optional)").Value = "Yes, to four.";
                host.Press("ctrl+s");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", One + "/resume") == 1, "goes on");
                TuiCase.Contains(stub.Last("POST", One + "/resume").Body, "Yes, to four.", "answer");
            }));

            cases.Add(TuiCase.Sync(Suite, "overnight", "The night is readable: the interval over time, what each wake did, and Quiet ones muted", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(TuiStandingFixtures.Server(), "/standing-orders/sor_1?tab=wakes");
                AssertTrue(host.WaitForText("I started a fix"), "what it did\n" + host.Screen());
                StandingOrderScreen screen = TuiEntityFixtures.Screen<StandingOrderScreen>(host);
                AssertEqual(7, screen.Chart.Wakes.Count, "drawn");
                AssertEqual("wak_1", screen.Chart.Wakes[0].Id, "oldest first");
                AssertTrue(WakeIntervalChart.BarRows(240, 15, 1440, 6) > WakeIntervalChart.BarRows(15, 15, 1440, 6), "a longer wait is a taller bar");
                AssertEqual(6, WakeIntervalChart.BarRows(1440, 15, 1440, 6), "the longest wait fills it");
                AssertTrue(WakeIntervalChart.BarRows(15, 15, 1440, 6) >= 1, "the shortest is seen");
                AssertEqual(6, Enum.GetValues<WakeOutcomeEnum>().Select(o => WakeIntervalChart.Mark(o)).Distinct().Count(), "a mark per outcome; the two that wait for somebody share one");
                AssertEqual("", WakeText.Status(WakeOutcomeEnum.Quiet), "quiet is not coloured");
            }));

            cases.Add(TuiCase.Sync(Suite, "why_it_woke", "A wake says why it happened, how long it had waited and what that means for the next one", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/wakes/wak_7");
                AssertTrue(host.WaitForText("Its schedule"), "why\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "2 h", "how long it had waited");
                TuiCase.Contains(host.Screen(), "After a quiet wake it waits twice as long", "what it means");
                host.Press("o");
                AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen is StandingOrderScreen), "opens the order");
            }));

            cases.Add(TuiCase.Sync(Suite, "wakes_list", "The list of wakes filters by outcome and opens one", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=orders&view=wakes&order=sor_1&outcome=Acted");
                AssertTrue(host.WaitForText("The fix landed"), "listed\n" + host.Screen());
                WakeEnumerateRequest asked = stub.LastBody<WakeEnumerateRequest>("POST", "/api/v1/wakes/enumerate");
                AssertEqual("sor_1", asked.StandingOrderId, "order");
                AssertEqual(WakeOutcomeEnum.Acted, asked.Outcome, "outcome");
                host.Press("enter");
                AssertTrue(host.PumpUntil(() => host.Tui.Shell.Screen is WakeScreen), "opens");
            }));

            cases.Add(TuiCase.Sync(Suite, "revisions", "The revisions show what changed in the order", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(TuiStandingFixtures.Server(), "/standing-orders/sor_1?tab=revisions");
                StandingOrderScreen screen = TuiEntityFixtures.Screen<StandingOrderScreen>(host);
                AssertTrue(host.PumpUntil(() => screen.Revisions.Grid.Current != null), "listed\n" + host.Screen());
                host.Press("d");
                AssertTrue(host.WaitForText("say when it breaks"), "difference\n" + host.Screen());
            }));

            cases.Add(TuiCase.Sync(Suite, "lengths", "Times are read and written the way a person types them", () =>
            {
                AssertEqual("15m", WakeText.Typed(15), "minutes");
                AssertEqual("2h", WakeText.Typed(120), "hours");
                AssertEqual("1d", WakeText.Typed(1440), "days");
                foreach (int minutes in new[] { 5, 15, 90, 120, 1440, 10080 })
                {
                    AssertEqual(minutes, WakeText.ParseLength(WakeText.Typed(minutes)), "round trip");
                }

                AssertNull(WakeText.ParseLength("soon"), "not a time");
                AssertNull(WakeText.ParseLength(""), "no value");
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI standing orders and wakes", cases: cases);
        }
    }
}
