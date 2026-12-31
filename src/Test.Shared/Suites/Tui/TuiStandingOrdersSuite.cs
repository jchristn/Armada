namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Client.Localization;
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

            cases.Add(TuiCase.Sync(Suite, "worker_choice", "An order that dispatches work names a duty in place of a pipeline, and its page says who does the work", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                stub.Page("/api/v1/employees/enumerate", TuiStandingFixtures.List(TuiStandingFixtures.Ada(), TuiStandingFixtures.DevOps()));
                StandingOrder dispatches = TuiStandingFixtures.Order();
                dispatches.Definition.Action = StandingOrderActionEnum.Dispatch;
                dispatches.Definition.VesselId = "vsl_web";
                dispatches.Definition.WorkDuty = DutyEnum.Operate;
                stub.Json("GET", Orders + "/sor_1", ArmadaJson.Serialize(TuiStandingFixtures.Detail(dispatches, new List<Wake>())));
                using (TuiTestHost host = TuiEntityFixtures.Open(stub, "/standing-orders/sor_1"))
                    AssertTrue(host.WaitForText("Whoever holds the duty: Operate"), "the page says it\n" + host.Screen());

                using (TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=orders"))
                {
                    AssertTrue(host.WaitForText("Nightly build"), "listed");
                    host.Press("n");
                    FormModal form = TuiOutsideFixtures.Form(host);
                    foreach (KeyValuePair<string, string> choice in new Dictionary<string, string> { ["Who keeps an eye on it?"] = "emp_ada", ["What a wake does"] = "Dispatch", ["Vessel"] = "vsl_web", ["Who does the work"] = "duty:Operate" })
                    {
                        SelectField<string> field = TuiOutsideFixtures.Field<SelectField<string>>(form, choice.Key);
                        field.Choose(field.Options.First(o => o.Value == choice.Value));
                    }

                    TuiOutsideFixtures.Field<TextAreaField>(form, "What should it keep an eye on?").Value = "Build the image every night.";
                    host.Press("ctrl+s");
                    TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", Orders) == 1, "created");
                    StandingOrderRequest sent = stub.LastBody<StandingOrderRequest>("POST", Orders);
                    AssertEqual(DutyEnum.Operate, sent.WorkDuty, "duty");
                    AssertTrue(String.IsNullOrEmpty(sent.WorkEmployee) && String.IsNullOrEmpty(sent.Pipeline), "nobody else is named");
                }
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
                TuiCase.Contains(form.Error ?? "", "more often than every 5 minutes, and you asked for 1 min", "the floor");
                TuiCase.Contains(form.Error ?? "", "uses your allowance", "why");
                TuiCase.Contains(form.Error ?? "", "use a trigger", "what to do");
                foreach (string[] bad in new[] { new[] { "* * * * *", "less than 5 minutes apart" }, new[] { "0 0 30 2 *", "These times never come" }, new[] { "every morning", "not a cron expression" } })
                {
                    SelectField<string> schedule = TuiOutsideFixtures.Field<SelectField<string>>(form, "When it wakes");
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

            cases.Add(TuiCase.Sync(Suite, "one_time_wake", "A person reads what wakes an employee, sets a one-time wake with the keyboard, and cancels one that waits", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                Wake waiting = TuiStandingFixtures.Waiting(DateTime.UtcNow.AddHours(2));
                stub.Json("POST", "/api/v1/wakes", ArmadaJson.Serialize(waiting));
                stub.Json("GET", "/api/v1/wakes/wak_once", ArmadaJson.Serialize(waiting));
                stub.Json("POST", "/api/v1/wakes/wak_once/cancel", ArmadaJson.Serialize(waiting));
                stub.Page("/api/v1/wakes/enumerate", TuiStandingFixtures.List(waiting));
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_ada");
                AssertTrue(host.WaitForText("Nothing wakes it"), "what wakes it\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "1 standing order is a draft", "what could");
                host.Press("W");
                FormModal form = TuiOutsideFixtures.Form(host);
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Write what it should look at or do then."), "a note: " + form.Error);
                TuiOutsideFixtures.Field<TextAreaField>(form, "What it should look at or do").Value = "Check release 4.";
                TuiOutsideFixtures.Field<InputField>(form, "Wake it after").Value = "soon";
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Enter a time such as 30m, 2h or 1d."), "a time: " + form.Error);
                TuiOutsideFixtures.Field<InputField>(form, "Wake it after").Value = "2h";
                host.Press("ctrl+s");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/wakes") == 1, "set");
                ScheduleWakeRequest sent = stub.LastBody<ScheduleWakeRequest>("POST", "/api/v1/wakes");
                AssertEqual("emp_ada 120 Check release 4.", sent.EmployeeId + " " + sent.AfterMinutes + " " + sent.Note, "sent");

                host.Tui.Context.Navigate("/organization?tab=orders&view=wakes");
                AssertTrue(host.WaitForText("Check release 4."), "listed\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "Waiting", "its state");
                host.Tui.Context.Navigate("/wakes/wak_once");
                AssertTrue(host.WaitForText("It waits for its time."), "page\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "Check release 4.", "note");
                host.Press("x");
                AssertTrue(host.WaitForText("Cancel this wake?"), "asks first\n" + host.Screen());
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("POST", "/api/v1/wakes/wak_once/cancel") == 1, "cancelled");
                AssertEqual(0, stub.CountFor("GET", "/api/v1/standing-orders/"), "no order is asked for");
                waiting.State = WakeStateEnum.Ended;
                waiting.Outcome = WakeOutcomeEnum.Skipped;
                waiting.EndedUtc = waiting.DueUtc.AddHours(-1);
                AssertEqual("Cancelled", OneTimeWakeText.Outcome(waiting), "ended before its time");
                waiting.EndedUtc = waiting.DueUtc.AddSeconds(5);
                AssertEqual(WakeText.Outcome(WakeOutcomeEnum.Skipped), OneTimeWakeText.Outcome(waiting), "passed over at its time");
            }));

            cases.Add(TuiCase.Sync(Suite, "revisions", "The revisions show what changed in the order", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(TuiStandingFixtures.Server(), "/standing-orders/sor_1?tab=revisions");
                StandingOrderScreen screen = TuiEntityFixtures.Screen<StandingOrderScreen>(host);
                AssertTrue(host.PumpUntil(() => screen.Revisions.Grid.Current != null), "listed\n" + host.Screen());
                host.Press("d");
                AssertTrue(host.WaitForText("say when it breaks"), "difference\n" + host.Screen());
            }));

            cases.Add(TuiCase.Sync(Suite, "wake_sentences", "The order form, its dialogs and the list say wake where the dashboard does, never look", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/organization?tab=orders");
                AssertTrue(host.WaitForText("Nightly build"), "listed\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "Duties that employees keep without being asked.", "the list says what orders are");
                host.Press("n");
                FormModal form = TuiOutsideFixtures.Form(host);
                SelectField<string> schedule = TuiOutsideFixtures.Field<SelectField<string>>(form, "When it wakes");
                SelectField<string> action = TuiOutsideFixtures.Field<SelectField<string>>(form, "What a wake does");
                SelectField<string> missed = TuiOutsideFixtures.Field<SelectField<string>>(form, "After the server was down");
                AssertEqual("Wakes the employee, which decides what to do|Sends the same work to a vessel each time", String.Join("|", action.Options.Select(o => o.Label)), "what a wake does");
                AssertEqual("Waits for the next time|Wakes once for what it missed", String.Join("|", missed.Options.Select(o => o.Label)), "after the server was down");
                AssertEqual("A standing order lets an employee look after something by itself. Every wake runs an agent and uses your allowance.", form.Intro, "the form says what a wake costs");
                AssertNotNull(schedule, "schedule");

                ITextLocalizer loc = host.Tui.Context.Loc;
                DateTime now = new DateTime(2026, 12, 19, 12, 0, 0, DateTimeKind.Utc);
                string floor = StandingOrderDialogs.ScheduleProblem(loc, new StandingOrderDefinition { MinIntervalMinutes = 1, MaxIntervalMinutes = 60 }, now) ?? "";
                AssertEqual("An order cannot wake an employee more often than every 5 minutes, and you asked for 1 min. Every wake runs an agent and uses your allowance. To react at once when something happens, use a trigger.", floor, "the floor");
                AssertEqual("An order wakes its employee at least once every 7 days (10080 minutes).", StandingOrderDialogs.ScheduleProblem(loc, new StandingOrderDefinition { MinIntervalMinutes = 60, MaxIntervalMinutes = 20000 }, now), "the ceiling");
                AssertEqual("Write a cron expression with five fields: minute, hour, day, month and weekday.", StandingOrderDialogs.ScheduleProblem(loc, new StandingOrderDefinition { Schedule = StandingOrderScheduleEnum.Cron, CronExpression = "" }, now), "no cron");
                string often = StandingOrderDialogs.ScheduleProblem(loc, new StandingOrderDefinition { Schedule = StandingOrderScheduleEnum.Cron, CronExpression = "* * * * *" }, now) ?? "";
                TuiCase.Contains(often, "Every wake runs an agent and uses your allowance.", "too often");
                foreach (string said in new[] { floor, often, form.Intro })
                {
                    TuiCase.NotContains(said, "Every look", "the old word");
                    TuiCase.NotContains(said, "Each look", "the old word");
                }

                host.Press("esc");
                host.SettleRequests();
                if (host.App.Modals.Top is ConfirmDialog) host.Press("y");
                host.Tui.Context.Navigate("/standing-orders/sor_1");
                AssertTrue(host.WaitForText("Keep the nightly build green"), "page\n" + host.Screen());
                host.Press("k");
                form = TuiOutsideFixtures.Form(host);
                AssertEqual("This does not change its schedule.", form.Intro, "wake now");
                host.Press("esc");
                StandingOrder paused = TuiStandingFixtures.Order();
                paused.State = StandingOrderStateEnum.Paused;
                FormModal resume = new StandingOrderDialogs(host.Tui.Context).Resume(paused);
                AssertEqual("It wakes again soon, and as often as it may, until things are quiet.", resume.Intro, "letting it go on");

                using (TuiTestHost narrow = TuiEntityFixtures.Open(stub, "/organization?tab=orders", 80, 24))
                {
                    TuiPlanningFixtures.InGerman(narrow);
                    narrow.Tui.Context.Navigate("/");
                    narrow.Tui.Context.Navigate("/organization?tab=orders");
                    AssertTrue(narrow.WaitForText("Nightly build"), "listed in German\n" + narrow.Screen());
                    TuiUxCaptureSuite.Save(narrow, "standing-orders-list-de-80x24");
                    narrow.Press("n");
                    TuiOutsideFixtures.Form(narrow);
                    narrow.Pump();
                    string frame = TuiUxCaptureSuite.Save(narrow, "standing-order-form-de-80x24");
                    TuiCase.Contains(frame, "verbraucht Ihr Kontingent", "the form says what a wake costs, in German at 80 columns\n" + frame);
                    for (int i = 0; i < 7; i++) narrow.Press("tab");
                    narrow.Pump();
                    TuiUxCaptureSuite.Save(narrow, "standing-order-form-de-80x24-schedule");
                }
            }));

            cases.Add(TuiCase.Sync(Suite, "dashboard_words", "The order page and list use the dashboard's words: Next wake, Last wake, and a cron schedule in words", () =>
            {
                StubHttpHandler stub = TuiStandingFixtures.Server();
                StandingOrder weekly = TuiStandingFixtures.Order();
                weekly.Definition.Schedule = StandingOrderScheduleEnum.Cron;
                weekly.Definition.CronExpression = "0 6 * * 1";
                stub.Json("GET", One, ArmadaJson.Serialize(TuiStandingFixtures.Detail(weekly, TuiStandingFixtures.Night())));
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/standing-orders/sor_1");
                AssertTrue(host.WaitForText("Keep the nightly build green"), "page\n" + host.Screen());
                string frame = host.Screen();
                ActivitySystem.TuiScreenDump.Write("standing-order-words", frame);
                TuiCase.Contains(frame, "Next wake", "when it wakes next");
                TuiCase.Contains(frame, "Last wake", "what the last wake found");
                TuiCase.Contains(frame, "Every Monday at 06:00 (UTC)", "the schedule in words\n" + frame);
                TuiCase.NotContains(frame, "Next look", "the old word");
                TuiCase.NotContains(frame, "0 6 * * 1", "no raw cron line");
                using (TuiTestHost narrow = TuiEntityFixtures.Open(stub, "/standing-orders/sor_1", 80, 24))
                {
                    TuiPlanningFixtures.InGerman(narrow);
                    narrow.Tui.Context.Navigate("/");
                    narrow.Tui.Context.Navigate("/standing-orders/sor_1");
                    AssertTrue(narrow.WaitForText("Jeden Montag um 06:00 (UTC)"), "the schedule in German at 80 columns\n" + narrow.Screen());
                    ActivitySystem.TuiScreenDump.Write("standing-order-words-de", narrow.Screen());
                }

                weekly.Definition.CronExpression = "*/15 9-17 * * 1-5";
                AssertEqual("Cron */15 9-17 * * 1-5 (UTC)", WakeText.Schedule(host.Tui.Context.Loc, weekly.Definition, 15, 1440), "a cron line the form does not name");
                weekly.Definition.CronExpression = "30 7 * * 1-5";
                weekly.Definition.TimeZone = "Europe/Paris";
                AssertEqual("Monday to Friday at 07:30 (Europe/Paris)", WakeText.Schedule(host.Tui.Context.Loc, weekly.Definition, 15, 1440), "weekdays");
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
