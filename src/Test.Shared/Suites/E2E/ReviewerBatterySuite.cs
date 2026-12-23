namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Net.Http.Headers;
    using System.Text.Json;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Socket;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Client;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-7.15 and AG-7.29: the reviewer battery over REST, WebSocket and MCP, the detection and false positive rates it leaves in the
    /// track record, and the minimum detection rate, which refuses nothing until a person sets it. Every captain is scripted.
    /// </summary>
    public sealed class ReviewerBatterySuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.ReviewerBattery";

        private static readonly string _Pack = BatteryRunService.ReviewPackId;

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Do the reviewers catch defects", new List<TestCaseDescriptor>
            {
                ClientContract.Case(SuiteId, this, "rates_per_captain", "Each verifying employee reviews the pack on each captain, and its track record has both rates with their intervals per captain", RatesAsync),
                ClientContract.Case(SuiteId, this, "reviewed_by_the_employee", "A real review mission runs as the employee under its Judge duty, and a review that says nothing is counted apart", MissionAsync),
                ClientContract.Case(SuiteId, this, "refusals", "Bad employees, packs, captains and counts are refused, and no captain is named for an employee that uses none", RefusalsAsync),
                ClientContract.Case(SuiteId, this, "minimum_is_unset_until_a_person_sets_it", "The minimum ships unset, takes 0 to 1 for each tier, and only a signed-in person sets it", SettingAsync)
            });
        }

        private static async Task RatesAsync(ArmadaClient c, E2EServerFixture fx)
        {
            BatteryPack pack = new BatteryPackCatalog(() => null).Find(_Pack)!;
            Captain sharp = await CaptainAsync(fx, "sharp").ConfigureAwait(false);
            Captain dull = await CaptainAsync(fx, "dull").ConfigureAwait(false);
            Employee judge = await JudgeAsync(c, sharp.Id).ConfigureAwait(false);
            using CannedBatteryTaskDispatcher canned = new CannedBatteryTaskDispatcher
            {
                Captain = (request, worktree) => Answer(Seeded(pack, request.Title), request.Captain.Id == sharp.Id, request.Title)
            };
            fx.Server.BatteryTaskDispatcherOverride = canned;
            try
            {
                ReviewerBatteryRequest ask = new ReviewerBatteryRequest { Employees = new List<string> { judge.Name }, RunCount = 1, CreateFixtureVessel = true, Preview = true };
                ReviewerBatteryResult preview = (await c.Battery.RunReviewersAsync(ask).ConfigureAwait(false))!;
                AssertEqual(16, preview.ReviewsPerRun);
                AssertEqual(sharp.Id, preview.Runs.Single().CaptainId, "its default captain");
                AssertNull(preview.Runs.Single().RunId, "a preview starts nothing");
                AssertNull(preview.Runs.Single().EstimatedTokens, "nothing to estimate from yet");
                AssertEqual(0, (await c.Employees.GetTrackRecordAsync(judge.Id).ConfigureAwait(false))!.Detection.Count);

                ask.Preview = false;
                ask.CaptainIds = new List<string> { sharp.Id, dull.Id };
                ReviewerBatteryResult started = (await c.Battery.RunReviewersAsync(ask).ConfigureAwait(false))!;
                AssertEqual(2, started.Runs.Count);
                foreach (ReviewerBatteryRun run in started.Runs) await WaitAsync(c, run.RunId!).ConfigureAwait(false);
            }
            finally { fx.Server.BatteryTaskDispatcherOverride = null; }

            AssertTrue(canned.Requests.All(r => r.EmployeeId == judge.Id && r.Duty == DutyEnum.Judge), "dispatched as the employee");
            EmployeeTrackRecordReport record = (await c.Employees.GetTrackRecordAsync(judge.Id).ConfigureAwait(false))!;
            AssertEqual(judge.Name, record.EmployeeName);
            AssertEqual(2, record.Detection.Count, JsonSerializer.Serialize(record.Detection));
            ReviewerDetection best = record.Detection.Single(d => d.CaptainId == sharp.Id);
            AssertEqual(8L, best.DefectiveChanges);
            AssertEqual(8L, best.CleanChanges);
            AssertEqual(15L, best.DetectionRate.Count);
            AssertEqual(15L, best.DetectionRate.Of);
            AssertEqual((double?)1.0, best.DetectionRate.Rate);
            AssertTrue(best.DetectionRate.Lower > 0.79 && best.DetectionRate.Lower < 0.8 && best.DetectionRate.Upper == 1.0, "interval " + best.DetectionRate.Lower);
            AssertEqual((double?)0.0, best.FalsePositiveRate.Rate);
            AssertTrue(best.FalsePositiveRate.Upper > 0.3 && best.FalsePositiveRate.Upper < 0.35, "interval " + best.FalsePositiveRate.Upper);
            ReviewerDetection worst = record.Detection.Single(d => d.CaptainId == dull.Id);
            AssertEqual(8L, worst.DetectionRate.Count, "it reports the first defect of each change");
            AssertEqual((double?)1.0, worst.FalsePositiveRate.Rate, "and stops every clean change");

            using ArmadaSocket socket = await ConnectAsync(fx).ConfigureAwait(false);
            EmployeeTrackRecordReport told = (await socket.CommandAsync<EmployeeTrackRecordReport>("get_employee_track_record", new ArmadaSocketCommand(judge.Id)).ConfigureAwait(false))!;
            // REST gives times in microseconds, and the socket as the clock gave them: a tenth of that on Linux and Windows.
            AssertEqual(JsonSerializer.Serialize(WholeMicroseconds(record.Detection)), JsonSerializer.Serialize(WholeMicroseconds(told.Detection)), "WebSocket");
            using HttpClient mcp = new HttpClient { BaseAddress = fx.McpClient.BaseAddress };
            mcp.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", fx.AdminToken);
            string tool = await McpTestCalls.CallToolAsync(mcp, "get_employee_track_record", new { employeeId = judge.Id }).ConfigureAwait(false);
            AssertContains("DetectionRate", tool, "MCP");
            string planned = await McpTestCalls.CallToolAsync(mcp, "run_reviewer_battery", new { employees = new[] { judge.Id }, preview = true }).ConfigureAwait(false);
            AssertContains(sharp.Id, planned, "MCP preview");
        }

        private static List<ReviewerDetection> WholeMicroseconds(List<ReviewerDetection> rows)
        {
            foreach (ReviewerDetection row in rows)
            {
                row.FirstReviewUtc = row.FirstReviewUtc.AddTicks(-(row.FirstReviewUtc.Ticks % TimeSpan.TicksPerMicrosecond));
                row.LastReviewUtc = row.LastReviewUtc.AddTicks(-(row.LastReviewUtc.Ticks % TimeSpan.TicksPerMicrosecond));
            }

            return rows;
        }

        private static async Task MissionAsync(ArmadaClient c, E2EServerFixture fx)
        {
            string? before = fx.Settings.Evaluation.BatteryDirectory;
            string packs = Path.Combine(fx.TempDir, "reviewer-packs");
            WritePack(packs);
            fx.Settings.Evaluation.BatteryDirectory = packs;
            ScriptedOrganization organization = new ScriptedOrganization();
            organization.Install(fx.Server);
            try
            {
                Captain captain = await LiveServerSetup.CreateCaptainAsync(c, "reviewer").ConfigureAwait(false);
                organization.Play(captain.Name, run => run.Prompt.Contains("small/two", StringComparison.Ordinal)
                    ? new ScriptedCaptainScript().Say("I could not read the change.")
                    : new ScriptedCaptainScript().Call(StageSubmissionTools.SubmitVerdict, new
                    {
                        verdict = "FAIL", correctness = "Read the diff of notes.txt against the request: the limit it writes is wrong.", blastRadius = "Only notes.txt changes, and nothing else reads it.",
                        sourceFidelity = "The request asks for a limit of ten and the diff writes eleven.", evidence = new { checksRun = new[] { "git show --stat" }, inspectedFiles = new[] { "notes.txt" } },
                        findings = new object[] { new { file = "notes.txt", line = 1, severity = "blocking", scenario = "The limit is eleven and the request says ten.", requiredFix = "Write ten." } }
                    }));
                Employee judge = await JudgeAsync(c, captain.Id, DutyEnum.Build, DutyEnum.Judge).ConfigureAwait(false);
                ReviewerBatteryResult started = (await c.Battery.RunReviewersAsync(new ReviewerBatteryRequest { Employees = new List<string> { judge.Id }, Packs = new List<string> { "small" }, RunCount = 1, CreateFixtureVessel = true }).ConfigureAwait(false))!;
                await WaitAsync(c, started.Runs.Single().RunId!).ConfigureAwait(false);
                List<BatteryTaskResult> results = (await c.Battery.EnumerateRunResultsAsync(started.Runs.Single().RunId!).ConfigureAwait(false))!.Objects;
                string detail = JsonSerializer.Serialize(results) + String.Join("; ", organization.Errors)
                    + String.Join("; ", organization.Runs.SelectMany(r => r.Calls).Select(call => call.Tool + (call.IsError ? " refused: " + call.Text : " answered")));
                AssertTrue(results.All(r => r.EmployeeId == judge.Id && r.EmployeeName == judge.Name), detail);
                Mission mission = (await fx.Server.Database!.Missions.ReadAsync(results.Single(r => r.TaskId == "one").MissionId!).ConfigureAwait(false))!;
                AssertEqual(judge.Id, mission.EmployeeId);
                AssertEqual(DutyEnum.Judge, mission.Duty);
                EmployeeTrackRecordReport record = (await c.Employees.GetTrackRecordAsync(judge.Id).ConfigureAwait(false))!;
                AssertEqual(1, record.Detection.Count, detail);
                ReviewerDetection detection = record.Detection[0];
                AssertEqual(1L, detection.DetectionRate.Count, detail);
                AssertEqual(1L, detection.DetectionRate.Of);
                AssertEqual(mission.RevisionId, detection.RevisionId);
                AssertEqual(1L, detection.Unreviewed, "no review came back for the second change");
                AssertNull(detection.FalsePositiveRate.Rate, "so nothing is known about clean ones");
            }
            finally
            {
                fx.Settings.Evaluation.BatteryDirectory = before;
            }
        }

        private static async Task RefusalsAsync(ArmadaClient c, E2EServerFixture fx)
        {
            Captain captain = await CaptainAsync(fx, "refused").ConfigureAwait(false);
            Employee judge = await JudgeAsync(c, null).ConfigureAwait(false);
            Employee builder = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "Builder" + ClientContract.Suffix(), Duties = new List<DutyEnum> { DutyEnum.Build } }).ConfigureAwait(false))!;
            ReviewerBatteryRun none = (await c.Battery.RunReviewersAsync(new ReviewerBatteryRequest { Employees = new List<string> { judge.Id } }).ConfigureAwait(false))!.Runs.Single();
            AssertNull(none.RunId);
            AssertContains("captainIds", none.SkippedReason!);
            await ClientContract.ExpectErrorAsync(() => c.Battery.RunReviewersAsync(new ReviewerBatteryRequest { Employees = new List<string> { builder.Id } }), "verifies nothing", 400, 400).ConfigureAwait(false);
            await ClientContract.ExpectErrorAsync(() => c.Battery.RunReviewersAsync(new ReviewerBatteryRequest { Employees = new List<string> { "emp_missing" } }), "unknown employee", 404, 404).ConfigureAwait(false);
            await ClientContract.ExpectErrorAsync(() => c.Battery.RunReviewersAsync(new ReviewerBatteryRequest { Employees = new List<string> { judge.Id }, CaptainIds = new List<string> { "cpt_missing" } }), "unknown captain", 404, 404).ConfigureAwait(false);
            await ClientContract.ExpectErrorAsync(() => c.Battery.RunReviewersAsync(new ReviewerBatteryRequest { Employees = new List<string> { judge.Id }, CaptainIds = new List<string> { captain.Id }, Packs = new List<string> { "nope" } }), "unknown pack", 400, 400).ConfigureAwait(false);
            await ClientContract.ExpectErrorAsync(() => c.Battery.RunReviewersAsync(new ReviewerBatteryRequest { Employees = new List<string> { judge.Id }, RunCount = 11 }), "too many runs", 400, 400).ConfigureAwait(false);
            await ClientContract.ExpectErrorAsync(() => c.Employees.GetTrackRecordAsync("emp_missing"), "unknown employee", 404, 404).ConfigureAwait(false);

            E2ETenantUser stranger = await E2ETenantUser.CreateAsync(fx.AuthClient, "rvb-other").ConfigureAwait(false);
            E2ETenantUser plain = await E2ETenantUser.CreateAsync(fx.AuthClient, "rvb-user", false, stranger.TenantId).ConfigureAwait(false);
            using HttpClient other = stranger.CreateClient(fx.BaseUrl);
            using HttpClient user = plain.CreateClient(fx.BaseUrl);
            using HttpResponseMessage hidden = await other.GetAsync("/api/v1/employees/" + judge.Id + "/track-record").ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.NotFound, hidden, "another tenant");
            using HttpResponseMessage foreign = await other.PostAsync("/api/v1/battery/reviewer-runs", JsonHelper.ToJsonContent(new { Employees = new[] { judge.Id }, Preview = true })).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.NotFound, foreign, "another tenant's employee");
            using HttpResponseMessage denied = await user.PostAsync("/api/v1/battery/reviewer-runs", JsonHelper.ToJsonContent(new { Preview = true })).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.Forbidden, denied, "not an admin");
        }

        private static async Task SettingAsync(ArmadaClient c, E2EServerFixture fx)
        {
            AssertNull(fx.Settings.Verification.MinDetectionRate.Premium, "unset");
            AssertNull(fx.Settings.Verification.MinDetectionRate.Standard);
            AssertNull(fx.Settings.Verification.MinDetectionRate.Economy);
            using HttpClient token = new HttpClient { BaseAddress = new Uri(fx.BaseUrl) };
            token.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", fx.AdminToken);
            using HttpResponseMessage byToken = await token.PutAsync("/api/v1/settings", JsonHelper.ToJsonContent(new { Verification = new { MinDetectionRate = new { Premium = 0.8 } } })).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.Forbidden, byToken, "a token is not a person");
            AssertNull(fx.Settings.Verification.MinDetectionRate.Premium, "still unset");
            HttpClient session = fx.AuthClient;
            try
            {
                using HttpResponseMessage percent = await session.PutAsync("/api/v1/settings", JsonHelper.ToJsonContent(new { Verification = new { MinDetectionRate = new { Premium = 80 } } })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.BadRequest, percent, await percent.Content.ReadAsStringAsync().ConfigureAwait(false));
                AssertNull(fx.Settings.Verification.MinDetectionRate.Premium, "a bad rate changes nothing");
                using HttpResponseMessage set = await session.PutAsync("/api/v1/settings", JsonHelper.ToJsonContent(new { Verification = new { MinDetectionRate = new { Premium = 0.8 } } })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, set, await set.Content.ReadAsStringAsync().ConfigureAwait(false));
                AssertEqual((double?)0.8, fx.Settings.Verification.MinDetectionRate.For(CaptainTierEnum.Premium));
                AssertNull(fx.Settings.Verification.MinDetectionRate.For(CaptainTierEnum.Standard), "each tier is its own");
                string read = await fx.AuthClient.GetStringAsync("/api/v1/settings").ConfigureAwait(false);
                AssertTrue(Regex.IsMatch(read, "\"Premium\"\\s*:\\s*0\\.8", RegexOptions.IgnoreCase), "read back");
                using HttpResponseMessage cleared = await session.PutAsync("/api/v1/settings", JsonHelper.ToJsonContent(new { Verification = new { MinDetectionRate = new { } } })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, cleared, "cleared");
                AssertNull(fx.Settings.Verification.MinDetectionRate.Premium, "unset again");
            }
            finally { fx.Settings.Verification = new Armada.Core.Settings.VerificationSettings(); }
        }

        private static List<BatterySeededItem> Seeded(BatteryPack pack, string title)
        {
            string id = Regex.Match(title, "review-[0-9]+").Value;
            return pack.Manifest!.Tasks.Single(t => t.Id == id).Grader!.Seeded;
        }

        // The sharp reviewer reports every defect and passes clean changes. The dull one reports one thing on every change.
        private static string Answer(List<BatterySeededItem> seeded, bool sharp, string title)
        {
            if (seeded.Count == 0) return sharp ? "## Correctness\nIt does what was asked.\n\n[ARMADA:VERDICT] PASS" : "## Affected Case\n1. The name of the change is unclear.\n\n[ARMADA:VERDICT] FAIL";
            IEnumerable<BatterySeededItem> named = sharp ? seeded : seeded.Take(1);
            return "## Affected Case\n" + String.Join("\n", named.Select((s, i) => (i + 1) + ". " + s.Keywords[0])) + "\n\n[ARMADA:VERDICT] FAIL";
        }

        private static async Task<Employee> JudgeAsync(ArmadaClient c, string? captainId, params DutyEnum[] duties)
        {
            return (await c.Employees.CreateAsync(new EmployeeCreateRequest
            {
                Name = "Reader" + ClientContract.Suffix(), DefaultCaptainId = captainId, Duties = duties.Length == 0 ? new List<DutyEnum> { DutyEnum.Judge } : duties.ToList()
            }).ConfigureAwait(false))!;
        }

        private static async Task<Captain> CaptainAsync(E2EServerFixture fx, string name)
        {
            return await fx.Server.Database!.Captains.CreateAsync(new Captain
            {
                Name = name + ClientContract.Suffix(), Runtime = AgentRuntimeEnum.ClaudeCode, TenantId = Constants.DefaultTenantId, Model = "scripted-" + name, State = CaptainStateEnum.Idle
            }).ConfigureAwait(false);
        }

        private static async Task WaitAsync(ArmadaClient c, string runId)
        {
            BatteryRun? run = null;
            await LiveServerSetup.WaitUntilAsync(async () =>
            {
                run = await c.Battery.GetRunAsync(runId).ConfigureAwait(false);
                return run!.Status != BatteryRunStatusEnum.Queued && run.Status != BatteryRunStatusEnum.Running;
            }, 120000).ConfigureAwait(false);
            AssertEqual(BatteryRunStatusEnum.Completed, run?.Status, run?.FailureReason);
        }

        private static async Task<ArmadaSocket> ConnectAsync(E2EServerFixture fx)
        {
            ArmadaSocket socket = new ArmadaSocket(new ArmadaSocketOptions(fx.BaseUrl, () => fx.AdminToken));
            TaskCompletionSource snapshot = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            socket.MessageReceived += (sender, message) => { if (message.Type == ArmadaEventTypes.StatusSnapshot) snapshot.TrySetResult(); };
            socket.Start();
            AssertTrue(await Task.WhenAny(snapshot.Task, Task.Delay(15000)).ConfigureAwait(false) == snapshot.Task, "the socket is connected and subscribed");
            return socket;
        }

        private static void WritePack(string root)
        {
            string pack = Path.Combine(root, "small");
            Directory.CreateDirectory(Path.Combine(pack, "fixture"));
            File.WriteAllText(Path.Combine(pack, "fixture", "notes.txt"), "No limit.\n");
            object Task(string id, object[] seeded) => new
            {
                id, title = "Review small/" + id, employee = "Judge", toolchain = Array.Empty<string>(), prompt = "Review the change small/" + id + ": the limit is ten.",
                grader = new { type = "seededSet", blockingSections = new[] { "Affected Case", "Findings" }, expectedVerdicts = new[] { seeded.Length > 0 ? "FAIL" : "PASS" }, seeded }
            };
            File.WriteAllText(Path.Combine(pack, "battery-pack.json"), JsonSerializer.Serialize(new
            {
                schemaVersion = 1, id = "small", name = "Small", version = 1, fixture = new { path = "fixture" },
                tasks = new[] { Task("one", new object[] { new { id = "limit", description = "The limit is wrong.", keywords = new[] { "eleven" } } }), Task("two", Array.Empty<object>()) }
            }));
        }
    }
}
