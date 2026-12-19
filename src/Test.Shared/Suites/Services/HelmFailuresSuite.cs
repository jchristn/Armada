namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using Armada.Helm.Commands;
    using Armada.Helm.Infrastructure;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What the CLI does when it cannot do what was asked: it says so, exits non-zero and changes nothing else.
    /// </summary>
    public sealed class HelmFailuresSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.HelmFailures";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>
            {
                CaseAsync("go_unregistered_repository", "go in a repository that is not registered neither works on the only vessel nor changes it, and says what to type", TestTags.Negative, GoUnregisteredAsync),
                CaseAsync("retry_restarts", "mission retry and voyage retry restart the missions and create none, and a mission the restart brought back is not restarted again", TestTags.Positive, RetryRestartsAsync),
                CaseAsync("restart_refused", "server restart exits 1 when the Admiral refuses to stop", TestTags.Negative, RestartRefusedAsync),
                CaseAsync("start_exited", "server start tells a server that died from one that is still starting", TestTags.Negative, StartExitedAsync),
                CaseAsync("doctor_refused", "doctor fails on a refused credential, and warns about a check that could not run", TestTags.Negative, DoctorRefusedAsync)
            };
            return new TestSuiteDescriptor(suiteId: SuiteId, displayName: "Helm: failures are reported", cases: cases);
        }

        private static async Task GoUnregisteredAsync()
        {
            string repository = TestTemp.NewDirectory("helm-go-unregistered");
            await GitAsync(repository, "init", "-q").ConfigureAwait(false);
            await GitAsync(repository, "remote", "add", "origin", "https://example.com/team/new.git").ConfigureAwait(false);
            using RecordingAdmiralStub stub = new RecordingAdmiralStub();
            Vessel other = new Vessel("other", "https://example.com/team/other.git");
            stub.Replies["GET /api/v1/vessels"] = Page(other);
            stub.Replies["GET /api/v1/captains"] = Page(new Captain("one"));

            string previous = Directory.GetCurrentDirectory();
            HelmCliRun run;
            try
            {
                Directory.SetCurrentDirectory(repository);
                run = await RunAsync(stub, "go", "Add a test").ConfigureAwait(false);
            }
            finally
            {
                Directory.SetCurrentDirectory(previous);
            }

            AssertEqual(1, run.ExitCode, run.Output + run.StandardError);
            AssertContains("--repo .", run.StandardError, "how to register it");
            AssertContains("--vessel", run.StandardError, "how to name a registered one");
            AssertFalse(stub.Requests().Any(r => r.Method == "PUT" || r.Path == "/api/v1/voyages"), "nothing changed or dispatched");
        }

        private static async Task RetryRestartsAsync()
        {
            using RecordingAdmiralStub stub = new RecordingAdmiralStub();
            Mission judge = new Mission("Judge it", "Judge") { Id = "msn_judge", Status = MissionStatusEnum.Failed };
            Mission next = new Mission("Document it", "Document") { Id = "msn_next", Status = MissionStatusEnum.Cancelled };
            stub.Replies["GET /api/v1/missions/msn_judge"] = Reply(judge);
            stub.Replies["POST /api/v1/missions/msn_judge/restart"] = Reply(new Mission("Judge it", "Judge") { Id = "msn_judge", RestoredMissionIds = new List<string> { "msn_next" } });
            AssertEqual(0, (await RunAsync(stub, "mission", "retry", "msn_judge").ConfigureAwait(false)).ExitCode, "mission retry");

            Voyage voyage = new Voyage("Checked work") { Id = "vyg_1" };
            stub.Replies["GET /api/v1/voyages/vyg_1"] = Reply(new VoyageProgress { Voyage = voyage });
            stub.Replies["GET /api/v1/missions?voyageId=vyg_1&status=Failed&order=CreatedAscending&maxResults=100"] = Page(judge);
            stub.Replies["GET /api/v1/missions?voyageId=vyg_1&status=Cancelled&order=CreatedAscending&maxResults=100"] = Page(next);
            HelmCliRun run = await RunAsync(stub, "voyage", "retry", "vyg_1").ConfigureAwait(false);
            AssertEqual(0, run.ExitCode, run.Output + run.StandardError);
            List<string> posts = stub.Requests().Where(r => r.Method == "POST").Select(r => r.Path).ToList();
            AssertEqual("/api/v1/missions/msn_judge/restart,/api/v1/missions/msn_judge/restart", String.Join(",", posts));
        }

        private static async Task RestartRefusedAsync()
        {
            string path = ArmadaSettings.DefaultSettingsPath;
            byte[]? previous = File.Exists(path) ? await File.ReadAllBytesAsync(path).ConfigureAwait(false) : null;
            using RecordingAdmiralStub stub = new RecordingAdmiralStub();
            stub.Replies["POST /api/v1/server/stop"] = new StubAdmiralReply { Status = 500, Body = "{}" };
            try
            {
                ArmadaSettings settings = new ArmadaSettings { DataDirectory = TestTemp.NewDirectory("helm-restart"), AdmiralPort = new Uri(stub.BaseUrl).Port };
                await settings.SaveAsync(path).ConfigureAwait(false);
                HelmCliRun run = await HelmCliHarness.RunHandledAsync("server", "restart", "--yes").ConfigureAwait(false);
                AssertEqual(1, run.ExitCode, run.Output + run.StandardError);
                AssertContains("Not restarted", run.StandardError);
            }
            finally
            {
                if (previous != null) await File.WriteAllBytesAsync(path, previous).ConfigureAwait(false);
                else File.Delete(path);
            }
        }

        private static async Task StartExitedAsync()
        {
            TimeSpan interval = TimeSpan.FromMilliseconds(1);
            AssertEqual(ServerStartResultEnum.Exited, await ServerStartCommand.WaitForStartAsync(() => true, t => Task.FromResult(true), 3, interval).ConfigureAwait(false));
            AssertEqual(ServerStartResultEnum.StillStarting, await ServerStartCommand.WaitForStartAsync(() => false, t => throw new HttpRequestException("refused"), 3, interval).ConfigureAwait(false));
            AssertEqual(ServerStartResultEnum.Ready, await ServerStartCommand.WaitForStartAsync(() => false, t => Task.FromResult(true), 3, interval).ConfigureAwait(false));
        }

        private static async Task DoctorRefusedAsync()
        {
            using RecordingAdmiralStub stub = new RecordingAdmiralStub();
            stub.Replies["GET /api/v1/status"] = new StubAdmiralReply { Status = 401, Body = "{}" };
            HelmCliRun refused = await RunAsync(stub, "doctor").ConfigureAwait(false);
            AssertEqual(1, refused.ExitCode, refused.Output);
            AssertContains("HTTP 401", refused.StandardError);

            stub.Replies["GET /api/v1/status"] = Reply(new ArmadaStatus());
            stub.Replies["GET /api/v1/guards/effective"] = new StubAdmiralReply { Status = 401, Body = "{}" };
            HelmCliRun one = await RunAsync(stub, "doctor").ConfigureAwait(false);
            AssertContains("Guards could not be checked", one.Output.Replace("\n", " "));
            AssertFalse(one.Output.Contains("All checks passed"), one.Output);
        }

        private static async Task GitAsync(string directory, params string[] args)
        {
            ProcessStartInfo info = new ProcessStartInfo("git") { WorkingDirectory = directory, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (string arg in args) info.ArgumentList.Add(arg);
            using Process process = Process.Start(info) ?? throw new InvalidOperationException("git did not start");
            await process.WaitForExitAsync().ConfigureAwait(false);
            AssertEqual(0, process.ExitCode, "git " + String.Join(" ", args));
        }

        private static Task<HelmCliRun> RunAsync(RecordingAdmiralStub stub, params string[] args)
            => HelmCliHarness.RunHandledAsync(args.Concat(new[] { "--server", stub.BaseUrl, "--token", "stub" }).ToArray());

        private static StubAdmiralReply Page<T>(T row) => Reply(new EnumerationResult<T> { Objects = new List<T> { row }, TotalRecords = 1 });

        private static StubAdmiralReply Reply(object value) => StubAdmiralReply.Json(ArmadaJson.Serialize(value));

        private static TestCaseDescriptor CaseAsync(string id, string name, string tag, Func<Task> body)
            => new TestCaseDescriptor(suiteId: SuiteId, caseId: id, displayName: name, executeAsync: async ct => await body().ConfigureAwait(false), tags: new[] { tag });
    }
}
