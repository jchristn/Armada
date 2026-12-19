namespace Armada.Core.Services.Releases
{
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core.Enums;

    /// <summary>
    /// Metrics and spans of releases (AG-8.34): <c>armada.publish.*</c>. They carry names and ids, and never a value.
    /// </summary>
    public static class PublishTelemetry
    {
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly ActivitySource _Source = new ActivitySource(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Releases = _Meter.CreateCounter<long>("armada.publish.releases.total", null, "Release pipelines that ended, by state and dry run");
        private static readonly Counter<long> _Stages = _Meter.CreateCounter<long>("armada.publish.stages.total", null, "Stages a release pipeline entered");
        private static readonly Counter<long> _Intents = _Meter.CreateCounter<long>("armada.publish.intents.total", null, "Publish intents that reached a state, by registry kind");
        private static readonly Counter<long> _Settled = _Meter.CreateCounter<long>("armada.publish.settlements.total", null, "Publish intents settled by a probe, by what it meant");
        private static readonly Counter<long> _Probes = _Meter.CreateCounter<long>("armada.publish.probes.total", null, "Questions to registries, by kind and answer");
        private static readonly Counter<long> _Blocked = _Meter.CreateCounter<long>("armada.publish.blocked.total", null, "Publishes refused, by the condition that did not hold");
        private static readonly Counter<long> _Approvals = _Meter.CreateCounter<long>("armada.publish.approvals.total", null, "Release approvals answered or closed, by kind and state");
        private static readonly Counter<long> _KeysSuspect = _Meter.CreateCounter<long>("armada.publish.keys.suspect.total", null, "Registry keys a registry refused during a publish");
        private static readonly Counter<long> _Attempts = _Meter.CreateCounter<long>("armada.publish.attempts.total", null, "Packages a release tried to publish, by registry kind and outcome");
        private static readonly Histogram<double> _Seconds = _Meter.CreateHistogram<double>("armada.publish.duration", "s", "From the start of a push to its outcome", null, TelemetryBuckets.Work);
        private static readonly Histogram<double> _ConfirmSeconds = _Meter.CreateHistogram<double>("armada.publish.confirm.duration", "s", "From the push to the registry serving the version with the right digest", null, TelemetryBuckets.Work);

        /// <summary>
        /// Start a span.
        /// </summary>
        /// <param name="name">Name after <c>publish.</c>.</param>
        /// <param name="lineageId">Lineage whose trace it belongs to, or null.</param>
        /// <param name="releaseId">Release, or null.</param>
        /// <param name="registry">Name of the registry, or null.</param>
        /// <param name="package">Package, or null.</param>
        /// <returns>The span, or null when nobody listens.</returns>
        public static Activity? StartSpan(string name, string? lineageId, string? releaseId, string? registry = null, string? package = null)
        {
            Activity? span = LineageTrace.Start("publish." + name, new RunWork { LineageId = lineageId });
            if (span == null && lineageId == null) span = _Source.StartActivity("publish." + name, ActivityKind.Internal);
            if (releaseId != null) span?.SetTag("armada.release.id", releaseId);
            if (registry != null) span?.SetTag("armada.registry.name", registry);
            if (package != null) span?.SetTag("armada.package", package);
            return span;
        }

        /// <summary>
        /// Count a pipeline that ended.
        /// </summary>
        /// <param name="state">State.</param>
        /// <param name="dryRun">Whether it was a dry run.</param>
        public static void Ended(ReleaseRunStateEnum state, bool dryRun)
        {
            _Releases.Add(1, new TagList { { "state", TelemetryLabel.Of<ReleaseRunStateEnum>(state) }, { "dry_run", dryRun } });
        }

        /// <summary>
        /// Count a stage.
        /// </summary>
        /// <param name="stage">Stage.</param>
        public static void Entered(ReleaseStageEnum stage)
        {
            _Stages.Add(1, new TagList { { "stage", TelemetryLabel.Of<ReleaseStageEnum>(stage) } });
        }

        /// <summary>
        /// Count an intent that reached a state.
        /// </summary>
        /// <param name="kind">Kind of the registry.</param>
        /// <param name="state">State.</param>
        public static void Reached(RegistryKindEnum kind, PublishIntentStateEnum state)
        {
            _Intents.Add(1, new TagList { { "kind", TelemetryLabel.Of<RegistryKindEnum>(kind) }, { "state", TelemetryLabel.Of<PublishIntentStateEnum>(state) } });
        }

        /// <summary>
        /// Count an intent that a probe settled.
        /// </summary>
        /// <param name="settlement">What the probe meant.</param>
        public static void Settled(PublishSettlementEnum settlement)
        {
            _Settled.Add(1, new TagList { { "settlement", TelemetryLabel.Of<PublishSettlementEnum>(settlement) } });
        }

        /// <summary>
        /// Count a question to a registry.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <param name="state">Answer.</param>
        public static void Probed(RegistryKindEnum kind, RegistryVersionStateEnum state)
        {
            _Probes.Add(1, new TagList { { "kind", TelemetryLabel.Of<RegistryKindEnum>(kind) }, { "answer", TelemetryLabel.Of<RegistryVersionStateEnum>(state) } });
        }

        /// <summary>
        /// Count a refused publish.
        /// </summary>
        /// <param name="condition">Condition that did not hold.</param>
        public static void Blocked(ReleaseConditionEnum condition)
        {
            _Blocked.Add(1, new TagList { { "condition", TelemetryLabel.Of<ReleaseConditionEnum>(condition) } });
        }

        /// <summary>
        /// Count an approval that was answered or closed.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <param name="state">State.</param>
        public static void Approval(ReleaseApprovalKindEnum kind, ReleaseApprovalStateEnum state)
        {
            _Approvals.Add(1, new TagList { { "kind", TelemetryLabel.Of<ReleaseApprovalKindEnum>(kind) }, { "state", TelemetryLabel.Of<ReleaseApprovalStateEnum>(state) } });
        }

        /// <summary>
        /// Count a key that a registry refused.
        /// </summary>
        /// <param name="kind">Kind.</param>
        public static void KeySuspect(RegistryKindEnum kind)
        {
            _KeysSuspect.Add(1, new TagList { { "kind", TelemetryLabel.Of<RegistryKindEnum>(kind) } });
        }

        /// <summary>
        /// Record how long a registry took to serve a version.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <param name="seconds">Seconds.</param>
        public static void Confirmed(RegistryKindEnum kind, double seconds)
        {
            _ConfirmSeconds.Record(seconds, new TagList { { "kind", TelemetryLabel.Of<RegistryKindEnum>(kind) } });
        }

        /// <summary>
        /// Count what came of publishing one package.
        /// </summary>
        /// <param name="kind">Kind of the registry.</param>
        /// <param name="outcome">What came of it.</param>
        /// <param name="seconds">Time since the push began, or null when it is not known.</param>
        public static void Attempted(RegistryKindEnum kind, PublishAttemptOutcomeEnum outcome, double? seconds)
        {
            TagList tags = new TagList { { "registry", TelemetryLabel.Of<RegistryKindEnum>(kind) }, { "outcome", TelemetryLabel.Of<PublishAttemptOutcomeEnum>(outcome) } };
            _Attempts.Add(1, tags);
            if (seconds.HasValue) _Seconds.Record(seconds.Value < 0 ? 0 : seconds.Value, tags);
        }
    }
}
