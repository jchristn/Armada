namespace Armada.Server.Mcp
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// One entity type of the MCP <c>enumerate</c> tool and the arguments it reads (<see cref="McpEnumerateFilters"/>).
    /// </summary>
    public sealed class McpEnumerateFilterSet
    {
        #region Public-Members

        /// <summary>
        /// Name of the type.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Other names of the type.
        /// </summary>
        public IReadOnlyList<string> Aliases { get; }

        /// <summary>
        /// Arguments the type reads besides entityType and paging.
        /// </summary>
        public IReadOnlyList<string> Filters { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <param name="aliases">Other names.</param>
        /// <param name="filters">Arguments.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public McpEnumerateFilterSet(string name, IReadOnlyList<string> aliases, IReadOnlyList<string> filters)
        {
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            Name = name;
            Aliases = aliases ?? throw new ArgumentNullException(nameof(aliases));
            Filters = filters ?? throw new ArgumentNullException(nameof(filters));
        }

        #endregion
    }
}
