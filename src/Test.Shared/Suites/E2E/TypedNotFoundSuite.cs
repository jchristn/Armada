namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Server;
    using Armada.Server.Mcp;
    using Armada.Server.Routes;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using ApiResultEnum = WatsonWebserver.Core.ApiResultEnum;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// A missing or invisible entity is signaled by type: services throw <see cref="KeyNotFoundException"/>, REST routes
    /// map it to 404 through <see cref="RouteErrorMapper"/>, and MCP tools return ErrorCode NotFound through
    /// <see cref="McpToolRegistrar.MapToolExceptions"/>. Before this, the routes below chose 404 by searching the
    /// exception message for "not found" (or answered 404 for every state error), and the MCP tools returned untyped
    /// isError text.
    /// </summary>
    public sealed class TypedNotFoundSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.TypedNotFound";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("route_mapper_maps_by_type", "RouteErrorMapper maps exception types to status codes", TestTags.Positive, () =>
            {
                AssertEqual(404, RouteErrorMapper.StatusCodeFor(new KeyNotFoundException("x")), "KeyNotFoundException");
                AssertEqual(400, RouteErrorMapper.StatusCodeFor(new ArgumentException("x")), "ArgumentException");
                AssertEqual(400, RouteErrorMapper.StatusCodeFor(new ArgumentNullException("x")), "ArgumentNullException");
                AssertEqual(403, RouteErrorMapper.StatusCodeFor(new UnauthorizedAccessException("x")), "UnauthorizedAccessException");
                AssertEqual(400, RouteErrorMapper.StatusCodeFor(new InvalidOperationException("x")), "InvalidOperationException default");
                AssertEqual(409, RouteErrorMapper.StatusCodeFor(new InvalidOperationException("x"), 409), "InvalidOperationException as conflict");
                // The message no longer matters: a state error that mentions "not found" is not a 404.
                AssertEqual(400, RouteErrorMapper.StatusCodeFor(new InvalidOperationException("Linked check run not found in pipeline state")), "message text ignored");
                AssertFalse(RouteErrorMapper.IsMapped(new Exception("not found")), "a plain Exception stays a server error");
                AssertFalse(RouteErrorMapper.IsMapped(new TimeoutException("not found")), "a TimeoutException stays unmapped");
                AssertEqual(ApiResultEnum.NotFound, RouteErrorMapper.ResultFor(404), "404 result");
                AssertEqual(ApiResultEnum.Conflict, RouteErrorMapper.ResultFor(409), "409 result");
            }));

            cases.Add(CaseAsync("mcp_wrapper_maps_by_type", "MapToolExceptions returns typed errors and lets unmapped exceptions through", TestTags.Positive, async () =>
            {
                Dictionary<string, Func<JsonElement?, Task<object>>> handlers = new Dictionary<string, Func<JsonElement?, Task<object>>>();
                RegisterToolDelegate wrapped = McpToolRegistrar.MapToolExceptions((name, description, schema, handler) => handlers[name] = handler);
                wrapped("missing", "d", new { }, _ => throw new KeyNotFoundException("Thing not found."));
                wrapped("bad", "d", new { }, _ => throw new ArgumentException("bad input"));
                wrapped("state", "d", new { }, _ => throw new InvalidOperationException("Thing not found in a state message"));
                wrapped("crash", "d", new { }, _ => throw new FormatException("boom"));
                wrapped("ok", "d", new { }, _ => Task.FromResult<object>("fine"));

                McpToolError missing = AssertToolError(await handlers["missing"](null).ConfigureAwait(false));
                AssertEqual(McpToolErrorCodeEnum.NotFound, missing.ErrorCode, "KeyNotFoundException");
                AssertEqual("Thing not found.", missing.Error, "message carried");
                AssertEqual(McpToolErrorCodeEnum.InvalidArgument, AssertToolError(await handlers["bad"](null).ConfigureAwait(false)).ErrorCode, "ArgumentException");
                AssertEqual(McpToolErrorCodeEnum.Conflict, AssertToolError(await handlers["state"](null).ConfigureAwait(false)).ErrorCode, "InvalidOperationException (message ignored)");
                AssertEqual("fine", (string)await handlers["ok"](null).ConfigureAwait(false), "success passes through");

                bool threw = false;
                try { await handlers["crash"](null).ConfigureAwait(false); }
                catch (FormatException) { threw = true; }
                AssertTrue(threw, "an unmapped exception must propagate (reported by the transport as isError)");
            }));

            cases.Add(CaseAsync("rest_missing_entities_return_404", "REST routes answer 404 NotFound for missing entities", TestTags.Negative, async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                HttpClient client = fx.AuthClient;

                // Routes that used to pick 404 by searching the exception message.
                await AssertStatusAsync(client, HttpMethod.Put, "/api/v1/deployments/dpl_missing", "{}", 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                await AssertStatusAsync(client, HttpMethod.Post, "/api/v1/deployments/dpl_missing/approve", "{}", 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                await AssertStatusAsync(client, HttpMethod.Post, "/api/v1/deployments/dpl_missing/deny", "{}", 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                await AssertStatusAsync(client, HttpMethod.Post, "/api/v1/deployments/dpl_missing/verify", "{}", 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                await AssertStatusAsync(client, HttpMethod.Post, "/api/v1/deployments/dpl_missing/rollback", "{}", 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                await AssertStatusAsync(client, HttpMethod.Put, "/api/v1/objectives/obj_missing", "{}", 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                await AssertStatusAsync(client, HttpMethod.Put, "/api/v1/runbooks/pbk_missing", "{}", 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                await AssertStatusAsync(client, HttpMethod.Post, "/api/v1/runbooks/pbk_missing/executions", "{}", 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                await AssertStatusAsync(client, HttpMethod.Put, "/api/v1/runbook-executions/rbx_missing", "{}", 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                await AssertStatusAsync(client, HttpMethod.Put, "/api/v1/releases/rel_missing", "{}", 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                await AssertStatusAsync(client, HttpMethod.Post, "/api/v1/releases/rel_missing/refresh", "{}", 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                await AssertStatusAsync(client, HttpMethod.Put, "/api/v1/incidents/inc_missing", "{}", 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                await AssertStatusAsync(client, HttpMethod.Put, "/api/v1/environments/env_missing", "{}", 404, ApiResultEnum.NotFound).ConfigureAwait(false);

                // Deletes that used to answer 404 for every InvalidOperationException.
                await AssertStatusAsync(client, HttpMethod.Delete, "/api/v1/deployments/dpl_missing", null, 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                await AssertStatusAsync(client, HttpMethod.Delete, "/api/v1/objectives/obj_missing", null, 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                await AssertStatusAsync(client, HttpMethod.Delete, "/api/v1/runbooks/pbk_missing", null, 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                await AssertStatusAsync(client, HttpMethod.Delete, "/api/v1/runbook-executions/rbx_missing", null, 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                await AssertStatusAsync(client, HttpMethod.Delete, "/api/v1/releases/rel_missing", null, 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                await AssertStatusAsync(client, HttpMethod.Delete, "/api/v1/incidents/inc_missing", null, 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                await AssertStatusAsync(client, HttpMethod.Delete, "/api/v1/environments/env_missing", null, 404, ApiResultEnum.NotFound).ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("rest_referenced_missing_entity_is_404_and_bad_input_stays_400", "A missing referenced entity is 404; an invalid request stays 400", TestTags.Negative, async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                HttpClient client = fx.AuthClient;

                await AssertStatusAsync(client, HttpMethod.Post, "/api/v1/deployments", "{\"vesselId\":\"vsl_missing\"}", 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                await AssertStatusAsync(client, HttpMethod.Post, "/api/v1/deployments", "{\"vesselId\":\"vsl_missing\",\"objectiveIds\":[\"obj_missing\"]}", 404, ApiResultEnum.NotFound).ConfigureAwait(false);
                // No vessel at all is an invalid request (InvalidOperationException), not a missing entity.
                await AssertStatusAsync(client, HttpMethod.Post, "/api/v1/deployments", "{}", 400, ApiResultEnum.BadRequest).ConfigureAwait(false);
            }));

            cases.Add(Case("not_found_names_the_asked_id", "A not-found message gets the id of the request, and nothing else", TestTags.Positive, () =>
            {
                AssertEqual("Vessel not found: vsl_1", Rest("Vessel not found", "/api/v1/vessels/vsl_1/health"), "path");
                AssertEqual("Mission not found: msn_1", Rest("Mission not found", "/api/v1/captains/cpt_1/missions/msn_1"), "the part of the path of that kind");
                AssertEqual("Objective not found: obj_1.", Rest("Objective not found.", "/api/v1/backlog/obj_1"), "the full stop stays");
                AssertEqual("Merge entry not found: mrg_1", Rest("Merge entry not found", "/api/v1/merge-queue/mrg_1"), "a collection with another name");
                AssertEqual("User not found: usr_1. Check the id: a record you may not see gives the same answer.",
                    Rest("User not found. Check the id: a record you may not see gives the same answer.", "/api/v1/users/usr_1"), "the hint stays");
                AssertEqual("Vessel not found or not accessible: vsl_2.", Rest("Vessel not found or not accessible.", "/api/v1/deployments", "{\"Title\":{\"vesselId\":\"no\"},\"VesselId\":\"vsl_2\"}"), "body");
                AssertEqual("Fleet not found", Rest("Fleet not found", "/api/v1/vessels/vsl_1", "{\"name\":\"x\"}"), "a request that names none of that kind");
                AssertEqual("Vessel not found", Rest("Vessel not found", "/api/v1/vessels/enumerate", "not json"), "an act is no id");
                AssertEqual("Thread not found: ath_1.", Rest("Thread not found.", "/api/v1/conversations/ath_1"), "a kind with another collection");
                AssertEqual("Battery run not found: bat_1.", Rest("Battery run not found.", "/api/v1/battery/runs/bat_1"), "a short collection name");
                AssertEqual("Import batch not found: vib_1", Rest("Import batch not found", "/api/v1/vessels/import/batches/vib_1"), "a plural in es");
                AssertEqual("Parent mission not found", Rest("Parent mission not found", "/api/v1/missions/msn_1/retry"), "a related record is not the one of the path");
                AssertEqual("Vessel not found: vsl_9", Rest("Vessel not found: vsl_9", "/api/v1/vessels/vsl_1"), "a message with its id");
                AssertEqual("Check run not found: chk_1", NotFoundSubject.Complete("Check run not found", "{\"runId\":\"chk_1\"}"), "MCP arguments");
                AssertEqual("Mission not found", NotFoundSubject.Complete("Mission not found", "{\"missionId\":\"a\\nb\"}"), "text that is no id is not repeated");
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Typed not-found (REST and MCP)",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static string Rest(string message, string path, string? body = null)
        {
            return NotFoundSubject.Complete(message, path, segment => segment.Contains('_'), _ => null, () => body);
        }

        private static McpToolError AssertToolError(object result)
        {
            if (result is McpToolError error) return error;
            throw new AssertionException("expected an McpToolError, got " + (result?.GetType().Name ?? "null"));
        }

        private static async Task AssertStatusAsync(HttpClient client, HttpMethod method, string path, string? body, int expectedStatus, ApiResultEnum expectedResult)
        {
            using (HttpRequestMessage request = new HttpRequestMessage(method, path))
            {
                if (body != null) request.Content = new StringContent(body, Encoding.UTF8, "application/json");
                using (HttpResponseMessage response = await client.SendAsync(request).ConfigureAwait(false))
                {
                    string text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    AssertEqual(expectedStatus, (int)response.StatusCode, method + " " + path + " status (body: " + text + ")");
                    ApiErrorProbe probe = ApiErrorProbe.From(text);
                    AssertEqual(expectedResult, probe.Error, method + " " + path + " Error code");
                }
            }
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag });
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => { body(); return Task.CompletedTask; },
                tags: new List<string> { tag });
        }

        #endregion
    }
}
