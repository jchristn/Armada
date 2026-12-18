namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The exit of Phase 2 (AG-2.48) on the scripted captain: a VP of Product made from the template with Dispatch on a test
    /// fleet and two captains dispatches inside its reach without a proposal, proposes outside it and the proposal is pushed to
    /// the person's phone, and a freeze placed during the voyage holds across a restart of the Admiral.
    /// </summary>
    public sealed class PhaseTwoExitSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.PhaseTwoExit";
        private const int TimeoutMs = 120000;
        private const string LoginQuestion = "Fix the login bug on the product site.";
        private const string BillingQuestion = "Land the billing fix as well.";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Phase 2 exit on the scripted captain (AG-2.48)", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(SuiteId, "vp_of_product_exit", "A VP of Product dispatches inside its reach, proposes outside it to the phone, and its freeze holds across a restart", ExitAsync, tags: new[] { TestTags.Positive })
            });
        }

        private static async Task ExitAsync(CancellationToken token)
        {
            string dataDirectory = TestTemp.NewDirectory("phase-two-exit");
            DatabaseSettings database = await DatabaseAsync(dataDirectory).ConfigureAwait(false);
            // A busy test machine must not hold the launch back for memory: this is about the freeze.
            using InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDirectory, database, s => s.MinAvailableMemoryBytesForLaunch = 0).ConfigureAwait(false);
            ScriptedOrganization organization = new ScriptedOrganization();
            organization.Install(server.Server!);
            ArmadaClient person = Person(server);
            try
            {
                // A test fleet and a vessel outside it, two captains, and a phone.
                VesselSetup inside = await LiveServerSetup.CreateVesselAsync(person, "product", LandingModeEnum.None).ConfigureAwait(false);
                VesselSetup outside = await LiveServerSetup.CreateVesselAsync(person, "billing", LandingModeEnum.MergeAndPush).ConfigureAwait(false);
                Captain office = await LiveServerSetup.CreateCaptainAsync(person, "office").ConfigureAwait(false);
                Captain builder = await LiveServerSetup.CreateCaptainAsync(person, "builder").ConfigureAwait(false);
                string phone = "ExponentPushToken[" + Guid.NewGuid().ToString("N") + "]";
                await person.Push.RegisterAsync(new PushDeviceRegisterRequest { Platform = PushPlatformEnum.Ios, ExpoPushToken = phone, DeviceName = "Phone" }).ConfigureAwait(false);

                // 1. The VP of Product from the template, with Dispatch on the test fleet.
                ExecutiveTemplateList templates = (await person.Executives.GetTemplatesAsync().ConfigureAwait(false))!;
                AssertTrue(templates.Templates.Any(t => t.Id == "VpOfProduct"), "the template is offered");
                Employee vp = (await person.Executives.CreateAsync(new ExecutiveCreateRequest
                {
                    Name = "VP of Product",
                    Template = "VpOfProduct",
                    StartingPoint = ExecutiveStartingPointEnum.Dispatch,
                    Reach = new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Fleet, inside.Fleet.Id) }
                }).ConfigureAwait(false))!;
                AssertTrue(vp.HasOffice, "an executive");

                // Missions wait at a gate, so the voyage is still running when the freeze comes.
                TaskCompletionSource gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                ScriptedCaptainScript work = new ScriptedCaptainScript().WaitFor(gate.Task).CommitFile("fix.txt", "fixed").SubmitResult("Fixed the login page.");
                // Each question is answered once, by the turn that first reads it; any other turn (a notice, a follow-up) only
                // acknowledges, so the order turns run in does not matter.
                Dictionary<string, ScriptedCaptainScript> answers = new Dictionary<string, ScriptedCaptainScript>(StringComparer.Ordinal)
                {
                    [LoginQuestion] = new ScriptedCaptainScript().Call("dispatch", Dispatch(inside.Vessel.Id, "Fix the login page")).Say("On it."),
                    [BillingQuestion] = new ScriptedCaptainScript().Call("dispatch", Dispatch(outside.Vessel.Id, "Land the billing fix")).Say("I asked for that one.")
                };
                Dictionary<string, ScriptedCaptainRun> answered = new Dictionary<string, ScriptedCaptainRun>(StringComparer.Ordinal);
                object answering = new object();
                foreach (Captain captain in new[] { office, builder })
                    organization.Play(captain.Name, run =>
                    {
                        if (run.IsMission) return work;
                        lock (answering)
                        {
                            foreach (KeyValuePair<string, ScriptedCaptainScript> answer in answers)
                            {
                                if (answered.ContainsKey(answer.Key) || !run.Prompt.Contains(answer.Key, StringComparison.Ordinal)) continue;
                                answered[answer.Key] = run;
                                return answer.Value;
                            }
                        }
                        return new ScriptedCaptainScript().Say("Noted.");
                    });

                Conversation conversation = (await person.Conversations.CreateAsync(new ConversationCreateRequest { EmployeeId = vp.Id, CaptainId = office.Id, Title = "Exit" }).ConfigureAwait(false))!;

                // 2. An issue inside its reach: it dispatches, with no proposal.
                await AskAsync(person, organization, conversation.Id, LoginQuestion, "On it.").ConfigureAwait(false);
                ScriptedCaptainRun first = answered[LoginQuestion];
                AssertFalse(first.Calls[0].IsError || first.Calls[0].Text.Contains("Proposed as", StringComparison.Ordinal), "dispatched: " + first.Calls[0].Text);
                DatabaseDriver db = server.Server!.Components.Database;
                AssertEqual(0, (await db.Proposals.EnumerateByConversationAsync(Constants.DefaultTenantId, conversation.Id, null).ConfigureAwait(false)).Count, "no proposal");
                Mission mission = await SingleMissionAsync(db, inside.Vessel.Id).ConfigureAwait(false);
                AssertEqual(vp.Id, (await db.Lineages.ReadAsync(mission.LineageId!).ConfigureAwait(false))!.RootEmployeeId, "in the executive's lineage");

                // 3. Landing outside its reach: a proposal, pushed to the phone.
                await AskAsync(person, organization, conversation.Id, BillingQuestion, "I asked for that one.").ConfigureAwait(false);
                ScriptedCaptainRun second = answered[BillingQuestion];
                AssertContains("Proposed as", second.Calls[0].Text, "outside its reach");
                Proposal proposal = (await db.Proposals.EnumerateByConversationAsync(Constants.DefaultTenantId, conversation.Id, ProposalStatusEnum.Pending).ConfigureAwait(false)).Single();
                AssertEqual(AuthorityKindEnum.Dispatch, proposal.MissingKind, "what is missing");
                await server.Server.PushNotifications!.WaitForIdleAsync().WaitAsync(TimeSpan.FromSeconds(30)).ConfigureAwait(false);
                RecordingPushTransport push = (RecordingPushTransport)server.Server.PushTransport!;
                PushMessage pushed = push.Messages.Single(m => m.To == phone && m.Data.Kind == PushNotificationKinds.Proposal);
                AssertEqual(proposal.Id, pushed.Data.EntityId, "the proposal arrives on the phone");
                AssertEqual(0, (await db.Missions.EnumerateAsync().ConfigureAwait(false)).Count(m => m.VesselId == outside.Vessel.Id), "nothing ran outside its reach");

                // 4. Freeze it during the voyage, then restart the Admiral.
                AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => (await db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!.Status == MissionStatusEnum.InProgress, TimeoutMs).ConfigureAwait(false), "the voyage runs");
                FreezeDetail frozen = (await person.Freezes.CreateAsync(new FreezeRequest { Scope = FreezeScopeEnum.Subtree, ScopeId = vp.Id, Reason = "Exit check" }).ConfigureAwait(false))!;
                AssertEqual(FreezeStateEnum.Active, frozen.Freeze.State);

                person.Dispose();
                server.Stop();
                await server.StartAgainAsync().ConfigureAwait(false);
                organization.Install(server.Server!);
                person = Person(server);
                db = server.Server!.Components.Database;
                gate.TrySetResult();

                // The freeze holds: it is in force, the mission does not start again, and the dispatcher says why it waits.
                AssertEqual(FreezeStateEnum.Active, (await person.Freezes.GetAsync(frozen.Freeze.Id).ConfigureAwait(false))!.Freeze.State);
                int launches = organization.Runs.Count(r => r.IsMission);
                await Task.Delay(5000, token).ConfigureAwait(false);
                AssertEqual(launches, organization.Runs.Count(r => r.IsMission), "nothing of the frozen executive starts after the restart");
                Mission after = (await db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!;
                AssertEqual(MissionStatusEnum.Pending, after.Status, "the stopped mission waits");
                MissionAssignmentBlocker? blocker = (await ((MissionService)server.Server.Components.MissionService).Context.MissionAdmissionPipeline.EvaluateReadinessAdmissionAsync(after, token).ConfigureAwait(false)).Blocker;
                AssertEqual(MissionAssignmentBlockerReasonEnum.Frozen, blocker?.Reason, "it waits because of the freeze");
                AssertTrue((await db.Events.EnumerateByMissionAsync(mission.Id, 50, token).ConfigureAwait(false)).Any(e => e.EventType == "mission.held_by_freeze"), "the recovery owner held it (frozen_stage_held)");

                AssertEqual(ProposalStatusEnum.Pending, (await db.Proposals.ReadAsync(Constants.DefaultTenantId, proposal.Id).ConfigureAwait(false))!.Status, "the proposal waits across the restart");

                // Released, the work starts again where it stopped.
                await person.Freezes.ReleaseAsync(frozen.Freeze.Id, "Checked").ConfigureAwait(false);
                bool resumed = await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(organization.Runs.Count(r => r.IsMission) > launches), TimeoutMs).ConfigureAwait(false);
                if (!resumed) AssertTrue(false, "the mission starts again after the release: " + await DescribeAsync(server, mission.Id, token).ConfigureAwait(false));
                AssertTrue(await LiveServerSetup.WaitUntilAsync(async () => MissionStateMachine.IsTerminalOrPostWork((await db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!.Status), TimeoutMs).ConfigureAwait(false),
                    "the mission produces its work: " + (await db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!.Status);
                MissionStatusEnum produced = (await db.Missions.ReadAsync(mission.Id).ConfigureAwait(false))!.Status;
                AssertTrue(produced != MissionStatusEnum.Failed && produced != MissionStatusEnum.Cancelled, "the work succeeded: " + produced);
            }
            finally
            {
                person.Dispose();
            }
        }

        private static async Task<string> DescribeAsync(InProcessArmadaServer server, string missionId, CancellationToken token)
        {
            DatabaseDriver db = server.Server!.Components.Database;
            Mission m = (await db.Missions.ReadAsync(missionId, token).ConfigureAwait(false))!;
            MissionAssignmentBlocker? blocker = (await ((MissionService)server.Server.Components.MissionService).Context.MissionAdmissionPipeline.EvaluateReadinessAdmissionAsync(m, token).ConfigureAwait(false)).Blocker;
            string waits = String.Join(" | ", (await db.MissionWaitIntervals.EnumerateByMissionAsync(missionId, null, token).ConfigureAwait(false)).Select(w => w.Gate + ":" + w.Detail + (w.EndedUtc.HasValue ? "(ended)" : "")));
            string events = String.Join(" | ", (await db.Events.EnumerateByMissionAsync(missionId, 30, token).ConfigureAwait(false)).OrderBy(e => e.CreatedUtc).Select(e => e.EventType + ":" + e.Message));
            return m.Status + "; blocker " + blocker?.Reason + "; waits " + waits + "; events " + events;
        }

        // The configured provider: a SQLite file in the data directory, or the shared PostgreSQL test database, reset.
        private static async Task<DatabaseSettings> DatabaseAsync(string dataDirectory)
        {
            if (TestDatabaseConfig.IsSqlite) return new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDirectory, "armada.db") };
            TestDatabase prepared = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            prepared.Dispose();
            return TestDatabaseConfig.BuildSettings(TestDatabaseConfig.BaseDatabaseName + "_shared");
        }

        private static ArmadaClient Person(InProcessArmadaServer server)
        {
            ArmadaClientOptions options = new ArmadaClientOptions(server.BaseUrl) { Token = server.Admin.Session, Elevation = server.Admin.Elevation };
            return new ArmadaClient(options);
        }

        private static object Dispatch(string vesselId, string title)
        {
            return new { title, vesselId, missions = new[] { new { title, description = title + ", and say what changed." } } };
        }

        private static async Task AskAsync(ArmadaClient person, ScriptedOrganization organization, string conversationId, string question, string answer)
        {
            await person.Conversations.SendMessageAsync(conversationId, question).ConfigureAwait(false);
            bool replied = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                ConversationMessagePage? page = await person.Conversations.EnumerateMessagesAsync(conversationId).ConfigureAwait(false);
                return page != null && page.Messages.Any(m => m.ContentText == answer);
            }, TimeoutMs).ConfigureAwait(false);
            AssertTrue(replied, "the executive answered: " + answer + " " + String.Join("; ", organization.Errors));
        }

        private static async Task<Mission> SingleMissionAsync(DatabaseDriver db, string vesselId)
        {
            Mission? found = null;
            AssertTrue(await LiveServerSetup.WaitUntilAsync(async () =>
            {
                found = (await db.Missions.EnumerateAsync().ConfigureAwait(false)).SingleOrDefault(m => m.VesselId == vesselId);
                return found != null;
            }, TimeoutMs).ConfigureAwait(false), "a mission on the vessel");
            return found!;
        }
    }
}
