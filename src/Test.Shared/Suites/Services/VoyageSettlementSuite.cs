namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Hosting;
    using Armada.Core.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Terminal status chosen by <see cref="VoyageSettlement.DecideAsync"/> once every mission has settled,
    /// and the voyage.completed event recorded when settlement applies it.
    /// </summary>
    public sealed class VoyageSettlementSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.VoyageSettlement";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("all_cancelled_settles_cancelled", "Every cancelled mission settles the voyage as Cancelled", TestTags.Positive, async () =>
            {
                VoyageStatusEnum? settled = await SettleAsync(MissionStatusEnum.Cancelled, MissionStatusEnum.Cancelled).ConfigureAwait(false);
                AssertEqual(VoyageStatusEnum.Cancelled, settled, "every mission cancelled");
            }));

            cases.Add(CaseAsync("cancelled_and_work_produced_without_complete_settles_failed", "Cancelled plus settled WorkProduced and no Complete settles the voyage as Failed", TestTags.Positive, async () =>
            {
                VoyageStatusEnum? settled = await SettleAsync(MissionStatusEnum.Cancelled, MissionStatusEnum.WorkProduced).ConfigureAwait(false);
                AssertEqual(VoyageStatusEnum.Failed, settled, "cancelled work with no completed mission");
            }));

            cases.Add(CaseAsync("complete_and_cancelled_settles_complete", "A completed mission with a cancelled mission settles the voyage as Complete", TestTags.Positive, async () =>
            {
                VoyageStatusEnum? settled = await SettleAsync(MissionStatusEnum.Complete, MissionStatusEnum.Cancelled).ConfigureAwait(false);
                AssertEqual(VoyageStatusEnum.Complete, settled, "completed mission present");
            }));

            cases.Add(CaseAsync("failed_mission_settles_failed", "A failed mission settles the voyage as Failed", TestTags.Positive, async () =>
            {
                VoyageStatusEnum? settled = await SettleAsync(MissionStatusEnum.Failed, MissionStatusEnum.Complete).ConfigureAwait(false);
                AssertEqual(VoyageStatusEnum.Failed, settled, "failed mission");
            }));

            cases.Add(CaseAsync("landing_failed_mission_settles_failed", "A landing-failed mission settles the voyage as Failed", TestTags.Positive, async () =>
            {
                VoyageStatusEnum? settled = await SettleAsync(MissionStatusEnum.LandingFailed, MissionStatusEnum.WorkProduced).ConfigureAwait(false);
                AssertEqual(VoyageStatusEnum.Failed, settled, "landing-failed mission");
            }));

            cases.Add(CaseAsync("work_produced_only_settles_complete", "Settled WorkProduced missions and no cancelled mission settle the voyage as Complete", TestTags.Positive, async () =>
            {
                VoyageStatusEnum? settled = await SettleAsync(MissionStatusEnum.WorkProduced).ConfigureAwait(false);
                AssertEqual(VoyageStatusEnum.Complete, settled, "work produced only");
            }));

            cases.Add(CaseAsync("held_landing_keeps_voyage_open", "A stage whose landing waits for approval keeps the voyage open; once allowed or denied it settles", TestTags.Positive, async () =>
            {
                Mission built = new Mission("Build") { Status = MissionStatusEnum.Complete };
                Mission held = new Mission("Land") { Status = MissionStatusEnum.WorkProduced, LandingHeld = true, StartedUtc = DateTime.UtcNow.AddMinutes(-5) };
                List<Mission> missions = new List<Mission> { built, held };
                Func<Task<HashSet<string>>> noQueue = () => Task.FromResult(new HashSet<string>());
                AssertEqual(VoyageStatusEnum.Complete, await VoyageSettlement.DecideAsync(missions, _ => false, noQueue).ConfigureAwait(false), "never proposed (landing mode None): nobody is asked, so it does not wait");
                held.LandingProposedUtc = DateTime.UtcNow.AddMinutes(-1);
                AssertNull(await VoyageSettlement.DecideAsync(missions, _ => false, noQueue).ConfigureAwait(false), "the landing still waits for its approvers");
                AssertNull(await VoyageSettlement.DecideAsync(missions, _ => false, noQueue, _ => Task.FromResult(false)).ConfigureAwait(false), "not denied: it still waits");
                AssertEqual(VoyageStatusEnum.Complete, await VoyageSettlement.DecideAsync(missions, _ => false, noQueue, m => Task.FromResult(m.Id == held.Id)).ConfigureAwait(false), "a denied landing no longer waits");
                held.LandingReleasedUtc = DateTime.UtcNow;
                AssertEqual(VoyageStatusEnum.Complete, await VoyageSettlement.DecideAsync(missions, _ => false, noQueue).ConfigureAwait(false), "an allowed landing is no longer held");
            }));

            cases.Add(new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: "completed_voyage_records_one_event",
                displayName: "A completed voyage records one voyage.completed event",
                executeAsync: async (CancellationToken token) =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    DatabaseDriver database = testDb.Driver;
                    TenantMetadata tenant = await database.Tenants.CreateAsync(new TenantMetadata { Name = "voyage-owner" }, token).ConfigureAwait(false);
                    UserMaster user = await database.Users.CreateAsync(new UserMaster { TenantId = tenant.Id, Email = "voyage-owner@acceptance.invalid" }, token).ConfigureAwait(false);
                    Voyage voyage = await database.Voyages.CreateAsync(new Voyage("completed") { TenantId = tenant.Id, UserId = user.Id, Status = VoyageStatusEnum.InProgress }).ConfigureAwait(false);
                    await database.Missions.CreateAsync(new Mission("finished")
                    {
                        TenantId = tenant.Id,
                        UserId = user.Id,
                        VoyageId = voyage.Id,
                        Status = MissionStatusEnum.Complete
                    }).ConfigureAwait(false);

                    LoggingModule logging = LocalLogging.Create();
                    VoyageService service = new VoyageService(logging, database);
                    await service.CheckCompletionsAsync(token: token).ConfigureAwait(false);

                    Voyage? settled = await database.Voyages.ReadAsync(voyage.Id, token).ConfigureAwait(false);
                    AssertEqual(VoyageStatusEnum.Complete, settled!.Status);
                    List<ArmadaEvent> events = await database.Events.EnumerateByVoyageAsync(voyage.Id, 100, token).ConfigureAwait(false);
                    List<ArmadaEvent> completed = events.Where(evt => evt.EventType == "voyage.completed").ToList();
                    AssertEqual(1, completed.Count, "the transition stores one completion event");
                    AssertEqual(voyage.Id, completed[0].VoyageId);
                    AssertEqual("voyage", completed[0].EntityType);
                    AssertEqual(voyage.Id, completed[0].EntityId);
                    AssertEqual(tenant.Id, completed[0].TenantId, "the event stays in the voyage owner's tenant");
                    AssertEqual(user.Id, completed[0].UserId, "the event stays in the voyage owner's scope");

                    List<Mission> missions = await database.Missions.EnumerateByVoyageAsync(voyage.Id, token).ConfigureAwait(false);
                    await VoyageSettlement.ApplyAsync(database, settled!, VoyageStatusEnum.Complete, missions, token).ConfigureAwait(false);
                    events = await database.Events.EnumerateByVoyageAsync(voyage.Id, 100, token).ConfigureAwait(false);
                    AssertEqual(1, events.Count(evt => evt.EventType == "voyage.completed"), "settling an already-complete voyage does not duplicate the event");
                },
                tags: new List<string> { TestTags.Positive }));

            cases.Add(new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: "failed_and_cancelled_voyages_do_not_record_completion",
                displayName: "Failed and cancelled voyages do not record voyage.completed",
                executeAsync: async (CancellationToken token) =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    DatabaseDriver database = testDb.Driver;

                    Voyage failed = await database.Voyages.CreateAsync(new Voyage("failed") { Status = VoyageStatusEnum.InProgress }).ConfigureAwait(false);
                    Voyage cancelled = await database.Voyages.CreateAsync(new Voyage("cancelled") { Status = VoyageStatusEnum.InProgress }).ConfigureAwait(false);

                    await VoyageSettlement.ApplyAsync(database, failed, VoyageStatusEnum.Failed, new List<Mission>(), token).ConfigureAwait(false);
                    await VoyageSettlement.ApplyAsync(database, cancelled, VoyageStatusEnum.Cancelled, new List<Mission>(), token).ConfigureAwait(false);

                    List<ArmadaEvent> failedEvents = await database.Events.EnumerateByVoyageAsync(failed.Id, 100, token).ConfigureAwait(false);
                    List<ArmadaEvent> cancelledEvents = await database.Events.EnumerateByVoyageAsync(cancelled.Id, 100, token).ConfigureAwait(false);
                    AssertEqual(0, failedEvents.Count(evt => evt.EventType == "voyage.completed"));
                    AssertEqual(0, cancelledEvents.Count(evt => evt.EventType == "voyage.completed"));
                },
                tags: new List<string> { TestTags.Negative }));

            cases.Add(CaseAsync("repaired_landing_completes_a_failed_voyage", "A Failed voyage whose failed landing is landed after all becomes Complete, and one that still has a failed mission stays Failed", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver database = testDb.Driver;
                Voyage voyage = await database.Voyages.CreateAsync(new Voyage("repaired") { Status = VoyageStatusEnum.Failed }).ConfigureAwait(false);
                Mission first = await database.Missions.CreateAsync(new Mission("first") { VoyageId = voyage.Id, Status = MissionStatusEnum.LandingFailed }).ConfigureAwait(false);
                Mission second = await database.Missions.CreateAsync(new Mission("second") { VoyageId = voyage.Id, Status = MissionStatusEnum.LandingFailed }).ConfigureAwait(false);
                LoggingModule logging = LocalLogging.Create();
                ArmadaSettings settings = new ArmadaSettings();
                StubGitService git = new StubGitService();
                MissionService service = new MissionService(logging, database, settings, new DockService(logging, database, settings, git), new CaptainService(logging, database, settings, git, new DockService(logging, database, settings, git)), git: git);

                AssertTrue(await service.Transitions.TryTransitionAsync(first, new[] { MissionStatusEnum.LandingFailed }, MissionStatusEnum.Complete, null).ConfigureAwait(false), "the first lands");
                AssertEqual(VoyageStatusEnum.Failed, (await database.Voyages.ReadAsync(voyage.Id).ConfigureAwait(false))!.Status, "the second is still failed");
                AssertTrue(await service.Transitions.TryTransitionAsync(second, new[] { MissionStatusEnum.LandingFailed }, MissionStatusEnum.Complete, null).ConfigureAwait(false), "the second lands");
                AssertEqual(VoyageStatusEnum.Complete, (await database.Voyages.ReadAsync(voyage.Id).ConfigureAwait(false))!.Status, "nothing is failed any more");
                List<ArmadaEvent> events = await database.Events.EnumerateByVoyageAsync(voyage.Id, 100).ConfigureAwait(false);
                AssertEqual(1, events.Count(evt => evt.EventType == "voyage.completed"), "completed once");
            }));

            cases.Add(CaseAsync("stages_settle_before_the_voyage_completes", "A voyage is saved Complete only after its WorkProduced stages are settled Complete, so a reader of the Complete voyage never finds them unsettled", TestTags.Negative, async () =>
            {
                // The voyage was saved Complete first and its stages settled after: E2E.ParallelSlices
                // disjoint_slices_run_concurrently read the Complete voyage's slice roots without their CompletedUtc.
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver database = testDb.Driver;
                Voyage voyage = await database.Voyages.CreateAsync(new Voyage("staged") { Status = VoyageStatusEnum.InProgress }).ConfigureAwait(false);
                Mission worker = await database.Missions.CreateAsync(new Mission("worker") { VoyageId = voyage.Id, Status = MissionStatusEnum.WorkProduced, StartedUtc = DateTime.UtcNow.AddSeconds(-5) }).ConfigureAwait(false);
                await database.Missions.CreateAsync(new Mission("judge") { VoyageId = voyage.Id, Status = MissionStatusEnum.Complete, DependsOnMissionId = worker.Id, CompletedUtc = DateTime.UtcNow }).ConfigureAwait(false);
                List<Mission> missions = await database.Missions.EnumerateByVoyageAsync(voyage.Id).ConfigureAwait(false);

                await VoyageSettlement.ApplyAsync(database, voyage, VoyageStatusEnum.Complete, missions).ConfigureAwait(false);

                Voyage saved = (await database.Voyages.ReadAsync(voyage.Id).ConfigureAwait(false))!;
                Mission settled = (await database.Missions.ReadAsync(worker.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Complete, settled.Status, "the stage is settled");
                AssertNotNull(settled.CompletedUtc, "with its completion time");
                AssertTrue(settled.CompletedUtc!.Value <= saved.CompletedUtc!.Value, "settled before the voyage completed: stage " + settled.CompletedUtc.Value.ToString("O") + ", voyage " + saved.CompletedUtc.Value.ToString("O"));
            }));

            foreach (MissionStatusEnum ended in new[] { MissionStatusEnum.Cancelled, MissionStatusEnum.Blocked, MissionStatusEnum.Failed })
            {
                MissionStatusEnum status = ended;
                cases.Add(CaseAsync("resting_stage_names_its_" + status.ToString().ToLowerInvariant() + "_follower", "A finished stage whose only follower is " + status + " records one mission.resting event that names it; the next pass and a new service record none, and nothing else changes", TestTags.Positive, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    DatabaseDriver database = testDb.Driver;
                    Mission build = await CreateRestingStageAsync(database).ConfigureAwait(false);
                    Mission follower = await CreateFollowerAsync(database, build, "Judge the work", status).ConfigureAwait(false);
                    AdmiralService admiral = CreateAdmiral(database);

                    await SweepAsync(admiral).ConfigureAwait(false);
                    List<ArmadaEvent> resting = await RestingEventsAsync(database, build).ConfigureAwait(false);
                    AssertEqual(1, resting.Count, "the first pass records the rest");
                    AssertTrue(resting[0].Message.Contains(follower.Id) && resting[0].Message.Contains(follower.Title) && resting[0].Message.Contains(status.ToString()), "it names the follower and its status: " + resting[0].Message);
                    AssertTrue(resting[0].Payload != null && resting[0].Payload!.Contains(follower.Id), "the payload names the follower");
                    AssertEqual("mission", resting[0].EntityType);
                    AssertEqual(build.Id, resting[0].EntityId);
                    AssertEqual(build.VoyageId, resting[0].VoyageId);
                    AssertEqual(build.VesselId, resting[0].VesselId);
                    AssertEqual(build.TenantId, resting[0].TenantId, "the event stays in the mission's tenant");
                    AssertEqual(build.UserId, resting[0].UserId, "and in its owner's scope");

                    await SweepAsync(admiral).ConfigureAwait(false);
                    AssertEqual(1, (await RestingEventsAsync(database, build).ConfigureAwait(false)).Count, "the next pass records nothing");
                    await SweepAsync(CreateAdmiral(database)).ConfigureAwait(false);
                    AssertEqual(1, (await RestingEventsAsync(database, build).ConfigureAwait(false)).Count, "a new service over the same database records nothing");

                    Mission after = (await database.Missions.ReadAsync(build.Id).ConfigureAwait(false))!;
                    AssertEqual(MissionStatusEnum.WorkProduced, after.Status, "the stage keeps its status");
                    AssertNull(after.FailureReason, "and gets no failure");
                    AssertEqual(0, after.AdmiralRestartRecoveries, "no landing was run again");
                    AssertEqual(1, (await database.Events.EnumerateByMissionAsync(build.Id).ConfigureAwait(false)).Count, "no other event is recorded");
                    AssertEqual(0, (await database.MergeEntries.EnumerateAsync(new EnumerationQuery { MissionId = build.Id }).ConfigureAwait(false)).Objects.Count, "nothing is enqueued");
                }));
            }

            cases.Add(CaseAsync("resting_stage_waits_while_a_follower_can_run", "A finished stage records no mission.resting event while one follower can still run or has finished, and one that names every follower once none can", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver database = testDb.Driver;
                Mission build = await CreateRestingStageAsync(database).ConfigureAwait(false);
                Mission cancelled = await CreateFollowerAsync(database, build, "Judge", MissionStatusEnum.Cancelled).ConfigureAwait(false);
                Mission other = await CreateFollowerAsync(database, build, "Test", MissionStatusEnum.Pending).ConfigureAwait(false);
                AdmiralService admiral = CreateAdmiral(database);

                foreach (MissionStatusEnum status in Enum.GetValues<MissionStatusEnum>())
                {
                    if (status == MissionStatusEnum.Cancelled || status == MissionStatusEnum.Blocked || status == MissionStatusEnum.Failed) continue;
                    // A stored Complete mission can only go back to Pending.
                    other.Status = MissionStatusEnum.Pending;
                    await database.Missions.UpdateAsync(other).ConfigureAwait(false);
                    other.Status = status;
                    await database.Missions.UpdateAsync(other).ConfigureAwait(false);
                    AssertEqual(status, (await database.Missions.ReadAsync(other.Id).ConfigureAwait(false))!.Status, "the follower's status is stored");
                    await SweepAsync(admiral).ConfigureAwait(false);
                    AssertEqual(0, (await RestingEventsAsync(database, build).ConfigureAwait(false)).Count, "a follower is " + status);
                }

                other.Status = MissionStatusEnum.Failed;
                await database.Missions.UpdateAsync(other).ConfigureAwait(false);
                await SweepAsync(admiral).ConfigureAwait(false);
                List<ArmadaEvent> resting = await RestingEventsAsync(database, build).ConfigureAwait(false);
                AssertEqual(1, resting.Count, "no follower can run");
                AssertTrue(resting[0].Message.Contains(cancelled.Id) && resting[0].Message.Contains(other.Id), "both are named: " + resting[0].Message);
            }));

            cases.Add(CaseAsync("resting_stage_speaks_again_after_a_new_run", "A follower that only changes from Blocked to Cancelled records no second mission.resting event; one that ran again and was cancelled does", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver database = testDb.Driver;
                Mission build = await CreateRestingStageAsync(database).ConfigureAwait(false);
                Mission follower = await CreateFollowerAsync(database, build, "Judge", MissionStatusEnum.Blocked).ConfigureAwait(false);
                AdmiralService admiral = CreateAdmiral(database);
                await SweepAsync(admiral).ConfigureAwait(false);

                follower.Status = MissionStatusEnum.Cancelled;
                await database.Missions.UpdateAsync(follower).ConfigureAwait(false);
                await SweepAsync(admiral).ConfigureAwait(false);
                AssertEqual(1, (await RestingEventsAsync(database, build).ConfigureAwait(false)).Count, "the same rest");

                follower.StartedUtc = DateTime.UtcNow;
                await database.Missions.UpdateAsync(follower).ConfigureAwait(false);
                await SweepAsync(admiral).ConfigureAwait(false);
                await SweepAsync(admiral).ConfigureAwait(false);
                AssertEqual(2, (await RestingEventsAsync(database, build).ConfigureAwait(false)).Count, "a new rest after the follower ran again, recorded once");
            }));

            foreach (LandingModeEnum landingMode in Enum.GetValues<LandingModeEnum>())
            {
                LandingModeEnum mode = landingMode;
                cases.Add(CaseAsync("resting_stage_never_lands_" + mode, "With landing mode " + mode + " and a passed check, a resting stage records its event and does not land; the same stage without a follower does (except in mode None)", TestTags.Negative, async () =>
                {
                    using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                    DatabaseDriver database = testDb.Driver;
                    Mission build = await CreateRestingStageAsync(database, mode).ConfigureAwait(false);
                    Mission follower = await CreateFollowerAsync(database, build, "Judge", MissionStatusEnum.Cancelled).ConfigureAwait(false);
                    await database.Events.CreateAsync(StageCheckEvents.Build(build, new Captain("check", AgentRuntimeEnum.Mux),
                        new StageCheckResult { Status = StageCheckStatusEnum.Passed, CheckedUtc = DateTime.UtcNow })).ConfigureAwait(false);
                    List<string> landed = new List<string>();
                    AdmiralService admiral = CreateAdmiral(database, new TestLandingHost
                    {
                        ResumeLanding = (id, token) =>
                        {
                            landed.Add(id);
                            return Task.FromResult(true);
                        }
                    });

                    await SweepAsync(admiral).ConfigureAwait(false);
                    await SweepAsync(admiral).ConfigureAwait(false);
                    AssertEqual(1, (await RestingEventsAsync(database, build).ConfigureAwait(false)).Count, "the rest is recorded once");
                    AssertEqual(0, landed.Count, "no landing runs");
                    AssertEqual(0, await MergeEntryCountAsync(database, build).ConfigureAwait(false), "nothing is enqueued");
                    AssertEqual(MissionStatusEnum.WorkProduced, (await database.Missions.ReadAsync(build.Id).ConfigureAwait(false))!.Status);
                    AssertEqual(MissionStatusEnum.Cancelled, (await database.Missions.ReadAsync(follower.Id).ConfigureAwait(false))!.Status, "the follower is not touched");

                    // The control: without the follower the same sweep lands this stage, so the counts above can see a landing.
                    follower.DependsOnMissionId = null;
                    await database.Missions.UpdateAsync(follower).ConfigureAwait(false);
                    await SweepAsync(admiral).ConfigureAwait(false);
                    int ran = landed.Count + await MergeEntryCountAsync(database, build).ConfigureAwait(false);
                    AssertEqual(mode == LandingModeEnum.None ? 0 : 1, ran, "a stage without a follower lands");
                    AssertEqual(1, (await RestingEventsAsync(database, build).ConfigureAwait(false)).Count, "and is no new rest");
                }));
            }

            cases.Add(CaseAsync("resting_stage_names_only_direct_followers", "In Build, Test, Judge with the Judge cancelled, only Test rests and names the Judge; once Test fails, Build names Test alone", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver database = testDb.Driver;
                Mission build = await CreateRestingStageAsync(database).ConfigureAwait(false);
                Mission test = await CreateFollowerAsync(database, build, "Test", MissionStatusEnum.WorkProduced).ConfigureAwait(false);
                Mission judge = await CreateFollowerAsync(database, test, "Judge", MissionStatusEnum.Cancelled).ConfigureAwait(false);
                AdmiralService admiral = CreateAdmiral(database);

                await SweepAsync(admiral).ConfigureAwait(false);
                AssertEqual(0, (await RestingEventsAsync(database, build).ConfigureAwait(false)).Count, "Build handed its work to a stage that finished");
                List<ArmadaEvent> resting = await RestingEventsAsync(database, test).ConfigureAwait(false);
                AssertEqual(1, resting.Count, "Test rests");
                AssertTrue(resting[0].Message.Contains(judge.Id) && !resting[0].Message.Contains(build.Id), "it names the Judge only: " + resting[0].Message);

                test.Status = MissionStatusEnum.Failed;
                await database.Missions.UpdateAsync(test).ConfigureAwait(false);
                await SweepAsync(admiral).ConfigureAwait(false);
                resting = await RestingEventsAsync(database, build).ConfigureAwait(false);
                AssertEqual(1, resting.Count, "now Build rests");
                AssertTrue(resting[0].Message.Contains(test.Id) && !resting[0].Message.Contains(judge.Id), "it names Test only: " + resting[0].Message);
                AssertEqual(1, (await RestingEventsAsync(database, test).ConfigureAwait(false)).Count, "a stage that no longer waits records nothing more");
            }));

            cases.Add(CaseAsync("resting_stage_keeps_the_sweep_guards", "No mission.resting event within five minutes of the stage's last change, before its review, or for a read-only stage; one once the review is done", TestTags.Negative, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver database = testDb.Driver;
                Mission build = await CreateRestingStageAsync(database).ConfigureAwait(false);
                await CreateFollowerAsync(database, build, "Judge", MissionStatusEnum.Cancelled).ConfigureAwait(false);
                AdmiralService admiral = CreateAdmiral(database);

                await admiral.Recovery.FlagMissingLandingHandoffsAsync(DateTime.UtcNow, CancellationToken.None).ConfigureAwait(false);
                AssertEqual(0, (await RestingEventsAsync(database, build).ConfigureAwait(false)).Count, "it finished just now");

                build.Mode = MissionModeEnum.Audit;
                await database.Missions.UpdateAsync(build).ConfigureAwait(false);
                await SweepAsync(admiral).ConfigureAwait(false);
                AssertEqual(0, (await RestingEventsAsync(database, build).ConfigureAwait(false)).Count, "a read-only stage");

                build.Mode = new Mission("defaults").Mode;
                build.RequiresReview = true;
                await database.Missions.UpdateAsync(build).ConfigureAwait(false);
                await SweepAsync(admiral).ConfigureAwait(false);
                AssertEqual(0, (await RestingEventsAsync(database, build).ConfigureAwait(false)).Count, "it waits for a reviewer, not for a stage");

                build.ReviewedUtc = DateTime.UtcNow;
                await database.Missions.UpdateAsync(build).ConfigureAwait(false);
                await SweepAsync(admiral).ConfigureAwait(false);
                AssertEqual(1, (await RestingEventsAsync(database, build).ConfigureAwait(false)).Count, "the review is done");
            }));

            cases.Add(CaseAsync("resting_stage_speaks_again_for_another_set", "A further cancelled follower, and a new run of the stage itself, each record one more mission.resting event, also from a new service", TestTags.Positive, async () =>
            {
                using TestDatabase testDb = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
                DatabaseDriver database = testDb.Driver;
                Mission build = await CreateRestingStageAsync(database).ConfigureAwait(false);
                Mission first = await CreateFollowerAsync(database, build, "Judge", MissionStatusEnum.Cancelled).ConfigureAwait(false);
                await SweepAsync(CreateAdmiral(database)).ConfigureAwait(false);

                Mission second = await CreateFollowerAsync(database, build, "Second judge", MissionStatusEnum.Blocked).ConfigureAwait(false);
                await SweepAsync(CreateAdmiral(database)).ConfigureAwait(false);
                await SweepAsync(CreateAdmiral(database)).ConfigureAwait(false);
                List<ArmadaEvent> resting = await RestingEventsAsync(database, build).ConfigureAwait(false);
                AssertEqual(2, resting.Count, "another set is recorded once");
                AssertEqual(1, resting.Count(e => e.Message.Contains(first.Id) && e.Message.Contains(second.Id)), "the new event names both");

                build.StartedUtc = DateTime.UtcNow;
                await database.Missions.UpdateAsync(build).ConfigureAwait(false);
                await SweepAsync(CreateAdmiral(database)).ConfigureAwait(false);
                await SweepAsync(CreateAdmiral(database)).ConfigureAwait(false);
                AssertEqual(3, (await RestingEventsAsync(database, build).ConfigureAwait(false)).Count, "a new run of the stage is recorded once");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Voyage Settlement", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<VoyageStatusEnum?> SettleAsync(params MissionStatusEnum[] statuses)
        {
            List<Mission> missions = new List<Mission>();
            foreach (MissionStatusEnum status in statuses)
            {
                Mission mission = new Mission(status.ToString());
                mission.Status = status;
                missions.Add(mission);
            }

            // Completion is finished and no merge-queue entry is still open, so the decision is the terminal status.
            return await VoyageSettlement.DecideAsync(
                missions,
                _ => false,
                () => Task.FromResult(new HashSet<string>())).ConfigureAwait(false);
        }

        private static async Task<Mission> CreateRestingStageAsync(DatabaseDriver database, LandingModeEnum landingMode = LandingModeEnum.MergeQueue)
        {
            TenantMetadata tenant = await database.Tenants.CreateAsync(new TenantMetadata { Name = "resting-owner" }).ConfigureAwait(false);
            UserMaster user = await database.Users.CreateAsync(new UserMaster { TenantId = tenant.Id, Email = "resting-owner@acceptance.invalid" }).ConfigureAwait(false);
            Vessel vessel = await database.Vessels.CreateAsync(new Vessel("resting", "https://example.invalid/resting.git") { TenantId = tenant.Id, UserId = user.Id }).ConfigureAwait(false);
            Voyage voyage = await database.Voyages.CreateAsync(new Voyage("resting") { TenantId = tenant.Id, UserId = user.Id, Status = VoyageStatusEnum.InProgress, LandingMode = landingMode }).ConfigureAwait(false);
            return await database.Missions.CreateAsync(new Mission("Build")
            {
                TenantId = tenant.Id,
                UserId = user.Id,
                VesselId = vessel.Id,
                VoyageId = voyage.Id,
                Status = MissionStatusEnum.WorkProduced,
                BranchName = "armada/resting",
                StartedUtc = DateTime.UtcNow.AddMinutes(-30)
            }).ConfigureAwait(false);
        }

        private static async Task<Mission> CreateFollowerAsync(DatabaseDriver database, Mission stage, string title, MissionStatusEnum status)
        {
            return await database.Missions.CreateAsync(new Mission(title)
            {
                TenantId = stage.TenantId,
                UserId = stage.UserId,
                VesselId = stage.VesselId,
                VoyageId = stage.VoyageId,
                DependsOnMissionId = stage.Id,
                Status = status
            }).ConfigureAwait(false);
        }

        private static AdmiralService CreateAdmiral(DatabaseDriver database, TestLandingHost? landing = null)
        {
            LoggingModule logging = LocalLogging.Create();
            ArmadaSettings settings = new ArmadaSettings();
            StubGitService git = new StubGitService();
            DockService docks = new DockService(logging, database, settings, git);
            CaptainService captains = new CaptainService(logging, database, settings, git, docks);
            return new AdmiralService(logging, database, settings, captains, new MissionService(logging, database, settings, docks, captains), new VoyageService(logging, database), docks,
                hosts: new AdmiralHosts { Landing = landing });
        }

        private static async Task<int> MergeEntryCountAsync(DatabaseDriver database, Mission stage)
        {
            return (await database.MergeEntries.EnumerateAsync(new EnumerationQuery { MissionId = stage.Id }).ConfigureAwait(false)).Objects.Count;
        }

        private static Task SweepAsync(AdmiralService admiral)
        {
            return admiral.Recovery.FlagMissingLandingHandoffsAsync(DateTime.UtcNow.AddMinutes(10), CancellationToken.None);
        }

        private static async Task<List<ArmadaEvent>> RestingEventsAsync(DatabaseDriver database, Mission stage)
        {
            return (await database.Events.EnumerateByMissionAsync(stage.Id).ConfigureAwait(false)).Where(e => e.EventType == "mission.resting").ToList();
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        #endregion
    }
}
