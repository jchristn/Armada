namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Net;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Server.Responses;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// <c>armada mission retry-landing</c> against a stubbed Admiral: what it says for each result, and that a refusal fails.
    /// </summary>
    public sealed class ClientRetryLandingCliSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string Suite = "Client.RetryLandingCli";
        private const string Id = "msn_land";
        private const string MissionPath = "/api/v1/missions/" + Id;
        private const string LandingPath = MissionPath + "/retry-landing";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Retry a landing in the CLI", cases: new List<TestCaseDescriptor>
            {
                Case("landed", "A landed result says so, and the mission is also found by its title", TestTags.Positive, LandedAsync),
                Case("queued", "A queued result says that the work has not landed yet", TestTags.Positive, QueuedAsync),
                Case("pull_request", "An opened pull request is named with its address, and a failed read of the address does not fail the command", TestTags.Positive, PullRequestAsync),
                Case("refused", "400, 404 and 409 print the Admiral's message, fail, and never say that the work landed", TestTags.Negative, RefusedAsync),
                Case("unknown_mission", "An unknown mission is not found, and nothing is sent", TestTags.Negative, UnknownAsync),
                Case("declined", "Without a confirmation nothing is sent, with and without --json", TestTags.Negative, DeclinedAsync),
                Case("json", "--json prints the result alone", TestTags.Positive, JsonAsync),
                Case("no_answer", "An empty answer is a failure, not a success", TestTags.Negative, EmptyAsync)
            });
        }

        #endregion

        #region Private-Methods

        private static async Task LandedAsync()
        {
            StubHttpHandler stub = Stub("landed", MissionStatusEnum.Complete);
            stub.Json("GET", "/api/v1/missions", ArmadaJson.Serialize(new EnumerationResult<Mission> { Objects = new List<Mission> { Waiting() }, TotalRecords = 1 }));
            using HelmStubServer server = new HelmStubServer(stub);
            string shown = await server.FitsAsync("retry-landing-landed", "mission", "retry-landing", Id, "--yes").ConfigureAwait(false);
            AssertContains("The work landed.", shown);
            AssertContains("Mission status: Complete", shown);
            AssertEqual(1, stub.CountFor("POST", LandingPath), "one request");

            await server.FitsAsync("retry-landing-title", "mission", "retry-landing", "the export", "-y").ConfigureAwait(false);
            AssertEqual(2, stub.CountFor("POST", LandingPath), "found by its title");
        }

        private static async Task QueuedAsync()
        {
            StubHttpHandler stub = Stub("queued", MissionStatusEnum.WorkProduced);
            using HelmStubServer server = new HelmStubServer(stub);
            string shown = await server.FitsAsync("retry-landing-queued", "mission", "retry-landing", Id, "--yes").ConfigureAwait(false);
            AssertContains("The work is queued.", shown);
            AssertContains("not landed yet", shown);
            AssertFalse(shown.Contains("The work landed", StringComparison.Ordinal), shown);
        }

        private static async Task PullRequestAsync()
        {
            StubHttpHandler stub = Stub("pull_request_open", MissionStatusEnum.PullRequestOpen);
            Mission mission = Waiting();
            mission.PrUrl = "https://github.com/team/web/pull/17";
            stub.Json("GET", MissionPath, ArmadaJson.Serialize(mission));
            using HelmStubServer server = new HelmStubServer(stub);
            string shown = await server.FitsAsync("retry-landing-pull", "mission", "retry-landing", Id, "--yes").ConfigureAwait(false);
            AssertContains("A pull request is open.", shown);
            AssertContains("https://github.com/team/web/pull/17", shown);
            AssertFalse(shown.Contains("The work landed", StringComparison.Ordinal), shown);

            int reads = 0;
            stub.On("GET", MissionPath, _ => ++reads == 1
                ? StubHttpHandler.Response(HttpStatusCode.OK, ArmadaJson.Serialize(mission))
                : StubHttpHandler.Response(HttpStatusCode.InternalServerError, "{\"Message\":\"Busy\"}"));
            shown = await server.FitsAsync("retry-landing-pull-unread", "mission", "retry-landing", Id, "--yes").ConfigureAwait(false);
            AssertEqual(2, reads, "the address was asked for");
            AssertContains("A pull request is open.", shown);
        }

        private static async Task RefusedAsync()
        {
            await RefusedAsync(HttpStatusCode.BadRequest, "BadRequest", "Only WorkProduced or LandingFailed missions can retry landing (current: InProgress)").ConfigureAwait(false);
            await RefusedAsync(HttpStatusCode.NotFound, "NotFound", "Mission not found").ConfigureAwait(false);
            await RefusedAsync(HttpStatusCode.Conflict, "Conflict", "The branch has conflicts with main").ConfigureAwait(false);
        }

        private static async Task RefusedAsync(HttpStatusCode code, string error, string message)
        {
            StubHttpHandler stub = Stub("landed", MissionStatusEnum.Complete);
            stub.Json("POST", LandingPath, "{\"Error\":\"" + error + "\",\"Message\":\"" + message + "\"}", code);
            using HelmStubServer server = new HelmStubServer(stub);
            foreach (bool json in new[] { false, true })
            {
                int before = stub.CountFor("POST", LandingPath);
                string[] args = json ? new[] { "mission", "retry-landing", Id, "--yes", "--json" } : new[] { "mission", "retry-landing", Id, "--yes" };
                HelmCliRun run = await server.RunAsync("retry-landing-" + (int)code, args).ConfigureAwait(false);
                AssertEqual(before + 1, stub.CountFor("POST", LandingPath), "the Admiral was asked");
                AssertTrue(run.ExitCode != 0, (int)code + " fails");
                AssertContains(message, Regex.Replace(run.StandardError, "\\s+", " "), "the Admiral's message");
                string said = run.Output + run.StandardOutput;
                foreach (string success in new[] { "landed", "queued", "pull request" }) AssertFalse(said.Contains(success, StringComparison.OrdinalIgnoreCase), (int)code + " says no success: " + said);
                if (json) AssertEqual("", run.StandardOutput.Trim(), "no JSON result");
            }
        }

        private static async Task UnknownAsync()
        {
            StubHttpHandler stub = Stub("landed", MissionStatusEnum.Complete);
            stub.Json("GET", "/api/v1/missions", "{\"Success\":true,\"TotalRecords\":0,\"Objects\":[]}");
            foreach (string id in new[] { "msn_gone", "gone" }) stub.Json("GET", "/api/v1/missions/" + id, "{\"Error\":\"NotFound\",\"Message\":\"Mission not found\"}", HttpStatusCode.NotFound);
            using HelmStubServer server = new HelmStubServer(stub);
            foreach (string id in new[] { "msn_gone", "gone" })
            {
                HelmCliRun run = await server.RunAsync("retry-landing-unknown", "mission", "retry-landing", id, "--yes").ConfigureAwait(false);
                AssertEqual(1, run.ExitCode, id);
                AssertContains("Mission not found: " + id, run.StandardError);
                AssertEqual(1, stub.CountFor("GET", "/api/v1/missions/" + id), "looked up");
                AssertEqual(0, stub.CountFor("POST", "/api/v1/missions/" + id + "/retry-landing"), "nothing sent");
            }
        }

        private static async Task DeclinedAsync()
        {
            StubHttpHandler stub = Stub("landed", MissionStatusEnum.Complete);
            using HelmStubServer server = new HelmStubServer(stub);
            foreach (string[] args in new[] { new[] { "mission", "retry-landing", Id }, new[] { "mission", "retry-landing", Id, "--json" } })
            {
                HelmCliRun run = await server.RunAsync("retry-landing-declined", args).ConfigureAwait(false);
                AssertEqual(1, run.ExitCode, run.Output);
                AssertContains("Not confirmed:", run.StandardError);
                AssertContains("merge the work into the target branch and push it", run.StandardError.ReplaceLineEndings(" "));
                AssertEqual("", run.StandardOutput.Trim());
            }

            AssertEqual(2, stub.CountFor("GET", MissionPath), "the mission was read");
            AssertEqual(0, stub.CountFor("POST", LandingPath), "nothing was sent");
        }

        private static async Task JsonAsync()
        {
            StubHttpHandler stub = Stub("queued", MissionStatusEnum.WorkProduced);
            using HelmStubServer server = new HelmStubServer(stub);
            HelmCliRun run = await server.RunAsync("retry-landing-json", "mission", "retry-landing", Id, "--yes", "--json").ConfigureAwait(false);
            AssertEqual(0, run.ExitCode, run.StandardError);
            AssertEqual("", run.Output.Trim(), "nothing but JSON");
            MissionLandingResult result = ArmadaJson.Deserialize<MissionLandingResult>(run.StandardOutput)!;
            AssertEqual("queued", result.Status);
            AssertEqual(Id, result.MissionId);
            AssertEqual(MissionStatusEnum.WorkProduced, result.MissionStatus);
        }

        private static async Task EmptyAsync()
        {
            StubHttpHandler stub = Stub("landed", MissionStatusEnum.Complete);
            using HelmStubServer server = new HelmStubServer(stub);
            foreach (string body in new[] { "null", "{}" })
            {
                stub.Json("POST", LandingPath, body);
                HelmCliRun run = await server.RunAsync("retry-landing-empty", "mission", "retry-landing", Id, "--yes").ConfigureAwait(false);
                AssertEqual(1, run.ExitCode, body);
                AssertContains("did not say what happened", run.StandardError.ReplaceLineEndings(" "));
            }
        }

        private static StubHttpHandler Stub(string status, MissionStatusEnum after)
        {
            StubHttpHandler stub = new StubHttpHandler();
            stub.Json("GET", MissionPath, ArmadaJson.Serialize(Waiting()));
            stub.Json("POST", LandingPath, ArmadaJson.Serialize(new MissionLandingResult { Status = status, MissionId = Id, MissionStatus = after }));
            return stub;
        }

        private static Mission Waiting()
        {
            return new Mission("Add the export", "Write it") { Id = Id, Status = MissionStatusEnum.LandingFailed };
        }

        private static TestCaseDescriptor Case(string id, string name, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(Suite, id, name, (CancellationToken _) => body(), new List<string> { tag });
        }

        #endregion
    }
}
