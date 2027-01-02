namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// One concept and the name it has on each surface, from "Names on every surface" in archive/AGENTS_PLAN.md. A surface with
    /// no name for the concept keeps an empty list.
    /// </summary>
    public sealed class NameTableRow
    {
        /// <summary>The concept, as the table spells it.</summary>
        public string Concept { get; }

        /// <summary>The word that only this concept may use in a route, a tool, a command or an event.</summary>
        public string Word { get; set; } = String.Empty;

        /// <summary>REST routes as "METHOD /api/v1/...".</summary>
        public List<string> Routes { get; set; } = new List<string>();

        /// <summary>MCP tools.</summary>
        public List<string> Tools { get; set; } = new List<string>();

        /// <summary>WebSocket commands for acts that have no tool. Every tool is a command too and is not repeated here.</summary>
        public List<string> SocketCommands { get; set; } = new List<string>();

        /// <summary>Entity types of the enumerate tool.</summary>
        public List<string> EntityTypes { get; set; } = new List<string>();

        /// <summary>CLI commands, without the program name.</summary>
        public List<string> Commands { get; set; } = new List<string>();

        /// <summary>Client type in Armada.Client.</summary>
        public string Client { get; set; } = String.Empty;

        /// <summary>WebSocket events.</summary>
        public List<string> Events { get; set; } = new List<string>();

        /// <summary>Id prefix.</summary>
        public string IdPrefix { get; set; } = String.Empty;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="concept">The concept, as the table spells it.</param>
        /// <exception cref="ArgumentNullException">Thrown when the concept is null or empty.</exception>
        public NameTableRow(string concept)
        {
            if (String.IsNullOrEmpty(concept)) throw new ArgumentNullException(nameof(concept));
            Concept = concept;
        }
    }
}
