namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// An MCP server registered with Armada that employees can be granted (AG-6.10, docs/TOOL_SERVERS.md). A run of an
    /// employee that holds a grant gets the server in its own MCP configuration, and the harness talks to it directly, so
    /// what it answers never passes through Armada.
    /// </summary>
    public class ToolServer
    {
        #region Public-Members

        /// <summary>
        /// The host name that means the Admiral itself in <see cref="Hosts"/>. Any other entry is a Harbor id.
        /// </summary>
        public const string AdmiralHost = "admiral";

        /// <summary>
        /// Longest name.
        /// </summary>
        public const int MaxNameLength = 64;

        /// <summary>
        /// Longest description.
        /// </summary>
        public const int MaxDescriptionLength = 1000;

        /// <summary>
        /// Most arguments, variables, headers, tools or hosts in one list.
        /// </summary>
        public const int MaxListItems = 64;

        /// <summary>
        /// Most tools a probe keeps.
        /// </summary>
        public const int MaxProbedTools = 1000;

        /// <summary>
        /// Unique identifier (prefix: tls_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.ToolServerIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Name, unique in the tenant: letters, digits, dash and underscore. It is the server's name in a run's MCP
        /// configuration, so it never starts with "armada".
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// What the server is for, or null.
        /// </summary>
        public string? Description { get; set; } = null;

        /// <summary>
        /// How it is reached.
        /// </summary>
        public ToolServerTransportEnum Transport { get; set; } = ToolServerTransportEnum.Stdio;

        /// <summary>
        /// The command a host starts, for <see cref="ToolServerTransportEnum.Stdio"/>.
        /// </summary>
        public string? Command { get; set; } = null;

        /// <summary>
        /// Arguments of the command.
        /// </summary>
        [CollectionBound(MaxListItems, Reason = "ToolServerService refuses more")]
        public List<string> Arguments { get; set; } = new List<string>();

        /// <summary>
        /// The streamable HTTP address, for <see cref="ToolServerTransportEnum.Http"/>. The outbound address policy checks it.
        /// </summary>
        public string? Url { get; set; } = null;

        /// <summary>
        /// Environment variables of the command, each given as a reference to a secret in the vault, never a value.
        /// </summary>
        [CollectionBound(MaxListItems, Reason = "ToolServerService refuses more")]
        public List<ToolServerSecretReference> Environment { get; set; } = new List<ToolServerSecretReference>();

        /// <summary>
        /// Request headers of the address, each given as a reference to a secret in the vault, never a value.
        /// </summary>
        [CollectionBound(MaxListItems, Reason = "ToolServerService refuses more")]
        public List<ToolServerSecretReference> Headers { get; set; } = new List<ToolServerSecretReference>();

        /// <summary>
        /// The tools a run may call. Empty allows every tool the server lists.
        /// </summary>
        [CollectionBound(MaxListItems, Reason = "ToolServerService refuses more")]
        public List<string> AllowedTools { get; set; } = new List<string>();

        /// <summary>
        /// Where it may run: <see cref="AdmiralHost"/> and Harbor ids (hbr_).
        /// </summary>
        [CollectionBound(MaxListItems, Reason = "ToolServerService refuses more")]
        public List<string> Hosts { get; set; } = new List<string> { AdmiralHost };

        /// <summary>
        /// What its tools can do, as a person assigned it.
        /// </summary>
        public ToolServerEffectClassEnum EffectClass { get; set; } = ToolServerEffectClassEnum.ReadOnly;

        /// <summary>
        /// What the last probe found.
        /// </summary>
        public ToolServerHealthEnum Health { get; set; } = ToolServerHealthEnum.Unknown;

        /// <summary>
        /// What the last probe said, or null.
        /// </summary>
        public string? HealthMessage { get; set; } = null;

        /// <summary>
        /// The tools the last probe listed.
        /// </summary>
        [CollectionBound(MaxProbedTools, Reason = "A probe keeps the first MaxProbedTools")]
        public List<string> ProbedTools { get; set; } = new List<string>();

        /// <summary>
        /// When it was last probed, or null.
        /// </summary>
        public DateTime? LastProbeUtc { get; set; } = null;

        /// <summary>
        /// Who registered it.
        /// </summary>
        public string? CreatedByUserId { get; set; } = null;

        /// <summary>
        /// Created.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Whether it needs a secret to start. Such a server can be registered and granted, and is not launched until
        /// secrets reach tool servers (AG-8.4).
        /// </summary>
        [JsonIgnore]
        public bool NeedsSecret
        {
            get { return Environment.Count > 0 || Headers.Count > 0; }
        }

        /// <summary>
        /// Where the server is reached, for a person: the command line or the address.
        /// </summary>
        [JsonIgnore]
        public string Endpoint
        {
            get
            {
                if (Transport == ToolServerTransportEnum.Http) return Url ?? "";
                return Arguments.Count == 0 ? (Command ?? "") : Command + " " + String.Join(" ", Arguments);
            }
        }

        #endregion
    }
}
