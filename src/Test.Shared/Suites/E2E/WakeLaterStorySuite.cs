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
                new TestCaseDescriptor(SuiteId, "asked_later_and_restarted", "An executive that is asked to check later sets a wake, the Admiral restarts, and the wake checks, acts and tells the person", StoryAsync, tags: new[] { TestTags.EndToEnd, TestTags.Positive })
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
