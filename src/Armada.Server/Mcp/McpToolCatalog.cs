namespace Armada.Server.Mcp
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Authority;
    using Armada.Server.Mcp.Tools;
    using Voltaic.Core;
    using Voltaic.Mcp;

    /// <summary>
    /// The tools of one caller: all it may call, those its list names inside the budget of its kind (AG-0.28), and a search
    /// over the rest.
    /// </summary>
    public sealed class McpToolCatalog
    {
        #region Private-Members

        private const int _MaxMatches = 10;
        private const long _MatchTokens = 2500;
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        private static readonly ToolDefinition _FindTool = new ToolDefinition
        {
            Name = ToolOffers.FindTool,
            Title = "Find Armada tools",
            Description = "Search the Armada tools that are not in your list. Use it for any tool you read about and do not have. Each match says in howToCall how to run it. Runs nothing itself.",
            InputSchema = new
            {
                type = "object",
                properties = new
                {
                    query = new { type = "string", description = "A tool name or a few words (\"captain log\"); * for every name" },
                    offset = new { type = "integer", description = "Matches to pass over" }
                },
                required = new[] { "query" }
            },
            Annotations = new McpAnnotations { ReadOnlyHint = true, DestructiveHint = false }
        };
        private static readonly ToolDefinition _CallReadTool = new ToolDefinition
        {
            Name = ToolOffers.CallReadTool,
            Title = "Run the reading Armada tool in name",
            Description = "Run an Armada tool that only reads and that find_tools found. Refuses a tool that changes something.",
            InputSchema = CallSchema,
            Annotations = new McpAnnotations { ReadOnlyHint = true, DestructiveHint = false }
        };
        private static readonly ToolDefinition _CallActingTool = new ToolDefinition
        {
            Name = ToolOffers.CallActingTool,
            Title = "Run the acting Armada tool in name",
            Description = "Run an Armada tool that changes something and that find_tools found.",
            InputSchema = CallSchema,
            // One mark stands for every tool behind it, so it is that of the strongest.
            Annotations = new McpAnnotations { ReadOnlyHint = false, DestructiveHint = true }
        };

        private readonly Func<RpcParameters, CancellationToken, Task<object>> _Registered;
        private readonly AuthorityService _Authority;
        private readonly EmployeeToolService _Employees;
        private readonly DatabaseDriver _Database;

        private static object CallSchema => new
        {
            type = "object",
            properties = new
            {
                name = new { type = "string", description = "The tool to run" },
                arguments = new { type = "object", description = "Its arguments" }
            },
            required = new[] { "name" }
        };

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="registered">The library's tools/list, which pages every registered tool.</param>
        /// <param name="authority">Authority service.</param>
        /// <param name="employees">Employees offered as tools.</param>
        /// <param name="database">Database driver, to read the duty of a mission's stage.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public McpToolCatalog(Func<RpcParameters, CancellationToken, Task<object>> registered, AuthorityService authority, EmployeeToolService employees, DatabaseDriver database)
        {
            _Registered = registered ?? throw new ArgumentNullException(nameof(registered));
            _Authority = authority ?? throw new ArgumentNullException(nameof(authority));
            _Employees = employees ?? throw new ArgumentNullException(nameof(employees));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Estimated tokens of one entry of a list.
        /// </summary>
        /// <param name="tool">Tool.</param>
        /// <returns>Estimated tokens.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tool is null.</exception>
        public static long TokensOf(ToolDefinition tool)
        {
            ArgumentNullException.ThrowIfNull(tool);
            return CharacterRatioTokenEstimator.Default.CountTokens(JsonSerializer.Serialize(new { name = tool.Name, description = tool.Description, inputSchema = tool.InputSchema }));
        }

        /// <summary>
        /// Choose the tools of a list.
        /// </summary>
        /// <param name="allowed">Every tool the caller may call.</param>
        /// <param name="plan">What its kind of caller is sent.</param>
        /// <returns>The tools by name, each once. When something is left out, the search tool and the tools that call what it finds come with them.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static List<ToolDefinition> Choose(IReadOnlyList<ToolDefinition> allowed, ToolOfferPlan plan)
        {
            ArgumentNullException.ThrowIfNull(allowed);
            ArgumentNullException.ThrowIfNull(plan);
            Dictionary<string, ToolDefinition> byName = new Dictionary<string, ToolDefinition>(StringComparer.Ordinal);
            foreach (ToolDefinition tool in allowed) byName.TryAdd(tool.Name, tool);
            Dictionary<string, long> tokens = byName.ToDictionary(t => t.Key, t => TokensOf(t.Value), StringComparer.Ordinal);

            List<string> order = plan.First.Where(byName.ContainsKey).Distinct(StringComparer.Ordinal).ToList();
            if (plan.ListsTheRest)
            {
                HashSet<string> first = order.ToHashSet(StringComparer.Ordinal);
                // The order of registration inside each rank, which puts the tools of one subject together.
                order.AddRange(byName.Keys.Where(n => !first.Contains(n)).OrderBy(Rank));
            }

            if (order.Count == byName.Count && tokens.Values.Sum() <= plan.BudgetTokens) return Sorted(byName.Values);
            // Room for all three, also when the list turns out to need only two of them.
            long used = TokensOf(_FindTool) + TokensOf(_CallReadTool) + TokensOf(_CallActingTool);
            List<ToolDefinition> chosen = new List<ToolDefinition>();
            foreach (string name in order)
            {
                if (used + tokens[name] > plan.BudgetTokens) continue;
                used += tokens[name];
                chosen.Add(byName[name]);
            }

            List<string> left = byName.Keys.Except(chosen.Select(t => t.Name), StringComparer.Ordinal).ToList();
            if (left.Count > 0) chosen.Add(_FindTool);
            if (left.Any(AskToolPolicy.IsReadOnly)) chosen.Add(_CallReadTool);
            if (left.Any(n => !AskToolPolicy.IsReadOnly(n))) chosen.Add(_CallActingTool);
            return Sorted(chosen);
        }

        /// <summary>
        /// Why a tool is not run through one of the two tools that call another, or null when it is.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="through">The tool called: call_read_tool or call_acting_tool.</param>
        /// <param name="name">The tool named in it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The refusal, which says what to call instead.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<string?> RefusalAsync(AuthContext caller, string through, string name, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(through);
            ArgumentNullException.ThrowIfNull(name);
            if (name == ToolOffers.FindTool) return "Call " + ToolOffers.FindTool + " directly; it is in your list.";
            if (ToolOffers.IsReach(name)) return through + " cannot call " + name + ". Put the tool you want to run in name.";
            bool declared = McpToolAuthorizationRegistry.TryGet(name, out AuthorizationRequirement? _);
            if (!declared && (await McpEmployeeToolHost.ListAsync(_Employees, caller, token).ConfigureAwait(false)).All(t => t.Name != name))
                return "Armada has no tool named " + name + ". Search for it with " + ToolOffers.FindTool + ".";
            if (through == ToolOffers.CallReadTool && !AskToolPolicy.IsReadOnly(name))
                return name + " changes something, so " + ToolOffers.CallReadTool + " does not run it. Call " + ToolOffers.CallActingTool + " with the same name and arguments.";
            // A person's harness asks by the name of the tool, and an answer given once for call_acting_tool must not cover these.
            if (CallerKinds.Of(caller) != AuthorityCallerEnum.Employee && ToolOffers.IsDestructive(name))
                return name + " is destructive, so it runs only under its own name. Call " + name + " directly; it is in your list.";
            return null;
        }

        /// <summary>
        /// Every tool a caller may call.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tools, each once.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<List<ToolDefinition>> AllowedAsync(AuthContext caller, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            List<ToolDefinition> registered = await RegisteredAsync(token).ConfigureAwait(false);
            IReadOnlyList<string> dutyTools = await McpRunScope.DutyToolsAsync(_Database, caller).ConfigureAwait(false);
            HashSet<string> shown = await _Authority.ListToolsAsync(caller, registered.Select(t => t.Name).Where(name => !McpRunScope.IsReadOutsideRun(caller, name, dutyTools)), token).ConfigureAwait(false);
            if (await _Authority.IsConsultAsync(caller, token).ConfigureAwait(false)) shown.RemoveWhere(name => !IsForConsult(name));
            List<ToolDefinition> allowed = registered.Where(t => shown.Contains(t.Name)).ToList();
            HashSet<string> names = registered.Select(t => t.Name).ToHashSet(StringComparer.Ordinal);
            allowed.AddRange((await McpEmployeeToolHost.ListAsync(_Employees, caller, token).ConfigureAwait(false)).Where(t => names.Add(t.Name)));
            return allowed;
        }

        /// <summary>
        /// The list a caller is sent.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tools by name.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<List<ToolDefinition>> OfferAsync(AuthContext caller, CancellationToken token = default)
        {
            List<ToolDefinition> allowed = await AllowedAsync(caller, token).ConfigureAwait(false);
            return Choose(allowed, await _Authority.PlanToolsAsync(caller, token).ConfigureAwait(false));
        }

        /// <summary>
        /// One page of the list a caller is sent. The cursor names the last tool of the page before, so a list that changes
        /// between two pages repeats nothing. The tools that search and call the others come first, so a client that reads only the
        /// first page still reaches every tool.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="cursor">Cursor of the previous page, or null for the first.</param>
        /// <param name="pageSize">Most tools in a page; 0 or less for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<McpListToolsResult> PageAsync(AuthContext caller, string? cursor, int pageSize, CancellationToken token = default)
        {
            List<ToolDefinition> rest = (await OfferAsync(caller, token).ConfigureAwait(false)).OrderBy(t => ToolOffers.IsReach(t.Name) ? 0 : 1).ThenBy(t => t.Name, StringComparer.Ordinal).ToList();
            if (!String.IsNullOrEmpty(cursor)) rest = rest.Where(t => IsAfter(t.Name, cursor)).ToList();
            List<ToolDefinition> page = pageSize > 0 ? rest.Take(pageSize).ToList() : rest;
            return new McpListToolsResult { Tools = page, NextCursor = page.Count < rest.Count ? page[page.Count - 1].Name : null };
        }

        /// <summary>
        /// Search the tools a caller may call. Matches carry their arguments while these stay short; a search by exact name
        /// always gives them.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">A tool name, some words, or * for every name.</param>
        /// <param name="offset">Matches to pass over.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The matches.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or query is null.</exception>
        public async Task<ToolSearchResult> SearchAsync(AuthContext caller, string query, int offset, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            List<ToolDefinition> allowed = await AllowedAsync(caller, token).ConfigureAwait(false);
            HashSet<string> listed = Choose(allowed, await _Authority.PlanToolsAsync(caller, token).ConfigureAwait(false)).Select(t => t.Name).ToHashSet(StringComparer.Ordinal);
            string sought = FoundToolCall.WithoutPrefix(query).ToLowerInvariant();
            ToolSearchResult result = new ToolSearchResult { Offset = Math.Max(0, offset) };
            if (sought == "*")
            {
                result.Total = allowed.Count;
                result.Names = allowed.Select(t => t.Name).OrderBy(n => n, StringComparer.Ordinal).Skip(result.Offset).ToList();
                result.Message = "These are names only. Search for one by its exact name to learn its arguments and how to call it.";
                return result;
            }

            string[] words = sought.Split(new[] { ' ', '_', '-', ',', '.' }, StringSplitOptions.RemoveEmptyEntries);
            List<ToolDefinition> exact = allowed.Where(t => String.Equals(t.Name, sought, StringComparison.OrdinalIgnoreCase)).ToList();
            List<ToolDefinition> matches = exact.Count > 0 ? exact
                : allowed.Where(t => Score(t, words) > 0).OrderByDescending(t => Score(t, words)).ThenBy(t => t.Name, StringComparer.Ordinal).ToList();
            result.Total = matches.Count;
            long used = 0;
            foreach (ToolDefinition tool in matches.Skip(result.Offset).Take(_MaxMatches))
            {
                long cost = TokensOf(tool);
                bool whole = result.Tools.Count == 0 || used + cost <= _MatchTokens;
                if (whole) used += cost;
                result.Tools.Add(new ToolSearchMatch { Name = tool.Name, HowToCall = HowToCall(tool, listed.Contains(tool.Name)), Description = whole ? tool.Description : FirstSentence(tool.Description), InputSchema = whole ? tool.InputSchema : null });
            }

            if (result.Offset + result.Tools.Count < matches.Count) result.NextOffset = result.Offset + result.Tools.Count;
            result.Message = matches.Count == 0
                ? "No tool you may call matches. Try other words, or * for every name."
                : "Found. Make the call that howToCall of a match gives, with your values in place of the <...>. A match without inputSchema gives it when you search its exact name."
                    + (matches.Any(t => !listed.Contains(t.Name)) ? " The name of a tool that is not in your list is no tool of your harness: called by itself it answers that it was not found, so run it through the tool named in howToCall." : "");
            return result;
        }

        /// <summary>
        /// A search result as the text a tool call returns.
        /// </summary>
        /// <param name="result">Result.</param>
        /// <returns>JSON text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when result is null.</exception>
        public static string Render(ToolSearchResult result)
        {
            ArgumentNullException.ThrowIfNull(result);
            return JsonSerializer.Serialize(result, _Json);
        }

        #endregion

        #region Private-Methods

        // The order of the pages: the tools that search and call the others, then the rest by name.
        private static bool IsAfter(string name, string cursor)
        {
            return ToolOffers.IsReach(name) == ToolOffers.IsReach(cursor) ? String.CompareOrdinal(name, cursor) > 0 : ToolOffers.IsReach(cursor);
        }

        private static List<ToolDefinition> Sorted(IEnumerable<ToolDefinition> tools)
        {
            return tools.OrderBy(t => t.Name, StringComparer.Ordinal).ToList();
        }

        private async Task<List<ToolDefinition>> RegisteredAsync(CancellationToken token)
        {
            List<ToolDefinition> tools = new List<ToolDefinition>();
            string? cursor = null;
            do
            {
                RpcParameters parameters = cursor == null ? new RpcParameters("{}") : RpcParameters.FromObject(new { cursor });
                if (await _Registered(parameters, token).ConfigureAwait(false) is not McpListToolsResult page) break;
                tools.AddRange(page.Tools);
                cursor = page.NextCursor;
            }
            while (!String.IsNullOrEmpty(cursor));
            return tools;
        }

        // What McpRunScope lets a consult call.
        private static bool IsForConsult(string name)
        {
            return McpToolAuthorizationRegistry.GetOrDefault(name).ActionClass == ToolActionClassEnum.Read || name == McpRunScope.ConsultTool || name == CliPermissionPolicyResolver.PromptToolName;
        }

        private static string HowToCall(ToolDefinition tool, bool listed)
        {
            JsonObject arguments = new JsonObject();
            if (JsonSerializer.SerializeToNode(tool.InputSchema) is JsonObject schema && schema["required"] is JsonArray required)
                foreach (JsonNode? name in required)
                    if (name != null) arguments[name.ToString()] = "<" + name + ">";
            if (listed) return "It is in your list: call " + tool.Name + " directly with " + arguments.ToJsonString(_Json);
            string through = AskToolPolicy.IsReadOnly(tool.Name) ? ToolOffers.CallReadTool : ToolOffers.CallActingTool;
            return "Call " + through + " with " + new JsonObject { ["name"] = tool.Name, ["arguments"] = arguments }.ToJsonString(_Json);
        }

        private static int Score(ToolDefinition tool, string[] words)
        {
            int score = 0;
            string[] parts = tool.Name.Split('_');
            foreach (string word in words)
            {
                string stem = word.Length > 3 && word.EndsWith('s') ? word.Substring(0, word.Length - 1) : word;
                if (parts.Any(p => p == word || p == stem || p == stem + "s")) score += 10;
                else if (tool.Name.Contains(stem, StringComparison.Ordinal)) score += 5;
                else if (Mentions(tool.Description, stem)) score += 1;
            }

            return score;
        }

        private static bool Mentions(string? text, string word)
        {
            return text != null && text.Contains(word, StringComparison.OrdinalIgnoreCase);
        }

        // An employee offered as a tool was chosen by a person, so it goes before the tools of Armada itself.
        private static int Rank(string name)
        {
            if (!McpToolAuthorizationRegistry.TryGet(name, out AuthorizationRequirement? _)) return 0;
            return ToolOffers.IsLast(name) ? 2 : 1;
        }

        private static string FirstSentence(string? text)
        {
            if (String.IsNullOrEmpty(text)) return String.Empty;
            int end = text.IndexOf(". ", StringComparison.Ordinal);
            string first = end < 0 ? text : text.Substring(0, end + 1);
            return first.Length <= 200 ? first : first.Substring(0, 200);
        }

        #endregion
    }
}
