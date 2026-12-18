namespace Test.Shared.Suites.E2E
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Settings;
    using Armada.Helm.Infrastructure;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Elevation: which acts need it, what it is bound to, what ends it, and that no client writes it to disk.
    /// </summary>
    public sealed class ElevationSuite : IArmadaTestSuite
    {
        private const string SuiteId = "E2E.Elevation";
        private const string Credentials = "/api/v1/credentials";

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "Elevation", new List<TestCaseDescriptor>
            {
                Case("an_act_is_refused_without_and_accepted_with", "Creating a token is refused without an elevation, accepted with one, and never open to a token", TestTags.Negative, ActAsync),
                Case("bound_to_its_session", "An elevation works for the session it was given to and for no other", TestTags.Negative, BoundAsync),
                Case("ended_by_sign_out_and_restart", "Signing out ends the session and its elevation; a restart ends the elevation and keeps the session", TestTags.Negative, EndedAsync),
                Case("ended_by_time_after_the_last_use", "An elevation ends the configured minutes after its last use, and CLI, TUI and unknown sessions need it where a browser does not", TestTags.Negative, TimeAsync),
                Case("wrong_passwords_are_counted", "Wrong passwords at the elevation lock the account's sign-in like wrong sign-ins", TestTags.Negative, CountedAsync),
                Case("elevation_secret", "A client that gave a secret at sign-in elevates with it, and another session cannot", TestTags.Positive, SecretAsync),
                Case("socket_command_carries_it", "A WebSocket command carries the elevation with the command, not with the socket", TestTags.Negative, SocketAsync),
                Case("cli_asks_once_and_writes_nothing", "The CLI asks on the terminal, refuses in a script, and leaves no elevation on disk", TestTags.Positive, CliAsync)
            });
        }

        private static async Task ActAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string session = (await CredentialApi.SignInAsync(client, TestAdmin.Password, CredentialClientEnum.Cli).ConfigureAwait(false)).Token!;
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await CreateAsync(client, session, null).ConfigureAwait(false), "without").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await CreateAsync(client, session, "armada_elevation_made_up").ConfigureAwait(false), "a made-up value").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CreateAsync(client, server.AdminToken, null).ConfigureAwait(false), "a token").ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/account/elevate", new { Password = TestAdmin.Password }, server.AdminToken).ConfigureAwait(false), "a token is not elevated").ConfigureAwait(false);
            CredentialApi.AssertStatus(403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/account/elevate", new { Password = "wrong-canary" }, session).ConfigureAwait(false), "wrong password");
            CredentialApi.AssertStatus(400, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/account/elevate", new { }, session).ConfigureAwait(false), "nothing given");
            CredentialApi.AssertStatus(401, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/account/elevate", new { Password = TestAdmin.Password }, null).ConfigureAwait(false), "no session");

            string elevation = await CredentialApi.ElevateAsync(client, session, TestAdmin.Password).ConfigureAwait(false);
            HttpResponseMessage created = await CreateAsync(client, session, elevation).ConfigureAwait(false);
            CredentialApi.AssertStatus(201, created, "with");
            AssertContains("no-store", created.Headers.CacheControl?.ToString() ?? "", "not cached");
            await CredentialApi.AssertRefusedAsync(ActRefusal.PersonOnly, 403, await CreateAsync(client, server.AdminToken, elevation).ConfigureAwait(false), "a token with somebody's elevation").ConfigureAwait(false);

            // What takes a right away needs no proof.
            Credential made = await JsonHelper.DeserializeAsync<Credential>(created).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Put, Credentials + "/" + made.Id, new { Name = "x", Active = false }, session).ConfigureAwait(false), "disabling");
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await CredentialApi.SendAsync(client, HttpMethod.Put, Credentials + "/" + made.Id, new { Name = "x", Active = true }, session).ConfigureAwait(false), "enabling again").ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Delete, Credentials + "/" + made.Id, null, session).ConfigureAwait(false), "deleting");
        }

        private static async Task BoundAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string one = (await CredentialApi.SignInAsync(client, TestAdmin.Password).ConfigureAwait(false)).Token!;
            string two = (await CredentialApi.SignInAsync(client, TestAdmin.Password).ConfigureAwait(false)).Token!;
            string elevation = await CredentialApi.ElevateAsync(client, one, TestAdmin.Password).ConfigureAwait(false);
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await CreateAsync(client, two, elevation).ConfigureAwait(false), "the same person's other session").ConfigureAwait(false);
            CredentialApi.AssertStatus(201, await CreateAsync(client, one, elevation).ConfigureAwait(false), "its own session");
        }

        private static async Task EndedAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string session = (await CredentialApi.SignInAsync(client, TestAdmin.Password).ConfigureAwait(false)).Token!;
            string elevation = await CredentialApi.ElevateAsync(client, session, TestAdmin.Password).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Delete, "/api/v1/account/session", null, session).ConfigureAwait(false), "sign out");
            CredentialApi.AssertStatus(401, await CreateAsync(client, session, elevation).ConfigureAwait(false), "after the sign-out");

            session = (await CredentialApi.SignInAsync(client, TestAdmin.Password).ConfigureAwait(false)).Token!;
            elevation = await CredentialApi.ElevateAsync(client, session, TestAdmin.Password).ConfigureAwait(false);
            server.Stop();
            await server.StartAgainAsync().ConfigureAwait(false);
            using HttpClient later = Anonymous(server);
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(later, HttpMethod.Get, "/api/v1/whoami", null, session).ConfigureAwait(false), "the session is kept");
            await CredentialApi.AssertRefusedAsync(ActRefusal.ElevationRequired, 403, await CreateAsync(later, session, elevation).ConfigureAwait(false), "after the restart").ConfigureAwait(false);
        }

        private static Task TimeAsync(CancellationToken ct)
        {
            DateTime now = new DateTime(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);
            ElevationService service = new ElevationService(new AccessSettings { ElevationMinutes = 15 }, () => now);
            string elevation = service.Issue("crd_one").Elevation;
            AssertNull(service.Check(Caller(service, CredentialClientEnum.Cli, elevation), false), "fresh");
            now = now.AddMinutes(14);
            AssertNull(service.Check(Caller(service, CredentialClientEnum.Cli, elevation), false), "used before the end");
            now = now.AddMinutes(14);
            AssertNull(service.Check(Caller(service, CredentialClientEnum.Cli, elevation), false), "the use moved the end");
            now = now.AddMinutes(16);
            AssertEqual(ActRefusal.ElevationRequired, service.Check(Caller(service, CredentialClientEnum.Cli, elevation), false)?.Code, "ended");

            foreach (CredentialClientEnum? client in new CredentialClientEnum?[] { CredentialClientEnum.Cli, CredentialClientEnum.Tui, CredentialClientEnum.Unknown, null })
                AssertEqual(ActRefusal.ElevationRequired, service.Check(Caller(service, client, null), false)?.Code, "a session a captain could read: " + client);
            AssertNull(service.Check(Caller(service, CredentialClientEnum.Dashboard, null), false), "a browser session");
            AssertEqual(ActRefusal.ElevationRequired, service.Check(Caller(service, CredentialClientEnum.Dashboard, null), true)?.Code, "an act that needs it from any client");
            AssertEqual(60, new AccessSettings { ElevationMinutes = 61 }.ElevationMinutes, "an hour at most");
            AssertEqual(1, new AccessSettings { ElevationMinutes = 0 }.ElevationMinutes, "never off");
            return Task.CompletedTask;
        }

        private static AuthContext Caller(ElevationService service, CredentialClientEnum? client, string? elevation)
        {
            AuthContext caller = AuthContext.Authenticated("ten", "usr", false, false, "Session", "crd_one", null);
            caller.CredentialKind = CredentialKindEnum.Session;
            caller.CredentialClient = client;
            service.Apply(caller, elevation);
            return caller;
        }

        private static async Task CountedAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync(settings => settings.LoginRateLimit.MaxFailuresPerAccount = 3).ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string session = (await CredentialApi.SignInAsync(client, TestAdmin.Password).ConfigureAwait(false)).Token!;
            for (int i = 0; i < 3; i++)
                CredentialApi.AssertStatus(403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/account/elevate", new { Password = "wrong-canary-" + i }, session).ConfigureAwait(false), "attempt " + i);
            CredentialApi.AssertStatus(429, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/account/elevate", new { Password = TestAdmin.Password }, session).ConfigureAwait(false), "locked, also for the right one");
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Get, "/api/v1/whoami", null, session).ConfigureAwait(false), "the session itself still works");
        }

        private static async Task SecretAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string secret = "canary-elevation-secret-0123456789-abcdefgh";
            object signIn = new { TenantId = Constants.DefaultTenantId, Email = Constants.DefaultUserEmail, Password = TestAdmin.Password, Client = "Mobile", ElevationSecret = secret };
            AuthenticateResult session = await JsonHelper.DeserializeAsync<AuthenticateResult>(await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/authenticate", signIn, null).ConfigureAwait(false)).ConfigureAwait(false);
            HttpResponseMessage elevated = await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/account/elevate", new { ElevationSecret = secret }, session.Token).ConfigureAwait(false);
            CredentialApi.AssertStatus(200, elevated, "its own secret");
            CredentialApi.AssertStatus(403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/account/elevate", new { ElevationSecret = secret + "x" }, session.Token).ConfigureAwait(false), "another value");
            string other = (await CredentialApi.SignInAsync(client, TestAdmin.Password).ConfigureAwait(false)).Token!;
            CredentialApi.AssertStatus(403, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/account/elevate", new { ElevationSecret = secret }, other).ConfigureAwait(false), "a session that gave none");
            CredentialApi.AssertStatus(400, await CredentialApi.SendAsync(client, HttpMethod.Post, "/api/v1/authenticate",
                new { TenantId = Constants.DefaultTenantId, Email = Constants.DefaultUserEmail, Password = TestAdmin.Password, ElevationSecret = "short" }, null).ConfigureAwait(false), "a secret that can be guessed");
        }

        private static async Task SocketAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string session = (await CredentialApi.SignInAsync(client, TestAdmin.Password).ConfigureAwait(false)).Token!;
            string elevation = await CredentialApi.ElevateAsync(client, session, TestAdmin.Password).ConfigureAwait(false);
            using WebSocketTestClient socket = await WebSocketTestClient.ConnectAsync(server.Settings.AdmiralPort, session).ConfigureAwait(false);
            Dictionary<string, object> body = new Dictionary<string, object> { ["data"] = new { Name = "socket" } };
            CommandReplyFrame refused = await CommandReplyFrame.CallAsync(socket, "create_credential", body).ConfigureAwait(false);
            AssertEqual("command.error", refused.Type, refused.Error ?? "");
            AssertEqual(ActRefusal.ElevationRequired, (string?)refused.Data?["code"]);
            CommandReplyFrame accepted = await CommandReplyFrame.CallAsync(socket, "create_credential", new Dictionary<string, object> { ["data"] = new { Name = "socket" }, ["elevation"] = elevation }).ConfigureAwait(false);
            AssertEqual("command.result", accepted.Type, accepted.Error ?? "");
            refused = await CommandReplyFrame.CallAsync(socket, "create_credential", body).ConfigureAwait(false);
            AssertEqual(ActRefusal.ElevationRequired, (string?)refused.Data?["code"], "the next command carries its own");

            // The credential is looked up again for every command: ending the session ends the open socket's rights.
            CredentialApi.AssertStatus(200, await CredentialApi.SendAsync(client, HttpMethod.Delete, "/api/v1/account/session", null, session).ConfigureAwait(false), "sign out");
            CommandReplyFrame? after = null;
            try { after = await CommandReplyFrame.CallAsync(socket, "list_fleets", null, 5000).ConfigureAwait(false); }
            catch (Exception) { }
            AssertTrue(after == null || after.Type == "command.error", "no command after the sign-out");
        }

        private static async Task CliAsync(CancellationToken ct)
        {
            using InProcessArmadaServer server = await StartAsync().ConfigureAwait(false);
            using HttpClient client = Anonymous(server);
            string session = (await CredentialApi.SignInAsync(client, TestAdmin.Password, CredentialClientEnum.Cli).ConfigureAwait(false)).Token!;
            HelmCliRun script = await HelmCliHarness.RunHandledAsync("token", "create", "--name", "script", "--server", server.BaseUrl, "--token", session).ConfigureAwait(false);
            AssertTrue(script.ExitCode != 0, "a script is refused");
            AssertContains("password", (script.Output + script.StandardError + script.StandardOutput).ToLowerInvariant(), "and told why");

            FakeElevationPrompt person = PromptedTokenCreateCommand.Person;
            person.Password = TestAdmin.Password;
            IAnsiConsole previous = AnsiConsole.Console;
            TextWriter previousOut = Console.Out;
            StringWriter output = new StringWriter();
            AnsiConsole.Console = AnsiConsole.Create(new AnsiConsoleSettings { Ansi = AnsiSupport.No, Interactive = InteractionSupport.No, Out = new AnsiConsoleOutput(output) });
            Console.SetOut(output);
            try
            {
                CommandApp<PromptedTokenCreateCommand> app = new CommandApp<PromptedTokenCreateCommand>();
                app.Configure(config => config.PropagateExceptions());
                AssertEqual(0, await app.RunAsync(new[] { "--name", "person", "--server", server.BaseUrl, "--token", session }).ConfigureAwait(false), output.ToString());
            }
            finally
            {
                person.Password = null;
                Console.SetOut(previousOut);
                AnsiConsole.Console = previous;
            }

            AssertEqual(1, person.Asked, "asked once");
            AssertContains("armada_personal_", output.ToString(), "the token is shown");
            AssertFalse(output.ToString().Contains("armada_elevation_", StringComparison.Ordinal), "the elevation is not");
            foreach (string directory in new[] { TestTemp.ProfileSandbox!, server.Settings.DataDirectory })
            {
                foreach (string file in Directory.GetFiles(directory, "*", SearchOption.AllDirectories))
                {
                    using FileStream stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                    using StreamReader reader = new StreamReader(stream, System.Text.Encoding.Latin1);
                    string text = await reader.ReadToEndAsync(ct).ConfigureAwait(false);
                    AssertFalse(text.Contains("armada_elevation_", StringComparison.Ordinal), "no elevation in " + file);
                    AssertFalse(text.Contains(TestAdmin.Password, StringComparison.Ordinal), "no password in " + file);
                }
            }
        }

        private static Task<HttpResponseMessage> CreateAsync(HttpClient client, string session, string? elevation)
        {
            return CredentialApi.SendAsync(client, HttpMethod.Post, Credentials, new { Name = "elevation" }, session, elevation);
        }

        private static async Task<InProcessArmadaServer> StartAsync(Action<ArmadaSettings>? configure = null)
        {
            string data = TestTemp.NewDirectory("person");
            DatabaseSettings database = new DatabaseSettings { Type = DatabaseTypeEnum.Sqlite, Filename = Path.Combine(data, "armada.db") };
            TestDatabaseHelper.SeedDatabaseFile(database.Filename);
            return await InProcessArmadaServer.StartAsync(data, database, settings =>
            {
                settings.RequestHistoryEnabled = true;
                configure?.Invoke(settings);
            }).ConfigureAwait(false);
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
