namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Runtimes;
    using Armada.Server;
    using Armada.Server.Ask;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Conversations on a vessel and with any employee (AG-3.13): the reading dock is made once and reused, a failed checkout
    /// degrades to a note, archive, delete and the idle sweep reclaim it, a turn runs in it with the vessel context and the
    /// chosen playbooks, and a conversation can be held with an employee that has no office, read through its manager's.
    /// </summary>
    public sealed class ReadingDockSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.ReadingDock";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("prepare_makes_and_reuses_the_dock", "The first turn makes the reading dock, later turns reuse it, and the section names the vessel and playbooks", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                using RecordingDockService docks = new RecordingDockService(h.Db.Driver);
                ReadingDockService reading = new ReadingDockService(h.Db.Driver, docks, h.Settings, h.Logging);
                AuthContext owner = AskTestHarness.User("usr_reading");
                Vessel vessel = await VesselAsync(h, owner).ConfigureAwait(false);
                Playbook playbook = await h.Db.Driver.Playbooks.CreateAsync(new Playbook("review.md", "Always cite the file and line.") { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId }).ConfigureAwait(false);
                Conversation conversation = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest
                {
                    Title = "About the repo",
                    VesselId = vessel.Id,
                    SelectedPlaybooks = new List<SelectedPlaybook> { new SelectedPlaybook { PlaybookId = playbook.Id }, new SelectedPlaybook { PlaybookId = playbook.Id } }
                }).ConfigureAwait(false);
                AssertEqual(1, conversation.SelectedPlaybooks.Count, "a playbook chosen twice is kept once");

                Captain captain = await h.Db.Driver.Captains.CreateAsync(new Captain("reader")).ConfigureAwait(false);
                ReadingDockTurn? first = await reading.PrepareAsync(conversation, captain).ConfigureAwait(false);
                AssertNotNull(first?.DockId, "a dock is made");
                AssertEqual(Constants.BranchPrefix + "reading/" + conversation.Id, docks.Provisioned.Single(), "on the conversation's reading branch");
                AssertNotNull(first!.WorkingDirectory, "the turn runs in it");
                AssertContains("## Vessel", first.PromptSection);
                AssertContains("is ever landed", first.PromptSection, "the dock is read-only work");
                AssertContains("Keep changes small.", first.PromptSection, "project context");
                AssertContains("review.md", first.PromptSection, "selected playbook");
                AssertContains("Always cite the file and line.", first.PromptSection, "playbook content");
                AssertEqual(first.DockId, (await h.Db.Driver.Conversations.ReadByIdAsync(conversation.Id).ConfigureAwait(false))!.DockId, "the dock is remembered");

                Conversation stored = (await h.Db.Driver.Conversations.ReadByIdAsync(conversation.Id).ConfigureAwait(false))!;
                ReadingDockTurn? second = await reading.PrepareAsync(stored, captain).ConfigureAwait(false);
                AssertEqual(first.DockId, second!.DockId, "the next turn reuses the dock");
                AssertEqual(1, docks.Provisioned.Count, "no second checkout");

                AssertNull(await reading.PrepareAsync(new Conversation { Id = "cnv_none", TenantId = Constants.DefaultTenantId }, captain).ConfigureAwait(false), "no vessel, no dock");
            }));

            cases.Add(CaseAsync("failed_checkout_degrades", "A failed checkout leaves no dock and tells the captain why", TestTags.Negative, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                using RecordingDockService docks = new RecordingDockService(h.Db.Driver) { Fail = true };
                ReadingDockService reading = new ReadingDockService(h.Db.Driver, docks, h.Settings, h.Logging);
                AuthContext owner = AskTestHarness.User("usr_reading_fail");
                Vessel vessel = await VesselAsync(h, owner).ConfigureAwait(false);
                Conversation conversation = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { VesselId = vessel.Id }).ConfigureAwait(false);

                ReadingDockTurn? turn = await reading.PrepareAsync(conversation, await h.Db.Driver.Captains.CreateAsync(new Captain("reader")).ConfigureAwait(false)).ConfigureAwait(false);
                AssertNotNull(turn, "the turn still runs");
                AssertNull(turn!.DockId, "no dock");
                AssertNull(turn.WorkingDirectory, "no working directory");
                AssertContains("No checkout of the vessel is available", turn.PromptSection);
                AssertNull((await h.Db.Driver.Conversations.ReadByIdAsync(conversation.Id).ConfigureAwait(false))!.DockId, "nothing remembered");

                await AssertThrowsAsync<ArgumentException>(() => h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest
                {
                    SelectedPlaybooks = new List<SelectedPlaybook> { new SelectedPlaybook { PlaybookId = "pbk_x" } }
                })).ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("archive_delete_and_sweep_reclaim", "Archive and delete reclaim the dock; the sweep reclaims idle docks and skips a conversation mid-turn", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                using RecordingDockService docks = new RecordingDockService(h.Db.Driver);
                ReadingDockService reading = new ReadingDockService(h.Db.Driver, docks, h.Settings, h.Logging);
                h.Threads.ReadingDocks = reading;
                AuthContext owner = AskTestHarness.User("usr_reading_release");
                Vessel vessel = await VesselAsync(h, owner).ConfigureAwait(false);
                Captain captain = await h.Db.Driver.Captains.CreateAsync(new Captain("reader")).ConfigureAwait(false);

                Conversation archived = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { VesselId = vessel.Id }).ConfigureAwait(false);
                string archivedDock = (await reading.PrepareAsync(archived, captain).ConfigureAwait(false))!.DockId!;
                await h.Threads.UpdateConversationAsync(owner, archived.Id, new ConversationUpdateRequest { Archived = true }).ConfigureAwait(false);
                AssertTrue(docks.Reclaimed.Contains(archivedDock), "archive reclaims");
                AssertNull((await h.Db.Driver.Conversations.ReadByIdAsync(archived.Id).ConfigureAwait(false))!.DockId, "archive forgets the dock");

                Conversation deleted = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { VesselId = vessel.Id }).ConfigureAwait(false);
                string deletedDock = (await reading.PrepareAsync(deleted, captain).ConfigureAwait(false))!.DockId!;
                AssertTrue(await h.Threads.DeleteConversationAsync(owner, deleted.Id).ConfigureAwait(false), "deleted");
                AssertTrue(docks.Reclaimed.Contains(deletedDock), "delete reclaims");

                h.Settings.Conversations.ReadingDockIdleMinutes = ConversationSettingsMinimum();
                Conversation idle = await StaleConversationAsync(h, owner, vessel).ConfigureAwait(false);
                string idleDock = (await reading.PrepareAsync(idle, captain).ConfigureAwait(false))!.DockId!;
                Conversation busy = await StaleConversationAsync(h, owner, vessel).ConfigureAwait(false);
                string busyDock = (await reading.PrepareAsync(busy, captain).ConfigureAwait(false))!.DockId!;
                Conversation fresh = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { VesselId = vessel.Id }).ConfigureAwait(false);
                string freshDock = (await reading.PrepareAsync(fresh, captain).ConfigureAwait(false))!.DockId!;
                reading.ActiveTurn = conversationId => conversationId == busy.Id ? "turn_busy" : null;

                AssertEqual(1, await reading.SweepAsync().ConfigureAwait(false), "one idle dock reclaimed");
                AssertTrue(docks.Reclaimed.Contains(idleDock), "the idle dock");
                AssertFalse(docks.Reclaimed.Contains(busyDock), "a conversation mid-turn keeps its dock");
                AssertFalse(docks.Reclaimed.Contains(freshDock), "a recent conversation keeps its dock");
                AssertFalse(await reading.ReleaseAsync(new Conversation(), "none").ConfigureAwait(false), "nothing to release");
            }));

            cases.Add(CaseAsync("turn_runs_in_the_reading_dock", "A turn in a conversation on a vessel runs in its reading dock with the vessel section in the prompt", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                using RecordingDockService docks = new RecordingDockService(h.Db.Driver);
                ReadingDockService reading = new ReadingDockService(h.Db.Driver, docks, h.Settings, h.Logging);
                h.Turns.ReadingDocks = reading;
                AuthContext owner = AskTestHarness.User("usr_reading_turn");
                Vessel vessel = await VesselAsync(h, owner).ConfigureAwait(false);
                Conversation conversation = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { VesselId = vessel.Id }).ConfigureAwait(false);

                await h.Db.Driver.Captains.CreateAsync(new Captain("reading-turn") { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false);
                AskTurnStart start = await h.Turns.SendMessageAsync(owner, conversation.Id, new ConversationMessageSendRequest { Content = "Where is the login handler?" }).ConfigureAwait(false);
                AssertEqual(202, start.StatusCode, "accepted");
                AssertTrue(await AskTestHarness.WaitUntilAsync(() => Task.FromResult(h.Turns.ActiveTurnId(conversation.Id) == null)).ConfigureAwait(false), "answered");
                CaptainChatTurnOptions options = h.Runner.Calls.Last();
                string? dockId = (await h.Db.Driver.Conversations.ReadByIdAsync(conversation.Id).ConfigureAwait(false))!.DockId;
                AssertNotNull(dockId, "the dock is made for the turn");
                AssertEqual((await h.Db.Driver.Docks.ReadAsync(dockId!).ConfigureAwait(false))!.WorktreePath, options.WorkingDirectory, "the turn runs in the dock");
                AssertContains("## Vessel", options.Prompt ?? String.Empty, "the vessel section");
                AssertContains("Keep changes small.", options.Prompt ?? String.Empty, "the project context");
            }));

            cases.Add(CaseAsync("conversation_with_an_employee_without_an_office", "Anyone who can see an employee can talk to it; its manager's office reads shared conversations", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = await h.CreatePersonAsync("exec-owner").ConfigureAwait(false);
                AuthContext member = AskTestHarness.User("usr_staff_member", false);
                Employee executive = await h.CreateExecutiveAsync(owner).ConfigureAwait(false);
                Employee worker = await h.Db.Driver.Employees.CreateAsync(new Employee("Reviewer", "persona.reviewer")
                {
                    TenantId = Constants.DefaultTenantId,
                    ParentEmployeeId = executive.Id,
                    HasOffice = false
                }).ConfigureAwait(false);

                Conversation conversation = await h.Threads.CreateConversationAsync(member, new ConversationCreateRequest { EmployeeId = worker.Id, Title = "Review question" }).ConfigureAwait(false);
                AssertEqual(worker.Id, conversation.EmployeeId, "the conversation is with the employee");

                OfficeService offices = new OfficeService(h.Db.Driver);
                AssertEqual(executive.Id, (await offices.OfficeOfAsync(worker.Id).ConfigureAwait(false))?.Id, "the manager's office");
                conversation.Shared = true;
                AssertTrue((await offices.ReadersAsync(conversation).ConfigureAwait(false)).Contains(owner.UserId), "the office owner reads it when shared");
                AssertTrue(await offices.CanReadSharedAsync(owner.UserId, conversation).ConfigureAwait(false), "and may open it");
                conversation.Shared = false;
                AssertEqual(0, (await offices.ReadersAsync(conversation).ConfigureAwait(false)).Count, "a private conversation has no readers");

                AuthContext stranger = AuthContext.Authenticated("ten_stranger", "usr_stranger", false, true, "Test");
                AssertNull(await offices.ReadConversableAsync(stranger, worker.Id).ConfigureAwait(false), "another tenant cannot talk to it");
                await AssertThrowsAsync<AskReferenceNotFoundException>(() => h.Threads.CreateConversationAsync(member, new ConversationCreateRequest { EmployeeId = "emp_missing" })).ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("harbor_job_names_title_and_manager", "A Harbor job's display names the employee's title and manager, and an executive's job no manager (AG-3.27)", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = await h.CreatePersonAsync("exec-titles").ConfigureAwait(false);
                Employee executive = await h.CreateExecutiveAsync(owner).ConfigureAwait(false);
                Employee worker = await h.Db.Driver.Employees.CreateAsync(new Employee("Builder", "persona.builder")
                {
                    TenantId = Constants.DefaultTenantId,
                    Title = "Staff Engineer",
                    ParentEmployeeId = executive.Id,
                    HasOffice = false
                }).ConfigureAwait(false);

                HarborLaunchDisplay display = new HarborLaunchDisplay();
                await HarborLaunchOrigin.DescribeEmployeeAsync(h.Db.Driver, display, worker.Id, null, h.Logging).ConfigureAwait(false);
                AssertEqual("Builder", display.EmployeeName);
                AssertEqual("Staff Engineer", display.EmployeeTitle);
                AssertEqual(executive.Name, display.ManagerName, "the manager is read from the organization");

                HarborLaunchDisplay own = new HarborLaunchDisplay();
                await HarborLaunchOrigin.DescribeEmployeeAsync(h.Db.Driver, own, executive.Id, executive, h.Logging).ConfigureAwait(false);
                AssertEqual(executive.Name, own.EmployeeName);
                AssertNull(own.ManagerName, "an executive reports to nobody");

                HarborLaunchDisplay missing = new HarborLaunchDisplay();
                await HarborLaunchOrigin.DescribeEmployeeAsync(h.Db.Driver, missing, "emp_missing", null, h.Logging).ConfigureAwait(false);
                AssertTrue(missing.IsEmpty(), "an unknown employee leaves the display alone");
            }));

            cases.Add(CaseAsync("harbor_job_of_a_wake_is_its_own_kind", "A wake's turn on a Harbor is a Wake job with its standing order's title; another turn stays an Ask turn (AG-5.27)", TestTags.Positive, async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                AuthContext owner = await h.CreatePersonAsync("exec-wakes").ConfigureAwait(false);
                Employee executive = await h.CreateExecutiveAsync(owner).ConfigureAwait(false);
                StandingOrder order = new StandingOrder { TenantId = Constants.DefaultTenantId, EmployeeId = executive.Id, Definition = new StandingOrderDefinition { Title = "Watch the build", Objective = "Watch the build" } };
                order = await h.Db.Driver.StandingOrders.CreateAsync(order, new StandingOrderRevision { TenantId = Constants.DefaultTenantId, StandingOrderId = order.Id, Definition = order.Definition }).ConfigureAwait(false);
                AssertTrue(await h.Db.Driver.Wakes.TryClaimAsync(new Wake { TenantId = Constants.DefaultTenantId, StandingOrderId = order.Id, EmployeeId = executive.Id, InboxItemId = "ibx_wake" }).ConfigureAwait(false));
                foreach (string item in new string[] { "ibx_wake", "ibx_other" })
                {
                    Turn turn = await h.Db.Driver.Turns.CreateAsync(new Turn { TenantId = Constants.DefaultTenantId, UserId = owner.UserId!, EmployeeId = executive.Id, InboxItemId = item }).ConfigureAwait(false);
                    RemoteAgentRuntime runtime = new RemoteAgentRuntime(new HarborConnectionManager(new HarborService(h.Db.Driver, h.Logging), h.Logging, null), "hbr_wake", AgentRuntimeEnum.ClaudeCode) { JobKind = HarborJobKindEnum.AskTurn };
                    await HarborLaunchOrigin.ApplyAsync(h.Db.Driver, runtime, new RunToken { EmployeeId = executive.Id, TurnId = turn.Id }, h.Logging).ConfigureAwait(false);
                    AssertEqual(item == "ibx_wake" ? HarborJobKindEnum.Wake : HarborJobKindEnum.AskTurn, runtime.JobKind, item);
                    AssertEqual(item == "ibx_wake" ? "Watch the build" : null, runtime.Display?.OrderTitle, item);
                }
            }));

            return new TestSuiteDescriptor(SuiteId, "Conversations on a vessel and with any employee (AG-3.13)", cases);
        }

        private static async Task<Vessel> VesselAsync(AskTestHarness h, AuthContext owner)
        {
            Vessel vessel = new Vessel("reading-" + Guid.NewGuid().ToString("N").Substring(0, 6), "https://example.invalid/repo.git")
            {
                TenantId = Constants.DefaultTenantId,
                ProjectContext = "Keep changes small."
            };
            return await h.Db.Driver.Vessels.CreateAsync(vessel).ConfigureAwait(false);
        }

        private static async Task<Conversation> StaleConversationAsync(AskTestHarness h, AuthContext owner, Vessel vessel)
        {
            Conversation conversation = new Conversation
            {
                TenantId = Constants.DefaultTenantId,
                UserId = owner.UserId,
                VesselId = vessel.Id,
                Title = "Stale",
                CreatedUtc = DateTime.UtcNow.AddHours(-3),
                LastUpdateUtc = DateTime.UtcNow.AddHours(-3)
            };
            return await h.Db.Driver.Conversations.CreateAsync(conversation).ConfigureAwait(false);
        }

        private static int ConversationSettingsMinimum()
        {
            return Armada.Core.Settings.ConversationSettings.MinReadingDockIdleMinutes;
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
    }
}
