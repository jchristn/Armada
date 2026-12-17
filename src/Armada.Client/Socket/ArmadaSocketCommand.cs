namespace Armada.Client.Socket
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The arguments of a WebSocket command. They fill the REST route the command maps to (docs/WEBSOCKET_API.md).
    /// </summary>
    public class ArmadaSocketCommand
    {
        #region Public-Members

        /// <summary>
        /// First parameter of the path: an id, or a name where the route takes one.
        /// </summary>
        public string? Id { get; set; } = null;

        /// <summary>
        /// Further parameters of the path by name.
        /// </summary>
        public Dictionary<string, string>? Path { get; set; } = null;

        /// <summary>
        /// Query string of the route, or the body of a list route.
        /// </summary>
        public object? Query { get; set; } = null;

        /// <summary>
        /// Body of the route.
        /// </summary>
        public object? Data { get; set; } = null;

        /// <summary>
        /// Entity type, for the enumerate command.
        /// </summary>
        public string? EntityType { get; set; } = null;

        /// <summary>
        /// Path of the backup to restore, on the Admiral's host.
        /// </summary>
        public string? FilePath { get; set; } = null;

        /// <summary>
        /// Path to write the backup to, on the Admiral's host.
        /// </summary>
        public string? OutputPath { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ArmadaSocketCommand()
        {
        }

        /// <summary>
        /// Instantiate for one entity.
        /// </summary>
        /// <param name="id">Id or name.</param>
        /// <param name="data">Body, or null.</param>
        public ArmadaSocketCommand(string id, object? data = null)
        {
            Id = id;
            Data = data;
        }

        #endregion
    }
}
