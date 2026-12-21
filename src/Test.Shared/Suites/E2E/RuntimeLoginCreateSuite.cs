namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Runtimes.Mcp;
    using McpToolCallResult = Armada.Runtimes.Mcp.McpToolCallResult;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Creating runtime logins through the real server, from the 1.6.0 simulated user testing: an API-key login created
    /// with no directory gets its host's managed directory and its key there, on REST create, PUT api-key, MCP and the SDK
    /// (UT-02); a login directory on the Admiral host that can never work is refused on create and update (UT-08); a
    /// captain bound to a login of another runtime answers Data.Code RuntimeLoginMismatch (UT-09); and REST and MCP create
    /// require Runtime (UT-14).
    /// </summary>
    public sealed class RuntimeLoginCreateSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.RuntimeLoginCreate";
        private const string FakeKey = "armada-usertest-key-not-for-production-K4p1";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("api_key_create_assigns_managed_directory", "UT-02: REST create of an API-key login with a key and no directory stores the key in the host's managed directory, owner-only", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlc-key-create", true).ConfigureAwait(false);
                using HttpClient a = admin.CreateClient(fx.BaseUrl);

                HttpResponseMessage created = await a.PostAsync("/api/v1/runtime-logins", JsonHelper.ToJsonContent(new { Name = "codex-billing", Runtime = "Codex", Mode = "ApiKey", apiKey = FakeKey })).ConfigureAwait(false);
                string body = await created.Content.ReadAsStringAsync().ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.Created, created, "create with key: " + body);
                AssertFalse(body.Contains(FakeKey, StringComparison.Ordinal), "the response never carries the key");
                RuntimeLogin login = JsonHelper.Deserialize<RuntimeLogin>(body);
                AssertTrue(login.HasApiKey, "HasApiKey");
                AssertKeyInManagedDirectory(fx, login, FakeKey);

                RuntimeLogin stored = await GetAsync<RuntimeLogin>(a, "/api/v1/runtime-logins/" + login.Id).ConfigureAwait(false);
                AssertEqual(login.ConfigDirectory, stored.ConfigDirectory, "the assigned directory is stored");
            }));

            cases.Add(CaseAsync("api_key_set_later_assigns_managed_directory", "UT-02: an API-key login created without a key takes one later with PUT api-key, which assigns the managed directory", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlc-key-later", true).ConfigureAwait(false);
                using HttpClient a = admin.CreateClient(fx.BaseUrl);

                RuntimeLogin login = await CreateAsync(a, new { Name = "claude-billing", Runtime = "ClaudeCode", Mode = "ApiKey" }).ConfigureAwait(false);
                AssertNull(login.ConfigDirectory, "no directory before a key");
                HttpResponseMessage set = await a.PutAsync("/api/v1/runtime-logins/" + login.Id + "/api-key", JsonHelper.ToJsonContent(new { apiKey = FakeKey })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.OK, set, "set key: " + await set.Content.ReadAsStringAsync().ConfigureAwait(false));
                RuntimeLogin stored = await GetAsync<RuntimeLogin>(a, "/api/v1/runtime-logins/" + login.Id).ConfigureAwait(false);
                AssertTrue(stored.HasApiKey, "HasApiKey");
                AssertKeyInManagedDirectory(fx, stored, FakeKey);
            }));

            cases.Add(CaseAsync("api_key_create_mcp_and_sdk", "UT-02: MCP create_runtime_login and the SDK create an API-key login with a key and no directory", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlc-key-mcp", true).ConfigureAwait(false);
                using McpToolClient mcp = Mcp(fx, admin);
                await mcp.InitializeAsync().ConfigureAwait(false);
                McpToolCallResult result = await mcp.CallToolResultAsync("create_runtime_login", JsonHelper.Serialize(new { name = "mcp-billing", runtime = "Codex", mode = "ApiKey", apiKey = FakeKey })).ConfigureAwait(false);
                AssertFalse(result.IsError, result.Text);
                AssertFalse(result.Text.Contains("\"errorCode\"", StringComparison.OrdinalIgnoreCase), "create_runtime_login: " + result.Text);
                AssertFalse(result.Text.Contains(FakeKey, StringComparison.Ordinal), "the tool result never carries the key");
                AssertKeyInManagedDirectory(fx, JsonHelper.Deserialize<RuntimeLogin>(result.Text), FakeKey);

                using Armada.Client.ArmadaClient sdk = new Armada.Client.ArmadaClient(new Armada.Client.ArmadaClientOptions(fx.BaseUrl) { BearerToken = admin.BearerToken });
                RuntimeLogin? viaSdk = await sdk.RuntimeLogins.CreateAsync(new Armada.Client.Models.RuntimeLoginRequest { Name = "sdk-billing", Runtime = AgentRuntimeEnum.ClaudeCode, Mode = RuntimeLoginModeEnum.ApiKey, ApiKey = FakeKey }).ConfigureAwait(false);
                AssertNotNull(viaSdk, "SDK create");
                AssertKeyInManagedDirectory(fx, viaSdk!, FakeKey);
            }));

            cases.Add(CaseAsync("unusable_directory_refused_on_create_and_update", "UT-08: a relative directory, or a missing one outside the home and managed root, is 400 on create and update", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlc-dirs", true).ConfigureAwait(false);
                using HttpClient a = admin.CreateClient(fx.BaseUrl);
                // Not in the temporary folder: on Windows that is inside the home, where a missing directory is accepted.
                string outside = Path.Combine(Path.GetPathRoot(Path.GetTempPath())!, "armada-usertest-nonexistent-" + Guid.NewGuid().ToString("N"));

                await ExpectDirectoryRefusedAsync(a.PostAsync("/api/v1/runtime-logins", JsonHelper.ToJsonContent(new { Name = "relative", Runtime = "ClaudeCode", ConfigDirectory = "../../../etc" })), "absolute", "relative on create").ConfigureAwait(false);
                await ExpectDirectoryRefusedAsync(a.PostAsync("/api/v1/runtime-logins", JsonHelper.ToJsonContent(new { Name = "outside", Runtime = "ClaudeCode", ConfigDirectory = outside })), "does not exist", "missing outside home on create").ConfigureAwait(false);
                await ExpectDirectoryRefusedAsync(a.PostAsync("/api/v1/runtime-logins", JsonHelper.ToJsonContent(new { Name = "outside-key", Runtime = "Codex", Mode = "ApiKey", ConfigDirectory = outside, apiKey = FakeKey })), "does not exist", "missing outside home with a key").ConfigureAwait(false);
                AssertFalse(Directory.Exists(outside), "nothing was created outside the home");

                RuntimeLogin good = await CreateAsync(a, new { Name = "good", Runtime = "ClaudeCode", ConfigDirectory = TestLoginPaths.For("rlc-good") }).ConfigureAwait(false);
                await ExpectDirectoryRefusedAsync(a.PutAsync("/api/v1/runtime-logins/" + good.Id, JsonHelper.ToJsonContent(new { ConfigDirectory = "relative/dir" })), "absolute", "relative on update").ConfigureAwait(false);
                AssertEqual(TestLoginPaths.For("rlc-good"), (await GetAsync<RuntimeLogin>(a, "/api/v1/runtime-logins/" + good.Id).ConfigureAwait(false)).ConfigDirectory, "the stored directory is unchanged");

                string managed = Path.Combine(fx.Settings.RuntimeLogins.ManagedRoot, "rlc-new-" + Guid.NewGuid().ToString("N"));
                RuntimeLogin underRoot = await CreateAsync(a, new { Name = "under-root", Runtime = "ClaudeCode", ConfigDirectory = managed }).ConfigureAwait(false);
                AssertEqual(managed, underRoot.ConfigDirectory, "a missing directory under the managed root is accepted as written");
                AssertFalse(Directory.Exists(managed), "the check creates nothing");
            }));

            cases.Add(CaseAsync("captain_login_mismatch_has_error_code", "UT-09: creating or updating a captain bound to a login of another runtime is 400 with Data.Code RuntimeLoginMismatch", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlc-mismatch", true).ConfigureAwait(false);
                using HttpClient a = admin.CreateClient(fx.BaseUrl);
                RuntimeLogin claude = await CreateAsync(a, new { Name = "claude-personal", Runtime = "ClaudeCode", ConfigDirectory = TestLoginPaths.For("rlc-mismatch") }).ConfigureAwait(false);

                HttpResponseMessage create = await a.PostAsync("/api/v1/captains", JsonHelper.ToJsonContent(new { Name = "codex-wrong", Runtime = "Codex", LoginId = claude.Id })).ConfigureAwait(false);
                await ExpectMismatchAsync(create, claude.Id, "create").ConfigureAwait(false);

                HttpResponseMessage made = await a.PostAsync("/api/v1/captains", JsonHelper.ToJsonContent(new { Name = "codex-right", Runtime = "Codex" })).ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.Created, made, "unbound captain");
                Captain captain = await JsonHelper.DeserializeAsync<Captain>(made).ConfigureAwait(false);
                HttpResponseMessage update = await a.PutAsync("/api/v1/captains/" + captain.Id, JsonHelper.ToJsonContent(new { LoginId = claude.Id })).ConfigureAwait(false);
                await ExpectMismatchAsync(update, claude.Id, "update").ConfigureAwait(false);
            }));

            cases.Add(CaseAsync("create_requires_runtime", "UT-14: REST and MCP create without Runtime is 400 naming Runtime, instead of a silent Claude Code login", async () =>
            {
                E2EServerFixture fx = await E2EServerFixture.AcquireAsync(this).ConfigureAwait(false);
                E2ETenantUser admin = await E2ETenantUser.CreateAsync(fx.AuthClient, "rlc-runtime", true).ConfigureAwait(false);
                using HttpClient a = admin.CreateClient(fx.BaseUrl);
                HttpResponseMessage response = await a.PostAsync("/api/v1/runtime-logins", JsonHelper.ToJsonContent(new { Name = "x1", Mode = "ConfigDirectory" })).ConfigureAwait(false);
                string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                AssertStatusCode(HttpStatusCode.BadRequest, response, body);
                AssertContains("Runtime is required", body, "names the missing field");
                AssertEqual(0L, (await GetAsync<EnumerationResult<RuntimeLogin>>(a, "/api/v1/runtime-logins?name=x1").ConfigureAwait(false)).TotalRecords, "nothing was created");

                using McpToolClient mcp = Mcp(fx, admin);
                await mcp.InitializeAsync().ConfigureAwait(false);
                McpToolCallResult result = await mcp.CallToolResultAsync("create_runtime_login", JsonHelper.Serialize(new { name = "x2" })).ConfigureAwait(false);
                AssertTrue(result.IsError, "MCP refuses: " + result.Text);
                AssertContains("missing required property 'runtime'", result.Text, "MCP names the missing field");
            }));

            return new TestSuiteDescriptor(SuiteId, "Runtime login create and directory rules", cases);
        }

        #endregion

        #region Private-Methods

        private static void AssertKeyInManagedDirectory(E2EServerFixture fx, RuntimeLogin login, string key)
        {
            string expected = Path.Combine(fx.Settings.RuntimeLogins.ManagedRoot, login.Id);
            AssertEqual(Path.GetFullPath(expected), Path.GetFullPath(login.ConfigDirectory ?? ""), "the host assigned <ManagedRoot>/<login id>");
            AssertTrue(Directory.Exists(expected), "the managed directory exists on the host");
            List<string> holding = Directory.GetFiles(expected).Where(f => File.ReadAllText(f).Contains(key, StringComparison.Ordinal)).ToList();
            AssertTrue(holding.Count > 0, "the key file is in the managed directory");
            if (!OperatingSystem.IsWindows())
            {
                foreach (string file in holding)
                {
                    UnixFileMode mode = File.GetUnixFileMode(file);
                    AssertEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, mode & (UnixFileMode)0x1FF, Path.GetFileName(file) + " is owner-only");
                }
            }
        }

        private static async Task ExpectDirectoryRefusedAsync(Task<HttpResponseMessage> call, string fragment, string label)
        {
            HttpResponseMessage response = await call.ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.BadRequest, response, label + ": " + body);
            AssertContains(fragment, body, label);
            AssertFalse(body.Contains("(Parameter '", StringComparison.Ordinal), label + ": no parameter suffix in the message");
        }

        private static async Task ExpectMismatchAsync(HttpResponseMessage response, string loginId, string label)
        {
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.BadRequest, response, label + ": " + body);
            E2eRuntimeLoginErrorBody error = JsonHelper.Deserialize<E2eRuntimeLoginErrorBody>(body);
            AssertNotNull(error.Data, label + ": Data");
            AssertEqual("RuntimeLoginMismatch", error.Data!.Code, label + ": Data.Code");
            AssertEqual(loginId, error.Data.LoginId, label + ": Data.LoginId");
            AssertEqual("Runtime", error.Data.Reason, label + ": Data.Reason");
            AssertFalse(body.Contains("(Parameter '", StringComparison.Ordinal), label + ": no parameter suffix in the message (UT-17)");
        }

        private static async Task<RuntimeLogin> CreateAsync(HttpClient client, object body)
        {
            HttpResponseMessage response = await client.PostAsync("/api/v1/runtime-logins", JsonHelper.ToJsonContent(body)).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.Created, response, "create runtime login: " + await response.Content.ReadAsStringAsync().ConfigureAwait(false));
            return await JsonHelper.DeserializeAsync<RuntimeLogin>(response).ConfigureAwait(false);
        }

        private static async Task<T> GetAsync<T>(HttpClient client, string path)
        {
            HttpResponseMessage response = await client.GetAsync(path).ConfigureAwait(false);
            AssertStatusCode(HttpStatusCode.OK, response, path + ": " + await response.Content.ReadAsStringAsync().ConfigureAwait(false));
            return await JsonHelper.DeserializeAsync<T>(response).ConfigureAwait(false);
        }

        private static McpToolClient Mcp(E2EServerFixture fx, E2ETenantUser user)
        {
            Dictionary<string, string> headers = new Dictionary<string, string> { ["Authorization"] = "Bearer " + user.BearerToken };
            return new McpToolClient("http://127.0.0.1:" + fx.McpPort + "/mcp", null, headers);
        }

        private static TestCaseDescriptor CaseAsync(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { TestTags.EndToEnd });
        }

        #endregion
    }
}
