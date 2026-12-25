namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Server.Ask;
    using SyslogLogging;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Two missions linked by a parent key whose landings wait for a person, with real git: each piece is approved and lands with
    /// its own change, in order, and a refused parent stops what builds on it.
    /// </summary>
    public sealed class HeldTreeLandingSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.HeldTreeLanding";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Held landings of missions that build on each other", new List<TestCaseDescriptor>
            {
                Case("in_order", "Each piece is approved in order and lands with its own change", InOrderAsync),
                Case("child_first", "The second piece cannot land before the first: the answer says so, and its card stays open", ChildFirstAsync),
                Case("parent_denied", "Denying the first piece stops the second, finished or not, and closes its card", DeniedAsync),
                Case("parent_cancelled", "Work on a cancelled piece never lands that piece with it", CancelledAsync)
            });
        }

        private static async Task InOrderAsync(CancellationToken token)
        {
            using Tree tree = await Tree.CreateAsync(token).ConfigureAwait(false);
            await tree.StartChildAsync(token).ConfigureAwait(false);
            AssertTrue(Directory.Exists(tree.Scenario.Docks[0].WorktreePath!), "the first piece keeps the worktree its landing needs");
            await tree.FinishChildAsync(token).ConfigureAwait(false);
            Proposal second = await tree.ProposalAsync(tree.ChildId, token).ConfigureAwait(false);
            AssertContains("child.txt", second.DiffText!, "its own change");
            AssertFalse(second.DiffText!.Contains("vessel-0.txt", StringComparison.Ordinal), "and not the change of the first piece");

            await tree.ApproveAsync(tree.ParentId, token).ConfigureAwait(false);
            AssertEqual("README.md,vessel-0.txt", await tree.LandedFilesAsync(token).ConfigureAwait(false), "the first piece alone landed");
            AssertEqual(MissionStatusEnum.Complete, (await tree.ReadAsync(tree.ParentId, token).ConfigureAwait(false)).Status);
            AssertEqual(MissionStatusEnum.WorkProduced, (await tree.ReadAsync(tree.ChildId, token).ConfigureAwait(false)).Status, "the second still waits");
            await tree.ApproveAsync(tree.ChildId, token).ConfigureAwait(false);
            AssertEqual("README.md,child.txt,vessel-0.txt", await tree.LandedFilesAsync(token).ConfigureAwait(false), "then the second");
            AssertEqual(MissionStatusEnum.Complete, (await tree.ReadAsync(tree.ChildId, token).ConfigureAwait(false)).Status);
            AssertEqual(0, (await tree.OpenAsync(token).ConfigureAwait(false)).Count, "no card stays open");
        }

        private static async Task ChildFirstAsync(CancellationToken token)
        {
            using Tree tree = await Tree.CreateAsync(token).ConfigureAwait(false);
            await tree.StartChildAsync(token).ConfigureAwait(false);
            await tree.FinishChildAsync(token).ConfigureAwait(false);
            Proposal second = await tree.ProposalAsync(tree.ChildId, token).ConfigureAwait(false);
            AskProposalDecision early = await tree.Actions.Decisions.ApproveAsync(Tree.Person(), null, second.Id, null, token: token).ConfigureAwait(false);
            AssertEqual(409, early.StatusCode, "not yet");
            AssertContains("\"land vessel 0\"", early.Message!, "the piece it waits for");
            AssertEqual("README.md", await tree.LandedFilesAsync(token).ConfigureAwait(false), "nothing landed");
            AssertEqual(2, (await tree.OpenAsync(token).ConfigureAwait(false)).Count, "both cards stay open");
            await tree.ApproveAsync(tree.ParentId, token).ConfigureAwait(false);
            await tree.ApproveAsync(tree.ChildId, token).ConfigureAwait(false);
            AssertEqual("README.md,child.txt,vessel-0.txt", await tree.LandedFilesAsync(token).ConfigureAwait(false), "both landed");
        }

        private static async Task DeniedAsync(CancellationToken token)
        {
            foreach (string when in new[] { "waiting", "running", "finished" })
            {
                using Tree tree = await Tree.CreateAsync(token).ConfigureAwait(false);
                if (when != "waiting") await tree.StartChildAsync(token).ConfigureAwait(false);
                if (when == "finished") await tree.FinishChildAsync(token).ConfigureAwait(false);
                Proposal first = await tree.ProposalAsync(tree.ParentId, token).ConfigureAwait(false);
                AssertEqual(200, (await tree.Actions.Decisions.DenyAsync(Tree.Person(), null, first.Id, "Not like this", token).ConfigureAwait(false)).StatusCode);
                Mission child = await tree.ReadAsync(tree.ChildId, token).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Cancelled, child.Status, when);
                AssertEqual(MissionFailureKindEnum.ParentFailed, child.FailureKind, when);
                AssertContains("land vessel 0", child.FailureReason!, when);
                AssertEqual(0, (await tree.OpenAsync(token).ConfigureAwait(false)).Count, "no card stays open when it was " + when);

                await tree.Admiral.CancelMissionAsync(await tree.ReadAsync(tree.ParentId, token).ConfigureAwait(false), token).ConfigureAwait(false);
                await tree.RestartParentAsync(token).ConfigureAwait(false);
                child = await tree.ReadAsync(tree.ChildId, token).ConfigureAwait(false);
                AssertEqual(MissionStatusEnum.Pending, child.Status, "a restarted parent brings it back when it was " + when);
                AssertNull(child.BranchName, "without its old branch");
                AssertNull(child.BaseBranchName, "and without the denied work");
            }
        }

        private static async Task CancelledAsync(CancellationToken token)
        {
            using Tree tree = await Tree.CreateAsync(token).ConfigureAwait(false);
            await tree.StartChildAsync(token).ConfigureAwait(false);
            await tree.FinishChildAsync(token).ConfigureAwait(false);
            await tree.Admiral.CancelMissionAsync(await tree.ReadAsync(tree.ParentId, token).ConfigureAwait(false), token).ConfigureAwait(false);
            Proposal second = await tree.ProposalAsync(tree.ChildId, token).ConfigureAwait(false);
            AskProposalDecision answer = await tree.Actions.Decisions.ApproveAsync(Tree.Person(), null, second.Id, null, token: token).ConfigureAwait(false);
            AssertEqual(409, answer.StatusCode);
            AssertContains("never landed", answer.Message!, "why");
            AssertEqual("README.md", await tree.LandedFilesAsync(token).ConfigureAwait(false), "nothing landed");
        }

        private static TestCaseDescriptor Case(string id, string name, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, body, tags: new List<string> { TestTags.Positive, TestTags.EndToEnd });
        }

        private sealed class Tree : IDisposable
        {
            internal LandingScenario Scenario = null!;
            internal AdmiralService Admiral = null!;
            internal AskActionService Actions = null!;
            internal string ParentId = "";
            internal string ChildId = "";
            private MissionService _Missions = null!;

            // The first piece is finished and its landing is held; the second builds on it and has not started.
            internal static async Task<Tree> CreateAsync(CancellationToken token)
            {
                LoggingModule logging = BlackBoxTestKit.Logging();
                LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
                Tree tree = new Tree { Scenario = s, ParentId = s.Missions[0].Id };
                DockService docks = new DockService(logging, s.Database, s.Settings, s.GitService);
                CaptainService captains = new CaptainService(logging, s.Database, s.Settings, s.GitService, docks);
                int pid = 5000;
                captains.OnLaunchAgent = (_, _, _) => Task.FromResult(Interlocked.Increment(ref pid));
                captains.OnStopAgent = _ => Task.CompletedTask;
                tree._Missions = new MissionService(logging, s.Database, s.Settings, docks, captains);
                tree.Admiral = new AdmiralService(logging, s.Database, s.Settings, captains, tree._Missions, new VoyageService(logging, s.Database), docks);
                await CaptainAssignmentFixture.CreateAsync(s.Database, new Captain("tree") { State = CaptainStateEnum.Idle }).ConfigureAwait(false);

                ConversationService conversations = new ConversationService(s.Database, s.Settings, logging);
                tree.Actions = new AskActionService(s.Database, conversations, s.Settings, logging);
                tree.Actions.WrapTool("retry_landing", _ => throw new InvalidOperationException("The landing service lands it."));
                tree.Actions.Decisions.Landing = new LandingService(logging, s.Database, s.Settings, s.GitService) { OnPerformLanding = s.Landing.HandleMissionCompleteAsync, Docks = docks };
                tree.Actions.Decisions.Admiral = tree.Admiral;
                s.Landing.HeldLandings.Proposals = new LandingProposalService(s.Database, conversations, tree.Actions.Authority);

                DispatchTerms held = new DispatchTerms { RequestedByEmployeeId = "emp_test", LandingHeld = true };
                Voyage voyage = await s.Database.Voyages.CreateAsync(new Voyage("tree") { Status = VoyageStatusEnum.InProgress }, token).ConfigureAwait(false);
                Mission parent = await tree.ReadAsync(tree.ParentId, token).ConfigureAwait(false);
                parent.VoyageId = voyage.Id;
                parent.CommitHash = (await SharedCloneGitFixture.RunGitAsync(s.Docks[0].WorktreePath!, token, "rev-parse", "HEAD").ConfigureAwait(false)).Trim();
                await s.Database.Missions.UpdateAsync(parent, token).ConfigureAwait(false);
                await s.Database.DispatchTerms.ApplyToMissionAsync(parent.Id, held, token).ConfigureAwait(false);
                Mission child = await s.Database.Missions.CreateAsync(new Mission("child", "child") { VesselId = parent.VesselId, VoyageId = voyage.Id, ParentMissionId = parent.Id, Depth = 1 }, token).ConfigureAwait(false);
                await s.Database.DispatchTerms.ApplyToMissionAsync(child.Id, held, token).ConfigureAwait(false);
                tree.ChildId = child.Id;
                await tree.LandAsync(parent.Id, token).ConfigureAwait(false);
                return tree;
            }

            internal async Task StartChildAsync(CancellationToken token)
            {
                AssertTrue(await _Missions.TryAssignAsync(await ReadAsync(ChildId, token).ConfigureAwait(false), Scenario.VesselList[0]), "the second piece starts");
            }

            internal async Task RestartParentAsync(CancellationToken token)
            {
                await _Missions.RestartAsync(await ReadAsync(ParentId, token).ConfigureAwait(false), token: token).ConfigureAwait(false);
            }

            internal async Task FinishChildAsync(CancellationToken token)
            {
                Mission child = await ReadAsync(ChildId, token).ConfigureAwait(false);
                Dock dock = (await Scenario.Database.Docks.ReadAsync(child.DockId!, token).ConfigureAwait(false))!;
                AssertTrue(File.Exists(Path.Combine(dock.WorktreePath!, "vessel-0.txt")), "it starts on the work of the first piece");
                await File.WriteAllTextAsync(Path.Combine(dock.WorktreePath!, "child.txt"), "child\n", token).ConfigureAwait(false);
                await SharedCloneGitFixture.RunGitAsync(dock.WorktreePath!, token, "add", "child.txt").ConfigureAwait(false);
                await SharedCloneGitFixture.RunGitAsync(dock.WorktreePath!, token, "-c", "user.name=Fixture", "-c", "user.email=fixture@example.invalid", "-c", "commit.gpgsign=false", "commit", "-q", "-m", "child").ConfigureAwait(false);
                child.Status = MissionStatusEnum.WorkProduced;
                child.ProcessId = null;
                await Scenario.Database.Missions.UpdateAsync(child, token).ConfigureAwait(false);
                await Scenario.Database.Captains.TryReleaseFromMissionAsync(child.CaptainId!, child.Id, token).ConfigureAwait(false);
                await Scenario.Landing.HandleCaptureDiffAsync(child, dock).ConfigureAwait(false);
                await LandAsync(child.Id, token).ConfigureAwait(false);
            }

            internal async Task ApproveAsync(string missionId, CancellationToken token)
            {
                Proposal proposal = await ProposalAsync(missionId, token).ConfigureAwait(false);
                AskProposalDecision decision = await Actions.Decisions.ApproveAsync(Person(), null, proposal.Id, null, token: token).ConfigureAwait(false);
                AssertEqual(ProposalStatusEnum.Executed, decision.Proposal!.Status, decision.Message ?? decision.Proposal.ErrorText);
            }

            internal async Task<Proposal> ProposalAsync(string missionId, CancellationToken token)
            {
                Proposal open = (await OpenAsync(token).ConfigureAwait(false)).Single(p => p.MissionId == missionId);
                return (await Scenario.Database.Proposals.ReadAsync(open.TenantId!, open.Id, token).ConfigureAwait(false))!;
            }

            internal async Task<List<Proposal>> OpenAsync(CancellationToken token)
            {
                return (await Scenario.Database.Proposals.EnumerateAsync(new ProposalQuery { Status = ProposalStatusEnum.Pending }, token).ConfigureAwait(false)).Objects;
            }

            internal async Task<Mission> ReadAsync(string id, CancellationToken token)
            {
                return (await Scenario.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
            }

            internal async Task<string> LandedFilesAsync(CancellationToken token)
            {
                string files = await SharedCloneGitFixture.RunGitAsync(Scenario.Git.OriginPath, token, "ls-tree", "--name-only", "refs/heads/main").ConfigureAwait(false);
                return String.Join(",", files.Split('\n', StringSplitOptions.RemoveEmptyEntries).OrderBy(f => f, StringComparer.Ordinal));
            }

            internal static AuthContext Person()
            {
                return new AuthContext { IsAuthenticated = true, TenantId = Armada.Core.Constants.DefaultTenantId, UserId = "usr_approver", IsTenantAdmin = true, AuthMethod = "Session" };
            }

            public void Dispose()
            {
                Scenario.Dispose();
            }

            private async Task LandAsync(string id, CancellationToken token)
            {
                Mission mission = await ReadAsync(id, token).ConfigureAwait(false);
                Dock dock = (await Scenario.Database.Docks.ReadAsync(mission.DockId!, token).ConfigureAwait(false))!;
                await Scenario.Landing.HandleMissionCompleteAsync(mission, dock).ConfigureAwait(false);
            }
        }
    }
}
