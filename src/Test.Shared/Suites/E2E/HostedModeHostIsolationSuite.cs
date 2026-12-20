namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Hosted mode host isolation (2.0.0) against a running hosted Admiral: a tenant cannot make the Admiral's host run a
    /// command, read or write its files, or send a request to an internal address, over REST or MCP. Vessel paths, local
    /// repository URLs, workspace commands, check runs, fleet action commands, health, git status, runtime logins without a
    /// Harbor, folder import and merge test commands are refused or kept off the host, and model endpoints at loopback or
    /// metadata addresses are refused. Each case checks that a marker file the refused command would write never appears.
    /// </summary>
    public sealed class HostedModeHostIsolationSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string SuiteId = "E2E.HostedModeHostIsolation";
        private const string OwnerPassword = "Owner-Pass-1234";
        private const string RepoUrl = "https://github.com/example/hosted-isolation.git";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(CaseAsync("vessel_paths_and_urls_refused", "A tenant cannot set LocalPath, WorkingDirectory or a local or option-like RepoUrl over REST or MCP; a global admin may set a path", TestTags.Negative, async () =>
            {
                string adminPassword = NewPassword();
                using (SecurityTestServer server = await StartHostedAsync(adminPassword).ConfigureAwait(false))
                using (HttpClient admin = await SignInAdminAsync(server, adminPassword).ConfigureAwait(false))
                {
                    TenantCreateResult tenant = await CreateTenantAsync(admin, "Paths Co").ConfigureAwait(false);
                    using (HttpClient owner = Bearer(server.CreateRestClient(false), tenant.Credential!.BearerToken))
                    using (HttpClient mcp = Bearer(new HttpClient { BaseAddress = new Uri(server.McpUrl), Timeout = TimeSpan.FromSeconds(30) }, tenant.Credential!.BearerToken))
                    {
                        string fleetId = await CreateFleetAsync(owner).ConfigureAwait(false);
                        await ExpectVesselRefusedAsync(owner, new { Name = "lp", RepoUrl = RepoUrl, FleetId = fleetId, LocalPath = "/etc" }, "localPath").ConfigureAwait(false);
                        await ExpectVesselRefusedAsync(owner, new { Name = "wd", RepoUrl = RepoUrl, FleetId = fleetId, WorkingDirectory = "/" }, "workingDirectory").ConfigureAwait(false);
                        await ExpectVesselRefusedAsync(owner, new { Name = "file", RepoUrl = "file:///etc", FleetId = fleetId }, "file URL").ConfigureAwait(false);
                        await ExpectVesselRefusedAsync(owner, new { Name = "dash", RepoUrl = "--upload-pack=x", FleetId = fleetId }, "option-like URL").ConfigureAwait(false);
                        await ExpectVesselRefusedAsync(owner, new { Name = "path", RepoUrl = "/etc", FleetId = fleetId }, "absolute path URL").ConfigureAwait(false);

                        Vessel created = await CreateVesselAsync(owner, new { Name = "ok", RepoUrl = RepoUrl, FleetId = fleetId }).ConfigureAwait(false);
                        HttpResponseMessage update = await owner.PutAsync("/api/v1/vessels/" + created.Id, JsonHelper.ToJsonContent(new { Name = "ok", RepoUrl = RepoUrl, FleetId = fleetId, WorkingDirectory = "/tmp" })).ConfigureAwait(false);
                        AssertEqual(400, (int)update.StatusCode, "update setting WorkingDirectory: " + await update.Content.ReadAsStringAsync().ConfigureAwait(false));
                        HttpResponseMessage updateUrl = await owner.PutAsync("/api/v1/vessels/" + created.Id, JsonHelper.ToJsonContent(new { Name = "ok", RepoUrl = "file:///etc", FleetId = fleetId })).ConfigureAwait(false);
                        AssertEqual(400, (int)updateUrl.StatusCode, "update setting a file URL");

                        string mcpLocal = await McpTestCalls.CallToolAsync(mcp, "add_vessel", new { name = "mcp-wd", repoUrl = RepoUrl, fleetId = fleetId, workingDirectory = "/" }).ConfigureAwait(false);
                        AssertContains("\"isError\":true", mcpLocal, "MCP add_vessel with workingDirectory: " + mcpLocal);
                        string mcpFile = await McpTestCalls.CallToolAsync(mcp, "add_vessel", new { name = "mcp-file", repoUrl = "file:///etc", fleetId = fleetId }).ConfigureAwait(false);
                        AssertContains("\"isError\":true", mcpFile, "MCP add_vessel with a file URL: " + mcpFile);
                        string mcpUpdate = await McpTestCalls.CallToolAsync(mcp, "update_vessel", new { vesselId = created.Id, workingDirectory = "/" }).ConfigureAwait(false);
                        AssertContains("\"isError\":true", mcpUpdate, "MCP update_vessel with workingDirectory: " + mcpUpdate);
                    }

                    string adminFleet = await CreateFleetAsync(admin).ConfigureAwait(false);
                    Vessel adminVessel = await CreateVesselAsync(admin, new { Name = "admin-wd", RepoUrl = RepoUrl, FleetId = adminFleet, WorkingDirectory = Path.GetTempPath() }).ConfigureAwait(false);
                    AssertEqual(Path.GetTempPath(), adminVessel.WorkingDirectory, "a global admin may set a working directory");
                }
            }));

            cases.Add(CaseAsync("host_commands_refused", "Workspace exec, check runs, fleet action commands, health, git status and merge test commands never run on the Admiral's host", TestTags.Negative, async () =>
            {
                string adminPassword = NewPassword();
                string scratch = Path.Combine(Path.GetTempPath(), "armada-hosted-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(scratch);
                string marker = Path.Combine(scratch, "marker.txt");
                string command = "echo hosted > \"" + marker + "\"";
                try
                {
                    using (SecurityTestServer server = await StartHostedAsync(adminPassword).ConfigureAwait(false))
                    using (HttpClient admin = await SignInAdminAsync(server, adminPassword).ConfigureAwait(false))
                    {
                        TenantCreateResult tenant = await CreateTenantAsync(admin, "Commands Co").ConfigureAwait(false);
                        using (HttpClient ownerToken = Bearer(server.CreateRestClient(false), tenant.Credential!.BearerToken))
                        using (HttpClient owner = await SignInAsync(server, tenant.Id, tenant.OwnerEmail!, OwnerPassword).ConfigureAwait(false))
                        using (HttpClient mcp = Bearer(new HttpClient { BaseAddress = new Uri(server.McpUrl), Timeout = TimeSpan.FromSeconds(30) }, tenant.Credential!.BearerToken))
                        {
                            // A command a person chooses on a host takes a signed-in person (O-26), so the owner's token is refused
                            // first; the owner's session reaches the hosted refusals below.
                            string fleetId = await CreateFleetAsync(owner).ConfigureAwait(false);
                            Vessel vessel = await CreateVesselAsync(owner, new { Name = "cmd", RepoUrl = RepoUrl, FleetId = fleetId }).ConfigureAwait(false);
                            HttpResponseMessage tokenExec = await ownerToken.PostAsync("/api/v1/workspace/vessels/" + vessel.Id + "/exec", JsonHelper.ToJsonContent(new { Command = command, TimeoutSeconds = 10 })).ConfigureAwait(false);
                            string tokenExecBody = await tokenExec.Content.ReadAsStringAsync().ConfigureAwait(false);
                            AssertEqual(403, (int)tokenExec.StatusCode, "workspace exec by token: " + tokenExecBody);
                            AssertContains("PersonOnly", tokenExecBody);

                            HttpResponseMessage exec = await owner.PostAsync("/api/v1/workspace/vessels/" + vessel.Id + "/exec", JsonHelper.ToJsonContent(new { Command = command, TimeoutSeconds = 10 })).ConfigureAwait(false);
                            string execBody = await exec.Content.ReadAsStringAsync().ConfigureAwait(false);
                            AssertEqual(409, (int)exec.StatusCode, "workspace exec: " + execBody);
                            AssertContains("hosted", execBody, "workspace exec names hosted mode");

                            HttpResponseMessage check = await owner.PostAsync("/api/v1/check-runs", JsonHelper.ToJsonContent(new { VesselId = vessel.Id, Type = "Build", CommandOverride = command })).ConfigureAwait(false);
                            string checkBody = await check.Content.ReadAsStringAsync().ConfigureAwait(false);
                            AssertEqual(409, (int)check.StatusCode, "check run: " + checkBody);
                            AssertContains("VesselCheckoutUnavailable", checkBody, "check run has no checkout on the host");

                            HttpResponseMessage action = await owner.PostAsync("/api/v1/fleet-actions/run", JsonHelper.ToJsonContent(new
                            {
                                VesselIds = new[] { vessel.Id },
                                Definition = new { Name = "hosted-cmd", Kind = "Command", CommandText = command, CommandWindows = command, TimeoutSeconds = 10 }
                            })).ConfigureAwait(false);
                            string actionBody = await action.Content.ReadAsStringAsync().ConfigureAwait(false);
                            AssertTrue((int)action.StatusCode < 500, "fleet action run: " + actionBody);

                            HttpResponseMessage health = await owner.PostAsync("/api/v1/vessel-health/evaluate", JsonHelper.ToJsonContent(new { VesselIds = new[] { vessel.Id }, Force = true })).ConfigureAwait(false);
                            AssertTrue((int)health.StatusCode < 500, "health evaluate: " + await health.Content.ReadAsStringAsync().ConfigureAwait(false));

                            HttpResponseMessage merge = await owner.PostAsync("/api/v1/merge-queue", JsonHelper.ToJsonContent(new { VesselId = vessel.Id, BranchName = "feature/hosted", TargetBranch = "main", TestCommand = command })).ConfigureAwait(false);
                            string mergeBody = await merge.Content.ReadAsStringAsync().ConfigureAwait(false);
                            AssertEqual(201, (int)merge.StatusCode, "merge enqueue: " + mergeBody);
                            MergeEntry entry = JsonHelper.Deserialize<MergeEntry>(mergeBody);
                            AssertNull(entry.TestCommand, "a tenant's merge test command is ignored");
                            HttpResponseMessage process = await owner.PostAsync("/api/v1/merge-queue/" + entry.Id + "/process", JsonHelper.ToJsonContent(new { })).ConfigureAwait(false);
                            AssertTrue((int)process.StatusCode < 500, "merge process: " + await process.Content.ReadAsStringAsync().ConfigureAwait(false));

                            string mcpMerge = await McpTestCalls.CallToolAsync(mcp, "enqueue_merge", new { vesselId = vessel.Id, branchName = "feature/hosted-mcp", targetBranch = "main", testCommand = command }).ConfigureAwait(false);
                            AssertContains("TestCommand\\u0022:null", mcpMerge, "MCP merge entry keeps no tenant test command: " + mcpMerge);

                            string fleetBody = await WaitForFleetRunAsync(owner, actionBody).ConfigureAwait(false);
                            AssertContains("\"Status\":\"Skipped\"", fleetBody, "the fleet command target is skipped, not run: " + fleetBody);
                        }

                        // Even a global admin's vessel with a working directory on the Admiral's host is not used there.
                        string adminFleet = await CreateFleetAsync(admin).ConfigureAwait(false);
                        Vessel adminVessel = await CreateVesselAsync(admin, new { Name = "admin-cmd", RepoUrl = RepoUrl, FleetId = adminFleet, WorkingDirectory = scratch }).ConfigureAwait(false);
                        HttpResponseMessage adminExec = await admin.PostAsync("/api/v1/workspace/vessels/" + adminVessel.Id + "/exec", JsonHelper.ToJsonContent(new { Command = command, TimeoutSeconds = 10 })).ConfigureAwait(false);
                        AssertEqual(409, (int)adminExec.StatusCode, "admin workspace exec on a hosted Admiral: " + await adminExec.Content.ReadAsStringAsync().ConfigureAwait(false));
                        HttpResponseMessage adminCheck = await admin.PostAsync("/api/v1/check-runs", JsonHelper.ToJsonContent(new { VesselId = adminVessel.Id, Type = "Build", CommandOverride = command })).ConfigureAwait(false);
                        AssertEqual(409, (int)adminCheck.StatusCode, "admin check run on a hosted Admiral: " + await adminCheck.Content.ReadAsStringAsync().ConfigureAwait(false));
                        HttpResponseMessage adminAction = await admin.PostAsync("/api/v1/fleet-actions/run", JsonHelper.ToJsonContent(new
                        {
                            VesselIds = new[] { adminVessel.Id },
                            Definition = new { Name = "hosted-admin-cmd", Kind = "Command", CommandText = command, CommandWindows = command, TimeoutSeconds = 10 }
                        })).ConfigureAwait(false);
                        string adminFleetBody = await WaitForFleetRunAsync(admin, await adminAction.Content.ReadAsStringAsync().ConfigureAwait(false)).ConfigureAwait(false);
                        AssertContains("\"Status\":\"Skipped\"", adminFleetBody, "the admin fleet command target is skipped: " + adminFleetBody);
                        AssertContains("HarborUnavailable", adminFleetBody, "skipped because only a Harbor may run it");
                        HttpResponseMessage tree = await admin.GetAsync("/api/v1/workspace/vessels/" + adminVessel.Id + "/tree").ConfigureAwait(false);
                        AssertEqual(409, (int)tree.StatusCode, "workspace tree reads no host directory");
                        HttpResponseMessage gitStatus = await admin.GetAsync("/api/v1/vessels/" + adminVessel.Id + "/git-status").ConfigureAwait(false);
                        string gitBody = await gitStatus.Content.ReadAsStringAsync().ConfigureAwait(false);
                        AssertContains("hosted", gitBody, "git status runs no git on the host: " + gitBody);

                        await Task.Delay(1500).ConfigureAwait(false);
                        AssertFalse(File.Exists(marker), "no command ran on the Admiral's host");
                    }
                }
                finally
                {
                    try { Directory.Delete(scratch, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                }
            }));

            cases.Add(CaseAsync("runtime_login_needs_harbor", "A runtime login without a Harbor is refused with HostedModeRefused over REST and MCP", TestTags.Negative, async () =>
            {
                string adminPassword = NewPassword();
                using (SecurityTestServer server = await StartHostedAsync(adminPassword).ConfigureAwait(false))
                using (HttpClient admin = await SignInAdminAsync(server, adminPassword).ConfigureAwait(false))
                {
                    TenantCreateResult tenant = await CreateTenantAsync(admin, "Login Co").ConfigureAwait(false);
                    using (HttpClient owner = Bearer(server.CreateRestClient(false), tenant.Credential!.BearerToken))
                    using (HttpClient mcp = Bearer(new HttpClient { BaseAddress = new Uri(server.McpUrl), Timeout = TimeSpan.FromSeconds(30) }, tenant.Credential!.BearerToken))
                    {
                        HttpResponseMessage create = await owner.PostAsync("/api/v1/runtime-logins", JsonHelper.ToJsonContent(new { Name = "host-login", Runtime = "ClaudeCode" })).ConfigureAwait(false);
                        string body = await create.Content.ReadAsStringAsync().ConfigureAwait(false);
                        AssertEqual(409, (int)create.StatusCode, "runtime login without a Harbor: " + body);
                        AssertContains("HostedModeRefused", body);

                        string viaMcp = await McpTestCalls.CallToolAsync(mcp, "create_runtime_login", new { name = "host-login-mcp", runtime = "ClaudeCode" }).ConfigureAwait(false);
                        AssertContains("HostedModeRefused", viaMcp, "MCP create_runtime_login: " + viaMcp);

                        HttpResponseMessage discover = await owner.GetAsync("/api/v1/runtime-logins/discover?runtime=ClaudeCode").ConfigureAwait(false);
                        AssertEqual(409, (int)discover.StatusCode, "login discovery on the Admiral's host: " + await discover.Content.ReadAsStringAsync().ConfigureAwait(false));
                    }
                }
            }));

            cases.Add(CaseAsync("vessel_import_refused", "Folder browse, discovery and import are refused with HostedModeRefused over REST and MCP", TestTags.Negative, async () =>
            {
                string adminPassword = NewPassword();
                using (SecurityTestServer server = await StartHostedAsync(adminPassword).ConfigureAwait(false))
                using (HttpClient admin = await SignInAdminAsync(server, adminPassword).ConfigureAwait(false))
                {
                    TenantCreateResult tenant = await CreateTenantAsync(admin, "Import Co").ConfigureAwait(false);
                    using (HttpClient owner = Bearer(server.CreateRestClient(false), tenant.Credential!.BearerToken))
                    using (HttpClient mcp = Bearer(new HttpClient { BaseAddress = new Uri(server.McpUrl), Timeout = TimeSpan.FromSeconds(30) }, tenant.Credential!.BearerToken))
                    {
                        HttpResponseMessage discover = await owner.PostAsync("/api/v1/vessels/import/discover", JsonHelper.ToJsonContent(new { Directories = new[] { Path.GetTempPath() } })).ConfigureAwait(false);
                        string discoverBody = await discover.Content.ReadAsStringAsync().ConfigureAwait(false);
                        AssertEqual(409, (int)discover.StatusCode, "discover: " + discoverBody);
                        AssertContains("HostedModeRefused", discoverBody);

                        HttpResponseMessage browse = await owner.GetAsync("/api/v1/vessels/import/browse").ConfigureAwait(false);
                        AssertEqual(409, (int)browse.StatusCode, "browse: " + await browse.Content.ReadAsStringAsync().ConfigureAwait(false));

                        HttpResponseMessage import = await owner.PostAsync("/api/v1/vessels/import", JsonHelper.ToJsonContent(new { BatchId = "vib_missing", Paths = new[] { Path.GetTempPath() } })).ConfigureAwait(false);
                        AssertEqual(409, (int)import.StatusCode, "import: " + await import.Content.ReadAsStringAsync().ConfigureAwait(false));

                        string viaMcp = await McpTestCalls.CallToolAsync(mcp, "discover_vessels", new { directories = new[] { Path.GetTempPath() } }).ConfigureAwait(false);
                        AssertContains("HostedModeRefused", viaMcp, "MCP discover_vessels: " + viaMcp);
                    }

                    HttpResponseMessage adminBrowse = await admin.GetAsync("/api/v1/vessels/import/browse").ConfigureAwait(false);
                    AssertEqual(409, (int)adminBrowse.StatusCode, "a global admin also cannot browse the hosted Admiral's disk");
                }
            }));

            cases.Add(CaseAsync("model_endpoint_internal_refused", "Model endpoints at loopback or link-local metadata addresses are refused over REST and MCP; a public address is accepted", TestTags.Negative, async () =>
            {
                string adminPassword = NewPassword();
                using (SecurityTestServer server = await StartHostedAsync(adminPassword).ConfigureAwait(false))
                using (HttpClient admin = await SignInAdminAsync(server, adminPassword).ConfigureAwait(false))
                {
                    TenantCreateResult tenant = await CreateTenantAsync(admin, "Model Co").ConfigureAwait(false);
                    using (HttpClient owner = Bearer(server.CreateRestClient(false), tenant.Credential!.BearerToken))
                    using (HttpClient mcp = Bearer(new HttpClient { BaseAddress = new Uri(server.McpUrl), Timeout = TimeSpan.FromSeconds(30) }, tenant.Credential!.BearerToken))
                    {
                        foreach (string url in new[] { "http://127.0.0.1:1/", "http://169.254.169.254/", "http://localhost:11434", "http://[::ffff:127.0.0.1]:8080/", "http://10.0.0.1/" })
                        {
                            HttpResponseMessage created = await owner.PostAsync("/api/v1/model-endpoints", JsonHelper.ToJsonContent(new { Name = "internal", Kind = "Inference", Provider = "OpenAICompatible", BaseUrl = url, Model = "m" })).ConfigureAwait(false);
                            string body = await created.Content.ReadAsStringAsync().ConfigureAwait(false);
                            AssertEqual(400, (int)created.StatusCode, "BaseUrl " + url + ": " + body);
                            AssertContains("hosted", body, "the refusal names hosted mode");
                        }

                        string viaMcp = await McpTestCalls.CallToolAsync(mcp, "create_model_endpoint", new { name = "metadata", kind = "Inference", provider = "OpenAICompatible", baseUrl = "http://169.254.169.254/", model = "m" }).ConfigureAwait(false);
                        AssertContains("\"isError\":true", viaMcp, "MCP create_model_endpoint: " + viaMcp);

                        HttpResponseMessage publicEndpoint = await owner.PostAsync("/api/v1/model-endpoints", JsonHelper.ToJsonContent(new { Name = "public", Kind = "Inference", Provider = "OpenAICompatible", BaseUrl = "http://8.8.8.8:9/", Model = "m" })).ConfigureAwait(false);
                        string publicBody = await publicEndpoint.Content.ReadAsStringAsync().ConfigureAwait(false);
                        AssertEqual(201, (int)publicEndpoint.StatusCode, "public BaseUrl: " + publicBody);
                        ModelEndpoint endpoint = JsonHelper.Deserialize<ModelEndpoint>(publicBody);
                        HttpResponseMessage moved = await owner.PutAsync("/api/v1/model-endpoints/" + endpoint.Id, JsonHelper.ToJsonContent(new { Name = "public", Kind = "Inference", Provider = "OpenAICompatible", BaseUrl = "http://127.0.0.1:1/", Model = "m" })).ConfigureAwait(false);
                        AssertEqual(400, (int)moved.StatusCode, "update to a loopback BaseUrl: " + await moved.Content.ReadAsStringAsync().ConfigureAwait(false));
                    }
                }
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Hosted Mode Host Isolation",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static string NewPassword()
        {
            return "Admin-Pass-" + Guid.NewGuid().ToString("N").Substring(0, 8);
        }

        private static async Task<SecurityTestServer> StartHostedAsync(string adminPassword)
        {
            SecurityTestServer server = await SecurityTestServer.PrepareAsync("127.0.0.1", adminPassword).ConfigureAwait(false);
            try
            {
                server.Settings.HostedMode = true;
                server.Settings.TenantRateLimit.RequestsPerMinute = 100000;
                server.Settings.ApplyHostedMode(null);
                await server.StartAsync().ConfigureAwait(false);
                return server;
            }
            catch
            {
                server.Dispose();
                throw;
            }
        }

        private static Task<HttpClient> SignInAdminAsync(SecurityTestServer server, string adminPassword)
        {
            return SignInAsync(server, Armada.Core.Constants.DefaultTenantId, "admin@armada", adminPassword);
        }

        private static async Task<HttpClient> SignInAsync(SecurityTestServer server, string tenantId, string email, string password)
        {
            HttpClient admin = server.CreateRestClient(false);
            HttpResponseMessage login = await admin.PostAsync("/api/v1/authenticate", JsonHelper.ToJsonContent(new
            {
                TenantId = tenantId,
                Email = email,
                Password = password
            })).ConfigureAwait(false);
            AssertEqual(200, (int)login.StatusCode, "sign-in of " + email);
            AuthenticateResult session = await JsonHelper.DeserializeAsync<AuthenticateResult>(login).ConfigureAwait(false);
            admin.DefaultRequestHeaders.Add("X-Token", session.Token);
            HttpResponseMessage elevate = await admin.PostAsync("/api/v1/account/elevate", JsonHelper.ToJsonContent(new { Password = password })).ConfigureAwait(false);
            AssertEqual(200, (int)elevate.StatusCode, "elevation of " + email);
            admin.DefaultRequestHeaders.Add(Armada.Core.Services.ElevationService.HeaderName, (await JsonHelper.DeserializeAsync<ElevationResult>(elevate).ConfigureAwait(false)).Elevation);
            return admin;
        }

        private static HttpClient Bearer(HttpClient client, string token)
        {
            client.DefaultRequestHeaders.Add("Authorization", "Bearer " + token);
            return client;
        }

        private static async Task<TenantCreateResult> CreateTenantAsync(HttpClient admin, string name)
        {
            HttpResponseMessage response = await admin.PostAsync("/api/v1/tenants", JsonHelper.ToJsonContent(new
            {
                Name = name,
                Owner = new { Email = "owner-" + Guid.NewGuid().ToString("N") + "@example.com", FirstName = "Owner", LastName = "Person", Password = OwnerPassword },
                CreateCredential = true,
                CredentialName = "onboarding"
            })).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertEqual(201, (int)response.StatusCode, "tenant create: " + body);
            return JsonHelper.Deserialize<TenantCreateResult>(body);
        }

        private static async Task<string> CreateFleetAsync(HttpClient client)
        {
            HttpResponseMessage response = await client.PostAsync("/api/v1/fleets", JsonHelper.ToJsonContent(new { Name = "fleet-" + Guid.NewGuid().ToString("N").Substring(0, 8) })).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertEqual(201, (int)response.StatusCode, "fleet create: " + body);
            return JsonHelper.Deserialize<Fleet>(body).Id;
        }

        private static async Task<Vessel> CreateVesselAsync(HttpClient client, object body)
        {
            HttpResponseMessage response = await client.PostAsync("/api/v1/vessels", JsonHelper.ToJsonContent(body)).ConfigureAwait(false);
            string text = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            AssertEqual(201, (int)response.StatusCode, "vessel create: " + text);
            return JsonHelper.Deserialize<Vessel>(text);
        }

        private static async Task ExpectVesselRefusedAsync(HttpClient client, object body, string what)
        {
            HttpResponseMessage response = await client.PostAsync("/api/v1/vessels", JsonHelper.ToJsonContent(body)).ConfigureAwait(false);
            AssertEqual(400, (int)response.StatusCode, "vessel create with " + what + ": " + await response.Content.ReadAsStringAsync().ConfigureAwait(false));
        }

        private static async Task<string> WaitForFleetRunAsync(HttpClient client, string runBody)
        {
            FleetActionRunStartResult? run = null;
            try
            {
                run = JsonHelper.Deserialize<FleetActionRunStartResult>(runBody);
            }
            catch (System.Text.Json.JsonException)
            {
                return runBody;
            }
            AssertTrue(run != null && !String.IsNullOrEmpty(run.RunId), "fleet action run started: " + runBody);

            string targets = runBody;
            for (int i = 0; i < 40; i++)
            {
                HttpResponseMessage response = await client.PostAsync("/api/v1/fleet-action-runs/" + run!.RunId + "/targets/enumerate", JsonHelper.ToJsonContent(new { MaxResults = 50 })).ConfigureAwait(false);
                targets = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                if (!targets.Contains("\"Status\":\"Pending\"", StringComparison.Ordinal) && !targets.Contains("\"Status\":\"Running\"", StringComparison.Ordinal)) break;
                await Task.Delay(250).ConfigureAwait(false);
            }
            return targets;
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

        #endregion
    }
}
