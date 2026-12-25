namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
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
    /// Cheapest first and the evidence for choices (AG-6.4, AG-6.5): size bands, who chose, the first-pass rate, what a selection
    /// decision and a stage outcome store, and the answer of explain_assignment.
    /// </summary>
    public sealed class RoutingEvidenceSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.RoutingEvidence";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Evidence for routing choices", new List<TestCaseDescriptor>
            {
                Case("size_bands", "The largest of files, steps and context decides the band; no estimate has none", SizeAsync),
                Case("cheapest_first", "Work goes to the lowest tier that fits, and a named tier, target or captain is kept", CheapestAsync),
                Case("who_chose", "Person, Executive, Planner, Default and Ladder", ChooserAsync),
                Case("weak_verifier", "A verifier on the weakest tier is never the last word on work of that tier", StrengthAsync),
                Case("first_pass_rate", "A verified mission counts once, first pass only without a rerun, rework or failed review", FirstPassAsync),
                Case("stored_and_explained", "A decision stores the chooser, fit, tier and band, and explain_assignment answers from it", ExplainAsync),
                Case("explain_scope", "A mission of another tenant is not explained", ScopeAsync),
                Case("plan_slice_reason", "A slice that the plan gave to an employee says so, also when that employee is below the one that dispatched", SliceReasonAsync)
            });
        }

        private static Task SizeAsync(AuthorityFixture fx)
        {
            AssertNull(SizeBands.Of(null, null, null));
            AssertEqual(SizeBandEnum.Tiny, SizeBands.Of(1, null, null));
            AssertEqual(SizeBandEnum.Small, SizeBands.Of(1, 8, null));
            AssertEqual(SizeBandEnum.Large, SizeBands.Of(1, 1, 128000));
            AssertEqual(SizeBandEnum.Huge, SizeBands.Of(21, 1, 1));
            return Task.CompletedTask;
        }

        private static Task CheapestAsync(AuthorityFixture fx)
        {
            Employee first = new Employee("First", "employee.worker");
            Employee second = new Employee("Second", "employee.worker");
            Dictionary<string, List<EmployeeEnvelope>> envelopes = new Dictionary<string, List<EmployeeEnvelope>>
            {
                [first.Id] = new List<EmployeeEnvelope> { new EmployeeEnvelope { Tier = CaptainTierEnum.Economy, MaxFiles = 3 }, new EmployeeEnvelope { Tier = CaptainTierEnum.Standard, MaxFiles = 10 } },
                [second.Id] = new List<EmployeeEnvelope> { new EmployeeEnvelope { Tier = CaptainTierEnum.Economy, MaxFiles = 5 } }
            };
            AssertEqual("First Economy", Choice(2, envelopes, first, second));
            AssertEqual("Second Economy", Choice(4, envelopes, first, second), "another employee does it cheaper");
            AssertEqual("First Standard", Choice(4, envelopes, first));
            AssertEqual("First Standard", Choice(8, envelopes, first, second));
            AssertEqual("First Premium", Choice(20, envelopes, first), "above the tiers known to be too small");
            AssertEqual("First none", Choice(null, envelopes, first, second), "no estimate decides nothing");
            envelopes[second.Id] = new List<EmployeeEnvelope>();
            AssertEqual("Second none", Choice(4, envelopes, second), "without an envelope routing is unchanged");
            envelopes[second.Id] = new List<EmployeeEnvelope> { new EmployeeEnvelope { MaxFiles = 3 } };
            AssertEqual("Second Economy", Choice(3, envelopes, second), "an envelope for every tier fits on the lowest");
            AssertEqual("Second none", Choice(4, envelopes, second), "too large on every tier");
            AssertNotNull(CheapestTierChooser.Choose(new SliceEstimate { Files = 4 }, DutyEnum.Build, new List<Employee> { second }, envelopes).Envelope, "the limit it is over");
            return Task.CompletedTask;
        }

        private static string Choice(int? files, Dictionary<string, List<EmployeeEnvelope>> envelopes, params Employee[] employees)
        {
            CheapestTierChoice choice = CheapestTierChooser.Choose(files == null ? null : new SliceEstimate { Files = files }, DutyEnum.Build, employees, envelopes);
            return choice.Employee!.Name + " " + (choice.Tier?.ToString() ?? "none");
        }

        private static Task ChooserAsync(AuthorityFixture fx)
        {
            AssertEqual(RoutingChooserEnum.Default, Of(new Mission("m", "d")));
            Mission mission = new Mission("m", "d") { CaptainTarget = new CaptainTarget { CaptainId = "cpt_x" } };
            AssertEqual(RoutingChooserEnum.Person, Of(mission));
            mission.ArchitectSourceMissionId = "msn_plan";
            AssertEqual(RoutingChooserEnum.Planner, Of(mission));
            mission.RequestedByEmployeeId = fx.Vp.Id;
            AssertEqual(RoutingChooserEnum.Executive, Of(mission));
            SliceFitFacts slice = new SliceFitFacts { CaptainTarget = new CaptainTarget { CaptainId = "cpt_x" }, ChosenBy = SliceChoiceSourceEnum.Planner };
            CaptainRoutingResolution routing = CaptainTargetResolver.Resolve(mission, null, null, CaptainSelectionStrategyEnum.MostRemainingAllowance);
            AssertEqual(RoutingChooserEnum.Planner, RoutingChoice.Of(mission, routing, slice), "the planner chose it, although an executive dispatched it");
            slice.CaptainTarget.CaptainId = "cpt_y";
            AssertEqual(RoutingChooserEnum.Executive, RoutingChoice.Of(mission, routing, slice), "moved to another captain since");
            mission.TierUpCount = 1;
            AssertEqual(RoutingChooserEnum.Ladder, Of(mission));
            return Task.CompletedTask;
        }

        private static Task StrengthAsync(AuthorityFixture fx)
        {
            AssertEqual(CaptainTierEnum.Standard, JudgeStrengthRule.RequiredTier(new[] { new Captain("a") { Tier = CaptainTierEnum.Economy } }));
            AssertEqual(CaptainTierEnum.Standard, JudgeStrengthRule.RequiredTier(new[] { new Captain("a") { Tier = CaptainTierEnum.Standard } }));
            AssertEqual(CaptainTierEnum.Premium, JudgeStrengthRule.RequiredTier(new[] { new Captain("a") { Tier = CaptainTierEnum.Economy }, new Captain("b") { Tier = CaptainTierEnum.Premium } }));
            AssertNull(JudgeStrengthRule.RequiredTier(Array.Empty<Captain>()));
            return Task.CompletedTask;
        }

        private static async Task FirstPassAsync(AuthorityFixture fx)
        {
            await OutcomeAsync(fx, "msn_first", 1, true).ConfigureAwait(false);
            await OutcomeAsync(fx, "msn_second", 1, false).ConfigureAwait(false);
            await OutcomeAsync(fx, "msn_second", 2, true).ConfigureAwait(false);
            StageOutcome unverified = Outcome(fx, "msn_unverified", 1, true);
            unverified.StageCheckStatus = null;
            await fx.Db.StageOutcomes.CreateAsync(unverified).ConfigureAwait(false);

            StageOutcome stored = (await fx.Db.StageOutcomes.EnumerateAsync(new StageOutcomeQuery { TenantId = EmployeeFixture.TenantA }).ConfigureAwait(false)).Objects.First(o => o.MissionId == "msn_first");
            AssertEqual(CaptainTierEnum.Economy, stored.CaptainTier);
            AssertEqual(SizeBandEnum.Small, stored.SizeBand);

            FirstPassRate rate = (await new FirstPassRateService(fx.Db).ComputeAsync(EmployeeFixture.TenantA, fx.Builder.Id).ConfigureAwait(false)).Single();
            AssertEqual(2, rate.Verified);
            AssertEqual(1, rate.FirstPass);
            AssertEqual(0.5, rate.Rate);
            AssertEqual(CaptainTierEnum.Economy, rate.Tier);
            AssertEqual(SizeBandEnum.Small, rate.SizeBand);
            AssertEqual(0, (await new FirstPassRateService(fx.Db).ComputeAsync(EmployeeFixture.TenantA, fx.Vp.Id).ConfigureAwait(false)).Count);
        }

        private static async Task ExplainAsync(AuthorityFixture fx)
        {
            Captain captain = await fx.Employees.CaptainAsync("fast").ConfigureAwait(false);
            captain.Tier = CaptainTierEnum.Economy;
            await fx.Db.Captains.UpdateAsync(captain).ConfigureAwait(false);
            MissionService missions = Missions(fx);
            missions.SliceFit = new StubSliceFitSource { Facts = new SliceFitFacts { FitResult = "Fits", Files = 2 } };
            Mission mission = await fx.Db.Missions.CreateAsync(new Mission("explain me", "do it")
            {
                TenantId = EmployeeFixture.TenantA, UserId = fx.Admin.UserId, VesselId = fx.Vessel1.Id, EmployeeId = fx.Builder.Id, EmployeeName = fx.Builder.Name,
                Duty = DutyEnum.Build, CaptainTarget = new CaptainTarget { CaptainId = captain.Id }
            }).ConfigureAwait(false);
            AssignmentExplainer explainer = new AssignmentExplainer(fx.Db);
            MissionAssignmentExplanation before = await explainer.ExplainAsync(fx.Admin, mission.Id).ConfigureAwait(false);
            AssertNull(before.CaptainId);
            AssertContains("No captain is assigned yet", before.Summary);

            await missions.TryAssignAsync(mission, fx.Vessel1).ConfigureAwait(false);
            CaptainSelectionDecision? decision = await fx.Db.CaptainSelections.ReadCurrentDecisionAsync(EmployeeFixture.TenantA, mission.Id).ConfigureAwait(false);
            AssertNotNull(decision, "a decision is recorded");
            AssertEqual(RoutingChooserEnum.Person, decision!.Chooser);
            AssertEqual("Fits", decision.FitResult);
            AssertEqual(CaptainTierEnum.Economy, decision.SelectedTier);
            AssertEqual(SizeBandEnum.Small, decision.SizeBand);

            await OutcomeAsync(fx, "msn_earlier", 1, true, captain.Id).ConfigureAwait(false);
            MissionAssignmentExplanation answer = await explainer.ExplainAsync(fx.Admin, mission.Id).ConfigureAwait(false);
            AssertEqual(captain.Id, answer.CaptainId);
            AssertEqual(decision.Id, answer.DecisionId);
            AssertEqual("Fits", answer.FitResult);
            AssertEqual(1, answer.TrackRecord.Single().FirstPass);
            AssertContains("a person named the captain", answer.Summary);
            AssertContains(fx.Builder.Name, answer.EmployeeReason);
        }

        private static async Task SliceReasonAsync(AuthorityFixture fx)
        {
            Mission slice = await fx.Db.Missions.CreateAsync(new Mission("a slice", "do it")
            {
                TenantId = EmployeeFixture.TenantA, UserId = fx.Admin.UserId, VesselId = fx.Vessel1.Id, EmployeeId = fx.Builder.Id, EmployeeName = fx.Builder.Name,
                Duty = DutyEnum.Build, RequestedByEmployeeId = fx.Vp.Id, ArchitectSourceMissionId = "msn_theplan"
            }).ConfigureAwait(false);
            MissionAssignmentExplanation answer = await new AssignmentExplainer(fx.Db).ExplainAsync(fx.Admin, slice.Id).ConfigureAwait(false);
            AssertContains("was given this slice", answer.EmployeeReason);
        }

        private static async Task ScopeAsync(AuthorityFixture fx)
        {
            Mission mission = await fx.Db.Missions.CreateAsync(new Mission("mine", "d") { TenantId = EmployeeFixture.TenantA, UserId = fx.Admin.UserId, VesselId = fx.Vessel1.Id }).ConfigureAwait(false);
            await AssertThrowsAsync<KeyNotFoundException>(() => new AssignmentExplainer(fx.Db).ExplainAsync(fx.Employees.AdminB, mission.Id)).ConfigureAwait(false);
        }

        private static RoutingChooserEnum Of(Mission mission)
        {
            return RoutingChoice.Of(mission, CaptainTargetResolver.Resolve(mission, null, null, CaptainSelectionStrategyEnum.MostRemainingAllowance));
        }

        private static Task<StageOutcome> OutcomeAsync(AuthorityFixture fx, string missionId, int attempt, bool passed, string captainId = "cpt_first_pass")
        {
            return fx.Db.StageOutcomes.CreateAsync(Outcome(fx, missionId, attempt, passed, captainId));
        }

        private static StageOutcome Outcome(AuthorityFixture fx, string missionId, int attempt, bool passed, string captainId = "cpt_first_pass")
        {
            return new StageOutcome
            {
                TenantId = EmployeeFixture.TenantA, MissionId = missionId, EmployeeId = fx.Builder.Id, EmployeeName = fx.Builder.Name, Duty = DutyEnum.Build, CaptainId = captainId,
                Runtime = AgentRuntimeEnum.ClaudeCode, Attempt = attempt, Disposition = passed ? StageDispositionEnum.Completed : StageDispositionEnum.Failed,
                FailureKind = passed ? null : MissionFailureKindEnum.NoOp,
                StageCheckStatus = passed ? StageCheckStatusEnum.Passed : StageCheckStatusEnum.Failed, CaptainTier = CaptainTierEnum.Economy, SizeBand = SizeBandEnum.Small,
                StartedUtc = DateTime.UtcNow.AddMinutes(-10), EndedUtc = DateTime.UtcNow.AddMinutes(-5 + attempt)
            };
        }

        private static MissionService Missions(AuthorityFixture fx)
        {
            LoggingModule logging = BlackBoxTestKit.Logging();
            ArmadaSettings settings = new ArmadaSettings();
            StubGitService git = new StubGitService();
            DockService docks = new DockService(logging, fx.Db, settings, git);
            return new MissionService(logging, fx.Db, settings, docks, new CaptainService(logging, fx.Db, settings, git, docks));
        }

        private static TestCaseDescriptor Case(string id, string name, Func<AuthorityFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using AuthorityFixture fx = await AuthorityFixture.CreateAsync().ConfigureAwait(false);
                fx.Vessel1.UserId = fx.Admin.UserId;
                await fx.Db.Vessels.UpdateAsync(fx.Vessel1, ct).ConfigureAwait(false);
                await body(fx).ConfigureAwait(false);
            }, tags: new List<string> { TestTags.Positive });
        }
    }
}
