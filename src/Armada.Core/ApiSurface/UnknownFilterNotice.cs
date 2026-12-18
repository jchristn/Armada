namespace Armada.Core.ApiSurface
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The refusal of a list query that names a filter the list does not take (code <see cref="UnknownFilterCode"/>). REST
    /// sends it as the Data of a 400, the WebSocket as the data of the command's error, and MCP names the same in its
    /// message.
    /// </summary>
    public sealed class UnknownFilterNotice
    {
        #region Public-Members

        /// <summary>
        /// The code of the refusal.
        /// </summary>
        public const string UnknownFilterCode = "UnknownFilter";

        /// <summary>
        /// Always <see cref="UnknownFilterCode"/>.
        /// </summary>
        public string Code { get; set; } = UnknownFilterCode;

        /// <summary>
        /// The filter the list does not take, as the caller spelled it.
        /// </summary>
        public string Filter { get; set; } = String.Empty;

        /// <summary>
        /// The list: "METHOD template" for REST, the entity type for MCP's enumerate.
        /// </summary>
        public string List { get; set; } = String.Empty;

        /// <summary>
        /// Where the filter was sent: query, body or arguments.
        /// </summary>
        public string Carrier { get; set; } = String.Empty;

        /// <summary>
        /// Every name the list takes there, paging included.
        /// </summary>
        public List<string> Declared { get; set; } = new List<string>();

        #endregion

        #region Public-Methods

        /// <summary>
        /// The message a person reads.
        /// </summary>
        /// <returns>Message.</returns>
        public string ToMessage()
        {
            string takes = Declared.Count == 0 ? "It takes none there." : "It takes " + String.Join(", ", Declared) + ".";
            return "The list " + List + " has no filter " + Filter + " in its " + Carrier + ". " + takes;
        }

        #endregion
    }
}
