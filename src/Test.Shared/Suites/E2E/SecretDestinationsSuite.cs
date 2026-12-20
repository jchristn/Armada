namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Runtimes.Mcp;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Who chooses where a secret goes (O-21): naming one in a notification endpoint, a tool server, a registry or a workflow
    /// profile, or moving a record that has one, is a signed-in person's act with an elevation. Everything else stays with the role.
    /// </summary>
    public sealed class SecretDestinationsSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.SecretDestinations";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Where secrets are sent", new List<TestCaseDescriptor>
            {
                Case("notification_endpoint", "The credential and the address of a notification endpoint", ct => WalkAsync("/api/v1/notification-endpoints", "Endpoint",
                    secret => new { Name = "pager", Url = "https://198.51.100.7/hook", Events = new[] { "*" }, CredentialSecret = secret },
                    secret => new { Url = "https://198.51.100.8/hook" }, secret => new { CooldownSeconds = 30 }, secret => new { CredentialSecret = "" })),
                Case("tool_server", "The environment and the command of a tool server", ct => WalkAsync("/api/v1/tool-servers", null,
                    secret => new { Name = "search", Transport = "Stdio", Command = "search-mcp", EffectClass = "ReadOnly", Environment = new[] { new { Name = "KEY", Secret = secret } } },
                    secret => new { Command = "other-mcp" }, secret => new { Description = "Finds things" }, secret => new { Environment = Array.Empty<object>() })),
                Case("registry", "The key and the address of a registry", ct => WalkAsync("/api/v1/registries", null,
                    secret => Registry("https://198.51.100.7/npm", secret, null), secret => Registry("https://198.51.100.8/npm", secret, null), secret => Registry("https://198.51.100.7/npm", secret, "one package"), secret => Registry("https://198.51.100.7/npm", null, null))),
                Case("workflow_profile", "The declared secrets and the commands of a workflow profile", ct => WalkAsync("/api/v1/workflow-profiles", null,
                    secret => Profile("npm run build", secret, null), secret => Profile("npm run other", secret, null), secret => Profile("npm run build", secret, "Builds it"), secret => Profile("npm run other", null, null))),
                Case("rule", "The rule itself: a relayed person, a held account, a granted profile and the approval of a proposal", RuleAsync)
            });
        }

        // A token is refused, a session is asked for the password, and the elevated session is let through. After that a token
        // still changes what does not move the secret, and may take the secret away.
        private static async Task WalkAsync(string path, string? envelope, Func<string, object> create, Func<string, object> move, Func<string, object> describe, Func<string, object> clear)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = new HttpClient { BaseAddress = new Uri(server.BaseUrl), Timeout = TimeSpan.FromSeconds(30) };
            HttpResponseMessage stored = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/secrets", new { Name = "outside-key", Kind = "Token", Value = "sent-somewhere-4711" }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, stored, "the secret");
            string secret = (await JsonHelper.DeserializeAsync<Secret>(stored).ConfigureAwait(false)).Id;
            // Nothing answers at 198.51.100.0/24, which is set aside for examples.
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Put, "/api/v1/outbound/allowed-networks", new { Networks = new[] { new { Network = "198.51.100.0/24", Reason = "examples" } } }, server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "the network");
            string session = (await CredentialApi.SignInAsync(client, TestAdmin.Password).ConfigureAwait(false)).Token!;

            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, path, create(secret), server.AdminToken).ConfigureAwait(false), "a token names a secret").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, path, create(secret), session).ConfigureAwait(false), "a session without an elevation").ConfigureAwait(false);
            HttpResponseMessage made = await CredentialApi.SendAsync(client, HttpMethod.Post, path, create(secret), server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, made, "an elevated session");
            string id = envelope == null ? (await JsonHelper.DeserializeAsync<ToolServer>(made).ConfigureAwait(false)).Id : (await JsonHelper.DeserializeAsync<NotificationEndpointWriteResult>(made).ConfigureAwait(false)).Endpoint.Id;

            string one = path + "/" + id;
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(client, HttpMethod.Put, one, move(secret), server.AdminToken).ConfigureAwait(false), "a token moves the secret").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await CredentialApi.SendAsync(client, HttpMethod.Put, one, move(secret), session).ConfigureAwait(false), "a session moves it").ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Put, one, describe(secret), server.AdminToken).ConfigureAwait(false), "a token changes the rest");
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Put, one, move(secret), server.Admin.Session, server.Admin.Elevation).ConfigureAwait(false), "an elevated session moves it");
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Put, one, clear(secret), server.AdminToken).ConfigureAwait(false), "a token takes the secret away");

            if (path != "/api/v1/tool-servers") return;
            using McpToolClient mcp = new McpToolClient("http://127.0.0.1:" + server.Settings.McpPort + "/mcp", null, new Dictionary<string, string> { ["Authorization"] = "Bearer " + server.AdminToken });
            await mcp.InitializeAsync(CancellationToken.None).ConfigureAwait(false);
            string answer = await TextOfAsync(() => mcp.CallToolAsync("register_tool_server", "{\"name\":\"second\",\"transport\":\"Stdio\",\"command\":\"x\",\"effectClass\":\"ReadOnly\",\"environment\":[{\"name\":\"KEY\",\"secret\":\"" + secret + "\"}]}", CancellationToken.None)).ConfigureAwait(false);
            AssertContains(ActRefusal.PersonOnly, answer, "the same rule over MCP");
        }

        private static async Task RuleAsync(CancellationToken ct)
        {
            using TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            SecretDestination keyed = SecretDestination.Of(new PackageRegistry { Url = "https://a.example", SecretId = "sec_a" });
            await SecretDestinationRule.RequireAsync(db.Driver, TestPeople.Elevated(), null, keyed, ct).ConfigureAwait(false);
            await SecretDestinationRule.RequireAsync(db.Driver, TestPeople.Token(), keyed, keyed, ct).ConfigureAwait(false);
            await SecretDestinationRule.RequireAsync(db.Driver, TestPeople.Token(), null, SecretDestination.Of(new PackageRegistry { Url = "https://a.example" }), ct).ConfigureAwait(false);
            AssertTrue(SecretDestinationRule.Applies(keyed, SecretDestination.Of(new PackageRegistry { Url = "https://a.example", SecretId = "sec_b" })), "another secret");
            AssertTrue(SecretDestinationRule.Applies(keyed, SecretDestination.Of(new PackageRegistry { Url = "https://a.example", PublishUrl = "https://b.example", SecretId = "sec_a" })), "another address to publish to");

            AuthContext relayed = TestPeople.Elevated();
            relayed.IsRelayed = true;
            AssertEqual(ActRefusal.PersonOnly, await CodeAsync(db, relayed, keyed).ConfigureAwait(false), "through the Proxy");
            await db.Driver.AccountNotices.CreateAsync(new AccountNotice { TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, Email = "a@b", HeldUntilUtc = DateTime.UtcNow.AddHours(3) }, ct).ConfigureAwait(false);
            AssertEqual(ActRefusal.AccountHeld, await CodeAsync(db, TestPeople.Elevated(), keyed).ConfigureAwait(false), "an account that somebody outside the tenant just changed");
            AuthContext other = TestPeople.Elevated("usr_other");

            // A profile that declares nothing and was granted a secret sends it to its commands too.
            WorkflowProfile profile = await db.Driver.WorkflowProfiles.CreateAsync(new WorkflowProfile { TenantId = Constants.DefaultTenantId, Name = "ci", BuildCommand = "make" }, ct).ConfigureAwait(false);
            AssertEqual(0, (await SecretDestinationRule.ReadAsync(db.Driver, profile, ct).ConfigureAwait(false)).Secrets.Count);
            Secret secret = await db.Driver.VaultSecrets.CreateAsync(new Secret { TenantId = Constants.DefaultTenantId, Name = "ci-key" }, null, ct).ConfigureAwait(false);
            await db.Driver.SecretGrants.CreateAsync(new SecretGrant { TenantId = Constants.DefaultTenantId, SecretId = secret.Id, GranteeKind = SecretGranteeKindEnum.WorkflowProfile, WorkflowProfileId = profile.Id, VariableName = "CI_KEY" }, ct).ConfigureAwait(false);
            SecretDestination before = await SecretDestinationRule.ReadAsync(db.Driver, profile, ct).ConfigureAwait(false);
            profile.BuildCommand = "make other";
            AssertTrue(SecretDestinationRule.Applies(before, await SecretDestinationRule.ReadAsync(db.Driver, profile, ct).ConfigureAwait(false)), "a command of a granted profile");

            // An approval asks before the proposal is used up, and only when a secret is involved.
            Proposal change = new Proposal { TenantId = Constants.DefaultTenantId, ToolName = "update_workflow_profile", ArgumentsText = "{\"id\":\"" + profile.Id + "\",\"buildCommand\":\"make x\"}" };
            AssertEqual(ActRefusal.ElevationRequired, (await SecretDestinationRule.CheckApprovalAsync(db.Driver, TestPeople.SignedIn("usr_other"), change, ct).ConfigureAwait(false))?.Code);
            AssertEqual(ActRefusal.PersonOnly, (await SecretDestinationRule.CheckApprovalAsync(db.Driver, TestPeople.Token(), change, ct).ConfigureAwait(false))?.Code);
            AssertNull(await SecretDestinationRule.CheckApprovalAsync(db.Driver, other, change, ct).ConfigureAwait(false));
            Proposal plain = new Proposal { TenantId = Constants.DefaultTenantId, ToolName = "create_workflow_profile", ArgumentsText = "{\"name\":\"x\",\"buildCommand\":\"make\",\"requiredInputs\":[{\"provider\":\"EnvironmentVariable\",\"key\":\"HOME\"}]}" };
            AssertNull(await SecretDestinationRule.CheckApprovalAsync(db.Driver, TestPeople.SignedIn("usr_other"), plain, ct).ConfigureAwait(false));
            plain.ArgumentsText = plain.ArgumentsText!.Replace("EnvironmentVariable", "VaultSecret", StringComparison.Ordinal);
            AssertNotNull(await SecretDestinationRule.CheckApprovalAsync(db.Driver, TestPeople.SignedIn("usr_other"), plain, ct).ConfigureAwait(false));
        }

        private static async Task<string?> CodeAsync(TestDatabase db, AuthContext caller, SecretDestination after)
        {
            try
            {
                await SecretDestinationRule.RequireAsync(db.Driver, caller, null, after).ConfigureAwait(false);
                return null;
            }
            catch (PersonOnlyException ex)
            {
                return ex.Code;
            }
        }

        private static async Task<string> TextOfAsync(Func<Task<string>> call)
        {
            try
            {
                return await call().ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                return ex.Message;
            }
        }

        private static object Registry(string url, string? secret, string? reach)
        {
            return new { Name = "feed", Kind = "Npm", Url = url, SecretId = secret, KeyReach = reach };
        }

        private static object Profile(string build, string? secret, string? description)
        {
            List<WorkflowInputReference> inputs = new List<WorkflowInputReference>();
            if (secret != null) inputs.Add(new WorkflowInputReference { Provider = WorkflowInputReferenceProviderEnum.VaultSecret, Key = "outside-key" });
            return new { Name = "ci", BuildCommand = build, Description = description, RequiredInputs = inputs };
        }

        private static async Task<InProcessArmadaServer> StartAsync()
        {
            string data = TestTemp.NewDirectory("destinations");
            DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(data, "armada.db") };
            TestDatabaseHelper.SeedDatabaseFile(database.Filename);
            return await InProcessArmadaServer.StartAsync(data, database).ConfigureAwait(false);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<CancellationToken, Task> body)
        {
            return new TestCaseDescriptor(SuiteId, caseId, displayName, body, tags: new List<string> { TestTags.Negative, TestTags.EndToEnd });
        }
    }
}
