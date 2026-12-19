namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Routing;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-6.1 to AG-6.3 over a real organization: envelopes and who sets them, the validator's organization checks, slice
    /// targets, and a Plan stage whose plan is sent back once, escalated, or dispatched with its choices.
    /// </summary>
    public sealed class PlanFitSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.PlanFit";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                OrgCase("envelope_set_replace_clear", "An envelope is set, replaced by the same scope and cleared by one without limits", TestTags.Positive, EnvelopeSetAsync),
                OrgCase("envelope_refusals", "A value out of range, a stranger, someone without rights and nothing measured are refused", TestTags.Negative, EnvelopeRefusalsAsync),
                OrgCase("measured_envelope_accepted", "Ten finished slices measure an envelope, and accepting it configures it", TestTags.Positive, MeasuredAsync),
                OrgCase("validator_findings", "Unknown and unqualified employees, a builder that verifies and a captain out of scope each give a finding", TestTags.Negative, ValidatorFindingsAsync),
                OrgCase("preview_changes_nothing", "A preview answers the fit of each slice with the vessel's ceiling, and writes nothing", TestTags.Positive, PreviewAsync),
                OrgCase("tool_authority", "set_employee_envelope needs the Envelope class, and set_slice_target ChooseCaptain that reaches the tier", TestTags.Negative, ToolAuthorityAsync),
                PlanCase("sent_back_after_format_repair", "A planner whose format was repaired before still gets the fit check's one send-back", TestTags.Positive, SentBackAfterRepairAsync),
                PlanCase("sent_back_once_then_escalated", "A plan too large is sent back once; the second fails the stage and tells the executive", TestTags.Reliability, SentBackAsync),
                PlanCase("cheapest_tier_first", "Slices that name no tier go to the lowest tier whose envelope fits, also on a captain whose tier comes from its model", TestTags.Positive, CheapestAsync),
                OrgCase("dispatch_is_cheapest_first", "A dispatch with estimates goes to the cheapest employee and tier that fit, and a workspace that cannot be made writes nothing", TestTags.Positive, DispatchAsync),
                PlanCase("no_executive_fails_for_a_person", "Without an executive the second failure fails the stage and notes nobody", TestTags.Reliability, NoExecutiveAsync, false),
                PlanCase("choices_reach_missions", "A plan that fits dispatches with its employee, captain target, tier and verifier", TestTags.Positive, ChoicesAsync),
                PlanCase("slice_target_wins", "A person's slice target wins over the planner's, and is refused once the plan is dispatched", TestTags.Positive, SliceTargetAsync),
                PlanCase("plan_without_fields_is_v4", "A plan without slice fields dispatches as before and records nothing", TestTags.Positive, PlainPlanAsync),
                PlanCase("prompt_lists_employees", "The Plan prompt lists employees with envelopes, fewer for Lean and Compact, and nothing for built-ins alone", TestTags.Positive, PromptAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Envelopes, slices and the fit check (AG-6.1 to AG-6.3)", cases);
        }

        private static async Task EnvelopeSetAsync(AuthorityFixture fx)
        {
            EmployeeEnvelopeService envelopes = new EmployeeEnvelopeService(fx.Db);
            await envelopes.SetAsync(fx.Admin, fx.Builder.Id, new EmployeeEnvelopeRequest { Duty = DutyEnum.Build, Tier = CaptainTierEnum.Economy, MaxFiles = 3, Capabilities = new List<string> { "Tools" }, Reason = "Local model" });
            CaptainTarget mux = new CaptainTarget { Kind = CaptainTargetKindEnum.Runtime, Runtime = AgentRuntimeEnum.Mux, Model = "qwen" };
            EmployeeEnvelopeView view = await envelopes.SetAsync(fx.Admin, "Builder", new EmployeeEnvelopeRequest { CaptainTarget = mux, MaxSteps = 12 });
            AssertEqual(2, view.Configured.Count);
            AssertEqual("qwen", view.Configured[0].CaptainTarget!.Model, "a captain target comes first");
            EmployeeEnvelope economy = view.Configured[1];
            AssertEqual("tools", economy.Capabilities.Single());
            AssertEqual("Local model", economy.Reason);
            AssertEqual(fx.Admin.UserId, economy.SetByUserId);
            view = await envelopes.SetAsync(fx.Admin, fx.Builder.Id, new EmployeeEnvelopeRequest { Duty = DutyEnum.Build, Tier = CaptainTierEnum.Economy, MaxFiles = 5 });
            AssertEqual(5, view.Configured.Single(c => c.Tier != null).MaxFiles, "replaced, not added");
            view = await envelopes.SetAsync(fx.Admin, fx.Builder.Id, new EmployeeEnvelopeRequest { Duty = DutyEnum.Build, Tier = CaptainTierEnum.Economy });
            AssertEqual(1, view.Configured.Count, "cleared");
            AssertEqual(1, (await envelopes.ReadAsync(fx.Admin, fx.Builder.Id)).Configured.Count);
        }

        private static async Task EnvelopeRefusalsAsync(AuthorityFixture fx)
        {
            EmployeeEnvelopeService envelopes = new EmployeeEnvelopeService(fx.Db);
            await AssertThrowsAsync<ArgumentException>(() => envelopes.SetAsync(fx.Admin, fx.Builder.Id, new EmployeeEnvelopeRequest { MaxFiles = 0 }));
            await AssertThrowsAsync<ArgumentException>(() => envelopes.SetAsync(fx.Admin, fx.Builder.Id, new EmployeeEnvelopeRequest { Capabilities = new List<string> { "telepathy" } }));
            await AssertThrowsAsync<ArgumentException>(() => envelopes.SetAsync(fx.Admin, fx.Builder.Id, new EmployeeEnvelopeRequest { Duty = DutyEnum.Build, AcceptMeasured = true }));
            await AssertThrowsAsync<KeyNotFoundException>(() => envelopes.ReadAsync(fx.Employees.AdminB, fx.Builder.Id), "another tenant");
            await AssertThrowsAsync<UnauthorizedAccessException>(() => envelopes.SetAsync(fx.Employees.UserA, fx.Builder.Id, new EmployeeEnvelopeRequest { MaxFiles = 2 }), "a person who may not edit it");
        }

        private static async Task MeasuredAsync(AuthorityFixture fx)
        {
            EmployeeEnvelopeService envelopes = new EmployeeEnvelopeService(fx.Db);
            for (int i = 0; i < 10; i++)
                await fx.Db.StageOutcomes.CreateAsync(new StageOutcome
                {
                    TenantId = EmployeeFixture.TenantA, MissionId = "msn_measured_" + i, EmployeeId = fx.Builder.Id, EmployeeName = fx.Builder.Name, Duty = DutyEnum.Build, CaptainId = "cpt_measured",
                    Runtime = AgentRuntimeEnum.ClaudeCode, Attempt = 1, Disposition = i == 0 ? StageDispositionEnum.Failed : StageDispositionEnum.Completed,
                    FailureKind = i == 0 ? MissionFailureKindEnum.NoOp : null, StageCheckStatus = i == 0 ? StageCheckStatusEnum.Failed : StageCheckStatusEnum.Passed,
                    CaptainTier = CaptainTierEnum.Economy, SizeBand = SizeBands.Of(2, 8, null), StartedUtc = DateTime.UtcNow.AddMinutes(i - 30), EndedUtc = DateTime.UtcNow.AddMinutes(i - 20)
                });

            EnvelopeMeasurement measured = (await envelopes.ReadAsync(fx.Admin, fx.Builder.Id)).Measured.Single();
            AssertEqual(SizeBandEnum.Small, measured.SizeBand, measured.Summary);
            AssertEqual(9, measured.FirstPassCount);
            AssertFalse(measured.Accepted, "advice until accepted");
            EmployeeEnvelopeView view = await envelopes.SetAsync(fx.Admin, fx.Builder.Id, new EmployeeEnvelopeRequest { Duty = DutyEnum.Build, Tier = CaptainTierEnum.Economy, AcceptMeasured = true });
            AssertEqual(EnvelopeSourceEnum.AcceptedMeasured, view.Configured.Single().Source);
            AssertEqual(3, view.Configured.Single().MaxFiles, "the limit of the Small band");
            AssertTrue(view.Measured.Single().Accepted, "accepted");
        }

        private static async Task ValidatorFindingsAsync(AuthorityFixture fx)
        {
            PlanFitService plans = new PlanFitService(fx.Db);
            await fx.Employees.CaptainAsync("anyone");
            await fx.GrantAsync(fx.Director, AuthorityKindEnum.ChooseCaptain, null, new AuthorityScope(AuthorityScopeKindEnum.Tier, "Economy"));
            ArchitectPlan plan = PlanFitHarness.PlanOf(1, 1, 1, 1, 1);
            plan.Missions[0].Employee = "Nobody";
            plan.Missions[1].Employee = fx.Builder.Id;
            plan.Missions[1].Duty = "Judge";
            plan.Missions[2].Employee = fx.Builder.Name;
            plan.Missions[2].Verifier = fx.Builder.Id;
            plan.Missions[3].Tier = "Premium";
            plan.Missions[4].Verifier = "Nobody";
            PlanFitReport report = await plans.PreviewAsync(fx.Admin, new PlanFitPreviewRequest { Plan = plan, Executive = "Director" });
            AssertFalse(report.Fits, report.Summary);
            AssertFinding(report, 1, "missions[1].employee", PlanSliceFindingCodeEnum.UnknownEmployee);
            AssertFinding(report, 2, "missions[2].employee", PlanSliceFindingCodeEnum.EmployeeLacksDuty);
            AssertFinding(report, 3, "missions[3].verifier", PlanSliceFindingCodeEnum.EmployeeLacksDuty);
            AssertFinding(report, 4, "missions[4].tier", PlanSliceFindingCodeEnum.CaptainOutOfScope);
            AssertFinding(report, 5, "missions[5].verifier", PlanSliceFindingCodeEnum.UnknownVerifier);
            fx.Builder.Duties = new List<DutyEnum> { DutyEnum.Build, DutyEnum.Judge };
            await fx.Db.Employees.UpdateAsync(fx.Builder);
            AssertFinding(await plans.PreviewAsync(fx.Admin, new PlanFitPreviewRequest { Plan = plan }), 3, "missions[3].verifier", PlanSliceFindingCodeEnum.VerifierIsBuilder);
        }

        private static async Task PreviewAsync(AuthorityFixture fx)
        {
            PlanFitService plans = new PlanFitService(fx.Db);
            await fx.Employees.CaptainAsync("anyone");
            fx.Vessel1.WorkerEnvelope = new WorkerEnvelope { MaxFiles = 4 };
            await fx.Db.Vessels.UpdateAsync(fx.Vessel1);
            ArchitectPlan plan = PlanFitHarness.PlanOf(2, 9, 4);
            plan.Missions[2].Estimate = null;
            PlanFitReport report = await plans.PreviewAsync(fx.Admin, new PlanFitPreviewRequest { Plan = plan, VesselId = fx.Vessel1.Id });
            AssertEqual("Fits,TooLarge,Unknown", String.Join(",", report.Slices.Select(s => s.Result)));
            AssertEqual(SliceFitResultEnum.TooLarge, report.Result);
            AssertFinding(report, 2, "missions[2].estimate", PlanSliceFindingCodeEnum.TooLarge);
            AssertEqual(0, (await fx.Db.Events.EnumerateByTypeAsync(PlanFitService.PlanFitEvent, 10)).Count, "no event");
            plan.Missions[1].AcceptanceCriteria.Clear();
            report = await plans.PreviewAsync(fx.Admin, new PlanFitPreviewRequest { Plan = plan });
            AssertContains("acceptanceCriteria are required", String.Join(" ", report.ContractErrors));
            AssertFalse(report.Fits, "a plan that does not validate does not fit");
            await AssertThrowsAsync<KeyNotFoundException>(() => plans.PreviewAsync(fx.Employees.AdminB, new PlanFitPreviewRequest { Plan = plan, VesselId = fx.Vessel1.Id }), "another tenant's vessel");
        }

        private static async Task ToolAuthorityAsync(AuthorityFixture fx)
        {
            string envelope = JsonHelper.Serialize(new { employeeId = fx.Builder.Id, maxFiles = 3 });
            await fx.GrantAsync(fx.Director, AuthorityKindEnum.Retune, null, new AuthorityScope(AuthorityScopeKindEnum.RetuneClass, "Routing"));
            AssertFalse((await fx.EvaluateAsync(fx.Director, "set_employee_envelope", envelope)).IsAllowed, "Routing does not cover an envelope");
            await fx.GrantAsync(fx.Director, AuthorityKindEnum.Retune, null, new AuthorityScope(AuthorityScopeKindEnum.RetuneClass, "Envelope"));
            AuthorityDecision decision = await fx.EvaluateAsync(fx.Director, "set_employee_envelope", envelope);
            AssertTrue(decision.IsAllowed, decision.Message);
            AssertFalse((await fx.EvaluateAsync(fx.Builder, "set_employee_envelope", envelope)).IsAllowed, "never its own");

            await fx.GrantAsync(fx.Director, AuthorityKindEnum.ChooseCaptain, null, new AuthorityScope(AuthorityScopeKindEnum.Tier, "Economy"));
            decision = await fx.EvaluateAsync(fx.Director, "set_slice_target", JsonHelper.Serialize(new { planId = "msn_1", sliceNumber = 1, tier = "Economy" }));
            AssertTrue(decision.IsAllowed, decision.Message);
            AssertFalse((await fx.EvaluateAsync(fx.Director, "set_slice_target", JsonHelper.Serialize(new { planId = "msn_1", sliceNumber = 1, tier = "Premium" }))).IsAllowed, "a tier out of reach");
            AssertFalse((await fx.EvaluateAsync(fx.Vp, "set_slice_target", JsonHelper.Serialize(new { planId = "msn_1", sliceNumber = 1, tier = "Economy" }))).IsAllowed, "no authority");
        }

        private static async Task SentBackAfterRepairAsync(PlanFitHarness h)
        {
            await LimitBuilderAsync(h, 3);
            h.Plan = PlanFitHarness.PlanOf(2, 9, 1);
            h.Plan.Missions[1].Employee = "Builder";
            Mission planner = (await h.Org.Db.Missions.ReadAsync(h.Architect.Id))!;
            planner.OutputRepairAttempts = 1;
            await h.Org.Db.Missions.UpdateAsync(planner);
            Mission architect = await h.CompletePlanAsync();
            AssertEqual(MissionStatusEnum.Pending, architect.Status, "sent back");
            AssertEqual(2, architect.OutputRepairAttempts, "beyond the one repair it had");
            AssertEqual("SentBack", await OutcomesAsync(h));
        }

        private static async Task SentBackAsync(PlanFitHarness h)
        {
            await LimitBuilderAsync(h, 3);
            h.Plan = PlanFitHarness.PlanOf(2, 9, 1);
            h.Plan.Missions[1].Employee = "Builder";
            Mission architect = await h.CompletePlanAsync();
            AssertEqual(MissionStatusEnum.Pending, architect.Status, "sent back");
            string note = MissionNotes.Get(architect, MissionNoteKindEnum.OutputRepair) ?? "";
            AssertContains("missions[2].estimate: too large for Builder", note);
            AssertEqual(3, (await h.VoyageMissionsAsync()).Count, "nothing dispatched");
            AssertEqual("SentBack", await OutcomesAsync(h));

            await h.RunPlanAsync();
            architect = await h.CompletePlanAsync();
            AssertEqual(MissionStatusEnum.Failed, architect.Status, "the second failure fails the stage");
            AssertEqual(MissionFailureKindEnum.InvalidOutput, architect.FailureKind);
            AssertEqual("Escalated,SentBack", await OutcomesAsync(h));
            EmployeeInboxItem told = (await h.Org.Db.EmployeeInbox.EnumerateOpenByEmployeeAsync(EmployeeFixture.TenantA, h.Org.Director.Id, 10)).Single(i => i.Kind == InboxItemKindEnum.Escalation);
            AssertContains("did not fit twice", told.Body);
        }

        private static async Task CheapestAsync(PlanFitHarness h)
        {
            await TierLimitAsync(h.Org, h.Org.Builder, CaptainTierEnum.Economy, 3);
            await TierLimitAsync(h.Org, h.Org.Builder, CaptainTierEnum.Standard, 10);
            h.Captain.Tier = null;
            h.Captain.Model = "qwen2.5-coder:7b";
            await h.Org.Db.Captains.UpdateAsync(h.Captain);
            h.Plan = PlanFitHarness.PlanOf(2, 1);
            foreach (ArchitectPlanMission slice in h.Plan.Missions) slice.Employee = "Builder";
            PlanFitReport report = await h.Missions.PlanFit.PreviewAsync(h.Org.Admin, new PlanFitPreviewRequest { Plan = h.Plan });
            AssertEqual("Fits Economy,Fits Economy", String.Join(",", report.Slices.Select(s => s.Result + " " + s.Tier)), String.Join(" | ", report.Findings));
            AssertTrue(report.Slices.All(s => s.TierFromEnvelope), "the check chose the tier");

            h.Plan.Missions[0].Estimate!.Files = 8;
            report = await h.Missions.PlanFit.PreviewAsync(h.Org.Admin, new PlanFitPreviewRequest { Plan = h.Plan });
            AssertFinding(report, 1, "missions[1].estimate", PlanSliceFindingCodeEnum.NoCandidate);
            await h.Org.Db.Captains.CreateAsync(new Captain("stronger") { TenantId = EmployeeFixture.TenantA, Tier = CaptainTierEnum.Standard });
            Mission architect = await h.CompletePlanAsync();
            AssertNotNull(architect.FanOutCompletedUtc, architect.FailureReason ?? MissionNotes.Get(architect, MissionNoteKindEnum.OutputRepair));
            List<Mission> missions = await h.VoyageMissionsAsync();
            AssertEqual(CaptainTierEnum.Standard, missions.Single(m => m.ArchitectPlanIndex == 0).Tier);
            AssertEqual(CaptainTierEnum.Economy, missions.Single(m => m.ArchitectPlanIndex == 1).Tier);
        }

        private static async Task DispatchAsync(AuthorityFixture fx)
        {
            fx.Vessel1.UserId = fx.Admin.UserId;
            await fx.Db.Vessels.UpdateAsync(fx.Vessel1);
            await fx.Employees.CaptainAsync("anyone");
            fx.Builder.Duties = new List<DutyEnum> { DutyEnum.Build };
            await fx.Db.Employees.UpdateAsync(fx.Builder);
            Employee helper = await fx.Employees.HireAsync(fx.Admin, "Helper");
            helper.Duties = new List<DutyEnum> { DutyEnum.Build };
            helper.ParentEmployeeId = fx.Builder.ParentEmployeeId;
            await fx.Db.Employees.UpdateAsync(helper);
            await TierLimitAsync(fx, fx.Builder, CaptainTierEnum.Economy, 3);
            await TierLimitAsync(fx, helper, CaptainTierEnum.Economy, 6);

            LoggingModule logging = BlackBoxTestKit.Logging();
            ArmadaSettings settings = new ArmadaSettings();
            StubGitService git = new StubGitService();
            DockService docks = new DockService(logging, fx.Db, settings, git);
            CaptainService captains = new CaptainService(logging, fx.Db, settings, git, docks);
            AdmiralService admiral = new AdmiralService(logging, fx.Db, settings, captains, new MissionService(logging, fx.Db, settings, docks, captains), new VoyageService(logging, fx.Db), docks);
            AuthContext director = fx.RunOf((await fx.Db.Employees.ReadAsync(EmployeeFixture.TenantA, fx.Builder.ParentEmployeeId!))!);
            VoyageCreationRequest request = new VoyageCreationRequest { Title = "cheap", VesselId = fx.Vessel1.Id };
            request.Missions.Add(new MissionDescription("five files", "a") { Duty = DutyEnum.Build, Estimate = new SliceEstimate { Files = 5 } });
            Voyage voyage = await admiral.CreateVoyageAsync(director, request);
            Mission mission = (await fx.Db.Missions.EnumerateByVoyageAsync(voyage.Id)).Single();
            AssertEqual("Helper Economy", mission.EmployeeName + " " + mission.Tier, "the employee that does it on the lowest tier");
            PlanSlice slice = (await fx.Db.PlanSlices.ReadAsync(voyage.Id, 1))!;
            AssertEqual("Helper Fits", slice.EmployeeName + " " + slice.FitResult);

            int voyages = (await fx.Db.Voyages.EnumerateAsync()).Count;
            request.Missions[0].WorkspaceKind = WorkspaceKindEnum.Scratch;
            request.Missions[0].Workspace = new ScratchWorkspaceRequest { Template = "no-such-template" };
            await AssertThrowsAsync<ArgumentException>(() => admiral.CreateVoyageAsync(director, request), "no such template");
            AssertEqual(voyages, (await fx.Db.Voyages.EnumerateAsync()).Count, "nothing written");
        }

        private static Task TierLimitAsync(AuthorityFixture fx, Employee employee, CaptainTierEnum tier, int files)
        {
            return new EmployeeEnvelopeService(fx.Db).SetAsync(fx.Admin, employee.Id, new EmployeeEnvelopeRequest { Duty = DutyEnum.Build, Tier = tier, MaxFiles = files });
        }

        private static async Task NoExecutiveAsync(PlanFitHarness h)
        {
            await LimitBuilderAsync(h, 3);
            h.Plan = PlanFitHarness.PlanOf(9);
            h.Plan.Missions[0].Employee = "Builder";
            await h.CompletePlanAsync();
            await h.RunPlanAsync();
            AssertEqual(MissionStatusEnum.Failed, (await h.CompletePlanAsync()).Status);
            AssertEqual(0, (await h.Org.Db.EmployeeInbox.EnumerateOpenByEmployeeAsync(EmployeeFixture.TenantA, h.Org.Director.Id, 10)).Count);
        }

        private static async Task ChoicesAsync(PlanFitHarness h)
        {
            await LimitBuilderAsync(h, 3);
            await h.Org.GrantAsync(h.Org.Director, AuthorityKindEnum.ChooseCaptain, null, new AuthorityScope(AuthorityScopeKindEnum.Captain, "*"));
            h.Plan = PlanFitHarness.PlanOf(2, 3, 1);
            h.Plan.Missions[1].Employee = "Builder";
            h.Plan.Missions[1].CaptainTarget = new CaptainTarget { Kind = CaptainTargetKindEnum.Captain, CaptainId = h.Captain.Id };
            h.Plan.Missions[1].Verifier = "Checker";
            Mission architect = await h.CompletePlanAsync();
            AssertNotNull(architect.FanOutCompletedUtc, architect.FailureReason ?? MissionNotes.Get(architect, MissionNoteKindEnum.OutputRepair));
            List<Mission> missions = await h.VoyageMissionsAsync();
            Mission second = missions.Single(m => m.ArchitectPlanIndex == 1);
            AssertEqual(h.Org.Builder.Id, second.EmployeeId, "the employee the slice named");
            AssertEqual(h.Captain.Id, second.CaptainTarget!.CaptainId);
            AssertEqual(CaptainTargetSourceEnum.Mission, second.CaptainTargetSource);
            AssertEqual(h.Checker.Id, missions.Single(m => m.DependsOnMissionId == second.Id && m.Duty == DutyEnum.Judge).EmployeeId, "the verifier");
            AssertEqual("Worker", missions.Single(m => m.ArchitectPlanIndex == 0).EmployeeName, "the first slice keeps the stage's employee");
            AssertContains("[Builder]", second.Title, "the title names who does it");
            AssertContains("[Checker]", missions.Single(m => m.DependsOnMissionId == second.Id && m.Duty == DutyEnum.Judge).Title, "and who checks it");
            List<PlanSlice> slices = await h.Org.Db.PlanSlices.EnumerateByPlanAsync(architect.Id);
            AssertEqual(3, slices.Count);
            AssertEqual(second.Id, slices[1].MissionId, "each slice knows its mission");
            AssertEqual(SliceChoiceSourceEnum.Planner, slices[1].ChosenBy);
            AssertEqual(SliceChoiceSourceEnum.Default, slices[0].ChosenBy);
            AssertEqual("Dispatched", await OutcomesAsync(h));
        }

        private static async Task SliceTargetAsync(PlanFitHarness h)
        {
            PlanFitService plans = h.Missions.PlanFit;
            await AssertThrowsAsync<InvalidOperationException>(() => plans.SetSliceTargetAsync(h.Org.Admin, h.Architect.Id, 1, new SliceTargetRequest { Employee = "Builder" }), "no plan yet");
            Mission architect = (await h.Org.Db.Missions.ReadAsync(h.Architect.Id))!;
            h.Plan = PlanFitHarness.PlanOf(2);
            h.Plan.Missions[0].Employee = h.Org.Other.Name;
            architect.AgentOutput = "```armada-plan\n" + JsonSerializer.Serialize(h.Plan) + "\n```\n";
            await h.Org.Db.Missions.UpdateAsync(architect);
            PlanFitReport report = await plans.SetSliceTargetAsync(h.Org.Admin, architect.Id, 1, new SliceTargetRequest { Employee = "Builder", Tier = CaptainTierEnum.Economy, Reason = "Cheaper" });
            AssertEqual(SliceChoiceSourceEnum.Person, report.Slices.Single().ChosenBy);
            AssertEqual("Builder", report.Slices.Single().EmployeeName);
            await AssertThrowsAsync<ArgumentException>(() => plans.SetSliceTargetAsync(h.Org.Admin, architect.Id, 2, new SliceTargetRequest { Employee = "Builder" }), "no such slice");
            await AssertThrowsAsync<ArgumentException>(() => plans.SetSliceTargetAsync(h.Org.Admin, architect.Id, 1, new SliceTargetRequest { Employee = "Checker" }), "without the duty");
            await AssertThrowsAsync<ArgumentException>(() => plans.SetSliceTargetAsync(h.Org.Admin, architect.Id, 1, new SliceTargetRequest()), "nothing to change");
            await AssertThrowsAsync<KeyNotFoundException>(() => plans.SetSliceTargetAsync(h.Org.Employees.AdminB, architect.Id, 1, new SliceTargetRequest { Employee = "Builder" }), "another tenant");

            architect = await h.CompletePlanAsync();
            AssertNotNull(architect.FanOutCompletedUtc, architect.Status + " " + architect.FailureReason + MissionNotes.Get(architect, MissionNoteKindEnum.OutputRepair));
            Mission mission = (await h.VoyageMissionsAsync()).Single(m => m.ArchitectPlanIndex == 0);
            AssertEqual(h.Org.Builder.Id, mission.EmployeeId, "the person's choice");
            AssertEqual(CaptainTierEnum.Economy, mission.Tier);
            AssertEqual("Cheaper", (await h.Org.Db.PlanSlices.ReadAsync(architect.Id, 1))!.Reason, "the reason stays");
            await AssertThrowsAsync<InvalidOperationException>(() => plans.SetSliceTargetAsync(h.Org.Admin, architect.Id, 1, new SliceTargetRequest { Employee = "Builder" }), "dispatched");
        }

        private static async Task PlainPlanAsync(PlanFitHarness h)
        {
            h.Plan = PlanFitHarness.PlanOf(1, 1);
            foreach (ArchitectPlanMission mission in h.Plan.Missions) mission.Estimate = null;
            Mission architect = await h.CompletePlanAsync();
            AssertNotNull(architect.FanOutCompletedUtc, architect.Status + " " + architect.FailureReason + MissionNotes.Get(architect, MissionNoteKindEnum.OutputRepair));
            AssertEqual(0, (await h.Org.Db.PlanSlices.EnumerateByPlanAsync(architect.Id)).Count);
            AssertEqual("", await OutcomesAsync(h));
        }

        private static async Task PromptAsync(PlanFitHarness h)
        {
            await LimitBuilderAsync(h, 3);
            string current = await PlanEmployeesSection.BuildAsync(h.Org.Db, EmployeeFixture.TenantA, h.Org.Director.Id, PromptVariantEnum.Current);
            AssertTrue(current.IndexOf("- Builder:", StringComparison.Ordinal) < current.IndexOf("- Other:", StringComparison.Ordinal), "the executive's team first: " + current);
            AssertContains("3 files", current);
            for (int i = 0; i < 20; i++) await h.Org.Employees.HireAsync(h.Org.Admin, "Extra " + i);
            foreach (PromptVariantEnum variant in Enum.GetValues<PromptVariantEnum>())
            {
                int limit = variant == PromptVariantEnum.Compact ? PlanEmployeesSection.CompactLimit : variant == PromptVariantEnum.Lean ? PlanEmployeesSection.LeanLimit : PlanEmployeesSection.CurrentLimit;
                string text = await PlanEmployeesSection.BuildAsync(h.Org.Db, EmployeeFixture.TenantA, null, variant);
                int listed = text.Split('\n').Count(l => l.StartsWith("- ", StringComparison.Ordinal) && !l.StartsWith("- and ", StringComparison.Ordinal));
                AssertTrue(listed <= limit && (listed == limit || !text.Contains("- and ", StringComparison.Ordinal)), variant + " lists " + listed);
            }

            Employee builtIn = new Employee("Worker", "employee.worker") { IsBuiltIn = true, Duties = new List<DutyEnum> { DutyEnum.Build } };
            AssertEqual("", PlanEmployeesSection.Render(new List<Employee> { builtIn }, new List<EmployeeEnvelope>(), new HashSet<string>(), PromptVariantEnum.Current));
        }

        private static Task LimitBuilderAsync(PlanFitHarness h, int files)
        {
            return h.Missions.PlanFit.Envelopes.SetAsync(h.Org.Admin, h.Org.Builder.Id, new EmployeeEnvelopeRequest { Duty = DutyEnum.Build, MaxFiles = files });
        }

        private static async Task<string> OutcomesAsync(PlanFitHarness h)
        {
            List<ArmadaEvent> events = await h.Org.Db.Events.EnumerateByTypeAsync(PlanFitService.PlanFitEvent, 10);
            return String.Join(",", events.Select(e => JsonSerializer.Deserialize<PlanFitEventPayload>(e.Payload!)!.Outcome).OrderBy(o => o, StringComparer.Ordinal));
        }

        private static void AssertFinding(PlanFitReport report, int slice, string field, PlanSliceFindingCodeEnum code)
        {
            AssertTrue(report.Findings.Any(f => f.Slice == slice && f.Field == field && f.Code == code), code + " at " + field + " in: " + String.Join(" | ", report.Findings));
        }

        private static TestCaseDescriptor OrgCase(string id, string name, string tag, Func<AuthorityFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fixture = await AuthorityFixture.CreateAsync();
                await body(fixture);
            }, tags: new List<string> { tag, TestTags.Database });
        }

        private static TestCaseDescriptor PlanCase(string id, string name, string tag, Func<PlanFitHarness, Task> body, bool executive = true)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using PlanFitHarness harness = await PlanFitHarness.CreateAsync(executive);
                await body(harness);
            }, tags: new List<string> { tag, TestTags.Database });
        }
    }
}
