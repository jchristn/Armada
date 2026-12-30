namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.BlackBox;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Server;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Landing a mission without a diff, with real git: it completes only when git proves that the target already holds the
    /// same content, and in every other case the work is kept and nothing is published.
    /// </summary>
    public sealed class EmptyDiffLandingSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.EmptyDiffLanding";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            foreach (LandingModeEnum landingMode in new[] { LandingModeEnum.MergeAndPush, LandingModeEnum.LocalMerge })
            {
                LandingModeEnum mode = landingMode;
                string id = mode.ToString().ToLowerInvariant();
                cases.Add(Case(id + "_unchanged_target_completes", mode + ": a mission without commits completes and publishes nothing", TestTags.Positive, ct => CompletesAsync(mode, false, ct)));
                cases.Add(Case(id + "_moved_target_completes", mode + ": the branch head is an empty integration merge, and the mission completes with the target tip recorded", TestTags.Positive, ct => CompletesAsync(mode, true, ct)));
                cases.Add(Case(id + "_retry_completes", mode + ": retry_landing completes it from LandingFailed and from WorkProduced", TestTags.Positive, ct => RetryAsync(mode, ct)));
                cases.Add(Case(id + "_different_trees_kept", mode + ": work that is not on the target is kept, and the reason names what differs", TestTags.Negative, ct => DifferentAsync(mode, ct)));
                cases.Add(Case(id + "_dirty_dock_kept", mode + ": a dock with uncommitted changes does not complete", TestTags.Negative, ct => DirtyAsync(mode, ct)));
                cases.Add(Case(id + "_git_failure_kept", mode + ": a git command that fails proves nothing", TestTags.Negative, ct => GitFailureAsync(mode, ct)));
                cases.Add(Case(id + "_head_mismatch_kept", mode + ": a dock that is not at the recorded commit does not complete, also when it is tried again", TestTags.Negative, ct => MismatchAsync(mode, ct)));
                cases.Add(Case(id + "_missing_branch_kept", mode + ": a missing source branch does not complete", TestTags.Negative, ct => MissingBranchAsync(mode, ct)));
                cases.Add(Case(id + "_agent_owns_it_kept", mode + ": a mission with a live agent process does not complete", TestTags.Negative, ct => AgentOwnsAsync(mode, ct)));
                cases.Add(Case(id + "_resume_wins", mode + ": a run that resumes while git is asked keeps its state", TestTags.Negative, ct => ResumeWinsAsync(mode, ct)));
                cases.Add(Case(id + "_held_not_completed", mode + ": held, frozen and review-gated work is not completed", TestTags.Negative, ct => HeldAsync(mode, ct)));
                cases.Add(Case(id + "_hold_during_verification_kept", mode + ": a landing hold applied during verification prevents completion", TestTags.Negative, ct => HeldMeanwhileAsync(mode, false, false, ct)));
                cases.Add(Case(id + "_hold_during_comparison_kept", mode + ": a landing hold applied while git compares the trees prevents completion", TestTags.Negative, ct => HeldMeanwhileAsync(mode, false, true, ct)));
                cases.Add(Case(id + "_freeze_during_verification_kept", mode + ": a freeze applied during verification prevents completion", TestTags.Negative, ct => HeldMeanwhileAsync(mode, true, false, ct)));
                cases.Add(Case(id + "_freeze_during_comparison_kept", mode + ": a freeze applied while git compares the trees prevents completion", TestTags.Negative, ct => HeldMeanwhileAsync(mode, true, true, ct)));
                cases.Add(Case(id + "_normal_landing_unchanged", mode + ": work with a diff lands as before", TestTags.Positive, ct => NormalAsync(mode, ct)));
                cases.Add(Case(id + "_target_moves_during_verification_kept", mode + ": a target that moves while the landing is verified is read again", TestTags.Negative, ct => TargetMovesDuringVerificationAsync(mode, ct)));
                cases.Add(Case(id + "_branch_beyond_dock_kept", mode + ": a branch that holds more than the dock is not completed, and not deleted", TestTags.Negative, ct => BranchBeyondDockAsync(mode, ct)));
                cases.Add(Case(id + "_timeout_kept", mode + ": a git command that timed out proves nothing, also when it printed a tree", TestTags.Negative, ct => TimeoutAsync(mode, ct)));
                cases.Add(Case(id + "_reclaimed_dock_retry_completes", mode + ": retry_landing recreates a reclaimed dock and completes the mission", TestTags.Positive, ct => ReclaimedDockAsync(mode, ct)));
                cases.Add(Case(id + "_stale_completion_kept", mode + ": a completion that does not know the stored diff does not complete unlanded work", TestTags.Negative, ct => StaleCompletionAsync(mode, ct)));
                cases.Add(Case(id + "_blank_diff_completes", mode + ": an empty and a blank diff count as no diff", TestTags.Positive, ct => BlankDiffAsync(mode, ct)));
                cases.Add(Case(id + "_harbor_dock_completes", mode + ": the Harbor that owns the dock is asked, not the Admiral", TestTags.Positive, ct => HarborAsync(mode, false, ct)));
                cases.Add(Case(id + "_harbor_dock_different_trees_kept", mode + ": the Harbor that owns the dock names the files that differ", TestTags.Negative, ct => HarborAsync(mode, true, ct)));
            }

            cases.Add(Case("unreachable_remote_kept", "A remote that cannot be fetched proves nothing", TestTags.Negative, UnreachableAsync));
            cases.Add(Case("stale_checkout_kept", "LocalMerge compares with the branch of the checkout, not with origin", TestTags.Negative, StaleCheckoutAsync));
            cases.Add(Case("remote_lost_during_verification_kept", "MergeAndPush: a second fetch that fails proves nothing, and the reason holds no password", TestTags.Negative, RemoteLostAsync));
            cases.Add(Case("hidden_submodule_change_kept", "A submodule change that git hides from diffs is not on the target", TestTags.Negative, HiddenSubmoduleAsync));
            cases.Add(Case("retry_without_dock_kept", "LocalMerge: a retry without a dock compares nothing with itself", TestTags.Negative, WithoutDockAsync));
            cases.Add(Case("refused_retries_add_no_commits", "Every refused attempt leaves a black box entry and no new commit", TestTags.Negative, RefusedRetriesAsync));
            cases.Add(Case("branch_cleanup_applies", "The mission branch is cleaned up as after any landing, and origin main stays", TestTags.Positive, CleanupAsync));
            cases.Add(Case("other_modes_unchanged", "None, PullRequest and MergeQueue do not complete a mission without a diff", TestTags.Negative, OtherModesAsync));
            cases.Add(Case("dependent_in_another_voyage_is_released", "retry_landing completes the voyage, and the mission of another voyage that waited is assigned", TestTags.Positive, DependentAsync));
            cases.Add(Case("completion_releases_captain_and_dock", "A run that ends without a change completes and frees its captain and dock", TestTags.Positive, CompletionAsync));
            return new TestSuiteDescriptor(SuiteId, "Landings without a diff", cases);
        }

        private static async Task CompletesAsync(LandingModeEnum mode, bool moved, CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
            string start = await EmptyAsync(s, token).ConfigureAwait(false);
            if (moved) await MoveTargetAsync(s, mode, token).ConfigureAwait(false);
            string before = await PublishedAsync(s, token).ConfigureAwait(false);
            string target = await TargetTipAsync(s, mode, token).ConfigureAwait(false);
            AssertEqual(moved, start != target, "whether the target moved");

            Mission landed = await LandAsync(s, token).ConfigureAwait(false);

            await AssertCompletedAsync(s, landed, target, token).ConfigureAwait(false);
            AssertEqual(before, await PublishedAsync(s, token).ConfigureAwait(false), "nothing was pushed or merged");
            string head = (await SharedCloneGitFixture.RunGitAsync(s.Docks[0].WorktreePath!, token, "rev-parse", "HEAD").ConfigureAwait(false)).Trim();
            AssertEqual(moved, head != target, "a moved target leaves an integration merge on the branch, which the target does not contain");
        }

        private static async Task RetryAsync(LandingModeEnum mode, CancellationToken token)
        {
            await Task.WhenAll(new[] { MissionStatusEnum.LandingFailed, MissionStatusEnum.WorkProduced }.Select(async status =>
            {
                using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
                await EmptyAsync(s, token).ConfigureAwait(false);
                await MoveTargetAsync(s, mode, token).ConfigureAwait(false);
                await StrandAsync(s, status, token).ConfigureAwait(false);
                string before = await PublishedAsync(s, token).ConfigureAwait(false);

                AssertTrue(await Retry(s).RetryLandingAsync(s.Missions[0].Id, null, token).ConfigureAwait(false), "the retry reports a landing from " + status);

                await AssertCompletedAsync(s, await ReadAsync(s, token).ConfigureAwait(false), await TargetTipAsync(s, mode, token).ConfigureAwait(false), token).ConfigureAwait(false);
                AssertEqual(before, await PublishedAsync(s, token).ConfigureAwait(false), "nothing was pushed or merged");
            })).ConfigureAwait(false);
        }

        private static async Task DifferentAsync(LandingModeEnum mode, CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
            string head = await RecordHeadAsync(s, token).ConfigureAwait(false);
            string before = await PublishedAsync(s, token).ConfigureAwait(false);
            CountingCapture capture = new CountingCapture();
            s.Landing.BlackBox = capture;

            Mission kept = await LandAsync(s, token).ConfigureAwait(false);

            await AssertKeptAsync(s, kept, before, token).ConfigureAwait(false);
            AssertContains("differs from", kept.FailureReason!);
            AssertContains("vessel-0.txt", kept.FailureReason!, "the file that differs");
            AssertEqual(head, kept.CommitHash, "the work commit stays recorded");
            AssertEqual(MissionFailureKindEnum.Infra, kept.FailureKind);
            AssertEqual(1, capture.Failures, "a black box entry");
            AssertFalse(await Retry(s).RetryLandingAsync(kept.Id, null, token).ConfigureAwait(false), "a retry does not land it either");
            await AssertKeptAsync(s, await ReadAsync(s, token).ConfigureAwait(false), before, token).ConfigureAwait(false);
        }

        private static async Task DirtyAsync(LandingModeEnum mode, CancellationToken token)
        {
            await Task.WhenAll(new[] { "README.md", "scratch.txt" }.Select(async file =>
            {
                using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
                await EmptyAsync(s, token).ConfigureAwait(false);
                string before = await PublishedAsync(s, token).ConfigureAwait(false);
                string path = Path.Combine(s.Docks[0].WorktreePath!, file);
                await File.WriteAllTextAsync(path, "not committed\n", token).ConfigureAwait(false);

                Mission kept = await LandAsync(s, token).ConfigureAwait(false);

                await AssertKeptAsync(s, kept, before, token).ConfigureAwait(false);
                AssertContains("uncommitted changes", kept.FailureReason!);
                AssertEqual("not committed\n", await File.ReadAllTextAsync(path, token).ConfigureAwait(false), "the change is still there");
            })).ConfigureAwait(false);
        }

        private static async Task GitFailureAsync(LandingModeEnum mode, CancellationToken token)
        {
            await Task.WhenAll(new[] { "exit", "throw", "empty" }.Select(async failure =>
            {
                using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
                await EmptyAsync(s, token).ConfigureAwait(false);
                string before = await PublishedAsync(s, token).ConfigureAwait(false);
                int asked = 0;
                s.Landing.LocalVerificationCommands = new HookedHostCommands((request, ct) =>
                {
                    AssertEqual("git", request.Executable, "only git is asked");
                    asked++;
                    if (failure == "throw") throw new IOException("git could not start");
                    return Task.FromResult(new HostCommandResult { ExitCode = failure == "exit" ? 128 : 0 });
                });

                Mission kept = await LandAsync(s, token).ConfigureAwait(false);

                AssertTrue(asked > 0, "the comparison ran: " + failure);
                await AssertKeptAsync(s, kept, before, token).ConfigureAwait(false);
                AssertContains("Landing was not attempted", kept.FailureReason!, failure);
            })).ConfigureAwait(false);
        }

        private static async Task MismatchAsync(LandingModeEnum mode, CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
            string work = s.Missions[0].CommitHash!;
            await EmptyAsync(s, token).ConfigureAwait(false);
            Mission mission = await ReadAsync(s, token).ConfigureAwait(false);
            mission.CommitHash = work;
            await s.Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
            string before = await PublishedAsync(s, token).ConfigureAwait(false);

            Mission kept = await LandAsync(s, token).ConfigureAwait(false);
            for (int attempt = 0; attempt < 2; attempt++)
            {
                await AssertKeptAsync(s, kept, before, token).ConfigureAwait(false);
                AssertContains(work, kept.FailureReason!, "the recorded commit is named");
                AssertEqual(work, kept.CommitHash, "and stays recorded");
                AssertFalse(await Retry(s).RetryLandingAsync(kept.Id, null, token).ConfigureAwait(false), "a retry does not complete it");
                kept = await ReadAsync(s, token).ConfigureAwait(false);
            }
        }

        private static async Task MissingBranchAsync(LandingModeEnum mode, CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
            await EmptyAsync(s, token).ConfigureAwait(false);
            await SharedCloneGitFixture.RunGitAsync(s.Docks[0].WorktreePath!, token, "checkout", "-q", "--detach").ConfigureAwait(false);
            await SharedCloneGitFixture.RunGitAsync(s.Git.ClonePath, token, "branch", "-D", s.Docks[0].BranchName!).ConfigureAwait(false);
            string before = await PublishedAsync(s, token).ConfigureAwait(false);

            Mission kept = await LandAsync(s, token).ConfigureAwait(false);

            await AssertKeptAsync(s, kept, before, token).ConfigureAwait(false);
            AssertContains("the source branch could not be confirmed", kept.FailureReason!);
        }

        private static async Task AgentOwnsAsync(LandingModeEnum mode, CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
            await EmptyAsync(s, token).ConfigureAwait(false);
            Mission mission = await ReadAsync(s, token).ConfigureAwait(false);
            mission.ProcessId = 4242;
            await s.Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
            string before = await PublishedAsync(s, token).ConfigureAwait(false);

            Mission kept = await LandAsync(s, token).ConfigureAwait(false);

            await AssertKeptAsync(s, kept, before, token).ConfigureAwait(false);
            AssertContains("agent process", kept.FailureReason!);
        }

        private static async Task ResumeWinsAsync(LandingModeEnum mode, CancellationToken token)
        {
            // Both answers: a resume during a comparison that succeeds, and during one that fails.
            await Task.WhenAll(new[] { true, false }.Select(async answers =>
            {
                using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
                await EmptyAsync(s, token).ConfigureAwait(false);
                bool resumed = false;
                LocalHostCommandExecutor real = new LocalHostCommandExecutor();
                s.Landing.LocalVerificationCommands = new HookedHostCommands(async (request, ct) =>
                {
                    if (!resumed)
                    {
                        resumed = true;
                        Mission running = await ReadAsync(s, ct).ConfigureAwait(false);
                        running.Status = MissionStatusEnum.InProgress;
                        running.StartedUtc = DateTime.UtcNow;
                        running.ProcessId = 4243;
                        running.LastUpdateUtc = DateTime.UtcNow.AddSeconds(1);
                        await s.Database.Missions.UpdateAsync(running, ct).ConfigureAwait(false);
                    }
                    return answers ? await real.RunAsync(request, ct).ConfigureAwait(false) : new HostCommandResult { ExitCode = 128 };
                });

                Mission stored = await LandAsync(s, token).ConfigureAwait(false);

                AssertTrue(resumed, "the resume happened during the comparison");
                AssertEqual(MissionStatusEnum.InProgress, stored.Status, "the run goes on");
                AssertEqual(4243, stored.ProcessId);
                AssertNull(stored.FailureReason, "and gets no reason of an older landing");
                AssertEqual(0, (await CompletedEventsAsync(s, token).ConfigureAwait(false)).Count, "no completion event");
            })).ConfigureAwait(false);
        }

        private static async Task HeldAsync(LandingModeEnum mode, CancellationToken token)
        {
            await Task.WhenAll(new[] { "landing", "freeze", "review" }.Select(async hold =>
            {
                using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
                await EmptyAsync(s, token).ConfigureAwait(false);
                Mission mission = await ReadAsync(s, token).ConfigureAwait(false);
                if (hold == "landing")
                {
                    await s.Database.DispatchTerms.ApplyToMissionAsync(mission.Id, new DispatchTerms { LandingHeld = true }, token).ConfigureAwait(false);
                    AssertTrue(EffectiveLanding.IsHeld(await ReadAsync(s, token).ConfigureAwait(false)), "held");
                }
                else if (hold == "freeze")
                {
                    await s.Database.Freezes.CreateAsync(new Freeze { Scope = FreezeScopeEnum.Server, Reason = "stop" }, token).ConfigureAwait(false);
                }
                else
                {
                    mission.Status = MissionStatusEnum.Review;
                    mission.RequiresReview = true;
                    await s.Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
                }

                MissionStatusEnum expected = hold == "review" ? MissionStatusEnum.Review : MissionStatusEnum.WorkProduced;
                AssertEqual(expected, (await LandAsync(s, token).ConfigureAwait(false)).Status, hold + ": the landing waits");
                AssertFalse(await Retry(s).RetryLandingAsync(mission.Id, null, token).ConfigureAwait(false), hold + ": a retry does not complete it");
                AssertEqual(expected, (await ReadAsync(s, token).ConfigureAwait(false)).Status, hold);
                AssertEqual(0, (await CompletedEventsAsync(s, token).ConfigureAwait(false)).Count, hold + ": no completion event");
            })).ConfigureAwait(false);
        }

        private static async Task HeldMeanwhileAsync(LandingModeEnum mode, bool freeze, bool comparing, CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
            await EmptyAsync(s, token).ConfigureAwait(false);
            string before = await PublishedAsync(s, token).ConfigureAwait(false);
            Freeze? stop = null;
            async Task HoldAsync(CancellationToken ct)
            {
                if (freeze)
                    stop = await s.Database.Freezes.CreateAsync(new Freeze { Scope = FreezeScopeEnum.Server, Reason = "stop during the landing" }, ct).ConfigureAwait(false);
                else
                    await s.Database.DispatchTerms.ApplyToMissionAsync(s.Missions[0].Id, new DispatchTerms { LandingHeld = true }, ct).ConfigureAwait(false);
            }

            int compared = 0;
            Func<int> checks = () => compared;
            if (comparing)
            {
                LocalHostCommandExecutor real = new LocalHostCommandExecutor();
                s.Landing.LocalVerificationCommands = new HookedHostCommands(async (request, ct) =>
                {
                    if (Interlocked.Increment(ref compared) == 1) await HoldAsync(ct).ConfigureAwait(false);
                    return await real.RunAsync(request, ct).ConfigureAwait(false);
                });
            }
            else checks = await VerifyWithAsync(s, HoldAsync, token).ConfigureAwait(false);

            Mission kept = await LandAsync(s, token).ConfigureAwait(false);

            AssertEqual(comparing ? 2 : 1, checks(), "the hold arrived during the landing");
            if (freeze)
                AssertNotNull(await new LandingHolds(s.Database, LocalLogging.Create()).FindAsync(kept, token).ConfigureAwait(false), "the stored freeze applies");
            else
                AssertTrue(EffectiveLanding.IsHeld(kept), "the reloaded mission is held");
            AssertEqual(before, await PublishedAsync(s, token).ConfigureAwait(false), "nothing was published");
            AssertEqual(MissionStatusEnum.WorkProduced, kept.Status, "a held landing must wait");
            AssertEqual(0, (await CompletedEventsAsync(s, token).ConfigureAwait(false)).Count, "no completed event while held");
            AssertNull(kept.CompletedUtc, "not completed");
            AssertTrue(Directory.Exists(s.Docks[0].WorktreePath!), "the dock is kept");
            AssertFalse(await Retry(s).RetryLandingAsync(kept.Id, null, token).ConfigureAwait(false), "a retry does not complete it while it is held");

            if (freeze)
            {
                AssertTrue((await new LandingHolds(s.Database, LocalLogging.Create()).EnumerateAsync(token).ConfigureAwait(false)).Contains(kept.Id), "the landing is stored to run after the release");
                AssertTrue(await s.Database.Freezes.ReleaseAsync(stop!.Id, null, null, "go on", DateTime.UtcNow, token).ConfigureAwait(false), "the freeze is released");
            }
            else
            {
                AssertNotNull(kept.LandingProposedUtc, "the approvers were asked");
                AssertTrue(await s.Database.DispatchTerms.ReleaseLandingAsync(kept.Id, null, DateTime.UtcNow, token).ConfigureAwait(false), "the hold is released");
            }

            AssertTrue(await Retry(s).RetryLandingAsync(kept.Id, null, token).ConfigureAwait(false), "it completes after the release");
            await AssertCompletedAsync(s, await ReadAsync(s, token).ConfigureAwait(false), await TargetTipAsync(s, mode, token).ConfigureAwait(false), token).ConfigureAwait(false);
        }

        private static async Task NormalAsync(LandingModeEnum mode, CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
            string before = await PublishedAsync(s, token).ConfigureAwait(false);
            string head = (await SharedCloneGitFixture.RunGitAsync(s.Docks[0].WorktreePath!, token, "rev-parse", "HEAD").ConfigureAwait(false)).Trim();

            Mission landed = await LandAsync(s, token).ConfigureAwait(false);

            AssertEqual(MissionStatusEnum.Complete, landed.Status, landed.FailureReason);
            AssertEqual(head, landed.CommitHash, "the work commit is recorded");
            AssertEqual(head, await TargetTipAsync(s, mode, token).ConfigureAwait(false), "and is the target");
            AssertTrue(before != await PublishedAsync(s, token).ConfigureAwait(false), "the comparison of the other cases sees a landing");
            AssertEqual("Mission completed: " + landed.Title, (await CompletedEventsAsync(s, token).ConfigureAwait(false)).Single().Message);
        }

        private static async Task HarborAsync(LandingModeEnum mode, bool different, CancellationToken token)
        {
            using HarborDockGitFixture git = await HarborDockGitFixture.CreateAsync().ConfigureAwait(false);
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            LoggingModule logging = LocalLogging.Create();
            ArmadaSettings settings = new ArmadaSettings
            {
                LogDirectory = Path.Combine(git.AdmiralData, "logs"),
                DocksDirectory = Path.Combine(git.AdmiralData, "docks"),
                ReposDirectory = Path.Combine(git.AdmiralData, "repos")
            };
            HarborConnectionManager manager = new HarborConnectionManager(new HarborService(db.Driver, logging), logging, null);
            GitService local = new GitService(logging);
            DockHostResolver hosts = new DockHostResolver(local, logging, manager);
            DockService docks = new DockService(logging, db.Driver, settings, local) { Hosts = hosts };
            HarborDockSettings harborSettings = git.Settings.Clone();
            harborSettings.Repositories.Add(new HarborRepositoryMapping("app", git.Checkout));
            string harborId = "hbr_empty_" + mode.ToString().ToLowerInvariant();
            using InProcessHarbor harbor = await InProcessHarbor.ConnectAsync(manager, harborId, null, Constants.DefaultUserId, new AgentRuntimeFactory(logging),
                new List<string> { "ClaudeCode", "git" }, logging, new FakeGhHostCommandExecutor(), new CommittingHarborJobRunner(), new HarborDockManager(() => harborSettings, logging)).ConfigureAwait(false);

            Vessel vessel = await db.Driver.Vessels.CreateAsync(new Vessel("app", git.Origin) { DefaultBranch = "main", LandingMode = mode }, token).ConfigureAwait(false);
            Captain captain = await db.Driver.Captains.CreateAsync(new Captain("empty-harbor", AgentRuntimeEnum.ClaudeCode) { State = CaptainStateEnum.Idle }, token).ConfigureAwait(false);
            Mission mission = await db.Driver.Missions.CreateAsync(new Mission("Operate", "Change nothing") { VesselId = vessel.Id, UserId = Constants.DefaultUserId, BranchName = "armada/empty" }, token).ConfigureAwait(false);
            Dock dock = await docks.ProvisionOnHarborAsync(vessel, captain, mission.BranchName!, mission.Id, harborId).ConfigureAwait(false);
            string target = await HarborDockGitFixture.GitAsync(git.Origin, "rev-parse", "refs/heads/main").ConfigureAwait(false);
            mission.DockId = dock.Id;
            mission.Status = MissionStatusEnum.WorkProduced;
            mission.CommitHash = target;
            if (different)
            {
                await File.WriteAllTextAsync(Path.Combine(dock.WorktreePath!, "harbor-only.txt"), "not landed\n", token).ConfigureAwait(false);
                await HarborDockGitFixture.GitAsync(dock.WorktreePath!, "add", "harbor-only.txt").ConfigureAwait(false);
                await HarborDockGitFixture.GitAsync(dock.WorktreePath!, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "-c", "commit.gpgsign=false", "commit", "-q", "-m", "not landed").ConfigureAwait(false);
                mission.CommitHash = await HarborDockGitFixture.GitAsync(dock.WorktreePath!, "rev-parse", "HEAD").ConfigureAwait(false);
            }

            mission = await db.Driver.Missions.UpdateAsync(mission, token).ConfigureAwait(false);

            int onAdmiral = 0;
            MissionLandingHandler landing = new MissionLandingHandler(logging, db.Driver, settings, local, new RecordingMergeQueueService(), new MessageTemplateService(logging), null, docks, null)
            {
                DockHosts = hosts,
                LocalVerificationCommands = new HookedHostCommands((_, _) =>
                {
                    onAdmiral++;
                    return Task.FromResult(new HostCommandResult { ExitCode = 128 });
                })
            };
            await landing.HandleMissionCompleteAsync(mission, dock).ConfigureAwait(false);

            Mission landed = (await db.Driver.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false))!;
            AssertEqual(different ? MissionStatusEnum.WorkProduced : MissionStatusEnum.Complete, landed.Status, landed.FailureReason);
            if (different) AssertContains(" in harbor-only.txt.", landed.FailureReason!, "the file that differs");
            else AssertEqual(target, landed.CommitHash);
            AssertEqual(0, onAdmiral, "no command ran on the Admiral");
            AssertEqual(target, await HarborDockGitFixture.GitAsync(git.Origin, "rev-parse", "refs/heads/main").ConfigureAwait(false), "nothing was pushed");
        }

        private static async Task UnreachableAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            await EmptyAsync(s, token).ConfigureAwait(false);
            string away = s.Git.OriginPath + ".away";
            Directory.Move(s.Git.OriginPath, away);

            Mission kept = await LandAsync(s, token).ConfigureAwait(false);

            Directory.Move(away, s.Git.OriginPath);
            AssertTrue(kept.Status != MissionStatusEnum.Complete, "not completed");
            AssertNotNull(kept.FailureReason, "with a reason");
            AssertTrue(await Retry(s).RetryLandingAsync(kept.Id, null, token).ConfigureAwait(false), "it completes when the remote answers again");
        }

        private static async Task StaleCheckoutAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.LocalMerge, token: token).ConfigureAwait(false);
            await EmptyAsync(s, token).ConfigureAwait(false);
            await s.Git.PushToOriginAsync("main", "other.txt", "other\n", token).ConfigureAwait(false);
            string before = await PublishedAsync(s, token).ConfigureAwait(false);

            Mission kept = await LandAsync(s, token).ConfigureAwait(false);

            await AssertKeptAsync(s, kept, before, token).ConfigureAwait(false);
            AssertContains("other.txt", kept.FailureReason!, "what the checkout does not have yet");
            await SharedCloneGitFixture.RunGitAsync(s.WorkingDirectory!, token, "pull", "-q", "--ff-only").ConfigureAwait(false);
            AssertTrue(await Retry(s).RetryLandingAsync(kept.Id, null, token).ConfigureAwait(false), "it completes once the checkout is up to date");
        }

        private static async Task DependentAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            await EmptyAsync(s, token).ConfigureAwait(false);
            Voyage first = await s.Database.Voyages.CreateAsync(new Voyage("first") { Status = VoyageStatusEnum.InProgress }, token).ConfigureAwait(false);
            Voyage second = await s.Database.Voyages.CreateAsync(new Voyage("second") { Status = VoyageStatusEnum.InProgress }, token).ConfigureAwait(false);
            Mission stranded = await ReadAsync(s, token).ConfigureAwait(false);
            stranded.VoyageId = first.Id;
            await s.Database.Missions.UpdateAsync(stranded, token).ConfigureAwait(false);
            await StrandAsync(s, MissionStatusEnum.LandingFailed, token).ConfigureAwait(false);
            Mission waiting = await s.Database.Missions.CreateAsync(new Mission("waits", "Waits for the other voyage") { VesselId = stranded.VesselId, VoyageId = second.Id, DependsOnMissionId = stranded.Id }, token).ConfigureAwait(false);
            await CaptainAssignmentFixture.CreateAsync(s.Database, new Captain("empty-diff") { State = CaptainStateEnum.Idle }, token).ConfigureAwait(false);
            MissionService missions = Missions(s);
            AssertFalse(await missions.TryAssignAsync(waiting, s.VesselList[0], token).ConfigureAwait(false), "it waits while the landing is stranded");

            AssertTrue(await Retry(s).RetryLandingAsync(stranded.Id, null, token).ConfigureAwait(false), "the retry completes it");

            await new VoyageService(LocalLogging.Create(), s.Database).CheckCompletionsAsync(token).ConfigureAwait(false);
            AssertEqual(VoyageStatusEnum.Complete, (await s.Database.Voyages.ReadAsync(first.Id, token).ConfigureAwait(false))!.Status, "its voyage completes");
            waiting = (await s.Database.Missions.ReadAsync(waiting.Id, token).ConfigureAwait(false))!;
            AssertTrue(await missions.TryAssignAsync(waiting, s.VesselList[0], token).ConfigureAwait(false), "the mission of the other voyage is assigned");
        }

        private static async Task CompletionAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            string target = await EmptyAsync(s, token).ConfigureAwait(false);
            Mission mission = await ReadAsync(s, token).ConfigureAwait(false);
            mission.Status = MissionStatusEnum.InProgress;
            mission.ProcessId = 4244;
            mission.CommitHash = null;
            mission.AgentOutput = "The change is on main already.\n[ARMADA:RESULT] COMPLETE\nNothing to commit.";
            await s.Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
            Captain captain = await CaptainAssignmentFixture.CreateAsync(s.Database, new Captain("empty-run") { State = CaptainStateEnum.Working, Assignment = mission }, token).ConfigureAwait(false);
            MissionService missions = Missions(s);
            missions.OnCaptureDiff = s.Landing.HandleCaptureDiffAsync;
            missions.OnMissionComplete = s.Landing.HandleMissionCompleteAsync;

            await missions.HandleCompletionAsync((await s.Database.Captains.ReadAsync(captain.Id, token).ConfigureAwait(false))!, mission.Id, token).ConfigureAwait(false);

            await AssertCompletedAsync(s, await ReadAsync(s, token).ConfigureAwait(false), target, token).ConfigureAwait(false);
            Captain released = (await s.Database.Captains.ReadAsync(captain.Id, token).ConfigureAwait(false))!;
            AssertEqual(CaptainStateEnum.Idle, released.State, "the captain is free");
            AssertFalse(released.ActiveMissionIds.Contains(mission.Id), "and holds the mission no longer");
            AssertFalse((await s.Database.Docks.ReadAsync(s.Docks[0].Id, token).ConfigureAwait(false))?.Active ?? false, "the dock is released");
        }

        private static async Task TargetMovesDuringVerificationAsync(LandingModeEnum mode, CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
            await EmptyAsync(s, token).ConfigureAwait(false);
            string moved = "";
            Func<int> checks = await VerifyWithAsync(s, async ct =>
            {
                await s.Git.PushToOriginAsync("main", "late.txt", "late\n", ct).ConfigureAwait(false);
                if (mode == LandingModeEnum.LocalMerge) await SharedCloneGitFixture.RunGitAsync(s.WorkingDirectory!, ct, "pull", "-q", "--ff-only").ConfigureAwait(false);
                moved = await PublishedAsync(s, ct).ConfigureAwait(false);
            }, token).ConfigureAwait(false);

            Mission kept = await LandAsync(s, token).ConfigureAwait(false);

            AssertEqual(1, checks(), "the target moved during the check");
            await AssertKeptAsync(s, kept, moved, token).ConfigureAwait(false);
            AssertContains("differs from", kept.FailureReason!);
            AssertContains(await TargetTipAsync(s, mode, token).ConfigureAwait(false), kept.FailureReason!, "the reason names the target that was read last");
            AssertContains("late.txt", kept.FailureReason!, "requirement 4: the reason names what differs even when only the target changed");
            AssertTrue(await Retry(s).RetryLandingAsync(kept.Id, null, token).ConfigureAwait(false), "the next attempt integrates it and completes");
            await AssertCompletedAsync(s, await ReadAsync(s, token).ConfigureAwait(false), await TargetTipAsync(s, mode, token).ConfigureAwait(false), token).ConfigureAwait(false);
        }

        private static async Task BranchBeyondDockAsync(LandingModeEnum mode, CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
            s.VesselList[0].BranchCleanupPolicy = BranchCleanupPolicyEnum.LocalOnly;
            await s.Database.Vessels.UpdateAsync(s.VesselList[0], token).ConfigureAwait(false);
            string work = s.Missions[0].CommitHash!;
            string dock = s.Docks[0].WorktreePath!;
            // The work commit stays on the branch, and the dock stands detached on the commit before it.
            await SharedCloneGitFixture.RunGitAsync(dock, token, "checkout", "-q", "--detach", "HEAD~1").ConfigureAwait(false);
            await RecordHeadAsync(s, token).ConfigureAwait(false);
            string before = await PublishedAsync(s, token).ConfigureAwait(false);
            string branch = await BranchTipAsync(s, token).ConfigureAwait(false);

            Mission kept = await LandAsync(s, token).ConfigureAwait(false);

            await AssertKeptAsync(s, kept, before, token).ConfigureAwait(false);
            AssertContains(s.Docks[0].BranchName!, kept.FailureReason!, "the branch is named");
            AssertEqual(branch, await BranchTipAsync(s, token).ConfigureAwait(false), "the work is still on the branch");
            AssertTrue(work != kept.CommitHash, "the dock did not hold the work commit");
        }

        private static async Task TimeoutAsync(LandingModeEnum mode, CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
            await EmptyAsync(s, token).ConfigureAwait(false);
            string before = await PublishedAsync(s, token).ConfigureAwait(false);
            int answered = 0;
            LocalHostCommandExecutor real = new LocalHostCommandExecutor();
            s.Landing.LocalVerificationCommands = new HookedHostCommands(async (request, ct) =>
            {
                HostCommandResult result = await real.RunAsync(request, ct).ConfigureAwait(false);
                AssertTrue(result.Success && result.StandardOutput.Trim().Length > 0, "git answered before the timeout is reported");
                answered++;
                result.TimedOut = true;
                return result;
            });
            CountingCapture capture = new CountingCapture();
            s.Landing.BlackBox = capture;

            Mission kept = await LandAsync(s, token).ConfigureAwait(false);

            AssertTrue(answered > 0, "the comparison ran");
            await AssertKeptAsync(s, kept, before, token).ConfigureAwait(false);
            AssertEqual(1, capture.Failures, "a black box entry");
            s.Landing.LocalVerificationCommands = null;
            AssertTrue(await Retry(s).RetryLandingAsync(kept.Id, null, token).ConfigureAwait(false), "it completes when git answers in time");
        }

        private static async Task ReclaimedDockAsync(LandingModeEnum mode, CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
            await EmptyAsync(s, token).ConfigureAwait(false);
            await MoveTargetAsync(s, mode, token).ConfigureAwait(false);
            await StrandAsync(s, MissionStatusEnum.LandingFailed, token).ConfigureAwait(false);
            string path = s.Docks[0].WorktreePath!;
            await SharedCloneGitFixture.RunGitAsync(s.Git.ClonePath, token, "worktree", "remove", "--force", path).ConfigureAwait(false);
            s.Docks[0].Active = false;
            await s.Database.Docks.UpdateAsync(s.Docks[0], token).ConfigureAwait(false);
            AssertFalse(Directory.Exists(path), "the dock is gone");
            string before = await PublishedAsync(s, token).ConfigureAwait(false);
            LandingService retry = Retry(s);
            retry.Docks = new DockService(LocalLogging.Create(), s.Database, s.Settings, s.GitService);

            AssertTrue(await retry.RetryLandingAsync(s.Missions[0].Id, null, token).ConfigureAwait(false), "the retry reports a landing");

            await AssertCompletedAsync(s, await ReadAsync(s, token).ConfigureAwait(false), await TargetTipAsync(s, mode, token).ConfigureAwait(false), token).ConfigureAwait(false);
            AssertEqual(before, await PublishedAsync(s, token).ConfigureAwait(false), "nothing was pushed or merged");
        }

        private static async Task StaleCompletionAsync(LandingModeEnum mode, CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
            string work = await RecordHeadAsync(s, token).ConfigureAwait(false);
            Mission stale = await ReadAsync(s, token).ConfigureAwait(false);
            Mission stored = await ReadAsync(s, token).ConfigureAwait(false);
            stored.DiffSnapshot = s.Missions[0].DiffSnapshot;
            await s.Database.Missions.UpdateAsync(stored, token).ConfigureAwait(false);
            AssertFalse(String.IsNullOrWhiteSpace((await ReadAsync(s, token).ConfigureAwait(false)).DiffSnapshot), "a diff is stored");
            AssertTrue(String.IsNullOrWhiteSpace(stale.DiffSnapshot), "the completion does not know it");
            string before = await PublishedAsync(s, token).ConfigureAwait(false);

            await s.Landing.HandleMissionCompleteAsync(stale, s.Docks[0]).ConfigureAwait(false);

            await AssertKeptAsync(s, await ReadAsync(s, token).ConfigureAwait(false), before, token).ConfigureAwait(false);
            AssertEqual(work, await BranchTipAsync(s, token).ConfigureAwait(false), "the work is still on the branch");
        }

        private static async Task BlankDiffAsync(LandingModeEnum mode, CancellationToken token)
        {
            await Task.WhenAll(new[] { "", " \n\t" }.Select(async diff =>
            {
                using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
                string target = await EmptyAsync(s, token).ConfigureAwait(false);
                Mission mission = await ReadAsync(s, token).ConfigureAwait(false);
                mission.DiffSnapshot = diff;
                await s.Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
                string before = await PublishedAsync(s, token).ConfigureAwait(false);

                Mission landed = await LandAsync(s, token).ConfigureAwait(false);

                await AssertCompletedAsync(s, landed, target, token).ConfigureAwait(false);
                AssertEqual(before, await PublishedAsync(s, token).ConfigureAwait(false), "nothing was pushed or merged");
            })).ConfigureAwait(false);
        }

        private static async Task RemoteLostAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            await EmptyAsync(s, token).ConfigureAwait(false);
            string before = await PublishedAsync(s, token).ConfigureAwait(false);
            const string Password = "hunter2-landing-canary";
            Func<int> checks = await VerifyWithAsync(s, ct => SharedCloneGitFixture.RunGitAsync(s.Git.ClonePath, ct, "remote", "set-url", "origin",
                "https://robot:" + Password + "@127.0.0.1:1/app.git"), token).ConfigureAwait(false);

            Mission kept = await LandAsync(s, token).ConfigureAwait(false);

            AssertEqual(1, checks(), "the remote was lost after the first fetch");
            await AssertKeptAsync(s, kept, before, token).ConfigureAwait(false);
            AssertEqual(MissionStatusEnum.WorkProduced, kept.Status, "the comparison refused it, not an earlier step");
            AssertContains("git failed", kept.FailureReason!);
            AssertFalse(kept.FailureReason!.Contains(Password, StringComparison.Ordinal), "the reason holds no password");
            foreach (ArmadaEvent one in await s.Database.Events.EnumerateByMissionAsync(kept.Id, 100, token).ConfigureAwait(false))
                AssertFalse(((one.Message ?? "") + one.Payload).Contains(Password, StringComparison.Ordinal), one.EventType + " holds no password");
        }

        private static async Task HiddenSubmoduleAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            string dock = s.Docks[0].WorktreePath!;
            await EmptyAsync(s, token).ConfigureAwait(false);
            string start = await PublishedAsync(s, token).ConfigureAwait(false);
            await SharedCloneGitFixture.RunGitAsync(s.Git.ClonePath, token, "config", "diff.ignoreSubmodules", "all").ConfigureAwait(false);
            await SharedCloneGitFixture.RunGitAsync(dock, token, "update-index", "--add", "--cacheinfo", "160000," + new string('a', 40) + ",library").ConfigureAwait(false);
            await SharedCloneGitFixture.RunGitAsync(dock, token, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "-c", "commit.gpgsign=false",
                "commit", "-q", "--allow-empty", "-m", "move the library").ConfigureAwait(false);
            Directory.CreateDirectory(Path.Combine(dock, "library"));
            string work = await RecordHeadAsync(s, token).ConfigureAwait(false);
            AssertEqual("", await SharedCloneGitFixture.RunGitAsync(dock, token, "diff", "HEAD~1", "HEAD").ConfigureAwait(false), "git hides the change from a diff");

            Mission kept = await LandAsync(s, token).ConfigureAwait(false);

            await AssertKeptAsync(s, kept, start, token).ConfigureAwait(false);
            AssertContains("differs from", kept.FailureReason!);
            AssertContains(" in library.", kept.FailureReason!, "the submodule is named");
            AssertEqual(work, kept.CommitHash, "the work commit stays recorded");
        }

        private static async Task WithoutDockAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.LocalMerge, token: token).ConfigureAwait(false);
            await EmptyAsync(s, token).ConfigureAwait(false);
            await StrandAsync(s, MissionStatusEnum.LandingFailed, token).ConfigureAwait(false);
            Mission mission = await ReadAsync(s, token).ConfigureAwait(false);
            mission.DockId = null;
            await s.Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
            string before = await PublishedAsync(s, token).ConfigureAwait(false);

            AssertFalse(await Retry(s).RetryLandingAsync(mission.Id, null, token).ConfigureAwait(false), "the retry reports no landing");

            await AssertKeptAsync(s, await ReadAsync(s, token).ConfigureAwait(false), before, token).ConfigureAwait(false);
            AssertContains("no dock of its own", (await ReadAsync(s, token).ConfigureAwait(false)).FailureReason!, "it is refused before the checkout is compared with itself");
        }

        private static async Task RefusedRetriesAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            string work = await RecordHeadAsync(s, token).ConfigureAwait(false);
            string before = await PublishedAsync(s, token).ConfigureAwait(false);
            CountingCapture capture = new CountingCapture();
            s.Landing.BlackBox = capture;

            for (int attempt = 1; attempt <= 3; attempt++)
            {
                AssertFalse(await Retry(s).RetryLandingAsync(s.Missions[0].Id, null, token).ConfigureAwait(false), "attempt " + attempt);
                await AssertKeptAsync(s, await ReadAsync(s, token).ConfigureAwait(false), before, token).ConfigureAwait(false);
                AssertEqual(work, await BranchTipAsync(s, token).ConfigureAwait(false), "no commit was added to the branch");
                AssertEqual(attempt, capture.Failures, "one black box entry for each attempt");
            }
        }

        private static async Task CleanupAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            string target = await EmptyAsync(s, token).ConfigureAwait(false);
            s.VesselList[0].BranchCleanupPolicy = BranchCleanupPolicyEnum.LocalAndRemote;
            await s.Database.Vessels.UpdateAsync(s.VesselList[0], token).ConfigureAwait(false);
            string before = await PublishedAsync(s, token).ConfigureAwait(false);
            AssertEqual(target, await BranchTipAsync(s, token).ConfigureAwait(false), "the branch exists");

            Mission landed = await LandAsync(s, token).ConfigureAwait(false);

            await AssertCompletedAsync(s, landed, target, token).ConfigureAwait(false);
            AssertEqual("", await BranchTipAsync(s, token).ConfigureAwait(false), "the branch is deleted");
            AssertEqual(before, await PublishedAsync(s, token).ConfigureAwait(false), "origin is as before");
        }

        private static async Task OtherModesAsync(CancellationToken token)
        {
            await Task.WhenAll(new[] { LandingModeEnum.None, LandingModeEnum.PullRequest, LandingModeEnum.MergeQueue }.Select(async mode =>
            {
                using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
                string head = await EmptyAsync(s, token).ConfigureAwait(false);
                string target = await TargetTipAsync(s, mode, token).ConfigureAwait(false);

                Mission after = await LandAsync(s, token).ConfigureAwait(false);

                AssertEqual(mode == LandingModeEnum.PullRequest ? MissionStatusEnum.PullRequestOpen : MissionStatusEnum.WorkProduced, after.Status, mode + ": " + after.FailureReason);
                AssertNull(after.CompletedUtc, mode + ": not completed");
                AssertNull(after.FailureReason, mode + ": no reason");
                AssertEqual(head, after.CommitHash, mode + ": the recorded commit");
                AssertEqual(target, await TargetTipAsync(s, mode, token).ConfigureAwait(false), mode + ": the target");
                AssertEqual(0, (await CompletedEventsAsync(s, token).ConfigureAwait(false)).Count, mode + ": no completion event");
                List<MergeEntry> entries = (await s.Database.MergeEntries.EnumerateAsync(token).ConfigureAwait(false)).Where(e => e.MissionId == after.Id).ToList();
                AssertEqual(mode == LandingModeEnum.MergeQueue ? 1 : 0, entries.Count, mode + ": merge entries");
            })).ConfigureAwait(false);
        }

        // Give the vessel one landing check. While it runs, something else happens; the git commands of the comparison are real.
        private static async Task<Func<int>> VerifyWithAsync(LandingScenario s, Func<CancellationToken, Task> meanwhile, CancellationToken token)
        {
            await s.Database.WorkflowProfiles.CreateAsync(new WorkflowProfile { TenantId = s.VesselList[0].TenantId ?? Constants.DefaultTenantId, Name = "check", BuildCommand = "check", IsDefault = true }, token).ConfigureAwait(false);
            int checks = 0;
            LocalHostCommandExecutor real = new LocalHostCommandExecutor();
            s.Landing.LocalVerificationCommands = new HookedHostCommands(async (request, ct) =>
            {
                if (request.Executable == "git") return await real.RunAsync(request, ct).ConfigureAwait(false);
                if (Interlocked.Increment(ref checks) == 1) await meanwhile(ct).ConfigureAwait(false);
                return new HostCommandResult { ExitCode = 0 };
            });
            return () => checks;
        }

        private static async Task<string> BranchTipAsync(LandingScenario s, CancellationToken token)
        {
            return (await SharedCloneGitFixture.RunGitAsync(s.Git.ClonePath, token, "for-each-ref", "--format=%(objectname)", "refs/heads/" + s.Docks[0].BranchName).ConfigureAwait(false)).Trim();
        }

        // The run left no commit: its branch is at the target of its start, and no diff was recorded.
        private static async Task<string> EmptyAsync(LandingScenario s, CancellationToken token)
        {
            await SharedCloneGitFixture.RunGitAsync(s.Docks[0].WorktreePath!, token, "reset", "-q", "--hard", "HEAD~1").ConfigureAwait(false);
            return await RecordHeadAsync(s, token).ConfigureAwait(false);
        }

        private static async Task<string> RecordHeadAsync(LandingScenario s, CancellationToken token)
        {
            string head = (await SharedCloneGitFixture.RunGitAsync(s.Docks[0].WorktreePath!, token, "rev-parse", "HEAD").ConfigureAwait(false)).Trim();
            Mission mission = await ReadAsync(s, token).ConfigureAwait(false);
            mission.CommitHash = head;
            mission.DiffSnapshot = null;
            await s.Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
            mission = await ReadAsync(s, token).ConfigureAwait(false);
            AssertTrue(String.IsNullOrEmpty(mission.DiffSnapshot), "no diff is stored");
            AssertEqual(head, mission.CommitHash);
            return head;
        }

        private static async Task MoveTargetAsync(LandingScenario s, LandingModeEnum mode, CancellationToken token)
        {
            // The run and the target both moved, so integrating the target needs a merge commit.
            await SharedCloneGitFixture.RunGitAsync(s.Docks[0].WorktreePath!, token, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "-c", "commit.gpgsign=false",
                "commit", "-q", "--allow-empty", "-m", "nothing changed").ConfigureAwait(false);
            await RecordHeadAsync(s, token).ConfigureAwait(false);
            await s.Git.PushToOriginAsync("main", "other.txt", "other\n", token).ConfigureAwait(false);
            if (mode == LandingModeEnum.LocalMerge) await SharedCloneGitFixture.RunGitAsync(s.WorkingDirectory!, token, "pull", "-q", "--ff-only").ConfigureAwait(false);
        }

        private static async Task StrandAsync(LandingScenario s, MissionStatusEnum status, CancellationToken token)
        {
            Mission mission = await ReadAsync(s, token).ConfigureAwait(false);
            mission.Status = status;
            mission.FailureKind = MissionFailureKindEnum.Infra;
            mission.FailureReason = "Landing was not attempted: the mission diff snapshot is unavailable. Work remains unlanded.";
            await s.Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
        }

        private static async Task<Mission> LandAsync(LandingScenario s, CancellationToken token)
        {
            await s.Landing.HandleMissionCompleteAsync(await ReadAsync(s, token).ConfigureAwait(false), s.Docks[0]).ConfigureAwait(false);
            return await ReadAsync(s, token).ConfigureAwait(false);
        }

        private static async Task<Mission> ReadAsync(LandingScenario s, CancellationToken token)
        {
            return (await s.Database.Missions.ReadAsync(s.Missions[0].Id, token).ConfigureAwait(false))!;
        }

        private static LandingService Retry(LandingScenario s)
        {
            return new LandingService(LocalLogging.Create(), s.Database, s.Settings, s.GitService) { OnPerformLanding = s.Landing.HandleMissionCompleteAsync };
        }

        private static MissionService Missions(LandingScenario s)
        {
            LoggingModule logging = LocalLogging.Create();
            DockService docks = new DockService(logging, s.Database, s.Settings, s.GitService);
            CaptainService captains = new CaptainService(logging, s.Database, s.Settings, s.GitService, docks);
            captains.OnLaunchAgent = (_, _, _) => Task.FromResult(5001);
            captains.OnStopAgent = _ => Task.CompletedTask;
            return new MissionService(logging, s.Database, s.Settings, docks, captains, git: s.GitService);
        }

        // Every ref a landing could move: all of origin, and the branches of the checkout.
        private static async Task<string> PublishedAsync(LandingScenario s, CancellationToken token)
        {
            string refs = await SharedCloneGitFixture.RunGitAsync(s.Git.OriginPath, token, "for-each-ref", "--format=%(refname) %(objectname)").ConfigureAwait(false);
            if (s.WorkingDirectory == null) return refs;
            return refs + "checkout\n" + await SharedCloneGitFixture.RunGitAsync(s.WorkingDirectory, token, "for-each-ref", "--format=%(refname) %(objectname)", "refs/heads").ConfigureAwait(false);
        }

        private static async Task<string> TargetTipAsync(LandingScenario s, LandingModeEnum mode, CancellationToken token)
        {
            return (await SharedCloneGitFixture.RunGitAsync(mode == LandingModeEnum.LocalMerge ? s.WorkingDirectory! : s.Git.OriginPath, token, "rev-parse", "refs/heads/main").ConfigureAwait(false)).Trim();
        }

        private static async Task<List<ArmadaEvent>> CompletedEventsAsync(LandingScenario s, CancellationToken token)
        {
            return (await s.Database.Events.EnumerateByMissionAsync(s.Missions[0].Id, 100, token).ConfigureAwait(false)).Where(e => e.EventType == "mission.completed").ToList();
        }

        private static async Task AssertCompletedAsync(LandingScenario s, Mission landed, string target, CancellationToken token)
        {
            AssertEqual(MissionStatusEnum.Complete, landed.Status, landed.FailureReason);
            AssertNotNull(landed.CompletedUtc, "completed");
            AssertNull(landed.FailureReason, "no failure reason is left");
            AssertNull(landed.FailureKind, "no failure kind is left");
            AssertEqual(target, landed.CommitHash, "the recorded commit is the target tip");
            AssertContains("nothing left to land", (await CompletedEventsAsync(s, token).ConfigureAwait(false)).Single().Message);
        }

        private static async Task AssertKeptAsync(LandingScenario s, Mission kept, string before, CancellationToken token)
        {
            AssertTrue(kept.Status == MissionStatusEnum.WorkProduced || kept.Status == MissionStatusEnum.LandingFailed, "kept for a retry, but it is " + kept.Status);
            AssertNotNull(kept.FailureReason, "with a reason");
            AssertNull(kept.CompletedUtc, "not completed");
            AssertEqual(before, await PublishedAsync(s, token).ConfigureAwait(false), "nothing was pushed or merged");
            AssertTrue(Directory.Exists(s.Docks[0].WorktreePath!), "the dock is kept");
            AssertEqual(0, (await CompletedEventsAsync(s, token).ConfigureAwait(false)).Count, "no completion event");
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, body, tags: new List<string> { tag, TestTags.EndToEnd });
        }

        private sealed class CountingCapture : IBlackBoxCapture
        {
            internal int Failures;

            public Task<string?> CaptureMissionFailureAsync(BlackBoxCaptureContext context, CancellationToken token = default)
            {
                Failures++;
                return Task.FromResult<string?>(null);
            }

            public Task<string?> CaptureVoyageFailureAsync(BlackBoxVoyageCaptureContext context, CancellationToken token = default)
            {
                return Task.FromResult<string?>(null);
            }
        }
    }
}
