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
    using Armada.Core.Services.Authority;
    using Armada.Server.Ask;
    using Armada.Server.Mcp.Tools;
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
            cases.Add(Case("retry_names_the_waiting_proposal", "retry_landing of work Armada asked about already files nothing and names the proposal that waits", RetryNamesWaitingAsync));
            cases.Add(Case("retry_twice_is_one_proposal", "A second retry_landing of the same run names the proposal of the first", RetryTwiceAsync));
            cases.Add(Case("answered_proposals_do_not_block", "An expired, denied, completed or earlier-run proposal does not keep a run from asking again", AnsweredDoNotBlockAsync));
            cases.Add(Case("concurrent_retries_file_one", "Concurrent retry_landing calls, and Armada asking at the same moment, end with one pending proposal", ConcurrentAsync));
            cases.Add(Case("armada_replaces_an_earlier_request", "When Armada asks after a run did, its proposal with the diff is the one that waits", ReplacedAsync));
            cases.Add(Case("replacement_recovers_after_store", "An interrupted replacement closes the earlier request when filing resumes after reload", ReplacementRecoversAsync));
            cases.Add(Case("resumed_filing_closes_every_request", "Filing that is interrupted twice closes every request of the run in the end, also while retry_landing is called, and no request of another run or mission", ResumedClosesEveryAsync));
            cases.Add(Case("resumed_filing_keeps_a_fresh_request", "Filing again after Armada's proposal lapsed, was answered or asks about another commit leaves the request made since waiting", ResumedKeepsFreshAsync));
            cases.Add(Case("asking_again_survives_the_caller", "An approver that goes away while Armada asks again about changed work leaves one pending proposal", AskAgainSurvivesAsync));
            cases.Add(Case("unreadable_proposal_is_not_named", "A run that may not read the waiting proposal hears only that the landing waits", UnreadableAsync));
            cases.Add(Case("person_and_land_authority_still_land", "retry_landing of a person, and of an employee that holds Land, lands while a proposal waits", PersonLandsAsync));
            cases.Add(Case("duplicate_is_no_failure", "Approving a duplicate while the work lands or after it landed is not a failure", DuplicateAsync));
            cases.Add(Case("duplicate_with_open_pull_request", "Approving a duplicate after the pull request opened runs nothing and is not a failure", DuplicatePullRequestAsync));
            cases.Add(Case("duplicate_that_cannot_land_fails", "Approving a request whose work did not land runs the landing, and one that does not complete is not reported as landed", DuplicateFailsAsync));
            cases.Add(Case("run_outside_a_conversation", "A mission run is told about the proposal of its employee, and another employee's run only that the landing waits", OutsideAsync));
            cases.Add(Case("run_without_a_start", "A mission without a start time is matched by its commit", NoStartAsync));
            cases.Add(Case("concurrent_callers_do_not_leak", "Concurrent calls from two private conversations file one proposal and name it only to the one that filed it", ConcurrentCallersAsync));
            cases.Add(Case("cancelled_wait_frees_the_gate", "A caller that gives up waiting to file does not keep the next one out", CancelledWaitAsync));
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

        private static async Task RetryNamesWaitingAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            RetryLandingCaller caller = await RetryLandingCaller.CreateAsync(s, Wire(s), "owner", token).ConfigureAwait(false);
            await StartRunAsync(s, token).ConfigureAwait(false);
            string before = await HeadAsync(s, token).ConfigureAwait(false);
            string id = await HoldAsync(s, token, caller.Executive.Id).ConfigureAwait(false);
            await LandAsync(s, id, token).ConfigureAwait(false);
            Proposal armada = (await OpenAsync(s, token).ConfigureAwait(false)).Single();

            string answer = await caller.RetryAsync(id).ConfigureAwait(false);
            AssertEqual(armada.Id, (await OpenAsync(s, token).ConfigureAwait(false)).Single().Id, "no second proposal");
            AssertEqual(String.Format(AskActionService.LandingWaitsFormat, armada.Id), answer);
            AssertContains("waiting for the person's approval", answer);
            AssertContains("No retry or polling is needed", answer);
            AssertEqual(before, await HeadAsync(s, token).ConfigureAwait(false), "nothing landed");
            AssertTrue(EffectiveLanding.IsHeld((await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!), "still held");
        }

        private static async Task RetryTwiceAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            RetryLandingCaller caller = await RetryLandingCaller.CreateAsync(s, Wire(s), "owner", token).ConfigureAwait(false);
            await StartRunAsync(s, token).ConfigureAwait(false);
            AssertStartsWith("Proposed as aap_", await caller.RetryAsync(s.Missions[0].Id).ConfigureAwait(false));
            Proposal first = (await OpenAsync(s, token).ConfigureAwait(false)).Single();
            AssertEqual(String.Format(AskActionService.LandingWaitsFormat, first.Id), await caller.RetryAsync(s.Missions[0].Id).ConfigureAwait(false));
            AssertEqual(1, (await OpenAsync(s, token).ConfigureAwait(false)).Count, "one waits");
            AssertEqual(String.Format(AskActionService.ProposedResultFormat, (await NewestAfterAsync(s, caller, s.Missions[1].Id, token).ConfigureAwait(false)).Id), caller.LastAnswer, "another mission is another question");
        }

        private static async Task AnsweredDoNotBlockAsync(CancellationToken token)
        {
            foreach (string how in new[] { "expired", "denied", "completed", "earlier run", "restarted" })
            {
                using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
                RetryLandingCaller caller = await RetryLandingCaller.CreateAsync(s, Wire(s), "owner", token).ConfigureAwait(false);
                await StartRunAsync(s, token).ConfigureAwait(false);
                string id = await HoldAsync(s, token, caller.Executive.Id).ConfigureAwait(false);
                await LandAsync(s, id, token).ConfigureAwait(false);
                Proposal old = (await OpenAsync(s, token).ConfigureAwait(false)).Single();
                if (how == "expired") AssertTrue(await s.Database.Proposals.TryExplainAsync(old.TenantId!, old.Id, null, DateTime.UtcNow.AddMinutes(-1), token).ConfigureAwait(false), how);
                else if (how == "denied") AssertTrue(await s.Database.Proposals.TryTransitionAsync(old.TenantId!, old.Id, ProposalStatusEnum.Pending, ProposalStatusEnum.Rejected, "usr_approver", token).ConfigureAwait(false), how);
                else if (how == "completed") AssertTrue(await s.Database.Proposals.TryTransitionAsync(old.TenantId!, old.Id, ProposalStatusEnum.Pending, ProposalStatusEnum.Executed, "usr_approver", token).ConfigureAwait(false), how);
                else
                {
                    Mission mission = (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
                    mission.StartedUtc = how == "restarted" ? null : DateTime.UtcNow;
                    if (how == "restarted") mission.CommitHash = null;
                    await s.Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
                }

                Proposal asked = await NewestAfterAsync(s, caller, id, token).ConfigureAwait(false);
                AssertTrue(asked.Id != old.Id, how + " does not block");
                AssertEqual(String.Format(AskActionService.ProposedResultFormat, asked.Id), caller.LastAnswer, how);
                AssertEqual(ProposalStatusEnum.Pending, asked.Status, how);
            }
        }

        private static async Task ConcurrentAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            RetryLandingCaller caller = await RetryLandingCaller.CreateAsync(s, Wire(s), "owner", token).ConfigureAwait(false);
            await StartRunAsync(s, token).ConfigureAwait(false);
            string alone = s.Missions[1].Id;
            string[] answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => caller.RetryAsync(alone), token))).ConfigureAwait(false);
            Proposal one = (await OpenAsync(s, token).ConfigureAwait(false)).Single();
            AssertEqual(1, answers.Count(a => a == String.Format(AskActionService.ProposedResultFormat, one.Id)), "one filed it");
            AssertEqual(7, answers.Count(a => a == String.Format(AskActionService.LandingWaitsFormat, one.Id)), "the others are told about it");

            string held = await HoldAsync(s, token, caller.Executive.Id).ConfigureAwait(false);
            Mission stored = (await s.Database.Missions.ReadAsync(held, token).ConfigureAwait(false))!;
            await Task.WhenAll(Enumerable.Range(0, 6).Select(i => Task.Run(async () =>
            {
                if (i == 3) await s.Landing.HeldLandings.HoldAsync(stored, token).ConfigureAwait(false);
                else await caller.RetryAsync(held).ConfigureAwait(false);
            }, token))).ConfigureAwait(false);
            Proposal waits = (await OpenAsync(s, token).ConfigureAwait(false)).Single(p => p.BasisReference == held);
            AssertNotNull(waits.OriginKey, "the one of Armada, with the diff");
        }

        private static async Task ReplacedAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            RetryLandingCaller caller = await RetryLandingCaller.CreateAsync(s, Wire(s), "owner", token).ConfigureAwait(false);
            await StartRunAsync(s, token).ConfigureAwait(false);
            string id = await HoldAsync(s, token, caller.Executive.Id).ConfigureAwait(false);
            Proposal early = await NewestAfterAsync(s, caller, id, token).ConfigureAwait(false);
            await LandAsync(s, id, token).ConfigureAwait(false);
            Proposal waits = (await OpenAsync(s, token).ConfigureAwait(false)).Single();
            AssertTrue(waits.Id != early.Id && waits.OriginKey != null, "the one of Armada");
            early = (await s.Database.Proposals.ReadAsync(early.TenantId!, early.Id, token).ConfigureAwait(false))!;
            AssertEqual(ProposalStatusEnum.Stale, early.Status);
            AssertContains("Armada asks about this landing itself", early.DecisionReason!);
            AssertNull(early.DecidedByUserId, "nobody answered it");
            AssertTrue(EffectiveLanding.IsHeld((await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!), "nothing was released");
        }

        private static async Task ReplacementRecoversAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            AskActionService actions = Wire(s);
            RetryLandingCaller caller = await RetryLandingCaller.CreateAsync(s, actions, "owner", token).ConfigureAwait(false);
            await StartRunAsync(s, token).ConfigureAwait(false);
            string id = await HoldAsync(s, token, caller.Executive.Id).ConfigureAwait(false);
            Proposal early = await NewestAfterAsync(s, caller, id, token).ConfigureAwait(false);
            using CancellationTokenSource interrupted = CancellationTokenSource.CreateLinkedTokenSource(token);
            actions.Conversations.OnProposalCreated = proposal =>
            {
                if (proposal.OriginKey != null) interrupted.Cancel();
            };
            Mission mission = (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
            await AssertThrowsAsync<OperationCanceledException>(() => s.Landing.HeldLandings.HoldAsync(mission, interrupted.Token)).ConfigureAwait(false);
            AssertEqual(2, (await OpenAsync(s, token).ConfigureAwait(false)).Count, "interrupted after storing Armada's replacement");
            mission = (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
            AssertNull(mission.LandingProposedUtc, "filing must be retried");

            Wire(s);
            AssertTrue(await s.Landing.HeldLandings.HoldAsync(mission, token).ConfigureAwait(false), "the reloaded service retries filing");
            mission = (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
            AssertNotNull(mission.LandingProposedUtc, "the retry records successful filing");
            AssertTrue(EffectiveLanding.IsHeld(mission), "nothing was released");
            AssertEqual(1, (await OpenAsync(s, token).ConfigureAwait(false)).Count, "only Armada's replacement may remain pending after recovery");
            early = (await s.Database.Proposals.ReadAsync(early.TenantId!, early.Id, token).ConfigureAwait(false))!;
            AssertEqual(ProposalStatusEnum.Stale, early.Status, "the replaced request is closed durably");
            AssertNull(early.DecidedByUserId, "nobody answered it");
            Proposal waits = (await OpenAsync(s, token).ConfigureAwait(false)).Single();
            AssertNotNull(waits.OriginKey, "the one of Armada waits");
            AssertEqual(String.Format(AskActionService.LandingWaitsFormat, waits.Id), await caller.RetryAsync(id).ConfigureAwait(false), "and a later call names it");
            AssertEqual(2, (await AllAsync(s, token).ConfigureAwait(false)).Count, "the retry filed nothing new");
            AssertEqual(0, (await s.Database.Events.EnumerateByTypeAsync(LandingProposalEvents.ProposedEvent, 10, token).ConfigureAwait(false)).Count, "a proposal filed before announces no new event");
        }

        private static async Task ResumedClosesEveryAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            AskActionService actions = Wire(s);
            RetryLandingCaller caller = await RetryLandingCaller.CreateAsync(s, actions, "owner", token).ConfigureAwait(false);
            await StartRunAsync(s, token).ConfigureAwait(false);
            string id = await HoldAsync(s, token, caller.Executive.Id).ConfigureAwait(false);
            Proposal other = await NewestAfterAsync(s, caller, s.Missions[1].Id, token).ConfigureAwait(false);
            Mission mission = (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
            Proposal earlierRun = await StoreRequestAsync(s, caller, mission, mission.StartedUtc!.Value.AddMinutes(-1), token).ConfigureAwait(false);
            Proposal first = await StoreRequestAsync(s, caller, mission, DateTime.UtcNow.AddSeconds(-2), token).ConfigureAwait(false);
            Proposal second = await StoreRequestAsync(s, caller, mission, DateTime.UtcNow.AddSeconds(-1), token).ConfigureAwait(false);

            using CancellationTokenSource stored = CancellationTokenSource.CreateLinkedTokenSource(token);
            actions.Conversations.OnProposalCreated = _ => stored.Cancel();
            await AssertThrowsAsync<OperationCanceledException>(() => s.Landing.HeldLandings.HoldAsync(mission, stored.Token)).ConfigureAwait(false);
            AssertEqual(5, (await OpenAsync(s, token).ConfigureAwait(false)).Count, "interrupted before any request was closed");

            // The proposal is stored, so the only change announced now is the first request that closes.
            using CancellationTokenSource closing = CancellationTokenSource.CreateLinkedTokenSource(token);
            actions.Conversations.OnUserEvent = (tenantId, userId, name, payload) => closing.Cancel();
            await AssertThrowsAsync<OperationCanceledException>(() => s.Landing.HeldLandings.HoldAsync(mission, closing.Token)).ConfigureAwait(false);
            actions.Conversations.OnUserEvent = null;
            AssertEqual(ProposalStatusEnum.Stale, (await ReadAsync(s, first, token).ConfigureAwait(false)).Status, "one was closed");
            AssertEqual(ProposalStatusEnum.Pending, (await ReadAsync(s, second, token).ConfigureAwait(false)).Status, "interrupted before the next");
            AssertNull((await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!.LandingProposedUtc, "filing must be retried");

            caller.Tool = Wire(s).WrapTool("retry_landing", _ => throw new InvalidOperationException("The landing service lands it."));
            mission = (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
            Task<bool> resumed = Task.Run(() => s.Landing.HeldLandings.HoldAsync(mission, token), token);
            string[] answers = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(() => caller.RetryAsync(id), token))).ConfigureAwait(false);
            AssertTrue(await resumed.ConfigureAwait(false), "still held");
            Proposal waits = (await OpenAsync(s, token).ConfigureAwait(false)).Single(p => p.Id != other.Id && p.Id != earlierRun.Id);
            AssertNotNull(waits.OriginKey, "only the one of Armada waits for this run");
            foreach (string answer in answers) AssertTrue(answer == String.Format(AskActionService.LandingWaitsFormat, waits.Id) || answer == String.Format(AskActionService.LandingWaitsFormat, second.Id), answer);
            AssertEqual(5, (await AllAsync(s, token).ConfigureAwait(false)).Count, "nothing was filed twice");
            AssertEqual(ProposalStatusEnum.Pending, (await ReadAsync(s, other, token).ConfigureAwait(false)).Status, "another mission's request is left alone");
            AssertEqual(ProposalStatusEnum.Pending, (await ReadAsync(s, earlierRun, token).ConfigureAwait(false)).Status, "an earlier run's request is left alone");
            foreach (Proposal request in new[] { first, second })
            {
                Proposal closed = await ReadAsync(s, request, token).ConfigureAwait(false);
                AssertEqual(ProposalStatusEnum.Stale, closed.Status);
                AssertNull(closed.DecidedByUserId, "nobody answered it");
            }

            AssertTrue(EffectiveLanding.IsHeld((await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!), "nothing was released");
        }

        private static async Task ResumedKeepsFreshAsync(CancellationToken token)
        {
            foreach (string how in new[] { "expired", "denied", "completed", "other commit" })
            {
                using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
                RetryLandingCaller caller = await RetryLandingCaller.CreateAsync(s, Wire(s), "owner", token).ConfigureAwait(false);
                await StartRunAsync(s, token).ConfigureAwait(false);
                string id = await HoldAsync(s, token, caller.Executive.Id).ConfigureAwait(false);
                Mission mission = (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
                if (how == "other commit")
                {
                    // Without a start, every run of the mission has the same origin key.
                    mission.StartedUtc = null;
                    await s.Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
                }

                AssertTrue(await s.Landing.HeldLandings.HoldAsync(mission, token).ConfigureAwait(false), how);
                Proposal old = (await OpenAsync(s, token).ConfigureAwait(false)).Single();
                if (how == "expired") AssertTrue(await s.Database.Proposals.TryExplainAsync(old.TenantId!, old.Id, null, DateTime.UtcNow.AddMinutes(-1), token).ConfigureAwait(false), how);
                else if (how == "denied") AssertTrue(await s.Database.Proposals.TryTransitionAsync(old.TenantId!, old.Id, ProposalStatusEnum.Pending, ProposalStatusEnum.Rejected, "usr_approver", token).ConfigureAwait(false), how);
                else if (how == "completed") AssertTrue(await s.Database.Proposals.TryTransitionAsync(old.TenantId!, old.Id, ProposalStatusEnum.Pending, ProposalStatusEnum.Executed, "usr_approver", token).ConfigureAwait(false), how);
                else
                {
                    mission.CommitHash = new string('a', 40);
                    await s.Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
                }

                Proposal fresh = await NewestAfterAsync(s, caller, id, token).ConfigureAwait(false);
                mission = (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
                mission.LandingProposedUtc = null;
                AssertTrue(await s.Landing.HeldLandings.HoldAsync(mission, token).ConfigureAwait(false), how);
                AssertNotNull(mission.LandingProposedUtc, how + ": filing ran again");
                fresh = (await s.Database.Proposals.ReadAsync(fresh.TenantId!, fresh.Id, token).ConfigureAwait(false))!;
                AssertEqual(ProposalStatusEnum.Pending, fresh.Status, how + ": the fresh request still waits");
                AssertEqual(2, (await AllAsync(s, token).ConfigureAwait(false)).Count, how + ": nothing else was filed");
            }
        }

        private static async Task AskAgainSurvivesAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            AskActionService actions = Wire(s);
            RetryLandingCaller caller = await RetryLandingCaller.CreateAsync(s, actions, "owner", token).ConfigureAwait(false);
            await StartRunAsync(s, token).ConfigureAwait(false);
            string id = await HoldAsync(s, token, caller.Executive.Id).ConfigureAwait(false);
            await LandAsync(s, id, token).ConfigureAwait(false);
            Proposal armada = (await OpenAsync(s, token).ConfigureAwait(false)).Single();
            Mission mission = (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
            mission.CommitHash = new string('b', 40);
            await s.Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
            // A duplicate that an Admiral without this check stored.
            await s.Database.Proposals.CreateAsync(new Proposal
            {
                TenantId = armada.TenantId, UserId = caller.Person.UserId, EmployeeId = caller.Executive.Id, ExecutiveId = caller.Executive.Id, ToolName = armada.ToolName, ArgumentsText = armada.ArgumentsText,
                SummaryText = "Land it", BasisKind = armada.BasisKind, BasisReference = armada.BasisReference, BasisValue = mission.CommitHash
            }, token).ConfigureAwait(false);

            bool wentAway = false;
            using CancellationTokenSource gone = CancellationTokenSource.CreateLinkedTokenSource(token);
            actions.Conversations.OnProposalCreated = _ => { wentAway = true; gone.Cancel(); };
            AskProposalDecision decision = await actions.Decisions.ApproveAsync(Person(true), null, armada.Id, null, token: gone.Token).ConfigureAwait(false);
            AssertTrue(wentAway, "the caller went away while Armada asked again");
            AssertEqual("Stale", decision.Code);
            Proposal again = (await OpenAsync(s, token).ConfigureAwait(false)).Single();
            AssertNotNull(again.OriginKey, "the one of Armada");
            AssertEqual(mission.CommitHash, again.BasisValue, "about the work as it is");
        }

        private static async Task UnreadableAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            AskActionService actions = Wire(s);
            RetryLandingCaller first = await RetryLandingCaller.CreateAsync(s, actions, "first", token).ConfigureAwait(false);
            RetryLandingCaller second = await RetryLandingCaller.CreateAsync(s, actions, "second", token).ConfigureAwait(false);
            await StartRunAsync(s, token).ConfigureAwait(false);
            string id = s.Missions[0].Id;
            Proposal hidden = await NewestAfterAsync(s, first, id, token).ConfigureAwait(false);

            AssertEqual(AskActionService.LandingWaitsText, await second.RetryAsync(id).ConfigureAwait(false), "in the private conversation of somebody else");
            AssertFalse(second.LastAnswer.Contains("aap_", StringComparison.Ordinal), "no id");
            second.Employee = first.Executive;
            AssertEqual(AskActionService.LandingWaitsText, await second.RetryAsync(id).ConfigureAwait(false), "also when the same employee asks for another person");
            await s.Database.Tenants.CreateAsync(new TenantMetadata("elsewhere") { Id = "ten_elsewhere" }, token).ConfigureAwait(false);
            string foreign = await RetryLandingCaller.CallAsync(first.Tool, new AuthContext { IsAuthenticated = true, TenantId = "ten_elsewhere", UserId = first.Person.UserId, TurnId = "trn_elsewhere", EmployeeId = first.Executive.Id }, id).ConfigureAwait(false);
            AssertEqual(AskActionService.LandingWaitsText, foreign, "in another tenant");
            AssertEqual(hidden.Id, (await OpenAsync(s, token).ConfigureAwait(false)).Single().Id, "and no second proposal");
            AssertContains(hidden.Id, await first.RetryAsync(id).ConfigureAwait(false), "who asked reads it");
        }

        private static async Task PersonLandsAsync(CancellationToken token)
        {
            foreach (bool isPerson in new[] { true, false })
            {
                using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
                AskActionService actions = Wire(s);
                RetryLandingCaller caller = await RetryLandingCaller.CreateAsync(s, actions, "owner", token).ConfigureAwait(false);
                WrapRealTool(s, actions, caller);
                await StartRunAsync(s, token).ConfigureAwait(false);
                string id = await HoldAsync(s, token, caller.Executive.Id).ConfigureAwait(false);
                await LandAsync(s, id, token).ConfigureAwait(false);
                AssertEqual(1, (await OpenAsync(s, token).ConfigureAwait(false)).Count, "a proposal waits");
                string before = await HeadAsync(s, token).ConfigureAwait(false);
                string answer;
                if (isPerson) answer = await RetryLandingCaller.CallAsync(caller.Tool, caller.Person, id).ConfigureAwait(false);
                else
                {
                    AuthorityItem land = new AuthorityItem { TenantId = Armada.Core.Constants.DefaultTenantId, EmployeeId = caller.Executive.Id, Kind = AuthorityKindEnum.Land, GrantedByUserId = caller.Person.UserId };
                    land.Scopes.Add(new AuthorityScope(AuthorityScopeKindEnum.Vessel, "*"));
                    await s.Database.AuthorityItems.CreateAsync(land, token).ConfigureAwait(false);
                    answer = await caller.RetryAsync(id).ConfigureAwait(false);
                }

                Mission landed = (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Complete, landed.Status, (isPerson ? "person: " : "Land: ") + answer);
                AssertTrue(before != await HeadAsync(s, token).ConfigureAwait(false), "it is on origin");
                AssertEqual(isPerson ? caller.Person.UserId : caller.Executive.Id, landed.LandingReleasedBy);
            }
        }

        private static async Task DuplicateAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            AskActionService actions = Wire(s);
            RetryLandingCaller caller = await RetryLandingCaller.CreateAsync(s, actions, "owner", token).ConfigureAwait(false);
            LandingService landing = WrapRealTool(s, actions, caller);
            await StartRunAsync(s, token).ConfigureAwait(false);
            string id = await HoldAsync(s, token, caller.Executive.Id).ConfigureAwait(false);
            await LandAsync(s, id, token).ConfigureAwait(false);
            Proposal armada = (await OpenAsync(s, token).ConfigureAwait(false)).Single();
            List<Proposal> duplicates = new List<Proposal>();
            for (int i = 0; i < 2; i++)
            {
                // A duplicate that an Admiral without this check stored.
                duplicates.Add(await s.Database.Proposals.CreateAsync(new Proposal
                {
                    TenantId = armada.TenantId, UserId = caller.Person.UserId, EmployeeId = caller.Executive.Id, ExecutiveId = caller.Executive.Id, ToolName = armada.ToolName, ArgumentsText = armada.ArgumentsText,
                    SummaryText = "Land it", BasisKind = armada.BasisKind, BasisReference = armada.BasisReference, BasisValue = armada.BasisValue
                }, token).ConfigureAwait(false));
            }

            bool isRunning = true;
            landing.IsHandlerLanding = _ => isRunning;
            AskProposalDecision during = await actions.Decisions.ApproveAsync(Person(true), null, duplicates[0].Id, null, token: token).ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Executed, during.Proposal!.Status, during.Proposal.ErrorText ?? "while it lands");
            AssertEqual(LandingService.InProgressText, during.Proposal.ResultText);
            AssertTrue(EffectiveLanding.IsHeld((await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!), "it released nothing");
            isRunning = false;
            AskProposalDecision released = await actions.Decisions.ApproveAsync(Person(true), null, armada.Id, null, token: token).ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Executed, released.Proposal!.Status, released.Proposal.ErrorText ?? "landed");
            string head = await HeadAsync(s, token).ConfigureAwait(false);
            AskProposalDecision after = await actions.Decisions.ApproveAsync(Person(true), null, duplicates[1].Id, null, token: token).ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Executed, after.Proposal!.Status, after.Message ?? after.Proposal.ErrorText ?? "after it landed");
            AssertContains("already complete", after.Proposal.ResultText!);
            AssertEqual(head, await HeadAsync(s, token).ConfigureAwait(false), "landed once");
        }

        private static async Task DuplicatePullRequestAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            AskActionService actions = Wire(s);
            RetryLandingCaller caller = await RetryLandingCaller.CreateAsync(s, actions, "owner", token).ConfigureAwait(false);
            LandingService landing = WrapRealTool(s, actions, caller);
            int landings = 0;
            landing.OnPerformLanding = (_, _) => { Interlocked.Increment(ref landings); return Task.CompletedTask; };
            await StartRunAsync(s, token).ConfigureAwait(false);
            string id = await HoldAsync(s, token, caller.Executive.Id).ConfigureAwait(false);
            Proposal duplicate = await NewestAfterAsync(s, caller, id, token).ConfigureAwait(false);
            Mission mission = (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
            mission.Status = MissionStatusEnum.PullRequestOpen;
            await s.Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);

            AskProposalDecision decision = await actions.Decisions.ApproveAsync(Person(true), null, duplicate.Id, null, token: token).ConfigureAwait(false);
            AssertEqual(ProposalStatusEnum.Executed, decision.Proposal!.Status, decision.Message ?? decision.Proposal.ErrorText ?? "");
            AssertContains("pull request of this mission is already open", decision.Proposal.ResultText!);
            AssertEqual(0, landings, "nothing ran");
            AssertTrue(EffectiveLanding.IsHeld((await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!), "it released nothing");
        }

        private static async Task DuplicateFailsAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            AskActionService actions = Wire(s);
            RetryLandingCaller caller = await RetryLandingCaller.CreateAsync(s, actions, "owner", token).ConfigureAwait(false);
            LandingService landing = WrapRealTool(s, actions, caller);
            int landings = 0;
            landing.OnPerformLanding = (_, _) => { Interlocked.Increment(ref landings); return Task.CompletedTask; };
            await StartRunAsync(s, token).ConfigureAwait(false);
            string id = await HoldAsync(s, token, caller.Executive.Id).ConfigureAwait(false);
            string before = await HeadAsync(s, token).ConfigureAwait(false);
            Proposal asked = await NewestAfterAsync(s, caller, id, token).ConfigureAwait(false);
            AskProposalDecision decision = await actions.Decisions.ApproveAsync(Person(true), null, asked.Id, null, token: token).ConfigureAwait(false);
            AssertEqual(1, landings, "the landing was tried");
            AssertContains("Landing retry did not complete", decision.Proposal!.ResultText!, "the approver reads that it did not land");

            string other = s.Missions[1].Id;
            await s.Database.DispatchTerms.ApplyToMissionAsync(other, new DispatchTerms { RequestedByEmployeeId = caller.Executive.Id, LandingHeld = true }, token).ConfigureAwait(false);
            await s.Landing.HeldLandings.HoldAsync((await s.Database.Missions.ReadAsync(other, token).ConfigureAwait(false))!, token).ConfigureAwait(false);
            Proposal armada = (await OpenAsync(s, token).ConfigureAwait(false)).Single();
            AssertEqual(other, armada.BasisReference);
            decision = await actions.Decisions.ApproveAsync(Person(true), null, armada.Id, null, token: token).ConfigureAwait(false);
            AssertEqual(2, landings, "the landing Armada asked about was tried");
            AssertEqual(ProposalStatusEnum.Failed, decision.Proposal!.Status, "a landing that did not happen is not shown as done");
            AssertEqual(before, await HeadAsync(s, token).ConfigureAwait(false), "nothing landed");
        }

        private static async Task OutsideAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            AskActionService actions = Wire(s);
            RetryLandingCaller first = await RetryLandingCaller.CreateAsync(s, actions, "first", token).ConfigureAwait(false);
            RetryLandingCaller second = await RetryLandingCaller.CreateAsync(s, actions, "second", token).ConfigureAwait(false);
            await StartRunAsync(s, token).ConfigureAwait(false);
            string id = await HoldAsync(s, token, first.Executive.Id).ConfigureAwait(false);
            await LandAsync(s, id, token).ConfigureAwait(false);
            Proposal armada = (await OpenAsync(s, token).ConfigureAwait(false)).Single();
            AssertEqual("", armada.ConversationId, "it is in no conversation");

            AssertEqual(String.Format(AskActionService.LandingWaitsFormat, armada.Id), await RetryLandingCaller.CallAsync(first.Tool, OutsideRun(first, s.Missions[1].Id), id).ConfigureAwait(false), "its own employee");
            AssertEqual(AskActionService.LandingWaitsText, await RetryLandingCaller.CallAsync(second.Tool, OutsideRun(second, s.Missions[1].Id), id).ConfigureAwait(false), "another employee for another person");
            AssertEqual(AskActionService.LandingWaitsText, await second.RetryAsync(id).ConfigureAwait(false), "and from a conversation");
            AssertEqual(armada.Id, (await OpenAsync(s, token).ConfigureAwait(false)).Single().Id, "no second proposal");
        }

        private static async Task NoStartAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            RetryLandingCaller caller = await RetryLandingCaller.CreateAsync(s, Wire(s), "owner", token).ConfigureAwait(false);
            await StartRunAsync(s, token).ConfigureAwait(false);
            string id = s.Missions[0].Id;
            Mission mission = (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
            mission.StartedUtc = null;
            await s.Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
            Proposal first = await NewestAfterAsync(s, caller, id, token).ConfigureAwait(false);
            AssertEqual(String.Format(AskActionService.LandingWaitsFormat, first.Id), await caller.RetryAsync(id).ConfigureAwait(false), "the same commit");

            mission = (await s.Database.Missions.ReadAsync(id, token).ConfigureAwait(false))!;
            mission.CommitHash = new string('a', 40);
            await s.Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
            Proposal next = await NewestAfterAsync(s, caller, id, token).ConfigureAwait(false);
            AssertEqual(String.Format(AskActionService.ProposedResultFormat, next.Id), caller.LastAnswer, "another commit is another question");
        }

        private static async Task ConcurrentCallersAsync(CancellationToken token)
        {
            using LandingScenario s = await LandingScenario.CreateAsync(LandingModeEnum.MergeAndPush, token: token).ConfigureAwait(false);
            AskActionService actions = Wire(s);
            RetryLandingCaller first = await RetryLandingCaller.CreateAsync(s, actions, "first", token).ConfigureAwait(false);
            RetryLandingCaller second = await RetryLandingCaller.CreateAsync(s, actions, "second", token).ConfigureAwait(false);
            await StartRunAsync(s, token).ConfigureAwait(false);
            string id = s.Missions[0].Id;
            string[] answers = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => Task.Run(() => (i % 2 == 0 ? first : second).RetryAsync(id), token))).ConfigureAwait(false);
            Proposal one = (await OpenAsync(s, token).ConfigureAwait(false)).Single();
            AssertEqual(1, answers.Count(a => a == String.Format(AskActionService.ProposedResultFormat, one.Id)), "one filed it");
            int owner = one.UserId == first.Person.UserId ? 0 : 1;
            for (int i = 0; i < answers.Length; i++)
            {
                if (i % 2 == owner) AssertContains(one.Id, answers[i]);
                else AssertEqual(AskActionService.LandingWaitsText, answers[i], "the other person's run");
            }
        }

        private static async Task CancelledWaitAsync(CancellationToken token)
        {
            string missionId = "msn_gate_" + Guid.NewGuid().ToString("N");
            using CancellationTokenSource gone = CancellationTokenSource.CreateLinkedTokenSource(token);
            IDisposable held = await PendingLandingApprovals.EnterAsync(missionId, token).ConfigureAwait(false);
            Task<IDisposable> waits = PendingLandingApprovals.EnterAsync(missionId, gone.Token);
            AssertFalse(waits.IsCompleted, "one at a time");
            gone.Cancel();
            await AssertThrowsAsync<OperationCanceledException>(() => waits).ConfigureAwait(false);
            held.Dispose();
            using (await PendingLandingApprovals.EnterAsync(missionId, token).WaitAsync(TimeSpan.FromSeconds(30), token).ConfigureAwait(false))
            {
                Task<IDisposable> next = PendingLandingApprovals.EnterAsync(missionId, token);
                AssertFalse(next.IsCompleted, "the cancelled wait gave no extra place");
                _ = next.ContinueWith(t => t.Result.Dispose(), token, TaskContinuationOptions.OnlyOnRanToCompletion, TaskScheduler.Default);
            }

            await AssertThrowsAsync<ArgumentNullException>(() => PendingLandingApprovals.EnterAsync("", token)).ConfigureAwait(false);
        }

        // A request about the mission as an Admiral that did not look for a waiting one stored it.
        private static async Task<Proposal> StoreRequestAsync(LandingScenario s, RetryLandingCaller caller, Mission mission, DateTime createdUtc, CancellationToken token)
        {
            return await s.Database.Proposals.CreateAsync(new Proposal
            {
                TenantId = mission.TenantId, UserId = caller.Person.UserId, EmployeeId = caller.Executive.Id, ExecutiveId = caller.Executive.Id, ToolName = "retry_landing",
                ArgumentsText = JsonSerializer.Serialize(new { missionId = mission.Id }), SummaryText = "Land it", BasisKind = ProposalBasisEnum.BranchHead, BasisReference = mission.Id, BasisValue = mission.CommitHash,
                CreatedUtc = createdUtc
            }, token).ConfigureAwait(false);
        }

        private static async Task<Proposal> ReadAsync(LandingScenario s, Proposal proposal, CancellationToken token)
        {
            return (await s.Database.Proposals.ReadAsync(proposal.TenantId!, proposal.Id, token).ConfigureAwait(false))!;
        }

        // A mission run of the executive, which has no conversation.
        private static AuthContext OutsideRun(RetryLandingCaller caller, string missionId)
        {
            AuthContext run = AuthContext.Authenticated(caller.Person.TenantId!, caller.Person.UserId!, false, true, "RunToken");
            run.EmployeeId = caller.Executive.Id;
            run.MissionId = missionId;
            return run;
        }

        // The run began before any proposal about it, and its work belongs to the tenant of its callers.
        private static async Task StartRunAsync(LandingScenario s, CancellationToken token)
        {
            foreach (Mission listed in s.Missions.Take(2))
            {
                Mission mission = (await s.Database.Missions.ReadAsync(listed.Id, token).ConfigureAwait(false))!;
                Vessel vessel = (await s.Database.Vessels.ReadAsync(mission.VesselId!, token).ConfigureAwait(false))!;
                vessel.TenantId = Armada.Core.Constants.DefaultTenantId;
                await s.Database.Vessels.UpdateAsync(vessel, token).ConfigureAwait(false);
                mission.TenantId = Armada.Core.Constants.DefaultTenantId;
                mission.StartedUtc = DateTime.UtcNow.AddMinutes(-5);
                mission.CommitHash = (await SharedCloneGitFixture.RunGitAsync(s.Docks[s.Missions.IndexOf(listed)].WorktreePath!, token, "rev-parse", "HEAD").ConfigureAwait(false)).Trim();
                await s.Database.Missions.UpdateAsync(mission, token).ConfigureAwait(false);
            }
        }

        // The tool as the Admiral registers it, on the same landing service that approvals use.
        private static LandingService WrapRealTool(LandingScenario s, AskActionService actions, RetryLandingCaller caller)
        {
            LandingService landing = (LandingService)actions.Decisions.Landing!;
            DockService docks = new DockService(BlackBoxTestKit.Logging(), s.Database, s.Settings, s.GitService);
            CaptainService captains = new CaptainService(BlackBoxTestKit.Logging(), s.Database, s.Settings, s.GitService, docks);
            MissionService missions = new MissionService(BlackBoxTestKit.Logging(), s.Database, s.Settings, docks, captains);
            AdmiralService admiral = new AdmiralService(BlackBoxTestKit.Logging(), s.Database, s.Settings, captains, missions, new VoyageService(BlackBoxTestKit.Logging(), s.Database), docks);
            McpMissionTools.Register((name, description, schema, handler) =>
            {
                if (name == "retry_landing") caller.Tool = actions.WrapTool(name, handler);
            }, s.Database, admiral, s.Settings, s.GitService, landing);
            return landing;
        }

        private static async Task<Proposal> NewestAfterAsync(LandingScenario s, RetryLandingCaller caller, string missionId, CancellationToken token)
        {
            HashSet<string> before = (await AllAsync(s, token).ConfigureAwait(false)).Select(p => p.Id).ToHashSet();
            await caller.RetryAsync(missionId).ConfigureAwait(false);
            return (await AllAsync(s, token).ConfigureAwait(false)).Single(p => !before.Contains(p.Id));
        }

        private static async Task<List<Proposal>> AllAsync(LandingScenario s, CancellationToken token)
        {
            return (await s.Database.Proposals.EnumerateAsync(new ProposalQuery(), token).ConfigureAwait(false)).Objects;
        }

        private static async Task<List<Proposal>> OpenAsync(LandingScenario s, CancellationToken token)
        {
            return (await s.Database.Proposals.EnumerateAsync(new ProposalQuery { Status = ProposalStatusEnum.Pending }, token).ConfigureAwait(false)).Objects;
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

        private static async Task<string> HoldAsync(LandingScenario s, CancellationToken token, string employeeId = "emp_test")
        {
            string id = s.Missions[0].Id;
            await s.Database.DispatchTerms.ApplyToMissionAsync(id, new DispatchTerms { RequestedByEmployeeId = employeeId, LandingHeld = true }, token).ConfigureAwait(false);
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
