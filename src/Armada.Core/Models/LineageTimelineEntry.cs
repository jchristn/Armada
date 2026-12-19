namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One entry of a lineage's timeline: a bar for a turn or a mission, a marker for everything else. It holds no message
    /// text.
    /// </summary>
    public class LineageTimelineEntry
    {
        /// <summary>What it is.</summary>
        public LineageTimelineKindEnum Kind { get; set; } = LineageTimelineKindEnum.Mission;

        /// <summary>Id of the turn, the mission, the finding, the escalation, the guard event or the act.</summary>
        public string Id { get; set; } = "";

        /// <summary>The lineage it belongs to: the one asked for, or one opened under it.</summary>
        public string LineageId { get; set; } = "";

        /// <summary>The employee whose row it is on, or null.</summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>Its name.</summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>Title of a mission, kind of a turn, severity of a finding, level of an escalation, guard, or kind of the item a person answered.</summary>
        public string Label { get; set; } = "";

        /// <summary>State, or the act.</summary>
        public string State { get; set; } = "";

        /// <summary>Hop, for a turn and a mission.</summary>
        public int? Hop { get; set; } = null;

        /// <summary>Depth, for a turn and a mission.</summary>
        public int? Depth { get; set; } = null;

        /// <summary>When it began.</summary>
        public DateTime StartUtc { get; set; } = DateTime.UtcNow;

        /// <summary>When it ended. Null while it runs or is open.</summary>
        public DateTime? EndUtc { get; set; } = null;
    }
}
