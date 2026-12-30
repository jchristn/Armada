namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The story of a one-time wake (AG-16.11) on a real Admiral with a scripted captain and a clock the test moves: a person
    /// asks an executive to check something later, the executive sets the wake, the Admiral is off when it comes due, and after
    /// the restart the executive checks, acts inside its authority and tells the person in the same conversation.
    /// </summary>
    public sealed class WakeLaterStorySuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.WakeLaterStory";
        private const string Question = "Is the release still healthy in two hours? Check it then.";
        private const string Promise = "I will look in two hours.";
        private const string Answer = "The release is healthy. I filed a report and proposed a daily look.";
        private const int TimeoutMs = 120000;

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Look at it later", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "asked_later_and_restarted", "An executive that is asked to check later sets a wake, the Admiral restarts, and the wake checks, acts and tells the person", StoryAsync, tags: new[] { TestTags.EndToEnd, TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "waiting_for_an_approval", "An executive that keeps looking whether its proposal was approved says nothing until it is, looks less and less often, and the approval wakes it at once", ApprovalAsync, tags: new[] { TestTags.EndToEnd, TestTags.Positive }),
                new TestCaseDescriptor(SuiteId, "looks_then_proposes", "Over MCP, a Quiet look that only read is silent, one that made a proposal is posted, and denying the proposal wakes the executive at once", DenialAsync, tags: new[] { TestTags.EndToEnd, TestTags.Negative }),
                new TestCaseDescriptor(SuiteId, "a_person_asked_and_nothing_changed", "Over MCP, a Quiet check is answered when forPerson is left out in the turn that answers the person, or true later, and is silent when it is left out later", AskedForAsync, tags: new[] { TestTags.EndToEnd, TestTags.Negative })
            });
        }

        private static async Task StoryAsync(CancellationToken token)
        {
            string dataDirectory = TestTemp.NewDirectory("wake-later");
            DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDirectory, "armada.db") };
            SettableTimeProvider clock = new SettableTimeProvider();
            clock.Advance(DateTimeOffset.UtcNow - clock.GetUtcNow());
            using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDirectory, database, null, clock).ConfigureAwait(false);
            ScriptedOrganization organization = new ScriptedOrganization();
            organization.Install(server.Server!);

            string wakeId;
            string threadId;
            string executiveId;
            string captainName;
            using (ArmadaClient client = await SignInAsync(server).ConfigureAwait(false))
            {
                Captain captain = await LiveServerSetup.CreateCaptainAsync(client, "later-" + Guid.NewGuid().ToString("N").Substring(0, 6)).ConfigureAwait(false);
                captainName = captain.Name;
                organization.Play(captainName, run => run.Prompt.Contains("Your note to yourself:", StringComparison.Ordinal)
                    ? new ScriptedCaptainScript()
                        .Call("enumerate", new { entityType = "deployments" })
                        .Call("file_report", new { kind = "Status", health = "Healthy", title = "Release 4 is healthy", body = "No failed check in two hours." })
                        .Call("create_standing_order", new { employeeId = "Relia", objective = "Look at the release each day" })
                        .Call("armada_submit_wake_outcome", new { outcome = "Acted", summary = "Release 4 is healthy" })
                        .Say(Answer)
                    : new ScriptedCaptainScript()
                        .Call("schedule_wake", new { afterMinutes = 120, note = "Check release 4 for the person who asked: failed checks, open incidents." })
                        .Call("enumerate", new { entityType = "wakes", status = "Waiting" })
                        .Say(Promise));

                Employee executive = (await client.Executives.CreateAsync(new ExecutiveCreateRequest { Name = "Relia", Template = "SiteReliability" }).ConfigureAwait(false))!;
                executiveId = executive.Id;
                NextWake idle = (await client.Wakes.GetNextAsync(executiveId).ConfigureAwait(false))!;
                AssertTrue(idle.DueUtc == null && idle.Drafts == 1, "nothing wakes it yet, and its template's order waits as a draft");
                Conversation thread = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "Release 4", EmployeeId = executiveId, CaptainId = captain.Id }).ConfigureAwait(false))!;
                threadId = thread.Id;
                await client.Conversations.SendMessageAsync(threadId, Question).ConfigureAwait(false);
                await SaidAsync(client, threadId, Promise, organization).ConfigureAwait(false);

                ScriptedCaptainRun asked = organization.RunsOf(captainName).Single();
                AssertContains("schedule_wake", asked.Prompt, "the prompt says that it can");
                AssertEqual("", String.Join("; ", asked.Calls.Where(c => c.IsError).Select(c => c.Tool + ": " + c.Text)), "both calls were taken");
                Wake waiting = (await client.Wakes.EnumerateAsync(new WakeEnumerateRequest { Status = "Waiting" }).ConfigureAwait(false))!.Objects.Single();
                wakeId = waiting.Id;
                AssertContains(wakeId, asked.Calls[1].Text, "the employee finds its own");
                AssertEqual(threadId, waiting.ConversationId);
                AssertEqual(WakeSourceEnum.Once, (await client.Wakes.GetNextAsync(executiveId).ConfigureAwait(false))!.Source);
            }

            server.Stop();
            clock.Advance(TimeSpan.FromHours(5));
            await server.StartAgainAsync().ConfigureAwait(false);
            organization.Install(server.Server!);

            using (ArmadaClient client = await SignInAsync(server).ConfigureAwait(false))
            {
                await SaidAsync(client, threadId, Answer, organization).ConfigureAwait(false);
                Wake? ended = null;
                await LiveServerSetup.WaitUntilAsync(async () => (ended = await client.Wakes.GetAsync(wakeId).ConfigureAwait(false))?.State == WakeStateEnum.Ended, TimeoutMs).ConfigureAwait(false);
                AssertEqual(WakeOutcomeEnum.Acted, ended!.Outcome, ended.Summary);
                List<ScriptedCaptainRun> runs = organization.RunsOf(captainName);
                AssertEqual(2, runs.Count, "one turn for the question and one for the wake");
                ScriptedCaptainRun woken = runs[1];
                AssertContains("Check release 4 for the person who asked", woken.Prompt, "its note");
                AssertContains(Question, woken.Prompt, "the conversation goes on");

                Report report = (await client.Reports.EnumerateAsync(new ReportEnumerateRequest { EmployeeId = executiveId }).ConfigureAwait(false))!.Objects.Single();
                AssertEqual("Release 4 is healthy", report.Title, "inside its authority it acts");
                AssertContains("Proposed as", woken.Calls.Single(c => c.Tool == "create_standing_order").Text, "outside it, it proposes to the person");
                AssertEqual(1L, (await client.StandingOrders.EnumerateAsync(new StandingOrderEnumerateRequest { EmployeeId = executiveId }).ConfigureAwait(false))!.TotalRecords, "only the template's draft");
                AssertNull((await client.Wakes.GetNextAsync(executiveId).ConfigureAwait(false))!.DueUtc, "it ran once");
                AssertTrue(organization.Errors.IsEmpty, String.Join("; ", organization.Errors));
            }
        }

        // The night of 2026-12-30: a proposal waited, and 25 wakes ten minutes apart each said so in the conversation.
        private static async Task ApprovalAsync(CancellationToken token)
        {
            string dataDirectory = TestTemp.NewDirectory("wake-approval");
            DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDirectory, "armada.db") };
            SettableTimeProvider clock = new SettableTimeProvider();
            clock.Advance(DateTimeOffset.UtcNow - clock.GetUtcNow());
            using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDirectory, database, null, clock).ConfigureAwait(false);
            ScriptedOrganization organization = new ScriptedOrganization();
            organization.Install(server.Server!);
            using ArmadaClient client = await SignInAsync(server).ConfigureAwait(false);

            Captain captain = await LiveServerSetup.CreateCaptainAsync(client, "approval-" + Guid.NewGuid().ToString("N").Substring(0, 6)).ConfigureAwait(false);
            organization.Play(captain.Name, run => run.Prompt.Contains("Your note to yourself:", StringComparison.Ordinal)
                ? new ScriptedCaptainScript()
                    .Call("armada_submit_wake_outcome", new { outcome = "Quiet", summary = "Not approved yet" })
                    .Call("schedule_wake", new { afterMinutes = 10, note = "Look whether it was approved.", forPerson = false })
                    .Say("Still waiting for your approval.")
                : run.Prompt.Contains("The user approved", StringComparison.Ordinal)
                    ? new ScriptedCaptainScript().Say("Approved, and it is done.")
                    : new ScriptedCaptainScript()
                        .Call("create_standing_order", new { employeeId = "Relia", objective = "Look at the release each day" })
                        .Call("schedule_wake", new { afterMinutes = 10, note = "Look whether it was approved.", forPerson = false })
                        .Say("I proposed a daily look. It waits for your approval."));

            Employee executive = (await client.Executives.CreateAsync(new ExecutiveCreateRequest { Name = "Relia", Template = "SiteReliability" }).ConfigureAwait(false))!;
            Conversation thread = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "Daily look", EmployeeId = executive.Id, CaptainId = captain.Id }).ConfigureAwait(false))!;
            await client.Conversations.SendMessageAsync(thread.Id, "Look at the release each day.").ConfigureAwait(false);
            await SaidAsync(client, thread.Id, "It waits for your approval.", organization).ConfigureAwait(false);
            int before = (await client.Conversations.EnumerateMessagesAsync(thread.Id).ConfigureAwait(false))!.Messages.Count;

            List<int> delays = new List<int>();
            string look = "Look whether it was approved.";
            for (int i = 0; i < 5; i++)
            {
                Wake? waiting = null;
                await LiveServerSetup.WaitUntilAsync(async () => (waiting = (await client.Wakes.EnumerateAsync(new WakeEnumerateRequest { Status = "Waiting" }).ConfigureAwait(false))!.Objects.SingleOrDefault(w => w.Note == look)) != null, TimeoutMs).ConfigureAwait(false);
                AssertNotNull(waiting, "the next look " + i + " " + String.Join("; ", organization.Errors));
                delays.Add((int)Math.Round((waiting!.DueUtc - waiting.AskedUtc!.Value).TotalMinutes));
                clock.Advance(waiting.DueUtc - clock.GetUtcNow().UtcDateTime + TimeSpan.FromSeconds(1));
                // The Admiral looks at its clock every five seconds, or when a wake is asked for or cancelled.
                Wake poke = (await client.Wakes.ScheduleAsync(new ScheduleWakeRequest { EmployeeId = executive.Id, Note = "Far away", AfterMinutes = 20000 }).ConfigureAwait(false))!;
                await client.Wakes.CancelAsync(poke.Id).ConfigureAwait(false);
                bool ended = await LiveServerSetup.WaitUntilAsync(async () => (await client.Wakes.GetAsync(waiting.Id).ConfigureAwait(false))?.State == WakeStateEnum.Ended
                    && (await client.Conversations.GetAsync(thread.Id).ConfigureAwait(false))!.Conversation!.ActiveTurnId == null, TimeoutMs).ConfigureAwait(false);
                AssertTrue(ended, "look " + i + " ended");
            }

            AssertEqual("10,10,10,20,40", String.Join(",", delays), "it looks less and less often");
            ConversationMessagePage quiet = (await client.Conversations.EnumerateMessagesAsync(thread.Id).ConfigureAwait(false))!;
            AssertEqual(before, quiet.Messages.Count, "no look said anything: " + String.Join(" | ", quiet.Messages.Select(m => m.ContentText)));
            List<Wake> looks = (await client.Wakes.EnumerateAsync(new WakeEnumerateRequest { Status = "Ended" }).ConfigureAwait(false))!.Objects.Where(w => w.Note == look).ToList();
            AssertEqual("Not approved yet x5", looks.Select(w => w.Summary).Distinct().Single() + " x" + looks.Count, "the history has them all");

            // Each look asks for the next one. The answer to the third says that the time was moved.
            List<string> answers = organization.RunsOf(captain.Name).Select(r => r.Calls.Single(c => c.Tool == "schedule_wake").Text).ToList();
            AssertEqual("no,no,no,yes,yes,yes", String.Join(",", answers.Select(a => a.Contains("Moved to ", StringComparison.Ordinal) ? "yes" : "no")), "the executive is told when its wake was moved");

            Proposal proposal = (await client.Conversations.EnumerateProposalsAsync(thread.Id).ConfigureAwait(false))!.Objects.Single();
            await client.Conversations.ApproveProposalAsync(thread.Id, proposal.Id).ConfigureAwait(false);
            // The clock stands still: no wake is due, the approval itself starts the turn.
            await SaidAsync(client, thread.Id, "Approved, and it is done.", organization).ConfigureAwait(false);
            AssertTrue(organization.Errors.IsEmpty, String.Join("; ", organization.Errors));
        }

        private static async Task DenialAsync(CancellationToken token)
        {
            string dataDirectory = TestTemp.NewDirectory("wake-denial");
            DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDirectory, "armada.db") };
            SettableTimeProvider clock = new SettableTimeProvider();
            clock.Advance(DateTimeOffset.UtcNow - clock.GetUtcNow());
            using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDirectory, database, null, clock).ConfigureAwait(false);
            ScriptedOrganization organization = new ScriptedOrganization();
            organization.Install(server.Server!);
            using ArmadaClient client = await SignInAsync(server).ConfigureAwait(false);

            Captain captain = await LiveServerSetup.CreateCaptainAsync(client, "denial-" + Guid.NewGuid().ToString("N").Substring(0, 6)).ConfigureAwait(false);
            organization.Play(captain.Name, run => run.Prompt.Contains("Your note to yourself:\nOnly look.", StringComparison.Ordinal)
                ? new ScriptedCaptainScript()
                    .Call("enumerate", new { entityType = "wakes", status = "Waiting" })
                    .Call("call_read_tool", new { name = "enumerate", arguments = new { entityType = "deployments" } })
                    .Call("armada_submit_wake_outcome", new { outcome = "Quiet", summary = "Nothing new" })
                    .Call("call_acting_tool", new { name = "schedule_wake", arguments = new { afterMinutes = 10, note = "Look and propose." } })
                    .Say("Nothing changed.")
                : run.Prompt.Contains("Your note to yourself:\nLook and propose.", StringComparison.Ordinal)
                    ? new ScriptedCaptainScript()
                        .Call("create_standing_order", new { employeeId = "Relia", objective = "Look at the release each day" })
                        .Call("armada_submit_wake_outcome", new { outcome = "Quiet", summary = "Proposed a daily look" })
                        .Say("I proposed a daily look.")
                    : run.Prompt.Contains("was denied", StringComparison.Ordinal)
                        ? new ScriptedCaptainScript().Say("I go on without it.")
                        : new ScriptedCaptainScript().Call("schedule_wake", new { afterMinutes = 10, note = "Only look.", forPerson = false }).Say("I keep an eye on it."));

            Employee executive = (await client.Executives.CreateAsync(new ExecutiveCreateRequest { Name = "Relia", Template = "SiteReliability" }).ConfigureAwait(false))!;
            Conversation thread = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "Eye on it", EmployeeId = executive.Id, CaptainId = captain.Id }).ConfigureAwait(false))!;
            await client.Conversations.SendMessageAsync(thread.Id, "Keep an eye on the release.").ConfigureAwait(false);
            await SaidAsync(client, thread.Id, "I keep an eye on it.", organization).ConfigureAwait(false);

            await LookAsync(client, clock, executive, thread, "Only look.").ConfigureAwait(false);
            List<ConversationMessage> silent = (await client.Conversations.EnumerateMessagesAsync(thread.Id).ConfigureAwait(false))!.Messages;
            AssertFalse(silent.Any(m => m.ContentText == "Nothing changed."), "reading, and setting the next wake through call_acting_tool, is no news");
            ScriptedCaptainRun looked = organization.RunsOf(captain.Name)[1];
            AssertEqual("", String.Join("; ", looked.Calls.Where(c => c.IsError).Select(c => c.Tool + ": " + c.Text)), "every call was taken");

            await LookAsync(client, clock, executive, thread, "Look and propose.").ConfigureAwait(false);
            await SaidAsync(client, thread.Id, "I proposed a daily look.", organization).ConfigureAwait(false);
            Proposal proposal = (await client.Conversations.EnumerateProposalsAsync(thread.Id).ConfigureAwait(false))!.Objects.Single();
            await client.Conversations.DenyProposalAsync(thread.Id, proposal.Id).ConfigureAwait(false);
            // The clock stands still: no wake is due, the denial itself starts the turn.
            await SaidAsync(client, thread.Id, "I go on without it.", organization).ConfigureAwait(false);
            AssertTrue(organization.Errors.IsEmpty, String.Join("; ", organization.Errors));
        }

        private static async Task AskedForAsync(CancellationToken token)
        {
            string dataDirectory = TestTemp.NewDirectory("wake-asked-for");
            DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDirectory, "armada.db") };
            SettableTimeProvider clock = new SettableTimeProvider();
            clock.Advance(DateTimeOffset.UtcNow - clock.GetUtcNow());
            using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDirectory, database, null, clock).ConfigureAwait(false);
            ScriptedOrganization organization = new ScriptedOrganization();
            organization.Install(server.Server!);
            using ArmadaClient client = await SignInAsync(server).ConfigureAwait(false);

            Captain captain = await LiveServerSetup.CreateCaptainAsync(client, "asked-" + Guid.NewGuid().ToString("N").Substring(0, 6)).ConfigureAwait(false);
            organization.Play(captain.Name, run => run.Prompt.Contains("Your note to yourself:\nFirst check.", StringComparison.Ordinal)
                ? new ScriptedCaptainScript()
                    .Call("armada_submit_wake_outcome", new { outcome = "Quiet", summary = "Nothing new" })
                    .Call("schedule_wake", new { afterMinutes = 10, note = "Refused.", forPerson = "perhaps" })
                    .Call("schedule_wake", new { afterMinutes = 10, note = "Second check.", forPerson = true })
                    .Say("First answer: nothing changed.")
                : run.Prompt.Contains("Your note to yourself:\nSecond check.", StringComparison.Ordinal)
                    ? new ScriptedCaptainScript()
                        .Call("armada_submit_wake_outcome", new { outcome = "Quiet", summary = "Nothing new" })
                        .Call("schedule_wake", new { afterMinutes = 10, note = "Own look." })
                        .Say("Second answer: nothing changed.")
                    : run.Prompt.Contains("Your note to yourself:\nOwn look.", StringComparison.Ordinal)
                        ? new ScriptedCaptainScript()
                            .Call("armada_submit_wake_outcome", new { outcome = "Quiet", summary = "Nothing new" })
                            .Say("Own look: nothing changed.")
                        : Promised());

            // Messages and turns are stamped with the real time and wakes with the clock of the test, which stood still since the
            // Admiral started. The first wake has to be asked for after the person's message, as it is with one clock.
            ScriptedCaptainScript Promised()
            {
                TimeSpan behind = DateTimeOffset.UtcNow - clock.GetUtcNow();
                if (behind > TimeSpan.Zero) clock.Advance(behind);
                return new ScriptedCaptainScript().Call("schedule_wake", new { afterMinutes = 10, note = "First check." }).Say("I will check twice.");
            }

            Employee executive = (await client.Executives.CreateAsync(new ExecutiveCreateRequest { Name = "Relia", Template = "SiteReliability" }).ConfigureAwait(false))!;
            Conversation thread = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "Two checks", EmployeeId = executive.Id, CaptainId = captain.Id }).ConfigureAwait(false))!;
            await client.Conversations.SendMessageAsync(thread.Id, "Check the release twice and tell me, also when nothing changed.").ConfigureAwait(false);
            await SaidAsync(client, thread.Id, "I will check twice.", organization).ConfigureAwait(false);

            await LookAsync(client, clock, executive, thread, "First check.").ConfigureAwait(false);
            await SaidAsync(client, thread.Id, "First answer: nothing changed.", organization).ConfigureAwait(false);
            AssertEqual("schedule_wake", String.Join(",", organization.RunsOf(captain.Name)[1].Calls.Where(c => c.IsError).Select(c => c.Tool)), "a forPerson that is no boolean is refused, and only that");
            List<Wake> waiting = (await client.Wakes.EnumerateAsync(new WakeEnumerateRequest { Status = "Waiting" }).ConfigureAwait(false))!.Objects;
            AssertEqual("Second check.", waiting.Single().Note, "the refused call stored no wake");

            await LookAsync(client, clock, executive, thread, "Second check.").ConfigureAwait(false);
            await SaidAsync(client, thread.Id, "Second answer: nothing changed.", organization).ConfigureAwait(false);
            await LookAsync(client, clock, executive, thread, "Own look.").ConfigureAwait(false);
            List<ConversationMessage> said = (await client.Conversations.EnumerateMessagesAsync(thread.Id).ConfigureAwait(false))!.Messages;
            AssertFalse(said.Any(m => m.ContentText == "Own look: nothing changed."), "nobody asked for the last one");
            List<Wake> ended = (await client.Wakes.EnumerateAsync(new WakeEnumerateRequest { Status = "Ended" }).ConfigureAwait(false))!.Objects;
            AssertEqual(3, ended.Count(w => w.Outcome == WakeOutcomeEnum.Quiet && w.Summary == "Nothing new"), "the history has all three");
            AssertTrue(organization.Errors.IsEmpty, String.Join("; ", organization.Errors));
        }

        // Go to the time of the waiting wake with this note, and wait until its turn is over.
        private static async Task LookAsync(ArmadaClient client, SettableTimeProvider clock, Employee executive, Conversation thread, string note)
        {
            Wake? waiting = null;
            await LiveServerSetup.WaitUntilAsync(async () => (waiting = (await client.Wakes.EnumerateAsync(new WakeEnumerateRequest { Status = "Waiting" }).ConfigureAwait(false))!.Objects.SingleOrDefault(w => w.Note == note)) != null, TimeoutMs).ConfigureAwait(false);
            AssertNotNull(waiting, "a wake waits: " + note);
            clock.Advance(waiting!.DueUtc - clock.GetUtcNow().UtcDateTime + TimeSpan.FromSeconds(1));
            // The Admiral looks at its clock every five seconds, or when a wake is asked for or cancelled.
            Wake poke = (await client.Wakes.ScheduleAsync(new ScheduleWakeRequest { EmployeeId = executive.Id, Note = "Far away", AfterMinutes = 20000 }).ConfigureAwait(false))!;
            await client.Wakes.CancelAsync(poke.Id).ConfigureAwait(false);
            AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => (await client.Wakes.GetAsync(waiting.Id).ConfigureAwait(false))?.State == WakeStateEnum.Ended
                && (await client.Conversations.GetAsync(thread.Id).ConfigureAwait(false))!.Conversation!.ActiveTurnId == null, TimeoutMs).ConfigureAwait(false), "it ended: " + note);
        }

        private static async Task<ArmadaClient> SignInAsync(InProcessArmadaServer server)
        {
            string session = (await TestAdmin.SignInAsync(server.Server!).ConfigureAwait(false)).Session;
            return new ArmadaClient(new ArmadaClientOptions(server.BaseUrl) { BearerToken = session });
        }

        private static async Task SaidAsync(ArmadaClient client, string threadId, string text, ScriptedOrganization organization)
        {
            bool said = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                ConversationMessagePage? page = await client.Conversations.EnumerateMessagesAsync(threadId).ConfigureAwait(false);
                return page != null && page.Messages.Any(m => m.ContentText != null && m.ContentText.Contains(text, StringComparison.Ordinal));
            }, TimeoutMs).ConfigureAwait(false);
            AssertTrue(said, "the executive said: " + text + " " + String.Join("; ", organization.Errors));
        }
    }
}
