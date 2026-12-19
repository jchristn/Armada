namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Which guard limit applies and who changes it (AG-7.10), the exchanges that go nowhere (AG-7.11), and what a person decides
    /// about a lineage that a guard froze (AG-7.12).
    /// </summary>
    public sealed class GuardPolicySuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.GuardPolicy";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("tenant_limit_applies", "A tenant's limit replaces the server's, off included, and clearing it brings the server's back", TestTags.Positive, TenantAsync),
                Case("subtree_is_stricter_only", "A team's limit holds for everyone in the team and nobody else, and is never looser than the tenant's", TestTags.Positive, SubtreeAsync),
                Case("hosted_tenant_is_stricter_only", "On a hosted server a tenant may not loosen a limit or switch a guard off", TestTags.Negative, HostedAsync),
                Case("only_people_set_limits", "A token, a run, a plain user and another tenant change nothing", TestTags.Negative, WhoAsync),
                Case("input", "An unknown setting, no value, a zero, a companion's switch and an employee without a team are refused", TestTags.Negative, InputAsync),
                Case("explain_says_source_and_use", "Explaining a guard names where its limit comes from and how much a lineage used", TestTags.Positive, ExplainAsync),
                Case("trip_keeps_chain_and_tells", "A trip stores the acts that led to it and is announced", TestTags.Positive, ChainAsync),
                Case("hop_limit_refuses_the_hand", "The work of a run at the hop limit cannot be handed on", TestTags.Negative, HopAsync),
                Case("ping_pong_freezes_the_thread", "The sixth exchange with no new state holds the thread and escalates, and the seventh is refused", TestTags.Positive, PingPongAsync),
                Case("returning_state_resets_nothing", "A state held before, or the same change committed again, does not start the exchanges over; a new one does", TestTags.Negative, StateAsync),
                Case("release_with_higher_limit", "A release with a limit of its own gives it to this lineage only, counted from now", TestTags.Positive, RaiseAsync),
                Case("release_after_a_jump_goes_on", "A lineage that used far more than its limit goes on after a plain release, up to what it used plus the limit", TestTags.Positive, JumpAsync),
                Case("close_cancels_and_closes", "Closing a frozen lineage cancels its waiting work and voyages and closes every lineage under the root", TestTags.Positive, CloseAsync),
                Case("decisions_need_a_guard_freeze_of_a_lineage", "A limit or a close is refused for a person's freeze and for an organization, and stays a person's", TestTags.Negative, DecisionAsync),
                Case("guard_freeze_waits_in_the_inbox", "A guard's freeze waits in the inbox of the people who can settle it, with the answers it takes, until it is released", TestTags.Positive, InboxAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Guard limits and decisions", cases);
        }

        private static async Task TenantAsync(LineageFixture fx)
        {
            GuardService guards = Guards(fx);
            GuardLimit set = await guards.SetAsync(fx.Admin, new GuardSetRequest { Setting = "HOPLIMIT", Limit = 20 });
            AssertEqual("hopLimit", set.Setting);
            AssertTrue(set.Enabled, "only the number changed");
            AssertEqual(Constants.DefaultUserId, set.SetByUserId);
            GuardLimitInForce now = await InForceAsync(fx, "hopLimit", fx.Report.Id);
            AssertEqual(20L, now.Limit);
            AssertEqual(GuardLimitScopeEnum.Tenant, now.Source);
            await guards.SetAsync(fx.Admin, new GuardSetRequest { Setting = "lineageAge", Enabled = false });
            AssertFalse((await InForceAsync(fx, "objectiveAge", null)).Enabled, "a companion follows its switch");
            AssertEqual(2, (await guards.ReadAsync(fx.Admin)).Set.Count);
            AssertEqual(8L, (await guards.ClearAsync(fx.Admin, "hopLimit", null)).Limit);
            await AssertThrowsAsync<KeyNotFoundException>(() => guards.ClearAsync(fx.Admin, "hopLimit", null));
            AssertEqual(8L, (await fx.Lineages.Guard.Policy.EffectiveAsync("ten_other")).HopLimit.Limit, "another tenant has the server's");
        }

        private static async Task SubtreeAsync(LineageFixture fx)
        {
            GuardService guards = Guards(fx);
            await guards.SetAsync(fx.Admin, new GuardSetRequest { Setting = "sendRate", Limit = 20 });
            await guards.SetAsync(fx.Admin, new GuardSetRequest { Setting = "sendRate", Limit = 5, EmployeeId = fx.Executive.Id });
            AssertEqual(5L, (await InForceAsync(fx, "sendRate", fx.Executive.Id)).Limit);
            GuardLimitInForce report = await InForceAsync(fx, "sendRate", fx.Report.Id);
            AssertEqual(5L, report.Limit);
            AssertEqual(fx.Executive.Id, report.SourceId);
            AssertEqual(20L, (await InForceAsync(fx, "sendRate", fx.Other.Id)).Limit, "another team");
            await AssertThrowsAsync<ArgumentException>(() => guards.SetAsync(fx.Admin, new GuardSetRequest { Setting = "sendRate", Limit = 21, EmployeeId = fx.Executive.Id }));
            await AssertThrowsAsync<ArgumentException>(() => guards.SetAsync(fx.Admin, new GuardSetRequest { Setting = "sendRate", Enabled = false, EmployeeId = fx.Executive.Id }));
            await AssertThrowsAsync<ArgumentException>(() => guards.SetAsync(fx.Admin, new GuardSetRequest { Setting = "retuneInterval", Limit = 23, EmployeeId = fx.Executive.Id }), "a shorter interval is looser");
            await guards.SetAsync(fx.Admin, new GuardSetRequest { Setting = "retuneInterval", Limit = 48, EmployeeId = fx.Executive.Id });

            // The tenant became stricter than the team's own limit: the stricter one holds.
            await guards.SetAsync(fx.Admin, new GuardSetRequest { Setting = "sendRate", Limit = 3 });
            AssertEqual(3L, (await InForceAsync(fx, "sendRate", fx.Report.Id)).Limit);
        }

        private static async Task HostedAsync(LineageFixture fx)
        {
            GuardService guards = Guards(fx);
            await guards.SetAsync(fx.Admin, new GuardSetRequest { Setting = "lineageWork", Limit = 900 });
            fx.Settings.HostedMode = true;
            AssertEqual(200L, (await InForceAsync(fx, "lineageWork", null)).Limit, "a looser limit from before does not hold");
            await AssertThrowsAsync<ArgumentException>(() => guards.SetAsync(fx.Admin, new GuardSetRequest { Setting = "lineageWork", Limit = 201 }));
            await AssertThrowsAsync<ArgumentException>(() => guards.SetAsync(fx.Admin, new GuardSetRequest { Setting = "lineageWork", Enabled = false }));
            await guards.SetAsync(fx.Admin, new GuardSetRequest { Setting = "lineageWork", Limit = 100 });
            AssertEqual(100L, (await InForceAsync(fx, "lineageWork", null)).Limit);
            AssertTrue((await guards.ReadAsync(fx.Admin)).StricterOnly);
        }

        private static async Task WhoAsync(LineageFixture fx)
        {
            GuardService guards = Guards(fx);
            GuardSetRequest looser = new GuardSetRequest { Setting = "lineageWork", Limit = 5000 };
            AuthContext token = Caller(Constants.DefaultUserId, true);
            token.AuthMethod = "Bearer";
            token.CredentialKind = CredentialKindEnum.Personal;
            await AssertThrowsAsync<PersonOnlyException>(() => guards.SetAsync(token, looser));
            AuthContext run = Caller(Constants.DefaultUserId, true);
            run.EmployeeId = fx.Executive.Id;
            await AssertThrowsAsync<PersonOnlyException>(() => guards.SetAsync(run, looser));
            await AssertThrowsAsync<PersonOnlyException>(() => guards.ClearAsync(run, "lineageWork", null));
            AuthContext user = Caller("usr_someone", false);
            await AssertThrowsAsync<UnauthorizedAccessException>(() => guards.SetAsync(user, looser));
            await AssertThrowsAsync<UnauthorizedAccessException>(() => guards.SetAsync(user, new GuardSetRequest { Setting = "lineageWork", Limit = 5, EmployeeId = fx.Executive.Id }));
            AuthContext other = Caller("usr_other", true);
            other.TenantId = "ten_other";
            await AssertThrowsAsync<KeyNotFoundException>(() => guards.SetAsync(other, new GuardSetRequest { Setting = "lineageWork", Limit = 5, EmployeeId = fx.Executive.Id }));
            await AssertThrowsAsync<KeyNotFoundException>(() => guards.ExplainAsync(other, null, fx.Executive.Id));
            AssertEqual(0, (await guards.ReadAsync(fx.Admin)).Set.Count, "nothing was set");
        }

        private static async Task InputAsync(LineageFixture fx)
        {
            GuardService guards = Guards(fx);
            foreach (GuardSetRequest bad in new[]
            {
                new GuardSetRequest { Setting = "speed", Limit = 1 }, new GuardSetRequest { Setting = "span" }, new GuardSetRequest { Setting = "span", Limit = 0 },
                new GuardSetRequest { Setting = "objectiveAge", Enabled = false }, new GuardSetRequest { Setting = "judgeReworkRounds", Enabled = false },
                new GuardSetRequest { Setting = "span", Limit = 3, EmployeeId = fx.Report.Id }
            })
                await AssertThrowsAsync<ArgumentException>(() => guards.SetAsync(fx.Admin, bad), bad.Setting);
            await AssertThrowsAsync<ArgumentException>(() => guards.ExplainAsync(fx.Admin, "Speed"));
        }

        private static async Task ExplainAsync(LineageFixture fx)
        {
            GuardService guards = Guards(fx);
            fx.Settings.Guards.LineageWork.Limit = 5;
            Lineage lineage = await fx.OpenAsync(fx.Executive.Id);
            await fx.Lineages.CountAsync(At(lineage), 3, 1);
            GuardExplanation work = (await guards.ExplainAsync(fx.Admin, "LineageWork", null, lineage.Id)).Guards.Single();
            AssertEqual(GuardActionEnum.FreezeLineage, work.Action);
            AssertEqual(5L, work.Limits.Single().Limit);
            AssertEqual((long?)4L, work.Limits.Single().Used);
            AssertEqual(GuardLimitScopeEnum.Server, work.Limits.Single().Source);

            // A run that names nothing asks about itself.
            AuthContext run = Caller(Constants.DefaultUserId, false);
            run.EmployeeId = fx.Report.Id;
            run.LineageId = lineage.Id;
            GuardsInForce own = await guards.ExplainAsync(run);
            AssertEqual(fx.Report.Id, own.EmployeeId);
            AssertEqual(lineage.Id, own.LineageId);
            AssertEqual(Enum.GetValues<GuardEnum>().Length, own.Guards.Count, "every guard");
            AssertEqual((long?)1L, own.Guards.Single(g => g.Guard == GuardEnum.TreeDepth).Limits.Single().Used, "one level below the executive");
            AssertNull(own.Guards.Single(g => g.Guard == GuardEnum.SendRate).Limits.Single().Used, "a rate has no standing count");
            AssertEqual((long?)4L, (await guards.ExplainAsync(run, "lineagework")).Guards.Single().Limits.Single().Used);
        }

        private static async Task ChainAsync(LineageFixture fx)
        {
            fx.Settings.Guards.LineageWork.Limit = 1;
            RecordingLineageEvents heard = new RecordingLineageEvents();
            fx.Lineages.Events = heard;
            Lineage root = await fx.OpenAsync(fx.Executive.Id);
            Lineage caused = await fx.OpenAsync(fx.Executive.Id, LineageRootKindEnum.Trigger, new LineagePosition { LineageId = root.Id, Hop = 1, Depth = 1 });
            Mission first = await fx.MissionAsync(caused, fx.Report);
            await fx.Lineages.CountAsync(At(caused), 0, 2);
            GuardEvent trip = (await TripsAsync(fx, GuardEnum.LineageWork)).Single();
            AssertEqual(root.Id, trip.RootLineageId);
            AssertEqual(root.Id + "," + caused.Id + "," + first.Id, String.Join(",", trip.Chain.Select(a => a.Id)), "from the root, through the lineage it opened, to the work in it");
            AssertEqual("Lineage,Lineage,Mission", String.Join(",", trip.Chain.Select(a => a.Kind)));
            GuardTripped told = heard.Trips.Single();
            AssertEqual(trip.Id, told.Id);
            AssertEqual(trip.FreezeId, told.FreezeId);
            AssertEqual(1L, told.Limit);
        }

        private static async Task HopAsync(LineageFixture fx)
        {
            fx.Settings.Guards.HopLimit.Limit = 2;
            Lineage root = await fx.OpenAsync(fx.Executive.Id);
            await fx.OpenAsync(fx.Executive.Id, LineageRootKindEnum.Trigger, new LineagePosition { LineageId = root.Id, Hop = 2, Depth = 0 });
            await AssertThrowsAsync<GuardTrippedException>(() => fx.OpenAsync(fx.Executive.Id, LineageRootKindEnum.Trigger, new LineagePosition { LineageId = root.Id, Hop = 3, Depth = 0 }));
            GuardEvent trip = (await TripsAsync(fx, GuardEnum.HopLimit)).Single();
            AssertEqual(3L, trip.Used);
            AssertEqual(GuardActionEnum.Refuse, trip.Action);
        }

        private static async Task PingPongAsync(LineageFixture fx)
        {
            RecordingEscalations told = new RecordingEscalations();
            fx.Lineages.Guard.Escalations = told;
            fx.Lineages.Guard.Threads = told;
            Lineage lineage = await fx.OpenAsync(fx.Executive.Id);
            for (int i = 1; i <= 5; i++) AssertNull(await fx.Lineages.Guard.CountExchangeAsync(Exchange(fx, lineage, i % 2 == 0)), "exchange " + i);
            GuardEvent? trip = await fx.Lineages.Guard.CountExchangeAsync(Exchange(fx, lineage, true));
            AssertEqual(6L, trip?.Used ?? 0);
            AssertEqual("mth_1", told.Stopped.Single());
            AssertEqual(GuardEnum.PingPong, told.Trips.Single().Guard);
            await AssertThrowsAsync<GuardTrippedException>(() => fx.Lineages.Guard.CountExchangeAsync(Exchange(fx, lineage, false)));
            AssertEqual(1, (await TripsAsync(fx, GuardEnum.PingPong)).Count, "recorded once");
            GuardExchange another = Exchange(fx, lineage, false);
            another.Subject = "fnd_2";
            AssertNull(await fx.Lineages.Guard.CountExchangeAsync(another), "another subject counts by itself");
        }

        private static async Task StateAsync(LineageFixture fx)
        {
            fx.Settings.Guards.PingPong.Limit = 2;
            LoopGuard guard = fx.Lineages.Guard;
            Lineage lineage = await fx.OpenAsync(fx.Executive.Id);
            AssertTrue(await guard.RecordStateAsync(Constants.DefaultTenantId, "fnd_1", "Open"));
            AssertNull(await guard.CountExchangeAsync(Exchange(fx, lineage, true)));
            AssertTrue(await guard.RecordStateAsync(Constants.DefaultTenantId, "fnd_1", "Fixed"), "new: the count starts over");
            AssertNull(await guard.CountExchangeAsync(Exchange(fx, lineage, true)));
            AssertFalse(await guard.RecordStateAsync(Constants.DefaultTenantId, "fnd_1", "Open"), "held before");
            AssertNotNull(await guard.CountExchangeAsync(Exchange(fx, lineage, true)), "the second since the last new state");

            AssertTrue(await guard.RecordCommitAsync(Constants.DefaultTenantId, lineage.Id, "diff --git a/x b/x\nindex 1..2\n@@ -1 +1 @@\n-a\n+b"));
            AssertNull(await guard.CountExchangeAsync(Exchange(fx, lineage, true)), "a new change");
            AssertFalse(await guard.RecordCommitAsync(Constants.DefaultTenantId, lineage.Id, "diff --git a/x b/x\nindex 3..4\n@@ -9 +9 @@\n-a\n+b"), "the same change under other ids");
            AssertNotNull(await guard.CountExchangeAsync(Exchange(fx, lineage, true)));
        }

        private static async Task JumpAsync(LineageFixture fx)
        {
            fx.Settings.Guards.LineageWork.Limit = 2;
            Lineage root = await fx.OpenAsync(fx.Executive.Id);
            await fx.Lineages.CountAsync(At(root), 9, 0);
            Freeze freeze = (await ActiveAsync(fx)).Single();
            AssertContains("caused 9 missions", freeze.Reason, "what a person reads");
            fx.Now = fx.Now.AddMinutes(1);
            await fx.Freezes.SettleAsync(fx.Admin, freeze.Id, new FreezeReleaseRequest(), "test");
            await fx.Lineages.CountAsync(At(root), 2, 0);
            AssertEqual(0, (await ActiveAsync(fx)).Count, "11 of 11");
            await fx.Lineages.CountAsync(At(root), 1, 0);
            AssertEqual(1, (await ActiveAsync(fx)).Count, "12 of 11");
        }

        private static async Task RaiseAsync(LineageFixture fx)
        {
            fx.Settings.Guards.LineageWork.Limit = 2;
            Lineage root = await fx.OpenAsync(fx.Executive.Id);
            Lineage other = await fx.OpenAsync(fx.Executive.Id);
            await fx.Lineages.CountAsync(At(root), 3, 0);
            Freeze freeze = (await ActiveAsync(fx)).Single();
            await AssertThrowsAsync<ArgumentException>(() => fx.Freezes.SettleAsync(fx.Admin, freeze.Id, new FreezeReleaseRequest { Limit = 3 }, "test"), "used up already");
            AssertEqual(1, (await ActiveAsync(fx)).Count, "still frozen");
            fx.Now = fx.Now.AddMinutes(1);
            await fx.Freezes.SettleAsync(fx.Admin, freeze.Id, new FreezeReleaseRequest { Limit = 5 }, "test");
            GuardLimitInForce given = (await Guards(fx).ExplainAsync(fx.Admin, "LineageWork", null, root.Id)).Guards.Single().Limits.Single();
            AssertEqual(GuardLimitScopeEnum.Lineage, given.Source);
            AssertEqual(5L, given.Limit);
            await fx.Lineages.CountAsync(At(root), 2, 0);
            AssertEqual(0, (await ActiveAsync(fx)).Count, "5 of 5");
            await fx.Lineages.CountAsync(At(root), 1, 0);
            AssertEqual(1, (await ActiveAsync(fx)).Count, "6 of 5");
            await fx.Lineages.CountAsync(At(other), 3, 0);
            AssertEqual(2, (await ActiveAsync(fx)).Count, "the other lineage kept the old limit");
        }

        private static async Task CloseAsync(LineageFixture fx)
        {
            fx.Settings.Guards.LineageWork.Limit = 1;
            Lineage root = await fx.OpenAsync(fx.Executive.Id);
            Lineage caused = await fx.OpenAsync(fx.Executive.Id, LineageRootKindEnum.Trigger, new LineagePosition { LineageId = root.Id, Hop = 1, Depth = 1 });
            Mission waiting = await fx.MissionAsync(root);
            Mission produced = await fx.MissionAsync(caused, fx.Report, MissionStatusEnum.WorkProduced);
            Mission done = await fx.MissionAsync(caused, fx.Report, MissionStatusEnum.Complete);
            Mission outside = await fx.MissionAsync(await fx.OpenAsync(fx.Other.Id));
            Voyage voyage = await fx.Db.Voyages.CreateAsync(new Voyage("runaway") { TenantId = Constants.DefaultTenantId, LineageId = root.Id, Status = VoyageStatusEnum.InProgress });
            await fx.Lineages.CountAsync(At(root), 2, 0);
            Freeze freeze = (await ActiveAsync(fx)).Single();
            await fx.Freezes.SettleAsync(fx.Admin, freeze.Id, new FreezeReleaseRequest { Action = FreezeReleaseActionEnum.CloseLineage, Reason = "runaway" }, "test");
            foreach (Mission mission in new[] { waiting, produced })
            {
                Mission now = (await fx.Db.Missions.ReadAsync(mission.Id))!;
                AssertEqual(MissionStatusEnum.Cancelled, now.Status);
                AssertContains(freeze.Id, now.FailureReason ?? "");
            }

            AssertEqual(MissionStatusEnum.Complete, (await fx.Db.Missions.ReadAsync(done.Id))!.Status);
            AssertEqual(MissionStatusEnum.Pending, (await fx.Db.Missions.ReadAsync(outside.Id))!.Status);
            AssertEqual(VoyageStatusEnum.Cancelled, (await fx.Db.Voyages.ReadAsync(voyage.Id))!.Status);
            foreach (Lineage lineage in new[] { root, caused }) AssertEqual(LineageStateEnum.Closed, (await fx.Db.Lineages.ReadAsync(lineage.Id))!.State);
            AssertEqual(FreezeStateEnum.Released, (await fx.Db.Freezes.ReadAsync(freeze.Id))!.State);
        }

        private static async Task DecisionAsync(LineageFixture fx)
        {
            Lineage lineage = await fx.OpenAsync(fx.Executive.Id);
            Freeze byPerson = (await fx.Freezes.PlaceAsync(fx.Admin, new FreezeRequest { Scope = FreezeScopeEnum.Lineage, ScopeId = lineage.Id, Reason = "look" }, "test")).Freeze;
            FreezeReleaseRequest close = new FreezeReleaseRequest { Action = FreezeReleaseActionEnum.CloseLineage };
            await AssertThrowsAsync<ArgumentException>(() => fx.Freezes.SettleAsync(fx.Admin, byPerson.Id, close, "test"));
            await fx.Freezes.SettleAsync(fx.Admin, byPerson.Id, new FreezeReleaseRequest(), "test");

            fx.Settings.Guards.LineageWork.Limit = 1;
            await fx.Lineages.CountAsync(At(lineage), 2, 0);
            Freeze freeze = (await ActiveAsync(fx)).Single();
            await AssertThrowsAsync<ArgumentException>(() => fx.Freezes.SettleAsync(fx.Admin, freeze.Id, new FreezeReleaseRequest { Action = FreezeReleaseActionEnum.CloseLineage, Limit = 9 }, "test"));
            AuthContext token = Caller(Constants.DefaultUserId, true);
            token.AuthMethod = "Bearer";
            token.CredentialKind = CredentialKindEnum.Harness;
            foreach (FreezeReleaseRequest request in new[] { close, new FreezeReleaseRequest { Limit = 9 }, new FreezeReleaseRequest() })
                await AssertThrowsAsync<PersonOnlyException>(() => fx.Freezes.SettleAsync(token, freeze.Id, request, "test"));
            AssertEqual(1, (await ActiveAsync(fx)).Count);
        }

        private static async Task InboxAsync(LineageFixture fx)
        {
            fx.Settings.Guards.LineageWork.Limit = 1;
            Lineage lineage = await fx.OpenAsync(fx.Executive.Id);
            await fx.Lineages.CountAsync(At(lineage), 2, 0);
            Freeze freeze = (await ActiveAsync(fx)).Single();
            InboxService inbox = new InboxService(fx.Db, fx.Logging, fx.Settings);
            InboxItem item = (await inbox.EnumerateAsync(fx.Admin, new EnumerationQuery())).Objects.Single(i => i.Kind == InboxItemKinds.GuardFreeze);
            AssertEqual(freeze.Id, item.EntityId);
            AssertEqual(InboxTierEnum.Decision, item.Tier);
            AssertEqual("release,raise_limit,close_lineage", String.Join(",", item.Options));
            AssertContains(fx.Executive.Name, item.Title);
            AssertContains("LineageWork counted 2 and the limit is 1", item.Detail);
            AssertEqual(0L, await inbox.CountAsync(Caller("usr_someone", false), new[] { InboxItemKinds.GuardFreeze }), "someone who cannot settle it");
            await fx.Freezes.ReleaseAsync(fx.Admin, freeze.Id, "go on", "test");
            AssertEqual(0L, await inbox.CountAsync(fx.Admin, new[] { InboxItemKinds.GuardFreeze }));

            Freeze organization = await fx.Lineages.Freezes.PlaceAsync(new Freeze { TenantId = Constants.DefaultTenantId, Scope = FreezeScopeEnum.Subtree, ScopeId = fx.Executive.Id, Reason = "runs", PlacedBy = FreezePlacerEnum.Guard, Guard = GuardEnum.RunsPerDay });
            InboxItem whole = (await inbox.EnumerateAsync(fx.Admin, new EnumerationQuery())).Objects.Single(i => i.EntityId == organization.Id);
            AssertEqual("release", String.Join(",", whole.Options), "an organization is released and no more");
        }

        private static GuardService Guards(LineageFixture fx)
        {
            return new GuardService(fx.Db, fx.Settings, fx.Lineages);
        }

        private static async Task<GuardLimitInForce> InForceAsync(LineageFixture fx, string setting, string? employeeId)
        {
            return (await fx.Lineages.Guard.Policy.ReadAsync(Constants.DefaultTenantId, employeeId)).Single(l => l.Setting == setting);
        }

        private static async Task<List<GuardEvent>> TripsAsync(LineageFixture fx, GuardEnum guard)
        {
            return (await Guards(fx).EnumerateEventsAsync(fx.Admin, new EnumerationQuery(), new GuardEventCriteria { Guard = guard })).Objects;
        }

        private static GuardExchange Exchange(LineageFixture fx, Lineage lineage, bool down)
        {
            return new GuardExchange { TenantId = Constants.DefaultTenantId, FromEmployeeId = down ? fx.Executive.Id : fx.Report.Id, ToEmployeeId = down ? fx.Report.Id : fx.Executive.Id, Subject = "fnd_1", LineageId = lineage.Id, ThreadId = "mth_1" };
        }

        private static LineagePosition At(Lineage lineage)
        {
            return new LineagePosition { LineageId = lineage.Id, Hop = lineage.HighestHop, Depth = lineage.GreatestDepth };
        }

        private static Task<List<Freeze>> ActiveAsync(LineageFixture fx)
        {
            return fx.Db.Freezes.EnumerateActiveAsync(Constants.DefaultTenantId);
        }

        private static AuthContext Caller(string userId, bool tenantAdmin)
        {
            return new AuthContext { IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = userId, IsTenantAdmin = tenantAdmin, AuthMethod = "Session", CredentialKind = CredentialKindEnum.Session };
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
