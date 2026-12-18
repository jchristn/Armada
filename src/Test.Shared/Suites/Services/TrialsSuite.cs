namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-3.7: trials take a share of an employee's missions under a draft revision and are judged by the number rules;
    /// shadow runs are refused where they cannot be held to reading. E2E.Trials runs both on the scripted captain.
    /// </summary>
    public sealed class TrialsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.Trials";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Plain("judge_follows_the_number_rules", "Better or Worse only with five runs a side and 95% intervals apart; otherwise Inconclusive", TestTags.Positive, JudgeFollowsTheNumberRules),
                Plain("share_is_a_function_of_the_mission", "A mission's side depends on its id alone, and a 20% share takes about a fifth", TestTags.Positive, ShareIsAFunctionOfTheMission),
                Case("retune_with_trial_starts_one", "A retune with Trial writes a draft under trial, leaves the revision in use, and a second trial is refused", TestTags.Positive, RetuneWithTrialStartsOneAsync),
                Case("trial_routes_missions", "A mission on the trial's side runs with the draft's definition and revision", TestTags.Positive, TrialRoutesMissionsAsync),
                Case("better_promotes_worse_rolls_back", "A Better trial makes its revision active and a Worse one rolls it back", TestTags.Positive, BetterPromotesWorseRollsBackAsync),
                Case("inconclusive_depends_on_origin", "An inconclusive trial stands for a person's retune and rolls back for a self-initiated one", TestTags.Positive, InconclusiveDependsOnOriginAsync),
                Case("stop_rolls_back", "Stopping a trial early ends it as Stopped and rolls its revision back", TestTags.Positive, StopRollsBackAsync),
                Case("shadow_refusals", "A shadow run is refused without an Admiral, in hosted mode without a Harbor captain, and on a battery pack", TestTags.Negative, ShadowRefusalsAsync),
                Case("evaluation_sets_are_a_persons_act", "Approving an evaluation set is a person's act, and an employee is never evaluated on a pack it wrote", TestTags.Negative, EvaluationSetsAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Trials and shadow runs (AG-3.7)", cases);
        }

        private static void JudgeFollowsTheNumberRules()
        {
            AssertEqual(RetuneTrialOutcomeEnum.Inconclusive, TrialService.Judge(4, 4, 0, 4), "too few runs");
            AssertEqual(RetuneTrialOutcomeEnum.Better, TrialService.Judge(20, 20, 2, 20));
            AssertEqual(RetuneTrialOutcomeEnum.Worse, TrialService.Judge(2, 20, 20, 20));
            AssertEqual(RetuneTrialOutcomeEnum.Inconclusive, TrialService.Judge(14, 20, 12, 20), "overlapping intervals");
        }

        private static void ShareIsAFunctionOfTheMission()
        {
            RetuneTrial trial = new RetuneTrial { State = RetuneTrialStateEnum.Running, SharePercent = 20, RevisionId = "erv_trial", CreatedUtc = DateTime.UtcNow.AddMinutes(-1) };
            int chosen = 0;
            for (int i = 0; i < 2000; i++)
            {
                Mission mission = new Mission("m", "d") { CreatedUtc = DateTime.UtcNow };
                bool first = TrialService.Chooses(trial, mission);
                AssertEqual(first, TrialService.Chooses(trial, mission), "the same answer every time");
                if (first) chosen++;
            }

            AssertTrue(chosen > 300 && chosen < 500, "about a fifth: " + chosen);
            trial.SharePercent = 100;
            AssertFalse(TrialService.Chooses(trial, new Mission("m", "d") { IsEvaluation = true, CreatedUtc = DateTime.UtcNow }), "an evaluation never");
            AssertFalse(TrialService.Chooses(trial, new Mission("m", "d") { CreatedUtc = DateTime.UtcNow.AddHours(-1) }), "a mission from before the trial never");
            AssertTrue(TrialService.Chooses(trial, new Mission("m", "d") { RevisionId = "erv_trial", CreatedUtc = DateTime.UtcNow }), "a relaunch keeps its revision");
        }

        private static async Task RetuneWithTrialStartsOneAsync(EmployeeFixture fx)
        {
            RetuneService services = Build(fx);
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A");
            RetuneResult result = await services.RetuneAsync(fx.AdminA, worker.Id, new RetuneRequest { Instructions = "Try this.", Trial = new RetuneTrialOptions { SharePercent = 50, WindowMissions = 4 } });
            AssertEqual(RetuneEffectEnum.StartsTrial, result.Preview.Effect);
            RetuneTrial trial = result.Trial!;
            AssertEqual(RetuneTrialStateEnum.Running, trial.State);
            AssertEqual(50, trial.SharePercent);
            AssertEqual(worker.CurrentRevisionId, trial.BaselineRevisionId);
            EmployeeRevision draft = (await fx.Employees.ReadRevisionAsync(fx.AdminA, worker.Id, trial.RevisionNumber))!;
            AssertEqual(EmployeeRevisionStateEnum.Trial, draft.State);
            AssertEqual(worker.CurrentRevisionId, (await fx.Db.Employees.ReadAsync(worker.Id))!.CurrentRevisionId, "the revision in use stays");
            RetunePreview second = await services.PreviewAsync(fx.AdminA, worker.Id, new RetuneRequest { Instructions = "Another.", Trial = new RetuneTrialOptions() });
            AssertTrue(second.Refusals.Any(r => r.Code == "TrialRunning"), "one trial at a time");
            AssertEqual(1, (await services.Trials!.EnumerateAsync(fx.AdminA, new TrialEnumerateRequest { EmployeeId = worker.Id })).Objects.Count);
        }

        private static async Task TrialRoutesMissionsAsync(EmployeeFixture fx)
        {
            RetuneService services = Build(fx);
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A");
            RetuneTrial trial = (await services.RetuneAsync(PersonOf(fx.AdminA), worker.Id, new RetuneRequest { Instructions = "Trial text.", Trial = new RetuneTrialOptions { SharePercent = 100 } })).Trial!;
            Mission mission = await MissionAsync(fx, worker, MissionStatusEnum.Pending, null);
            Employee routed = await services.Trials!.ApplyAsync(mission, (await fx.Db.Employees.ReadAsync(worker.Id))!);
            AssertEqual(trial.RevisionId, routed.CurrentRevisionId);
            AssertEqual("Trial text.", (await fx.Db.PromptTemplates.ReadByNameAsync(EmployeeFixture.TenantA, routed.PromptTemplateName!))?.Content, "the draft's instructions");
            Employee evaluation = await services.Trials!.ApplyAsync(new Mission("e", "d") { IsEvaluation = true, CreatedUtc = DateTime.UtcNow }, (await fx.Db.Employees.ReadAsync(worker.Id))!);
            AssertEqual(worker.CurrentRevisionId, evaluation.CurrentRevisionId, "an evaluation mission keeps the revision in use");
        }

        private static async Task BetterPromotesWorseRollsBackAsync(EmployeeFixture fx)
        {
            RetuneService services = Build(fx);
            Employee better = await fx.HireAsync(fx.AdminA, "Better");
            Employee worse = await fx.HireAsync(fx.AdminA, "Worse");
            RetuneTrial up = (await services.RetuneAsync(fx.AdminA, better.Id, new RetuneRequest { Instructions = "Up.", Trial = new RetuneTrialOptions { WindowMissions = 10 } })).Trial!;
            RetuneTrial down = (await services.RetuneAsync(fx.AdminA, worse.Id, new RetuneRequest { Instructions = "Down.", Trial = new RetuneTrialOptions { WindowMissions = 10 } })).Trial!;
            await RunsAsync(fx, better, up.RevisionId, 10, 10);
            await RunsAsync(fx, better, better.CurrentRevisionId, 10, 1);
            await RunsAsync(fx, worse, down.RevisionId, 10, 1);
            await RunsAsync(fx, worse, worse.CurrentRevisionId, 10, 10);
            AssertEqual(2, await services.Trials!.EvaluateAsync());

            RetuneTrial upRead = await services.Trials!.ReadAsync(fx.AdminA, up.Id);
            AssertEqual(RetuneTrialOutcomeEnum.Better, upRead.Outcome, upRead.Summary);
            AssertEqual(up.RevisionId, (await fx.Db.Employees.ReadAsync(better.Id))!.CurrentRevisionId, "promoted");
            RetuneTrial downRead = await services.Trials!.ReadAsync(fx.AdminA, down.Id);
            AssertEqual(RetuneTrialOutcomeEnum.Worse, downRead.Outcome, downRead.Summary);
            AssertEqual(worse.CurrentRevisionId, (await fx.Db.Employees.ReadAsync(worse.Id))!.CurrentRevisionId, "the revision in use stays");
            AssertEqual(EmployeeRevisionStateEnum.RolledBack, (await fx.Employees.ReadRevisionAsync(fx.AdminA, worse.Id, down.RevisionNumber))!.State);
        }

        private static async Task InconclusiveDependsOnOriginAsync(EmployeeFixture fx)
        {
            ArmadaSettings settings = new ArmadaSettings();
            settings.Guards.RetuneEvidence.Enabled = false;
            RetuneService services = Build(fx, settings);
            Employee lead = await fx.HireAsync(fx.AdminA, "Lead");
            Employee byPerson = await fx.HireAsync(fx.AdminA, "By Person");
            Employee byAgent = await fx.HireAsync(fx.AdminA, "By Agent", lead);
            Mission evidence = await MissionAsync(fx, byAgent, MissionStatusEnum.Failed, byAgent.CurrentRevisionId);
            AuthContext agent = new AuthContext { IsAuthenticated = true, TenantId = EmployeeFixture.TenantA, UserId = fx.AdminA.UserId, IsTenantAdmin = true, EmployeeId = lead.Id, RunTokenId = "rtk_test" };
            RetuneTrial person = (await services.RetuneAsync(fx.AdminA, byPerson.Id, new RetuneRequest { Instructions = "Person.", Trial = new RetuneTrialOptions { WindowMissions = 1 } })).Trial!;
            RetuneTrial self = (await services.RetuneAsync(agent, byAgent.Id, new RetuneRequest { Instructions = "Self.", Evidence = new List<string> { evidence.Id }, Trial = new RetuneTrialOptions { WindowMissions = 1 } })).Trial!;
            await RunsAsync(fx, byPerson, person.RevisionId, 1, 1);
            await RunsAsync(fx, byAgent, self.RevisionId, 1, 1);
            await services.Trials!.EvaluateAsync();
            AssertEqual(person.RevisionId, (await fx.Db.Employees.ReadAsync(byPerson.Id))!.CurrentRevisionId, "a person's retune stands");
            AssertEqual(byAgent.CurrentRevisionId, (await fx.Db.Employees.ReadAsync(byAgent.Id))!.CurrentRevisionId, "a self-initiated one does not");
            AssertEqual(RetuneTrialOutcomeEnum.Inconclusive, (await services.Trials!.ReadAsync(fx.AdminA, self.Id)).Outcome);
        }

        private static async Task StopRollsBackAsync(EmployeeFixture fx)
        {
            RetuneService services = Build(fx);
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A");
            RetuneTrial trial = (await services.RetuneAsync(fx.AdminA, worker.Id, new RetuneRequest { Instructions = "Stop me.", Trial = new RetuneTrialOptions() })).Trial!;
            RetuneTrial stopped = await services.Trials!.StopAsync(fx.AdminA, trial.Id, new TrialStopRequest { Reason = "Wrong idea." });
            AssertEqual(RetuneTrialStateEnum.Stopped, stopped.State);
            AssertEqual(RetuneTrialOutcomeEnum.Stopped, stopped.Outcome);
            AssertEqual(EmployeeRevisionStateEnum.RolledBack, (await fx.Employees.ReadRevisionAsync(fx.AdminA, worker.Id, trial.RevisionNumber))!.State);
            Employee routed = await services.Trials!.ApplyAsync(await MissionAsync(fx, worker, MissionStatusEnum.Pending, null), (await fx.Db.Employees.ReadAsync(worker.Id))!);
            AssertEqual(worker.CurrentRevisionId, routed.CurrentRevisionId, "no mission is routed after a stop");
        }

        private static async Task ShadowRefusalsAsync(EmployeeFixture fx)
        {
            RetuneService services = Build(fx);
            Employee worker = await fx.HireAsync(fx.AdminA, "Worker A");
            await MissionAsync(fx, worker, MissionStatusEnum.Complete, worker.CurrentRevisionId);
            RetunePreview noAdmiral = await services.PreviewAsync(fx.AdminA, worker.Id, new RetuneRequest { Instructions = "Shadow.", Trial = new RetuneTrialOptions { Kind = RetuneTrialKindEnum.Shadow } });
            AssertTrue(noAdmiral.Refusals.Any(r => r.Code == "ShadowUnsupported"), "no Admiral, no shadow run");

            ArmadaSettings hosted = new ArmadaSettings { HostedMode = true };
            RetuneService onHosted = Build(fx, hosted);
            await fx.Db.Captains.CreateAsync(new Captain("admiral-side") { TenantId = EmployeeFixture.TenantA, UserId = fx.AdminA.UserId, Runtime = AgentRuntimeEnum.ClaudeCode });
            List<OrganizationRefusal> refusals = await onHosted.Trials!.CheckAsync(fx.AdminA, worker, new RetuneTrialOptions { Kind = RetuneTrialKindEnum.Shadow });
            AssertTrue(refusals.Any(r => r.Code == "ShadowUnsupported" && r.Message.Contains("Harbor", StringComparison.Ordinal)), "hosted mode needs a Harbor captain: " + String.Join("; ", refusals.Select(r => r.Message)));

            await services.Trials!.ApproveEvaluationSetAsync(PersonOf(fx.AdminA), "pack-one", null);
            List<OrganizationRefusal> pack = await services.Trials!.CheckAsync(fx.AdminA, worker, new RetuneTrialOptions { Kind = RetuneTrialKindEnum.Shadow, PackId = "pack-one" });
            AssertTrue(pack.Any(r => r.Code == "ShadowUnsupported" && r.Message.Contains("battery pack", StringComparison.Ordinal)), "pack replay is not built yet");
        }

        private static async Task EvaluationSetsAsync(EmployeeFixture fx)
        {
            RetuneService services = Build(fx);
            Employee author = await fx.HireAsync(fx.AdminA, "Author");
            await CatchAsync<PersonOnlyException>(() => services.Trials!.ApproveEvaluationSetAsync(fx.AdminA, "pack-two", null));
            EvaluationSetApproval approval = await services.Trials!.ApproveEvaluationSetAsync(PersonOf(fx.AdminA), "pack-two", new EvaluationSetApprovalRequest { AuthorEmployeeId = author.Id });
            AssertEqual(author.Id, approval.AuthorEmployeeId);
            List<OrganizationRefusal> refusals = await services.Trials!.CheckAsync(fx.AdminA, author, new RetuneTrialOptions { Kind = RetuneTrialKindEnum.Shadow, PackId = "pack-two" });
            AssertTrue(refusals.Any(r => r.Code == "Forbidden"), "never on its own pack");
            List<OrganizationRefusal> unapproved = await services.Trials!.CheckAsync(fx.AdminA, author, new RetuneTrialOptions { Kind = RetuneTrialKindEnum.Shadow, PackId = "pack-three" });
            AssertTrue(unapproved.Any(r => r.Message.Contains("not an approved", StringComparison.Ordinal)), String.Join("; ", unapproved.Select(r => r.Message)));
            AssertEqual(1, (await services.Trials!.ListEvaluationSetsAsync(fx.AdminA)).Count);
            await services.Trials!.WithdrawEvaluationSetAsync(PersonOf(fx.AdminA), "pack-two");
            AssertEqual(0, (await services.Trials!.ListEvaluationSetsAsync(fx.AdminA)).Count);
        }

        private static async Task RunsAsync(EmployeeFixture fx, Employee employee, string? revisionId, int runs, int passed)
        {
            for (int i = 0; i < runs; i++) await MissionAsync(fx, employee, i < passed ? MissionStatusEnum.Complete : MissionStatusEnum.Failed, revisionId);
        }

        private static async Task<Mission> MissionAsync(EmployeeFixture fx, Employee employee, MissionStatusEnum status, string? revisionId)
        {
            Mission mission = new Mission("Work of " + employee.Name, "Do it.") { TenantId = EmployeeFixture.TenantA, UserId = fx.AdminA.UserId, EmployeeId = employee.Id, Status = status, RevisionId = revisionId };
            return await fx.Db.Missions.CreateAsync(mission);
        }

        private static AuthContext PersonOf(AuthContext caller)
        {
            return new AuthContext { IsAuthenticated = true, TenantId = caller.TenantId, UserId = caller.UserId, IsTenantAdmin = caller.IsTenantAdmin, AuthMethod = "Session", CredentialKind = CredentialKindEnum.Session, ElevatedUntilUtc = DateTime.UtcNow.AddMinutes(10) };
        }

        private static async Task CatchAsync<T>(Func<Task> act) where T : Exception
        {
            try
            {
                await act();
            }
            catch (T)
            {
                return;
            }

            throw new AssertionException("expected " + typeof(T).Name);
        }

        private static TestCaseDescriptor Plain(string id, string name, string tag, Action body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, ct =>
            {
                body();
                return Task.CompletedTask;
            }, tags: new List<string> { tag });
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<EmployeeFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using EmployeeFixture fixture = await EmployeeFixture.CreateAsync();
                await body(fixture);
            }, tags: new List<string> { tag, TestTags.Database });
        }

        private static RetuneService Build(EmployeeFixture fx, ArmadaSettings? settings = null)
        {
            ArmadaSettings used = settings ?? new ArmadaSettings();
            return new RetuneService(fx.Db, fx.Employees, used) { Trials = new TrialService(fx.Db, fx.Employees, used) };
        }
    }
}
