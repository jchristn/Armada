namespace Armada.Core.Services
{
    using System.Diagnostics;
    using System.Diagnostics.Metrics;
    using Armada.Core.Enums;

    /// <summary>
    /// <c>armada.memory.writes.total</c> and <c>armada.memory.injected_tokens</c> on the Armada meter (AG-5.28). Labels are the
    /// scope and the origin; no id becomes a label.
    /// </summary>
    public static class MemoryTelemetry
    {
        /// <summary>
        /// Written by a person.
        /// </summary>
        public const string OriginPerson = "person";

        /// <summary>
        /// Written by an employee's run.
        /// </summary>
        public const string OriginRun = "run";

        /// <summary>
        /// Written by the Recorder when a lineage closed.
        /// </summary>
        public const string OriginLesson = "lesson";

        /// <summary>
        /// Pinned notes placed in a mission's prompt.
        /// </summary>
        public const string OriginMission = "mission";

        /// <summary>
        /// Pinned notes placed in a turn's prompt.
        /// </summary>
        public const string OriginTurn = "turn";

        private static readonly Meter _Meter = new Meter(ArmadaMetrics.MeterName);
        private static readonly Counter<long> _Writes = _Meter.CreateCounter<long>("armada.memory.writes.total", null, "Memory writes, by scope and origin");
        private static readonly Histogram<long> _Injected = _Meter.CreateHistogram<long>("armada.memory.injected_tokens", "{token}", "Estimated tokens of pinned notes placed in a prompt, by scope and origin");

        /// <summary>
        /// Count a write.
        /// </summary>
        /// <param name="scope">Scope of the memory.</param>
        /// <param name="origin">One of the origin constants.</param>
        public static void Written(MemoryScopeEnum scope, string origin)
        {
            _Writes.Add(1, new TagList { { "scope", TelemetryLabel.Name(scope) }, { "origin", Origin(origin) } });
        }

        /// <summary>
        /// Record the pinned notes of one scope placed in a prompt.
        /// </summary>
        /// <param name="scope">Scope of the notes.</param>
        /// <param name="origin">OriginMission or OriginTurn.</param>
        /// <param name="characters">Characters placed.</param>
        public static void Injected(MemoryScopeEnum scope, string origin, int characters)
        {
            if (characters <= 0) return;
            _Injected.Record((characters + 3) / 4, new TagList { { "scope", TelemetryLabel.Name(scope) }, { "origin", Origin(origin) } });
        }

        private static string Origin(string origin)
        {
            return origin == OriginPerson || origin == OriginRun || origin == OriginLesson || origin == OriginMission || origin == OriginTurn ? origin : TelemetryLabel.Other;
        }
    }
}
