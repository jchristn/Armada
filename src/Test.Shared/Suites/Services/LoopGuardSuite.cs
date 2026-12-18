namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The guards that stop work which feeds itself (AG-2.19): each row of the table at its limit, past it, switched off and
    /// after a release.
    /// </summary>
    public sealed class LoopGuardSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.LoopGuard";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "one_row_for_each_guard", "Every guard has one row of the table, and the limits are the plan's", ct => TableAsync(), tags: new List<string> { TestTags.Positive }),
                Case("work_ceiling_freezes_root", "The work under one root is counted together, and one past the ceiling freezes the root once", TestTags.Positive, WorkAsync),
                Case("work_ceiling_release_extends", "Releasing the guard's freeze allows as much again, and no more", TestTags.Positive, ExtendAsync),
                Case("direct_work_is_not_guarded", "A person's own dispatch of any size freezes nothing", TestTags.Negative, DirectAsync),
                Case("age_freezes_root", "An old lineage is frozen, one for an objective later, and a guard that is off does nothing", TestTags.Positive, AgeAsync),
                Case("roots_opened_is_refused", "An organization past its roots of the day is refused, until the next day, and a person is not", TestTags.Positive, RootsAsync),
                Case("runs_per_day_freezes_organization", "An organization past its runs of the day is frozen with everyone below it, and no other organization is", TestTags.Positive, RunsAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Loop guard", cases);
        }

        private static Task TableAsync()
        {
            AssertEqual(GuardActionEnum.FreezeLineage, GuardDecisionTable.For(GuardEnum.LineageWork).Action);
            AssertEqual(GuardActionEnum.FreezeLineage, GuardDecisionTable.For(GuardEnum.LineageAge).Action);
            AssertEqual(GuardActionEnum.Refuse, GuardDecisionTable.For(GuardEnum.RootsOpened).Action);
            AssertEqual(GuardActionEnum.FreezeOrganization, GuardDecisionTable.For(GuardEnum.RunsPerDay).Action);
            foreach (GuardEnum guard in Enum.GetValues<GuardEnum>()) AssertEqual(guard, GuardDecisionTable.For(guard).Guard);
            Armada.Core.Settings.GuardSettings limits = new Armada.Core.Settings.GuardSettings();
            AssertEqual("200,7,30,200,2000", String.Join(",", limits.LineageWork.Limit, limits.LineageAge.Limit, limits.ObjectiveAge.Limit, limits.RootsOpened.Limit, limits.RunsPerDay.Limit));
            return Task.CompletedTask;
        }

        private static async Task WorkAsync(LineageFixture fx)
        {
            fx.Settings.Guards.LineageWork.Limit = 5;
            Lineage root = await fx.OpenAsync(fx.Executive.Id);
            Lineage caused = await fx.OpenAsync(fx.Executive.Id, LineageRootKindEnum.Trigger, new LineagePosition { LineageId = root.Id, Hop = 1, Depth = 1 });
            await fx.Lineages.CountAsync(At(root), 3, 0);
            await fx.Lineages.CountAsync(At(caused), 1, 1);
            AssertEqual(0, (await ActiveAsync(fx)).Count, "at the limit");
            await fx.Lineages.CountAsync(At(caused), 1, 0);
            Freeze freeze = (await ActiveAsync(fx)).Single();
            AssertEqual(root.Id, freeze.ScopeId, "the root, whichever lineage went past it");
            AssertEqual(FreezePlacerEnum.Guard, freeze.PlacedBy);
            AssertEqual(GuardEnum.LineageWork, freeze.Guard);
            AssertFalse(freeze.Cancel, "work that runs may finish");
            AssertEqual(LineageStateEnum.Frozen, (await fx.Db.Lineages.ReadAsync(root.Id))!.State);
            AssertEqual(LineageStateEnum.Frozen, (await fx.Db.Lineages.ReadAsync(caused.Id))!.State);

            await fx.Lineages.CountAsync(At(root), 1, 0);
            AssertEqual(1, (await ActiveAsync(fx)).Count, "frozen once");
            GuardEvent trip = (await new LineageService(fx.Db, fx.Lineages).ReadAsync(fx.Admin, caused.Id)).GuardEvents.Single();
            AssertEqual(5L, trip.Limit);
            AssertEqual(6L, trip.Used);
            AssertEqual(freeze.Id, trip.FreezeId);
            AssertContains("limit is 5", trip.Detail);
        }

        private static async Task ExtendAsync(LineageFixture fx)
        {
            fx.Settings.Guards.LineageWork.Limit = 2;
            Lineage root = await fx.OpenAsync(fx.Executive.Id);
            await fx.Lineages.CountAsync(At(root), 3, 0);
            Freeze freeze = (await ActiveAsync(fx)).Single();
            AuthContext token = new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, IsTenantAdmin = true, AuthMethod = "Bearer" };
            await AssertThrowsAsync<PersonOnlyException>(() => fx.Freezes.ReleaseAsync(token, freeze.Id, "go on", "test"));
            await fx.Freezes.ReleaseAsync(fx.Admin, freeze.Id, "go on", "test");
            AssertEqual(LineageStateEnum.Open, (await fx.Db.Lineages.ReadAsync(root.Id))!.State);
            await fx.Lineages.CountAsync(At(root), 1, 0);
            AssertEqual(0, (await ActiveAsync(fx)).Count, "4 of 4");
            await fx.Lineages.CountAsync(At(root), 1, 0);
            AssertEqual(1, (await ActiveAsync(fx)).Count, "5 of 4");
        }

        private static async Task DirectAsync(LineageFixture fx)
        {
            fx.Settings.Guards.LineageWork.Limit = 2;
            fx.Settings.Guards.RunsPerDay.Limit = 2;
            Lineage direct = await fx.OpenAsync(null, LineageRootKindEnum.Person);
            await fx.Lineages.CountAsync(At(direct), 50, 0);
            AssertEqual(0, (await ActiveAsync(fx)).Count, "one person's voyage");
            await fx.Lineages.CountAsync(new LineagePosition { LineageId = direct.Id, Hop = 1, Depth = 1 }, 1, 0);
            AssertEqual(1, (await ActiveAsync(fx)).Count, "once a run hands it on, the ceiling applies");
        }

        private static async Task AgeAsync(LineageFixture fx)
        {
            DateTime start = fx.Now;
            Lineage old = await fx.OpenAsync(fx.Executive.Id);
            Lineage objective = await fx.OpenAsync(fx.Executive.Id, LineageRootKindEnum.Objective);
            await fx.MissionAsync(old);
            await fx.MissionAsync(objective);
            fx.Now = start.AddDays(6.9);
            AssertEqual(0, await fx.Lineages.Guard.CheckAgesAsync());
            fx.Now = start.AddDays(7.1);
            fx.Settings.Guards.LineageAge.Enabled = false;
            AssertEqual(0, await fx.Lineages.Guard.CheckAgesAsync(), "switched off");
            fx.Settings.Guards.LineageAge.Enabled = true;
            AssertEqual(1, await fx.Lineages.Guard.CheckAgesAsync());
            AssertEqual(0, await fx.Lineages.Guard.CheckAgesAsync(), "once");
            AssertEqual(old.Id, (await ActiveAsync(fx)).Single().ScopeId);
            fx.Now = start.AddDays(30.1);
            AssertEqual(1, await fx.Lineages.Guard.CheckAgesAsync());
            AssertTrue((await ActiveAsync(fx)).Any(f => f.ScopeId == objective.Id), "the objective's, later");
        }

        private static async Task RootsAsync(LineageFixture fx)
        {
            fx.Settings.Guards.RootsOpened.Limit = 2;
            await fx.OpenAsync(fx.Executive.Id);
            await fx.OpenAsync(fx.Executive.Id);
            for (int i = 0; i < 2; i++)
            {
                GuardTrippedException? refused = null;
                try { await fx.OpenAsync(fx.Executive.Id); }
                catch (GuardTrippedException ex) { refused = ex; }
                AssertNotNull(refused, "refused");
                AssertEqual(GuardEnum.RootsOpened, refused!.Guard);
                AssertEqual(2L, refused.Limit);
                AssertEqual(2L, refused.Used);
            }

            AssertEqual(1L, (await fx.Db.GuardEvents.EnumeratePageAsync(new EnumerationQuery(), new ScopedEnumerationFilter(), new GuardEventCriteria { Guard = GuardEnum.RootsOpened })).TotalRecords, "one trip a day");
            await fx.OpenAsync(fx.Other.Id);
            await fx.OpenAsync(fx.Executive.Id, LineageRootKindEnum.Person);
            fx.Now = fx.Now.AddDays(1);
            await fx.OpenAsync(fx.Executive.Id);
        }

        private static async Task RunsAsync(LineageFixture fx)
        {
            fx.Now = DateTime.UtcNow;
            fx.Settings.Guards.RunsPerDay.Limit = 2;
            Lineage lineage = await fx.OpenAsync(fx.Executive.Id);
            for (int i = 0; i < 2; i++) await fx.MissionAsync(lineage);
            await fx.Lineages.CountAsync(At(lineage), 2, 0);
            AssertEqual(0, (await ActiveAsync(fx)).Count, "at the limit");
            await fx.MissionAsync(lineage);
            await fx.Lineages.CountAsync(At(lineage), 1, 0);
            Freeze freeze = (await ActiveAsync(fx)).Single();
            AssertEqual(FreezeScopeEnum.Subtree, freeze.Scope);
            AssertEqual(fx.Executive.Id, freeze.ScopeId);
            AssertNotNull(await fx.Lineages.Gate.FindHoldAsync(Constants.DefaultTenantId, fx.Report.Id, null), "everyone below it");
            AssertNull(await fx.Lineages.Gate.FindHoldAsync(Constants.DefaultTenantId, fx.Other.Id, null), "nobody else");
        }

        private static LineagePosition At(Lineage lineage)
        {
            return new LineagePosition { LineageId = lineage.Id, Hop = lineage.HighestHop, Depth = lineage.GreatestDepth };
        }

        private static Task<List<Freeze>> ActiveAsync(LineageFixture fx)
        {
            return fx.Db.Freezes.EnumerateActiveAsync(Constants.DefaultTenantId);
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<LineageFixture, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, async ct =>
            {
                using LineageFixture fx = await LineageFixture.CreateAsync().ConfigureAwait(false);
                await body(fx).ConfigureAwait(false);
            }, tags: new List<string> { tag });
        }
    }
}
