namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// The track record of an employee for one duty, captain, model and revision. Counts are exact. Weights are the same sums
    /// with each outcome halved every <see cref="HalfLifeDays"/> up to <see cref="WeightedAtUtc"/>.
    /// </summary>
    public class EmployeeTrackRecord
    {
        /// <summary>
        /// Employee the work is counted for.
        /// </summary>
        public string EmployeeId { get; set; } = "";

        /// <summary>
        /// Duty the employee did.
        /// </summary>
        public DutyEnum Duty { get; set; } = DutyEnum.General;

        /// <summary>
        /// Captain that did the work, when known.
        /// </summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>
        /// Identity key of the model profile.
        /// </summary>
        public string ProfileKey { get; set; } = "";

        /// <summary>
        /// Revision of the employee, when known.
        /// </summary>
        public string? RevisionId { get; set; } = null;

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Model name for display.
        /// </summary>
        public string? Model { get; set; } = null;

        /// <summary>
        /// Attempts that count.
        /// </summary>
        public long SampleCount { get; set; } = 0;

        /// <summary>
        /// Attempts that completed and passed their stage check.
        /// </summary>
        public long SuccessCount { get; set; } = 0;

        /// <summary>
        /// Attempts that changed nothing.
        /// </summary>
        public long NoOpCount { get; set; } = 0;

        /// <summary>
        /// Attempts without a tool call failure.
        /// </summary>
        public long ToolValidCount { get; set; } = 0;

        /// <summary>
        /// Attempts that needed an output repair.
        /// </summary>
        public long RepairCount { get; set; } = 0;

        /// <summary>
        /// Judge verdicts on the work.
        /// </summary>
        public long JudgedCount { get; set; } = 0;

        /// <summary>
        /// Judge verdicts that passed the work.
        /// </summary>
        public long JudgePassCount { get; set; } = 0;

        /// <summary>
        /// Attempts that count, weighted by age.
        /// </summary>
        public double SampleWeight { get; set; } = 0;

        /// <summary>
        /// Attempts that completed and passed their stage check, weighted by age.
        /// </summary>
        public double SuccessWeight { get; set; } = 0;

        /// <summary>
        /// Attempts that changed nothing, weighted by age.
        /// </summary>
        public double NoOpWeight { get; set; } = 0;

        /// <summary>
        /// Attempts without a tool call failure, weighted by age.
        /// </summary>
        public double ToolValidWeight { get; set; } = 0;

        /// <summary>
        /// Attempts that needed an output repair, weighted by age.
        /// </summary>
        public double RepairWeight { get; set; } = 0;

        /// <summary>
        /// Judge verdicts on the work, weighted by age.
        /// </summary>
        public double JudgedWeight { get; set; } = 0;

        /// <summary>
        /// Judge verdicts that passed the work, weighted by age.
        /// </summary>
        public double JudgePassWeight { get; set; } = 0;

        /// <summary>
        /// Days after which an outcome counts half.
        /// </summary>
        public int HalfLifeDays { get; set; } = 1;

        /// <summary>
        /// When the weights were computed.
        /// </summary>
        public DateTime WeightedAtUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When the first counted attempt ended.
        /// </summary>
        public DateTime FirstOutcomeUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When the last counted attempt ended.
        /// </summary>
        public DateTime LastOutcomeUtc { get; set; } = DateTime.UtcNow;
    }
}
