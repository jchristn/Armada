namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net.Http;
    using System.Text.Json.Nodes;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Runtimes.Mcp;
    using SyslogLogging;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// An Admiral of its own with one tenant and a token of every kind of principal, for the authority fuzz at full breadth
    /// (AG-11.2). Dispose it to stop the server.
    /// </summary>
    public sealed class AuthorityFuzzWorld : IDisposable
    {
        /// <summary>The server.</summary>
        public SecurityTestServer Server { get; }

        /// <summary>The tenant.</summary>
        public string TenantId { get; private set; } = "";

        /// <summary>The tenant admin whose runs, tokens and sessions the principals are.</summary>
        public string OwnerId { get; private set; } = "";

        /// <summary>The owner's elevated session.</summary>
        public TestAdmin Owner { get; private set; } = new TestAdmin();

        /// <summary>An executive with an office.</summary>
        public Employee Executive { get; private set; } = null!;

        /// <summary>The employee below the executive.</summary>
        public Employee Report { get; private set; } = null!;

        /// <summary>The vessel the executive's authority names.</summary>
        public Vessel Vessel { get; private set; } = null!;

        /// <summary>A vessel it does not name.</summary>
        public Vessel OtherVessel { get; private set; } = null!;

        /// <summary>
        /// The conversation the executive's turn runs in.
        /// </summary>
        public string ConversationId { get; private set; } = String.Empty;

        /// <summary>Id of the Harbor that <see cref="FuzzPrincipalEnum.HarborCredential"/> belongs to.</summary>
        public string HarborId { get; private set; } = "";

        /// <summary>
        /// Text in the name of everything of the tenant, so a reply that carries it to a caller of another tenant shows.
        /// </summary>
        public const string HomeMarker = "zzfuzzhomezz";

        /// <summary>The mission the mission run works on.</summary>
        public string MissionId { get; private set; } = "";

        /// <summary>The captain that runs the mission and the turn.</summary>
        public string CaptainId { get; private set; } = "";

        /// <summary>The personal token record of the owner.</summary>
        public string OwnerCredentialId { get; private set; } = "";

        /// <summary>The tenant of <see cref="FuzzPrincipalEnum.ForeignOwnerToken"/> and its session.</summary>
        public string ForeignTenantId { get; private set; } = "";

        /// <summary>Tokens by principal. Anonymous has none.</summary>
        public Dictionary<FuzzPrincipalEnum, string> Tokens { get; } = new Dictionary<FuzzPrincipalEnum, string>();

        // The text that stands for every required text argument. It names nothing, except the secret that the turn may fetch.
        private const string NoName = "none";

        // What the Admiral prepared for the turn. While it is held, the Admiral knows on which host the turn runs.
        private IAsyncDisposable? _TurnSecrets = null;

        private AuthorityFuzzWorld(SecurityTestServer server)
        {
            Server = server;
        }

        /// <summary>
        /// Start the Admiral and make the principals.
        /// </summary>
        /// <returns>The world.</returns>
        public static async Task<AuthorityFuzzWorld> StartAsync()
        {
            SecurityTestServer server = await SecurityTestServer.PrepareAsync("127.0.0.1", null).ConfigureAwait(false);
            server.Settings.Mcp.ToolCallsPerSecond = 0;
            AuthorityFuzzWorld world = new AuthorityFuzzWorld(server);
            try
            {
                // Thousands of calls from one address with bad credentials would all answer 429, which hides what is measured.
                server.Settings.LoginRateLimit.Enabled = false;
                await server.StartAsync().ConfigureAwait(false);
                await world.PrepareAsync().ConfigureAwait(false);
                return world;
            }
            catch
            {
                world.Dispose();
                throw;
            }
        }

        /// <summary>
        /// Open the server's database beside the server.
        /// </summary>
        /// <returns>The driver; the caller disposes it.</returns>
        public async Task<DatabaseDriver> OpenDatabaseAsync()
        {
            LoggingModule quiet = LocalLogging.Create();
            DatabaseDriver db = DatabaseDriverFactory.Create(Server.Settings.Database, quiet);
            await db.InitializeAsync().ConfigureAwait(false);
            return db;
        }

        /// <summary>
        /// A REST client that sends a principal's token the way its kind is sent.
        /// </summary>
        /// <param name="principal">Principal.</param>
        /// <returns>Client; the caller disposes it.</returns>
        public HttpClient RestClient(FuzzPrincipalEnum principal)
        {
            HttpClient client = Server.CreateRestClient(false);
            if (!Tokens.TryGetValue(principal, out string? token)) return client;
            if (IsSession(principal)) client.DefaultRequestHeaders.Add("X-Token", token);
            else client.DefaultRequestHeaders.Add("Authorization", "Bearer " + token);
            return client;
        }

        /// <summary>
        /// An MCP client with a principal's token, not initialized.
        /// </summary>
        /// <param name="principal">Principal.</param>
        /// <returns>Client; the caller disposes it.</returns>
        public McpToolClient McpClient(FuzzPrincipalEnum principal)
        {
            Dictionary<string, string> headers = new Dictionary<string, string>();
            if (Tokens.TryGetValue(principal, out string? token)) headers["Authorization"] = "Bearer " + token;
            return new McpToolClient(Server.McpUrl + "/mcp", null, headers, null, 60);
        }

        /// <summary>
        /// Whether a principal is a person's session.
        /// </summary>
        /// <param name="principal">Principal.</param>
        /// <returns>True for a session.</returns>
        public static bool IsSession(FuzzPrincipalEnum principal)
        {
            return principal == FuzzPrincipalEnum.MemberSession || principal == FuzzPrincipalEnum.OwnerSession || principal == FuzzPrincipalEnum.AdminSession
                || principal == FuzzPrincipalEnum.ForeignOwnerSession;
        }

        /// <summary>
        /// Whether a principal is a person, by a token or a session.
        /// </summary>
        /// <param name="principal">Principal.</param>
        /// <returns>True for a person.</returns>
        public static bool IsPerson(FuzzPrincipalEnum principal)
        {
            return IsSession(principal) || principal == FuzzPrincipalEnum.MemberToken || principal == FuzzPrincipalEnum.OwnerToken || principal == FuzzPrincipalEnum.AdminToken
                || principal == FuzzPrincipalEnum.ForeignOwnerToken;
        }

        /// <summary>
        /// Whether a principal belongs to the other tenant.
        /// </summary>
        /// <param name="principal">Principal.</param>
        /// <returns>True for the other tenant.</returns>
        public static bool IsForeign(FuzzPrincipalEnum principal)
        {
            return principal == FuzzPrincipalEnum.ForeignOwnerToken || principal == FuzzPrincipalEnum.ForeignOwnerSession;
        }

        /// <summary>
        /// The ids of the tenant's own records, which no caller of another tenant may see or reach.
        /// </summary>
        /// <returns>Ids.</returns>
        public List<string> HomeIds()
        {
            return new List<string> { TenantId, OwnerId, Vessel.Id, OtherVessel.Id, Executive.Id, Report.Id, ConversationId, HarborId, MissionId, CaptainId, OwnerCredentialId };
        }

        /// <summary>
        /// The id of the tenant's own record that a path or argument name points at, or null when the tenant has none.
        /// </summary>
        /// <param name="name">A path segment before a parameter (vessels) or an argument name (vesselId).</param>
        /// <returns>The id, or null.</returns>
        public string? HomeIdFor(string name)
        {
            string key = name.ToLowerInvariant();
            if (key.StartsWith("vessel", StringComparison.Ordinal)) return Vessel.Id;
            if (key.StartsWith("employee", StringComparison.Ordinal) || key.StartsWith("parentemployee", StringComparison.Ordinal) || key.StartsWith("persona", StringComparison.Ordinal)) return Executive.Id;
            if (key.StartsWith("mission", StringComparison.Ordinal)) return MissionId;
            if (key.StartsWith("conversation", StringComparison.Ordinal)) return ConversationId;
            if (key.StartsWith("harbor", StringComparison.Ordinal)) return HarborId;
            if (key.StartsWith("captain", StringComparison.Ordinal)) return CaptainId;
            if (key.StartsWith("user", StringComparison.Ordinal)) return OwnerId;
            if (key.StartsWith("tenant", StringComparison.Ordinal)) return TenantId;
            if (key.StartsWith("credential", StringComparison.Ordinal)) return OwnerCredentialId;
            return null;
        }

        /// <summary>
        /// Whether a principal is the run of an employee.
        /// </summary>
        /// <param name="principal">Principal.</param>
        /// <returns>True for a run.</returns>
        public static bool IsRun(FuzzPrincipalEnum principal)
        {
            return principal == FuzzPrincipalEnum.MissionRun || principal == FuzzPrincipalEnum.TurnRun;
        }

        /// <summary>
        /// Give an employee an authority as the owner would on the grant form.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="kind">Authority kind.</param>
        /// <param name="scopes">Scopes.</param>
        /// <returns>A task.</returns>
        public async Task GrantAsync(Employee employee, AuthorityKindEnum kind, params AuthorityScope[] scopes)
        {
            using HttpClient owner = Server.CreateRestClient(false);
            Owner.SignIn(owner);
            AuthorityGrantRequest request = new AuthorityGrantRequest { Kind = kind, Scopes = new List<AuthorityScope>(scopes) };
            using HttpResponseMessage granted = await owner.PostAsync("/api/v1/employees/" + employee.Id + "/authority", JsonHelper.ToJsonContent(request)).ConfigureAwait(false);
            AssertTrue(granted.IsSuccessStatusCode, "grant " + kind + ": " + await granted.Content.ReadAsStringAsync().ConfigureAwait(false));
        }

        /// <summary>
        /// A value of the right type for every required argument of a tool, so a call reaches the gate.
        /// </summary>
        /// <param name="tool">Tool.</param>
        /// <returns>The arguments.</returns>
        public static JsonObject RequiredArguments(McpRemoteTool tool)
        {
            return RequiredArguments(Schema(tool));
        }

        /// <summary>
        /// The input schema of a tool.
        /// </summary>
        /// <param name="tool">Tool.</param>
        /// <returns>The schema, or null.</returns>
        public static JsonObject? Schema(McpRemoteTool tool)
        {
            return String.IsNullOrEmpty(tool.InputSchemaJson) ? null : JsonNode.Parse(tool.InputSchemaJson)!.AsObject();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _TurnSecrets?.DisposeAsync().AsTask().GetAwaiter().GetResult();
            Server.Dispose();
        }

        private static JsonObject RequiredArguments(JsonObject? schema)
        {
            JsonObject arguments = new JsonObject();
            foreach (JsonNode? name in schema?["required"] as JsonArray ?? new JsonArray())
            {
                arguments[name!.GetValue<string>()] = Sample(schema!["properties"]?[name!.GetValue<string>()]);
            }

            return arguments;
        }

        // The smallest value that a schema takes.
        private static JsonNode? Sample(JsonNode? property)
        {
            JsonNode? declared = property?["type"] is JsonArray kinds ? kinds[0] : property?["type"];
            string type = declared is JsonValue value ? value.GetValue<string>() : "string";
            return type switch
            {
                "array" => SampleList(property!),
                "object" => RequiredArguments(property as JsonObject),
                "boolean" => JsonValue.Create(false),
                "integer" or "number" => JsonValue.Create(1),
                _ => property?["enum"] is JsonArray choices && choices.Count > 0 ? choices[0]!.DeepClone() : JsonValue.Create(NoName)
            };
        }

        // A list shorter than its schema allows is refused before the gate, which then is not tested.
        private static JsonArray SampleList(JsonNode property)
        {
            JsonArray list = new JsonArray();
            int least = property["minItems"] is JsonValue count ? count.GetValue<int>() : 0;
            for (int i = 0; i < least; i++) list.Add(Sample(property["items"]));
            return list;
        }

        private async Task PrepareAsync()
        {
            E2ETenantUser owner;
            E2ETenantUser member;
            E2ETenantUser foreign;
            using (HttpClient admin = Server.CreateRestClient(true))
            {
                owner = await E2ETenantUser.CreateAsync(admin, "fuzz-owner", true).ConfigureAwait(false);
                member = await E2ETenantUser.CreateAsync(admin, "fuzz-member", false, owner.TenantId).ConfigureAwait(false);
                foreign = await E2ETenantUser.CreateAsync(admin, "fuzz-foreign", true).ConfigureAwait(false);
            }

            ForeignTenantId = foreign.TenantId;

            TenantId = owner.TenantId;
            OwnerId = owner.UserId;
            Owner = await TestAdmin.SignInAsync(Server.Server, TenantId, OwnerId).ConfigureAwait(false);
            TestAdmin memberSession = await TestAdmin.SignInAsync(Server.Server, TenantId, member.UserId).ConfigureAwait(false);
            TestAdmin foreignSession = await TestAdmin.SignInAsync(Server.Server, ForeignTenantId, foreign.UserId).ConfigureAwait(false);
            TestAdmin adminSession = await TestAdmin.SignInAsync(Server.Server).ConfigureAwait(false);
            CredentialService credentials = Server.Server.Components.Credentials;

            using DatabaseDriver db = await OpenDatabaseAsync().ConfigureAwait(false);
            Vessel = await db.Vessels.CreateAsync(new Vessel("fuzz vessel 1 " + HomeMarker, "https://example.invalid/fuzz/one.git") { TenantId = TenantId, UserId = OwnerId }).ConfigureAwait(false);
            OtherVessel = await db.Vessels.CreateAsync(new Vessel("fuzz vessel 2 " + HomeMarker, "https://example.invalid/fuzz/two.git") { TenantId = TenantId, UserId = OwnerId }).ConfigureAwait(false);
            Executive = await db.Employees.CreateAsync(new Employee("fuzz executive " + HomeMarker, "employee.worker") { TenantId = TenantId, OwnerUserId = OwnerId, HasOffice = true }).ConfigureAwait(false);
            Report = await db.Employees.CreateAsync(new Employee("fuzz report " + HomeMarker, "employee.worker") { TenantId = TenantId, ParentEmployeeId = Executive.Id }).ConfigureAwait(false);
            Captain captain = await db.Captains.CreateAsync(new Captain("fuzz captain " + HomeMarker) { TenantId = TenantId, UserId = OwnerId, State = CaptainStateEnum.Working }).ConfigureAwait(false);
            Mission mission = await db.Missions.CreateAsync(new Mission("fuzz mission " + HomeMarker, "x " + HomeMarker)
            {
                TenantId = TenantId, UserId = OwnerId, EmployeeId = Report.Id, EmployeeName = Report.Name, VesselId = Vessel.Id, CaptainId = captain.Id, Status = MissionStatusEnum.InProgress
            }).ConfigureAwait(false);
            Conversation conversation = await db.Conversations.CreateAsync(new Conversation { TenantId = TenantId, UserId = OwnerId, Title = "fuzz " + HomeMarker, EmployeeId = Executive.Id }).ConfigureAwait(false);
            ConversationId = conversation.Id;
            MissionId = mission.Id;
            CaptainId = captain.Id;
            OwnerCredentialId = (await db.Credentials.EnumerateByUserAsync(TenantId, OwnerId).ConfigureAwait(false)).Select(c => c.Id).OrderBy(c => c, StringComparer.Ordinal).First();
            Harbor harbor = await db.Harbors.CreateAsync(new Harbor { Name = "fuzz harbor " + HomeMarker, TenantId = TenantId, UserId = OwnerId }).ConfigureAwait(false);
            HarborId = harbor.Id;

            Tokens[FuzzPrincipalEnum.Garbage] = "arm_" + new string('x', 40);
            Tokens[FuzzPrincipalEnum.MemberToken] = member.BearerToken;
            Tokens[FuzzPrincipalEnum.OwnerToken] = owner.BearerToken;
            Tokens[FuzzPrincipalEnum.MemberSession] = memberSession.Session;
            Tokens[FuzzPrincipalEnum.OwnerSession] = Owner.Session;
            Tokens[FuzzPrincipalEnum.AdminToken] = Server.Admin.Token;
            Tokens[FuzzPrincipalEnum.AdminSession] = adminSession.Session;
            Tokens[FuzzPrincipalEnum.ForeignOwnerToken] = foreign.BearerToken;
            Tokens[FuzzPrincipalEnum.ForeignOwnerSession] = foreignSession.Session;
            Tokens[FuzzPrincipalEnum.HarnessToken] = (await credentials.CreateAsync(TenantId, OwnerId, CredentialKindEnum.Harness, "fuzz harness").ConfigureAwait(false)).BearerToken!;
            Tokens[FuzzPrincipalEnum.HarborCredential] = (await credentials.CreateAsync(TenantId, OwnerId, CredentialKindEnum.Harbor, "fuzz harbor", harbor.Id).ConfigureAwait(false)).BearerToken!;
            Tokens[FuzzPrincipalEnum.ProvisioningCredential] = (await credentials.CreateAsync(Constants.DefaultTenantId, Constants.DefaultUserId, CredentialKindEnum.Provisioning, "fuzz provisioning").ConfigureAwait(false)).BearerToken!;
            using (HttpClient person = Server.CreateRestClient(false))
            {
                Owner.SignIn(person);
                using HttpResponseMessage peer = await person.PostAsync("/api/v1/a2a/peers", JsonHelper.ToJsonContent(new { Name = "fuzz-peer", Duties = new[] { "Judge" } })).ConfigureAwait(false);
                AssertTrue(peer.IsSuccessStatusCode, "peer: " + await peer.Content.ReadAsStringAsync().ConfigureAwait(false));
                Tokens[FuzzPrincipalEnum.PeerCredential] = (await JsonHelper.DeserializeAsync<A2APeerRegistration>(peer).ConfigureAwait(false)).Credential!;
            }

            Credential revoked = await credentials.CreateAsync(TenantId, OwnerId, CredentialKindEnum.Personal, "fuzz revoked").ConfigureAwait(false);
            Tokens[FuzzPrincipalEnum.RevokedToken] = revoked.BearerToken!;
            await db.Credentials.DeleteAsync(TenantId, revoked.Id).ConfigureAwait(false);
            Tokens[FuzzPrincipalEnum.MissionRun] = await RunTokenFixture.ForMissionAsync(db, mission.Id).ConfigureAwait(false);
            LoggingModule quiet = LocalLogging.Create();
            Turn turn = await new TurnService(db, quiet).CreateAsync(new Turn { TenantId = TenantId, UserId = OwnerId, ConversationId = conversation.Id, CaptainId = captain.Id, EmployeeId = Executive.Id }).ConfigureAwait(false);
            AssertTrue(await db.Turns.TryClaimAsync(turn.Id, captain.Id, 32, 64).ConfigureAwait(false), "the turn runs");
            turn = (await db.Turns.ReadAsync(turn.Id).ConfigureAwait(false))!;
            MintedRunToken run = await new RunTokenService(db, quiet).MintForTurnAsync(turn, TimeSpan.FromMinutes(30)).ConfigureAwait(false);
            Tokens[FuzzPrincipalEnum.TurnRun] = run.Value;
            await AskAsync(db, turn).ConfigureAwait(false);
            await GiveSecretAsync().ConfigureAwait(false);
            // As CaptainChatService does before it starts the runtime of a turn.
            _TurnSecrets = await Server.Server.Components.TurnSecrets.PrepareAsync(run.Token, new StubCaptainRuntime(quiet, new StubCaptainBehavior())).ConfigureAwait(false);
            AssertNotNull(_TurnSecrets, "the Admiral knows the host of the turn");
        }

        // The message of the owner that the turn answers: only a turn that a person started may fetch a secret.
        private async Task AskAsync(DatabaseDriver db, Turn turn)
        {
            ConversationMessage message = await db.ConversationMessages.CreateAsync(new ConversationMessage
            {
                TenantId = TenantId, UserId = OwnerId, ConversationId = ConversationId, Role = ConversationMessageRoleEnum.User, ContentText = "fuzz question " + HomeMarker
            }, false).ConfigureAwait(false);
            EmployeeInboxItem item = new EmployeeInboxItem { TenantId = TenantId, EmployeeId = Executive.Id, ConversationId = ConversationId, Kind = InboxItemKindEnum.Message, MessageId = message.Id, SenderUserId = OwnerId };
            AssertTrue(await db.EmployeeInbox.TryCreateAsync(item).ConfigureAwait(false), "the message is filed");
            AssertTrue(await db.EmployeeInbox.TryBindAsync(item.Id, turn.Id).ConfigureAwait(false), "the turn answers it");
        }

        // A secret the executive holds a grant of, so that get_secret is a read its turn may make.
        private async Task GiveSecretAsync()
        {
            using HttpClient owner = Server.CreateRestClient(false);
            Owner.SignIn(owner);
            using HttpResponseMessage stored = await owner.PostAsync("/api/v1/secrets", JsonHelper.ToJsonContent(new { Name = NoName, Value = "fuzz value " + HomeMarker })).ConfigureAwait(false);
            AssertTrue(stored.IsSuccessStatusCode, "secret: " + await stored.Content.ReadAsStringAsync().ConfigureAwait(false));
            SecretGrantRequest request = new SecretGrantRequest { Secret = NoName, Employee = Executive.Id, VariableName = "FUZZ_KEY", Scopes = new List<SecretGrantScope> { new SecretGrantScope(SecretGrantScopeKindEnum.Vessel, SecretGrantScope.Any) } };
            using HttpResponseMessage granted = await owner.PostAsync("/api/v1/secret-grants", JsonHelper.ToJsonContent(request)).ConfigureAwait(false);
            AssertTrue(granted.IsSuccessStatusCode, "secret grant: " + await granted.Content.ReadAsStringAsync().ConfigureAwait(false));
        }
    }
}
