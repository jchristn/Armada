namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One closed lineage in numbers: where it came from, what it took and how it ended (AG-9.2).
    /// </summary>
    public class LineageSummary
    {
        /// <summary>Unique identifier.</summary>
        public string Id { get; set; } = "";

        /// <summary>Tenant ID.</summary>
        public string TenantId { get; set; } = "";

        /// <summary>The lineage.</summary>
        public string LineageId { get; set; } = "";

        /// <summary>The first lineage of its root.</summary>
        public string RootLineageId { get; set; } = "";

        /// <summary>True when it is its own root. A root counts everything that was opened under it.</summary>
        public bool IsRoot { get; set; } = true;

        /// <summary>What opened it.</summary>
        public LineageRootKindEnum RootKind { get; set; } = LineageRootKindEnum.Person;

        /// <summary>The root executive, "direct" when no executive was involved.</summary>
        public string? ExecutiveId { get; set; } = null;

        /// <summary>The employee it was opened for.</summary>
        public string? RootEmployeeId { get; set; } = null;

        /// <summary>How it ended.</summary>
        public LineageOutcomeEnum Outcome { get; set; } = LineageOutcomeEnum.Finished;

        /// <summary>Employees that took part.</summary>
        public long Employees { get; set; } = 0;

        /// <summary>Highest hop.</summary>
        public long HighestHop { get; set; } = 0;

        /// <summary>Greatest depth.</summary>
        public long GreatestDepth { get; set; } = 0;

        /// <summary>Turns.</summary>
        public long Turns { get; set; } = 0;

        /// <summary>Missions.</summary>
        public long Missions { get; set; } = 0;

        /// <summary>Missions that failed.</summary>
        public long MissionsFailed { get; set; } = 0;

        /// <summary>Rework rounds.</summary>
        public long ReworkRounds { get; set; } = 0;

        /// <summary>Findings raised.</summary>
        public long Findings { get; set; } = 0;

        /// <summary>Guards that tripped.</summary>
        public long GuardTrips { get; set; } = 0;

        /// <summary>Acts of people that count as attention.</summary>
        public long HumanActs { get; set; } = 0;

        /// <summary>Those acts without release approvals. Zero makes the lineage autonomous.</summary>
        public long ActsBeyondRelease { get; set; } = 0;

        /// <summary>Changes that landed.</summary>
        public long Landed { get; set; } = 0;

        /// <summary>Tokens.</summary>
        public long Tokens { get; set; } = 0;

        /// <summary>Tokens spent in turns, not in missions.</summary>
        public long CoordinationTokens { get; set; } = 0;

        /// <summary>API-equivalent cost of the priced tokens, in millionths of a US dollar.</summary>
        public long CostMicros { get; set; } = 0;

        /// <summary>Tokens with no known price.</summary>
        public long UnpricedTokens { get; set; } = 0;

        /// <summary>When it opened.</summary>
        public DateTime OpenedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>When it closed.</summary>
        public DateTime ClosedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>When this row was written.</summary>
        public DateTime RolledUtc { get; set; } = DateTime.UtcNow;

        /// <summary>From opening to closing, in milliseconds.</summary>
        public long DurationMs => Math.Max(0, (long)(ClosedUtc - OpenedUtc).TotalMilliseconds);
    }
}
