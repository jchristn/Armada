namespace Armada.Core.Models
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Registers or changes a tool server (AG-6.10). On a change, a field left out is kept.
    /// </summary>
    public class ToolServerRequest
    {
        /// <summary>
        /// Name: letters, digits, dash and underscore, unique in the tenant, not starting with "armada".
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// What the server is for.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// Stdio or Http. Required when registering.
        /// </summary>
        public ToolServerTransportEnum? Transport { get; set; } = null;

        /// <summary>
        /// The command, for Stdio.
        /// </summary>
        public string? Command { get; set; } = null;

        /// <summary>
        /// Arguments of the command.
        /// </summary>
        [CollectionBound(ToolServer.MaxListItems, Reason = "ToolServerService refuses more")]
        public List<string>? Arguments { get; set; } = null;

        /// <summary>
        /// The address, for Http.
        /// </summary>
        public string? Url { get; set; } = null;

        /// <summary>
        /// Environment variables as secret references.
        /// </summary>
        [CollectionBound(ToolServer.MaxListItems, Reason = "ToolServerService refuses more")]
        public List<ToolServerSecretReference>? Environment { get; set; } = null;

        /// <summary>
        /// Headers as secret references.
        /// </summary>
        [CollectionBound(ToolServer.MaxListItems, Reason = "ToolServerService refuses more")]
        public List<ToolServerSecretReference>? Headers { get; set; } = null;

        /// <summary>
        /// The tools a run may call; empty allows all.
        /// </summary>
        [CollectionBound(ToolServer.MaxListItems, Reason = "ToolServerService refuses more")]
        public List<string>? AllowedTools { get; set; } = null;

        /// <summary>
        /// Where it may run: "admiral" and Harbor ids. Defaults to the Admiral.
        /// </summary>
        [CollectionBound(ToolServer.MaxListItems, Reason = "ToolServerService refuses more")]
        public List<string>? Hosts { get; set; } = null;

        /// <summary>
        /// ReadOnly, Writes or Outward. Required when registering.
        /// </summary>
        public ToolServerEffectClassEnum? EffectClass { get; set; } = null;
    }
}
