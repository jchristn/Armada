namespace Armada.Server.Mcp
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using Voltaic.Mcp;
    using Armada.Core.Models;

    /// <summary>
    /// What both MCP transports (the Admiral's HTTP server and <c>armada mcp stdio</c>) do around every Armada tool
    /// handler: refuse an argument that no Armada tool declares, and send a typed <see cref="McpToolError"/> as a tool
    /// result with <c>isError</c> true. The error's JSON body is unchanged (<c>Error</c>, <c>ErrorCode</c>, <c>Code</c>,
    /// <c>StatusCode</c>), so clients that read <c>ErrorCode</c> keep working.
    /// </summary>
    /// <remarks>
    /// <para>
    /// An argument the called tool does not declare but another tool does (for example <c>section</c> sent to
    /// <c>get_blackbox</c>) is not refused: some handlers bind a shared argument class and read members their schema does
    /// not list, so refusing those could break a caller that works today. <see cref="RejectUnknownArguments"/> reports
    /// it through <c>ignoredArgument</c> the first time, for the transport to log as a warning.
    /// </para>
    /// <para>
    /// In-process callers (Ask Armada proposals and quick actions) call the handlers directly and still receive the
    /// <see cref="McpToolError"/> object.
    /// </para>
    /// </remarks>
    public sealed class McpToolCallAdapter
    {
        #region Public-Members

        /// <summary>Error code of a call that sends an argument no Armada tool declares.</summary>
        public const string UnknownArgumentCode = "UnknownArgument";

        /// <summary>
        /// Arguments a tool no longer declares but still recognizes, so its handler can answer with what replaced them
        /// (for example voyage_status includeMissions points at enumerate) instead of the generic unknown-argument error.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string[]> RetiredArguments = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["voyage_status"] = new[] { "includeMissions" }
        };

        #endregion

        #region Private-Members

        private readonly object _Lock = new object();
        private readonly Dictionary<string, HashSet<string>?> _DeclaredByTool = new Dictionary<string, HashSet<string>?>(StringComparer.Ordinal);
        private readonly HashSet<string> _DeclaredAnywhere = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _Reported = new HashSet<string>(StringComparer.Ordinal);

        #endregion

        #region Public-Methods

        /// <summary>
        /// Record the arguments a tool declares. Call once per tool as it is registered.
        /// </summary>
        /// <param name="toolName">Tool name.</param>
        /// <param name="inputSchema">The schema object the tool is registered with.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="toolName"/> is null.</exception>
        public void Declare(string toolName, object? inputSchema)
        {
            if (toolName == null) throw new ArgumentNullException(nameof(toolName));
            HashSet<string>? names = DeclaredArguments(toolName, inputSchema);
            lock (_Lock)
            {
                _DeclaredByTool[toolName] = names;
                if (names != null) _DeclaredAnywhere.UnionWith(names);
            }
        }

        /// <summary>
        /// The InvalidArgument error (Code <see cref="UnknownArgumentCode"/>) for the first argument in
        /// <paramref name="args"/> that no Armada tool declares, or null when the call may run. An argument only another
        /// tool declares is let through and named in <paramref name="ignoredArgument"/> the first time it is seen for
        /// this tool.
        /// </summary>
        /// <param name="toolName">Tool name.</param>
        /// <param name="args">Call arguments, or null.</param>
        /// <param name="ignoredArgument">An argument this tool does not declare that was let through, reported once; otherwise null.</param>
        /// <returns>Error, or null.</returns>
        public McpToolError? RejectUnknownArguments(string toolName, JsonElement? args, out string? ignoredArgument)
        {
            ignoredArgument = null;
            if (toolName == null || !args.HasValue) return null;
            HashSet<string>? declared;
            lock (_Lock)
            {
                if (!_DeclaredByTool.TryGetValue(toolName, out declared) || declared == null) return null;
            }

            Dictionary<string, JsonElement>? sent;
            try
            {
                sent = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(args.Value);
            }
            catch (JsonException)
            {
                return null;
            }

            if (sent == null) return null;
            foreach (string name in sent.Keys)
            {
                if (declared.Contains(name)) continue;
                lock (_Lock)
                {
                    if (_DeclaredAnywhere.Contains(name))
                    {
                        if (ignoredArgument == null && _Reported.Add(toolName + "|" + name.ToLowerInvariant())) ignoredArgument = name;
                        continue;
                    }
                }

                return McpToolError.InvalidArgument("Tool '" + toolName + "' has no argument '" + name + "'. " + Accepted(toolName, declared), UnknownArgumentCode);
            }

            return null;
        }

        /// <summary>
        /// The argument names a tool's input schema declares (compared without case, as the handlers bind them), plus its
        /// <see cref="RetiredArguments"/>; null when the schema does not list its properties or allows additional
        /// properties, so any argument is accepted.
        /// </summary>
        /// <param name="toolName">Tool name.</param>
        /// <param name="inputSchema">The schema object the tool was registered with.</param>
        /// <returns>Declared names, or null for no check.</returns>
        public static HashSet<string>? DeclaredArguments(string toolName, object? inputSchema)
        {
            if (inputSchema == null) return null;
            McpInputSchemaShape? shape;
            try
            {
                shape = JsonSerializer.Deserialize<McpInputSchemaShape>(JsonSerializer.Serialize(inputSchema));
            }
            catch (JsonException)
            {
                return null;
            }

            if (shape == null || shape.Properties == null || shape.AdditionalProperties != null) return null;
            HashSet<string> names = new HashSet<string>(shape.Properties.Keys, StringComparer.OrdinalIgnoreCase);
            if (toolName != null && RetiredArguments.TryGetValue(toolName, out string[]? retired)) names.UnionWith(retired);
            return names;
        }

        /// <summary>
        /// The value a transport returns to Voltaic for a handler's result: a <see cref="McpToolError"/> becomes a text
        /// tool result with <c>isError</c> true carrying the same JSON; anything else is returned unchanged.
        /// </summary>
        /// <param name="result">Handler result.</param>
        /// <returns>Transport result.</returns>
        public static object ToTransportResult(object result)
        {
            if (result is not McpToolError error) return result;
            McpToolCallResult failed = McpToolCallResult.FromText(JsonSerializer.Serialize<object>(error));
            failed.IsError = true;
            return failed;
        }

        #endregion

        #region Private-Methods

        private static string Accepted(string toolName, HashSet<string> declared)
        {
            string[] retired = RetiredArguments.TryGetValue(toolName, out string[]? old) ? old : Array.Empty<string>();
            List<string> current = declared.Where(n => !retired.Contains(n, StringComparer.OrdinalIgnoreCase)).OrderBy(n => n, StringComparer.Ordinal).ToList();
            return current.Count == 0 ? "It takes no arguments." : "Its arguments are " + String.Join(", ", current) + ".";
        }

        #endregion
    }
}
