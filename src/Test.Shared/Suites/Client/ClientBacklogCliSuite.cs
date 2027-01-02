namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// <c>armada backlog</c> and <c>armada mission selection</c> against a stubbed Admiral: the error texts, the exit codes and
    /// the output streams that scripts depend on.
    /// </summary>
    public sealed class ClientBacklogCliSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string Suite = "Client.BacklogCli";
        private const string Id = "obj_rollback";
        private const string Items = "/api/v1/objectives";
        private const string ItemPath = Items + "/" + Id;
        private const string SelectionPath = "/api/v1/missions/msn_1/captain-selection";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Backlog and captain selection in the CLI", cases: new List<TestCaseDescriptor>
            {
                Case("success", "Every backlog command sends its request and succeeds", TestTags.Positive, SuccessAsync),
                Case("refused", "A refused request prints the Admiral's message, the status and the code on stderr, and exits with -1 or 2", TestTags.Negative, RefusedAsync),
                Case("no_message", "An answer without a message is described by its text or its reason, never by raw JSON or HTML", TestTags.Negative, NoMessageAsync),
                Case("no_match", "An item that is not found exits with 1, and nothing is written", TestTags.Negative, NoMatchAsync),
                Case("empty_answer", "An empty or unreadable success is a failure, not an empty list; a JSON null is no item", TestTags.Negative, EmptyAnswerAsync),
                Case("unreachable", "An Admiral that does not answer exits with 2; one that only has an odd health body is used", TestTags.Negative, UnreachableAsync)
            });
        }

        #endregion

        #region Private-Methods

        private static async Task SuccessAsync()
        {
            StubHttpHandler stub = Stub();
            using HelmStubServer server = new HelmStubServer(stub);
            AssertContains("Rollback", (await PassesAsync(server, "backlog", "list").ConfigureAwait(false)).Output);
            AssertContains("\"Id\": \"" + Id + "\"", (await PassesAsync(server, "backlog", "show", "rollback", "--json").ConfigureAwait(false)).StandardOutput);
            AssertContains("Backlog item created.", (await PassesAsync(server, "backlog", "create", "--title", " New ").ConfigureAwait(false)).Output);
            AssertEqual("New", stub.LastBody<ObjectiveUpsertRequest>("POST", Items).Title);
            AssertContains("Backlog item updated.", (await PassesAsync(server, "backlog", "update", Id, "--owner", "team").ConfigureAwait(false)).Output);
            AssertEqual("team", stub.LastBody<ObjectiveUpsertRequest>("PUT", ItemPath).Owner);
            AssertContains("Backlog rank updated.", (await PassesAsync(server, "backlog", "reorder", Id, "--rank", "9").ConfigureAwait(false)).Output);
            AssertEqual(9, stub.LastBody<ObjectiveReorderRequest>("POST", Items + "/reorder").Items.Single().Rank);
            AssertContains("Backlog item deleted:", (await PassesAsync(server, "backlog", "delete", Id, "--yes").ConfigureAwait(false)).Output);
            AssertEqual(1, stub.CountFor("DELETE", ItemPath));
        }

        private static async Task RefusedAsync()
        {
            StubHttpHandler stub = Stub();
            using HelmStubServer server = new HelmStubServer(stub);
            stub.Json("POST", Items, "{\"Message\":\"The rank is not valid.\",\"Data\":{\"Code\":\"InvalidArgument\"}}", HttpStatusCode.BadRequest);
            await FailsAsync(server, -1, "Error: The rank is not valid. (HTTP 400, InvalidArgument)\n", "backlog", "create", "--title", "x").ConfigureAwait(false);
            AssertEqual(1, stub.CountFor("POST", Items), "a refused request is not repeated");

            stub.Json("DELETE", ItemPath, "{\"Message\":\"In use.\"}", HttpStatusCode.Conflict);
            await FailsAsync(server, -1, "Error: In use. (HTTP 409)\n", "backlog", "delete", Id, "--yes").ConfigureAwait(false);

            stub.Json("GET", ItemPath, "{\"Message\":\"No such item.\",\"Data\":{\"Code\":\"NotFound\"}}", HttpStatusCode.NotFound);
            await FailsAsync(server, -1, "Error: No such item. (HTTP 404, NotFound)\n", "backlog", "show", Id).ConfigureAwait(false);

            stub.Json("GET", SelectionPath, "{\"Message\":\"Sign in first.\"}", HttpStatusCode.Unauthorized);
            await FailsAsync(server, 2, "Error: Sign in first. (HTTP 401)\nThe Admiral requires a valid credential: sign in with 'armada login', pass --token <token>, or set ARMADA_TOKEN.\n", "mission", "selection", "msn_1").ConfigureAwait(false);

            stub.Json("GET", SelectionPath, "{\"Message\":\"Not yours.\",\"Data\":{\"Code\":\"ElevationRequired\"}}", HttpStatusCode.Forbidden);
            await FailsAsync(server, 2, "Error: Not yours. (HTTP 403, ElevationRequired)\nThe credential is valid but its user may not do this.\n", "mission", "selection", "msn_1").ConfigureAwait(false);
        }

        private static async Task NoMessageAsync()
        {
            StubHttpHandler stub = Stub();
            using HelmStubServer server = new HelmStubServer(stub);
            Dictionary<string, string> expected = new Dictionary<string, string>
            {
                ["boom happened"] = "boom happened",
                [""] = "Bad Gateway.",
                ["<html>proxy</html>"] = "Bad Gateway.",
                ["{\"Description\":\"only\"}"] = "Bad Gateway.",
                ["{broken"] = "Bad Gateway.",
                [new string('z', 301)] = "Bad Gateway."
            };
            foreach (KeyValuePair<string, string> pair in expected)
            {
                stub.Json("GET", ItemPath, pair.Key, HttpStatusCode.BadGateway);
                await FailsAsync(server, -1, "Error: " + pair.Value + " (HTTP 502)\n", "backlog", "show", Id).ConfigureAwait(false);
            }
        }

        private static async Task NoMatchAsync()
        {
            StubHttpHandler stub = Stub();
            stub.Json("POST", Items + "/enumerate", "{\"Objects\":[],\"TotalRecords\":0}");
            using HelmStubServer server = new HelmStubServer(stub);
            await FailsAsync(server, 1, "Backlog item not found: nothing\n", "backlog", "show", "nothing").ConfigureAwait(false);
            await FailsAsync(server, 1, "Backlog item not found: nothing\n", "backlog", "update", "nothing", "--owner", "x").ConfigureAwait(false);
            await FailsAsync(server, 1, "Backlog item not found: nothing\n", "backlog", "delete", "nothing", "--yes").ConfigureAwait(false);
            AssertEqual(3, stub.CountFor("POST", Items + "/enumerate"), "the title was searched each time");
            AssertFalse(stub.Log.Any(r => r.Method == "PUT" || r.Method == "DELETE"), "nothing is written");
        }

        private static async Task EmptyAnswerAsync()
        {
            StubHttpHandler stub = Stub();
            using HelmStubServer server = new HelmStubServer(stub);
            stub.Json("POST", Items + "/enumerate", "");
            HelmCliRun empty = await server.RunAsync("backlog-empty", "backlog", "list").ConfigureAwait(false);
            AssertEqual(-1, empty.ExitCode);
            AssertContains("The input does not contain any JSON tokens.", empty.StandardError);
            AssertEqual("", empty.Output);

            stub.Json("POST", Items + "/enumerate", "<html></html>");
            HelmCliRun unreadable = await server.RunAsync("backlog-unreadable", "backlog", "list").ConfigureAwait(false);
            AssertEqual(-1, unreadable.ExitCode);
            AssertContains("Error: '<' is an invalid start of a value.", unreadable.StandardError);

            stub.Json("GET", ItemPath, "null");
            await FailsAsync(server, 1, "Backlog item not found: " + Id + "\n", "backlog", "show", Id).ConfigureAwait(false);

            stub.Json("DELETE", ItemPath, "", HttpStatusCode.NoContent);
            stub.Json("GET", ItemPath, Item());
            await PassesAsync(server, "backlog", "delete", Id, "--yes").ConfigureAwait(false);
        }

        private static async Task UnreachableAsync()
        {
            StubHttpHandler stub = Stub();
            using HelmStubServer server = new HelmStubServer(stub);
            stub.Json("GET", "/api/v1/status/health", "<html></html>");
            await PassesAsync(server, "backlog", "list").ConfigureAwait(false);

            stub.Json("GET", "/api/v1/status/health", "{}", HttpStatusCode.ServiceUnavailable);
            int before = stub.CountFor("POST", Items + "/enumerate");
            HelmCliRun run = await server.RunAsync("backlog-unreachable", "backlog", "list").ConfigureAwait(false);
            AssertEqual(2, run.ExitCode);
            AssertContains("Error: Cannot reach the Admiral at http://127.0.0.1:", run.StandardError);
            AssertEqual("", run.Output);
            AssertEqual(before, stub.CountFor("POST", Items + "/enumerate"), "nothing is asked of an Admiral that is not healthy");
        }

        private static async Task<HelmCliRun> PassesAsync(HelmStubServer server, params string[] args)
        {
            HelmCliRun run = await server.RunAsync("backlog-" + args[1], args).ConfigureAwait(false);
            AssertEqual(0, run.ExitCode, String.Join(" ", args) + ": " + run.StandardError);
            AssertEqual("", run.StandardError);
            return run;
        }

        private static async Task FailsAsync(HelmStubServer server, int exit, string error, params string[] args)
        {
            HelmCliRun run = await server.RunAsync("backlog-" + args[1] + "-failed", args).ConfigureAwait(false);
            AssertEqual(error, run.StandardError, String.Join(" ", args));
            AssertEqual(exit, run.ExitCode, String.Join(" ", args));
            AssertEqual("", run.Output + run.StandardOutput, "errors stay off stdout");
        }

        private static string Item()
        {
            return ArmadaJson.Serialize(new Objective { Id = Id, Title = "Rollback", Rank = 7 });
        }

        private static StubHttpHandler Stub()
        {
            StubHttpHandler stub = new StubHttpHandler();
            stub.Json("GET", ItemPath, Item());
            stub.Json("PUT", ItemPath, Item());
            stub.Json("DELETE", ItemPath, "", HttpStatusCode.NoContent);
            stub.Json("POST", Items, Item());
            stub.Json("POST", Items + "/enumerate", "{\"Objects\":[" + Item() + "],\"TotalRecords\":1}");
            stub.Json("POST", Items + "/reorder", "{\"Updated\":1}");
            return stub;
        }

        private static TestCaseDescriptor Case(string name, string description, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(Suite, name, description, (CancellationToken _) => body(), new List<string> { tag });
        }

        #endregion
    }
}
