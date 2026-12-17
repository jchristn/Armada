namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Every list of a live server in the 2.0.0 paging style (docs/ENUMERATION.md), found from the registered routes and
    /// tools so that a new list is covered without naming it here: following continuation tokens gives every record once,
    /// the maximum size is enforced, and a skip with a token, page numbers, damaged tokens and another list's token are refused with a code.
    /// </summary>
    public sealed class ListPagingSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.ListPaging";

        private static readonly string[] _EnumerateEntityTypes = new[]
        {
            "objectives", "model_endpoints", "harbors", "fleets", "vessels", "captains", "missions", "voyages", "docks",
            "signals", "events", "merge_queue", "employees", "prompt_templates", "pipelines", "playbooks",
            "workflow_profiles", "project_profiles", "skills", "check_runs", "releases", "deployments", "incidents",
            "runbooks", "runbook_executions", "vessel_import_batch", "fleet_action", "fleet_action_run", "vessel_health",
            "runtime_logins", "cli_permission_requests", "cli_permission_rules",
        };

        private readonly SemaphoreSlim _SeedLock = new SemaphoreSlim(1, 1);
        private ResponseShapeSeed? _Seed = null;
        private string _Token = "";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the suite descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(new TestCaseDescriptor(SuiteId, "rest_lists", "Every REST list, with GET and with POST enumerate, is read to its end by token and refuses a skip with a token, a page number and a wrong token", async (CancellationToken token) =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                ResponseShapeSeed seed = await SeedAsync(fx).ConfigureAwait(false);
                ListWalk walk = new ListWalk(_Token);
                foreach (ApiRestRoute route in ApiSurfaceBuilder.Build(fx.Server).Rest)
                {
                    bool post = route.Method.Equals("POST", StringComparison.OrdinalIgnoreCase);
                    if (post ? !route.Route.EndsWith("/enumerate", StringComparison.Ordinal) : !route.Method.Equals("GET", StringComparison.OrdinalIgnoreCase)) continue;
                    string? path = seed.Resolve(route.Route);
                    if (path == null) continue;
                    await walk.CheckAsync(route.Method + " " + route.Route, async args =>
                    {
                        using HttpResponseMessage response = post
                            ? await fx.AuthClient.PostAsync(path, JsonHelper.ToJsonContent(args), token).ConfigureAwait(false)
                            : await fx.AuthClient.GetAsync(path + "?" + String.Join("&", args.Select(a => a.Key + "=" + Uri.EscapeDataString(a.Value.ToString()!))), token).ConfigureAwait(false);
                        string type = response.Content.Headers.ContentType?.MediaType ?? "";
                        return type.Contains("json", StringComparison.OrdinalIgnoreCase) ? await response.Content.ReadAsStringAsync(token).ConfigureAwait(false) : "";
                    }).ConfigureAwait(false);
                }

                Report(walk, 80, 12);
            }));

            cases.Add(new TestCaseDescriptor(SuiteId, "rest_numbers_are_read_strictly", "A paging number that is not a whole number is refused with PagingValueInvalid, and one outside the range gets the nearest bound", async (CancellationToken token) =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                foreach (string query in new[] { "maxResults=abc", "skip=1.5" })
                {
                    using HttpResponseMessage response = await fx.AuthClient.GetAsync("/api/v1/fleets?" + query, token).ConfigureAwait(false);
                    string text = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
                    AssertEqual(HttpStatusCode.BadRequest, response.StatusCode, query + ": " + text);
                    AssertContains("PagingValueInvalid", text, query);
                }

                using HttpResponseMessage low = await fx.AuthClient.GetAsync("/api/v1/fleets?maxResults=0&skip=-5", token).ConfigureAwait(false);
                EnumerationResult<Fleet> page = await JsonHelper.DeserializeAsync<EnumerationResult<Fleet>>(low).ConfigureAwait(false);
                AssertEqual(1, page.MaxResults, "maxResults 0 reads as 1");
                AssertEqual(0, page.Skip, "a negative skip reads as 0");
            }));

            cases.Add(new TestCaseDescriptor(SuiteId, "mcp_lists", "Every MCP list tool and every type of the enumerate tool is read to its end by token and refuses a skip with a token, a page number and a wrong token", async (CancellationToken token) =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                ResponseShapeSeed seed = await SeedAsync(fx).ConfigureAwait(false);
                ListWalk walk = new ListWalk(_Token);
                using HttpClient mcp = new HttpClient();
                mcp.BaseAddress = fx.McpClient.BaseAddress;
                mcp.DefaultRequestHeaders.Add("X-Api-Key", fx.ApiKey);
                foreach (ApiMcpTool tool in ApiSurfaceBuilder.Build(fx.Server).Mcp.Where(t => t.Arguments.Any(a => a.Name == "maxResults")))
                {
                    foreach (string entity in tool.Name == "enumerate" ? _EnumerateEntityTypes : new[] { "" })
                    {
                        Dictionary<string, object> fixedArgs = seed.ArgumentsFor(tool);
                        fixedArgs.Remove("maxResults");
                        if (entity.Length > 0) fixedArgs = new Dictionary<string, object> { ["entityType"] = entity };
                        await walk.CheckAsync(tool.Name + " " + entity, async args =>
                        {
                            foreach (KeyValuePair<string, object> given in fixedArgs) args[given.Key] = given.Value;

                            // Below the default rate limit of 100 calls a second, so no reply is a throttle message.
                            await Task.Delay(20, token).ConfigureAwait(false);
                            string rpc = await McpTestCalls.CallToolAsync(mcp, tool.Name, args).ConfigureAwait(false);
                            return JsonHelper.Deserialize<E2eMcpToolEnvelope>(rpc).Result?.Content.FirstOrDefault()?.Text ?? "";
                        }, tool.Arguments.Any(a => a.Name == "skip")).ConfigureAwait(false);
                    }
                }

                Report(walk, 40, 8);
            }));

            cases.Add(new TestCaseDescriptor(SuiteId, "mcp_schemas", "Every MCP tool that takes a page takes maxResults and continuationToken, and skip unless its list only follows tokens", async (CancellationToken token) =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                List<string> problems = new List<string>();
                int lists = 0;
                foreach (ApiMcpTool tool in ApiSurfaceBuilder.Build(fx.Server).Mcp)
                {
                    HashSet<string> names = tool.Arguments.Select(a => a.Name).ToHashSet(StringComparer.Ordinal);
                    if (!names.Contains("maxResults")) continue;
                    lists++;
                    foreach (string name in new[] { "maxResults", "skip", "continuationToken" })
                    {
                        if (!names.Contains(name) && !(name == "skip" && tool.Name == "list_ask_messages")) problems.Add(tool.Name + " has no " + name);
                    }
                }

                AssertTrue(lists > 40, "list tools: " + lists);
                AssertEqual("", String.Join("\n", problems), "list tools without a paging argument");
            }));

            return new TestSuiteDescriptor(SuiteId, "Lists in the 2.0.0 paging style", cases);
        }

        #endregion

        #region Private-Methods

        private static void Report(ListWalk walk, int lists, int followed)
        {
            AssertEqual("", String.Join("\n", walk.Problems), walk.Walked.Count + " lists, " + walk.Followed + " with more than one page");
            AssertTrue(walk.Walked.Count >= lists, "enough lists answered: " + walk.Walked.Count);
            AssertTrue(walk.Followed >= followed, "enough lists had more than one page: " + walk.Followed);
        }

        // Three of each record that is cheap to make, so that a page of one has to be followed.
        private async Task<ResponseShapeSeed> SeedAsync(E2EServerFixture fx)
        {
            await _SeedLock.WaitAsync().ConfigureAwait(false);
            try
            {
                if (_Seed != null) return _Seed;
                ResponseShapeSeed seed = new ResponseShapeSeed();
                for (int i = 0; i < 3; i++)
                {
                    string name = "list-paging-" + i;
                    string fleet = (await CreateAsync<Fleet>(fx, "/api/v1/fleets", new { Name = name }).ConfigureAwait(false)).Id;
                    if (i == 0) seed.FleetId = fleet;
                    string vessel = (await CreateAsync<Vessel>(fx, "/api/v1/vessels", new { Name = name, RepoUrl = TestRepoHelper.GetLocalBareRepoUrl(), FleetId = seed.FleetId }).ConfigureAwait(false)).Id;
                    if (i == 0) seed.VesselId = vessel;
                    string captain = (await CreateAsync<Captain>(fx, "/api/v1/captains", new { Name = name }).ConfigureAwait(false)).Id;
                    if (i == 0) seed.CaptainId = captain;
                    string voyage = (await CreateAsync<Voyage>(fx, "/api/v1/voyages", new { Title = name }).ConfigureAwait(false)).Id;
                    if (i == 0) seed.VoyageId = voyage;
                    await CreateAsync<Signal>(fx, "/api/v1/signals", new { Type = "Nudge", Payload = name, ToCaptainId = seed.CaptainId }).ConfigureAwait(false);
                    await CreateAsync<Objective>(fx, "/api/v1/objectives", new { Title = name }).ConfigureAwait(false);
                    await CreateAsync<Playbook>(fx, "/api/v1/playbooks", new { FileName = name + ".md", Content = "# " + name }).ConfigureAwait(false);
                }

                seed.Resources["threads"] = (await CreateAsync<AskThread>(fx, "/api/v1/ask/threads", new { Title = "list-paging" }).ConfigureAwait(false)).Id;
                EnumerationQuery other = new EnumerationQuery { MaxResults = 1 };
                _Token = EnumerationResult<string>.Create(other, new List<string> { "another list" }, 2).ContinuationToken!;
                _Seed = seed;
                return seed;
            }
            finally
            {
                _SeedLock.Release();
            }
        }

        private static async Task<T> CreateAsync<T>(E2EServerFixture fx, string route, object body)
        {
            using HttpResponseMessage response = await fx.AuthClient.PostAsync(route, JsonHelper.ToJsonContent(body)).ConfigureAwait(false);
            string text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertTrue(response.IsSuccessStatusCode, "seed " + route + ": " + (int)response.StatusCode + " " + text);
            return JsonHelper.Deserialize<T>(text);
        }

        #endregion
    }
}
