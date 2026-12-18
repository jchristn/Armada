namespace Armada.Core.Services
{
    using System.Diagnostics;
    using System.Diagnostics.Metrics;

    /// <summary>
    /// <c>armada.directory.lookups.total</c> on the Armada meter (AG-3.28): directory searches, by who searched (a person or an
    /// employee's run) and whether anything was found. No id, name or search text becomes a label.
    /// </summary>
    public static class DirectoryTelemetry
    {
        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Lookups = _Meter.CreateCounter<long>("armada.directory.lookups.total", null, "Directory searches, by actor (person or employee) and outcome (found or none)");

        /// <summary>
        /// Count a directory search.
        /// </summary>
        /// <param name="byEmployee">True when an employee's run searched.</param>
        /// <param name="matches">How many employees matched.</param>
        public static void Lookup(bool byEmployee, long matches)
        {
            _Lookups.Add(1, new TagList { { "actor", byEmployee ? "employee" : "person" }, { "outcome", matches > 0 ? "found" : "none" } });
        }
    }
}
