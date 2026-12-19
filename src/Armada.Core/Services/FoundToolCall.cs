namespace Armada.Core.Services
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Text.RegularExpressions;
    using Armada.Core.Services.Ask;

    /// <summary>
    /// A call made through <see cref="ToolOffers.FindTool"/>, read as the call it makes. Rules, approvals and records are
    /// about the tool that runs, so each of them reads the call here before it decides.
    /// </summary>
    public sealed class FoundToolCall
    {
        #region Private-Members

        // The spellings the harnesses give a tool of the server named armada. A tool of the same name on another server is not it.
        private static readonly Regex _FindTool = new Regex("^(?:(?:mcp__)?armada(?:__|[._:/-]))?" + ToolOffers.FindTool + "$", RegexOptions.CultureInvariant);

        #endregion

        #region Public-Members

        /// <summary>
        /// The tool that runs, without a client's prefix.
        /// </summary>
        public string Name { get; private set; } = String.Empty;

        /// <summary>
        /// Its arguments as a JSON object.
        /// </summary>
        public string ArgumentsJson { get; private set; } = "{}";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a tool name is the search tool, with or without a client's prefix.
        /// </summary>
        /// <param name="toolName">Tool name, or null.</param>
        /// <returns>True for the search tool.</returns>
        public static bool IsFindTool(string? toolName)
        {
            return !String.IsNullOrEmpty(toolName) && _FindTool.IsMatch(toolName.Trim());
        }

        /// <summary>
        /// The call a search tool call makes.
        /// </summary>
        /// <param name="toolName">Tool called.</param>
        /// <param name="argumentsJson">Its arguments.</param>
        /// <returns>The call, or null when this is another tool, or a search that calls nothing.</returns>
        public static FoundToolCall? Read(string? toolName, string? argumentsJson)
        {
            if (!IsFindTool(toolName) || String.IsNullOrWhiteSpace(argumentsJson)) return null;
            try
            {
                if (JsonNode.Parse(argumentsJson) is not JsonObject sent || sent["name"] is not JsonValue value || !value.TryGetValue(out string? name)) return null;
                name = AskToolPolicy.NormalizeToolName(name);
                if (name.Length == 0) return null;
                JsonNode? arguments = sent["arguments"];
                // Small models often send the arguments as text that holds the object.
                if (arguments is JsonValue text && text.TryGetValue(out string? inner)) arguments = String.IsNullOrWhiteSpace(inner) ? null : JsonNode.Parse(inner);
                return new FoundToolCall { Name = name, ArgumentsJson = arguments?.ToJsonString() ?? "{}" };
            }
            catch (JsonException)
            {
                return null;
            }
        }

        #endregion
    }
}
