namespace Armada.Server.A2A
{
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core;
    using Armada.Core.Services;

    /// <summary>
    /// The <c>armada.a2a.*</c> instruments on the Armada meter: requests by method, tasks by outcome, push deliveries by
    /// outcome, and card reads by kind. No id becomes a label.
    /// </summary>
    internal static class A2ATelemetry
    {
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Requests = _Meter.CreateCounter<long>("armada.a2a.requests.total", null, "A2A requests, by method");
        private static readonly Counter<long> _Tasks = _Meter.CreateCounter<long>("armada.a2a.tasks.total", null, "A2A tasks, by outcome");
        private static readonly Counter<long> _Pushes = _Meter.CreateCounter<long>("armada.a2a.push.deliveries.total", null, "A2A push notification attempts, by outcome");
        private static readonly Counter<long> _Cards = _Meter.CreateCounter<long>("armada.a2a.cards.total", null, "Agent Card reads, by kind");
        private static readonly string[] _Methods = { "SendMessage", "CancelTask", "Card", "ExtendedCard", "Directory", "KeySet", "Other" };
        private static readonly string[] _Outcomes = { "accepted", "rejected", "completed", "failed", "canceled", "inputrequired", "authrequired", "succeeded", "retrying", "abandoned", "public", "tenant", "extended" };

        internal static void Request(string method)
        {
            _Requests.Add(1, new TagList { { "method", Label(method, _Methods) } });
        }

        internal static void Task(string outcome)
        {
            _Tasks.Add(1, new TagList { { "outcome", Label(outcome, _Outcomes) } });
        }

        internal static void Push(string outcome)
        {
            _Pushes.Add(1, new TagList { { "outcome", Label(outcome, _Outcomes) } });
        }

        internal static void Card(string kind)
        {
            _Cards.Add(1, new TagList { { "kind", Label(kind, _Outcomes) } });
        }

        private static string Label(string value, string[] known)
        {
            foreach (string item in known) if (item == value) return value;
            return TelemetryLabel.Other;
        }
    }
}
