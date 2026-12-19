namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Net.Http.Json;
    using System.Text;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm;
    using Armada.Helm.Commands;
    using Armada.Helm.Infrastructure;
    using Armada.Tui.Services;
    using Armada.Core.Security;
    using Armada.Tui.Services.Credentials;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The CLI's Admiral targeting: resolution order (--server/--profile, ARMADA_SERVER_URL, the active profile shared
    /// with the TUI, the local Admiral), the credential sent, refusal of local-only commands for a remote target, no
    /// embedded server for a remote target, clear 401 errors, and <c>armada mcp install</c> configs for a remote
    /// Admiral. The CLI used to always call http://127.0.0.1:admiralPort and silently ignore --server.
    /// </summary>
    public sealed class HelmRemoteTargetSuite : IArmadaTestSuite
    {

        /// <summary>Parses the real captain settings without executing an API call.</summary>
        public sealed class CaptureCaptainActiveCommand : AsyncCommand<CaptainAddSettings>
        {
            public static bool? Value { get; set; }
            public override Task<int> ExecuteAsync(CommandContext context, CaptainAddSettings settings, CancellationToken cancellationToken)
            {
                Value = settings.Active;
                return Task.FromResult(0);
            }
        }

        #region Private-Members

        private const string SuiteId = "Services.HelmRemoteTarget";
        private const int LocalPort = 23277;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();
            cases.Add(CaseAsync("captain_active_boolean_cli_values", "Captain CLI accepts explicit true and false and preserves omitted Active", TestTags.Positive, async () =>
            {
                foreach (string? value in new string?[] { null, "false", "true" })
                {
                    CaptureCaptainActiveCommand.Value = null;
                    CommandApp<CaptureCaptainActiveCommand> app = new CommandApp<CaptureCaptainActiveCommand>();
                    app.Configure(config => config.PropagateExceptions());
                    string[] args = value == null ? new[] { "captain-name" } : new[] { "captain-name", "--active=" + value };
                    AssertEqual(0, await app.RunAsync(args));
                    AssertEqual(value == null ? (bool?)null : Boolean.Parse(value), CaptureCaptainActiveCommand.Value);
                }
            }));


            cases.Add(CaseAsync("resolution_order_flag_env_profile_local", "Target resolution: flag, then ARMADA_SERVER_URL, then the active profile, then the local Admiral", TestTags.Positive, async () =>
            {
                Dictionary<string, string?> env = new Dictionary<string, string?>();
                ProfileFixture fx = await ProfileFixture.CreateAsync("prod", "https://prod.example.com", "stored-token", active: true).ConfigureAwait(false);
                AdmiralTargetResolver resolver = fx.Resolver(env);

                AdmiralTarget profile = await resolver.ResolveAsync(new AdmiralTargetRequest()).ConfigureAwait(false);
                AssertEqual(AdmiralTargetSourceEnum.Profile, profile.Source);
                AssertEqual("https://prod.example.com", profile.BaseUrl);
                AssertEqual("stored-token", profile.Token);
                AssertEqual(AdmiralCredentialSourceEnum.ProfileStore, profile.CredentialSource);
                AssertFalse(profile.IsLocal, "a remote profile is not local");

                env[AdmiralTargetResolver.ServerUrlEnvironmentVariable] = "https://env.example.com/";
                env[AdmiralTargetResolver.TokenEnvironmentVariable] = "env-token";
                AdmiralTarget fromEnv = await resolver.ResolveAsync(new AdmiralTargetRequest()).ConfigureAwait(false);
                AssertEqual(AdmiralTargetSourceEnum.Environment, fromEnv.Source);
                AssertEqual("https://env.example.com", fromEnv.BaseUrl, "trailing slash is trimmed");
                AssertEqual("env-token", fromEnv.Token);

                AdmiralTarget fromFlag = await resolver.ResolveAsync(new AdmiralTargetRequest { Server = "http://10.1.2.3:7890", Token = "flag-token" }).ConfigureAwait(false);
                AssertEqual(AdmiralTargetSourceEnum.Flag, fromFlag.Source);
                AssertEqual("http://10.1.2.3:7890", fromFlag.BaseUrl);
                AssertEqual("flag-token", fromFlag.Token);
                AssertEqual(AdmiralCredentialSourceEnum.Flag, fromFlag.CredentialSource);

                AdmiralTarget profileFlag = await resolver.ResolveAsync(new AdmiralTargetRequest { Profile = "PROD" }).ConfigureAwait(false);
                AssertEqual("https://prod.example.com", profileFlag.BaseUrl, "--profile beats ARMADA_SERVER_URL");
                AssertEqual("env-token", profileFlag.Token, "ARMADA_TOKEN beats the stored token");

                // The legacy TUI variable is honored when ARMADA_SERVER_URL is unset.
                env.Remove(AdmiralTargetResolver.ServerUrlEnvironmentVariable);
                env[AdmiralTargetResolver.LegacyServerUrlEnvironmentVariable] = "https://legacy.example.com";
                AdmiralTarget legacy = await resolver.ResolveAsync(new AdmiralTargetRequest()).ConfigureAwait(false);
                AssertEqual("https://legacy.example.com", legacy.BaseUrl);

                // No flag, no environment, no remote profile: the local Admiral.
                ProfileFixture empty = await ProfileFixture.CreateAsync(null, null, null, active: false).ConfigureAwait(false);
                Dictionary<string, string?> tokenOnly = new Dictionary<string, string?> { [AdmiralTargetResolver.TokenEnvironmentVariable] = "env-token" };
                AdmiralTarget local = await empty.Resolver(tokenOnly).ResolveAsync(new AdmiralTargetRequest()).ConfigureAwait(false);
                AssertEqual(AdmiralTargetSourceEnum.LocalDefault, local.Source);
                AssertEqual("http://127.0.0.1:" + LocalPort, local.BaseUrl);
                AssertTrue(local.IsLocal);
                AssertEqual("env-token", local.Token, "ARMADA_TOKEN signs in to the local Admiral");
                AdmiralTarget signedOut = await empty.Resolver(new Dictionary<string, string?>()).ResolveAsync(new AdmiralTargetRequest()).ConfigureAwait(false);
                AssertNull(signedOut.Token, "nothing is read from settings.json");
                AssertEqual(AdmiralCredentialSourceEnum.None, signedOut.CredentialSource);
            }));

            cases.Add(CaseAsync("local_profile_and_local_url_are_local", "'local', a profile following the local Admiral, and a loopback URL on admiralPort all target this machine", TestTags.Positive, async () =>
            {
                ProfileFixture fx = await ProfileFixture.CreateAsync("prod", "https://prod.example.com", "stored-token", active: true).ConfigureAwait(false);
                AdmiralTargetResolver resolver = fx.Resolver(new Dictionary<string, string?>());
                AdmiralTarget viaLocal = await resolver.ResolveAsync(new AdmiralTargetRequest { Profile = "local" }).ConfigureAwait(false);
                AssertTrue(viaLocal.IsLocal);
                AssertNull(viaLocal.Token, "a token of another server never goes to the local Admiral");

                AdmiralTarget loopback = await resolver.ResolveAsync(new AdmiralTargetRequest { Server = "http://localhost:" + LocalPort }).ConfigureAwait(false);
                AssertTrue(loopback.IsLocal, "loopback URL on the local port is the local Admiral");

                AdmiralTarget otherPort = await resolver.ResolveAsync(new AdmiralTargetRequest { Server = "http://127.0.0.1:" + (LocalPort + 1) }).ConfigureAwait(false);
                AssertFalse(otherPort.IsLocal, "another port is another Admiral");
                AssertNull(otherPort.CredentialKey, "and has no stored credential");

                ProfileFixture following = await ProfileFixture.CreateAsync("default", "http://127.0.0.1:7890", null, active: true).ConfigureAwait(false);
                AdmiralTarget follows = await following.Resolver(new Dictionary<string, string?>()).ResolveAsync(new AdmiralTargetRequest()).ConfigureAwait(false);
                AssertEqual(AdmiralTargetSourceEnum.LocalDefault, follows.Source, "the TUI's auto-created local profile means the local Admiral");
            }));

            cases.Add(CaseAsync("invalid_targets_are_typed_errors", "Bad URLs, unknown profiles, and --server with --profile are typed errors", TestTags.Negative, async () =>
            {
                ProfileFixture fx = await ProfileFixture.CreateAsync(null, null, null, active: false).ConfigureAwait(false);
                AdmiralTargetResolver resolver = fx.Resolver(new Dictionary<string, string?>());
                foreach (string bad in new[] { "ftp://x", "armada.example.com", "/relative", "http://host:7890/?q=1", "http://" })
                {
                    AdmiralTargetException ex = await ExpectTargetErrorAsync(() => resolver.ResolveAsync(new AdmiralTargetRequest { Server = bad })).ConfigureAwait(false);
                    AssertEqual(AdmiralTargetErrorEnum.InvalidServerUrl, ex.ErrorCode, bad);
                }

                AdmiralTargetException unknown = await ExpectTargetErrorAsync(() => resolver.ResolveAsync(new AdmiralTargetRequest { Profile = "nope" })).ConfigureAwait(false);
                AssertEqual(AdmiralTargetErrorEnum.UnknownProfile, unknown.ErrorCode);

                AdmiralTargetException both = await ExpectTargetErrorAsync(() => resolver.ResolveAsync(new AdmiralTargetRequest { Server = "https://a.example.com", Profile = "x" })).ConfigureAwait(false);
                AssertEqual(AdmiralTargetErrorEnum.ConflictingOptions, both.ErrorCode);

                AdmiralTargetResolver badEnv = fx.Resolver(new Dictionary<string, string?> { [AdmiralTargetResolver.ServerUrlEnvironmentVariable] = "not a url" });
                AdmiralTargetException envError = await ExpectTargetErrorAsync(() => badEnv.ResolveAsync(new AdmiralTargetRequest())).ConfigureAwait(false);
                AssertEqual(AdmiralTargetErrorEnum.InvalidServerUrl, envError.ErrorCode);
                AssertContains(AdmiralTargetResolver.ServerUrlEnvironmentVariable, envError.Message, "names the variable");
            }));

            cases.Add(Case("credential_headers_and_transport_warning", "A token goes as Bearer, a session as X-Token; plain HTTP to a non-loopback host is flagged", TestTags.Positive, () =>
            {
                AdmiralTarget remote = new AdmiralTarget("http://10.0.0.5:7890", AdmiralTargetSourceEnum.Flag, null, false, "tok", null, AdmiralCredentialSourceEnum.Flag);
                using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "http://x/"))
                {
                    remote.ApplyCredentials(request.Headers);
                    AssertEqual("Bearer tok", request.Headers.Authorization?.ToString());
                    AssertFalse(request.Headers.Contains("X-Token"), "one header, one credential");
                }

                AssertTrue(remote.SendsCredentialInsecurely, "http to 10.0.0.5 with a token");
                AssertFalse(new AdmiralTarget("https://a.example.com", AdmiralTargetSourceEnum.Flag, null, false, "tok", null, AdmiralCredentialSourceEnum.Flag).SendsCredentialInsecurely, "https is fine");
                AssertFalse(new AdmiralTarget("http://10.0.0.5:7890", AdmiralTargetSourceEnum.Flag, null, false, null, null, AdmiralCredentialSourceEnum.None).SendsCredentialInsecurely, "no credential, nothing to leak");

                string session = CredentialTokens.Create(CredentialKindEnum.Session);
                AdmiralTarget local = new AdmiralTarget("http://127.0.0.1:7890", AdmiralTargetSourceEnum.LocalDefault, null, true, session, "key", AdmiralCredentialSourceEnum.ProfileStore);
                using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, "http://x/"))
                {
                    local.ApplyCredentials(request.Headers);
                    AssertNull(request.Headers.Authorization);
                    AssertEqual(session, request.Headers.GetValues("X-Token").Single());
                }

                AssertFalse(local.SendsCredentialInsecurely, "loopback");
                AssertFalse(remote.Describe().Contains("tok"), "descriptions never contain the token");
            }));

            cases.Add(CaseAsync("remote_command_calls_server_with_bearer", "mission list --server --token sends its requests to that URL with the bearer token, not to the local Admiral", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    int exit = await RunCliAsync("mission", "list", "--server", stub.BaseUrl, "--token", "bearer-123").ConfigureAwait(false);
                    AssertEqual(0, exit);
                    List<RecordedAdmiralRequest> requests = stub.Requests();
                    AssertTrue(requests.Any(r => r.Path == "/api/v1/missions"), "mission list reached the --server URL");
                    foreach (RecordedAdmiralRequest r in requests.Where(r => r.Path != "/api/v1/status/health"))
                        AssertEqual("Bearer bearer-123", r.Authorization, r.Path);
                    AssertFalse(requests.Any(r => r.Path == "/api/v1/fleets" && r.Method == "POST"), "no default fleet is created on a remote Admiral");
                    AssertFalse(EmbeddedServer.IsRunning, "no embedded server");
                }
            }));

            cases.Add(CaseAsync("remote_401_and_403_are_clear_errors", "A throwaway Admiral: a bearer token works; no or a wrong token is a typed 401, a non-admin server stop a typed 403", TestTags.Negative, async () =>
            {
                SecurityTestServer server = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
                try
                {
                    await server.StartAsync().ConfigureAwait(false);
                    string bearer;
                    using (HttpClient admin = server.CreateRestClient(true))
                    {
                        HttpResponseMessage created = await admin.PostAsJsonAsync("/api/v1/credentials", new Credential("default", "default") { Name = "cli-test", Active = true }).ConfigureAwait(false);
                        AssertEqual(HttpStatusCode.Created, created.StatusCode);
                        Credential? credential = JsonSerializer.Deserialize<Credential>(await created.Content.ReadAsStringAsync().ConfigureAwait(false), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        bearer = credential?.BearerToken ?? "";
                        AssertFalse(String.IsNullOrEmpty(bearer), "bearer token");
                    }

                    AssertEqual(0, await RunCliAsync("fleet", "list", "--server", server.BaseUrl, "--token", bearer).ConfigureAwait(false));

                    AdmiralTargetException missing = await ExpectTargetErrorAsync(() => RunCliAsync("fleet", "list", "--server", server.BaseUrl)).ConfigureAwait(false);
                    AssertEqual(AdmiralTargetErrorEnum.Unauthorized, missing.ErrorCode);
                    AssertContains("none was sent", missing.Message);
                    AssertContains("--token", missing.Message);

                    AdmiralTargetException wrong = await ExpectTargetErrorAsync(() => RunCliAsync("fleet", "list", "--server", server.BaseUrl, "--token", "not-a-token")).ConfigureAwait(false);
                    AssertEqual(AdmiralTargetErrorEnum.Unauthorized, wrong.ErrorCode);
                    AssertContains("rejected the credential", wrong.Message);
                    AssertFalse(wrong.Message.Contains(bearer), "the message never contains a token");

                    // A valid credential of a user without the global admin role: server stop is a typed 403.
                    string userBearer;
                    using (HttpClient admin = server.CreateRestClient(true))
                    {
                        HttpResponseMessage userResponse = await admin.PostAsJsonAsync("/api/v1/users", new { TenantId = "default", Email = "cli-dev@example.com", Password = "Dev-User-Pass-2026", IsAdmin = false, IsTenantAdmin = false, Active = true }).ConfigureAwait(false);
                        UserMaster? user = JsonSerializer.Deserialize<UserMaster>(await userResponse.Content.ReadAsStringAsync().ConfigureAwait(false), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        AssertFalse(String.IsNullOrEmpty(user?.Id), "user created");
                        HttpResponseMessage created = await admin.PostAsJsonAsync("/api/v1/credentials", new Credential("default", user!.Id) { Name = "cli-dev", Active = true }).ConfigureAwait(false);
                        Credential? credential = JsonSerializer.Deserialize<Credential>(await created.Content.ReadAsStringAsync().ConfigureAwait(false), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        userBearer = credential?.BearerToken ?? "";
                    }

                    AdmiralTargetException forbidden = await ExpectTargetErrorAsync(() => RunCliAsync("server", "stop", "--yes", "--server", server.BaseUrl, "--token", userBearer)).ConfigureAwait(false);
                    AssertEqual(AdmiralTargetErrorEnum.Forbidden, forbidden.ErrorCode);
                    AssertContains("HTTP 403", forbidden.Message);
                    AssertTrue(server.Server != null, "the Admiral is still running");

                    StringWriter error = new StringWriter();
                    AssertEqual(HelmErrorHandler.TargetErrorExitCode, HelmErrorHandler.Handle(wrong, error));
                    AssertContains("Error: HTTP 401", error.ToString());
                }
                finally
                {
                    server.Dispose();
                }
            }));

            cases.Add(CaseAsync("mission_create_prints_server_mission", "mission create prints the server's created mission for both reply shapes (it used to print a default 'New Mission' with a random id for the wrapped Pending reply)", TestTags.Negative, async () =>
            {
                string wrapped = "{\"Mission\":{\"Id\":\"msn_server_wrapped\",\"Title\":\"Fix the login bug\",\"Status\":\"Pending\"},\"Warning\":\"Mission created but could not be assigned to any captain.\"}";
                string bare = "{\"Id\":\"msn_server_bare\",\"Title\":\"Fix the login bug\",\"Status\":\"Assigned\",\"CaptainId\":\"cpt_server_1\"}";
                Dictionary<string, string> replies = new Dictionary<string, string> { ["msn_server_wrapped"] = wrapped, ["msn_server_bare"] = bare };
                foreach (KeyValuePair<string, string> reply in replies)
                {
                    using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                    {
                        stub.MissionCreateReply = reply.Value;
                        CliRun run = await RunCliCapturedAsync("mission", "create", "Fix the login bug", "--server", stub.BaseUrl, "--token", "tok").ConfigureAwait(false);
                        AssertEqual(0, run.ExitCode, reply.Key);
                        AssertTrue(stub.Requests().Any(r => r.Method == "POST" && r.Path == "/api/v1/missions"), "the mission was posted to the --server URL");
                        AssertContains(reply.Key, run.Output, "prints the server's mission id");
                        AssertContains("Fix the login bug", run.Output, "prints the server's title");
                        AssertFalse(run.Output.Contains("New Mission"), "never prints a default-constructed mission: " + run.Output);
                        if (reply.Key == "msn_server_wrapped")
                        {
                            AssertContains("Status: Pending", run.Output);
                            AssertContains("could not be assigned", run.Output, "the warning is shown");
                        }
                        else
                        {
                            AssertContains("Status: Assigned", run.Output);
                            AssertContains("cpt_server_1", run.Output);
                        }
                    }
                }
            }));

            cases.Add(CaseAsync("mission_create_against_admiral_prints_created_id", "mission create against a throwaway Admiral prints the id of the mission the Admiral stored", TestTags.Negative, async () =>
            {
                SecurityTestServer server = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
                try
                {
                    await server.StartAsync().ConfigureAwait(false);
                    string bearer;
                    using (HttpClient admin = server.CreateRestClient(true))
                    {
                        HttpResponseMessage created = await admin.PostAsJsonAsync("/api/v1/credentials", new Credential("default", "default") { Name = "cli-mission", Active = true }).ConfigureAwait(false);
                        Credential? credential = JsonSerializer.Deserialize<Credential>(await created.Content.ReadAsStringAsync().ConfigureAwait(false), new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                        bearer = credential?.BearerToken ?? "";
                        AssertFalse(String.IsNullOrEmpty(bearer), "bearer token");
                    }

                    CliRun run = await RunCliCapturedAsync("mission", "create", "Cli created mission", "--server", server.BaseUrl, "--token", bearer).ConfigureAwait(false);
                    AssertEqual(0, run.ExitCode);
                    AssertFalse(run.Output.Contains("New Mission"), run.Output);

                    using (HttpClient admin = server.CreateRestClient(true))
                    {
                        string listJson = await admin.GetStringAsync("/api/v1/missions").ConfigureAwait(false);
                        EnumerationResult<Mission>? list = JsonSerializer.Deserialize<EnumerationResult<Mission>>(listJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true, Converters = { new JsonStringEnumConverter() } });
                        Mission? stored = list?.Objects?.FirstOrDefault(m => m.Title == "Cli created mission");
                        AssertNotNull(stored, "the Admiral stored the mission");
                        AssertContains(stored!.Id, run.Output, "the printed id is the stored mission's id");
                        AssertContains("Status: " + stored.Status, run.Output, "the printed status is the stored status");
                    }
                }
                finally
                {
                    server.Dispose();
                }
            }));

            cases.Add(CaseAsync("local_only_commands_refuse_remote_target", "server start, reset, config set, and config init refuse a remote target with a typed error", TestTags.Negative, async () =>
            {
                string remote = "http://192.0.2.10:7890";
                Dictionary<string, string[]> commands = new Dictionary<string, string[]>
                {
                    ["server start"] = new[] { "server", "start", "--server", remote },
                    ["reset"] = new[] { "reset", "--force", "--server", remote },
                    ["config set"] = new[] { "config", "set", "admiralPort", "1", "--server", remote },
                    ["config init"] = new[] { "config", "init", "--server", remote },
                };

                foreach (KeyValuePair<string, string[]> pair in commands)
                {
                    AdmiralTargetException ex = await ExpectTargetErrorAsync(() => RunCliAsync(pair.Value)).ConfigureAwait(false);
                    AssertEqual(AdmiralTargetErrorEnum.LocalOnlyCommand, ex.ErrorCode, pair.Key);
                    AssertEqual(pair.Key, ex.CommandName, pair.Key);
                    AssertContains("armada " + pair.Key, ex.Message, pair.Key);
                    AssertContains(remote, ex.Message, pair.Key);
                }

                AssertFalse(EmbeddedServer.IsRunning, "nothing started");
            }));

            cases.Add(CaseAsync("unreachable_remote_never_starts_embedded_server", "An unreachable remote target is a typed error and never starts the embedded local server", TestTags.Negative, async () =>
            {
                int port = TestPorts.Reserve(1)[0];
                AdmiralTargetException ex = await ExpectTargetErrorAsync(() => RunCliAsync("mission", "list", "--server", "http://127.0.0.1:" + port, "--token", "x")).ConfigureAwait(false);
                AssertEqual(AdmiralTargetErrorEnum.Unreachable, ex.ErrorCode);
                AssertContains("never starts a local server", ex.Message);
                AssertFalse(EmbeddedServer.IsRunning, "EnsureServerAsync must not start the embedded server for a remote target");
            }));

            cases.Add(CaseAsync("named_local_address_never_starts_embedded_server", "A server named by a profile, the environment or --server is never replaced by an Admiral of the CLI's own, also at the local Admiral's address", TestTags.Negative, async () =>
            {
                int port = TestPorts.Reserve(1)[0];
                string url = AdmiralTargetResolver.LocalBaseUrl(port);
                PreferencesService prefs = new PreferencesService();
                prefs.UpsertProfile("mine", url).FollowsLocalAdmiral = false;
                prefs.Current.ActiveProfile = null;
                Func<string, string?> none = _ => null;
                Func<string, string?> named = name => name == AdmiralTargetResolver.ServerUrlEnvironmentVariable ? url : null;
                AdmiralTarget fallback = await new AdmiralTargetResolver(none, prefs, CredentialStoreFactory.Create(), port).ResolveAsync(new AdmiralTargetRequest());
                AssertTrue(fallback.MayStartServer, "nobody named a server");
                List<AdmiralTarget> targets = new List<AdmiralTarget>
                {
                    await new AdmiralTargetResolver(named, prefs, CredentialStoreFactory.Create(), port).ResolveAsync(new AdmiralTargetRequest()),
                    await new AdmiralTargetResolver(none, prefs, CredentialStoreFactory.Create(), port).ResolveAsync(new AdmiralTargetRequest { Server = url }),
                    await new AdmiralTargetResolver(none, prefs, CredentialStoreFactory.Create(), port).ResolveAsync(new AdmiralTargetRequest { Profile = "mine" })
                };
                prefs.Current.ActiveProfile = "mine";
                targets.Add(await new AdmiralTargetResolver(none, prefs, CredentialStoreFactory.Create(), port).ResolveAsync(new AdmiralTargetRequest()));
                foreach (AdmiralTarget target in targets)
                {
                    AssertTrue(target.IsLocal, target.Describe() + " is this machine's address");
                    AssertFalse(target.MayStartServer, target.Describe() + " was named");
                }
            }));

            cases.Add(CaseAsync("profile_commands_share_tui_store", "profile add/use/remove write the TUI's profile store and token store; the CLI then follows the active profile", TestTags.Positive, async () =>
            {
                using (RecordingAdmiralStub stub = new RecordingAdmiralStub())
                {
                    try
                    {
                        AssertEqual(0, await RunCliAsync("profile", "add", "stub-remote", "--server", stub.BaseUrl, "--token", "profile-token").ConfigureAwait(false));
                        PreferencesService prefs = new PreferencesService();
                        prefs.Load();
                        ServerProfile? saved = prefs.FindProfile("stub-remote");
                        AssertNotNull(saved, "profile saved in tui.json");
                        AssertEqual(false, saved!.FollowsLocalAdmiral);
                        AssertEqual("profile-token", await CredentialStoreFactory.Create().GetAsync(SessionService.CredentialKey(saved)).ConfigureAwait(false));
                        AssertFalse(File.ReadAllText(TuiPaths.PreferencesFile()).Contains("profile-token"), "tui.json never holds the token");

                        AssertEqual(0, await RunCliAsync("profile", "use", "stub-remote").ConfigureAwait(false));
                        AssertEqual(0, await RunCliAsync("mission", "list").ConfigureAwait(false));
                        AssertTrue(stub.Requests().Any(r => r.Path == "/api/v1/missions" && r.Authorization == "Bearer profile-token"), "the active profile and its stored token were used");

                        AssertEqual("apikey", saved.AuthMethod, "a token is a token");
                        AssertEqual(0, await RunCliAsync("profile", "add", "stub-remote", "--server", stub.BaseUrl, "--token", "armada_session_abc").ConfigureAwait(false));
                        prefs.Load();
                        AssertEqual("password", prefs.FindProfile("stub-remote")!.AuthMethod, "a session came from a password, so the terminal UI asks for one when it ends");

                        AdmiralTargetException reserved = await ExpectTargetErrorAsync(() => RunCliAsync("profile", "add", "local", "--server", stub.BaseUrl, "--no-token")).ConfigureAwait(false);
                        AssertEqual(AdmiralTargetErrorEnum.ReservedProfileName, reserved.ErrorCode);
                    }
                    finally
                    {
                        await RunCliAsync("profile", "remove", "stub-remote", "--yes").ConfigureAwait(false);
                    }

                    PreferencesService after = new PreferencesService();
                    after.Load();
                    AssertNull(after.FindProfile("stub-remote"), "removed");
                    AssertNull(after.Current.ActiveProfile, "removing the active profile returns to the local Admiral");
                }
            }));

            cases.Add(CaseAsync("mcp_install_configs_per_client", "mcp install writes the URL and an Authorization header for clients with a file of their own, the stdio bridge without a token for the others, and redacts its snippets", TestTags.Positive, async () =>
            {
                string root = TestTemp.NewDirectory("mcp-remote");
                McpConfigHelper.McpInstallPaths paths = new McpConfigHelper.McpInstallPaths(Path.Combine(root, "home"), Path.Combine(root, "project"), Path.Combine(root, "home", ".mux"));
                string url = "https://armada.example.com:7891/mcp";
                string token = "secret-bearer-xyz";
                List<McpConfigHelper.ConfigTarget> targets = McpConfigHelper.BuildTargets(url, "https://armada.example.com", token, paths, true, true, true, true);
                AssertEqual(8, targets.Count, "Claude Code, Codex, Gemini, Cursor, Mux, OpenCode, pi, Antigravity");
                string bridge = "mcp stdio --server https://armada.example.com --mcp-url " + url;

                foreach (McpConfigHelper.ConfigTarget target in targets)
                {
                    AssertFalse(McpConfigHelper.BuildManualSnippet(target).Contains(token), target.ClientName + " snippet hides the token");
                    if (target.Kind == McpClientKindEnum.Codex)
                    {
                        string args = String.Join(" ", target.InstallArgs ?? Array.Empty<string>());
                        AssertTrue(args.StartsWith("mcp add armada -- ", StringComparison.Ordinal) && args.EndsWith(bridge, StringComparison.Ordinal), args);
                        AssertFalse(args.Contains(token, StringComparison.Ordinal), "no token on the command line");
                        continue;
                    }

                    await McpConfigHelper.InstallTargetAsync(target).ConfigureAwait(false);
                    AssertTrue(target.FilePath.StartsWith(root, StringComparison.Ordinal), target.ClientName + " writes under the temp root");
                    AssertEqual(target.HoldsToken, File.ReadAllText(target.FilePath).Contains(token, StringComparison.Ordinal), target.ClientName + " says whether it holds the token");
                    if (target.HoldsToken && !OperatingSystem.IsWindows())
                        AssertEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(target.FilePath), target.ClientName + " is readable by its owner alone");
                }

                JsonSerializerOptions options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                KeyedMcpServersDocument? claude = JsonSerializer.Deserialize<KeyedMcpServersDocument>(File.ReadAllText(Path.Combine(paths.HomeDirectory, ".claude.json")), options);
                KeyedMcpServerEntry claudeEntry = claude!.McpServers!["armada"];
                AssertEqual("http", claudeEntry.Type);
                AssertEqual(url, claudeEntry.Url);
                AssertEqual("Bearer " + token, claudeEntry.Headers!["Authorization"]);

                KeyedMcpServersDocument? gemini = JsonSerializer.Deserialize<KeyedMcpServersDocument>(File.ReadAllText(Path.Combine(paths.HomeDirectory, ".gemini", "settings.json")), options);
                AssertEqual(url, gemini!.McpServers!["armada"].HttpUrl);
                AssertEqual("Bearer " + token, gemini.McpServers["armada"].Headers!["Authorization"]);

                KeyedMcpServersDocument? cursor = JsonSerializer.Deserialize<KeyedMcpServersDocument>(File.ReadAllText(Path.Combine(paths.ProjectDirectory, ".cursor", "mcp.json")), options);
                AssertNull(cursor!.McpServers!["armada"].Url, "a project file holds no token");
                AssertTrue(String.Join(" ", cursor.McpServers["armada"].Args!).EndsWith(bridge, StringComparison.Ordinal), "Cursor starts the bridge");
                KeyedMcpServersDocument? antigravity = JsonSerializer.Deserialize<KeyedMcpServersDocument>(File.ReadAllText(Path.Combine(paths.HomeDirectory, ".gemini", "config", "mcp_config.json")), options);
                AssertTrue(String.Join(" ", antigravity!.McpServers!["armada"].Args!).EndsWith(bridge, StringComparison.Ordinal), "Antigravity starts the bridge");

                OpenCodeConfigFile? openCode = JsonSerializer.Deserialize<OpenCodeConfigFile>(File.ReadAllText(Path.Combine(paths.HomeDirectory, ".config", "opencode", "opencode.json")), options);
                AssertEqual("remote", openCode!.Mcp!["armada"].Type);
                AssertEqual("Bearer " + token, openCode.Mcp["armada"].Headers!["Authorization"]);

                MuxServersFile? mux = JsonSerializer.Deserialize<MuxServersFile>(File.ReadAllText(Path.Combine(paths.MuxConfigDirectory, "mcp-servers.json")), options);
                MuxServerEntry muxEntry = mux!.Servers!.Single(s => s.Name == "armada");
                AssertEqual("https://armada.example.com:7891", muxEntry.Url);
                AssertEqual("/mcp", muxEntry.McpPath);
                AssertEqual("Authorization", muxEntry.Auth!.ApiKeyHeader);
                AssertEqual("Bearer " + token, muxEntry.Auth.ApiKeyValue);
            }));

            cases.Add(Case("mcp_install_takes_only_a_harness_token", "mcp install writes a harness token and refuses every other kind", TestTags.Negative, () =>
            {
                foreach (CredentialKindEnum kind in Enum.GetValues<CredentialKindEnum>().Where(k => k != CredentialKindEnum.Harness))
                    AssertThrows<AdmiralTargetException>(() => McpInstallCommand.RequireHarnessToken(CredentialTokens.Create(kind)), kind.ToString());
                AssertThrows<AdmiralTargetException>(() => McpInstallCommand.RequireHarnessToken("a-token-of-1.8.0"), "a token of an older release");
                string harness = CredentialTokens.Create(CredentialKindEnum.Harness);
                AssertEqual(harness, McpInstallCommand.RequireHarnessToken(harness));
            }));

            cases.Add(Case("mcp_bridge_credential_order", "armada mcp stdio uses the run token and nothing else when the variable is set, then a given token, then the stored one", TestTags.Negative, () =>
            {
                McpBridgeCredential run = McpBridgeCredential.Select("run-token", "given", "stored", "http://x");
                AssertEqual("X-Token=run-token", run.HeaderName + "=" + run.HeaderValue);
                AssertTrue(run.IsRunToken);
                AssertThrows<AdmiralTargetException>(() => McpBridgeCredential.Select("", "given", "stored", "http://x"), "a run without a token never falls back to the person's");
                AssertEqual("Bearer given", McpBridgeCredential.Select(null, "given", "stored", "http://x").HeaderValue);
                AssertEqual("Bearer stored", McpBridgeCredential.Select(null, null, "stored", "http://x").HeaderValue);
                AssertThrows<AdmiralTargetException>(() => McpBridgeCredential.Select(null, CredentialTokens.Create(CredentialKindEnum.Session), "stored", "http://x"), "a session");
                AssertThrows<AdmiralTargetException>(() => McpBridgeCredential.Select(null, null, null, "http://x"), "nothing to use");
            }));

            cases.Add(Case("mcp_url_derivation", "The MCP URL comes from --mcp-url, this machine's settings, or the target and its advertised port", TestTags.Positive, () =>
            {
                Armada.Core.Settings.ArmadaSettings local = new Armada.Core.Settings.ArmadaSettings { McpPort = 23299 };
                local.Rest.Hostname = "127.0.0.1";
                AdmiralTarget remote = new AdmiralTarget("https://armada.example.com", AdmiralTargetSourceEnum.Flag, null, false, "t", null, AdmiralCredentialSourceEnum.Flag);
                AdmiralTarget own = new AdmiralTarget("http://127.0.0.1:7890", AdmiralTargetSourceEnum.LocalDefault, null, true, "t", null, AdmiralCredentialSourceEnum.Flag);
                AssertEqual("http://127.0.0.1:23299/mcp", McpEndpoints.Resolve(own, null, local));
                AssertEqual("https://armada.example.com:7891/mcp", McpEndpoints.Resolve(remote, null, local));
                AssertEqual("https://armada.example.com:23211/mcp", McpEndpoints.Resolve(remote, null, local, 23211));
                AssertEqual("https://mcp.example.com/mcp", McpEndpoints.Resolve(remote, "https://mcp.example.com", local));
                AssertEqual("https://mcp.example.com/armada/mcp", McpEndpoints.Resolve(remote, "https://mcp.example.com/armada/mcp", local));
                AssertTrue(McpEndpoints.IsUnprotected("http://10.0.0.5:7891/mcp"));
                AssertFalse(McpEndpoints.IsUnprotected("http://localhost:7891/mcp"));
            }));

            cases.Add(CaseAsync("embedded_server_reads_camelcase_settings", "The embedded server honors camelCase settings.json keys (it used to bind the default ports and overwrite them)", TestTags.Negative, async () =>
            {
                string dir = TestTemp.NewDirectory("embedded-settings");
                string path = Path.Combine(dir, "settings.json");
                File.WriteAllText(path, "{\n  \"admiralPort\": 23290,\n  \"mcpPort\": 23291,\n  \"rest\": { \"hostname\": \"127.0.0.1\" }\n}\n");
                Armada.Core.Settings.ArmadaSettings loaded = await EmbeddedServer.LoadSettingsAsync(path).ConfigureAwait(false);
                AssertEqual(23290, loaded.AdmiralPort, "admiralPort");
                AssertEqual(23291, loaded.McpPort, "mcpPort");
                AssertEqual("127.0.0.1", loaded.Rest.Hostname, "rest.hostname");
            }));

            cases.Add(CaseAsync("restart_wait_survives_wall_clock_jump", "server restart against a remote Admiral waits on the monotonic clock: a wall-clock jump (sleep/wake) does not end the wait early", TestTags.Reliability, async () =>
            {
                // The wait used a DateTime.UtcNow deadline, so a wall-clock jump ended it after one probe and reported
                // that the Admiral did not come back. Every wall-clock reading here is 10 minutes after the last.
                int probes = 0;
                RestartWaitResultEnum result = await ServerRestartCommand.WaitForRestartAsync(
                    token => Task.FromResult(Interlocked.Increment(ref probes) >= 4),
                    TimeSpan.FromSeconds(60),
                    TimeSpan.FromMilliseconds(1),
                    new JumpingTimeProvider()).ConfigureAwait(false);

                AssertEqual(RestartWaitResultEnum.BackUp, result);
                AssertEqual(4, probes, "down three times, then back up");
            }));

            cases.Add(CaseAsync("restart_wait_times_out_on_monotonic_clock", "server restart reports a remote Admiral that went down and never returned, or never went down, once the monotonic timeout elapses", TestTags.Negative, async () =>
            {
                JumpingTimeProvider time = new JumpingTimeProvider();
                int downProbes = 0;
                RestartWaitResultEnum down = await ServerRestartCommand.WaitForRestartAsync(
                    token =>
                    {
                        Interlocked.Increment(ref downProbes);
                        time.Advance(TimeSpan.FromSeconds(1));
                        return Task.FromResult(false);
                    },
                    TimeSpan.FromSeconds(5),
                    TimeSpan.FromMilliseconds(1),
                    time).ConfigureAwait(false);
                AssertEqual(RestartWaitResultEnum.DidNotReturn, down);
                AssertEqual(5, downProbes);

                JumpingTimeProvider time2 = new JumpingTimeProvider();
                RestartWaitResultEnum neverDown = await ServerRestartCommand.WaitForRestartAsync(
                    token =>
                    {
                        time2.Advance(TimeSpan.FromSeconds(1));
                        return Task.FromResult(true);
                    },
                    TimeSpan.FromSeconds(5),
                    TimeSpan.FromMilliseconds(1),
                    time2).ConfigureAwait(false);
                AssertEqual(RestartWaitResultEnum.NeverWentDown, neverDown);
            }));

            cases.Add(CaseAsync("reset_keeps_data_when_health_http_error_still_responds", "reset keeps local data when the health endpoint still returns an HTTP error after stop", TestTags.Negative, async () =>
            {
                string dataDirectory = TestTemp.NewDirectory("reset-http-error-data");
                string settingsPath = Armada.Core.Settings.ArmadaSettings.DefaultSettingsPath;
                bool hadSettings = File.Exists(settingsPath);
                byte[]? previousSettings = hadSettings ? await File.ReadAllBytesAsync(settingsPath).ConfigureAwait(false) : null;
                ShutdownProbeServer server = new ShutdownProbeServer(HttpStatusCode.ServiceUnavailable, remainAvailableAfterStop: true);
                try
                {
                    Armada.Core.Settings.ArmadaSettings settings = new Armada.Core.Settings.ArmadaSettings
                    {
                        DataDirectory = dataDirectory,
                        AdmiralPort = server.Port
                    };
                    await settings.SaveAsync(settingsPath).ConfigureAwait(false);
                    settings.InitializeDirectories();
                    File.WriteAllText(settings.DatabasePath, "database marker");

                    int exitCode = await RunCliAsync("reset", "--force").ConfigureAwait(false);

                    AssertEqual(1, exitCode, "reset refuses to delete data while the local server still answers");
                    AssertTrue(File.Exists(settings.DatabasePath), "database remains available");
                    AssertTrue(server.StopRequested, "reset sent the existing stop request");
                }
                finally
                {
                    server.Dispose();
                    if (hadSettings) await File.WriteAllBytesAsync(settingsPath, previousSettings!).ConfigureAwait(false);
                    else if (File.Exists(settingsPath)) File.Delete(settingsPath);
                }
            }));

            cases.Add(CaseAsync("reset_deletes_data_after_health_endpoint_refuses_connection", "reset deletes local data after the health endpoint refuses connections", TestTags.Positive, async () =>
            {
                string dataDirectory = TestTemp.NewDirectory("reset-stopped-data");
                string settingsPath = Armada.Core.Settings.ArmadaSettings.DefaultSettingsPath;
                bool hadSettings = File.Exists(settingsPath);
                byte[]? previousSettings = hadSettings ? await File.ReadAllBytesAsync(settingsPath).ConfigureAwait(false) : null;
                ShutdownProbeServer server = new ShutdownProbeServer(HttpStatusCode.OK, remainAvailableAfterStop: false);
                try
                {
                    Armada.Core.Settings.ArmadaSettings settings = new Armada.Core.Settings.ArmadaSettings
                    {
                        DataDirectory = dataDirectory,
                        AdmiralPort = server.Port
                    };
                    await settings.SaveAsync(settingsPath).ConfigureAwait(false);
                    settings.InitializeDirectories();
                    File.WriteAllText(settings.DatabasePath, "database marker");

                    int exitCode = await RunCliAsync("reset", "--force").ConfigureAwait(false);

                    AssertEqual(0, exitCode, "reset completes after the local endpoint stops answering");
                    AssertFalse(File.Exists(settings.DatabasePath), "database is removed after shutdown is proved");
                    AssertTrue(server.StopRequested, "reset sent the existing stop request");
                }
                finally
                {
                    server.Dispose();
                    if (hadSettings) await File.WriteAllBytesAsync(settingsPath, previousSettings!).ConfigureAwait(false);
                    else if (File.Exists(settingsPath)) File.Delete(settingsPath);
                }
            }));

            cases.Add(CaseAsync("reset_keeps_data_when_stop_request_fails", "reset keeps data when the stop request fails and health still responds", TestTags.Negative, async () =>
            {
                string dataDirectory = TestTemp.NewDirectory("reset-stop-failure-data");
                string settingsPath = Armada.Core.Settings.ArmadaSettings.DefaultSettingsPath;
                bool hadSettings = File.Exists(settingsPath);
                byte[]? previousSettings = hadSettings ? await File.ReadAllBytesAsync(settingsPath).ConfigureAwait(false) : null;
                ShutdownProbeServer server = new ShutdownProbeServer(HttpStatusCode.OK, remainAvailableAfterStop: true, stopStatus: HttpStatusCode.InternalServerError);
                try
                {
                    Armada.Core.Settings.ArmadaSettings settings = new Armada.Core.Settings.ArmadaSettings { DataDirectory = dataDirectory, AdmiralPort = server.Port };
                    await settings.SaveAsync(settingsPath).ConfigureAwait(false);
                    settings.InitializeDirectories();
                    File.WriteAllText(settings.DatabasePath, "database marker");

                    int exitCode = await RunCliAsync("reset", "--force").ConfigureAwait(false);

                    AssertEqual(1, exitCode, "reset fails when the authenticated stop request fails");
                    AssertTrue(File.Exists(settings.DatabasePath), "database remains after stop failure");
                    AssertTrue(server.StopRequested, "reset sent the existing stop request");
                }
                finally
                {
                    server.Dispose();
                    if (hadSettings) await File.WriteAllBytesAsync(settingsPath, previousSettings!).ConfigureAwait(false);
                    else if (File.Exists(settingsPath)) File.Delete(settingsPath);
                }
            }));

            cases.Add(CaseAsync("reset_waits_for_slow_shutdown_before_deleting_data", "reset retains data until a delayed shutdown completes", TestTags.Positive, async () =>
            {
                string dataDirectory = TestTemp.NewDirectory("reset-slow-shutdown-data");
                string settingsPath = Armada.Core.Settings.ArmadaSettings.DefaultSettingsPath;
                bool hadSettings = File.Exists(settingsPath);
                byte[]? previousSettings = hadSettings ? await File.ReadAllBytesAsync(settingsPath).ConfigureAwait(false) : null;
                ShutdownProbeServer server = new ShutdownProbeServer(HttpStatusCode.OK, remainAvailableAfterStop: false, stopDelay: TimeSpan.FromSeconds(1));
                try
                {
                    Armada.Core.Settings.ArmadaSettings settings = new Armada.Core.Settings.ArmadaSettings { DataDirectory = dataDirectory, AdmiralPort = server.Port };
                    await settings.SaveAsync(settingsPath).ConfigureAwait(false);
                    settings.InitializeDirectories();
                    File.WriteAllText(settings.DatabasePath, "database marker");

                    int exitCode = await RunCliAsync("reset", "--force").ConfigureAwait(false);

                    AssertEqual(0, exitCode, "reset succeeds after delayed shutdown");
                    AssertFalse(File.Exists(settings.DatabasePath), "database is removed after shutdown is proved");
                    AssertTrue(server.DataExistedDuringHealth, "database remained while health still responded");
                }
                finally
                {
                    server.Dispose();
                    if (hadSettings) await File.WriteAllBytesAsync(settingsPath, previousSettings!).ConfigureAwait(false);
                    else if (File.Exists(settingsPath)) File.Delete(settingsPath);
                }
            }));

            cases.Add(CaseAsync("api_captain_endpoint_binding", "CLI creates API captains and preserves endpoint binding on update", TestTags.Positive, async () =>
            {
                using SecurityTestServer server = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
                await server.StartAsync().ConfigureAwait(false);
                using HttpClient admin = server.CreateRestClient(true);
                JsonSerializerOptions json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                json.Converters.Add(new JsonStringEnumConverter());
                HttpResponseMessage credentialReply = await admin.PostAsJsonAsync("/api/v1/credentials", new Credential("default", "default") { Name = "api-cli", Active = true }).ConfigureAwait(false);
                Credential credential = JsonSerializer.Deserialize<Credential>(await credentialReply.Content.ReadAsStringAsync().ConfigureAwait(false), json)!;
                foreach (string provider in new[] { "OllamaCloud", "XAI" })
                {
                    HttpResponseMessage endpointReply = await admin.PostAsJsonAsync("/api/v1/model-endpoints", new { Name = provider, Kind = "Inference", Provider = provider, Model = "test-model", ApiKey = "test-token" }).ConfigureAwait(false);
                    AssertEqual(HttpStatusCode.Created, endpointReply.StatusCode);
                    ModelEndpoint endpoint = JsonSerializer.Deserialize<ModelEndpoint>(await endpointReply.Content.ReadAsStringAsync().ConfigureAwait(false), json)!;
                    AssertEqual(0, await RunCliAsync("captain", "add", "cli-" + provider, "--runtime", "api", "--model-endpoint", endpoint.Id, "--server", server.BaseUrl, "--token", credential.BearerToken!).ConfigureAwait(false));
                    string list = await admin.GetStringAsync("/api/v1/captains").ConfigureAwait(false);
                    Captain captain = JsonSerializer.Deserialize<EnumerationResult<Captain>>(list, json)!.Objects!.First(c => c.Name == "cli-" + provider);
                    AssertEqual(endpoint.Id, captain.ModelEndpointId);
                    AssertEqual(0, await RunCliAsync("captain", "update", captain.Id, "--model", "override-model", "--server", server.BaseUrl, "--token", credential.BearerToken!).ConfigureAwait(false));
                    Captain updated = JsonSerializer.Deserialize<Captain>(await admin.GetStringAsync("/api/v1/captains/" + captain.Id).ConfigureAwait(false), json)!;
                    AssertEqual(endpoint.Id, updated.ModelEndpointId);
                    AssertEqual("override-model", updated.Model);
                }
            }));

            return new TestSuiteDescriptor(
                suiteId: SuiteId,
                displayName: "Helm Remote Target",
                cases: cases);
        }

        #endregion

        #region Private-Methods

        private static async Task<int> RunCliAsync(params string[] args)
        {
            // Host independence: a developer's exported ARMADA_SERVER_URL, ARMADA_URL, or ARMADA_TOKEN must not change
            // what these runs target. The runner executes cases one at a time, so the process environment is safe to
            // clear for the duration of the call.
            string[] names = new[] { AdmiralTargetResolver.ServerUrlEnvironmentVariable, AdmiralTargetResolver.LegacyServerUrlEnvironmentVariable, AdmiralTargetResolver.TokenEnvironmentVariable };
            Dictionary<string, string?> saved = new Dictionary<string, string?>();
            foreach (string name in names)
            {
                saved[name] = Environment.GetEnvironmentVariable(name);
                Environment.SetEnvironmentVariable(name, null);
            }

            try
            {
                CommandApp app = new CommandApp(new TypeRegistrar());
                app.Configure(config =>
                {
                    Program.ConfigureCommands(config);
                    config.PropagateExceptions();
                });
                return await app.RunAsync(args).ConfigureAwait(false);
            }
            finally
            {
                foreach (KeyValuePair<string, string?> pair in saved) Environment.SetEnvironmentVariable(pair.Key, pair.Value);
            }
        }

        private static async Task<CliRun> RunCliCapturedAsync(params string[] args)
        {
            // The runner executes cases one at a time, so swapping the global console for the call is safe.
            IAnsiConsole previous = AnsiConsole.Console;
            StringWriter writer = new StringWriter();
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings
            {
                Ansi = AnsiSupport.No,
                ColorSystem = ColorSystemSupport.NoColors,
                Interactive = InteractionSupport.No,
                // The default enrichers turn ANSI back on under CI (GITHUB_ACTIONS), whatever Ansi says.
                Enrichment = new ProfileEnrichment { UseDefaultEnrichers = false },
                Out = new AnsiConsoleOutput(writer)
            });
            try
            {
                int exit = await RunCliAsync(args).ConfigureAwait(false);
                CliRun run = new CliRun();
                run.ExitCode = exit;
                run.Output = writer.ToString();
                return run;
            }
            finally
            {
                AnsiConsole.Console = previous;
            }
        }

        private static async Task<AdmiralTargetException> ExpectTargetErrorAsync<T>(Func<Task<T>> action)
        {
            try
            {
                await action().ConfigureAwait(false);
            }
            catch (AdmiralTargetException ex)
            {
                return ex;
            }

            throw new AssertionException("expected an AdmiralTargetException");
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, string tag, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: SuiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) =>
                {
                    body();
                    return Task.CompletedTask;
                },
                tags: new List<string> { tag });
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

        #region Private-Classes

        private sealed class CliRun
        {
            public int ExitCode { get; set; } = 0;

            public string Output { get; set; } = "";
        }

        private sealed class ShutdownProbeServer : IDisposable
        {
            private readonly HttpListener _Listener;
            private readonly CancellationTokenSource _Cancellation = new CancellationTokenSource();
            private readonly Task _Loop;
            private readonly HttpStatusCode _HealthStatus;
            private readonly bool _RemainAvailableAfterStop;
            private readonly HttpStatusCode _StopStatus;
            private readonly TimeSpan _StopDelay;
            private int _DataExistedDuringHealth;
            private int _StopRequested;

            public int Port { get; }

            public bool StopRequested { get { return Volatile.Read(ref _StopRequested) != 0; } }

            public bool DataExistedDuringHealth { get { return Volatile.Read(ref _DataExistedDuringHealth) != 0; } }

            public ShutdownProbeServer(HttpStatusCode healthStatus, bool remainAvailableAfterStop, HttpStatusCode stopStatus = HttpStatusCode.OK, TimeSpan? stopDelay = null)
            {
                _HealthStatus = healthStatus;
                _RemainAvailableAfterStop = remainAvailableAfterStop;
                _StopStatus = stopStatus;
                _StopDelay = stopDelay ?? TimeSpan.Zero;
                _Listener = TestPorts.StartHttpListener(p => new[] { "http://127.0.0.1:" + p + "/" }, out int port);
                Port = port;
                _Loop = Task.Run(() => ListenAsync(_Cancellation.Token));
            }

            public void Dispose()
            {
                _Cancellation.Cancel();
                _Listener.Close();
                try { _Loop.Wait(TimeSpan.FromSeconds(5)); } catch { }
                _Cancellation.Dispose();
            }

            private async Task ListenAsync(CancellationToken token)
            {
                while (!token.IsCancellationRequested)
                {
                    HttpListenerContext context;
                    try { context = await _Listener.GetContextAsync().ConfigureAwait(false); }
                    catch { return; }

                    string path = context.Request.Url?.AbsolutePath ?? "";
                    if (path == "/api/v1/status/health" && File.Exists(Armada.Core.Settings.ArmadaSettings.DefaultSettingsPath))
                    {
                        Armada.Core.Settings.ArmadaSettings current = await Armada.Core.Settings.ArmadaSettings.LoadAsync().ConfigureAwait(false);
                        if (File.Exists(current.DatabasePath)) Interlocked.Exchange(ref _DataExistedDuringHealth, 1);
                    }
                    if (path == "/api/v1/server/stop") Interlocked.Exchange(ref _StopRequested, 1);
                    context.Response.StatusCode = path == "/api/v1/status/health" ? (int)_HealthStatus : path == "/api/v1/server/stop" ? (int)_StopStatus : (int)HttpStatusCode.OK;
                    byte[] body = Encoding.UTF8.GetBytes("{}");
                    context.Response.ContentLength64 = body.Length;
                    try { await context.Response.OutputStream.WriteAsync(body, 0, body.Length, token).ConfigureAwait(false); }
                    catch { }
                    context.Response.Close();

                    if (path == "/api/v1/server/stop" && !_RemainAvailableAfterStop && _StopStatus == HttpStatusCode.OK)
                    {
                        if (_StopDelay > TimeSpan.Zero) await Task.Delay(_StopDelay, token).ConfigureAwait(false);
                        _Listener.Close();
                        return;
                    }
                }
            }
        }

        private sealed class ProfileFixture
        {
            public PreferencesService Preferences { get; }

            public ICredentialStore Credentials { get; }

            private ProfileFixture(PreferencesService prefs, ICredentialStore credentials)
            {
                Preferences = prefs;
                Credentials = credentials;
            }

            public static async Task<ProfileFixture> CreateAsync(string? name, string? url, string? token, bool active)
            {
                string dir = TestTemp.NewDirectory("target-prefs");
                PreferencesService prefs = new PreferencesService(Path.Combine(dir, "tui.json"));
                prefs.Load();
                FileCredentialStore store = new FileCredentialStore(Path.Combine(dir, "tui-credentials.json"));
                if (name != null && url != null)
                {
                    ServerProfile profile = prefs.UpsertProfile(name, url);
                    if (!String.Equals(name, "default", StringComparison.Ordinal)) profile.FollowsLocalAdmiral = false;
                    if (token != null) await store.SetAsync(SessionService.CredentialKey(profile), token).ConfigureAwait(false);
                    prefs.Current.ActiveProfile = active ? profile.Name : null;
                }

                return new ProfileFixture(prefs, store);
            }

            public AdmiralTargetResolver Resolver(Dictionary<string, string?> env)
            {
                return new AdmiralTargetResolver(k => env.TryGetValue(k, out string? v) ? v : null, Preferences, Credentials, LocalPort);
            }
        }

        #endregion
    }
}
