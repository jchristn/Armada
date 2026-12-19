namespace Armada.Core.Services.Publishing
{
    using System.Collections.Generic;
    using System.Diagnostics.Metrics;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// Counts what a release sets going outside its own repository (AG-8.34, docs/TELEMETRY.md): dependent updates, outward posts
    /// and release workflows. A tag carries a state or a kind, never a name, a channel or a text.
    /// </summary>
    internal static class PublishingTelemetry
    {
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Propagations = _Meter.CreateCounter<long>("armada.publish.propagations.total", "{propagation}", "Propagations opened");
        private static readonly Counter<long> _Targets = _Meter.CreateCounter<long>("armada.publish.propagation.targets.total", "{repository}", "Repositories in opened propagations, by state when it opened");
        private static readonly Counter<long> _Updates = _Meter.CreateCounter<long>("armada.publish.propagation.updates.total", "{repository}", "Repositories a propagation finished with, by outcome");
        private static readonly Counter<long> _Posts = _Meter.CreateCounter<long>("armada.publish.outward.posts.total", "{post}", "Outward posts, by kind and state");
        private static readonly Counter<long> _Workflows = _Meter.CreateCounter<long>("armada.publish.workflows.total", "{release}", "Releases that a workflow published, by state when it ended");

        internal static void RecordPropagation(Propagation propagation)
        {
            _Propagations.Add(1);
            foreach (PropagationTarget target in propagation.Targets) _Targets.Add(1, new KeyValuePair<string, object?>("state", TelemetryLabel.Name(target.State)));
        }

        internal static void RecordUpdate(PropagationTargetStateEnum outcome)
        {
            _Updates.Add(1, new KeyValuePair<string, object?>("outcome", TelemetryLabel.Of<PropagationTargetStateEnum>(outcome)));
        }

        internal static void RecordPost(OutwardPost post)
        {
            _Posts.Add(1, new KeyValuePair<string, object?>("kind", TelemetryLabel.Name(post.Kind)), new KeyValuePair<string, object?>("state", TelemetryLabel.Name(post.State)));
        }

        internal static void RecordWorkflow(ReleaseWorkflow workflow)
        {
            _Workflows.Add(1, new KeyValuePair<string, object?>("state", TelemetryLabel.Name(workflow.State)));
        }
    }
}
