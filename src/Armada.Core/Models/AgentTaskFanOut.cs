namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Several assignments made in one act of assign_work, and the policy that joins them (AG-6.14). Each assignment is a task
    /// of its own; their results come back to the assigning employee as one completion notice when the fan-out closes.
    /// </summary>
    public class AgentTaskFanOut
    {
        /// <summary>
        /// Fan-out id (tfo_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.AgentTaskFanOutIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The employee that assigned the work.
        /// </summary>
        public string? CallerEmployeeId { get; set; } = null;

        /// <summary>
        /// The person the assigning run acts for, or null.
        /// </summary>
        public string? CallerUserId { get; set; } = null;

        /// <summary>
        /// The conversation of the assigning run, where the completion notice goes first.
        /// </summary>
        public string? CallerConversationId { get; set; } = null;

        /// <summary>
        /// Lineage of the assigning run.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// What each assignment asks for.
        /// </summary>
        public AgentTaskKindEnum Kind { get; set; } = AgentTaskKindEnum.Question;

        /// <summary>
        /// Title shared by the assignments.
        /// </summary>
        public string Title { get; set; } = String.Empty;

        /// <summary>
        /// Join policy.
        /// </summary>
        public JoinPolicyEnum Join { get; set; } = JoinPolicyEnum.All;

        /// <summary>
        /// Assignments that must complete: every one for All, one for Any, the quorum for Quorum.
        /// </summary>
        public int Required { get; set; } = 1;

        /// <summary>
        /// Assignments made.
        /// </summary>
        public int Branches { get; set; } = 0;

        /// <summary>
        /// When the fan-out times out if its policy is not met.
        /// </summary>
        public DateTime DeadlineUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Where it stands.
        /// </summary>
        public FanOutStateEnum State { get; set; } = FanOutStateEnum.Open;

        /// <summary>
        /// The joined results, once it closed.
        /// </summary>
        public string? ResultText { get; set; } = null;

        /// <summary>
        /// When it was made.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it closed, or null.
        /// </summary>
        public DateTime? CompletedUtc { get; set; } = null;
    }
}
