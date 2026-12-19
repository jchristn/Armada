namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;
    using Armada.Server.Ask;
    using Armada.Server.Mcp;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Ask Armada approval gate: read-only tools run on a conversation-scoped call; state-changing tools become proposals
    /// (handler not invoked); auto-approve executes and records; approve executes through the registered MCP handler
    /// under the approving user's ambient context; reject, expiry, compare-and-set under concurrent approvals; non-thread
    /// calls pass through; work linking and follow-up turns.
    /// </summary>
    public sealed class AskApprovalGateSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.AskApprovalGate";
        private const string DispatchArgs = "{\"title\":\"Fix flaky test\",\"vesselId\":\"vsl_demo\",\"missions\":[{\"title\":\"Fix it\",\"description\":\"d\"}]}";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("policy_allowlist", "The read-only allowlist contains readers and nothing that changes state", TestTags.Positive, () =>
            {
                foreach (string tool in new[] { "enumerate", "status", "voyage_status", "mission_status", "fleet_action_run_status", "vessel_health", "get_vessel", "get_mission_log", "list_objectives" })
                    AssertTrue(AskToolPolicy.IsReadOnly(tool), tool + " is read-only");
                foreach (string tool in new[] { "dispatch", "cancel_voyage", "delete_vessel", "run_fleet_action", "evaluate_vessel_health", "stop_server", "restore", "update_vessel", "file_finding", "unknown_future_tool" })
                    AssertFalse(AskToolPolicy.IsReadOnly(tool), tool + " is gated");
                AssertTrue(AskToolPolicy.IsReadOnly("mcp__armada__enumerate"), "Claude prefix ignored");
                foreach (string retired in new[] { "inbox", "list_cli_permission_rules", "list_cli_permission_requests" })
                    AssertFalse(AskToolPolicy.IsReadOnly(retired), retired + " is retired and no longer on the read-only list");
                AssertFalse(AskToolPolicy.ReadOnlyTools.Any(t => t.StartsWith("delete_") || t.StartsWith("create_") || t.StartsWith("update_") || t.StartsWith("cancel_")), "no writers on the list");
                return Task.CompletedTask;
            }));

            cases.Add(CaseAsync("ask_management_tools_in_a_conversation", "In a conversation a captain may read conversations but never approve its own proposals or change conversations", TestTags.Negative, () =>
            {
                foreach (string tool in new[] { "enumerate", "get_conversation", "get_lineage" })
                {
                    AssertTrue(AskToolPolicy.IsReadOnly(tool), tool + " is read-only");
                    AssertFalse(AskToolPolicy.IsThreadForbidden(tool), tool + " is allowed");
                }

                foreach (string tool in new[] { "approve_proposal", "reject_proposal", "send_conversation_message", "cancel_turn", "run_conversation_action", "create_conversation", "update_conversation", "delete_conversation", "summarize_conversation", "mark_conversation_read" })
                {
                    AssertFalse(AskToolPolicy.IsReadOnly(tool), tool + " is not read-only");
                    AssertTrue(AskToolPolicy.IsThreadForbidden("mcp__armada__" + tool), tool + " is refused in a conversation");
                }

                return Task.CompletedTask;
            }));

            cases.Add(CaseAsync("read_only_tool_runs", "A read-only tool runs normally on a conversation-scoped call", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_ro");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);

                object result = await h.CallAsync("enumerate", "{\"entityType\":\"voyage\"}", owner, thread.Id).ConfigureAwait(false);
                AssertFalse(result is string, "real result returned");
                AssertEqual(1, h.Invocations.Count(i => i.ToolName == "enumerate"), "handler invoked");
                AssertEqual(0, (await h.Db.Driver.Proposals.EnumerateByConversationAsync(Constants.DefaultTenantId, thread.Id, null).ConfigureAwait(false)).Count, "no proposal");
            }));

            cases.Add(CaseAsync("proposal_summary_names_the_vessel", "A dispatch proposal summary shows the vessel name, not its id", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_named");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);
                Vessel vessel = new Vessel { TenantId = thread.TenantId, Name = "gateway", RepoUrl = "https://example.com/gateway.git" };
                vessel = await h.Db.Driver.Vessels.CreateAsync(vessel).ConfigureAwait(false);

                string args = "{\"title\":\"Fix login\",\"vesselId\":\"" + vessel.Id + "\",\"missions\":[{\"title\":\"Fix it\",\"description\":\"d\"}]}";
                await h.CallAsync("dispatch", args, owner, thread.Id).ConfigureAwait(false);

                List<Proposal> proposals = await h.Db.Driver.Proposals.EnumerateByConversationAsync(Constants.DefaultTenantId, thread.Id, null).ConfigureAwait(false);
                AssertEqual(1, proposals.Count, "one proposal");
                AssertContains("Dispatch voyage \"Fix login\" to vessel gateway with 1 mission(s)", proposals[0].SummaryText);
                AssertFalse(proposals[0].SummaryText.Contains(vessel.Id, StringComparison.Ordinal), "no vessel id in the summary");
            }));

            cases.Add(CaseAsync("mutating_tool_becomes_proposal", "A state-changing tool becomes a pending proposal and is not executed", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_prop");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);

                object result = await h.CallAsync("dispatch", DispatchArgs, owner, thread.Id).ConfigureAwait(false);
                AssertTrue(result is string, "text returned to the captain");
                string text = (string)result;
                AssertContains("Proposed as aap_", text);
                AssertContains("Do not retry", text);
                AssertEqual(0, h.Invocations.Count(i => i.ToolName == "dispatch"), "handler not invoked");

                List<Proposal> proposals = await h.Db.Driver.Proposals.EnumerateByConversationAsync(Constants.DefaultTenantId, thread.Id, null).ConfigureAwait(false);
                AssertEqual(1, proposals.Count, "one proposal");
                Proposal proposal = proposals[0];
                AssertEqual(ProposalStatusEnum.Pending, proposal.Status);
                AssertEqual(ProposalSourceEnum.Captain, proposal.Source);
                AssertEqual("dispatch", proposal.ToolName);
                VoyageDispatchArgs proposedArgs = JsonHelper.Deserialize<VoyageDispatchArgs>(proposal.ArgumentsText);
                AssertEqual("Fix flaky test", proposedArgs.Title, "proposed title");
                AssertEqual("vsl_demo", proposedArgs.VesselId, "proposed vessel");
                AssertEqual(1, proposedArgs.Missions.Count, "proposed missions");
                AssertContains("Dispatch voyage \"Fix flaky test\" to vessel vsl_demo with 1 mission(s)", proposal.SummaryText);
                AssertContains(proposal.Id, text);
                AssertNotNull(proposal.MessageId, "confirm card message");

                ConversationMessage? card = await h.Db.Driver.ConversationMessages.ReadAsync(Constants.DefaultTenantId, proposal.MessageId!).ConfigureAwait(false);
                AssertEqual(ConversationMessageKindEnum.ActionProposal, card!.Kind);
                AssertEqual(proposal.Id, card.ProposalId);
                AssertTrue(h.EventsFor("usr_prop", "proposal.changed").Any(), "proposal.changed sent");

                ConversationDetail detail = (await h.Threads.GetConversationDetailAsync(owner, thread.Id).ConfigureAwait(false))!;
                AssertEqual(1L, detail.PendingProposalCount, "pending counted in detail");
                EnumerationResult<Proposal> pendingPage = (await h.Threads.EnumerateProposalsAsync(owner, thread.Id, new EnumerationQuery { Status = "Pending" }).ConfigureAwait(false))!;
                AssertEqual(proposal.Id, pendingPage.Objects.Single().Id, "pending proposal read from its page");
            }));

            cases.Add(CaseAsync("covered_act_runs_at_once", "An act the executive holds the authority for runs at once, is tracked, and makes no proposal", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = await h.CreatePersonAsync("covered").ConfigureAwait(false);
                Employee executive = await h.CreateExecutiveAsync(owner).ConfigureAwait(false);
                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { EmployeeId = executive.Id }).ConfigureAwait(false);
                await h.GrantDispatchAsync(thread.EmployeeId!, owner).ConfigureAwait(false);

                object result = await h.CallAsync("dispatch", DispatchArgs, owner, thread.Id, thread.EmployeeId).ConfigureAwait(false);
                AssertFalse(result is string, "the real result goes back to the captain");
                AssertEqual(1, h.Invocations.Count(i => i.ToolName == "dispatch"), "handler invoked once");
                AssertEqual(thread.Id, h.Invocations.Single(i => i.ToolName == "dispatch").Claims["conversationId"], "runs as the executive, not as its person");
                AssertEqual(0, (await h.Db.Driver.Proposals.EnumerateByConversationAsync(Constants.DefaultTenantId, thread.Id, null).ConfigureAwait(false)).Count, "nobody is asked");

                ConversationMessagePage page = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!;
                ConversationMessage resultMessage = page.Messages.Single(m => m.Kind == ConversationMessageKindEnum.ActionResult);
                AssertNotNull(resultMessage.TrackedWorkId, "created voyage is tracked");

                object other = await h.CallAsync("delete_vessel", "{\"vesselId\":\"vsl_x\"}", owner, thread.Id, thread.EmployeeId).ConfigureAwait(false);
                AssertStartsWith("Proposed as aap_", (string)other, "an act of another kind is proposed");
            }));

            cases.Add(CaseAsync("approve_executes_via_handler", "Approve executes through the registered handler as the approving user", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_appr");
                Captain captain = await h.Db.Driver.Captains.CreateAsync(new Captain("approver-captain") { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false);
                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
                await h.CallAsync("dispatch", DispatchArgs, owner, thread.Id).ConfigureAwait(false);
                Proposal pending = (await h.Db.Driver.Proposals.EnumerateByConversationAsync(Constants.DefaultTenantId, thread.Id, null).ConfigureAwait(false)).Single();

                AskProposalDecision decision = await h.Actions.ApproveAsync(owner, thread.Id, pending.Id).ConfigureAwait(false);
                AssertEqual(200, decision.StatusCode, "approved");
                AssertEqual(ProposalStatusEnum.Executed, decision.Proposal!.Status);
                AssertNotNull(decision.Proposal.ExecutedUtc, "executed time");
                AssertEqual("usr_appr", decision.Proposal.DecidedByUserId);

                AskToolInvocation invocation = h.Invocations.Single(i => i.ToolName == "dispatch");
                AssertEqual(DispatchArgs, invocation.ArgumentsJson, "exact proposed arguments");
                AssertEqual("usr_appr", invocation.Claims["userId"], "runs as the approving user");
                AssertEqual(Constants.DefaultTenantId, invocation.Claims["tenantId"], "in the user's tenant");
                AssertFalse(invocation.Claims.ContainsKey("conversationId"), "in-process execution is not gated again");

                ConversationMessagePage page = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!;
                AssertTrue(page.Messages.Any(m => m.Kind == ConversationMessageKindEnum.ActionResult && m.ProposalId == pending.Id && m.TrackedWorkId != null), "ActionResult linked to tracked work");

                bool followedUp = await AskTestHarness.WaitUntilAsync(() =>
                {
                    lock (h.Runner.Calls) return Task.FromResult(h.Runner.Calls.Any(c => c.Prompt.Contains("The user approved " + pending.Id)));
                }).ConfigureAwait(false);
                AssertTrue(followedUp, "follow-up captain turn started with the approval outcome");

                AskProposalDecision again = await h.Actions.ApproveAsync(owner, thread.Id, pending.Id).ConfigureAwait(false);
                AssertEqual(409, again.StatusCode, "second approval is a conflict");
                AssertEqual(1, h.Invocations.Count(i => i.ToolName == "dispatch"), "still executed once");
            }));

            cases.Add(CaseAsync("concurrent_approvals_execute_once", "Concurrent approvals execute the tool exactly once", TestTags.Reliability, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_race");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);
                await h.CallAsync("cancel_voyage", "{\"voyageId\":\"vyg_x\"}", owner, thread.Id).ConfigureAwait(false);
                Proposal pending = (await h.Db.Driver.Proposals.EnumerateByConversationAsync(Constants.DefaultTenantId, thread.Id, null).ConfigureAwait(false)).Single();

                AskProposalDecision[] decisions = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Task.Run(() => h.Actions.ApproveAsync(owner, thread.Id, pending.Id)))).ConfigureAwait(false);
                AssertEqual(1, decisions.Count(d => d.StatusCode == 200), "one winner");
                AssertEqual(5, decisions.Count(d => d.StatusCode == 409), "the rest conflict");
                AssertEqual(1, h.Invocations.Count(i => i.ToolName == "cancel_voyage"), "executed once");
            }));

            cases.Add(CaseAsync("reject_never_executes", "Reject marks the proposal Rejected and never executes it", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_rej");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);
                await h.CallAsync("dispatch", DispatchArgs, owner, thread.Id).ConfigureAwait(false);
                Proposal pending = (await h.Db.Driver.Proposals.EnumerateByConversationAsync(Constants.DefaultTenantId, thread.Id, null).ConfigureAwait(false)).Single();

                AssertEqual(404, (await h.Actions.RejectAsync(AskTestHarness.User("usr_intruder"), thread.Id, pending.Id).ConfigureAwait(false)).StatusCode, "another user cannot reject");
                AskProposalDecision decision = await h.Actions.RejectAsync(owner, thread.Id, pending.Id).ConfigureAwait(false);
                AssertEqual(200, decision.StatusCode);
                AssertEqual(ProposalStatusEnum.Rejected, decision.Proposal!.Status);
                AssertNull(decision.Proposal.ExpiresUtc, "decided proposals do not expire");
                AssertEqual(409, (await h.Actions.ApproveAsync(owner, thread.Id, pending.Id).ConfigureAwait(false)).StatusCode, "cannot approve after reject");
                AssertEqual(0, h.Invocations.Count(i => i.ToolName == "dispatch"), "never executed");
            }));

            cases.Add(CaseAsync("deadline", "An offer with a deadline lapses and can no longer be approved; one without waits for ever", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_exp");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);

                Proposal old = new Proposal { ToolName = "dispatch", ArgumentsText = DispatchArgs, SummaryText = "old", ExpiresUtc = DateTime.UtcNow.AddMinutes(-5) };
                old = await h.Threads.CreateProposalAsync(thread, old, true).ConfigureAwait(false);
                Proposal fresh = await h.Threads.CreateProposalAsync(thread, new Proposal { ToolName = "dispatch", ArgumentsText = DispatchArgs, SummaryText = "fresh", CreatedUtc = DateTime.UtcNow.AddDays(-400) }, true).ConfigureAwait(false);
                Proposal approvedLate = new Proposal { ToolName = "dispatch", ArgumentsText = DispatchArgs, SummaryText = "late", ExpiresUtc = DateTime.UtcNow.AddMinutes(-3) };
                approvedLate = await h.Threads.CreateProposalAsync(thread, approvedLate, true).ConfigureAwait(false);

                AskProposalDecision late = await h.Actions.ApproveAsync(owner, thread.Id, approvedLate.Id).ConfigureAwait(false);
                AssertEqual(409, late.StatusCode, "approving an expired proposal conflicts");
                AssertEqual(ProposalStatusEnum.Expired, late.Proposal!.Status, "and marks it Expired");

                int expired = await h.Actions.Decisions.LapseDueAsync().ConfigureAwait(false);
                AssertEqual(1, expired, "the sweep closes the remaining old one");
                AssertEqual(ProposalStatusEnum.Expired, (await h.Db.Driver.Proposals.ReadAsync(Constants.DefaultTenantId, old.Id).ConfigureAwait(false))!.Status);
                AssertEqual(ProposalStatusEnum.Pending, (await h.Db.Driver.Proposals.ReadAsync(Constants.DefaultTenantId, fresh.Id).ConfigureAwait(false))!.Status, "fresh stays pending");
                AssertEqual(0, h.Invocations.Count, "nothing executed");
            }));

            cases.Add(CaseAsync("interrupted_act_settles", "An act that was approved and never finished fails at the next start, so nothing waits for it for ever", TestTags.Negative, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                Conversation thread = await h.Threads.CreateConversationAsync(AskTestHarness.User("usr_cut"), null).ConfigureAwait(false);
                Proposal cut = new Proposal { ToolName = "dispatch", ArgumentsText = DispatchArgs, SummaryText = "cut", Status = ProposalStatusEnum.Approved, DecidedUtc = DateTime.UtcNow.AddMinutes(-5) };
                cut = await h.Threads.CreateProposalAsync(thread, cut, false).ConfigureAwait(false);
                Proposal runs = new Proposal { ToolName = "dispatch", ArgumentsText = DispatchArgs, SummaryText = "runs", Status = ProposalStatusEnum.Approved, DecidedUtc = DateTime.UtcNow.AddMinutes(5) };
                runs = await h.Threads.CreateProposalAsync(thread, runs, false).ConfigureAwait(false);

                await h.Actions.Decisions.LapseDueAsync().ConfigureAwait(false);
                Proposal? settled = await h.Db.Driver.Proposals.ReadAsync(Constants.DefaultTenantId, cut.Id).ConfigureAwait(false);
                AssertEqual(ProposalStatusEnum.Failed, settled!.Status, "approved before this process started");
                AssertContains("not known", settled.ErrorText ?? "");
                AssertEqual(ProposalStatusEnum.Approved, (await h.Db.Driver.Proposals.ReadAsync(Constants.DefaultTenantId, runs.Id).ConfigureAwait(false))!.Status, "one that runs now is left alone");
                AssertEqual(0, h.Invocations.Count, "nothing ran twice");
            }));

            cases.Add(CaseAsync("caller_leaves_after_approval", "A caller that goes away after the answer is stored does not leave the act half done", TestTags.Negative, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_gone");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);
                await h.CallAsync("cancel_voyage", "{\"voyageId\":\"vyg_x\"}", owner, thread.Id).ConfigureAwait(false);
                Proposal pending = (await h.Db.Driver.Proposals.EnumerateByConversationAsync(Constants.DefaultTenantId, thread.Id, null).ConfigureAwait(false)).Single();
                using CancellationTokenSource request = new CancellationTokenSource();
                h.RegisterStub("cancel_voyage", _ => { request.Cancel(); return new { Status = "Cancelled" }; });

                AskProposalDecision decision = await h.Actions.ApproveAsync(owner, thread.Id, pending.Id, request.Token).ConfigureAwait(false);
                AssertEqual(ProposalStatusEnum.Executed, decision.Proposal!.Status);
                AssertEqual(ProposalStatusEnum.Executed, (await h.Db.Driver.Proposals.ReadAsync(Constants.DefaultTenantId, pending.Id).ConfigureAwait(false))!.Status, "the outcome is stored");
            }));

            cases.Add(CaseAsync("outcome_from_typed_result", "Success comes from the typed result: an Error-named field is not a failure and a huge McpToolError still fails", TestTags.Negative, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_typed");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);

                // A successful result that happens to carry an Error-named field (for example a record's last error).
                h.RegisterStub("update_vessel", _ => new { Id = "vsl_x", Error = "previous run failed" });
                AskProposalDecision ok = await h.Actions.SubmitQuickActionAsync(owner, thread.Id, new ConversationActionRequest { ToolName = "update_vessel" }).ConfigureAwait(false);
                AssertEqual(ProposalStatusEnum.Executed, ok.Proposal!.Status, "an Error field in a successful result is not a failure");
                AssertNull(ok.Proposal.ErrorText);

                // A failure whose serialized form exceeds the result limit (so its truncated text no longer parses).
                string huge = new string('x', 70000);
                h.RegisterStub("backup", _ => McpToolError.Conflict(huge));
                AskProposalDecision failed = await h.Actions.SubmitQuickActionAsync(owner, thread.Id, new ConversationActionRequest { ToolName = "backup" }).ConfigureAwait(false);
                AssertEqual(ProposalStatusEnum.Failed, failed.Proposal!.Status, "a truncated McpToolError is still a failure");
                AssertEqual(huge, failed.Proposal.ErrorText);
            }));

            cases.Add(CaseAsync("failed_execution", "A tool that errors or throws marks the proposal Failed and posts an Error message", TestTags.Negative, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_fail");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);

                AskProposalDecision errored = await h.Actions.SubmitQuickActionAsync(owner, thread.Id, new ConversationActionRequest { ToolName = "delete_vessel" }).ConfigureAwait(false);
                AssertEqual(ProposalStatusEnum.Failed, errored.Proposal!.Status);
                AssertEqual("Vessel not found", errored.Proposal.ErrorText);

                AskProposalDecision thrown = await h.Actions.SubmitQuickActionAsync(owner, thread.Id, new ConversationActionRequest { ToolName = "explode" }).ConfigureAwait(false);
                AssertEqual(ProposalStatusEnum.Failed, thrown.Proposal!.Status);
                AssertEqual("boom", thrown.Proposal.ErrorText);

                ConversationMessagePage page = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!;
                AssertEqual(2, page.Messages.Count(m => m.Kind == ConversationMessageKindEnum.Error), "two error messages");
                AssertEqual(0, (await h.Db.Driver.TrackedWork.EnumerateByConversationAsync(Constants.DefaultTenantId, thread.Id).ConfigureAwait(false)).Count, "failures link nothing");
            }));

            cases.Add(CaseAsync("non_thread_and_foreign_thread_calls", "Normal MCP calls pass through; a token for someone else's thread is refused", TestTags.Negative, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User("usr_own");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);

                object direct = await h.CallAsync("dispatch", DispatchArgs, owner, null).ConfigureAwait(false);
                AssertFalse(direct is string, "a normal MCP call executes");
                AssertEqual(1, h.Invocations.Count, "executed");

                object foreign = await h.CallAsync("dispatch", DispatchArgs, AskTestHarness.User("usr_mallory"), thread.Id).ConfigureAwait(false);
                AssertTrue(foreign is McpToolError, "foreign-thread call returns a typed tool error, got " + foreign.GetType().Name);
                AssertEqual(McpToolErrorCodeEnum.NotFound, ((McpToolError)foreign).ErrorCode, "foreign thread is reported as not found");
                AssertEqual(1, h.Invocations.Count, "foreign-thread call not executed");
                AssertEqual(0, (await h.Db.Driver.Proposals.EnumerateByConversationAsync(Constants.DefaultTenantId, thread.Id, null).ConfigureAwait(false)).Count, "and not proposed");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Ask Approval Gate", cases: cases);
        }

        #endregion

        #region Private-Methods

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
