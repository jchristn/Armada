namespace Armada.Server.Ask
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Hiring;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Server.Mcp;
    using Armada.Server.Mcp.Tools;
    using SyslogLogging;
    using Voltaic.Core;

    /// <summary>
    /// The Ask Armada approval gate and action executor.
    /// <para>
    /// Every MCP tool handler is registered through <see cref="WrapTool"/>, which keeps the original handler in a
    /// registry and returns a gated handler. A call of a run (AG-2.14) is put to <see cref="AuthorityService"/>: what the
    /// authority of its executive covers runs at once as that executive, what it does not cover is not executed and becomes a
    /// proposal for the people who may approve it, and what no approval covers is refused. An employee that directs nobody gets
    /// the refusal and makes no proposal. Calls of people and their tokens run unchanged.
    /// </para>
    /// <para>
    /// Approved proposals and quick actions execute in-process by invoking the same registered handler under an ambient
    /// caller context for the approving user, so validation and tenant scoping are exactly those of a direct MCP call.
    /// Results post an ActionResult message and start tracking the work the action created.
    /// </para>
    /// </summary>
    /// <remarks>Thread safety: the registry is a concurrent dictionary; decisions use compare-and-set transitions so a
    /// proposal executes at most once even under concurrent approvals.</remarks>
    public class AskActionService
    {
        #region Public-Members

        /// <summary>
        /// Text returned to the captain when its call became a proposal. {0} is the proposal id.
        /// </summary>
        public const string ProposedResultFormat = "Proposed as {0} and waiting for the user's approval in this conversation. Do not retry; tell the user what you proposed.";

        /// <summary>
        /// Text returned to a mission or an unattended turn when its call became a proposal. {0} is the proposal id.
        /// </summary>
        public const string ProposedOutsideFormat = "Proposed as {0}. A person has to approve it. Do not retry. Your work is kept, and you go on when it is answered.";

        /// <summary>
        /// Text returned to a run that asks to land work whose landing waits for approval already. {0} is the id of the proposal
        /// that waits.
        /// </summary>
        public const string LandingWaitsFormat = "Proposed as {0} already, before this call, and waiting for the person's approval. Nothing new was proposed. No retry or polling is needed: the work lands when the person approves it.";

        /// <summary>
        /// Text returned instead of <see cref="LandingWaitsFormat"/> to a run that may not read the proposal that waits.
        /// </summary>
        public const string LandingWaitsText = "This landing is already waiting for approval. No retry or polling is needed.";

        /// <summary>
        /// Text returned to a run whose proposal a standing approval approved at once. {0} is the proposal id, {1} the standing
        /// approval id.
        /// </summary>
        public const string StandingApprovedFormat = "Proposed as {0} and approved at once by the standing approval {1}, in the name of the person who turned it on, so it ran. Do not retry.";

        /// <summary>
        /// Answers proposals.
        /// </summary>
        public ProposalDecisions Decisions { get; }

        /// <summary>
        /// The conversations the actions are filed in.
        /// </summary>
        public ConversationService Conversations => _Conversations;

        /// <summary>
        /// Decides what a run may do by itself.
        /// </summary>
        /// <exception cref="ArgumentNullException">Thrown when set to null.</exception>
        public AuthorityService Authority
        {
            get => _Authority;
            set
            {
                _Authority = value ?? throw new ArgumentNullException(nameof(Authority));
                _Rules = new ProposalRules(_Database, value);
                Decisions.UseAuthority(value);
            }
        }

        /// <summary>
        /// The arguments each tool takes, so that a place is read only from an argument the tool reads too. Null checks none.
        /// </summary>
        public McpToolCallAdapter? Arguments { get; set; } = null;

        /// <summary>
        /// Called after work is linked to a conversation (new or refreshed tracked item), so the work tracker can snapshot it.
        /// </summary>
        public Func<TrackedWork, Task>? OnWorkLinked { get; set; } = null;

        /// <summary>
        /// Black box service used to link the cards of missions a conversation mentions. Null links none.
        /// </summary>
        public IBlackBoxService? BlackBox { get; set; } = null;

        /// <summary>
        /// Maximum characters of a tool result stored on a proposal. Default 65536, minimum 1024, maximum 1048576.
        /// </summary>
        public int MaxResultChars
        {
            get => _MaxResultChars;
            set => _MaxResultChars = value < 1024 ? 1024 : (value > 1048576 ? 1048576 : value);
        }

        /// <summary>
        /// Names of every registered tool.
        /// </summary>
        public IReadOnlyCollection<string> ToolNames => _Handlers.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList();

        #endregion

        #region Private-Members

        private readonly string _Header = "[AskActionService] ";
        private static readonly JsonSerializerOptions _DescribeJsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        private readonly DatabaseDriver _Database;
        private readonly ConversationService _Conversations;
        private readonly LoggingModule _Logging;
        private readonly ConcurrentDictionary<string, Func<JsonElement?, Task<object>>> _Handlers = new ConcurrentDictionary<string, Func<JsonElement?, Task<object>>>(StringComparer.Ordinal);
        private int _MaxResultChars = 65536;
        private AuthorityService _Authority;
        private ProposalRules _Rules;

        // Tools whose approval in Ask is the user's confirmation: the approved proposal runs the dry run, then confirms it
        // with the dry run's token (MISSION_BLACKBOX_PLAN.md section 9 and 10.3).
        private static readonly HashSet<string> _DryRunThenConfirmTools = new HashSet<string>(StringComparer.Ordinal)
        {
            "run_blackbox_recovery",
            "apply_blackbox_recommendation"
        };

        private static readonly JsonSerializerOptions _ResultJson = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        };

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="conversations">Conversation service.</param>
        /// <param name="settings">Application settings.</param>
        /// <param name="logging">Logging module.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public AskActionService(DatabaseDriver database, ConversationService conversations, ArmadaSettings settings, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Conversations = conversations ?? throw new ArgumentNullException(nameof(conversations));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Authority = new AuthorityService(database) { LineagePeople = new RecordedLineagePeople(database), Settings = settings ?? throw new ArgumentNullException(nameof(settings)) };
            _Rules = new ProposalRules(database, _Authority);
            Decisions = new ProposalDecisions(this, database, conversations, _Authority, logging);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register an MCP tool handler and return the gated handler to expose on the MCP server.
        /// </summary>
        /// <param name="name">Tool name.</param>
        /// <param name="handler">The tool's handler.</param>
        /// <returns>The gated handler.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public Func<JsonElement?, Task<object>> WrapTool(string name, Func<JsonElement?, Task<object>> handler)
        {
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            _Handlers[name] = handler;
            return (JsonElement? args) => HandleCallAsync(name, args, handler);
        }

        /// <summary>
        /// Whether a tool is registered.
        /// </summary>
        /// <param name="name">Tool name.</param>
        /// <returns>True when registered.</returns>
        public bool HasTool(string? name)
        {
            return !String.IsNullOrEmpty(name) && _Handlers.ContainsKey(name!);
        }

        /// <summary>
        /// Execute a registered tool in-process through its MCP handler, as the given caller (same validation and tenant
        /// scoping as a direct MCP call by that caller). The call is never gated.
        /// </summary>
        /// <param name="toolName">Tool name.</param>
        /// <param name="argumentsJson">Arguments as a JSON object text, or null.</param>
        /// <param name="caller">Caller identity.</param>
        /// <param name="lineageId">Lineage the call belongs to, so that work it starts joins it, or null.</param>
        /// <returns>The outcome.</returns>
        /// <exception cref="ArgumentException">Thrown when the tool is not registered or the arguments are not a JSON object.</exception>
        public async Task<AskExecutionOutcome> ExecuteAsync(string toolName, string? argumentsJson, AuthContext caller, string? lineageId = null)
        {
            if (caller == null) throw new ArgumentNullException(nameof(caller));
            if (!_Handlers.TryGetValue(toolName ?? String.Empty, out Func<JsonElement?, Task<object>>? handler))
                throw new ArgumentException("Unknown tool: " + toolName, nameof(toolName));

            JsonElement? args = ParseArguments(argumentsJson);
            // Approved over MCP when a call is in progress, and on REST or inside the Admiral otherwise.
            Dictionary<string, string> claims = McpCallerClaims.ForApprover(caller, lineageId);

            using (RpcCallContext.Push(new RpcCallContext(caller.UserId, claims)))
            {
                return await InvokeAsync(handler, args).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Run a quick action in one of the caller's conversations. The form submission is the confirmation, so the action is
        /// recorded as a proposal already approved by the caller (source QuickAction) and executes immediately through
        /// the tool's MCP handler; the outcome is posted as an ActionResult message and created work is tracked.
        /// </summary>
        /// <param name="auth">Caller.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="request">Tool name and arguments.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The decision: 200 with the executed (or failed) proposal, or the Pending proposal when the request has
        /// Propose set; 400 for an unknown tool; 404 when the conversation is not found.</returns>
        public async Task<AskProposalDecision> SubmitQuickActionAsync(AuthContext auth, string conversationId, ConversationActionRequest? request, CancellationToken token = default)
        {
            Conversation? conversation = await _Conversations.GetConversationAsync(auth, conversationId, token).ConfigureAwait(false);
            if (conversation == null) return new AskProposalDecision(null, 404, "Conversation not found");
            if (request == null || String.IsNullOrWhiteSpace(request.ToolName)) return new AskProposalDecision(null, 400, "ToolName is required");
            CollectionBounds.Validate(request);

            string tool = AskToolPolicy.NormalizeToolName(request.ToolName);
            if (!HasTool(tool)) return new AskProposalDecision(null, 400, "Unknown tool: " + tool);
            string? relayRefusal = auth.IsRelayed && !request.Propose ? RelayedTrafficGuard.RefuseCommand(tool) : null;
            if (relayRefusal != null) return new AskProposalDecision(null, 403, relayRefusal);

            JsonObject? toolArguments = ConversationActionCatalog.ToolArguments(tool, request.Arguments);
            string argumentsText = toolArguments != null ? toolArguments.ToJsonString() : "{}";
            Proposal proposal = new Proposal();
            proposal.ToolName = tool;
            proposal.ArgumentsText = argumentsText;
            proposal.SummaryText = await DescribeAsync(conversation.TenantId, tool, argumentsText, token).ConfigureAwait(false);
            proposal.Source = ProposalSourceEnum.QuickAction;

            if (request.Propose)
            {
                // Proposed from a card button (Fix it, Apply): wait for the user's approval like a captain proposal.
                proposal.Status = ProposalStatusEnum.Pending;
                proposal = await _Conversations.CreateProposalAsync(conversation, proposal, true, token).ConfigureAwait(false);
                _Logging.Info(_Header + "conversation " + conversation.Id + ": " + tool + " proposed from a card as " + proposal.Id);
                return new AskProposalDecision(proposal, 200, null);
            }

            // A form that runs or stores a command on a host asks for the password first, before anything is recorded (O-26).
            proposal.TenantId = conversation.TenantId;
            ActRefusal? hostCommand = await HostCommandRule.CheckApprovalAsync(_Database, auth, proposal, _Authority.Settings?.HostedMode == true, token).ConfigureAwait(false);
            if (hostCommand != null) return new AskProposalDecision(null, 403, hostCommand.Message) { Code = hostCommand.Code };

            proposal.Status = ProposalStatusEnum.Approved;
            proposal.DecidedByUserId = auth.UserId;
            proposal.DecidedUtc = DateTime.UtcNow;
            proposal = await _Conversations.CreateProposalAsync(conversation, proposal, false, token).ConfigureAwait(false);

            proposal = await ExecuteProposalAsync(conversation, proposal, auth, token).ConfigureAwait(false);
            return new AskProposalDecision(proposal, 200, null);
        }

        /// <summary>
        /// Approve a pending proposal of a conversation and execute it through the tool's MCP handler.
        /// </summary>
        /// <param name="auth">Caller, one of the people who may approve it.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="proposalId">Proposal identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The decision of <see cref="ProposalDecisions"/>.</returns>
        public Task<AskProposalDecision> ApproveAsync(AuthContext auth, string conversationId, string proposalId, CancellationToken token = default)
        {
            return Decisions.ApproveAsync(auth, conversationId ?? String.Empty, proposalId, null, null, token);
        }

        /// <summary>
        /// Deny a pending proposal of a conversation (it never executes).
        /// </summary>
        /// <param name="auth">Caller, one of the people who may answer it.</param>
        /// <param name="conversationId">Conversation identifier.</param>
        /// <param name="proposalId">Proposal identifier.</param>
        /// <param name="reason">Why, for the executive to read, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The decision of <see cref="ProposalDecisions"/>.</returns>
        public Task<AskProposalDecision> DenyAsync(AuthContext auth, string conversationId, string proposalId, string? reason = null, CancellationToken token = default)
        {
            return Decisions.DenyAsync(auth, conversationId ?? String.Empty, proposalId, reason, token);
        }

        /// <summary>
        /// Link the black box cards of the missions a conversation message mentions (plan 10.3): each mentioned mission
        /// whose current black box entry the conversation's owner can see gets a BlackBox card, once. Errors are logged, never
        /// thrown.
        /// </summary>
        /// <param name="conversation">Conversation.</param>
        /// <param name="text">Message text.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of cards linked.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="conversation"/> is null.</exception>
        public async Task<int> LinkMentionedBlackBoxesAsync(Conversation conversation, string? text, CancellationToken token = default)
        {
            if (conversation == null) throw new ArgumentNullException(nameof(conversation));
            IBlackBoxService? service = BlackBox;
            if (service == null) return 0;
            List<string> missionIds = AskWorkLinker.MentionedMissionIds(text);
            if (missionIds.Count < 1) return 0;

            int linked = 0;
            try
            {
                AuthContext? owner = await _Conversations.ReadOwnerContextAsync(conversation, token).ConfigureAwait(false);
                if (owner == null) return 0;
                foreach (string missionId in missionIds)
                {
                    BlackBoxEntry entry;
                    try
                    {
                        entry = await service.GetMissionEntryAsync(owner, missionId, false, token).ConfigureAwait(false);
                    }
                    catch (BlackBoxException)
                    {
                        // No entry, or one the owner cannot see: nothing to link.
                        continue;
                    }

                    AskWorkLink link = new AskWorkLink(TrackedEntityTypeEnum.BlackBox, entry.Id, false);
                    string title = String.IsNullOrWhiteSpace(entry.MissionTitle) ? String.Empty : " (\"" + entry.MissionTitle + "\")";
                    if (await LinkCardAsync(conversation, link, "Black box of mission " + missionId + title + ".", token).ConfigureAwait(false)) linked++;
                }
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "black box links for conversation " + conversation.Id + " failed: " + ex.Message);
            }

            return linked;
        }

        /// <summary>
        /// One-line human description of a tool call, used as the proposal summary.
        /// </summary>
        /// <param name="toolName">Tool name.</param>
        /// <param name="argumentsJson">Arguments JSON text.</param>
        /// <returns>The description.</returns>
        public static string Describe(string toolName, string? argumentsJson)
        {
            return Describe(toolName, argumentsJson, null);
        }

        /// <summary>
        /// One-line human description of a tool call, used as the proposal summary, with vessel ids shown as vessel
        /// names where the lookup knows them.
        /// </summary>
        /// <param name="toolName">Tool name.</param>
        /// <param name="argumentsJson">Arguments JSON text.</param>
        /// <param name="vesselNames">Vessel id to name lookup, or null to show ids.</param>
        /// <returns>The description.</returns>
        public static string Describe(string toolName, string? argumentsJson, IReadOnlyDictionary<string, string>? vesselNames)
        {
            JsonObject? args = null;
            try { args = String.IsNullOrWhiteSpace(argumentsJson) ? null : JsonNode.Parse(argumentsJson) as JsonObject; }
            catch (JsonException) { args = null; }

            string Str(string key)
            {
                if (args == null) return String.Empty;
                JsonNode? node = args.FirstOrDefault(kvp => String.Equals(kvp.Key, key, StringComparison.OrdinalIgnoreCase)).Value;
                return node is JsonValue value ? value.ToString() : String.Empty;
            }

            int Count(string key)
            {
                if (args == null) return 0;
                JsonNode? node = args.FirstOrDefault(kvp => String.Equals(kvp.Key, key, StringComparison.OrdinalIgnoreCase)).Value;
                return node is JsonArray array ? array.Count : 0;
            }

            string Vessel(string key)
            {
                string id = Str(key);
                if (id.Length > 0 && vesselNames != null && vesselNames.TryGetValue(id, out string? name) && !String.IsNullOrWhiteSpace(name)) return name;
                return id;
            }

            string BlackBoxTarget()
            {
                if (Str("entryId").Length > 0) return "entry " + Str("entryId");
                if (Str("missionId").Length > 0) return "mission " + Str("missionId");
                if (Str("voyageId").Length > 0) return "voyage " + Str("voyageId");
                return "the entry";
            }

            string List(string key)
            {
                if (args == null) return String.Empty;
                JsonNode? node = args.FirstOrDefault(kvp => String.Equals(kvp.Key, key, StringComparison.OrdinalIgnoreCase)).Value;
                return node is JsonArray array ? String.Join(" ", array.Where(i => i != null).Select(i => i!.ToString())) : String.Empty;
            }

            // A tool server decides what its runs can reach, so the proposal shows how it is reached, where, and its class.
            string ToolServer(string act)
            {
                string endpoint = Str("url").Length > 0 ? Str("url") : (Str("command") + " " + List("arguments")).Trim();
                string name = Str("name").Length > 0 ? Str("name") : Str("toolServerId");
                return act + " tool server \"" + name + "\""
                    + (endpoint.Length > 0 ? ": " + endpoint : String.Empty)
                    + (List("hosts").Length > 0 ? ", on " + List("hosts") : (act == "Register" ? ", on admiral" : String.Empty))
                    + (Str("effectClass").Length > 0 ? ", effect class " + Str("effectClass") : String.Empty);
            }

            string tool = AskToolPolicy.NormalizeToolName(toolName);
            switch (tool)
            {
                case Armada.Core.Services.Chat.ChatVoice.Tool:
                    string said = Str("text");
                    return "Post to the channel " + Str("channel") + ": \"" + (said.Length > 2000 ? said.Substring(0, 2000) + "..." : said) + "\"";
                case "post_outward":
                    string post = Str("text");
                    return "Post to " + Str("kind") + " " + Str("target") + " of vessel " + Vessel("vesselId") + ", where outsiders read: \"" + (post.Length > 2000 ? post.Substring(0, 2000) + "..." : post) + "\"";
                case "open_dependent_updates":
                    return "Open updates in the repositories that use release " + Str("releaseId") + (List("packages").Length > 0 ? " (" + List("packages") + ")" : String.Empty);
                case "start_release_workflow":
                    return "Publish release " + Str("releaseId") + " of vessel " + Vessel("vesselId") + " through its workflow";
                case "register_tool_server":
                    return ToolServer("Register");
                case "update_tool_server":
                    return ToolServer("Change");
                case "remove_tool_server":
                    return "Remove tool server " + Str("toolServerId") + " and every grant of it";
                case "grant_tool_server":
                    return "Grant tool server " + Str("toolServerId") + " to employee " + Str("employeeId");
                case "revoke_tool_server_grant":
                    return "Revoke tool server " + Str("toolServerId") + " from employee " + Str("employeeId");
                case "hire_employee":
                    return "Hire " + Str("name") + (Str("title").Length > 0 && !String.Equals(Str("title"), Str("name"), StringComparison.OrdinalIgnoreCase) ? " as " + Str("title") : String.Empty);
                case "create_release":
                    return "Draft release \"" + Str("title") + "\"" + (Str("vesselId").Length > 0 ? " of vessel " + Vessel("vesselId") : String.Empty);
                case "dispatch":
                    return "Dispatch voyage \"" + Str("title") + "\"" + (Str("vesselId").Length > 0 ? " to vessel " + Vessel("vesselId") : String.Empty) + " with " + Count("missions") + " mission(s)";
                case "scaffold_vessel":
                    return "Create the " + (Str("visibility").Length > 0 ? Str("visibility").ToLowerInvariant() : "private") + " repository " + Str("account") + "/" + Str("name")
                        + (Str("template").Length > 0 ? " from template " + Str("template") : String.Empty) + " and register it as a vessel in fleet " + Str("fleetId");
                case "cancel_voyage":
                    return "Cancel voyage " + Str("voyageId");
                case "cancel_mission":
                    return "Cancel mission " + Str("missionId");
                case "restart_mission":
                    return "Restart mission " + Str("missionId");
                case "create_mission":
                    return "Create mission \"" + Str("title") + "\"" + (Str("vesselId").Length > 0 ? " on vessel " + Vessel("vesselId") : String.Empty);
                case "run_fleet_action":
                    return "Run fleet action " + (Str("actionId").Length > 0 ? Str("actionId") : "\"" + Str("name") + "\"") + " on " + Count("vesselIds") + " vessel(s)";
                case "cancel_fleet_action_run":
                    return "Cancel fleet action run " + Str("runId");
                case "evaluate_vessel_health":
                    return "Evaluate vessel health" + (Count("vesselIds") > 0 ? " for " + Count("vesselIds") + " vessel(s)" : (Str("fleetId").Length > 0 ? " for fleet " + Str("fleetId") : " for every vessel"));
                case "discover_vessels":
                    return "Discover repositories under " + (Count("roots") + Count("directories")) + " path(s)";
                case "import_vessels":
                    return "Import repositories from batch " + Str("batchId");
                case "status":
                    return "Show Armada status";
                case "get_blackbox":
                    return "Show the black box of " + BlackBoxTarget();
                case "run_blackbox_recovery":
                    return "Run recovery path " + Str("pathId") + " from the black box of " + BlackBoxTarget()
                        + (String.Equals(Str("dryRun"), "true", StringComparison.OrdinalIgnoreCase) ? " (dry run only)" : " (dry run, then confirm)")
                        + (String.Equals(Str("acknowledgeDataLoss"), "true", StringComparison.OrdinalIgnoreCase) ? "; this path risks data loss" : String.Empty);
                case "apply_blackbox_recommendation":
                    return "Apply recommendation " + Str("recommendationId") + " from the black box of " + BlackBoxTarget()
                        + (String.Equals(Str("dryRun"), "true", StringComparison.OrdinalIgnoreCase) ? " (dry run only)" : " (dry run, then apply)");
                case "resolve_blackbox":
                    return "Mark the black box of " + BlackBoxTarget() + " " + Str("resolution");
                case "annotate_blackbox":
                    string body = Str("body");
                    return "Add a note to the black box of " + BlackBoxTarget() + (body.Length > 0 ? ": \"" + (body.Length > 120 ? body.Substring(0, 120) + "..." : body) + "\"" : String.Empty);
            }

            StringBuilder builder = new StringBuilder("Run " + tool);
            if (args != null && args.Count > 0)
            {
                List<string> parts = new List<string>();
                foreach (KeyValuePair<string, JsonNode?> kvp in args)
                {
                    string value = kvp.Value is JsonValue v ? v.ToString() : (kvp.Value is JsonArray a ? "[" + a.Count + " item(s)]" : "{...}");
                    if (value.Length > 40) value = value.Substring(0, 40) + "...";
                    parts.Add(kvp.Key + "=" + value);
                }

                builder.Append(" (" + String.Join(", ", parts) + ")");
            }

            string text = builder.ToString();
            return text.Length > 300 ? text.Substring(0, 300) + "..." : text;
        }

        #endregion

        #region Private-Methods

        /// <summary>
        /// Describe a tool call with the vessel it targets shown by name (looked up in the tenant).
        /// </summary>
        private async Task<string> DescribeAsync(string? tenantId, string toolName, string argumentsText, CancellationToken token = default)
        {
            Dictionary<string, string> vesselNames = new Dictionary<string, string>(StringComparer.Ordinal);
            try
            {
                VesselReferenceArgs? reference = JsonSerializer.Deserialize<VesselReferenceArgs>(argumentsText, _DescribeJsonOptions);
                string? vesselId = reference?.VesselId;
                if (!String.IsNullOrWhiteSpace(vesselId) && !String.IsNullOrEmpty(tenantId))
                {
                    Vessel? vessel = await _Database.Vessels.ReadAsync(tenantId, vesselId!, token).ConfigureAwait(false);
                    if (vessel != null) vesselNames[vesselId!] = vessel.Name;
                }
            }
            catch (JsonException)
            {
                // Unparseable arguments: describe with ids.
            }

            return Describe(toolName, argumentsText, vesselNames);
        }

        private async Task<object> HandleCallAsync(string name, JsonElement? args, Func<JsonElement?, Task<object>> handler)
        {
            AuthContext caller = McpToolHelpers.ResolveCallerContext();
            if (!CallerKinds.IsRun(caller)) return await handler(args).ConfigureAwait(false);

            Conversation? conversation = null;
            if (!String.IsNullOrEmpty(caller.ConversationId))
            {
                conversation = await _Conversations.ReadConversationInternalAsync(caller.ConversationId).ConfigureAwait(false);
                if (conversation == null
                    || !String.Equals(conversation.TenantId, caller.TenantId, StringComparison.Ordinal)
                    // A turn acts for one of its speakers, who in a shared conversation may not be its owner.
                    || (String.IsNullOrEmpty(caller.TurnId) && !String.Equals(conversation.UserId, caller.UserId, StringComparison.Ordinal)))
                {
                    return McpToolError.NotFound("The conversation for this session no longer exists.");
                }
            }

            if (AskToolPolicy.IsGateExempt(name)) return await handler(args).ConfigureAwait(false);
            if (conversation != null && AskToolPolicy.IsThreadForbidden(name))
                return McpToolError.Forbidden("Tool " + name + " cannot be used from a conversation; approvals, conversations, and CLI permission decisions, rules, and policies are for people.", AuthorityDecisionTable.PersonOnlyCode);
            // This runs in front of the handler that cleans its own arguments, and it stores and shows what it is given.
            args = McpDeliveredSecrets.Clean(args);
            VesselNameArgument vessel = await VesselNameArgument.ResolveAsync(_Database, caller, name, args, McpToolHelpers.CallToken).ConfigureAwait(false);
            if (vessel.Error != null) return vessel.Error;
            args = vessel.Args;
            string argumentsText = args.HasValue ? args.Value.GetRawText() : "{}";
            if (AskToolPolicy.IsReadOnly(name)) return await ReadAsync(conversation, name, args, argumentsText, handler).ConfigureAwait(false);

            AuthorityAct act = AuthorityAct.ForTool(name, argumentsText);
            act.NamesUndeclared = Arguments != null && Arguments.NamesUndeclared(name, args);
            AuthorityDecision decision = await _Authority.EvaluateAsync(caller, act, McpToolHelpers.CallToken).ConfigureAwait(false);

            // The check in front of the handler writes the refusal, with what is missing and who could approve it.
            if (decision.Outcome == AuthorityOutcomeEnum.Refused || decision.Outcome == AuthorityOutcomeEnum.NeedsApproval && conversation == null && !decision.Directs)
                return await handler(args).ConfigureAwait(false);
            if (decision.Outcome == AuthorityOutcomeEnum.NeedsApproval) return await ProposeAsync(caller, conversation, name, argumentsText, decision).ConfigureAwait(false);
            return conversation == null ? await handler(args).ConfigureAwait(false) : await ActAsync(conversation, name, args, argumentsText, handler).ConfigureAwait(false);
        }

        private async Task<object> ReadAsync(Conversation? conversation, string name, JsonElement? args, string argumentsText, Func<JsonElement?, Task<object>> handler)
        {
            object read = await handler(args).ConfigureAwait(false);
            if (conversation == null || !AskWorkLinker.LinkedReadTools().Contains(name) || read is McpToolError) return read;
            foreach (AskWorkLink link in AskWorkLinker.Resolve(name, argumentsText, Serialize(read)))
            {
                try { await LinkCardAsync(conversation, link, "Black box entry " + link.EntityId + ".", CancellationToken.None).ConfigureAwait(false); }
                catch (Exception ex) when (!(ex is OperationCanceledException)) { _Logging.Warn(_Header + "card link for " + name + " failed: " + ex.Message); }
            }

            return read;
        }

        // The executive acts by itself. The conversation shows that it did, and the act is recorded with the item that allowed it.
        private async Task<object> ActAsync(Conversation conversation, string name, JsonElement? args, string argumentsText, Func<JsonElement?, Task<object>> handler)
        {
            AskExecutionOutcome outcome = RunsDryRunThenConfirm(name, argumentsText)
                ? await DryRunThenConfirmAsync(argumentsText, a => InvokeAsync(handler, a)).ConfigureAwait(false)
                : await InvokeAsync(handler, args).ConfigureAwait(false);
            if (!outcome.Ok) return outcome.Result ?? new McpToolError(outcome.ErrorCode ?? McpToolErrorCodeEnum.Failed, outcome.ErrorText ?? "The tool failed.");

            string summary = await DescribeAsync(conversation.TenantId, name, argumentsText).ConfigureAwait(false);
            TrackedWork? primary = await LinkAsync(conversation, name, argumentsText, outcome.ResultText, name, CancellationToken.None).ConfigureAwait(false);
            await _Conversations.AppendMessageAsync(conversation, new ConversationMessage
            {
                Role = ConversationMessageRoleEnum.System,
                Kind = ConversationMessageKindEnum.ActionResult,
                ContentText = summary + ": done.",
                TrackedWorkId = primary?.Id
            }, true, null, CancellationToken.None).ConfigureAwait(false);
            return outcome.Result!;
        }

        private async Task<object> ProposeAsync(AuthContext caller, Conversation? conversation, string name, string argumentsText, AuthorityDecision decision)
        {
            Proposal proposal = new Proposal
            {
                TenantId = caller.TenantId,
                UserId = caller.UserId,
                ToolName = name,
                ArgumentsText = argumentsText,
                SummaryText = await DescribeAsync(caller.TenantId, name, argumentsText).ConfigureAwait(false),
                Source = ProposalSourceEnum.Captain,
                Status = ProposalStatusEnum.Pending,
                EmployeeId = caller.EmployeeId,
                TurnId = caller.TurnId,
                LineageId = caller.LineageId,
                MissionId = caller.MissionId,
                Reason = decision.Reason,
                MissingKind = decision.MissingKind
            };
            if (proposal.MissionId != null)
            {
                Mission? mission = await _Database.Missions.ReadAsync(proposal.MissionId).ConfigureAwait(false);
                proposal.EmployeeId ??= mission?.EmployeeId;
                proposal.LineageId ??= mission?.LineageId;
                proposal.UserId ??= mission?.UserId;
            }

            proposal.ExecutiveId = await _Rules.FindExecutiveAsync(proposal.TenantId!, proposal.EmployeeId).ConfigureAwait(false);
            await _Rules.SetBasisAsync(proposal).ConfigureAwait(false);
            if (String.Equals(name, HeldLandingDenials.LandingToolName, StringComparison.Ordinal) && !String.IsNullOrEmpty(proposal.BasisReference))
            {
                // One landing is asked about once, also when Armada or another run asks at the same moment.
                using IDisposable gate = await PendingLandingApprovals.EnterAsync(proposal.BasisReference).ConfigureAwait(false);
                string? waits = await FindWaitingLandingAsync(caller, conversation, proposal.BasisReference).ConfigureAwait(false);
                if (waits != null) return waits;
                proposal = await _Conversations.CreateProposalAsync(conversation, proposal, true).ConfigureAwait(false);
            }
            else
            {
                proposal = await _Conversations.CreateProposalAsync(conversation, proposal, true).ConfigureAwait(false);
            }

            AgentActScope.Proposed(proposal.Id);
            _Logging.Info(_Header + (conversation != null ? "conversation " + conversation.Id : "run " + (proposal.MissionId ?? proposal.TurnId)) + ": " + name + " proposed as " + proposal.Id);

            // A person's standing approval of commands on hosts answers it at once, in that person's name.
            Proposal? approved = await Decisions.AutoApproveAsync(caller, proposal).ConfigureAwait(false);
            if (approved != null)
            {
                return approved.Status == ProposalStatusEnum.Executed
                    ? String.Format(StandingApprovedFormat, approved.Id, approved.StandingApprovalId) + " Result: " + approved.ResultText
                    : String.Format(StandingApprovedFormat, approved.Id, approved.StandingApprovalId) + " It failed: " + (approved.ErrorText ?? approved.ResultText);
            }

            string text = String.Format(conversation != null ? ProposedResultFormat : ProposedOutsideFormat, proposal.Id);
            if (decision.Reason == AuthorityReasonEnum.PersonBehindCannot) text += await NameApproversAsync(conversation, proposal).ConfigureAwait(false);
            IProposalParking? parking = Decisions.Parking;
            if (conversation == null && proposal.MissionId != null && parking != null) _ = Task.Run(() => ParkAsync(parking, proposal));
            return text;
        }

        // What to tell a run whose landing somebody was asked about already, or null when nobody was. A mission in another tenant
        // is looked at too: its answer names nothing.
        private async Task<string?> FindWaitingLandingAsync(AuthContext caller, Conversation? conversation, string missionId)
        {
            Mission? mission = await _Database.Missions.ReadAsync(missionId).ConfigureAwait(false);
            if (mission == null) return null;
            List<Proposal> waiting = await PendingLandingApprovals.FindAsync(_Database, mission).ConfigureAwait(false);
            if (waiting.Count == 0) return null;
            foreach (Proposal proposal in waiting)
            {
                if (!await MayReadAsync(caller, conversation, proposal).ConfigureAwait(false)) continue;
                AgentActScope.Proposed(proposal.Id);
                return String.Format(LandingWaitsFormat, proposal.Id);
            }

            AgentActScope.Proposed(null);
            return LandingWaitsText;
        }

        // A run reads the proposals of its conversation and of the conversations its person may read. One outside any conversation is
        // read by the employee it is of and by the person it is for.
        private async Task<bool> MayReadAsync(AuthContext caller, Conversation? conversation, Proposal proposal)
        {
            if (!String.Equals(caller.TenantId, proposal.TenantId, StringComparison.Ordinal)) return false;
            if (proposal.ConversationId.Length > 0)
            {
                if (String.Equals(conversation?.Id, proposal.ConversationId, StringComparison.Ordinal)) return true;
                return !String.IsNullOrEmpty(caller.UserId) && await _Conversations.GetForPostingAsync(caller, proposal.ConversationId).ConfigureAwait(false) != null;
            }

            string? employeeId = caller.EmployeeId ?? conversation?.EmployeeId;
            if (employeeId != null && (String.Equals(employeeId, proposal.EmployeeId, StringComparison.Ordinal) || String.Equals(employeeId, proposal.ExecutiveId, StringComparison.Ordinal))) return true;
            return !String.IsNullOrEmpty(caller.UserId) && String.Equals(caller.UserId, proposal.UserId, StringComparison.Ordinal);
        }

        // The person who asked lacks the right, so the conversation says who has it (WaitingForApprover).
        private async Task<string> NameApproversAsync(Conversation? conversation, Proposal proposal)
        {
            List<AuthorityApprover> approvers = await _Rules.ListApproversAsync(proposal).ConfigureAwait(false);
            string names = approvers.Count == 0 ? "a tenant admin" : String.Join(", ", approvers.Take(5).Select(a => a.Name));
            string waits = "The person who asked cannot do this themselves. It waits for an approver: " + names + ".";
            if (conversation != null)
            {
                await _Conversations.AppendMessageAsync(conversation, new ConversationMessage
                {
                    Role = ConversationMessageRoleEnum.System,
                    Kind = ConversationMessageKindEnum.Text,
                    ContentText = waits
                }, false, null, CancellationToken.None).ConfigureAwait(false);
            }

            return " " + waits;
        }

        private async Task ParkAsync(IProposalParking parking, Proposal proposal)
        {
            try { await parking.ParkAsync(proposal).ConfigureAwait(false); }
            catch (Exception ex) { _Logging.Warn(_Header + "could not park mission " + proposal.MissionId + " on " + proposal.Id + ": " + ex.Message); }
        }

        // A hire that names no manager is for the employee that asked. Run as the person who approved it, it would report to nobody.
        private static string ArgumentsOf(Proposal proposal)
        {
            bool chat = String.Equals(proposal.ToolName, Armada.Core.Services.Chat.ChatVoice.Tool, StringComparison.Ordinal);
            if ((!chat && !String.Equals(proposal.ToolName, HiringService.Tool, StringComparison.Ordinal)) || String.IsNullOrEmpty(proposal.EmployeeId)) return proposal.ArgumentsText;
            if (JsonNode.Parse(proposal.ArgumentsText) is not JsonObject args) return proposal.ArgumentsText;
            KeyValuePair<string, JsonNode?> named = args.FirstOrDefault(a => String.Equals(a.Key, "parentEmployeeId", StringComparison.OrdinalIgnoreCase));
            if (!String.IsNullOrWhiteSpace(named.Value?.ToString())) return proposal.ArgumentsText;
            if (named.Key != null) args.Remove(named.Key);
            args["parentEmployeeId"] = proposal.EmployeeId;
            return args.ToJsonString();
        }

        internal async Task<Proposal> ExecuteProposalAsync(Conversation? conversation, Proposal proposal, AuthContext caller, CancellationToken token)
        {
            AskExecutionOutcome outcome;
            try
            {
                outcome = RunsDryRunThenConfirm(proposal.ToolName, proposal.ArgumentsText)
                    ? await DryRunThenConfirmAsync(proposal.ArgumentsText, a => ExecuteAsync(proposal.ToolName, ArgumentsText(a), caller, proposal.LineageId)).ConfigureAwait(false)
                    : await ExecuteAsync(proposal.ToolName, ArgumentsOf(proposal), caller, proposal.LineageId).ConfigureAwait(false);
            }
            catch (ArgumentException ex)
            {
                outcome = new AskExecutionOutcome { Ok = false, ErrorText = UserFacingExceptionMessage.For(ex) };
            }

            return await RecordOutcomeAsync(conversation, proposal, outcome, token).ConfigureAwait(false);
        }

        internal async Task<Proposal> RecordOutcomeAsync(Conversation? conversation, Proposal proposal, AskExecutionOutcome outcome, CancellationToken token)
        {
            proposal.Status = outcome.Ok ? ProposalStatusEnum.Executed : ProposalStatusEnum.Failed;
            proposal.ResultText = outcome.ResultText;
            proposal.ErrorText = outcome.ErrorText;
            proposal.ExecutedUtc = DateTime.UtcNow;
            proposal = await _Conversations.SaveProposalAsync(conversation, proposal, token).ConfigureAwait(false);

            if (conversation == null) return proposal;

            // Link the work the action created (or refresh the work it affected).
            TrackedWork? primary = null;
            if (outcome.Ok) primary = await LinkAsync(conversation, proposal.ToolName, proposal.ArgumentsText, proposal.ResultText, proposal.Id, token).ConfigureAwait(false);
            if (primary != null && primary.EntityType == TrackedEntityTypeEnum.Voyage)
                await MarkVoyageSourceAsync(primary.EntityId, conversation.Id, proposal.MessageId, token).ConfigureAwait(false);

            ConversationMessage result = new ConversationMessage();
            result.Role = ConversationMessageRoleEnum.System;
            result.Kind = outcome.Ok ? ConversationMessageKindEnum.ActionResult : ConversationMessageKindEnum.Error;
            result.ContentText = outcome.Ok
                ? (proposal.SummaryText + ": done.")
                : (proposal.SummaryText + ": failed. " + (outcome.ErrorText ?? String.Empty)).Trim();
            if (!outcome.Ok && outcome.ErrorCode == McpToolErrorCodeEnum.NotFound && String.Equals(proposal.ToolName, "get_blackbox", StringComparison.Ordinal))
                result.ContentText += " The mission has no black box entry; ask the captain for the mission's FailureReason (mission_status) instead.";
            result.ProposalId = proposal.Id;
            result.TrackedWorkId = primary?.Id;
            await _Conversations.AppendMessageAsync(conversation, result, true, null, token).ConfigureAwait(false);
            return proposal;
        }

        // A voyage dispatched from a conversation names the conversation and the message that proposed it (AG-3.13).
        private async Task MarkVoyageSourceAsync(string voyageId, string conversationId, string? messageId, CancellationToken token)
        {
            try
            {
                Voyage? voyage = await _Database.Voyages.ReadAsync(voyageId, token).ConfigureAwait(false);
                if (voyage == null || voyage.SourceConversationId != null) return;
                voyage.SourceConversationId = conversationId;
                voyage.SourceMessageId = messageId;
                await _Database.Voyages.UpdateAsync(voyage, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not record conversation " + conversationId + " as the source of voyage " + voyageId + ": " + ex.Message);
            }
        }

        private async Task<TrackedWork?> LinkAsync(Conversation conversation, string toolName, string? argumentsText, string? resultText, string context, CancellationToken token)
        {
            TrackedWork? primary = null;
            foreach (AskWorkLink link in AskWorkLinker.Resolve(toolName, argumentsText, resultText))
            {
                try
                {
                    TrackedWork? work = link.RefreshOnly
                        ? await _Conversations.FindTrackedWorkAsync(conversation, link, token).ConfigureAwait(false)
                        : await _Conversations.TrackWorkAsync(conversation, link, token).ConfigureAwait(false);
                    if (work == null) continue;
                    if (primary == null && !link.RefreshOnly) primary = work;
                    Func<TrackedWork, Task>? linked = OnWorkLinked;
                    if (linked != null) await linked(work).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "work linking for " + context + " failed: " + ex.Message);
                }
            }

            return primary;
        }

        /// <summary>
        /// Link a card that no action created (a read, or a mission the conversation mentioned): track it once and post a
        /// system message that hosts the card in the conversation. Returns false when the conversation already tracks it.
        /// </summary>
        private async Task<bool> LinkCardAsync(Conversation conversation, AskWorkLink link, string text, CancellationToken token)
        {
            if (await _Conversations.FindTrackedWorkAsync(conversation, link, token).ConfigureAwait(false) != null) return false;
            TrackedWork work = await _Conversations.TrackWorkAsync(conversation, link, token).ConfigureAwait(false);
            ConversationMessage card = new ConversationMessage();
            card.Role = ConversationMessageRoleEnum.System;
            card.Kind = ConversationMessageKindEnum.WorkUpdate;
            card.ContentText = text;
            card.TrackedWorkId = work.Id;
            await _Conversations.AppendMessageAsync(conversation, card, false, null, token).ConfigureAwait(false);
            Func<TrackedWork, Task>? linked = OnWorkLinked;
            if (linked != null) await linked(work).ConfigureAwait(false);
            return true;
        }

        private static bool RunsDryRunThenConfirm(string? toolName, string? argumentsText)
        {
            if (!_DryRunThenConfirmTools.Contains(AskToolPolicy.NormalizeToolName(toolName))) return false;
            BlackBoxConfirmArgs confirm = new BlackBoxConfirmArgs();
            try
            {
                if (!String.IsNullOrWhiteSpace(argumentsText)) confirm = JsonSerializer.Deserialize<BlackBoxConfirmArgs>(argumentsText, _DescribeJsonOptions) ?? new BlackBoxConfirmArgs();
            }
            catch (JsonException)
            {
                return false;
            }

            // An explicit dry run stays a dry run, and a proposal that already carries a token runs as proposed.
            return confirm.DryRun != true && String.IsNullOrWhiteSpace(confirm.ConfirmToken);
        }

        /// <summary>
        /// Run an approved black box recovery or recommendation the way the tool asks: a dry run first, then the run with
        /// the dry run's confirmation token. The user's approval of the proposal is the confirmation.
        /// </summary>
        private async Task<AskExecutionOutcome> DryRunThenConfirmAsync(string? argumentsText, Func<JsonElement?, Task<AskExecutionOutcome>> invoke)
        {
            JsonObject arguments = ParseObject(argumentsText);
            arguments["dryRun"] = true;
            arguments.Remove("confirmToken");
            AskExecutionOutcome dry = await invoke(ParseArguments(arguments.ToJsonString())).ConfigureAwait(false);
            if (!dry.Ok) return dry;

            string? confirmToken = null;
            if (dry.Result is BlackBoxRecoveryRunResult recovery) confirmToken = recovery.ConfirmToken;
            else if (dry.Result is BlackBoxRecommendationApplyResult recommendation) confirmToken = recommendation.ConfirmToken;
            if (String.IsNullOrWhiteSpace(confirmToken))
            {
                dry.Ok = false;
                dry.ErrorText = "The dry run returned no confirmation token, so nothing was run.";
                return dry;
            }

            arguments["dryRun"] = false;
            arguments["confirmToken"] = confirmToken;
            AskExecutionOutcome run = await invoke(ParseArguments(arguments.ToJsonString())).ConfigureAwait(false);
            if (!run.Ok) return run;

            // A run whose step failed is a failed action, not a successful call.
            if (run.Result is BlackBoxRecoveryRunResult ran && !ran.Succeeded)
            {
                run.Ok = false;
                run.ErrorText = String.IsNullOrWhiteSpace(ran.Message) ? "A recovery step failed." : ran.Message;
            }
            else if (run.Result is BlackBoxRecommendationApplyResult applied && !applied.Succeeded)
            {
                run.Ok = false;
                run.ErrorText = String.IsNullOrWhiteSpace(applied.Message) ? "The recommendation could not be applied." : applied.Message;
            }

            return run;
        }

        private static JsonObject ParseObject(string? argumentsText)
        {
            if (String.IsNullOrWhiteSpace(argumentsText)) return new JsonObject();
            try { return JsonNode.Parse(argumentsText) as JsonObject ?? new JsonObject(); }
            catch (JsonException) { return new JsonObject(); }
        }

        private static string ArgumentsText(JsonElement? args)
        {
            return args.HasValue ? args.Value.GetRawText() : "{}";
        }

        private async Task<AskExecutionOutcome> InvokeAsync(Func<JsonElement?, Task<object>> handler, JsonElement? args)
        {
            AskExecutionOutcome outcome = new AskExecutionOutcome();
            try
            {
                object result = await handler(args).ConfigureAwait(false);
                outcome.Result = result;
                outcome.ResultText = Truncate(Serialize(result));

                // Success is decided from the typed result object before it is serialized (and possibly truncated): a
                // tool reports failure by returning McpToolError, never by a property name in its serialized text.
                if (result is McpToolError toolError)
                {
                    outcome.Ok = false;
                    outcome.ErrorCode = toolError.ErrorCode;
                    outcome.ErrorText = String.IsNullOrWhiteSpace(toolError.Error) ? toolError.ErrorCode.ToString() : toolError.Error;
                }
                else
                {
                    outcome.Ok = true;
                }
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                outcome.Ok = false;
                outcome.ErrorText = ex.Message;
            }

            return outcome;
        }

        internal async Task PostCardUpdateAsync(Conversation conversation, Proposal proposal, CancellationToken token)
        {
            // Re-announce the confirm card's message so open conversations re-render it with the decided status.
            if (String.IsNullOrEmpty(proposal.MessageId)) return;
            ConversationMessage? card = await _Database.ConversationMessages.ReadAsync(conversation.TenantId!, proposal.MessageId!, token).ConfigureAwait(false);
            if (card == null) return;
            _Conversations.Decorate(proposal);
            card.Proposal = proposal;
            _Conversations.Emit(conversation, "conversation.message", new { conversationId = conversation.Id, message = card });
        }

        private static JsonElement? ParseArguments(string? argumentsJson)
        {
            if (String.IsNullOrWhiteSpace(argumentsJson)) return JsonDocument.Parse("{}").RootElement.Clone();
            try
            {
                using (JsonDocument doc = JsonDocument.Parse(argumentsJson))
                {
                    if (!argumentsJson.TrimStart().StartsWith("{", StringComparison.Ordinal)) throw new ArgumentException("Tool arguments must be a JSON object.");
                    return doc.RootElement.Clone();
                }
            }
            catch (JsonException ex)
            {
                throw new ArgumentException("Tool arguments are not valid JSON: " + ex.Message);
            }
        }

        private static string Serialize(object? result)
        {
            if (result == null) return "null";
            if (result is string text) return JsonSerializer.Serialize(text);
            try { return JsonSerializer.Serialize(result, result.GetType(), _ResultJson); }
            catch (Exception) { return JsonSerializer.Serialize(result.ToString()); }
        }

        private string? Truncate(string? value)
        {
            if (value == null || value.Length <= _MaxResultChars) return value;
            return value.Substring(0, _MaxResultChars) + "... (truncated)";
        }

        #endregion
    }
}
