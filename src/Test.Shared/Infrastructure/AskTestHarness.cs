namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Ask;
    using Armada.Core.Settings;
    using Armada.Server.Ask;
    using Voltaic.Core;

    /// <summary>
    /// In-process Ask Armada wiring over a test database: thread service, action service (approval gate) with stub MCP
    /// tools, turn coordinator with a stub captain runner, and work tracker. Events are recorded instead of sent to
    /// sockets.
    /// </summary>
    public sealed class AskTestHarness : IDisposable
    {
        /// <summary>
        /// Test database.
        /// </summary>
        public TestDatabase Db { get; }

        /// <summary>
        /// Logging module (console disabled).
        /// </summary>
        public SyslogLogging.LoggingModule Logging { get; } = CreateLogging();

        /// <summary>
        /// Settings.
        /// </summary>
        public ArmadaSettings Settings { get; } = new ArmadaSettings();

        /// <summary>
        /// Thread service.
        /// </summary>
        public ConversationService Threads { get; }

        /// <summary>
        /// Action service (approval gate).
        /// </summary>
        public AskActionService Actions { get; }

        /// <summary>
        /// Turn coordinator.
        /// </summary>
        public AskTurnCoordinator Turns { get; }

        /// <summary>
        /// Work tracker.
        /// </summary>
        public LineageTracker Tracker { get; }

        /// <summary>
        /// Stub captain runner.
        /// </summary>
        public StubAskTurnRunner Runner { get; } = new StubAskTurnRunner();

        /// <summary>
        /// Recorded owner-scoped events.
        /// </summary>
        public List<AskRecordedEvent> Events { get; } = new List<AskRecordedEvent>();

        /// <summary>
        /// Invocations of stub tools.
        /// </summary>
        public List<AskToolInvocation> Invocations { get; } = new List<AskToolInvocation>();

        /// <summary>
        /// Gated handlers by tool name (what the MCP server would expose).
        /// </summary>
        public Dictionary<string, Func<JsonElement?, Task<object>>> Gated { get; } = new Dictionary<string, Func<JsonElement?, Task<object>>>(StringComparer.Ordinal);

        private AskTestHarness(TestDatabase db)
        {
            Db = db;
            Threads = new ConversationService(db.Driver, Settings, Logging);
            Actions = new AskActionService(db.Driver, Threads, Settings, Logging);
            Turns = new AskTurnCoordinator(db.Driver, Threads, Runner, new StubTurnDispatcher(db.Driver), new Armada.Core.Services.RunTokenService(db.Driver, Logging), null, Settings, Logging);
            Tracker = new LineageTracker(db.Driver, Threads, Settings, Logging);
            Threads.OnUserEvent = (tenantId, userId, eventType, payload) =>
            {
                lock (Events) Events.Add(new AskRecordedEvent { TenantId = tenantId, UserId = userId, EventType = eventType, Payload = payload });
            };
            Threads.ActiveTurnResolver = Turns.ActiveTurnId;
            Threads.ActiveTurnProgressResolver = Turns.ActiveTurnProgress;
            Actions.OnWorkLinked = Tracker.OnWorkLinkedAsync;
            Actions.Decisions.Wake = new ExecutiveWaker(Turns);
            Tracker.Narrate = Turns.NarrateAsync;
            Tracker.NoticeFiled = conversationId => Turns.StartNextAsync(conversationId);
            Tracker.ExpireProposals = Actions.Decisions.LapseDueAsync;
            Turns.OnConversationText = (thread, text) => Actions.LinkMentionedBlackBoxesAsync(thread, text);

            RegisterStub("status", _ => new { Captains = 0, Health = "ok" });
            RegisterStub("enumerate", _ => new { Objects = new List<object>() });
            RegisterStub("dispatch", _ => new { Id = "vyg_stub" + Guid.NewGuid().ToString("N").Substring(0, 8), Title = "stub voyage" });
            RegisterStub("cancel_voyage", _ => new { Status = "Cancelled" });
            RegisterStub("delete_vessel", _ => McpToolError.NotFound("Vessel not found"));
            RegisterStub("explode", _ => throw new InvalidOperationException("boom"));
        }

        /// <summary>
        /// Use a black box service: cards are read through it, mentioned missions link their cards, and the real black box
        /// MCP tools are registered behind the Ask gate (replacing any stub of the same name).
        /// </summary>
        /// <param name="service">Black box service.</param>
        public void UseBlackBox(Armada.Core.BlackBox.IBlackBoxService service)
        {
            Actions.BlackBox = service;
            Threads.Snapshots.BlackBox = service;
            Armada.Server.Mcp.Tools.McpBlackBoxTools.Register((name, description, schema, handler) =>
            {
                Func<JsonElement?, Task<object>> recorded = async (JsonElement? args) =>
                {
                    Dictionary<string, string> claims = new Dictionary<string, string>();
                    RpcCallContext? ctx = RpcCallContext.Current;
                    if (ctx != null) foreach (KeyValuePair<string, string> kvp in ctx.Claims) claims[kvp.Key] = kvp.Value;
                    lock (Invocations) Invocations.Add(new AskToolInvocation { ToolName = name, ArgumentsJson = args.HasValue ? args.Value.GetRawText() : "{}", Claims = claims });
                    return await handler(args).ConfigureAwait(false);
                };
                Gated[name] = Actions.WrapTool(name, recorded);
            }, service);
        }

        /// <summary>
        /// Create a harness over a fresh test database.
        /// </summary>
        /// <returns>The harness.</returns>
        public static async Task<AskTestHarness> CreateAsync()
        {
            TestDatabase db = await TestDatabaseHelper.CreateDatabaseAsync().ConfigureAwait(false);
            return new AskTestHarness(db);
        }

        /// <summary>
        /// Register a stub tool through the gate.
        /// </summary>
        /// <param name="name">Tool name.</param>
        /// <param name="result">Result factory taking the raw arguments JSON.</param>
        public void RegisterStub(string name, Func<string, object> result)
        {
            Func<JsonElement?, Task<object>> handler = (JsonElement? args) =>
            {
                Dictionary<string, string> claims = new Dictionary<string, string>();
                RpcCallContext? ctx = RpcCallContext.Current;
                if (ctx != null) foreach (KeyValuePair<string, string> kvp in ctx.Claims) claims[kvp.Key] = kvp.Value;
                string json = args.HasValue ? args.Value.GetRawText() : "{}";
                lock (Invocations) Invocations.Add(new AskToolInvocation { ToolName = name, ArgumentsJson = json, Claims = claims });
                return Task.FromResult(result(json));
            };
            Gated[name] = Actions.WrapTool(name, handler);
        }

        /// <summary>
        /// Store a tenant administrator, so that what an executive holds can be traced to a person with the right.
        /// </summary>
        /// <param name="name">Part of the email before the domain.</param>
        /// <returns>The person, signed in.</returns>
        public async Task<AuthContext> CreatePersonAsync(string name)
        {
            UserMaster user = await Db.Driver.Users.CreateAsync(new UserMaster(Constants.DefaultTenantId, name + "@example.com", "password") { IsTenantAdmin = true }).ConfigureAwait(false);
            return User(user.Id);
        }

        /// <summary>
        /// Store an executive that answers to a person.
        /// </summary>
        /// <param name="owner">The person.</param>
        /// <returns>The executive.</returns>
        public Task<Employee> CreateExecutiveAsync(AuthContext owner)
        {
            return Db.Driver.Employees.CreateAsync(new Employee("Executive", "ask.system") { TenantId = Constants.DefaultTenantId, OwnerUserId = owner.UserId, HasOffice = true });
        }

        /// <summary>
        /// Let an employee dispatch to every vessel without asking.
        /// </summary>
        /// <param name="employeeId">Employee.</param>
        /// <param name="by">Person that grants it.</param>
        /// <returns>The stored item.</returns>
        public Task<AuthorityItem> GrantDispatchAsync(string employeeId, AuthContext by)
        {
            AuthorityItem item = new AuthorityItem { TenantId = Constants.DefaultTenantId, EmployeeId = employeeId, Kind = AuthorityKindEnum.Dispatch, GrantedByUserId = by.UserId };
            item.Scopes.Add(new AuthorityScope(AuthorityScopeKindEnum.Vessel, "*"));
            return Db.Driver.AuthorityItems.CreateAsync(item);
        }

        /// <summary>
        /// Call a gated tool the way the MCP server would for a request authenticated with the given claims.
        /// </summary>
        /// <param name="name">Tool name.</param>
        /// <param name="argumentsJson">Arguments JSON.</param>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Thread the token is bound to, or null for a normal MCP call.</param>
        /// <param name="employeeId">Employee the token names, or null.</param>
        /// <returns>The handler result.</returns>
        public async Task<object> CallAsync(string name, string argumentsJson, AuthContext auth, string? conversationId, string? employeeId = null)
        {
            Dictionary<string, string> claims = new Dictionary<string, string>
            {
                ["tenantId"] = auth.TenantId ?? String.Empty,
                ["userId"] = auth.UserId ?? String.Empty,
                ["isAdmin"] = auth.IsAdmin ? "true" : "false",
                ["isTenantAdmin"] = auth.IsTenantAdmin ? "true" : "false"
            };
            if (conversationId != null) claims["conversationId"] = conversationId;
            if (employeeId != null) claims["employeeId"] = employeeId;
            using (JsonDocument doc = JsonDocument.Parse(argumentsJson))
            using (RpcCallContext.Push(new RpcCallContext(auth.UserId, claims)))
            {
                return await Gated[name](doc.RootElement.Clone()).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// A user identity in the default tenant.
        /// </summary>
        /// <param name="userId">User identifier.</param>
        /// <param name="tenantAdmin">Whether the user is a tenant admin.</param>
        /// <returns>The identity.</returns>
        public static AuthContext User(string userId, bool tenantAdmin = true)
        {
            return AuthContext.Authenticated(Constants.DefaultTenantId, userId, false, tenantAdmin, "Test");
        }

        /// <summary>
        /// Events of one type addressed to one user.
        /// </summary>
        /// <param name="userId">User.</param>
        /// <param name="eventType">Event type.</param>
        /// <returns>Matching events.</returns>
        public List<AskRecordedEvent> EventsFor(string userId, string eventType)
        {
            lock (Events) return Events.Where(e => e.UserId == userId && e.EventType == eventType).ToList();
        }

        /// <summary>
        /// Number of items that wait in a conversation's inbox.
        /// </summary>
        /// <param name="conversationId">Conversation id.</param>
        /// <returns>The count.</returns>
        public async Task<int> PendingAsync(string conversationId)
        {
            return (await Db.Driver.EmployeeInbox.EnumeratePendingAsync(conversationId, 100).ConfigureAwait(false)).Count;
        }

        /// <summary>
        /// Every tool call of a message, read from the paged enumeration in the order they were made.
        /// </summary>
        /// <param name="owner">Thread owner.</param>
        /// <param name="message">Message.</param>
        /// <returns>Tool calls.</returns>
        public async Task<List<ConversationToolCall>> ToolCallsAsync(AuthContext owner, ConversationMessage message)
        {
            List<ConversationToolCall> all = new List<ConversationToolCall>();
            int pageNumber = 1;
            while (true)
            {
                ConversationToolCallQuery query = new ConversationToolCallQuery { MessageId = message.Id, Skip = (pageNumber - 1) * 1000, MaxResults = 1000, Order = EnumerationOrderEnum.CreatedAscending };
                EnumerationResult<ConversationToolCall>? page = await Threads.EnumerateToolCallsAsync(owner, message.ConversationId, query).ConfigureAwait(false);
                if (page == null || page.Objects.Count == 0) break;
                all.AddRange(page.Objects);
                if (page.ContinuationToken == null) break;
                pageNumber++;
            }

            return all;
        }

        /// <summary>
        /// Wait until a condition holds or a timeout elapses.
        /// </summary>
        /// <param name="condition">Condition.</param>
        /// <param name="timeoutMs">Timeout in milliseconds.</param>
        /// <returns>True when the condition held.</returns>
        public static async Task<bool> WaitUntilAsync(Func<Task<bool>> condition, int timeoutMs = 5000)
        {
            MonotonicDeadline deadline = MonotonicDeadline.After(TimeSpan.FromMilliseconds(timeoutMs));
            while (!deadline.Passed)
            {
                if (await condition().ConfigureAwait(false)) return true;
                await Task.Delay(25).ConfigureAwait(false);
            }

            return await condition().ConfigureAwait(false);
        }

        private static SyslogLogging.LoggingModule CreateLogging()
        {
            SyslogLogging.LoggingModule logging = new SyslogLogging.LoggingModule();
            logging.Settings.EnableConsole = false;
            return logging;
        }

        /// <summary>
        /// Dispose the database.
        /// </summary>
        public void Dispose()
        {
            Db.Dispose();
        }
    }
}
