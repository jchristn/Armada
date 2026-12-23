namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Client;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Parallel slices end to end (R17-5.16), on a live Admiral with real git and the scripted stub captain: the stub
    /// Architect plans two slices, and the cases prove that disjoint slices run at the same time in two docks, that
    /// overlapping slices run in plan order (the later one waits with SliceOverlap), and that a merge-queue conflict
    /// between two slices sends the later one back for rework instead of failing the voyage.
    /// </summary>
    public sealed class ParallelSlicesSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string Suite = "E2E.ParallelSlices";
        private const int LiveTimeoutMs = 240000;
        private readonly StubCaptainBehavior _Behavior = new StubCaptainBehavior();
        private readonly ConcurrentDictionary<string, ParallelSliceScenario> _Scenarios = new ConcurrentDictionary<string, ParallelSliceScenario>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ParallelSlicesSuite()
        {
            _Behavior.OnMission = launch =>
            {
                string text = LaunchText(launch);
                ParallelSliceScenario? scenario = _Scenarios.Values.FirstOrDefault(s => s.Owns(text));
                if (scenario == null) return new StubMissionScript();
                return scenario.Run(launch, text);
            };
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("disjoint_slices_run_concurrently", "Two disjoint slices run at the same time in two docks, and the voyage completes with both", async (c, fx) =>
            {
                ParallelSliceScenario scenario = new ParallelSliceScenario();
                scenario.Slices.Add(Slice("A", "src/alpha.txt", "alpha\n", "src/alpha.txt"));
                scenario.Slices.Add(Slice("B", "src/beta.txt", "beta\n", "src/beta.txt"));
                scenario.LiveTogether = new CountdownEvent(2);
                Voyage voyage = await StartAsync(c, scenario, LandingModeEnum.LocalMerge, 4).ConfigureAwait(false);

                List<Mission> missions = await WaitForVoyageAsync(c, fx, voyage.Id, scenario).ConfigureAwait(false);
                AssertTrue(scenario.Overlapped, "both slice Workers were live at the same time: " + String.Join("; ", scenario.Launches));
                AssertEqual(2, scenario.WorkerDocks.Count, "two slice Workers ran");
                AssertNotEqual(scenario.WorkerDocks["A"], scenario.WorkerDocks["B"], "each slice ran in its own dock");
                List<Mission> roots = missions.Where(m => m.ArchitectPlanIndex.HasValue && m.Duty == DutyEnum.Build).OrderBy(m => m.ArchitectPlanIndex).ToList();
                AssertTrue(roots.Count >= 2, "two slice roots");
                AssertNotEqual(roots[0].BranchName, roots[1].BranchName, "each slice has its own branch");
                AssertTrue(roots[0].StartedUtc < roots[1].CompletedUtc && roots[1].StartedUtc < roots[0].CompletedUtc, "their wall-clock windows overlap: "
                    + String.Join("; ", roots.Take(2).Select(r => r.Title + " " + r.Status + " " + r.StartedUtc?.ToString("O") + " to " + r.CompletedUtc?.ToString("O"))));
            }));

            cases.Add(Case("overlapping_slices_run_in_plan_order", "A slice that reads what an earlier slice owns runs after it; the later one waits with SliceOverlap", async (c, fx) =>
            {
                // Contract v4 already refuses two siblings that own the same path, so the overlap a plan can carry is a read.
                ParallelSliceScenario scenario = new ParallelSliceScenario();
                scenario.Slices.Add(Slice("A", "src/shared.txt", "alpha\n", "src/shared.txt"));
                ParallelSliceSpec reader = Slice("B", "src/reader.txt", "beta\n", "src/reader.txt");
                reader.ReadsPaths.Add("src/shared.txt");
                scenario.Slices.Add(reader);
                scenario.Held.Add("A");
                Voyage voyage = await StartAsync(c, scenario, LandingModeEnum.LocalMerge, 4).ConfigureAwait(false);

                Mission? waiting = null;
                bool blocked = await LiveServerSetup.WaitUntilAsync(async () =>
                {
                    List<Mission> now = await VoyageMissionsAsync(c, voyage.Id).ConfigureAwait(false);
                    waiting = now.FirstOrDefault(m => m.ArchitectPlanIndex == 1 && m.Duty == DutyEnum.Build);
                    if (waiting == null) return false;
                    Mission? read = await c.Missions.GetAsync(waiting.Id).ConfigureAwait(false);
                    waiting = read;
                    return read?.AssignmentBlocker?.Reason == MissionAssignmentBlockerReasonEnum.SliceOverlap;
                }, LiveTimeoutMs).ConfigureAwait(false);
                scenario.HoldGate.Set();
                AssertTrue(blocked, "the later slice waits with SliceOverlap while the earlier one runs (now " + waiting?.Status + " " + waiting?.AssignmentBlocker?.Reason + "): " + String.Join("; ", scenario.Launches));
                AssertContains("one owns what the other reads (src/shared.txt)", waiting!.AssignmentBlocker!.Summary ?? "", "the blocker names the overlap");

                List<Mission> missions = await WaitForVoyageAsync(c, fx, voyage.Id, scenario).ConfigureAwait(false);
                AssertTrue(scenario.WorkerWindows["B"][0] >= scenario.WorkerWindows["A"][1], "slice B's Worker started after slice A's Worker finished");
                AssertTrue(scenario.JudgeLaunches.ContainsKey("A") && scenario.WorkerWindows["B"][0] > scenario.JudgeLaunches["A"],
                    "slice B's Worker started after slice A's last stage (its Judge) ran: " + String.Join("; ", scenario.Launches));
            }));

            cases.Add(Case("integration_conflict_produces_rework", "Two slices that change the same line land through the merge queue; the later one is sent back for rework and the voyage completes", async (c, fx) =>
            {
                ParallelSliceScenario scenario = new ParallelSliceScenario();
                // Both claim different files but write the same one, as a model that ignores its ownership would.
                scenario.Slices.Add(Slice("A", "CONFLICT.md", "alpha line\n", "docs/alpha.md"));
                scenario.Slices.Add(Slice("B", "CONFLICT.md", "beta line\n", "docs/beta.md"));
                Voyage voyage = await StartAsync(c, scenario, LandingModeEnum.MergeQueue, 4).ConfigureAwait(false);

                List<Mission> missions = await WaitForVoyageAsync(c, fx, voyage.Id, scenario, drainMergeQueue: true).ConfigureAwait(false);
                AssertTrue(scenario.ConflictReworks >= 1, "a rework Worker merged the conflict: " + String.Join("; ", scenario.Launches));
                Mission? rework = missions.FirstOrDefault(m => m.ReworkRound > 0 && (m.Description ?? "").Contains("after a landing conflict", StringComparison.Ordinal));
                AssertNotNull(rework, "the rework mission carries the conflict section");
                AssertContains("CONFLICT.md", rework!.Description ?? "", "the conflicted file is attached");
                AssertFalse(missions.Any(m => m.Status == MissionStatusEnum.LandingFailed), "no slice ended LandingFailed");
                EnumerationResult<ArmadaEvent>? events = await c.Events.ListAsync(new ArmadaPageQuery(50).With("type", "mission.landing_conflict_rework")).ConfigureAwait(false);
                AssertTrue(events != null && events.Objects.Any(e => e.VoyageId == voyage.Id), "a mission.landing_conflict_rework event was recorded");
            }));

            cases.Add(Case("conflict_found_before_the_queue_produces_rework", "The earlier slice has landed before the later one reaches its landing: the landing's own target integration meets the conflict, and the later slice is still sent back for rework", async (c, fx) =>
            {
                ParallelSliceScenario scenario = new ParallelSliceScenario();
                scenario.Slices.Add(Slice("A", "CONFLICT.md", "alpha line\n", "docs/alpha.md"));
                scenario.Slices.Add(Slice("B", "CONFLICT.md", "beta line\n", "docs/beta.md"));
                scenario.Held.Add("B");
                Voyage voyage = await StartAsync(c, scenario, LandingModeEnum.MergeQueue, 4).ConfigureAwait(false);
                bool landed = await LiveServerSetup.WaitUntilAsync(async () =>
                {
                    try { await c.MergeQueue.ProcessAllAsync().ConfigureAwait(false); }
                    catch (ArmadaApiException) { }
                    return scenario.WorkerDocks.ContainsKey("B") && LiveServerSetup.Git(scenario.BarePath, out string _, "cat-file", "-e", "main:CONFLICT.md") == 0;
                }, LiveTimeoutMs).ConfigureAwait(false);
                scenario.HoldGate.Set();
                AssertTrue(landed, "slice A landed while slice B's Worker was still running: " + String.Join("; ", scenario.Launches));

                List<Mission> missions = await WaitForVoyageAsync(c, fx, voyage.Id, scenario, drainMergeQueue: true).ConfigureAwait(false);
                AssertTrue(scenario.ConflictReworks >= 1, "a rework Worker merged the conflict: " + String.Join("; ", scenario.Launches));
                AssertFalse(missions.Any(m => m.Status == MissionStatusEnum.LandingFailed), "no slice ended LandingFailed");
                string log = Path.Combine(fx.TempDir, "fixture-warnings.log");
                AssertFalse(File.Exists(log) && File.ReadAllText(log).Contains("without recording a merge queue entry", StringComparison.Ordinal), "the handoff left its merge queue entry");
            }));

            cases.Add(Case("websocket_update_pipeline_parallel_slices", "WebSocket update_pipeline sets MaxParallelSlices, keeps it when omitted and clears it with an explicit null", async (c, fx) =>
            {
                Pipeline pipeline = new Pipeline { Name = "WsParallel" + ClientContract.Suffix(), Stages = new List<PipelineStage> { new PipelineStage { EmployeeName = "Worker", Order = 1 } } };
                pipeline = (await c.Pipelines.CreateAsync(pipeline).ConfigureAwait(false))!;
                AssertNull(pipeline.MaxParallelSlices, "a new pipeline uses the server setting");
                using (WebSocketTestClient ws = await WebSocketTestClient.ConnectAsync(fx.RestPort, null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + fx.AdminToken }).ConfigureAwait(false))
                {
                    await SendAsync(ws, pipeline.Name, new Dictionary<string, object?> { ["MaxParallelSlices"] = 3 }).ConfigureAwait(false);
                    AssertEqual(3, (await c.Pipelines.GetAsync(pipeline.Name).ConfigureAwait(false))?.MaxParallelSlices, "set");
                    await SendAsync(ws, pipeline.Name, new Dictionary<string, object?> { ["Description"] = "kept" }).ConfigureAwait(false);
                    AssertEqual(3, (await c.Pipelines.GetAsync(pipeline.Name).ConfigureAwait(false))?.MaxParallelSlices, "kept when omitted");
                    await SendAsync(ws, pipeline.Name, new Dictionary<string, object?> { ["MaxParallelSlices"] = null }).ConfigureAwait(false);
                    AssertNull((await c.Pipelines.GetAsync(pipeline.Name).ConfigureAwait(false))?.MaxParallelSlices, "an explicit null clears it");
                }

                await c.Pipelines.DeleteAsync(pipeline.Name).ConfigureAwait(false);
            }));

            cases.Add(new TestCaseDescriptor(
                suiteId: Suite,
                caseId: "restart_during_parallel_slices_resumes_both",
                displayName: "The Admiral restarts while two slices run: after the restart both slices run again and the voyage completes",
                executeAsync: (CancellationToken ct) => RestartDuringParallelSlicesAsync(),
                tags: new List<string> { TestTags.EndToEnd }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Parallel Slices (live)", cases: cases);
        }

        #endregion

        #region Private-Methods

        private async Task RestartDuringParallelSlicesAsync()
        {
            string dataDir = TestTemp.NewDirectory("parallel_slices_restart");
            DatabaseSettings db = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(dataDir, "armada.db") };
            ParallelSliceScenario scenario = new ParallelSliceScenario();
            scenario.Slices.Add(Slice("A", "src/alpha.txt", "alpha\n", "src/alpha.txt"));
            scenario.Slices.Add(Slice("B", "src/beta.txt", "beta\n", "src/beta.txt"));
            scenario.LiveTogether = new CountdownEvent(2);
            scenario.Held.Add("A");
            scenario.Held.Add("B");
            try
            {
                using (InProcessArmadaServer server = await InProcessArmadaServer.StartAsync(dataDir, db).ConfigureAwait(false))
                {
                    StubCaptainRuntime.Install(server.Server!, _Behavior);
                    string voyageId;
                    using (ArmadaClient before = Connect(server))
                    {
                        Voyage voyage = await StartAsync(before, scenario, LandingModeEnum.LocalMerge, 4).ConfigureAwait(false);
                        voyageId = voyage.Id;
                        bool bothLive = await LiveServerSetup.WaitUntilAsync(() => Task.FromResult(scenario.Overlapped), LiveTimeoutMs).ConfigureAwait(false);
                        AssertTrue(bothLive, "both slice Workers were live before the restart: " + String.Join("; ", scenario.Launches));
                    }

                    // Restart with both slices mid-flight. The held launches belong to the stopped Admiral; the relaunches
                    // after the restart are not held.
                    server.Stop();
                    scenario.Held.Clear();
                    await server.StartAgainAsync().ConfigureAwait(false);
                    StubCaptainRuntime.Install(server.Server!, _Behavior);

                    using (ArmadaClient after = Connect(server))
                    {
                        List<Mission> missions = await WaitForVoyageAsync(after, null, voyageId, scenario).ConfigureAwait(false);
                        foreach (string key in new[] { "A", "B" })
                        {
                            int launches = scenario.Launches.Count(l => l.StartsWith("worker " + key + " ", StringComparison.Ordinal));
                            AssertTrue(launches >= 2, "slice " + key + " ran again after the restart (" + launches + " launches): " + String.Join("; ", scenario.Launches));
                        }
                        AssertFalse(missions.Any(m => m.Status == MissionStatusEnum.Failed || m.Status == MissionStatusEnum.LandingFailed), "no slice failed");
                    }
                }
            }
            finally
            {
                scenario.HoldGate.Set();
            }
        }

        private static async Task SendAsync(WebSocketTestClient ws, string name, Dictionary<string, object?> data)
        {
            int before = ws.Received().Count;
            await ws.SendAsync(new { Route = "command", action = "update_pipeline", id = name, data = data }).ConfigureAwait(false);
            string? reply = await ws.WaitForAfterAsync(before, m => m.Contains("\"update_pipeline\"", StringComparison.Ordinal) && (m.Contains("command.result", StringComparison.Ordinal) || m.Contains("command.error", StringComparison.Ordinal))).ConfigureAwait(false);
            AssertNotNull(reply, "a WebSocket reply to update_pipeline");
            AssertFalse(reply!.Contains("command.error", StringComparison.Ordinal), reply);
        }

        private static ArmadaClient Connect(InProcessArmadaServer server)
        {
            ArmadaClientOptions options = new ArmadaClientOptions(server.BaseUrl);
            options.BearerToken = server.AdminToken;
            return new ArmadaClient(options);
        }

        private static ParallelSliceSpec Slice(string key, string file, string content, params string[] owned)
        {
            return new ParallelSliceSpec { Key = key, FilePath = file, Content = content, OwnedPaths = owned.ToList() };
        }

        private static string LaunchText(StubMissionLaunch launch)
        {
            string text = launch.Prompt ?? "";
            try
            {
                string instructions = Path.Combine(launch.WorkingDirectory, MissionPromptBuilder.GetInstructionsFileName("ClaudeCode"));
                if (File.Exists(instructions)) text += "\n" + File.ReadAllText(instructions);
            }
            catch (IOException) { }
            return text;
        }

        private async Task<Voyage> StartAsync(ArmadaClient c, ParallelSliceScenario scenario, LandingModeEnum landing, int captains)
        {
            _Scenarios[scenario.Token] = scenario;
            for (int i = 0; i < captains; i++) await LiveServerSetup.CreateCaptainAsync(c, "slices-" + i).ConfigureAwait(false);
            VesselSetup setup = await LiveServerSetup.CreateVesselAsync(c, "slices", landing).ConfigureAwait(false);
            scenario.BarePath = setup.BarePath;

            Pipeline pipeline = new Pipeline();
            pipeline.Name = "ParallelSlices" + ClientContract.Suffix();
            pipeline.JudgeStrength = JudgeStrengthPolicyEnum.Off;
            pipeline.MaxArchitectSlices = 0;
            pipeline.MaxParallelSlices = 2;
            pipeline.Stages = new List<PipelineStage>
            {
                new PipelineStage { EmployeeName = "Architect", Order = 1 },
                new PipelineStage { EmployeeName = "Worker", Order = 2 },
                new PipelineStage { EmployeeName = "Judge", Order = 3 }
            };
            pipeline = (await c.Pipelines.CreateAsync(pipeline).ConfigureAwait(false))!;
            AssertEqual(2, pipeline.MaxParallelSlices, "the pipeline stores MaxParallelSlices");

            VoyageCreateRequest create = new VoyageCreateRequest();
            create.Title = "Parallel slices " + scenario.Token;
            create.VesselId = setup.Vessel.Id;
            create.Pipeline = pipeline.Name;
            create.Missions.Add(new DispatchRequest { VesselId = setup.Vessel.Id, Title = "Plan " + scenario.Token, Description = "Split " + scenario.Token + " into slices." });
            Voyage voyage = (await c.Voyages.CreateAsync(create).ConfigureAwait(false))!;
            AssertEqual(2, (await c.Voyages.GetAsync(voyage.Id).ConfigureAwait(false))?.MaxParallelSlices, "the voyage copies MaxParallelSlices");
            return voyage;
        }

        private async Task<List<Mission>> WaitForVoyageAsync(ArmadaClient c, E2EServerFixture? fx, string voyageId, ParallelSliceScenario scenario, bool drainMergeQueue = false)
        {
            Voyage? voyage = null;
            bool done = await LiveServerSetup.WaitUntilAsync(async () =>
            {
                if (drainMergeQueue)
                {
                    try { await c.MergeQueue.ProcessAllAsync().ConfigureAwait(false); }
                    catch (ArmadaApiException) { }
                }
                voyage = await c.Voyages.GetAsync(voyageId).ConfigureAwait(false);
                return voyage != null && (voyage.Status == VoyageStatusEnum.Complete || voyage.Status == VoyageStatusEnum.Failed || voyage.Status == VoyageStatusEnum.Cancelled);
            }, LiveTimeoutMs).ConfigureAwait(false);
            List<Mission> missions = await VoyageMissionsAsync(c, voyageId).ConfigureAwait(false);
            if (!done || voyage?.Status != VoyageStatusEnum.Complete)
            {
                for (int i = 0; i < missions.Count; i++)
                    if (missions[i].Status == MissionStatusEnum.Pending) missions[i] = await c.Missions.GetAsync(missions[i].Id).ConfigureAwait(false) ?? missions[i];
                string detail = String.Join("\n", missions.OrderBy(m => m.CreatedUtc).Select(m => "  " + m.Title + " [" + m.EmployeeName + "] " + m.Status
                    + (m.AssignmentBlocker != null ? " blocked " + m.AssignmentBlocker.Reason + " (" + m.AssignmentBlocker.Summary + ")" : "") + (String.IsNullOrEmpty(m.FailureReason) ? "" : " : " + m.FailureReason)));
                string errors = String.Join("; ", _Behavior.Errors.Concat(scenario.Errors));
                string log = fx == null ? "" : Path.Combine(fx.TempDir, "fixture-warnings.log");
                string warnings = fx != null && File.Exists(log) ? String.Join("\n", File.ReadAllLines(log).Reverse().Take(40).Reverse()) : "(no log)";
                errors += "\nserver warnings:\n" + warnings;
                throw new AssertionException("voyage " + voyageId + " ended " + (voyage?.Status.ToString() ?? "unknown") + (done ? "" : " (timed out)")
                    + "\n" + detail + "\nlaunches: " + String.Join("; ", scenario.Launches) + "\nerrors: " + errors);
            }

            return missions;
        }

        private static async Task<List<Mission>> VoyageMissionsAsync(ArmadaClient c, string voyageId)
        {
            List<Mission> missions = new List<Mission>();
            for (int pageNumber = 1; pageNumber <= 20; pageNumber++)
            {
                EnumerationResult<Mission>? page = await c.Missions.ListAsync(new ArmadaPageQuery(new PagedQuery { Skip = (pageNumber - 1) * 100, MaxResults = 100 }).With("voyageId", voyageId)).ConfigureAwait(false);
                if (page == null || page.Objects.Count == 0) break;
                missions.AddRange(page.Objects);
                if (page.ContinuationToken == null) break;
            }

            return missions;
        }

        private TestCaseDescriptor Case(string id, string name, Func<ArmadaClient, E2EServerFixture, Task> body)
        {
            return ClientContract.Case(Suite, this, id, name, body, fx => StubCaptainRuntime.Install(fx.Server, _Behavior));
        }

        #endregion
    }
}
