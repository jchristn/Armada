namespace Armada.Runtimes
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using Armada.Core.Services;

    /// <summary>
    /// Armada entries in an Antigravity profile. <c>agy</c> loads every MCP server of its profile into every session, so such an
    /// entry would give a captain the authority of the person who installed it, and a captain's launch is refused while it is
    /// there.
    /// </summary>
    public static class AntigravityProfileEntries
    {
        /// <summary>
        /// Name of the check in <c>armada doctor</c>.
        /// </summary>
        public const string CheckName = "Harness entries";

        /// <summary>
        /// Find the Armada entries of a profile.
        /// </summary>
        /// <param name="profileDirectory">A login's directory, or null for the host's own profile (<c>~/.gemini</c>).</param>
        /// <param name="mcpPort">The Admiral's MCP port.</param>
        /// <param name="mcpHost">The host clients reach the MCP endpoint at.</param>
        /// <returns>Names of the entries; empty when there is none, or the file is missing or cannot be read.</returns>
        public static List<string> Find(string? profileDirectory, int mcpPort, string mcpHost)
        {
            try
            {
                string path = AntigravityLoginEnvironment.McpConfigPath(profileDirectory);
                return File.Exists(path) ? CaptainThreadMcpPlanner.FindKeyedArmadaServerNames(File.ReadAllText(path), mcpPort, mcpHost) : new List<string>();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return new List<string>();
            }
        }

        /// <summary>
        /// Why an entry stops captains, and what to do.
        /// </summary>
        /// <param name="profileDirectory">A login's directory, or null for the host's own profile.</param>
        /// <param name="entries">Names of the entries.</param>
        /// <returns>The text.</returns>
        /// <exception cref="ArgumentNullException">entries is null.</exception>
        public static string Describe(string? profileDirectory, List<string> entries)
        {
            if (entries == null) throw new ArgumentNullException(nameof(entries));
            return "Antigravity loads the Armada entry '" + String.Join("', '", entries) + "' from " + AntigravityLoginEnvironment.McpConfigPath(profileDirectory)
                + " into every session, which would let a captain act in Armada as the person who installed it, so Armada does not start one with this profile. Remove the entry (agy mcp remove "
                + (entries.Count > 0 ? entries[0] : "armada") + "), or give the captain a runtime login with a directory of its own.";
        }
    }
}
