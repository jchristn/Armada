namespace Armada.Core.Services.Peers
{
    using System.Diagnostics;
    using System.Diagnostics.Metrics;

    /// <summary>
    /// <c>armada.a2a.*</c> on the Armada meter for peers and remote employees (AG-4.32). No id becomes a label.
    /// </summary>
    public static class PeerTelemetry
    {
        /// <summary>
        /// A peer credential that matched no active peer.
        /// </summary>
        public const string Unknown = "unknown";

        /// <summary>
        /// A task a peer may send.
        /// </summary>
        public const string Admitted = "admitted";

        /// <summary>
        /// A task outside the peer's scope.
        /// </summary>
        public const string OutOfScope = "out_of_scope";

        /// <summary>
        /// A task over a rate.
        /// </summary>
        public const string RateLimited = "rate_limited";

        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _PeerTasks = _Meter.CreateCounter<long>("armada.a2a.peer_tasks.total", null, "Tasks peers asked to send, by outcome");
        private static readonly Counter<long> _AuthFailures = _Meter.CreateCounter<long>("armada.a2a.auth_failures.total", null, "Peer credentials that were refused");
        private static readonly Counter<long> _RemoteTasks = _Meter.CreateCounter<long>("armada.a2a.remote_tasks.total", null, "Tasks sent to remote employees, by protocol and outcome");
        private static readonly Histogram<double> _RemoteSeconds = _Meter.CreateHistogram<double>("armada.a2a.remote_task.duration", "s", "How long a task sent to a remote employee took");
        private static readonly Counter<long> _Cards = _Meter.CreateCounter<long>("armada.a2a.card_fetches.total", null, "Fetches of remote Agent Cards, by outcome");

        /// <summary>
        /// Count a task a peer asked to send.
        /// </summary>
        /// <param name="outcome">Admitted, OutOfScope or RateLimited.</param>
        public static void PeerTask(string outcome)
        {
            string label = outcome == Admitted || outcome == OutOfScope || outcome == RateLimited ? outcome : TelemetryLabel.Other;
            _PeerTasks.Add(1, new TagList { { "outcome", label } });
        }

        /// <summary>
        /// Count a refused peer credential.
        /// </summary>
        public static void AuthFailure()
        {
            _AuthFailures.Add(1, new TagList { { "reason", Unknown } });
        }

        /// <summary>
        /// Count a task sent to a remote employee and how long it took.
        /// </summary>
        /// <param name="protocol">A2A or Mcp.</param>
        /// <param name="state">The state it ended in.</param>
        /// <param name="seconds">Seconds it took.</param>
        public static void RemoteTask(string protocol, string state, double seconds)
        {
            TagList tags = new TagList { { "protocol", protocol }, { "state", state } };
            _RemoteTasks.Add(1, tags);
            _RemoteSeconds.Record(seconds, tags);
        }

        /// <summary>
        /// Count a card fetch.
        /// </summary>
        /// <param name="outcome">unchanged, changed, refused or failed.</param>
        public static void CardFetch(string outcome)
        {
            _Cards.Add(1, new TagList { { "outcome", outcome } });
        }
    }
}
