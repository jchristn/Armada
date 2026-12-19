namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One tool server as a run's MCP configuration receives it (AG-6.10). The runtime adapter writes it in the form its
    /// harness reads and removes it when the run ends.
    /// </summary>
    public class ToolServerLaunchEntry
    {
        /// <summary>
        /// The server.
        /// </summary>
        public string ToolServerId { get; set; } = "";

        /// <summary>
        /// Its name in the configuration.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// How it is reached.
        /// </summary>
        public ToolServerTransportEnum Transport { get; set; } = ToolServerTransportEnum.Stdio;

        /// <summary>
        /// The command, for Stdio.
        /// </summary>
        public string? Command { get; set; } = null;

        /// <summary>
        /// Arguments of the command.
        /// </summary>
        [CollectionBound(ToolServer.MaxListItems, Reason = "Copied from one tool server")]
        public List<string> Arguments { get; set; } = new List<string>();

        /// <summary>
        /// The address, for Http.
        /// </summary>
        public string? Url { get; set; } = null;

        /// <summary>
        /// The tools a run may call; empty allows all.
        /// </summary>
        [CollectionBound(ToolServer.MaxListItems, Reason = "Copied from one tool server")]
        public List<string> AllowedTools { get; set; } = new List<string>();

        /// <summary>
        /// Tools the last probe found that are not allowed, for a harness that can only be told what to leave out.
        /// </summary>
        [CollectionBound(ToolServer.MaxProbedTools, Reason = "A subset of the probed tools")]
        public List<string> DeniedTools { get; set; } = new List<string>();

        /// <summary>
        /// What its tools can do.
        /// </summary>
        public ToolServerEffectClassEnum EffectClass { get; set; } = ToolServerEffectClassEnum.ReadOnly;

        /// <summary>
        /// Variables that hold granted secrets. They go to the server alone, in a configuration file private to the run.
        /// </summary>
        [JsonIgnore]
        [CollectionBound(ToolServer.MaxListItems, Reason = "Copied from one tool server")]
        public Dictionary<string, string> SecretEnvironment { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// Headers that hold granted secrets.
        /// </summary>
        [JsonIgnore]
        [CollectionBound(ToolServer.MaxListItems, Reason = "Copied from one tool server")]
        public Dictionary<string, string> SecretHeaders { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);
    }
}
