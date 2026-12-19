namespace Armada.Server.Mcp
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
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
            Description = "Find and call the Armada tools this list leaves out. Every tool you read about that is not in your list is reached here. "
                + "First search: query takes a tool name or a few words (such as \"captain log\"), and the answer gives the arguments of each match. Then call: name and arguments run that tool.",
            InputSchema = new
            {
                type = "object",
                properties = new
                {
                    query = new { type = "string", description = "What to search for. * lists every tool by name" },
                    offset = new { type = "integer", description = "Matches to pass over" },
                    name = new { type = "string", description = "The tool to call" },
                    arguments = new { type = "object", description = "The arguments of the tool called" }
                }
            }
        };

        private readonly Func<RpcParameters, CancellationToken, Task<object>> _Registered;
        private readonly AuthorityService _Authority;
        private readonly EmployeeToolService _Employees;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="registered">The library's tools/list, which pages every registered tool.</param>
        /// <param name="authority">Authority service.</param>
        /// <param name="employees">Employees offered as tools.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public McpToolCatalog(Func<RpcParameters, CancellationToken, Task<object>> registered, AuthorityService authority, EmployeeToolService employees)
        {
            _Registered = registered ?? throw new ArgumentNullException(nameof(registered));
            _Authority = authority ?? throw new ArgumentNullException(nameof(authority));
            _Employees = employees ?? throw new ArgumentNullException(nameof(employees));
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
        /// <returns>The tools by name, each once, with the search tool when something is left out.</returns>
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

            List<ToolDefinition> chosen;
            if (order.Count == byName.Count && tokens.Values.Sum() <= plan.BudgetTokens) chosen = byName.Values.ToList();
            else
            {
                long used = TokensOf(_FindTool);
                chosen = new List<ToolDefinition> { _FindTool };
                foreach (string name in order)
                {
                    if (used + tokens[name] > plan.BudgetTokens) continue;
                    used += tokens[name];
                    chosen.Add(byName[name]);
                }
            }

            return chosen.OrderBy(t => t.Name, StringComparer.Ordinal).ToList();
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
            HashSet<string> shown = await _Authority.ListToolsAsync(caller, registered.Select(t => t.Name).Where(name => !McpRunScope.IsReadOutsideRun(caller, name)), token).ConfigureAwait(false);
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
        /// between two pages repeats nothing.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="cursor">Cursor of the previous page, or null for the first.</param>
        /// <param name="pageSize">Most tools in a page; 0 or less for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<McpListToolsResult> PageAsync(AuthContext caller, string? cursor, int pageSize, CancellationToken token = default)
        {
            List<ToolDefinition> rest = await OfferAsync(caller, token).ConfigureAwait(false);
            if (!String.IsNullOrEmpty(cursor)) rest = rest.Where(t => String.CompareOrdinal(t.Name, cursor) > 0).ToList();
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
            string sought = query.Trim().ToLowerInvariant();
            ToolSearchResult result = new ToolSearchResult { Offset = Math.Max(0, offset) };
            if (sought == "*")
            {
                result.Total = allowed.Count;
                result.Names = allowed.Select(t => t.Name).OrderBy(n => n, StringComparer.Ordinal).Skip(result.Offset).ToList();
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
                result.Tools.Add(new ToolSearchMatch { Name = tool.Name, Description = whole ? tool.Description : FirstSentence(tool.Description), InputSchema = whole ? tool.InputSchema : null });
            }

            if (result.Offset + result.Tools.Count < matches.Count) result.NextOffset = result.Offset + result.Tools.Count;
            result.Message = matches.Count == 0
                ? "No tool you may call matches. Try other words, or * for every name."
                : "Call one with " + ToolOffers.FindTool + ", name and arguments. A match without inputSchema gives it when you search its exact name.";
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
