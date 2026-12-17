namespace Armada.Server.WebSocket
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// One entity type of the <c>enumerate</c> command and the list route it mirrors.
    /// </summary>
    public sealed class WebSocketEnumerateType
    {
        #region Public-Members

        /// <summary>
        /// Type name, as MCP's enumerate takes it.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// List route (POST), whose body is the message's query.
        /// </summary>
        public string Route { get; }

        /// <summary>
        /// Other names for the type.
        /// </summary>
        public IReadOnlyList<string> Aliases { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="name">Type name.</param>
        /// <param name="route">List route.</param>
        /// <param name="aliases">Other names.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null or empty.</exception>
        public WebSocketEnumerateType(string name, string route, IReadOnlyList<string> aliases)
        {
            if (String.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            if (String.IsNullOrEmpty(route)) throw new ArgumentNullException(nameof(route));
            Name = name;
            Route = route;
            Aliases = aliases ?? throw new ArgumentNullException(nameof(aliases));
        }

        #endregion
    }
}
