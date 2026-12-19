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
    using Armada.Core.Services.Ask;
    using Armada.Core.Settings;
    using Armada.Server.Ask;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What waits for an executive's next turn, who speaks in it, what wakes the executive, what it reads and which captains
    /// may answer for it.
    /// </summary>
    public sealed class OfficeQueueSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.OfficeQueue";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("messages_wait_together", "Messages that arrive while a turn runs get a place in the queue, and the next turn reads them together", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User(Constants.DefaultUserId);
                Conversation thread = await NewThreadAsync(h, owner).ConfigureAwait(false);
                TaskCompletionSource<bool> gate = Hold(h);
                await SendAsync(h, owner, thread, "one").ConfigureAwait(false);
                await UntilCallsAsync(h, 1).ConfigureAwait(false);
                AssertEqual(1, (await SendAsync(h, owner, thread, "two").ConfigureAwait(false)).QueuePosition);
                ConversationMessageSendResponse third = await SendAsync(h, owner, thread, "three").ConfigureAwait(false);
                AssertEqual(2, third.QueuePosition);
                AssertNull(third.TurnId);
                List<QueuedMessage> queue = (await h.Threads.GetConversationDetailAsync(owner, thread.Id).ConfigureAwait(false))!.Queue;
                AssertEqual("1,2", String.Join(",", queue.Select(q => q.Position)));
                AssertEqual(third.MessageId, queue[1].MessageId);
                AssertTrue(h.EventsFor(owner.UserId!, "employee.inbox.changed").Count >= 2, "clients are told");

                h.Runner.Gate = null;
                gate.SetResult(true);
                await UntilIdleAsync(h, thread).ConfigureAwait(false);
                AssertEqual(2, h.Runner.Calls.Count, "one turn for both");
                string prompt = h.Runner.Calls[1].Prompt;
                AssertTrue(prompt.IndexOf("User: two", StringComparison.Ordinal) < prompt.IndexOf("User: three", StringComparison.Ordinal), "in the order they came");
                AssertContains("User: two", prompt);
                AssertFalse(h.Runner.Calls[0].Prompt.Contains("User: two", StringComparison.Ordinal), "the running turn did not read them");
                AssertEqual(0, (await h.Threads.GetConversationDetailAsync(owner, thread.Id).ConfigureAwait(false))!.Queue.Count);
            }));

            cases.Add(CaseAsync("queue_is_bounded", "A conversation holds only so many waiting messages", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User(Constants.DefaultUserId);
                Conversation thread = await NewThreadAsync(h, owner).ConfigureAwait(false);
                TaskCompletionSource<bool> gate = Hold(h);
                await SendAsync(h, owner, thread, "first").ConfigureAwait(false);
                await UntilCallsAsync(h, 1).ConfigureAwait(false);
                for (int i = 0; i < OfficeQueue.MaxWaiting; i++) await SendAsync(h, owner, thread, "m" + i).ConfigureAwait(false);
                AssertEqual(409, (await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "one too many" }).ConfigureAwait(false)).StatusCode);
                h.Runner.Gate = null;
                gate.SetResult(true);
                await UntilIdleAsync(h, thread).ConfigureAwait(false);
                AssertContains("User: m49", h.Runner.Calls[1].Prompt);
                AssertContains("User: m0", h.Runner.Calls[1].Prompt, "every waiting message is read, however short the history is");
            }));

            cases.Add(CaseAsync("speakers_are_recorded", "A turn that reads two people names both, acts for the one who may do less, and its lineage remembers both", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                DatabaseDriver db = h.Db.Driver;
                h.Turns.Lineages = new LineageContext(db, h.Settings, h.Logging);
                UserMaster admin = await db.Users.CreateAsync(new UserMaster(Constants.DefaultTenantId, "ada@example.com", "x") { FirstName = "Ada", IsTenantAdmin = true }).ConfigureAwait(false);
                UserMaster member = await db.Users.CreateAsync(new UserMaster(Constants.DefaultTenantId, "ben@example.com", "x") { FirstName = "Ben" }).ConfigureAwait(false);
                UserMaster stranger = await db.Users.CreateAsync(new UserMaster(Constants.DefaultTenantId, "cas@example.com", "x")).ConfigureAwait(false);
                Employee executive = new Employee("Vera " + admin.Id, EmployeeSeedService.ExecutiveTemplateName) { TenantId = Constants.DefaultTenantId, OwnerUserId = admin.Id, HasOffice = true };
                executive.Duties.Add(DutyEnum.General);
                executive = await db.Employees.CreateAsync(executive, new EmployeeRevision(executive, EmployeeRevisionOriginEnum.Person), null).ConfigureAwait(false);
                await db.OfficeMembers.SetAsync(new OfficeMember { TenantId = Constants.DefaultTenantId, EmployeeId = executive.Id, UserId = member.Id }).ConfigureAwait(false);
                AuthContext ada = AskTestHarness.User(admin.Id);
                AuthContext ben = AskTestHarness.User(member.Id, false);
                Captain captain = await NewCaptainAsync(h).ConfigureAwait(false);
                Conversation thread = await h.Threads.CreateConversationAsync(ada, new ConversationCreateRequest { CaptainId = captain.Id, EmployeeId = executive.Id, Shared = true }).ConfigureAwait(false);

                TaskCompletionSource<bool> gate = Hold(h);
                await SendAsync(h, ada, thread, "start").ConfigureAwait(false);
                await UntilCallsAsync(h, 1).ConfigureAwait(false);
                await SendAsync(h, ada, thread, "from ada").ConfigureAwait(false);
                await SendAsync(h, ben, thread, "from ben").ConfigureAwait(false);
                AssertEqual(404, (await h.Turns.SendMessageAsync(AskTestHarness.User(stranger.Id, false), thread.Id, new ConversationMessageSendRequest { Content = "hi" }).ConfigureAwait(false)).StatusCode, "a stranger to the office");
                h.Runner.Gate = null;
                gate.SetResult(true);
                await UntilIdleAsync(h, thread).ConfigureAwait(false);

                string prompt = h.Runner.Calls[1].Prompt;
                AssertContains("User Ada: from ada", prompt);
                AssertContains("User Ben: from ben", prompt);
                Turn turn = (await db.Turns.ReadAsync(TurnIdOf(await h.Db.Driver.ConversationMessages.ReadAsync(thread.TenantId!, (await h.Threads.ReadRecentMessagesAsync(thread, 1).ConfigureAwait(false)).Single().Id).ConfigureAwait(false), await TurnsOfAsync(h, thread).ConfigureAwait(false))).ConfigureAwait(false))!;
                AssertEqual(member.Id, turn.UserId, "acts for the one who may do less");
                AssertEqual(2, (await db.EmployeeInbox.EnumerateSpeakersAsync(turn.Id).ConfigureAwait(false)).Count);
                Lineage lineage = (await db.Lineages.ReadAsync(turn.LineageId!).ConfigureAwait(false))!;
                AssertTrue(lineage.People.Any(p => p.UserId == admin.Id) && lineage.People.Any(p => p.UserId == member.Id), "the lineage remembers both");
            }));

            cases.Add(CaseAsync("waker_tells_once", "A note wakes the executive when the conversation is free, and one with a key is told once", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User(Constants.DefaultUserId);
                Conversation thread = await NewThreadAsync(h, owner).ConfigureAwait(false);
                ExecutiveWaker waker = new ExecutiveWaker(h.Turns);
                AssertFalse(await waker.WakeAsync("ath_gone", "x").ConfigureAwait(false), "no such conversation");
                TaskCompletionSource<bool> gate = Hold(h);
                await SendAsync(h, owner, thread, "one").ConfigureAwait(false);
                await UntilCallsAsync(h, 1).ConfigureAwait(false);
                AssertTrue(await waker.WakeAsync(thread.Id, "the escalation was answered", "k1").ConfigureAwait(false));
                AssertFalse(await waker.WakeAsync(thread.Id, "the escalation was answered", "k1").ConfigureAwait(false), "told once");
                AssertTrue(await waker.WakeAsync(thread.Id, "and another").ConfigureAwait(false));
                h.Runner.Gate = null;
                gate.SetResult(true);
                await UntilIdleAsync(h, thread).ConfigureAwait(false);
                AssertEqual(2, h.Runner.Calls.Count);
                AssertContains("Armada: the escalation was answered\n\nand another", h.Runner.Calls[1].Prompt.Replace("\r", String.Empty, StringComparison.Ordinal));
                AssertEqual(TurnKindEnum.FollowUp, (await TurnsOfAsync(h, thread).ConfigureAwait(false)).Last().Kind);
            }));

            cases.Add(CaseAsync("manager_reads_parts_together", "A manager reads every part of one piece of work that ended in one turn, whole, and the built-in executive reports one by one", async () =>
            {
                foreach (bool manages in new[] { true, false })
                {
                    using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                    AuthContext owner = AskTestHarness.User(Constants.DefaultUserId);
                    Employee lead = await h.Db.Driver.Employees.CreateAsync(new Employee { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, Name = "Lead", HasOffice = true, Duties = new List<DutyEnum> { manages ? DutyEnum.Manage : DutyEnum.Converse } }).ConfigureAwait(false);
                    Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { EmployeeId = lead.Id, CaptainId = (await NewCaptainAsync(h).ConfigureAwait(false)).Id }).ConfigureAwait(false);
                    TaskCompletionSource<bool> gate = Hold(h);
                    await SendAsync(h, owner, thread, "Look it up three times.").ConfigureAwait(false);
                    await UntilCallsAsync(h, 1).ConfigureAwait(false);
                    TrackedWork second = new TrackedWork();
                    foreach (string part in new[] { "first", "second" })
                    {
                        second = await h.Db.Driver.TrackedWork.CreateOrGetAsync(new TrackedWork { TenantId = Constants.DefaultTenantId, ConversationId = thread.Id, EmployeeId = lead.Id, LineageId = "lin_x", EntityType = TrackedEntityTypeEnum.Mission, EntityId = "msn_" + part, Title = part, State = part == "first" ? TrackedWorkStateEnum.Succeeded : TrackedWorkStateEnum.Active }).ConfigureAwait(false);
                        EmployeeInboxItem notice = new EmployeeInboxItem { TenantId = Constants.DefaultTenantId, EmployeeId = lead.Id, Kind = InboxItemKindEnum.CompletionNotice, ConversationId = thread.Id, LineageId = "lin_x", TrackedWorkId = second.Id, AfterSequence = 1000, DedupeKey = part, Body = new string('a', 5000) + " the " + part + " source" };
                        if (part == "first") AssertTrue(await h.Db.Driver.EmployeeInbox.TryCreateAsync(notice).ConfigureAwait(false));
                        if (part == "first") continue;
                        h.Runner.Gate = null;
                        gate.SetResult(true);
                        AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(h.Turns.ActiveTurnId(thread.Id) == null && h.Runner.Calls.Count == (manages ? 1 : 2)), 30000).ConfigureAwait(false), "a manager waits for the other part: " + manages);
                        AssertFalse(manages && await h.Turns.StartNextAsync(thread.Id).ConfigureAwait(false), "and still waits");
                        second.State = TrackedWorkStateEnum.Succeeded;
                        await h.Db.Driver.TrackedWork.UpdateAsync(second).ConfigureAwait(false);
                        AssertTrue(await h.Db.Driver.EmployeeInbox.TryCreateAsync(notice).ConfigureAwait(false));
                        await h.Turns.StartNextAsync(thread.Id).ConfigureAwait(false);
                    }

                    await UntilIdleAsync(h, thread).ConfigureAwait(false);
                    AssertEqual(manages ? 2 : 3, h.Runner.Calls.Count, "turns when it manages: " + manages);
                    AssertContains("the first source", h.Runner.Calls[1].Prompt, "the end of a long report is not cut");
                    AssertEqual(manages, h.Runner.Calls[1].Prompt.Contains("the second source", StringComparison.Ordinal), "read together");
                }
            }));

            cases.Add(CaseAsync("parked_prompt_wakes_the_executive", "A turn that waits for a permission is stopped, its captain is free, and the answer wakes the executive", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User(Constants.DefaultUserId);
                Conversation thread = await NewThreadAsync(h, owner).ConfigureAwait(false);
                CliPermissionService permissions = new CliPermissionService(h.Db.Driver, h.Settings, h.Logging) { Conversations = h.Threads, PromptTimeoutOverride = TimeSpan.FromMilliseconds(200) };
                TurnCliPermissionParking parking = new TurnCliPermissionParking(h.Db.Driver, h.Turns, new ExecutiveWaker(h.Turns));
                permissions.Turns = parking;
                h.Turns.CliPermissions = permissions;
                Hold(h);
                await SendAsync(h, owner, thread, "push it").ConfigureAwait(false);
                await UntilCallsAsync(h, 1).ConfigureAwait(false);
                CliPermissionPromptContext context = new CliPermissionPromptContext { TenantId = thread.TenantId, UserId = thread.UserId, ConversationId = thread.Id, CaptainId = thread.CaptainId, Runtime = AgentRuntimeEnum.ClaudeCode };
                CliPermissionPromptOutcome outcome = await permissions.PromptAsync(context, "Bash", "{\"command\":\"git push\"}").ConfigureAwait(false);
                AssertFalse(outcome.Allowed);
                await UntilIdleAsync(h, thread).ConfigureAwait(false);
                AssertEqual(0, (await h.Db.Driver.Turns.CountRunningByCaptainAsync().ConfigureAwait(false)).Count, "the captain is free");
                AssertTrue((await h.Threads.ReadRecentMessagesAsync(thread, 10).ConfigureAwait(false)).Any(m => m.ContentText.StartsWith("Waiting for an answer to the permission prompt for Bash", StringComparison.Ordinal)), "the conversation says what it waits for");
                AssertEqual(CliPermissionRequestStatusEnum.Pending, (await h.Db.Driver.CliPermissionRequests.ReadAsync(outcome.Request!.Id).ConfigureAwait(false))!.Status, "the question stays open when the turn ends");

                h.Runner.Gate = null;
                await permissions.DecideAsync(AskTestHarness.User("usr_approver"), outcome.Request.Id, new CliPermissionDecisionRequest { Decision = CliPermissionDecisionEnum.AllowOnce }).ConfigureAwait(false);
                await UntilCallsAsync(h, 2).ConfigureAwait(false);
                await UntilIdleAsync(h, thread).ConfigureAwait(false);
                AssertContains("Allowed. Make the same call again and it runs.", h.Runner.Calls[1].Prompt);
                AssertEqual(0, await parking.ReconcileAsync().ConfigureAwait(false), "told once");
                AssertTrue((await permissions.PromptAsync(context, "Bash", "{\"command\":\"git push\"}").ConfigureAwait(false)).Allowed, "the same call now runs");
            }));

            cases.Add(CaseAsync("answer_missed_by_a_stop", "An answer that was stored while nothing could wake the executive is found by the next sweep", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User(Constants.DefaultUserId);
                Conversation thread = await NewThreadAsync(h, owner).ConfigureAwait(false);
                CliPermissionService permissions = new CliPermissionService(h.Db.Driver, h.Settings, h.Logging) { Conversations = h.Threads, PromptTimeoutOverride = TimeSpan.FromMilliseconds(200) };
                CliPermissionPromptContext context = new CliPermissionPromptContext { TenantId = thread.TenantId, UserId = thread.UserId, ConversationId = thread.Id, CaptainId = thread.CaptainId, Runtime = AgentRuntimeEnum.ClaudeCode };
                CliPermissionPromptOutcome outcome = await permissions.PromptAsync(context, "Bash", "{\"command\":\"git push\"}").ConfigureAwait(false);
                await permissions.DecideAsync(AskTestHarness.User("usr_approver"), outcome.Request!.Id, new CliPermissionDecisionRequest { Decision = CliPermissionDecisionEnum.Deny }).ConfigureAwait(false);
                TurnCliPermissionParking parking = new TurnCliPermissionParking(h.Db.Driver, h.Turns, new ExecutiveWaker(h.Turns));
                AssertEqual(1, await parking.ReconcileAsync().ConfigureAwait(false));
                await UntilCallsAsync(h, 1).ConfigureAwait(false);
                await UntilIdleAsync(h, thread).ConfigureAwait(false);
                AssertContains("Denied. Do not make this call", h.Runner.Calls[0].Prompt);
                AssertEqual(0, await parking.ReconcileAsync().ConfigureAwait(false), "told once");
            }));

            cases.Add(CaseAsync("captain_comes_from_routing", "Without a captain of its own a conversation is answered by the executive's routing, from runtimes whose calls can be held", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = AskTestHarness.User(Constants.DefaultUserId);
                foreach (Captain each in await h.Db.Driver.Captains.EnumerateAsync(Constants.DefaultTenantId).ConfigureAwait(false))
                {
                    each.Active = false;
                    await h.Db.Driver.Captains.UpdateAsync(each, updateActive: true).ConfigureAwait(false);
                }

                Captain antigravity = await h.Db.Driver.Captains.CreateAsync(new Captain("a-gravity") { TenantId = Constants.DefaultTenantId, Runtime = AgentRuntimeEnum.Antigravity }).ConfigureAwait(false);
                Captain plain = await NewCaptainAsync(h).ConfigureAwait(false);
                Captain preferred = await NewCaptainAsync(h).ConfigureAwait(false);
                Employee executive = new Employee("Routed", EmployeeSeedService.ExecutiveTemplateName) { TenantId = Constants.DefaultTenantId, DefaultCaptainId = preferred.Id };
                Turn turn = new Turn { TenantId = Constants.DefaultTenantId, UserId = owner.UserId! };
                List<Captain> all = new List<Captain> { antigravity, plain, preferred };
                AssertEqual(preferred.Id + "," + plain.Id, String.Join(",", ExecutiveCaptainRouter.Candidates(executive, turn, all, h.Settings).Select(c => c.Id)), "its own captain first, then any other");
                executive.DefaultCaptainId = null;
                executive.CaptainPriorities.Add(new EmployeeCaptainPriority { CaptainId = plain.Id });
                AssertEqual(plain.Id, String.Join(",", ExecutiveCaptainRouter.Candidates(executive, turn, all, h.Settings).Select(c => c.Id)), "and nobody else when it waits for its own");

                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);
                await SendAsync(h, owner, thread, "hello").ConfigureAwait(false);
                await UntilIdleAsync(h, thread).ConfigureAwait(false);
                AssertTrue(h.Runner.Calls.Single().Captain!.Id != antigravity.Id, "never a runtime whose calls cannot be held");

                bool refused = false;
                try
                {
                    await h.Threads.UpdateConversationAsync(owner, thread.Id, new ConversationUpdateRequest { CaptainId = antigravity.Id }).ConfigureAwait(false);
                }
                catch (ArgumentException)
                {
                    refused = true;
                }

                AssertTrue(refused, "choosing a runtime whose calls cannot be held is refused when it is chosen");
            }));

            cases.Add(CaseAsync("prompt_has_the_organization", "A turn reads the executive's own instructions, its team, its objectives, what waits for an answer and what is frozen", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                DatabaseDriver db = h.Db.Driver;
                AuthContext owner = AskTestHarness.User(Constants.DefaultUserId);
                string tenant = Constants.DefaultTenantId;
                await db.PromptTemplates.CreateAsync(new PromptTemplate("office.vera", "Always answer in metres.")).ConfigureAwait(false);
                Employee vera = new Employee("Vera", "office.vera") { TenantId = tenant, OwnerUserId = owner.UserId, HasOffice = true, Title = "VP of Product", TurnSettings = new ExecutiveTurnSettings { HistoryTurns = 2, TurnTimeoutMinutes = 7 } };
                vera = await db.Employees.CreateAsync(vera, new EmployeeRevision(vera, EmployeeRevisionOriginEnum.Person, "Always answer in metres."), null).ConfigureAwait(false);
                Employee worker = new Employee("Walt", "employee.worker") { TenantId = tenant, ParentEmployeeId = vera.Id };
                worker.Duties.Add(DutyEnum.Build);
                await db.Employees.CreateAsync(worker, new EmployeeRevision(worker, EmployeeRevisionOriginEnum.Person), null).ConfigureAwait(false);
                await db.Objectives.CreateAsync(new Objective { TenantId = tenant, UserId = owner.UserId, Title = "Faster search", Owner = "Vera" }).ConfigureAwait(false);
                Captain captain = await NewCaptainAsync(h).ConfigureAwait(false);
                Conversation other = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { EmployeeId = vera.Id }).ConfigureAwait(false);
                await h.Threads.AppendMessageAsync(other, new ConversationMessage { Role = ConversationMessageRoleEnum.User, ContentText = "a private secret" }, false).ConfigureAwait(false);
                await h.Threads.CreateProposalAsync(other, new Proposal { ToolName = "dispatch", ArgumentsText = "{}", SummaryText = "Dispatch two missions" }, true).ConfigureAwait(false);
                await db.Freezes.CreateAsync(new Freeze { TenantId = tenant, Scope = FreezeScopeEnum.Lineage, ScopeId = "lin_x", Reason = "Wrong branch" }).ConfigureAwait(false);

                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id, EmployeeId = vera.Id }).ConfigureAwait(false);
                foreach (string text in new[] { "one", "two" })
                {
                    await SendAsync(h, owner, thread, text).ConfigureAwait(false);
                    await UntilIdleAsync(h, thread).ConfigureAwait(false);
                }

                string prompt = h.Runner.Calls[1].Prompt;
                AssertContains("Always answer in metres.", prompt);
                AssertContains("You are Vera, VP of Product (" + vera.Id + ").", prompt);
                AssertContains("- Walt (" + worker.Id + "): Build, Active", prompt);
                AssertContains("Faster search", prompt);
                AssertContains("Dispatch two missions (asked by ", prompt);
                AssertContains("Lineage lin_x: Wrong branch", prompt);
                AssertFalse(prompt.Contains("a private secret", StringComparison.Ordinal), "never the text of another conversation");
                AssertFalse(prompt.Contains("User: one", StringComparison.Ordinal), "its own history depth");
                AssertEqual(7 * 60000, h.Runner.Calls[1].TimeoutMs, "its own time limit");
                AssertEqual(vera.Id, h.Runner.Calls[1].EmployeeId);
            }));

            cases.Add(CaseAsync("readiness_before_sending", "A person learns before sending whether a captain can answer, until when not, and who can change it", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                DatabaseDriver db = h.Db.Driver;
                foreach (Captain each in await db.Captains.EnumerateAsync(Constants.DefaultTenantId).ConfigureAwait(false))
                {
                    each.Active = false;
                    await db.Captains.UpdateAsync(each, updateActive: true).ConfigureAwait(false);
                }

                UserMaster admin = await db.Users.CreateAsync(new UserMaster(Constants.DefaultTenantId, "dana@example.com", "x") { FirstName = "Dana", LastName = "Reyes", IsTenantAdmin = true }).ConfigureAwait(false);
                UserMaster member = await db.Users.CreateAsync(new UserMaster(Constants.DefaultTenantId, "ben@example.com", "x")).ConfigureAwait(false);
                AuthContext ben = AskTestHarness.User(member.Id, false);
                Employee armada = new Employee("Shared", EmployeeSeedService.ExecutiveTemplateName) { TenantId = Constants.DefaultTenantId };
                armada = await db.Employees.CreateAsync(armada, new EmployeeRevision(armada, EmployeeRevisionOriginEnum.Person), null).ConfigureAwait(false);
                TurnReadinessReader reader = new TurnReadinessReader(db, h.Settings, () => new DatabaseRuntimeLoginRoutingFacts(db));

                Captain captain = new Captain("dana-mac") { TenantId = Constants.DefaultTenantId, UserId = admin.Id };
                captain = await db.Captains.CreateAsync(captain).ConfigureAwait(false);
                AssertEqual(TurnReadinessEnum.Ready, (await reader.ReadAsync(AskTestHarness.User(admin.Id), armada, null).ConfigureAwait(false)).State, "its owner is answered");
                TurnReadiness none = await reader.ReadAsync(ben, armada, null).ConfigureAwait(false);
                AssertEqual(TurnReadinessEnum.NoCaptain, none.State, "another person's captain does not answer a member");
                AssertFalse(none.CanChange);
                AssertTrue(none.People.Contains("Dana Reyes"), "and the member reads whom to ask");

                armada = new Employee("Danas", EmployeeSeedService.ExecutiveTemplateName) { TenantId = Constants.DefaultTenantId, OwnerUserId = admin.Id };
                armada = await db.Employees.CreateAsync(armada, new EmployeeRevision(armada, EmployeeRevisionOriginEnum.Person), null).ConfigureAwait(false);
                AssertEqual(TurnReadinessEnum.Ready, (await reader.ReadAsync(ben, armada, null).ConfigureAwait(false)).State, "the captain of the executive's owner does");

                DateTime until = DateTime.UtcNow.AddHours(3);
                captain.QuarantineUntilUtc = until;
                await db.Captains.UpdateAsync(captain).ConfigureAwait(false);
                TurnReadiness paused = await reader.ReadAsync(ben, armada, null).ConfigureAwait(false);
                AssertEqual(TurnReadinessEnum.Paused, paused.State);
                AssertTrue(paused.UntilUtc.HasValue && Math.Abs((paused.UntilUtc.Value - until).TotalMinutes) < 1, "until when");

                RuntimeLogin login = await db.RuntimeLogins.CreateAsync(new RuntimeLogin { TenantId = Constants.DefaultTenantId, Name = "work", Runtime = captain.Runtime, Status = RuntimeLoginStatusEnum.SignedOut }).ConfigureAwait(false);
                captain.QuarantineUntilUtc = null;
                captain.LoginId = login.Id;
                await db.Captains.UpdateAsync(captain).ConfigureAwait(false);
                TurnReadiness signedOut = await reader.ReadAsync(AskTestHarness.User(admin.Id), armada, null).ConfigureAwait(false);
                AssertEqual(TurnReadinessEnum.SignedOut, signedOut.State);
                AssertEqual("dana-mac", signedOut.CaptainName);
                AssertTrue(signedOut.CanChange);

                Captain free = new Captain("spare") { TenantId = Constants.DefaultTenantId, UserId = admin.Id };
                await db.Captains.CreateAsync(free).ConfigureAwait(false);
                AssertEqual(TurnReadinessEnum.Ready, (await reader.ReadAsync(ben, armada, null).ConfigureAwait(false)).State, "one captain that can answer is enough");

                AssertTrue(await db.Captains.TryClaimExclusiveAsync(free.Id, "ses_busy", CaptainStateEnum.Analyzing).ConfigureAwait(false), "the free one starts other work");
                AssertEqual(TurnReadinessEnum.Busy, (await reader.ReadAsync(ben, armada, null).ConfigureAwait(false)).State, "it waits for a captain at work, not for one that is signed out");
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Office queue", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static TaskCompletionSource<bool> Hold(AskTestHarness h)
        {
            TaskCompletionSource<bool> gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            h.Runner.Gate = gate;
            return gate;
        }

        private static async Task<ConversationMessageSendResponse> SendAsync(AskTestHarness h, AuthContext who, Conversation thread, string text)
        {
            AskTurnStart start = await h.Turns.SendMessageAsync(who, thread.Id, new ConversationMessageSendRequest { Content = text }).ConfigureAwait(false);
            AssertEqual(202, start.StatusCode, start.Message ?? text);
            return start.Response!;
        }

        private static async Task UntilCallsAsync(AskTestHarness h, int count)
        {
            AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(h.Runner.Calls.Count >= count), 30000).ConfigureAwait(false), "call " + count);
        }

        private static async Task UntilIdleAsync(AskTestHarness h, Conversation thread)
        {
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () => h.Turns.ActiveTurnId(thread.Id) == null && await h.PendingAsync(thread.Id).ConfigureAwait(false) == 0, 30000).ConfigureAwait(false), "the conversation is idle");
        }

        private static async Task<List<Turn>> TurnsOfAsync(AskTestHarness h, Conversation thread)
        {
            List<Turn> ended = await h.Db.Driver.Turns.EnumerateByStateAsync(TurnStateEnum.Finished, 100).ConfigureAwait(false);
            return ended.Where(t => t.ConversationId == thread.Id).OrderBy(t => t.CreatedUtc).ToList();
        }

        private static string TurnIdOf(ConversationMessage? reply, List<Turn> turns)
        {
            return turns.Single(t => t.ReplyMessageId == reply!.Id).Id;
        }

        private static Task<Captain> NewCaptainAsync(AskTestHarness h)
        {
            return h.Db.Driver.Captains.CreateAsync(new Captain("office-" + Guid.NewGuid().ToString("N").Substring(0, 8)) { TenantId = Constants.DefaultTenantId });
        }

        private static async Task<Conversation> NewThreadAsync(AskTestHarness h, AuthContext owner)
        {
            return await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = (await NewCaptainAsync(h).ConfigureAwait(false)).Id }).ConfigureAwait(false);
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: (CancellationToken ct) => body(), tags: new List<string> { TestTags.Reliability });
        }

        #endregion
    }
}
