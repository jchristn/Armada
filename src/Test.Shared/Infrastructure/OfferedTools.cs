namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text.Json;
    using Armada.Core.Services;
    using Armada.Runtimes.Mcp;

    /// <summary>
    /// What one caller of the Admiral is sent before it does anything: the tools it is offered and its prompt.
    /// </summary>
    public sealed class OfferedTools
    {
        #region Public-Members

        /// <summary>
        /// Who the caller is, for the printed table.
        /// </summary>
        public string Caller { get; }

        /// <summary>
        /// The tools, in the order they were listed.
        /// </summary>
        public List<McpRemoteTool> Tools { get; }

        /// <summary>
        /// Estimated tokens of the whole list.
        /// </summary>
        public long ToolTokens { get; }

        /// <summary>
        /// Estimated tokens of the prompt; 0 for a caller that Armada writes none for.
        /// </summary>
        public long PromptTokens { get; }

        /// <summary>
        /// The names of the tools.
        /// </summary>
        public HashSet<string> Names { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="caller">Who the caller is.</param>
        /// <param name="tools">Every page of its tool list.</param>
        /// <param name="prompt">Its prompt, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when caller or tools is null.</exception>
        public OfferedTools(string caller, List<McpRemoteTool> tools, string? prompt)
        {
            Caller = caller ?? throw new ArgumentNullException(nameof(caller));
            Tools = tools ?? throw new ArgumentNullException(nameof(tools));
            ToolTokens = tools.Sum(TokensOf);
            PromptTokens = CharacterRatioTokenEstimator.Default.CountTokens(prompt);
            Names = new HashSet<string>(tools.Select(t => t.Name), StringComparer.Ordinal);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Estimated tokens of one entry of a tool list.
        /// </summary>
        /// <param name="tool">Tool.</param>
        /// <returns>Estimated tokens.</returns>
        public static long TokensOf(McpRemoteTool tool)
        {
            return CharacterRatioTokenEstimator.Default.CountTokens(JsonSerializer.Serialize(tool));
        }

        /// <summary>
        /// The callers as a table, one line for each.
        /// </summary>
        /// <param name="callers">Callers.</param>
        /// <returns>The table.</returns>
        public static string Table(IEnumerable<OfferedTools> callers)
        {
            List<string> lines = new List<string> { "caller                                    tools  tool tokens  prompt tokens    total" };
            foreach (OfferedTools caller in callers)
                lines.Add(String.Format(CultureInfo.InvariantCulture, "{0,-40} {1,6} {2,12:N0} {3,14:N0} {4,8:N0}", caller.Caller, caller.Tools.Count, caller.ToolTokens, caller.PromptTokens, caller.ToolTokens + caller.PromptTokens));
            return String.Join("\n", lines);
        }

        #endregion
    }
}
