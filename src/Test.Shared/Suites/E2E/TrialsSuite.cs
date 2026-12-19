namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-3.7 on a live Admiral with the scripted captain: a trial routes a mission to the draft revision, and a shadow run
    /// replays a finished mission read only, refuses every writing tool and lands nothing.
    /// </summary>
    public sealed class TrialsSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.Trials";
        private const int TimeoutMs = 60000;
        private const string TrialMarker = "TRIAL-MARKER";
        private const string ShadowMarker = "SHADOW-MARKER";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                Case("trial_then_shadow_run", "A trial runs a mission under the draft; a shadow run replays it read only, refuses writes and respects MaxShadowReplaysPerDay", TestTags.Positive, TrialThenShadowRunAsync)
            };
            return new TestSuiteDescriptor(SuiteId, "Trials and shadow runs on the scripted captain (AG-3.7)", cases);
        }

        #endregion

        #region Private-Methods

        private static async Task TrialThenShadowRunAsync(ArmadaClient client, InProcessArmadaServer server)
        {
            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(client, "trials", LandingModeEnum.LocalMerge).ConfigureAwait(false);
            Captain captain = await LiveServerSetup.CreateCaptainAsync(client, "trial-captain").ConfigureAwait(false);
            Employee employee = (await client.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Tried", PromptTemplateName = "employee.worker", Duties = new List<DutyEnum> { DutyEnum.Build } }).ConfigureAwait(false))!;
            ScriptedOrganization organization = new ScriptedOrganization();
            organization.Install(server.Server!);
            System.Collections.Concurrent.ConcurrentDictionary<int, string> instructions = new System.Collections.Concurrent.ConcurrentDictionary<int, string>();
            organization.Play(captain.Name, run => (instructions[run.LaunchNumber] = InstructionsOf(run)).Contains(ShadowMarker, StringComparison.Ordinal)
                ? new ScriptedCaptainScript().Call("update_vessel_context", new { vesselId = setup.Vessel.Id, projectContext = "written by a shadow run" }).SubmitResult("Replayed.")
                : new ScriptedCaptainScript().CommitFile("work/" + run.LaunchNumber + ".txt", "work\n").SubmitResult("Done."));

            // A trial on every mission, for one mission: the run gets the draft's instructions and records its revision.
            RetuneResult retuned = (await client.Retune.RetuneAsync(employee.Id, new RetuneRequest
            {
                Instructions = TrialMarker + ": run the tests before you submit.",
                Trial = new RetuneTrialOptions { SharePercent = 100, WindowMissions = 1 }
            }).ConfigureAwait(false))!;
            RetuneTrial trial = retuned.Trial!;
            Mission mission = await RunMissionAsync(client, setup, captain, employee).ConfigureAwait(false);
            AssertEqual(MissionStatusEnum.Complete, mission.Status, mission.FailureReason);
            AssertEqual(trial.RevisionId, mission.RevisionId, "the mission ran under the draft");
            AssertTrue(instructions[organization.RunsOf(captain.Name).Single().LaunchNumber].Contains(TrialMarker, StringComparison.Ordinal), "the run had the draft's instructions");
            await server.Server!.Components.Trials.EvaluateAsync().ConfigureAwait(false);
            RetuneTrial ended = (await client.Retune.GetTrialAsync(trial.Id).ConfigureAwait(false))!;
            AssertEqual(RetuneTrialStateEnum.Finished, ended.State, ended.Summary);
            AssertEqual(1, ended.CandidateRuns);
            AssertEqual(trial.RevisionId, (await client.Employees.GetAsync(employee.Id).ConfigureAwait(false))!.CurrentRevisionId, "a person's inconclusive retune stands");

            // A shadow run replays that mission read only; the tenant may replay one mission a day.
            await server.Server!.Components.Database.Tenants.UpsertEntitlementsAsync(new TenantEntitlements { TenantId = Constants.DefaultTenantId, MaxShadowReplaysPerDay = 1 }).ConfigureAwait(false);
            string before = (await client.Vessels.GetAsync(setup.Vessel.Id).ConfigureAwait(false))!.ProjectContext ?? "";
            RetuneTrial shadow = (await client.Retune.RetuneAsync(employee.Id, new RetuneRequest
            {
                Instructions = ShadowMarker + ": read twice.",
                Trial = new RetuneTrialOptions { Kind = RetuneTrialKindEnum.Shadow, ReplayCount = 1 }
            }).ConfigureAwait(false))!.Trial!;
            AssertEqual(mission.Id, shadow.SourceMissionIds.Single(), "it replays the finished mission");
            bool done = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                await server.Server!.Components.Trials.EvaluateAsync().ConfigureAwait(false);
                return (await client.Retune.GetTrialAsync(shadow.Id).ConfigureAwait(false))!.State != RetuneTrialStateEnum.Running;
            }, TimeoutMs).ConfigureAwait(false);
            if (!done)
            {
                RetuneTrial stuck = (await client.Retune.GetTrialAsync(shadow.Id).ConfigureAwait(false))!;
                List<Mission> replays = stuck.VoyageId == null ? new List<Mission>() : await server.Server!.Components.Database.Missions.EnumerateByVoyageAsync(Constants.DefaultTenantId, stuck.VoyageId).ConfigureAwait(false);
                AssertTrue(false, "the shadow run ended; voyage " + stuck.VoyageId + ", runs " + organization.RunsOf(captain.Name).Count + ", replays: "
                    + String.Join("; ", replays.Select(m => m.Status + " " + m.FailureReason + " " + m.AssignmentBlocker?.Summary)));
            }
            AssertTrue(organization.Errors.IsEmpty, "scripts ran without errors: " + String.Join("; ", organization.Errors));

            ScriptedCaptainRun replay = organization.RunsOf(captain.Name).Single(r => instructions[r.LaunchNumber].Contains(ShadowMarker, StringComparison.Ordinal));
            ScriptedCaptainCall write = replay.Calls.First(c => c.Tool == "update_vessel_context");
            AssertTrue(write.IsError && write.Text.Contains("ShadowRun", StringComparison.Ordinal), "a writing tool is refused: " + write.Text);
            AssertEqual(before, (await client.Vessels.GetAsync(setup.Vessel.Id).ConfigureAwait(false))!.ProjectContext ?? "", "nothing was written");
            RetuneTrial shadowEnded = (await client.Retune.GetTrialAsync(shadow.Id).ConfigureAwait(false))!;
            AssertEqual(1, shadowEnded.CandidateRuns, shadowEnded.Summary);
            Voyage voyage = (await client.Voyages.GetAsync(shadowEnded.VoyageId!).ConfigureAwait(false))!;
            AssertTrue(voyage.IsEvaluation, "a shadow voyage is an evaluation");

            ArmadaApiException limit = await CatchAsync(() => client.Retune.RetuneAsync(employee.Id, new RetuneRequest
            {
                Instructions = ShadowMarker + ": again.",
                Trial = new RetuneTrialOptions { Kind = RetuneTrialKindEnum.Shadow, ReplayCount = 1 }
            })).ConfigureAwait(false);
            AssertTrue(limit.Message.Contains("TenantLimitExceeded", StringComparison.Ordinal) || (limit.Code ?? "").Contains("TenantLimitExceeded", StringComparison.Ordinal), "MaxShadowReplaysPerDay holds: " + limit.Message);

            // One shadow run may not replay without end either.
            server.Settings.Guards.ShadowReplays.Limit = 1;
            await server.Server!.Components.Database.Missions.CreateAsync(new Mission("More work")
            {
                TenantId = Constants.DefaultTenantId, VesselId = setup.Vessel.Id, EmployeeId = employee.Id, EmployeeName = employee.Name, Status = MissionStatusEnum.Complete, CompletedUtc = DateTime.UtcNow
            }).ConfigureAwait(false);
            await CatchAsync(() => client.Retune.RetuneAsync(employee.Id, new RetuneRequest
            {
                Instructions = ShadowMarker + ": and again.",
                Trial = new RetuneTrialOptions { Kind = RetuneTrialKindEnum.Shadow, ReplayCount = 2 }
            })).ConfigureAwait(false);
            List<GuardEvent> trips = (await server.Server!.Components.Database.GuardEvents.EnumeratePageAsync(new EnumerationQuery(10), new ScopedEnumerationFilter(), new GuardEventCriteria()).ConfigureAwait(false)).Objects;
            GuardEvent trip = trips.Single(t => t.Guard == GuardEnum.ShadowReplays);
            AssertEqual("2/1", trip.Used + "/" + trip.Limit);
        }

        private static async Task<Mission> RunMissionAsync(ArmadaClient client, VesselSetup setup, Captain captain, Employee employee)
        {
            DispatchRequest request = new DispatchRequest();
            request.VesselId = setup.Vessel.Id;
            request.Title = "Trial work";
            request.Description = "Scripted work under a trial.";
            request.RequestedCaptainId = captain.Id;
            request.Employee = employee.Id;
            MissionDispatchResult? result = await client.Missions.DispatchAsync(request).ConfigureAwait(false);
            AssertNotNull(result?.Mission, "the mission was dispatched");
            Mission mission = result!.Mission!;
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                mission = (await client.Missions.GetAsync(mission.Id).ConfigureAwait(false))!;
                return mission.Status == MissionStatusEnum.Complete || mission.Status == MissionStatusEnum.LandingFailed
                    || mission.Status == MissionStatusEnum.Failed || mission.Status == MissionStatusEnum.Cancelled;
            }, TimeoutMs).ConfigureAwait(false);
            return mission;
        }

        private static string InstructionsOf(ScriptedCaptainRun run)
        {
            string text = run.Prompt;
            foreach (string name in new[] { "CLAUDE.md", "AGENTS.md" })
            {
                string path = Path.Combine(run.WorkingDirectory, name);
                if (File.Exists(path)) text += "\n" + File.ReadAllText(path);
            }

            return text;
        }

        private static async Task<ArmadaApiException> CatchAsync(Func<Task> act)
        {
            try
            {
                await act().ConfigureAwait(false);
            }
            catch (ArmadaApiException ex)
            {
                return ex;
            }

            throw new AssertionException("expected the server to refuse");
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<ArmadaClient, InProcessArmadaServer, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, async (CancellationToken token) =>
            {
                string dataDirectory = TestTemp.NewDirectory("trials");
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
