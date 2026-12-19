namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The scripted captain that organization suites build on (<see cref="ScriptedOrganization"/>): ten captains run
    /// missions on one Admiral in seconds, the same way every time, and hold conversations, calling its MCP tools with their own tokens and landing what they commit.
    /// </summary>
    public sealed class ScriptedCaptainSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.ScriptedCaptain";
        private const int CaptainCount = 10;
        private const int TimeoutMs = 180000;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("ten_captains_run_in_seconds", "Ten captains each read their mission, commit, submit and land", TestTags.Positive, async (client, server) =>
            {
                VesselSetup setup = await LiveServerSetup.CreateVesselAsync(client, "scripted", LandingModeEnum.LocalMerge).ConfigureAwait(false);
                setup.Vessel.MaxParallelVoyages = CaptainCount;
                setup.Vessel.MaxParallelMissionsPerVoyage = CaptainCount;
                await client.Vessels.UpdateAsync(setup.Vessel.Id, setup.Vessel).ConfigureAwait(false);
                ScriptedOrganization organization = new ScriptedOrganization();
                organization.Install(server.Server!);
                List<Captain> captains = new List<Captain>();
                for (int i = 0; i < CaptainCount; i++)
                {
                    Captain captain = await LiveServerSetup.CreateCaptainAsync(client, "scripted-" + i).ConfigureAwait(false);
                    captains.Add(captain);
                    organization.Play(captain.Name, run => new ScriptedCaptainScript()
                        .Call("mission_status", new { missionId = Regex.Match(run.Prompt, "msn_[0-9A-Za-z_]+").Value })
                        .CommitFile("work/" + captain.Name + ".txt", "By " + captain.Name + "\n")
                        .SubmitResult("Wrote one file."));
                }

                Mission[] missions = await Task.WhenAll(captains.Select(captain => RunMissionAsync(client, setup, captain, "Work"))).ConfigureAwait(false);
                AssertNoErrors(organization);
                foreach (Mission mission in missions)
                    AssertTrue(mission.Status == MissionStatusEnum.Complete, mission.Title + " is " + mission.Status + ": " + mission.FailureReason + " " + mission.AssignmentBlocker?.Summary);
                foreach (Captain captain in captains)
                {
                    ScriptedCaptainRun run = organization.RunsOf(captain.Name).Single();
                    AssertTrue(run.IsMission, "a mission launch");
                    AssertEqual("mission_status,armada_submit_result", String.Join(",", run.Calls.Select(c => c.Tool)), captain.Name + " calls");
                    AssertFalse(run.Calls.Any(c => c.IsError), captain.Name + ": " + String.Join("; ", run.Calls.Select(c => c.Text)));
                }
            }));

            cases.Add(Case("ten_captains_hold_conversations", "Ten captains answer three turns each at once, with the same calls every time", TestTags.Positive, async (client, server) =>
            {
                ScriptedOrganization organization = new ScriptedOrganization();
                organization.Install(server.Server!);
                List<Captain> captains = new List<Captain>();
                for (int i = 0; i < CaptainCount; i++)
                {
                    Captain captain = await LiveServerSetup.CreateCaptainAsync(client, "talking-" + i).ConfigureAwait(false);
                    captains.Add(captain);
                    organization.Play(captain.Name, run => new ScriptedCaptainScript()
                        .Call("enumerate", new { entityType = "captains", maxResults = 25 })
                        .Say("Answer " + run.LaunchNumber + " from " + run.CaptainName));
                }

                await Task.WhenAll(captains.Select(async captain =>
                {
                    Conversation thread = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = captain.Name, CaptainId = captain.Id }).ConfigureAwait(false))!;
                    for (int turn = 1; turn <= 3; turn++)
                        await AskAsync(client, thread, "Question " + turn, "Answer " + turn + " from " + captain.Name).ConfigureAwait(false);
                })).ConfigureAwait(false);
                AssertNoErrors(organization);
                foreach (Captain captain in captains)
                {
                    List<ScriptedCaptainRun> runs = organization.RunsOf(captain.Name);
                    AssertEqual("1,2,3", String.Join(",", runs.Select(r => r.LaunchNumber)), captain.Name + " turns");
                    AssertTrue(runs.All(r => r.Calls.Count == 1 && !r.Calls[0].IsError), captain.Name + " calls");
                }
            }));

            cases.Add(Case("script_reacts_to_a_refusal", "A refused call is an answer the script can branch on, and a script can fail its mission", TestTags.Negative, async (client, server) =>
            {
                VesselSetup setup = await LiveServerSetup.CreateVesselAsync(client, "refused", LandingModeEnum.None).ConfigureAwait(false);
                Captain captain = await LiveServerSetup.CreateCaptainAsync(client, "refused").ConfigureAwait(false);
                ScriptedOrganization organization = new ScriptedOrganization();
                organization.Install(server.Server!);
                organization.Play(captain.Name, new ScriptedCaptainScript()
                    .Call("no_such_tool")
                    .Then(run =>
                    {
                        run.Say(run.LastCall.IsError ? "Refused, so stopping." : "Allowed.");
                        return Task.CompletedTask;
                    })
                    .Exit(3));

                await DispatchAsync(client, setup, captain, "Refused").ConfigureAwait(false);
                AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(organization.RunsOf(captain.Name).Any(r => r.ExitCode != 0)), TimeoutMs).ConfigureAwait(false), "the script ran to its exit");
                ScriptedCaptainRun first = organization.RunsOf(captain.Name)[0];
                AssertEqual("Refused, so stopping.", first.Lines[0], "the branch taken");
                AssertContains("no_such_tool", first.LastCall.Text, "the refusal names the tool");
                AssertEqual(3, first.ExitCode, "exit code");
                AssertNoErrors(organization);
            }));

            cases.Add(Case("turns_use_the_same_scripts", "A conversation turn plays a script, calls a tool and answers with what it said", TestTags.Positive, async (client, server) =>
            {
                Captain captain = await LiveServerSetup.CreateCaptainAsync(client, "office").ConfigureAwait(false);
                ScriptedOrganization organization = new ScriptedOrganization();
                organization.Install(server.Server!);
                organization.Play(captain.Name, run => run.IsMission
                    ? new ScriptedCaptainScript().Exit(1)
                    : new ScriptedCaptainScript().Call("enumerate", new { entityType = "captains", maxResults = 10 }).Say("One captain reports to me."));

                Conversation thread = (await client.Conversations.CreateAsync(new ConversationCreateRequest { Title = "Office", CaptainId = captain.Id }).ConfigureAwait(false))!;
                await AskAsync(client, thread, "Who reports to you?", "One captain reports to me.").ConfigureAwait(false);
                AssertNoErrors(organization);
                ScriptedCaptainRun turn = organization.RunsOf(captain.Name)[0];
                AssertFalse(turn.IsMission, "a turn");
                AssertFalse(turn.LastCall.IsError, turn.LastCall.Text);
                AssertContains(captain.Id, turn.LastCall.Text, "the tool answered with the captain");
            }));

            cases.Add(Case("a_captain_without_a_script_is_an_error", "Launching a captain nobody scripted is recorded, so a test cannot pass by accident", TestTags.Negative, async (client, server) =>
            {
                VesselSetup setup = await LiveServerSetup.CreateVesselAsync(client, "unscripted", LandingModeEnum.None).ConfigureAwait(false);
                Captain captain = await LiveServerSetup.CreateCaptainAsync(client, "unscripted").ConfigureAwait(false);
                ScriptedOrganization organization = new ScriptedOrganization();
                organization.Install(server.Server!);
                await DispatchAsync(client, setup, captain, "Unscripted").ConfigureAwait(false);
                AssertTrue(await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(!organization.Errors.IsEmpty), TimeoutMs).ConfigureAwait(false), "an error is recorded");
                AssertContains(captain.Name, organization.Errors.First(), "it names the captain");
            }));

            cases.Add(Case("no_real_agent_after_a_restart", "A test server launches no real agent CLI, also for work that waits while it starts, and keeps its scripts over a restart", TestTags.Negative, async (client, server) =>
            {
                AssertTrue(server.Server!.RuntimeFactory.Create(AgentRuntimeEnum.ClaudeCode) is TestAgentRuntime, "a stub from the start");
                AssertNotNull(server.Server!.Components.RuntimesCreated, "put in place before the start, when nothing is dispatched yet");
                new ScriptedOrganization().Install(server.Server!);
                for (int restart = 0; restart < 2; restart++)
                {
                    server.Stop();
                    await server.StartAgainAsync().ConfigureAwait(false);
                    AssertTrue(server.Server!.RuntimeFactory.Create(AgentRuntimeEnum.ClaudeCode) is StubCaptainRuntime, "the scripts of the server before it");
                    AssertTrue(server.Server!.RuntimeFactory.Create(AgentRuntimeEnum.Codex) is TestAgentRuntime, "and a stub for the rest");
                }
            }));

            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Scripted captain for organization tests", cases: cases);
        }

        #endregion

        #region Private-Methods

        private static void AssertNoErrors(ScriptedOrganization organization)
        {
            AssertTrue(organization.Errors.IsEmpty, "scripts ran without errors: " + String.Join("; ", organization.Errors));
        }

        private static async Task AskAsync(ArmadaClient client, Conversation thread, string question, string answer)
        {
            await client.Conversations.SendMessageAsync(thread.Id, question).ConfigureAwait(false);
            bool replied = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                ConversationMessagePage? page = await client.Conversations.EnumerateMessagesAsync(thread.Id).ConfigureAwait(false);
                return page != null && page.Messages.Any(m => m.ContentText == answer);
            }, TimeoutMs).ConfigureAwait(false);
            AssertTrue(replied, "the captain answered: " + answer);
        }

        private static async Task<Mission> DispatchAsync(ArmadaClient client, VesselSetup setup, Captain captain, string title)
        {
            DispatchRequest request = new DispatchRequest();
            request.VesselId = setup.Vessel.Id;
            request.Title = title + " " + captain.Name;
            request.Description = "Scripted work for " + captain.Name + ".";
            request.RequestedCaptainId = captain.Id;
            MissionDispatchResult? result = await client.Missions.DispatchAsync(request).ConfigureAwait(false);
            AssertNotNull(result?.Mission, "the mission was dispatched");
            return result!.Mission!;
        }

        private static async Task<Mission> RunMissionAsync(ArmadaClient client, VesselSetup setup, Captain captain, string title)
        {
            Mission mission = await DispatchAsync(client, setup, captain, title).ConfigureAwait(false);
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                mission = (await client.Missions.GetAsync(mission.Id).ConfigureAwait(false))!;
                return mission.Status == MissionStatusEnum.Complete || mission.Status == MissionStatusEnum.LandingFailed
                    || mission.Status == MissionStatusEnum.Failed || mission.Status == MissionStatusEnum.Cancelled;
            }, TimeoutMs).ConfigureAwait(false);
            return mission;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<ArmadaClient, InProcessArmadaServer, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, async (CancellationToken token) =>
            {
                string dataDirectory = TestTemp.NewDirectory("scripted-captain");
                DatabaseSettings database = new DatabaseSettings();
                database.Type = DatabaseTypeEnum.Sqlite;
                database.Filename = Path.Combine(dataDirectory, "armada.db");
                using (InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDirectory, database).ConfigureAwait(false))
                {
                    ArmadaClientOptions options = new ArmadaClientOptions(server.BaseUrl);
                    options.BearerToken = server.AdminToken;
                    using (ArmadaClient client = new ArmadaClient(options))
                    {
                        await body(client, server).ConfigureAwait(false);
                    }
                }
            }, tags: new[] { tag });
        }

        #endregion
    }
}
