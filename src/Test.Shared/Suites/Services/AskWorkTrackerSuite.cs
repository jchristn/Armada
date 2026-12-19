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
    using Armada.Server.Ask;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.CrashPoints;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The Ask work tracker: snapshots of voyages (and jobs), hash-based change detection, conversation.work events, milestone
    /// detection driven by stubbed entity state changes, deterministic and narrated WorkUpdate messages, unread counts,
    /// and no repeated milestones after a restart.
    /// </summary>
    public sealed class AskWorkTrackerSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "Services.AskWorkTracker";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("voyage_snapshot_and_milestones", "A tracked voyage produces snapshots, conversation.work events, and milestone messages through landing", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                h.Settings.Executives.NarrateMilestones = false;
                DatabaseDriver db = h.Db.Driver;
                AuthContext owner = AskTestHarness.User("usr_track");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);
                Captain captain = await db.Captains.CreateAsync(new Captain("Ada") { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false);
                Voyage voyage = await db.Voyages.CreateAsync(new Voyage("Cleanup") { TenantId = Constants.DefaultTenantId, Status = VoyageStatusEnum.Open }).ConfigureAwait(false);
                Mission first = await db.Missions.CreateAsync(new Mission("Remove dead code") { TenantId = Constants.DefaultTenantId, VoyageId = voyage.Id }).ConfigureAwait(false);
                Mission second = await db.Missions.CreateAsync(new Mission("Update docs") { TenantId = Constants.DefaultTenantId, VoyageId = voyage.Id }).ConfigureAwait(false);

                TrackedWork work = await h.Threads.TrackWorkAsync(thread, new AskWorkLink(TrackedEntityTypeEnum.Voyage, voyage.Id, false)).ConfigureAwait(false);
                await h.Tracker.OnWorkLinkedAsync(work).ConfigureAwait(false);
                TrackedWorkSnapshot initial = (await h.Threads.GetWorkSnapshotAsync(owner, thread.Id, work.Id).ConfigureAwait(false))!;
                AssertEqual("Cleanup", initial.Title);
                AssertEqual(2, initial.TotalCount, "two missions");
                AssertEqual(2, initial.Counts["Pending"], "counts by status");
                AssertEqual(TrackedWorkStateEnum.Active, initial.State);
                AssertEqual(1, h.EventsFor("usr_track", "conversation.work").Count, "initial conversation.work");

                AssertFalse(await h.Tracker.RefreshAsync(work).ConfigureAwait(false), "unchanged snapshot is not re-announced");
                AssertEqual(1, h.EventsFor("usr_track", "conversation.work").Count, "still one conversation.work");

                // Started: a captain picks up the first mission.
                first.CaptainId = captain.Id;
                first.Status = MissionStatusEnum.InProgress;
                first.BranchName = "armada/fix";
                first = await db.Missions.UpdateAsync(first).ConfigureAwait(false);
                voyage.Status = VoyageStatusEnum.InProgress;
                voyage = await db.Voyages.UpdateAsync(voyage).ConfigureAwait(false);
                AssertTrue(await h.Tracker.RefreshAsync(work).ConfigureAwait(false), "change detected");
                await h.Tracker.WaitForMilestonesAsync(thread.Id).ConfigureAwait(false);

                // Mission failed with a reason; the second lands.
                first.Status = MissionStatusEnum.Failed;
                first.FailureReason = "Tests failed";
                await db.Missions.UpdateAsync(first).ConfigureAwait(false);
                second.Status = MissionStatusEnum.Complete;
                second.CaptainId = captain.Id;
                await db.Missions.UpdateAsync(second).ConfigureAwait(false);
                await h.Tracker.RefreshAsync(work).ConfigureAwait(false);
                await h.Tracker.WaitForMilestonesAsync(thread.Id).ConfigureAwait(false);

                // Voyage finished (failed overall).
                voyage.Status = VoyageStatusEnum.Failed;
                voyage.CompletedUtc = DateTime.UtcNow;
                await db.Voyages.UpdateAsync(voyage).ConfigureAwait(false);
                await h.Tracker.RefreshAsync(work).ConfigureAwait(false);
                await h.Tracker.WaitForMilestonesAsync(thread.Id).ConfigureAwait(false);

                ConversationMessagePage page = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!;
                List<string> updates = page.Messages.Where(m => m.Kind == ConversationMessageKindEnum.WorkUpdate).Select(m => m.ContentText).ToList();
                AssertEqual(4, updates.Count, "started, failed, landed, finished: " + String.Join(" | ", updates));
                AssertEqual("Voyage \"Cleanup\" started: Ada picked up mission \"Remove dead code\".", updates[0]);
                AssertEqual("Mission \"Remove dead code\" failed: Tests failed.", updates[1]);
                AssertEqual("Mission \"Update docs\" landed.", updates[2]);
                AssertContains("Voyage \"Cleanup\" failed (1 of 2 missions done, 1 failed)", updates[3]);
                AssertTrue(page.Messages.Where(m => m.Kind == ConversationMessageKindEnum.WorkUpdate).All(m => m.TrackedWorkId == work.Id && m.Role == ConversationMessageRoleEnum.System), "deterministic system messages linked to the work");

                Conversation? after = await h.Threads.GetConversationAsync(owner, thread.Id).ConfigureAwait(false);
                AssertEqual(4, after!.UnreadCount, "milestones count as unread");
                AssertEqual(0, after.ActiveWorkCount, "no active work left");
                TrackedWork? row = await db.TrackedWork.ReadAsync(Constants.DefaultTenantId, work.Id).ConfigureAwait(false);
                AssertEqual(TrackedWorkStateEnum.Failed, row!.State);
                AssertNotNull(row.CompletedUtc, "completed");
                AssertEqual("Failed", row.Status);

                TrackedWorkSnapshot final = (await h.Threads.GetWorkSnapshotAsync(owner, thread.Id, work.Id).ConfigureAwait(false))!;
                TrackedWorkMissionSnapshot landed = final.Missions.First(m => m.Id == second.Id);
                AssertEqual("Landed", landed.LandingOutcome);
                AssertEqual("Ada", landed.CaptainName);
                AssertEqual("armada/fix", final.Missions.First(m => m.Id == first.Id).BranchName);
            }));

            cases.Add(CaseAsync("no_repeat_after_restart", "A new tracker instance (server restart) does not repeat earlier milestones", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                h.Settings.Executives.NarrateMilestones = false;
                DatabaseDriver db = h.Db.Driver;
                AuthContext owner = AskTestHarness.User("usr_restart");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);
                Voyage voyage = await db.Voyages.CreateAsync(new Voyage("Restartable") { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false);
                Mission mission = await db.Missions.CreateAsync(new Mission("Only mission") { TenantId = Constants.DefaultTenantId, VoyageId = voyage.Id, Status = MissionStatusEnum.InProgress, CaptainId = (await db.Captains.CreateAsync(new Captain("restart-captain") { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false)).Id }).ConfigureAwait(false);
                TrackedWork work = await h.Threads.TrackWorkAsync(thread, new AskWorkLink(TrackedEntityTypeEnum.Voyage, voyage.Id, false)).ConfigureAwait(false);
                await h.Tracker.OnWorkLinkedAsync(work).ConfigureAwait(false);
                await h.Tracker.WaitForMilestonesAsync(thread.Id).ConfigureAwait(false);
                int before = await CountUpdatesAsync(h, owner, thread.Id).ConfigureAwait(false);
                AssertEqual(1, before, "started reported once on first snapshot");

                // New tracker (no in-memory history) sees a small change: no milestone is repeated.
                LineageTracker restarted = new LineageTracker(db, h.Threads, h.Settings, h.Logging);
                mission.BranchName = "armada/x";
                await db.Missions.UpdateAsync(mission).ConfigureAwait(false);
                AssertTrue(await restarted.RefreshAsync(work).ConfigureAwait(false), "change detected");
                await restarted.WaitForMilestonesAsync(thread.Id).ConfigureAwait(false);
                AssertEqual(before, await CountUpdatesAsync(h, owner, thread.Id).ConfigureAwait(false), "nothing repeated");

                // A terminal change is still reported after the restart.
                voyage.Status = VoyageStatusEnum.Complete;
                await db.Voyages.UpdateAsync(voyage).ConfigureAwait(false);
                mission.Status = MissionStatusEnum.Complete;
                await db.Missions.UpdateAsync(mission).ConfigureAwait(false);
                await restarted.RefreshAsync(work).ConfigureAwait(false);
                await restarted.WaitForMilestonesAsync(thread.Id).ConfigureAwait(false);
                ConversationMessagePage page = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!;
                AssertContains("finished", page.Messages.Last().ContentText);
            }));

            foreach (string crashPoint in new[] { CrashPointNames.WorkStateStored, CrashPointNames.WorkMilestonePosted, CrashPointNames.WorkNoticeFiled })
            {
                cases.Add(CaseAsync("crash_" + crashPoint.Replace('.', '_').Replace('-', '_'), "Stopped at " + crashPoint + ": the next start says what happened once and reports it once", () => CrashAsync(crashPoint)));
            }

            cases.Add(CaseAsync("milestones_resume_from_the_stored_state", "What changed while the Admiral was down is told after the restart, from the stored snapshot", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                h.Settings.Executives.NarrateMilestones = false;
                DatabaseDriver db = h.Db.Driver;
                AuthContext owner = AskTestHarness.User("usr_down");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);
                Voyage voyage = await db.Voyages.CreateAsync(new Voyage("Two missions") { TenantId = Constants.DefaultTenantId, Status = VoyageStatusEnum.InProgress }).ConfigureAwait(false);
                Mission first = await db.Missions.CreateAsync(new Mission("First") { TenantId = Constants.DefaultTenantId, VoyageId = voyage.Id, Status = MissionStatusEnum.InProgress }).ConfigureAwait(false);
                await db.Missions.CreateAsync(new Mission("Second") { TenantId = Constants.DefaultTenantId, VoyageId = voyage.Id, Status = MissionStatusEnum.InProgress }).ConfigureAwait(false);
                TrackedWork work = await h.Threads.TrackWorkAsync(thread, new AskWorkLink(TrackedEntityTypeEnum.Voyage, voyage.Id, false)).ConfigureAwait(false);
                await h.Tracker.OnWorkLinkedAsync(work).ConfigureAwait(false);
                await h.Tracker.WaitForMilestonesAsync(thread.Id).ConfigureAwait(false);

                first.Status = MissionStatusEnum.Failed;
                first.FailureReason = "Tests failed";
                await db.Missions.UpdateAsync(first).ConfigureAwait(false);
                LineageTracker restarted = new LineageTracker(db, h.Threads, h.Settings, h.Logging);
                await restarted.SweepAsync().ConfigureAwait(false);
                await restarted.WaitForMilestonesAsync(thread.Id).ConfigureAwait(false);
                ConversationMessagePage page = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!;
                AssertEqual(1, page.Messages.Count(m => m.ContentText == "Mission \"First\" failed: Tests failed."), "told");
            }));

            cases.Add(CaseAsync("work_outside_a_conversation", "Work that an employee's run started outside a conversation is followed, and its end leaves a notice in that employee's inbox", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                DatabaseDriver db = h.Db.Driver;
                Job job = await db.Jobs.CreateAsync(new Job { Id = Constants.IdGenerator.GenerateKSortable(Constants.JobIdPrefix, 24), TenantId = Constants.DefaultTenantId, Name = "Health", Status = JobStatusEnum.Queued }).ConfigureAwait(false);
                Voyage voyage = await db.Voyages.CreateAsync(new Voyage("By a planner") { TenantId = Constants.DefaultTenantId, Status = VoyageStatusEnum.InProgress }).ConfigureAwait(false);
                AuthContext run = AskTestHarness.User(Constants.DefaultUserId);
                AssertEqual(0, await h.Tracker.FollowAsync(run, "dispatch", "{}", "{\"Id\":\"" + voyage.Id + "\"}").ConfigureAwait(false), "a person's call is nobody's work");
                run.EmployeeId = "emp_planner";
                run.LineageId = "lin_1";
                AssertEqual(1, await h.Tracker.FollowAsync(run, "dispatch", "{}", "{\"Id\":\"" + voyage.Id + "\"}").ConfigureAwait(false));
                TrackedWork work = (await db.TrackedWork.EnumerateActiveAsync().ConfigureAwait(false)).Single(w => w.EntityId == voyage.Id);
                AssertEqual("emp_planner", work.EmployeeId);
                AssertEqual("lin_1", work.LineageId);

                voyage.Status = VoyageStatusEnum.Cancelled;
                await db.Voyages.UpdateAsync(voyage).ConfigureAwait(false);
                LineageTracker restarted = new LineageTracker(db, h.Threads, h.Settings, h.Logging);
                await restarted.SweepAsync().ConfigureAwait(false);
                await restarted.WaitForMilestonesAsync(work.Id).ConfigureAwait(false);
                await restarted.SweepAsync().ConfigureAwait(false);
                await restarted.WaitForMilestonesAsync(work.Id).ConfigureAwait(false);
                EnumerationResult<EmployeeInboxItem> notices = await db.EmployeeInbox.EnumerateForEmployeeAsync("emp_planner", new EmployeeInboxCriteria(), new EnumerationQuery()).ConfigureAwait(false);
                AssertEqual(1, notices.Objects.Count(n => n.TrackedWorkId == work.Id), "the notice is there, once");
                AssertEqual(0, (await db.EmployeeInbox.EnumeratePendingConversationsAsync(10).ConfigureAwait(false)).Count, "and starts no turn");
            }));

            cases.Add(CaseAsync("narration_and_fallback", "Milestones are narrated by an idle captain, and fall back to the deterministic sentence otherwise", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                DatabaseDriver db = h.Db.Driver;
                AuthContext owner = AskTestHarness.User("usr_narr");
                Captain captain = await db.Captains.CreateAsync(new Captain("Narrator") { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false);
                Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
                TrackedWorkSnapshot snapshot = new TrackedWorkSnapshot { EntityType = TrackedEntityTypeEnum.Job, EntityId = "job_1", Title = "Health", Status = "Running" };

                h.Runner.Reply = "Your health check is underway.";
                string? narrated = await h.Turns.NarrateAsync(thread, "Job \"Health\" started.", snapshot).ConfigureAwait(false);
                AssertEqual("Your health check is underway.", narrated, "idle captain narrates");
                AssertContains("Do not call any tools", h.Runner.Calls.Last().Prompt);
                AssertNotNull(h.Runner.Calls.Last().McpSessionToken, "narration uses a conversation-scoped (gated) token");

                captain.State = CaptainStateEnum.Working;
                await db.Captains.UpdateAsync(captain).ConfigureAwait(false);
                AssertNull(await h.Turns.NarrateAsync(thread, "x", snapshot).ConfigureAwait(false), "a working captain is never borrowed");
                captain.State = CaptainStateEnum.Idle;
                await db.Captains.UpdateAsync(captain).ConfigureAwait(false);

                h.Runner.Error = "model unavailable";
                AssertNull(await h.Turns.NarrateAsync(thread, "x", snapshot).ConfigureAwait(false), "failed narration falls back");
                h.Runner.Error = null;

                h.Settings.Executives.NarrateMilestones = false;
                AssertNull(await h.Turns.NarrateAsync(thread, "x", snapshot).ConfigureAwait(false), "disabled by setting");
                h.Settings.Executives.NarrateMilestones = true;

                // A running turn in the conversation blocks narration.
                h.Runner.Gate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                AskTurnStart start = await h.Turns.SendMessageAsync(owner, thread.Id, new ConversationMessageSendRequest { Content = "hi" }).ConfigureAwait(false);
                AssertEqual(202, start.StatusCode);
                AssertNull(await h.Turns.NarrateAsync(thread, "x", snapshot).ConfigureAwait(false), "busy thread is not narrated");
                h.Runner.Gate.TrySetResult(true);
                await AskTestHarness.WaitUntilAsync(() => Task.FromResult(h.Turns.ActiveTurnId(thread.Id) == null)).ConfigureAwait(false);
                h.Runner.Gate = null;

                // End to end: a narrated milestone is posted as the captain's WorkUpdate.
                Job job = await db.Jobs.CreateAsync(new Job { Id = Constants.IdGenerator.GenerateKSortable(Constants.JobIdPrefix, 24), TenantId = Constants.DefaultTenantId, Name = "Health", Status = JobStatusEnum.Queued }).ConfigureAwait(false);
                TrackedWork work = await h.Threads.TrackWorkAsync(thread, new AskWorkLink(TrackedEntityTypeEnum.Job, job.Id, false)).ConfigureAwait(false);
                await h.Tracker.OnWorkLinkedAsync(work).ConfigureAwait(false);
                job.Status = JobStatusEnum.Succeeded;
                await db.Jobs.UpdateAsync(job).ConfigureAwait(false);
                h.Runner.Reply = "The health evaluation finished.";
                await h.Tracker.RefreshAsync(work).ConfigureAwait(false);
                await h.Tracker.WaitForMilestonesAsync(thread.Id).ConfigureAwait(false);
                ConversationMessagePage page = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!;
                ConversationMessage update = page.Messages.Last(m => m.Kind == ConversationMessageKindEnum.WorkUpdate);
                AssertEqual("The health evaluation finished.", update.ContentText);
                AssertEqual(ConversationMessageRoleEnum.Assistant, update.Role);
                AssertEqual(captain.Id, update.CaptainId);
            }));

            cases.Add(CaseAsync("merge_is_followed", "A merge asked for after the mission ended is followed, and its landing is reported like the first end", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                h.Settings.Executives.NarrateMilestones = false;
                DatabaseDriver db = h.Db.Driver;
                Employee lead = await db.Employees.CreateAsync(new Employee { TenantId = Constants.DefaultTenantId, UserId = "usr_merge", Name = "Lead", HasOffice = true, Duties = new List<DutyEnum> { DutyEnum.Manage } }).ConfigureAwait(false);
                Conversation thread = await h.Threads.CreateConversationAsync(AskTestHarness.User("usr_merge"), new ConversationCreateRequest { EmployeeId = lead.Id }).ConfigureAwait(false);
                Mission mission = await db.Missions.CreateAsync(new Mission("Server") { TenantId = Constants.DefaultTenantId, Status = MissionStatusEnum.WorkProduced, BranchName = "armada/server" }).ConfigureAwait(false);
                TrackedWork work = await h.Threads.TrackWorkAsync(thread, AskWorkLinker.Resolve("create_mission", "{}", "{\"Id\":\"" + mission.Id + "\"}").Single()).ConfigureAwait(false);
                await h.Tracker.OnWorkLinkedAsync(work).ConfigureAwait(false);
                await h.Tracker.WaitForMilestonesAsync(thread.Id).ConfigureAwait(false);
                AssertEqual(TrackedWorkStateEnum.Succeeded, (await db.TrackedWork.ReadAsync(Constants.DefaultTenantId, work.Id).ConfigureAwait(false))!.State, "produced, nothing landing");

                MergeEntry entry = await db.MergeEntries.CreateAsync(new MergeEntry { TenantId = Constants.DefaultTenantId, MissionId = mission.Id, BranchName = "armada/server", TargetBranch = "main", Status = MergeStatusEnum.Queued }).ConfigureAwait(false);
                AskWorkLink merge = AskWorkLinker.Resolve("enqueue_merge", "{\"missionId\":\"" + mission.Id + "\"}", "{\"id\":\"" + entry.Id + "\",\"missionId\":\"" + mission.Id + "\"}").Single();
                work = await h.Threads.TrackWorkAsync(thread, merge).ConfigureAwait(false);
                await h.Tracker.OnWorkLinkedAsync(work).ConfigureAwait(false);
                AssertEqual(TrackedWorkStateEnum.Active, (await db.TrackedWork.ReadAsync(Constants.DefaultTenantId, work.Id).ConfigureAwait(false))!.State, "followed again");

                entry.Status = MergeStatusEnum.Landed;
                await db.MergeEntries.UpdateAsync(entry).ConfigureAwait(false);
                mission.Status = MissionStatusEnum.Complete;
                await db.Missions.UpdateAsync(mission).ConfigureAwait(false);
                await h.Tracker.RefreshAsync(work).ConfigureAwait(false);
                await h.Tracker.WaitForMilestonesAsync(thread.Id).ConfigureAwait(false);
                EnumerationResult<EmployeeInboxItem> notices = await db.EmployeeInbox.EnumerateForEmployeeAsync(lead.Id, new EmployeeInboxCriteria(), new EnumerationQuery()).ConfigureAwait(false);
                AssertEqual(2, notices.Objects.Count(n => n.TrackedWorkId == work.Id), "both ends are reported");
            }));

            cases.Add(CaseAsync("voyage_follows_landing", "A voyage marked Complete is followed until its missions settle; produced work counts as done", async () =>
            {
                using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
                h.Settings.Executives.NarrateMilestones = false;
                DatabaseDriver db = h.Db.Driver;
                AuthContext owner = AskTestHarness.User("usr_land");
                Conversation thread = await h.Threads.CreateConversationAsync(owner, null).ConfigureAwait(false);
                Voyage voyage = await db.Voyages.CreateAsync(new Voyage("Landing") { TenantId = Constants.DefaultTenantId, Status = VoyageStatusEnum.InProgress }).ConfigureAwait(false);
                Mission mission = await db.Missions.CreateAsync(new Mission("Change") { TenantId = Constants.DefaultTenantId, VoyageId = voyage.Id, Status = MissionStatusEnum.InProgress }).ConfigureAwait(false);
                TrackedWork work = await h.Threads.TrackWorkAsync(thread, new AskWorkLink(TrackedEntityTypeEnum.Voyage, voyage.Id, false)).ConfigureAwait(false);
                await h.Tracker.OnWorkLinkedAsync(work).ConfigureAwait(false);

                // The mission produced work and is queued for landing; the voyage is already Complete.
                mission.Status = MissionStatusEnum.WorkProduced;
                mission.BranchName = "armada/change";
                await db.Missions.UpdateAsync(mission).ConfigureAwait(false);
                MergeEntry entry = new MergeEntry { TenantId = Constants.DefaultTenantId, MissionId = mission.Id, BranchName = "armada/change", TargetBranch = "main", Status = MergeStatusEnum.Queued };
                entry = await db.MergeEntries.CreateAsync(entry).ConfigureAwait(false);
                voyage.Status = VoyageStatusEnum.Complete;
                await db.Voyages.UpdateAsync(voyage).ConfigureAwait(false);
                await h.Tracker.RefreshAsync(work).ConfigureAwait(false);
                TrackedWork? row = await db.TrackedWork.ReadAsync(Constants.DefaultTenantId, work.Id).ConfigureAwait(false);
                AssertEqual(TrackedWorkStateEnum.Active, row!.State, "still landing, still followed");

                // Landed: the mission completes and the merge entry lands; now the voyage is done.
                entry.Status = MergeStatusEnum.Landed;
                await db.MergeEntries.UpdateAsync(entry).ConfigureAwait(false);
                mission.Status = MissionStatusEnum.Complete;
                await db.Missions.UpdateAsync(mission).ConfigureAwait(false);
                await h.Tracker.RefreshAsync(work).ConfigureAwait(false);
                await h.Tracker.WaitForMilestonesAsync(thread.Id).ConfigureAwait(false);
                row = await db.TrackedWork.ReadAsync(Constants.DefaultTenantId, work.Id).ConfigureAwait(false);
                AssertEqual(TrackedWorkStateEnum.Succeeded, row!.State, "settled");

                ConversationMessagePage page = (await h.Threads.EnumerateMessagesAsync(owner, thread.Id, null).ConfigureAwait(false))!;
                List<string> updates = page.Messages.Where(m => m.Kind == ConversationMessageKindEnum.WorkUpdate).Select(m => m.ContentText).ToList();
                AssertTrue(updates.Any(u => u.Contains("produced its work on branch armada/change")), "work produced: " + String.Join(" | ", updates));
                AssertTrue(updates.Any(u => u == "Mission \"Change\" landed."), "landed");
                AssertContains("finished (1 of 1 missions done)", updates.Last());

                // Produced work with nothing landing counts as done right away.
                Voyage plain = await db.Voyages.CreateAsync(new Voyage("No landing") { TenantId = Constants.DefaultTenantId, Status = VoyageStatusEnum.Complete }).ConfigureAwait(false);
                await db.Missions.CreateAsync(new Mission("Only") { TenantId = Constants.DefaultTenantId, VoyageId = plain.Id, Status = MissionStatusEnum.WorkProduced }).ConfigureAwait(false);
                TrackedWork plainWork = await h.Threads.TrackWorkAsync(thread, new AskWorkLink(TrackedEntityTypeEnum.Voyage, plain.Id, false)).ConfigureAwait(false);
                TrackedWorkSnapshot snap = await h.Threads.Snapshots.BuildAsync(plainWork).ConfigureAwait(false);
                AssertEqual(TrackedWorkStateEnum.Succeeded, snap.State, "nothing landing");
                AssertEqual(1, snap.CompletedCount, "produced work counts as done");
            }));

            cases.Add(CaseAsync("milestone_detector_rules", "Milestone detection covers PR opened, landing failed, cancelled, and missing entities", () =>
            {
                TrackedWorkSnapshot before = Snapshot(TrackedWorkStateEnum.Active, M("msn_1", "InProgress", null));
                TrackedWorkSnapshot pr = Snapshot(TrackedWorkStateEnum.Active, M("msn_1", "PullRequestOpen", "https://example/pr/1"));
                List<AskMilestone> opened = AskMilestoneDetector.Detect(before, pr, TrackedWorkStateEnum.Active);
                AssertEqual("PullRequestOpened", opened.Single().Kind);
                AssertContains("https://example/pr/1", opened.Single().Text);

                TrackedWorkSnapshot landingFailed = Snapshot(TrackedWorkStateEnum.Active, M("msn_1", "LandingFailed", null));
                landingFailed.Missions[0].FailureReason = "merge conflict";
                AssertEqual("LandingFailed", AskMilestoneDetector.Detect(before, landingFailed, TrackedWorkStateEnum.Active).Single().Kind);

                TrackedWorkSnapshot cancelled = Snapshot(TrackedWorkStateEnum.Cancelled, M("msn_1", "InProgress", null));
                AskMilestone end = AskMilestoneDetector.Detect(before, cancelled, TrackedWorkStateEnum.Active).Single();
                AssertEqual("Cancelled", end.Kind);
                AssertTrue(end.Terminal, "terminal");

                TrackedWorkSnapshot gone = Snapshot(TrackedWorkStateEnum.Cancelled);
                gone.Found = false;
                AssertContains("no longer exists", AskMilestoneDetector.Detect(null, gone, TrackedWorkStateEnum.Active).Single().Text);

                AssertEqual(0, AskMilestoneDetector.Detect(before, Snapshot(TrackedWorkStateEnum.Active, M("msn_1", "InProgress", null)), TrackedWorkStateEnum.Active).Count, "no change");
                AssertEqual(0, AskMilestoneDetector.Detect(null, landingFailed, TrackedWorkStateEnum.Active).Count, "no history: only terminal changes");
                return Task.CompletedTask;
            }));

            cases.Add(CaseAsync("hash_ignores_capture_time", "The snapshot hash depends on content, not capture time", () =>
            {
                TrackedWorkSnapshot a = Snapshot(TrackedWorkStateEnum.Active, M("msn_1", "InProgress", null));
                TrackedWorkSnapshot b = Snapshot(TrackedWorkStateEnum.Active, M("msn_1", "InProgress", null));
                a.CapturedUtc = DateTime.UtcNow.AddMinutes(-5);
                b.CapturedUtc = DateTime.UtcNow;
                AssertEqual(AskWorkSnapshotBuilder.ComputeHash(a), AskWorkSnapshotBuilder.ComputeHash(b), "same content, same hash");
                b.Missions[0].Status = "Complete";
                AssertNotEqual(AskWorkSnapshotBuilder.ComputeHash(a), AskWorkSnapshotBuilder.ComputeHash(b), "content change");
                return Task.CompletedTask;
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Ask Work Tracker", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task CrashAsync(string crashPoint)
        {
            using AskTestHarness h = await AskTestHarness.CreateAsync().ConfigureAwait(false);
            h.Settings.Executives.NarrateMilestones = false;
            DatabaseDriver db = h.Db.Driver;
            AuthContext owner = AskTestHarness.User("usr_crash");
            Captain captain = await db.Captains.CreateAsync(new Captain("Reporter") { TenantId = Constants.DefaultTenantId }).ConfigureAwait(false);
            Conversation thread = await h.Threads.CreateConversationAsync(owner, new ConversationCreateRequest { CaptainId = captain.Id }).ConfigureAwait(false);
            Voyage voyage = await db.Voyages.CreateAsync(new Voyage("Cut") { TenantId = Constants.DefaultTenantId, Status = VoyageStatusEnum.InProgress }).ConfigureAwait(false);
            await db.Missions.CreateAsync(new Mission("Only") { TenantId = Constants.DefaultTenantId, VoyageId = voyage.Id, CaptainId = captain.Id, Status = MissionStatusEnum.Complete }).ConfigureAwait(false);
            TrackedWork work = await h.Threads.TrackWorkAsync(thread, new AskWorkLink(TrackedEntityTypeEnum.Voyage, voyage.Id, false)).ConfigureAwait(false);
            await h.Tracker.OnWorkLinkedAsync(work).ConfigureAwait(false);
            await h.Tracker.WaitForMilestonesAsync(thread.Id).ConfigureAwait(false);
            voyage.Status = VoyageStatusEnum.Complete;
            await db.Voyages.UpdateAsync(voyage).ConfigureAwait(false);
            CrashPointInjector injector = new CrashPointInjector(crashPoint);
            using (CrashPoints.Install(injector))
            {
                _ = Task.Run(() => h.Tracker.RefreshAsync(work));
                await injector.FiredTask.WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
            }

            h.Runner.Reply = "It is done.";
            AskTurnCoordinator turns = new AskTurnCoordinator(db, h.Threads, h.Runner, new StubTurnDispatcher(db), new RunTokenService(db, h.Logging), null, h.Settings, h.Logging);
            LineageTracker restarted = new LineageTracker(db, h.Threads, h.Settings, h.Logging) { NoticeFiled = conversationId => turns.StartNextAsync(conversationId) };
            for (int i = 0; i < 2; i++)
            {
                await restarted.SweepAsync().ConfigureAwait(false);
                await restarted.WaitForMilestonesAsync(thread.Id).ConfigureAwait(false);
            }

            await turns.ResumeAsync().ConfigureAwait(false);
            List<ConversationMessage> messages = new List<ConversationMessage>();
            AssertTrue(await AskTestHarness.WaitUntilAsync(async () =>
            {
                messages = await h.Threads.ReadRecentMessagesAsync(thread, 100).ConfigureAwait(false);
                return turns.ActiveTurnId(thread.Id) == null && messages.Any(m => m.Kind == ConversationMessageKindEnum.WorkReport && m.ContentText.Length > 0);
            }, 30000).ConfigureAwait(false), "the report arrived");
            AssertEqual(1, messages.Count(m => m.Kind == ConversationMessageKindEnum.WorkUpdate && m.ContentText.Contains("finished", StringComparison.Ordinal)), "said once");
            AssertEqual(1, messages.Count(m => m.Kind == ConversationMessageKindEnum.WorkReport), "reported once");
            AssertNull((await db.TrackedWork.ReadAsync(Constants.DefaultTenantId, work.Id).ConfigureAwait(false))!.MilestonesJson, "nothing is left to say");
        }

        private static TrackedWorkMissionSnapshot M(string id, string status, string? prUrl)
        {
            return new TrackedWorkMissionSnapshot { Id = id, Title = "M", Status = status, PrUrl = prUrl, CaptainId = "cpt_1" };
        }

        private static TrackedWorkSnapshot Snapshot(TrackedWorkStateEnum state, params TrackedWorkMissionSnapshot[] missions)
        {
            TrackedWorkSnapshot snapshot = new TrackedWorkSnapshot();
            snapshot.EntityType = TrackedEntityTypeEnum.Voyage;
            snapshot.EntityId = "vyg_1";
            snapshot.Title = "V";
            snapshot.State = state;
            snapshot.Missions.AddRange(missions);

            return snapshot;
        }

        private static async Task<int> CountUpdatesAsync(AskTestHarness h, AuthContext owner, string conversationId)
        {
            ConversationMessagePage page = (await h.Threads.EnumerateMessagesAsync(owner, conversationId, null).ConfigureAwait(false))!;
            return page.Messages.Count(m => m.Kind == ConversationMessageKindEnum.WorkUpdate);
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { TestTags.Positive });
        }

        #endregion
    }
}
