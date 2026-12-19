namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net.Http;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Settings;
    using Armada.Runtimes.Mcp;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Where secrets live, over REST (AG-8.1, AG-8.3, AG-8.22, AG-8.23): references, secrets of a Harbor, the hosted rules and the
    /// limit, the keys of endpoints and settings, the master key change and the removed workflow inputs.
    /// </summary>
    public sealed class VaultPlacementSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.VaultPlacement";
        private const string Value = "canary-placement-value-60c2";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Vault placement", new List<TestCaseDescriptor>
            {
                Case("a_secret_lives_where_it_says", "A Harbor secret and a reference take no value, and neither is revealed through the Admiral", TestTags.Negative, PlacementAsync),
                Case("hosted_rules_and_limit", "A hosted Admiral keeps no value for runs, and MaxSecrets limits the tenant", TestTags.Negative, HostedAsync),
                Case("keys_of_records_are_secrets", "An endpoint's key is a secret that is renamed and deleted only with it, and no answer or file holds it", TestTags.Negative, EndpointAsync),
                Case("keys_sent_to_tools_go_to_the_vault", "A key sent with the vessel and endpoint tools is in the vault, and no answer, log or file holds it", TestTags.Negative, ToolsAsync),
                Case("a_setting_is_stored_in_the_vault", "A token sent to the settings is in the vault and not in the file", TestTags.Positive, SettingsAsync),
                Case("the_master_key_changes_over_rest", "Only a global admin's elevated session changes the key, and secrets and tokens still work", TestTags.Negative, RotateAsync),
                Case("names_of_secrets_on_a_profile_are_refused", "A workflow profile with RequiredSecrets answers the removal notice", TestTags.Negative, RemovedAsync)
            });
        }

        private static async Task PlacementAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            await server.Server!.Database.Harbors.CreateAsync(new Harbor { Id = "hbr_place", Name = "place", TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId }, ct).ConfigureAwait(false);
            CredentialApi.AssertStatus(400, await Post(client, server.Admin, new { Name = "a", Value = "short" }).ConfigureAwait(false), "a short value");
            CredentialApi.AssertStatus(400, await Post(client, server.Admin, new { Name = "a", HarborId = "hbr_none" }).ConfigureAwait(false), "an unknown Harbor");
            CredentialApi.AssertStatus(400, await Post(client, server.Admin, new { Name = "a", HarborId = "hbr_place", Value }).ConfigureAwait(false), "a value for a Harbor's secret");
            CredentialApi.AssertStatus(400, await Post(client, server.Admin, new { Name = "a", Provider = "OnePassword", ReferenceKey = "--help" }).ConfigureAwait(false), "a bad reference");
            Secret held = await ReadAsync<Secret>(await Post(client, server.Admin, new { Name = "npm", Kind = "RegistryKey", HarborId = "hbr_place" }).ConfigureAwait(false), 201).ConfigureAwait(false);
            AssertEqual(Secret.LocationHarbor, held.Location);
            Secret reference = await ReadAsync<Secret>(await Post(client, server.Admin, new { Name = "op", Provider = "OnePassword", ReferenceKey = "op://ci/npm/token" }).ConfigureAwait(false), 201).ConfigureAwait(false);
            AssertEqual(Secret.LocationProvider, reference.Location);
            foreach (Secret elsewhere in new[] { held, reference })
                await CredentialApi.AssertRefusedAsync(ActRefusal.NotRevealable, 409, await SendAsync(client, HttpMethod.Post, "/api/v1/secrets/" + elsewhere.Id + "/reveal", new { Reason = "why" }, server.Admin).ConfigureAwait(false), elsewhere.Name).ConfigureAwait(false);
            CredentialApi.AssertStatus(400, await SendAsync(client, HttpMethod.Put, "/api/v1/secrets/" + held.Id, new { Value }, server.Admin).ConfigureAwait(false), "no value through the Admiral");
            CredentialApi.AssertStatus(400, await SendAsync(client, HttpMethod.Put, "/api/v1/secrets/" + reference.Id, new { HarborId = "hbr_place" }, server.Admin).ConfigureAwait(false), "it does not move");

            Secret stored = await ReadAsync<Secret>(await Post(client, server.Admin, new { Name = "kept", Value, ExpiresUtc = DateTime.UtcNow.AddDays(30) }).ConfigureAwait(false), 201).ConfigureAwait(false);
            await ReadAsync<Secret>(await SendAsync(client, HttpMethod.Put, "/api/v1/secrets/kept", new { Value = Value + "-2" }, server.Admin).ConfigureAwait(false), 200).ConfigureAwait(false);
            Secret read = await ReadAsync<Secret>(await SendAsync(client, HttpMethod.Get, "/api/v1/secrets/" + stored.Id, null, server.Admin).ConfigureAwait(false), 200).ConfigureAwait(false);
            AssertEqual(2, read.ValueChanges!.Count);

            E2ETenantUser other = await E2ETenantUser.CreateAsync(server.Client, "placer").ConfigureAwait(false);
            TestAdmin admin = await TestAdmin.SignInAsync(server.Server!, other.TenantId, other.UserId).ConfigureAwait(false);
            CredentialApi.AssertStatus(403, await Post(client, admin, new { Name = "f", Provider = "FilePath", ReferenceKey = "/etc/hosts" }).ConfigureAwait(false), "a tenant admin reads no file of the Admiral's host");
            CredentialApi.AssertStatus(400, await Post(client, admin, new { Name = "h", HarborId = "hbr_place" }).ConfigureAwait(false), "nor uses another tenant's Harbor");
        }

        private static async Task HostedAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            E2ETenantUser customer = await E2ETenantUser.CreateAsync(server.Client, "customer").ConfigureAwait(false);
            TestAdmin admin = await TestAdmin.SignInAsync(server.Server!, customer.TenantId, customer.UserId).ConfigureAwait(false);
            await server.Server!.Database.Harbors.CreateAsync(new Harbor { Id = "hbr_cust", Name = "cust", TenantId = customer.TenantId, UserId = customer.UserId }, ct).ConfigureAwait(false);
            server.Settings.HostedMode = true;
            try
            {
                CredentialApi.AssertStatus(403, await Post(client, admin, new { Name = "npm", Kind = "RegistryKey", Value }).ConfigureAwait(false), "a registry key");
                CredentialApi.AssertStatus(403, await Post(client, admin, new { Name = "env", Provider = "EnvironmentVariable", ReferenceKey = "PATH" }).ConfigureAwait(false), "the Admiral's host");
                CredentialApi.AssertStatus(201, await Post(client, admin, new { Name = "npm", Kind = "RegistryKey", HarborId = "hbr_cust" }).ConfigureAwait(false), "on its Harbor");
                CredentialApi.AssertStatus(201, await Post(client, admin, new { Name = "hook", Kind = "WebhookSecret", Value }).ConfigureAwait(false), "what the Admiral uses itself");
                TenantEntitlements entitlements = await server.Server.Database.Tenants.ReadEntitlementsAsync(customer.TenantId, ct).ConfigureAwait(false) ?? new TenantEntitlements { TenantId = customer.TenantId };
                entitlements.MaxSecrets = 2;
                await server.Server.Database.Tenants.UpsertEntitlementsAsync(entitlements, ct).ConfigureAwait(false);
                HttpResponseMessage full = await Post(client, admin, new { Name = "more", Value }).ConfigureAwait(false);
                AssertTrue((int)full.StatusCode >= 400, "the limit");
                AssertContains("TenantLimitExceeded", await full.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
            }
            finally
            {
                server.Settings.HostedMode = false;
            }
        }

        private static async Task EndpointAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            HttpResponseMessage made = await SendAsync(client, HttpMethod.Post, "/api/v1/model-endpoints", new { Name = "local", BaseUrl = "http://127.0.0.1:9", ApiKey = Value }, server.Admin).ConfigureAwait(false);
            string text = await made.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            AssertTrue(made.IsSuccessStatusCode, text);
            AssertFalse(text.Contains(Value, StringComparison.Ordinal), "the answer hides the key");
            ModelEndpoint endpoint = (await server.Server!.Database.ModelEndpoints.EnumerateAsync(ct).ConfigureAwait(false)).Single(e => e.Name == "local");
            AssertEqual(Value, endpoint.ApiKey, "requests carry it");
            string secret = "/api/v1/secrets/model-endpoint." + endpoint.Id + ".api-key";
            CredentialApi.AssertStatus(409, await SendAsync(client, HttpMethod.Delete, secret, null, server.Admin).ConfigureAwait(false), "in use");
            CredentialApi.AssertStatus(409, await SendAsync(client, HttpMethod.Put, secret, new { Name = "other" }, server.Admin).ConfigureAwait(false), "its name stays");
            CredentialApi.AssertStatus(200, await SendAsync(client, HttpMethod.Put, secret, new { Value = Value + "-new" }, server.Admin).ConfigureAwait(false), "its value is replaced");
            AssertEqual(Value + "-new", (await server.Server.Database.ModelEndpoints.ReadAsync(endpoint.Id, ct).ConfigureAwait(false))!.ApiKey);
            foreach (string file in Directory.EnumerateFiles(server.Settings.DataDirectory, "*", SearchOption.AllDirectories))
                AssertFalse(Holds(file, Value), "no file holds the key: " + file);
            AssertTrue((await SendAsync(client, HttpMethod.Delete, "/api/v1/model-endpoints/" + endpoint.Id, null, server.Admin).ConfigureAwait(false)).IsSuccessStatusCode);
            CredentialApi.AssertStatus(404, await SendAsync(client, HttpMethod.Get, secret, null, server.Admin).ConfigureAwait(false), "gone with it");
        }

        private static async Task SettingsAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            HttpResponseMessage put = await SendAsync(client, HttpMethod.Put, "/api/v1/settings", new { Push = new { ExpoAccessToken = Value } }, server.Admin).ConfigureAwait(false);
            AssertTrue(put.IsSuccessStatusCode, await put.Content.ReadAsStringAsync(ct).ConfigureAwait(false));
            AssertEqual(Value, server.Settings.Push.ExpoAccessToken);
            string? file = server.Settings.SettingsFilePath;
            if (file != null && File.Exists(file))
            {
                string saved = await File.ReadAllTextAsync(file, ct).ConfigureAwait(false);
                AssertFalse(saved.Contains(Value, StringComparison.Ordinal), "not in the file");
                AssertContains("settings.expo-access-token", saved);
            }

            CredentialApi.AssertStatus(200, await SendAsync(client, HttpMethod.Put, "/api/v1/secrets/settings.expo-access-token", new { Value = Value + "-new" }, server.Admin).ConfigureAwait(false), "replaced in the vault");
            AssertEqual(Value + "-new", server.Settings.Push.ExpoAccessToken, "in use without a restart");
        }

        private static async Task ToolsAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            DatabaseDriver database = server.Server!.Database;
            Fleet fleet = await database.Fleets.CreateAsync(new Fleet("tools") { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId }, ct).ConfigureAwait(false);
            List<string> answers = new List<string>();
            using McpToolClient tools = new McpToolClient("http://127.0.0.1:" + server.Settings.McpPort + "/mcp", null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + server.AdminToken });
            await tools.InitializeAsync(ct).ConfigureAwait(false);
            async Task CallAsync(string tool, object arguments)
            {
                Armada.Runtimes.Mcp.McpToolCallResult result = await tools.CallToolResultAsync(tool, JsonSerializer.Serialize(arguments), ct).ConfigureAwait(false);
                answers.Add(McpToolClient.RenderResultText(result));
                AssertFalse(result.IsError, tool + ": " + answers.Last());
            }

            await CallAsync("add_vessel", new { name = "tooled", repoUrl = "https://example.invalid/tooled.git", fleetId = fleet.Id, gitHubTokenOverride = Value }).ConfigureAwait(false);
            Vessel vessel = (await database.Vessels.EnumerateAsync(ct).ConfigureAwait(false)).Single(v => v.Name == "tooled");
            SecretStore store = new SecretStore(database, database.Secrets!);
            AssertEqual(Value, await store.UseAsync(Constants.DefaultTenantId, "vessel." + vessel.Id + ".github-token", ct).ConfigureAwait(false));
            await CallAsync("update_vessel", new { vesselId = vessel.Id, gitHubTokenOverride = Value + "-b" }).ConfigureAwait(false);
            AssertEqual(Value + "-b", await store.UseAsync(Constants.DefaultTenantId, "vessel." + vessel.Id + ".github-token", ct).ConfigureAwait(false));
            await CallAsync("create_model_endpoint", new { name = "tooled", provider = "OpenAICompatible", kind = "Inference", baseUrl = "http://127.0.0.1:9", model = "stub", apiKey = Value }).ConfigureAwait(false);
            ModelEndpoint endpoint = (await database.ModelEndpoints.EnumerateAsync(ct).ConfigureAwait(false)).Single(e => e.Name == "tooled");
            AssertEqual(Value, await store.UseAsync(Constants.DefaultTenantId, "model-endpoint." + endpoint.Id + ".api-key", ct).ConfigureAwait(false));
            AssertFalse(String.Join("\n", answers).Contains(Value, StringComparison.Ordinal), "no answer echoes it");
            foreach (string file in Directory.EnumerateFiles(server.Settings.DataDirectory, "*", SearchOption.AllDirectories))
                AssertFalse(Holds(file, Value), "no log, database or other file holds it: " + file);
        }

        private static async Task RotateAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            const string path = "/api/v1/vault/rotate-key";
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await SendAsync(client, HttpMethod.Post, path, new { }, server.AdminToken, null).ConfigureAwait(false), "a token").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await SendAsync(client, HttpMethod.Post, path, new { }, (await CredentialApi.SignInAsync(client, TestAdmin.Password).ConfigureAwait(false)).Token!, null).ConfigureAwait(false), "no elevation").ConfigureAwait(false);
            E2ETenantUser other = await E2ETenantUser.CreateAsync(server.Client, "rotator").ConfigureAwait(false);
            TestAdmin admin = await TestAdmin.SignInAsync(server.Server!, other.TenantId, other.UserId).ConfigureAwait(false);
            CredentialApi.AssertStatus(403, await SendAsync(client, HttpMethod.Post, path, new { }, admin).ConfigureAwait(false), "a tenant admin");
            Secret secret = await ReadAsync<Secret>(await Post(client, server.Admin, new { Name = "kept", Value }).ConfigureAwait(false), 201).ConfigureAwait(false);
            MasterKeyChange change = await ReadAsync<MasterKeyChange>(await SendAsync(client, HttpMethod.Post, path, new { }, server.Admin).ConfigureAwait(false), 200).ConfigureAwait(false);
            AssertTrue(change.Secrets >= 1 && change.Tokens >= 1, change.Secrets + " and " + change.Tokens);
            RevealedSecret shown = await ReadAsync<RevealedSecret>(await SendAsync(client, HttpMethod.Post, "/api/v1/secrets/" + secret.Id + "/reveal", new { Reason = "check" }, server.Admin).ConfigureAwait(false), 200).ConfigureAwait(false);
            AssertEqual(Value, shown.Value);
            CredentialApi.AssertStatus(200, await SendAsync(client, HttpMethod.Get, "/api/v1/secrets", null, server.AdminToken, null).ConfigureAwait(false), "tokens keep working");
        }

        private static async Task RemovedAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            HttpResponseMessage refused = await SendAsync(client, HttpMethod.Post, "/api/v1/workflow-profiles", new { Name = "p", RequiredSecrets = new[] { "NPM_TOKEN" } }, server.Admin).ConfigureAwait(false);
            string text = await refused.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
            AssertTrue((int)refused.StatusCode >= 400, text);
            AssertContains("RequiredInputs", text);
        }

        private static bool Holds(string file, string value)
        {
            try
            {
                using (FileStream stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (StreamReader reader = new StreamReader(stream, System.Text.Encoding.Latin1))
                    return reader.ReadToEnd().Contains(value, StringComparison.Ordinal);
            }
            catch (IOException)
            {
                return false;
            }
        }

        private static async Task<T> ReadAsync<T>(HttpResponseMessage response, int status)
        {
            CredentialApi.AssertStatus(status, response, await response.Content.ReadAsStringAsync().ConfigureAwait(false));
            return await JsonHelper.DeserializeAsync<T>(response).ConfigureAwait(false);
        }

        private static Task<HttpResponseMessage> Post(HttpClient client, TestAdmin admin, object body)
        {
            return SendAsync(client, HttpMethod.Post, "/api/v1/secrets", body, admin);
        }

        private static Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, object? body, TestAdmin admin)
        {
            return SendAsync(client, method, path, body, admin.Session, admin.Elevation);
        }

        private static Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, object? body, string token, string? elevation)
        {
            return CredentialApi.SendAsync(client, method, path, body, token, elevation);
        }

        private static async Task<InProcessArmadaServer> StartAsync(Action<ArmadaSettings>? configure = null)
        {
            string data = TestTemp.NewDirectory("vault");
            DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(data, "armada.db") };
            TestDatabaseHelper.SeedDatabaseFile(database.Filename);
            return await InProcessArmadaServer.StartAsync(data, database, configure).ConfigureAwait(false);
        }

        private static HttpClient Anonymous(InProcessArmadaServer server)
        {
            return new HttpClient { BaseAddress = new Uri(server.BaseUrl), Timeout = TimeSpan.FromSeconds(30) };
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { tag, TestTags.EndToEnd });
        }
    }
}
