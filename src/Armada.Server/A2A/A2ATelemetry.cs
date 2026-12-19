namespace Armada.Server.A2A
{
    using System;
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core;
    using Armada.Core.Services;
    using Armada.Core.Services.Peers;

    /// <summary>
    /// The <c>armada.a2a.*</c> instruments on the Armada meter: tasks sent here, push
    /// deliveries, and the names of requests. No id becomes a label.
    /// </summary>
    internal static class A2ATelemetry
    {
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Pushes = _Meter.CreateCounter<long>("armada.a2a.push.deliveries.total", null, "A2A push notification attempts, by outcome");

        internal static void Push(string outcome)
        {
            _Pushes.Add(1, new TagList { { "outcome", TelemetryLabel.Known(outcome, "succeeded", "retrying", "abandoned") } });
        }

        internal static void Task(string state)
        {
            PeerTelemetry.Task(PeerTelemetry.Inbound, state);
        }

        // The method of a request, by its JSON-RPC body or, over HTTP+JSON, by its path.
        internal static string MethodOf(string verb, string rest, ReadOnlySpan<byte> body)
        {
            if (rest == "/" && verb == "POST") return A2ARpcMethod.Of(body);
            string path = rest.StartsWith("/v1/", StringComparison.Ordinal) ? rest.Substring(3) : rest;
            if (path.Contains("agent-card", StringComparison.Ordinal)) return "Card";
            if (path.Contains("extendedAgentCard", StringComparison.Ordinal)) return "ExtendedCard";
            if (path.Contains("pushNotificationConfigs", StringComparison.Ordinal)) return "PushNotificationConfig";
            if (path.EndsWith("message:send", StringComparison.Ordinal)) return "SendMessage";
            if (path.EndsWith("message:stream", StringComparison.Ordinal)) return "SendStreamingMessage";
            if (path.EndsWith(":cancel", StringComparison.Ordinal)) return "CancelTask";
            if (path.EndsWith(":subscribe", StringComparison.Ordinal)) return "SubscribeToTask";
            return path == "/tasks" ? "ListTasks" : path.StartsWith("/tasks/", StringComparison.Ordinal) ? "GetTask" : TelemetryLabel.Other;
        }
    }
}
