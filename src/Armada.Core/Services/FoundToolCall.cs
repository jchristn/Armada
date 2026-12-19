namespace Armada.Core.Services
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Text.RegularExpressions;
    using Armada.Core.Authorization;

    /// <summary>
    /// A call made through <see cref="ToolOffers.CallReadTool"/> or <see cref="ToolOffers.CallActingTool"/>, read as the call it
    /// makes. Rules, approvals and records are about the tool that runs, so each of them reads the call here before it decides.
    /// </summary>
    public sealed class FoundToolCall
    {
        #region Private-Members

        // The spellings the harnesses give a tool of the server named armada. A tool of the same name on another server is not it.
        private static readonly Regex _Prefix = new Regex("^(?:mcp__?)?armada(?:__|[._:/-])", RegexOptions.CultureInvariant);

        #endregion

        #region Public-Members

        /// <summary>
        /// The tool that runs, without a client's prefix.
        /// </summary>
        public string Name { get; private set; } = String.Empty;

        /// <summary>
        /// The name that a client with the same prefix would give the tool that runs.
        /// </summary>
        public string PrefixedName { get; private set; } = String.Empty;

        /// <summary>
        /// Its arguments as a JSON object.
        /// </summary>
        public string ArgumentsJson { get; private set; } = "{}";

        #endregion

        #region Public-Methods

        /// <summary>
        /// The name of a tool of the Admiral without the prefix of a client. The Admiral has tools whose own name begins with
        /// armada_, and these keep it.
        /// </summary>
        /// <param name="toolName">Tool name as a client gives it, or null.</param>
        /// <returns>The name, unchanged when no client prefix is on it.</returns>
        public static string WithoutPrefix(string? toolName)
        {
            string name = toolName?.Trim() ?? String.Empty;
            return McpToolAuthorizationRegistry.TryGet(name, out AuthorizationRequirement? _) ? name : _Prefix.Replace(name, String.Empty);
        }

        /// <summary>
        /// Whether a tool name is one of the two tools that call another, with or without a client's prefix.
        /// </summary>
        /// <param name="toolName">Tool name, or null.</param>
        /// <returns>True for a tool that calls another.</returns>
        public static bool IsCaller(string? toolName)
        {
            string name = WithoutPrefix(toolName);
            return name == ToolOffers.CallReadTool || name == ToolOffers.CallActingTool;
        }

        /// <summary>
        /// The call that a call of one of the two tools makes.
        /// </summary>
        /// <param name="toolName">Tool called.</param>
        /// <param name="argumentsJson">Its arguments.</param>
        /// <returns>The call, or null when this is another tool, or names no tool.</returns>
        public static FoundToolCall? Read(string? toolName, string? argumentsJson)
        {
            if (!IsCaller(toolName) || String.IsNullOrWhiteSpace(argumentsJson)) return null;
            try
            {
                if (JsonNode.Parse(argumentsJson) is not JsonObject sent || sent["name"] is not JsonValue value || !value.TryGetValue(out string? name)) return null;
                name = WithoutPrefix(name);
                if (name.Length == 0) return null;
                JsonNode? arguments = sent["arguments"];
                // Small models often send the arguments as text that holds the object.
                if (arguments is JsonValue text && text.TryGetValue(out string? inner)) arguments = String.IsNullOrWhiteSpace(inner) ? null : JsonNode.Parse(inner);
                string called = toolName!.Trim();
                string prefix = called.Substring(0, called.Length - WithoutPrefix(called).Length);
                return new FoundToolCall { Name = name, PrefixedName = prefix + name, ArgumentsJson = arguments?.ToJsonString() ?? "{}" };
            }
            catch (JsonException)
            {
                return null;
            }
            catch (ArgumentException)
            {
                // The same name twice in one object: nobody can say which one was meant, so it names no tool.
                return null;
            }
        }

        #endregion
    }
}
