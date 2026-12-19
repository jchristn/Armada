namespace Armada.Core.Services
{
    using System.Collections.Generic;
    using System.Diagnostics.Metrics;
    using Armada.Core.Enums;

    /// <summary>
    /// Tool telemetry on the Armada meter (AG-6.29): <c>armada.tools.calls.total</c> by source (<c>armada</c> for Armada's own
    /// MCP tools, <c>tool_server</c> for a registered tool server where the harness reports the call) and outcome, and
    /// <c>armada.tool_servers.probes.total</c> by health. No name or id becomes a label.
    /// </summary>
    public static class ToolServerTelemetry
    {
        /// <summary>
        /// Source of a call to one of Armada's own tools.
        /// </summary>
        public const string ArmadaSource = "armada";

        /// <summary>
        /// Source of a call to a registered tool server.
        /// </summary>
        public const string ToolServerSource = "tool_server";

        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Calls = _Meter.CreateCounter<long>("armada.tools.calls.total", null, "MCP tool calls by source and outcome");
        private static readonly Counter<long> _Probes = _Meter.CreateCounter<long>("armada.tool_servers.probes.total", null, "Tool server probes by health");

        /// <summary>
        /// Whether a tool name a harness reports belongs to a tool server rather than to Armada or the harness itself: MCP
        /// tools are reported as <c>mcp__server__tool</c>, and no tool server's name contains "armada".
        /// </summary>
        /// <param name="toolName">Reported name.</param>
        /// <returns>True for a tool server's tool.</returns>
        public static bool IsToolServerTool(string? toolName)
        {
            return toolName != null && toolName.StartsWith("mcp__", System.StringComparison.Ordinal)
                && !toolName.StartsWith("mcp__armada", System.StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Count a tool call.
        /// </summary>
        /// <param name="source"><see cref="ArmadaSource"/> or <see cref="ToolServerSource"/>.</param>
        /// <param name="succeeded">Whether it succeeded.</param>
        public static void RecordCall(string source, bool succeeded)
        {
            _Calls.Add(1, new KeyValuePair<string, object?>("source", TelemetryLabel.Known(source, ArmadaSource, ToolServerSource)), new KeyValuePair<string, object?>("outcome", succeeded ? "ok" : "error"));
        }

        /// <summary>
        /// Count a probe.
        /// </summary>
        /// <param name="health">What it found.</param>
        public static void RecordProbe(ToolServerHealthEnum health)
        {
            _Probes.Add(1, new KeyValuePair<string, object?>("health", TelemetryLabel.Of<ToolServerHealthEnum>(health)));
        }
    }
}
