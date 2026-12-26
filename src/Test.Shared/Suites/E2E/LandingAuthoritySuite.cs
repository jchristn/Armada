namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Server.Ask;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A held landing with real git (AG-2.18): it publishes nothing, proposes the diff once for each run, and lands when someone
    /// allows it.
    /// </summary>
    public sealed class LandingAuthoritySuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.LandingAuthority";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            foreach (LandingModeEnum landingMode in new[] { LandingModeEnum.LocalMerge, LandingModeEnum.MergeAndPush, LandingModeEnum.PullRequest, LandingModeEnum.MergeQueue })
            {
                LandingModeEnum mode = landingMode;
                cases.Add(Case("held_" + mode, "A held " + mode + " landing publishes nothing, is proposed once with its diff, and lands once allowed", ct => HeldAsync(mode, ct)));
            }

            cases.Add(Case("proposal_is_retried", "A proposal that could not be filed is filed by the next check, and the work stays held", RetriedAsync));
            cases.Add(Case("approved_proposal_lands", "The proposal carries the diff, is filed once, and its approval lands the work", ApprovedAsync));
            cases.Add(Case("moved_branch_is_stale", "An approval of work whose branch has moved lands nothing", MovedAsync));
            cases.Add(Case("release_is_for_one_run", "An allowance covers the run it was given for and no later one", OneRunAsync));
            cases.Add(Case("asked_while_another_lands", "Held work asks for its approval while another landing runs, and a mission that lands is not landed twice", BusyAsync));
            cases.Add(Case("shown", "The preview and the voyage explain the hold and how to end it", ShownAsync));
            return new TestSuiteDescriptor(SuiteId, "Held landings", cases);
        }

        private static async Task HeldAsync(LandingModeEnum mode, CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(mode, token: token).ConfigureAwait(false);
            string id = await HoldAsync(s, token).ConfigureAwait(false);
            string before = await HeadAsync(s, token).ConfigureAwait(false);
            LandingProposalRecorder proposals = new LandingProposalRecorder(new LandingProposalEvents(s.Database));
            s.Landing.HeldLandings.Proposals = proposals;

            Mission held = await LandAsync(s, id, token).ConfigureAwait(false);
            await LandAsync(s, id, token).ConfigureAwait(false);
            AssertEqual(MissionStatusEnum.WorkProduced, held.Status, "finished work");
            AssertNull(held.PrUrl, "no pull request");
            AssertEqual(before, await HeadAsync(s, token).ConfigureAwait(false), "origin is unchanged");
            AssertEqual(0, (await s.MergeQueue.ListAsync(null, token).ConfigureAwait(false)).Count, "nothing queued");
            LandingProposal proposal = proposals.Filed.Single();
            AssertEqual(held.DiffSnapshot, proposal.Diff, "the diff");
            AssertEqual(mode, proposal.LandingMode);
            AssertEqual(mode == LandingModeEnum.PullRequest ? AuthorityKindEnum.OpenPullRequest : AuthorityKindEnum.Land, proposal.MissingKind);
            AssertEqual(1, proposal.FilesChanged, "files");
            ArmadaEvent stored = (await s.Database.Events.EnumerateByTypeAsync(LandingProposalEvents.ProposedEvent, 10, token).ConfigureAwait(false)).Single();
            AssertEqual(id, stored.MissionId);
            AssertFalse((stored.Payload ?? "").Contains("diff --git", StringComparison.Ordinal), "the event does not repeat the diff");

            LandingService retry = new LandingService(BlackBoxTestKit.Logging(), s.Database, s.Settings, s.GitService) { OnPerformLanding = s.Landing.HandleMissionCompleteAsync };
            AssertFalse(await retry.RetryLandingAsync(id, null, token).ConfigureAwait(false), "a retry alone does not land it");
            AssertTrue(await HeldLandings.ReleaseAsync(s.Database, Person(), held, token).ConfigureAwait(false), "released");
            AssertFalse(await HeldLandings.ReleaseAsync(s.Database, Person(), held, token).ConfigureAwait(false), "once");
            AssertTrue(await retry.RetryLandingAsync(id, null, token).ConfigureAwait(false), "it lands");
            Mission landed = (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
            AssertEqual("usr_approver", landed.LandingReleasedBy);
            if (mode == LandingModeEnum.MergeQueue) AssertEqual(1, (await s.MergeQueue.ListAsync(null, token).ConfigureAwait(false)).Count, "queued");
            else AssertEqual(mode == LandingModeEnum.PullRequest ? MissionStatusEnum.PullRequestOpen : MissionStatusEnum.Complete, landed.Status, landed.FailureReason ?? "landed");
        }

        private static async Task ApprovedAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            string before = await HeadAsync(s, token).ConfigureAwait(false);
            AskActionService actions = Wire(s);
            Proposal proposal = await ProposedAsync(s, token).ConfigureAwait(false);
            Mission held = (await s.Database.Missions.ReadAsync(s.Missions[0].Id, token).ConfigureAwait(false))!;
            AssertEqual(held.DiffSnapshot, proposal.DiffText, "the diff");
            AssertEqual(AuthorityKindEnum.Land, proposal.MissingKind);
            AssertEqual(held.CommitHash, proposal.BasisValue);
            AssertTrue((await actions.Decisions.ApproveAsync(Person(false), null, proposal.Id, null, token: token).ConfigureAwait(false)).StatusCode != 200, "its requester holds no right to land");
            AssertEqual(before, await HeadAsync(s, token).ConfigureAwait(false), "nothing landed");
            AskProposalDecision decision = await actions.Decisions.ApproveAsync(Person(true), null, proposal.Id, "Looks right", token: token).ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Executed, decision.Proposal!.Status, decision.Message ?? decision.Proposal.ErrorText);
            AssertTrue(before != await HeadAsync(s, token).ConfigureAwait(false), "it landed");
            AssertEqual("usr_approver", (await s.Database.Missions.ReadAsync(held.Id, token).ConfigureAwait(false))!.LandingReleasedBy);
        }

        private static async Task MovedAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            string before = await HeadAsync(s, token).ConfigureAwait(false);
            AskActionService actions = Wire(s);
            Proposal proposal = await ProposedAsync(s, token).ConfigureAwait(false);
            Mission held = (await s.Database.Missions.ReadAsync(s.Missions[0].Id, token).ConfigureAwait(false))!;
            held.CommitHash = "0123456789abcdef0123456789abcdef01234567";
            await s.Database.Missions.UpdateAsync(held, token).ConfigureAwait(false);
            AskProposalDecision decision = await actions.Decisions.ApproveAsync(Person(true), null, proposal.Id, null, token: token).ConfigureAwait(false);
            AssertEqual("Stale", decision.Code);
            AssertEqual(ProposalStatusEnum.Stale, decision.Proposal!.Status);
            AssertEqual(before, await HeadAsync(s, token).ConfigureAwait(false), "nothing landed");
            Proposal again = (await s.Database.Proposals.EnumerateAsync(new ProposalQuery { MissionId = held.Id, Status = ProposalStatusEnum.Pending }, token).ConfigureAwait(false)).Objects.Single();
            AssertEqual(held.CommitHash, again.BasisValue, "asked again about the work as it is");
            AlreadyAnsweredDetail told = (await new GivenAnswerReader(s.Database).ReadAsync(proposal.TenantId, proposal.Id, token).ConfigureAwait(false))!;
            AssertEqual("Stale", told.Code, "who still reads the old card hears that nobody answered it");
            AssertEqual("The branch has other commits now than the ones you were asked about.", told.Moved);
        }

        private static AskActionService Wire(LandingScenario s)
        {
            ConversationService conversations = new ConversationService(s.Database, s.Settings, BlackBoxTestKit.Logging());
            AskActionService actions = new AskActionService(s.Database, conversations, s.Settings, BlackBoxTestKit.Logging());
            actions.WrapTool("retry_landing", _ => throw new InvalidOperationException("The landing service lands it."));
            actions.Decisions.Landing = new LandingService(BlackBoxTestKit.Logging(), s.Database, s.Settings, s.GitService) { OnPerformLanding = s.Landing.HandleMissionCompleteAsync };
            s.Landing.HeldLandings.Proposals = new LandingProposalService(s.Database, conversations, actions.Authority);
            return actions;
        }

        private static async Task<Proposal> ProposedAsync(LandingScenario s, CancellationToken token)
        {
            string id = await HoldAsync(s, token).ConfigureAwait(false);
            await LandAsync(s, id, token).ConfigureAwait(false);
            await LandAsync(s, id, token).ConfigureAwait(false);
            Proposal listed = (await s.Database.Proposals.EnumerateAsync(new ProposalQuery { MissionId = id }, token).ConfigureAwait(false)).Objects.Single();
            return (await s.Database.Proposals.ReadAsync(listed.TenantId!, listed.Id, token).ConfigureAwait(false))!;
        }

        private static async Task RetriedAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            string id = await HoldAsync(s, token).ConfigureAwait(false);
            LandingProposalRecorder proposals = new LandingProposalRecorder(null) { FailNext = true };
            s.Landing.HeldLandings.Proposals = proposals;
            AssertEqual(MissionStatusEnum.WorkProduced, (await LandAsync(s, id, token).ConfigureAwait(false)).Status);
            AssertEqual(0, proposals.Filed.Count);
            Mission stored = (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
            AssertNull(stored.LandingProposedUtc);
            AssertTrue(await s.Landing.HeldLandings.HoldAsync(stored, token).ConfigureAwait(false), "still held");
            AssertEqual(1, proposals.Filed.Count);
        }

        private static async Task OneRunAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            string id = await HoldAsync(s, token).ConfigureAwait(false);
            LandingProposalRecorder proposals = new LandingProposalRecorder(null);
            s.Landing.HeldLandings.Proposals = proposals;
            Mission mission = await LandAsync(s, id, token).ConfigureAwait(false);
            await HeldLandings.ReleaseAsync(s.Database, Person(), mission, token).ConfigureAwait(false);
            mission = (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
            AssertFalse(EffectiveLanding.IsHeld(mission), "allowed");
            mission.StartedUtc = DateTime.UtcNow.AddSeconds(5);
            await s.Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
            mission = (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
            AssertTrue(EffectiveLanding.IsHeld(mission), "another run, another diff");
            string before = await HeadAsync(s, token).ConfigureAwait(false);
            await LandAsync(s, id, token).ConfigureAwait(false);
            AssertEqual(before, await HeadAsync(s, token).ConfigureAwait(false), "nothing landed");
            AssertEqual(2, proposals.Filed.Count, "proposed again");
        }

        private static async Task BusyAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            string held = await HoldAsync(s, token).ConfigureAwait(false);
            LandingProposalRecorder proposals = new LandingProposalRecorder(null);
            s.Landing.HeldLandings.Proposals = proposals;
            Mission busy = s.Missions[1];
            await s.Database.WorkflowProfiles.CreateAsync(new WorkflowProfile
            {
                TenantId = s.VesselList[1].TenantId, Name = "slow", Scope = WorkflowProfileScopeEnum.Vessel, VesselId = busy.VesselId, IsDefault = true, Active = true, BuildCommand = "slow check"
            }, token).ConfigureAwait(false);
            TaskCompletionSource checking = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using ManualResetEventSlim finish = new ManualResetEventSlim();
            int checks = 0;
            s.Landing.LocalVerificationCommands = new FakeHostCommandExecutor
            {
                Handler = _ =>
                {
                    Interlocked.Increment(ref checks);
                    checking.TrySetResult();
                    finish.Wait(TimeSpan.FromSeconds(60));
                    return new HostCommandResult();
                }
            };
            LandingService landing = new LandingService(BlackBoxTestKit.Logging(), s.Database, s.Settings, s.GitService)
            {
                OnPerformLanding = s.Landing.HandleMissionCompleteAsync, IsHandlerLanding = s.Landing.IsLanding
            };
            Task<bool> first = Task.Run(() => landing.RetryLandingAsync(busy.Id, null, token), token);
            try
            {
                await checking.Task.WaitAsync(TimeSpan.FromSeconds(60), token).ConfigureAwait(false);
                await LandAsync(s, held, token).WaitAsync(TimeSpan.FromSeconds(30), token).ConfigureAwait(false);
                AssertEqual(held, proposals.Filed.Single().MissionId, "asked before the other landing ended");
                AssertTrue(landing.IsLanding(busy.Id), "it lands");
                AssertFalse(await landing.RetryLandingAsync(busy.Id, null, token).ConfigureAwait(false), "no second landing");
            }
            finally
            {
                finish.Set();
            }

            AssertTrue(await first.ConfigureAwait(false), "the first landing is not disturbed");
            AssertEqual(1, checks, "checked once");
            AssertFalse(landing.IsLanding(busy.Id), "and it is over");
        }

        private static async Task ShownAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            string id = await HoldAsync(s, token).ConfigureAwait(false);
            Voyage voyage = await s.Database.Voyages.CreateAsync(new Voyage("held"), token).ConfigureAwait(false);
            Mission mission = (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
            mission.VoyageId = voyage.Id;
            await s.Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
            VoyageBlocker blocker = (await new VoyageBlockerExplainer(s.Database, null).ExplainAsync(voyage, token).ConfigureAwait(false)).Blockers.Single();
            AssertEqual("LandingHeld", blocker.DetailCode);
            AssertEqual(VoyageBlockerActionEnum.RetryLanding, blocker.Actions.Single().Kind);
        }

        private static async Task<string> HoldAsync(LandingScenario s, CancellationToken token)
        {
            string id = s.Missions[0].Id;
            await s.Database.DispatchTerms.ApplyToMissionAsync(id, new DispatchTerms { RequestedByEmployeeId = "emp_test", LandingHeld = true }, token).ConfigureAwait(false);
            return id;
        }

        private static AuthContext Person(bool isAdmin)
        {
            return new AuthContext { IsAuthenticated = true, TenantId = Armada.Core.Constants.DefaultTenantId, UserId = isAdmin ? "usr_approver" : Armada.Core.Constants.DefaultUserId, IsTenantAdmin = isAdmin, AuthMethod = "Session" };
        }

        private static AuthContext Person()
        {
            return new AuthContext { IsAuthenticated = true, UserId = "usr_approver", IsTenantAdmin = true, AuthMethod = "Session" };
        }

        private static async Task<Mission> LandAsync(LandingScenario s, string id, CancellationToken token)
        {
            Mission mission = (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
            await s.Landing.HandleMissionCompleteAsync(mission, s.Docks[0]).ConfigureAwait(false);
            return (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
        }

        private static async Task<string> HeadAsync(LandingScenario s, CancellationToken token)
        {
            return (await SharedCloneGitFixture.RunGitAsync(s.Git.OriginPath, token, "rev-parse", "refs/heads/main").ConfigureAwait(false)).Trim();
        }

        private static TestCaseDescriptor Case(string id, string name, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, body, tags: new List<string> { TestTags.Positive });
        }
    }
}
