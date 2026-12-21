namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Test.Shared.Suites.Tui;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The track record, the reviewer battery and the minimum for reviewers in the CLI, at 80 columns (AG-7.15).
    /// </summary>
    public sealed class HelmTrackRecordSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.HelmTrackRecord";
        private const string Runs = "/api/v1/battery/reviewer-runs";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "CLI track record and reviewer battery", cases: new List<TestCaseDescriptor>
            {
                Case("words", "A rate from few samples is a range, and only all or nothing reads as 100% or 0%", () =>
                {
                    AssertTrue(TrackRecordWords.IsFew(TrackRecordRate.From(15, 15)), "15 of 15");
                    AssertFalse(TrackRecordWords.IsFew(TrackRecordRate.From(45, 45)), "45 of 45");
                    AssertEqual("99%", TrackRecordWords.Percent(0.997));
                    AssertEqual("1%", TrackRecordWords.Percent(0.002));
                    AssertEqual("100%", TrackRecordWords.Percent(1));
                    return Task.CompletedTask;
                }),
                Case("show", "employee show gives each rate with its counts and range, the captain by name", async () =>
                {
                    using RecordingAdmiralStub stub = Stub(TuiTrackRecordFixtures.Record());
                    string text = await RunAsync(stub, 0, "employee", "show", "Judge").ConfigureAwait(false);
                    AssertContains("On Ada, gpt-6.1 (an earlier definition)", text);
                    AssertContains("Planted defects found: 80% to 100% (15 of 15, too few to be sure)", text);
                    AssertContains("Clean changes stopped by mistake: not measured", text);
                    AssertContains("Findings that held up: 93% (140 of 150, likely 88% to 96%)", text);
                }),
                Case("show_unmeasured", "employee show says that nobody measured it, and how to", async () =>
                {
                    using RecordingAdmiralStub stub = Stub(TuiTrackRecordFixtures.Nothing());
                    string text = await RunAsync(stub, 0, "employee", "show", "Judge").ConfigureAwait(false);
                    AssertContains("Nobody has measured yet how well this employee catches defects.", text);
                    AssertContains("armada battery reviewers --employee Judge", text);
                }),
                Case("battery_previews_first", "battery reviewers shows what runs and what it uses, and starts nothing without a yes", async () =>
                {
                    using RecordingAdmiralStub stub = Stub(TuiTrackRecordFixtures.Nothing());
                    string text = await RunAsync(stub, 0, "battery", "reviewers", "--employee", "Judge", "--captain", "ada", "--dry-run").ConfigureAwait(false);
                    AssertContains("Judge on Ada: about 1,200,000 tokens", text);
                    AssertContains("Reviews in all: 48.", text);
                    AssertContains("count against the allowance", text);
                    AssertContains("Nothing was started", text);
                    await RunAsync(stub, 1, "battery", "reviewers", "--employee", "Judge").ConfigureAwait(false);
                    AssertTrue(Sent(stub, Runs).All(b => b.Contains("\"Preview\":true", StringComparison.OrdinalIgnoreCase)), "only previews: " + String.Join("\n", Sent(stub, Runs)));
                    AssertContains("cpt_1", Sent(stub, Runs)[0], "the captain's ID is sent");
                    await RunAsync(stub, 0, "battery", "reviewers", "--employee", "Judge", "--yes").ConfigureAwait(false);
                    string started = Sent(stub, Runs).Last();
                    AssertContains("\"CreateFixtureVessel\":true", started);
                    AssertFalse(started.Contains("\"Preview\":true", StringComparison.OrdinalIgnoreCase), started);
                }),
                Case("minimum", "battery minimum says it is not set, changes the tiers that are named and keeps the others", async () =>
                {
                    using RecordingAdmiralStub stub = Stub(TuiTrackRecordFixtures.Nothing());
                    string text = await RunAsync(stub, 0, "battery", "minimum").ConfigureAwait(false);
                    AssertContains("Economy:  not set, nobody is refused", text);
                    AssertContains("Standard: 70%", text);
                    AssertEqual(0, stub.Requests().Count(r => r.Method == "PUT"), "reading changes nothing");
                    await RunAsync(stub, 1, "battery", "minimum", "--premium", "120").ConfigureAwait(false);
                    AssertEqual(0, stub.Requests().Count(r => r.Method == "PUT"), "a bad value changes nothing");
                    await RunAsync(stub, 0, "battery", "minimum", "--premium", "80").ConfigureAwait(false);
                    SettingsData sent = ArmadaJson.Deserialize<SettingsData>(stub.Requests().Last(r => r.Method == "PUT").Body)!;
                    AssertEqual((double?)0.8, sent.Verification!.MinDetectionRate.Premium);
                    AssertEqual((double?)0.7, sent.Verification.MinDetectionRate.Standard, "kept");
                    AssertNull(sent.Verification.MinDetectionRate.Economy);
                    AssertNull(sent.Weathertop, "nothing else is sent");
                    await RunAsync(stub, 0, "battery", "minimum", "--standard", "off").ConfigureAwait(false);
                    AssertNull(ArmadaJson.Deserialize<SettingsData>(stub.Requests().Last(r => r.Method == "PUT").Body)!.Verification!.MinDetectionRate.Standard, "cleared");
                })
            });
        }

        private static RecordingAdmiralStub Stub(EmployeeTrackRecordReport record)
        {
            RecordingAdmiralStub stub = new RecordingAdmiralStub();
            stub.Replies["GET /api/v1/employees/by-name/Judge"] = Json(TuiTrackRecordFixtures.Judge());
            stub.Replies["GET /api/v1/employees/emp_judge/track-record"] = Json(record);
            stub.Replies["GET /api/v1/employees/emp_judge/next-wake"] = Json(new NextWake { EmployeeId = "emp_judge" });
            stub.Replies["GET /api/v1/captains"] = Json(new EnumerationResult<Captain> { Objects = new List<Captain> { new Captain("Ada") { Id = "cpt_1" } }, TotalRecords = 1 });
            stub.Replies["POST " + Runs] = Json(TuiTrackRecordFixtures.Plan());
            SettingsData settings = new SettingsData { Verification = new Armada.Core.Settings.VerificationSettings() };
            settings.Verification.MinDetectionRate.Standard = 0.7;
            stub.Replies["GET /api/v1/settings"] = Json(settings);
            stub.Replies["PUT /api/v1/settings"] = Json(settings);
            return stub;
        }

        private static StubAdmiralReply Json(object value)
        {
            return StubAdmiralReply.Json(ArmadaJson.Serialize(value));
        }

        private static List<string> Sent(RecordingAdmiralStub stub, string path)
        {
            return stub.Requests().Where(r => r.Method == "POST" && r.Path == path).Select(r => r.Body.Replace(" ", "")).ToList();
        }

        private static async Task<string> RunAsync(RecordingAdmiralStub stub, int exit, params string[] args)
        {
            HelmCliRun run = await HelmCliHarness.RunCapturedAsync(args.Concat(new[] { "--server", stub.BaseUrl, "--token", "record-token" }).ToArray()).ConfigureAwait(false);
            AssertEqual(exit, run.ExitCode, run.StandardError + run.Output);
            AssertTrue(run.Output.Split('\n').All(l => l.TrimEnd().Length <= 80), "80 columns\n" + run.Output);
            return String.Join(" ", run.Output.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Select(l => l.Trim())) + "\n" + run.Output;
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(suiteId: SuiteId, caseId: caseId, displayName: displayName, executeAsync: (CancellationToken ct) => body(), tags: new List<string> { TestTags.Positive });
        }
    }
}
