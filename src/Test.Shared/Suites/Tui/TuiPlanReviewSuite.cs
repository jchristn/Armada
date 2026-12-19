namespace Test.Shared.Suites.Tui
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Configuration;
    using Armada.Tui.Screens.Plans;
    using Armada.Tui.Widgets;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Plan review and the sizes of an employee (AG-6.24): who does each slice and why it fits, moving one to another employee, and the set size beside the measured one.
    /// </summary>
    public sealed class TuiPlanReviewSuite : IArmadaTestSuite
    {
        private const string Suite = "Tui.PlanReview";
        private const string Address = "/plans/" + TuiPlanningFixtures.PlanId;
        private const string FitPath = "/api/v1/plans/" + TuiPlanningFixtures.PlanId + "/fit";
        private const string SecondSlice = "/api/v1/plans/" + TuiPlanningFixtures.PlanId + "/slices/2/target";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(TuiCase.Sync(Suite, "slices_explained", "Each slice shows its employee, captain, tier, estimate and fit, and the selected one says why in sentences", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(TuiPlanningFixtures.Server(), Address);
                AssertTrue(host.WaitForText("2 of 4 slices do not fit. 1 other problem"), "summary\n" + host.Screen());
                string frame = host.Screen();
                foreach (string text in new[] { "Add the export button", "Engineer", "Small one", "Economy", "2 files, 8 steps", "Fits", "Too large", "No captain can take it", "Size not checked" }) TuiCase.Contains(frame, text, "grid");
                TuiCase.Contains(frame, "Its size is inside what Engineer does reliably: 3 files, 12 steps, 32,000 tokens of context.", "why it fits");
                TuiCase.Contains(frame, "Engineer builds this slice and cannot also check it", "the problem of the slice");
                TuiCase.Contains(frame, "The plan named them", "who chose");
                TuiCase.Contains(frame, "Senior Engineer", "who checks it, by name");
                host.Press("down");
                TuiCase.Contains(host.Screen(), "and the limit is 3 files, 12 steps,", "which number is over");
                TuiCase.Contains(host.Screen(), "Split it, or give it to an employee or captain that does larger work.", "what to do");
                host.Press("down");
                TuiCase.Contains(host.Screen(), "Small one: is Economy and the slice asks for Premium", "which captain cannot");
                host.Press("down");
                TuiCase.Contains(host.Screen(), "It has no estimate, so nobody knows whether it is too large. It can still be dispatched.", "unknown");
            }));

            cases.Add(TuiCase.Sync(Suite, "slice_moves_and_mark_changes", "Giving a slice to another employee sends only what changed and shows the new fit at once", () =>
            {
                StubHttpHandler stub = TuiPlanningFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, Address);
                AssertTrue(host.WaitForText("Move every invoice"), "slices");
                PlanReviewScreen screen = TuiEntityFixtures.Screen<PlanReviewScreen>(host);
                host.Press("down").Press("w");
                FormModal form = TuiOutsideFixtures.Form(host);
                TuiCase.Contains(host.Screen(), "It needs the Build duty.", "what it needs");
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Choose an employee, a tier or a captain."), "nothing chosen: " + form.Error);
                SelectField<string> employee = TuiOutsideFixtures.Field<SelectField<string>>(form, "Employee");
                AssertTrue(host.PumpUntil(() => employee.Options.Count == 2), "only those who may build, without the one that has it");
                employee.Choose(employee.Options[1]);
                host.Press("ctrl+s");
                AssertTrue(TuiPlanningFixtures.Toasted(host, "Slice 2: was \"Too large\", now \"Fits\"."), "said\n" + host.Screen());
                SliceTargetRequest sent = stub.LastBody<SliceTargetRequest>("PUT", SecondSlice);
                AssertEqual("emp_senior", sent.Employee, "employee");
                AssertNull(sent.Tier, "tier left alone");
                AssertNull(sent.CaptainTarget, "captain left alone");
                AssertEqual(2, screen.Slices.Current!.Slice, "the selection stays");
                AssertEqual(SliceFitResultEnum.Fits, screen.Slices.Current!.Result, "the mark changed");
                TuiCase.Contains(host.Screen(), "A person chose them", "who chose");
            }));

            cases.Add(TuiCase.Sync(Suite, "refused_change_stays_open", "What the server refuses is said in the form, which stays open", () =>
            {
                StubHttpHandler stub = TuiPlanningFixtures.Server();
                stub.Json("PUT", SecondSlice, "{\"Error\":\"Conflict\",\"Message\":\"Plan msn_plan is dispatched already. Change the mission of the slice instead.\"}", HttpStatusCode.Conflict);
                using TuiTestHost host = TuiEntityFixtures.Open(stub, Address);
                AssertTrue(host.WaitForText("Move every invoice"), "slices");
                host.Press("down").Press("w");
                FormModal form = TuiOutsideFixtures.Form(host);
                SelectField<CaptainTierEnum?> tier = TuiOutsideFixtures.Field<SelectField<CaptainTierEnum?>>(form, "Tier");
                tier.Choose(tier.Options.Last());
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error != null), "refused");
                TuiCase.Contains(host.Screen(), "dispatched already", "why");
                AssertTrue(host.App.Modals.Top is FormModal, "open");
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "dispatched_or_not_allowed", "A dispatched plan and a person who administers nothing are offered no change", () =>
            {
                StubHttpHandler stub = TuiPlanningFixtures.Server();
                Mission dispatched = TuiPlanningFixtures.PlanMission();
                dispatched.Status = MissionStatusEnum.Complete;
                dispatched.FanOutCompletedUtc = TuiPlanningFixtures.When;
                stub.Json("GET", "/api/v1/missions/" + TuiPlanningFixtures.PlanId, ArmadaJson.Serialize(dispatched));
                using (TuiTestHost host = TuiEntityFixtures.Open(stub, Address))
                {
                    AssertTrue(host.WaitForText("Add the export button"), "slices");
                    PlanReviewScreen screen = TuiEntityFixtures.Screen<PlanReviewScreen>(host);
                    AssertFalse(screen.VisibleActions().Contains("change"), "no change");
                    host.Press("w").Press("enter");
                    AssertNull(host.App.Modals.Top, "no form");
                    screen.ShowPanel("plan");
                    host.Pump();
                    TuiCase.Contains(host.Screen(), "This plan is dispatched. Its slices are missions now; change those instead.", "said");
                }

                using (TuiTestHost host = TuiEntityFixtures.Open(TuiPlanningFixtures.Server(true), Address))
                {
                    AssertTrue(host.WaitForText("Add the export button"), "read by anyone");
                    AssertFalse(TuiEntityFixtures.Screen<PlanReviewScreen>(host).VisibleActions().Contains("change"), "no change");
                }
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "no_plan_yet", "A Plan stage without a plan says so, and a plan without slices too", () =>
            {
                StubHttpHandler stub = TuiPlanningFixtures.Server();
                stub.Json("GET", FitPath, "{\"Error\":\"Conflict\",\"Message\":\"Plan msn_plan has no plan yet. Wait for its Plan stage to submit one.\"}", HttpStatusCode.Conflict);
                using (TuiTestHost host = TuiEntityFixtures.Open(stub, Address)) AssertTrue(host.WaitForText("has no plan yet"), "said\n" + host.Screen());
                stub.Json("GET", FitPath, ArmadaJson.Serialize(new PlanFitReport { PlanId = TuiPlanningFixtures.PlanId }));
                using (TuiTestHost host = TuiEntityFixtures.Open(stub, Address)) AssertTrue(host.WaitForText("This plan has no slices."), "empty\n" + host.Screen());
            }, TestTags.Negative));

            cases.Add(TuiCase.Sync(Suite, "from_the_mission", "A Plan mission leads to its review with one key", () =>
            {
                using TuiTestHost host = TuiEntityFixtures.Open(TuiPlanningFixtures.Server(), "/missions/" + TuiPlanningFixtures.PlanId);
                AssertTrue(host.WaitForText("[ Review Plan s ]"), "offered\n" + host.Screen());
                host.Press("s");
                AssertTrue(host.PumpUntil(() => host.Tui.Context.Router.Current!.Path == Address), "opened");
            }));

            cases.Add(TuiCase.Sync(Suite, "sizes_beside_measured", "An employee shows the size somebody set beside the measured one; a person can take the measured one over, change or remove it", () =>
            {
                const string path = "/api/v1/employees/emp_eng/envelopes";
                StubHttpHandler stub = TuiPlanningFixtures.Server();
                using TuiTestHost host = TuiEntityFixtures.Open(stub, "/employees/emp_eng?tab=limits");
                AssertTrue(host.WaitForText("3 files, 12 steps"), "set\n" + host.Screen());
                TuiCase.Contains(host.Screen(), "8 files, 40 steps", "measured");
                TuiCase.Contains(host.Screen(), "9 of 10", "how often");
                TuiCase.Contains(host.Screen(), "Not enough work yet", "too little to say");
                EmployeeScreen screen = TuiEntityFixtures.Screen<EmployeeScreen>(host);
                host.Press("a");
                TuiCase.Contains(TuiPlanningFixtures.Confirmation(host, "Use the measured size?").Message, "8 files, 40 steps, 64,000 tokens of context", "what changes");
                AssertEqual(0, stub.CountFor("PUT", path), "nothing before yes");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("PUT", path) == 1, "taken over");
                AssertTrue(stub.LastBody<EmployeeEnvelopeRequest>("PUT", path).AcceptMeasured, "measured");
                host.SettleRequests();
                host.Press("n");
                FormModal form = TuiOutsideFixtures.Form(host);
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Write at least one number."), "empty: " + form.Error);
                TuiOutsideFixtures.Field<InputField>(form, "Most files").Value = "-2";
                host.Press("ctrl+s");
                AssertTrue(host.PumpUntil(() => form.Error == "Write whole numbers above zero, or leave a field empty."), "negative: " + form.Error);
                TuiOutsideFixtures.Field<InputField>(form, "Most files").Value = "5";
                host.Press("ctrl+s");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("PUT", path) == 2, "set");
                EmployeeEnvelopeRequest set = stub.LastBody<EmployeeEnvelopeRequest>("PUT", path);
                AssertEqual(5, set.MaxFiles, "files");
                AssertNull(set.MaxSteps, "no limit for steps");
                AssertEqual(DutyEnum.Build, set.Duty, "its only duty is chosen");
                TuiEntityFixtures.WaitFor(host, () => host.App.Modals.Top == null && screen.Envelope.Grid.Current != null, "closed");
                host.SettleRequests();
                host.Press("x");
                TuiPlanningFixtures.Confirmation(host, "Remove this size?");
                host.Press("y");
                TuiEntityFixtures.WaitFor(host, () => stub.CountFor("PUT", path) == 3, "removed");
                AssertNull(stub.LastBody<EmployeeEnvelopeRequest>("PUT", path).MaxFiles, "an empty size removes it");
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "TUI plan review", cases: cases);
        }
    }
}
