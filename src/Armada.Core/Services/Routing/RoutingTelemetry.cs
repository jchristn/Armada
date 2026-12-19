namespace Armada.Core.Services.Routing
{
    using System;
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Routing telemetry (AG-6.29): <c>armada.routing.choices.total</c>, one per attempt of a work stage, by who chose its captain
    /// (<c>source</c>: person, executive, planner, default, ladder), the captain's <c>tier</c>, the <c>size_band</c> of the work and the <c>outcome</c> (first_pass,
    /// tiered_up, rework, failed); and the lineage root kind that <c>armada.missions.queue_seconds</c> carries as <c>root</c>.
    /// </summary>
    public static class RoutingTelemetry
    {
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Choices = _Meter.CreateCounter<long>("armada.routing.choices.total", null, "Attempts of work stages by who chose the captain, its tier and the outcome");

        /// <summary>
        /// Label of the lineage root a mission waits under.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="mission">Mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The root kind in lower case (person, objective, schedule, trigger, peer), or "none" outside a lineage.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static async Task<string> RootLabelAsync(DatabaseDriver database, Mission mission, CancellationToken token = default)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (String.IsNullOrEmpty(mission.LineageId)) return "none";
            Lineage? lineage = await database.Lineages.ReadAsync(mission.LineageId, token).ConfigureAwait(false);
            return lineage == null ? TelemetryLabel.Other : TelemetryLabel.Of<LineageRootKindEnum>(lineage.RootKind);
        }

        /// <summary>
        /// Count one attempt of a work stage.
        /// </summary>
        /// <param name="outcome">The attempt as stored.</param>
        /// <param name="mission">Its mission.</param>
        /// <param name="slice">The slice it runs, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when outcome or mission is null.</exception>
        public static void Chosen(StageOutcome outcome, Mission mission, SliceFitFacts? slice = null)
        {
            if (outcome == null) throw new ArgumentNullException(nameof(outcome));
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (outcome.IsEvaluation || DutyCatalog.For(DutyResolver.Of(outcome)).RecoveryKind != RecoveryDutyKindEnum.Work) return;
            RoutingChooserEnum chooser = RoutingChoice.Of(mission, CaptainTargetResolver.Resolve(mission, null, null, CaptainSelectionStrategyEnum.MostRemainingAllowance), slice);
            _Choices.Add(1, new TagList
            {
                { "source", TelemetryLabel.Of<RoutingChooserEnum>(chooser) },
                { "tier", TelemetryLabel.Of<CaptainTierEnum>(outcome.CaptainTier) },
                { "size_band", outcome.SizeBand.HasValue ? TelemetryLabel.Of<SizeBandEnum>(outcome.SizeBand) : "unknown" },
                { "outcome", OutcomeOf(outcome, mission) }
            });
        }

        internal static string OutcomeOf(StageOutcome outcome, Mission mission)
        {
            bool passed = outcome.Disposition == StageDispositionEnum.Completed && outcome.StageCheckStatus != StageCheckStatusEnum.Failed;
            if (!passed) return "failed";
            if (mission.TierUpCount > 0) return "tiered_up";
            return outcome.Attempt <= 1 && outcome.ReworkRound == 0 ? "first_pass" : "rework";
        }
    }
}
