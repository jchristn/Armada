namespace Armada.Core.Services
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What <see cref="ControlTelemetry"/> counted last. Not changed once published.
    /// </summary>
    internal sealed class ControlCensus
    {
        internal Dictionary<AttentionItemKindEnum, long> Waiting { get; } = new Dictionary<AttentionItemKindEnum, long>();

        internal Dictionary<LineageRootKindEnum, long> Lineages { get; } = new Dictionary<LineageRootKindEnum, long>();

        internal Dictionary<AgentTaskStateEnum, long> InboundTasks { get; } = new Dictionary<AgentTaskStateEnum, long>();

        internal Dictionary<AgentTaskStateEnum, long> OutboundTasks { get; } = new Dictionary<AgentTaskStateEnum, long>();

        internal List<Freeze> Freezes { get; set; } = new List<Freeze>();
    }
}
