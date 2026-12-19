namespace Armada.Core.Services
{
    using System;
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Telemetry of guards, freezes and lineages on the Armada meter (AG-2.43). The gauges are in <see cref="ControlTelemetry"/>.
    /// No id or reason becomes a label.
    /// </summary>
    public static class LineageTelemetry
    {
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Trips = _Meter.CreateCounter<long>("armada.guards.trips.total", null, "Guard trips by guard and what the guard did");
        private static readonly Histogram<double> _Release = CreateSeconds("armada.guards.release.duration", "Time from a guard's freeze to its release");
        private static readonly Counter<long> _Freezes = _Meter.CreateCounter<long>("armada.freezes.total", null, "Freezes placed, by scope and origin");
        private static readonly Counter<long> _Closed = _Meter.CreateCounter<long>("armada.lineages.closed.total", null, "Lineages closed, by root and outcome");
        private static readonly Histogram<double> _Duration = CreateSeconds("armada.lineages.duration", "Time from the start of a lineage to its last work");
        private static readonly Histogram<long> _Hops = CreateCount("armada.lineages.hops", "Highest hop of a closed lineage");
        private static readonly Histogram<long> _Work = CreateCount("armada.lineages.work_items", "Turns and missions of a closed lineage");

        /// <summary>
        /// Count a guard that tripped.
        /// </summary>
        /// <param name="trip">Trip.</param>
        /// <exception cref="ArgumentNullException">Thrown when trip is null.</exception>
        public static void Tripped(GuardEvent trip)
        {
            ArgumentNullException.ThrowIfNull(trip);
            string action = trip.Action switch
            {
                GuardActionEnum.Refuse => "refused",
                GuardActionEnum.FreezeLineage => "frozen",
                GuardActionEnum.FreezeOrganization => "frozen",
                GuardActionEnum.FreezeThread => "frozen",
                GuardActionEnum.FreezeScope => "frozen",
                GuardActionEnum.RequestApproval => "escalated",
                GuardActionEnum.Escalate => "escalated",
                GuardActionEnum.Skip => "skipped",
                GuardActionEnum.Stop => "stopped",
                GuardActionEnum.CloseThread => "stopped",
                GuardActionEnum.ReturnOpen => "returned",
                GuardActionEnum.Warn => "warned",
                _ => TelemetryLabel.Other
            };
            _Trips.Add(1, new TagList { { "guard", TelemetryLabel.Of<GuardEnum>(trip.Guard) }, { "action", action } });
        }

        /// <summary>
        /// Count a freeze that was placed.
        /// </summary>
        /// <param name="freeze">Freeze.</param>
        /// <exception cref="ArgumentNullException">Thrown when freeze is null.</exception>
        public static void Placed(Freeze freeze)
        {
            ArgumentNullException.ThrowIfNull(freeze);
            _Freezes.Add(1, new TagList { { "scope", TelemetryLabel.Of<FreezeScopeEnum>(freeze.Scope) }, { "origin", TelemetryLabel.Of<FreezePlacerEnum>(freeze.PlacedBy) } });
        }

        /// <summary>
        /// Record how long a guard's freeze held work. The freeze of a person is not recorded.
        /// </summary>
        /// <param name="freeze">The released freeze.</param>
        /// <exception cref="ArgumentNullException">Thrown when freeze is null.</exception>
        public static void Released(Freeze freeze)
        {
            ArgumentNullException.ThrowIfNull(freeze);
            if (freeze.PlacedBy != FreezePlacerEnum.Guard || !freeze.ReleasedUtc.HasValue) return;
            _Release.Record(Math.Max(0, (UtcClock.ToUtc(freeze.ReleasedUtc.Value) - UtcClock.ToUtc(freeze.CreatedUtc)).TotalSeconds));
        }

        /// <summary>
        /// Count a lineage that was closed, with its size.
        /// </summary>
        /// <param name="lineage">Lineage.</param>
        /// <param name="byPerson">Whether a person closed it, rather than its work having finished.</param>
        /// <exception cref="ArgumentNullException">Thrown when lineage is null.</exception>
        public static void Closed(Lineage lineage, bool byPerson)
        {
            ArgumentNullException.ThrowIfNull(lineage);
            string root = TelemetryLabel.Of<LineageRootKindEnum>(lineage.RootKind);
            _Closed.Add(1, new TagList { { "root", root }, { "outcome", byPerson ? "closed_by_person" : "finished" } });
            TagList tags = new TagList { { "root", root } };
            _Hops.Record(lineage.HighestHop, tags);
            _Work.Record(lineage.TurnCount + lineage.MissionCount, tags);
            _Duration.Record(Math.Max(0, (UtcClock.ToUtc(lineage.LastActivityUtc) - UtcClock.ToUtc(lineage.CreatedUtc)).TotalSeconds), tags);
        }

        private static Histogram<double> CreateSeconds(string name, string description)
        {
            return _Meter.CreateHistogram<double>(name, "s", description, null,
                new InstrumentAdvice<double> { HistogramBucketBoundaries = new double[] { 10, 60, 300, 900, 3600, 14400, 43200, 86400, 259200, 604800, 1209600, 2592000 } });
        }

        private static Histogram<long> CreateCount(string name, string description)
        {
            return _Meter.CreateHistogram<long>(name, null, description, null, new InstrumentAdvice<long> { HistogramBucketBoundaries = new long[] { 0, 1, 2, 3, 5, 10, 20, 50, 100, 200, 500 } });
        }
    }
}
