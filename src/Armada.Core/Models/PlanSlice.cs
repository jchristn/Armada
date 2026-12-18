namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One slice of a plan as the Admiral keeps it (AG-6.2, AG-6.3): who was chosen to do it, on what, its estimate, its
    /// fit, and the mission that runs it once the plan is dispatched. A slice is named by its plan and its number.
    /// </summary>
    public class PlanSlice : IAttributedRecord
    {
        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The plan: the Plan stage mission (msn_ prefix), or the voyage (vyg_ prefix) a person or executive dispatched
        /// with slices.
        /// </summary>
        public string PlanId { get; set; } = "";

        /// <summary>
        /// The slice, counted from 1.
        /// </summary>
        public int SliceNumber { get; set; } = 1;

        /// <summary>
        /// Its title.
        /// </summary>
        public string? Title { get; set; } = null;

        /// <summary>
        /// Its duty.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// The employee chosen (emp_ prefix), or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Its name, or the name the plan gave.
        /// </summary>
        public string? EmployeeName { get; set; } = null;

        /// <summary>
        /// The captain target, or null.
        /// </summary>
        public CaptainTarget? CaptainTarget { get; set; } = null;

        /// <summary>
        /// The tier, or null.
        /// </summary>
        public CaptainTierEnum? Tier { get; set; } = null;

        /// <summary>
        /// The estimate, or null.
        /// </summary>
        public SliceEstimate? Estimate { get; set; } = null;

        /// <summary>
        /// The verifying employee as the plan named it, or null.
        /// </summary>
        public string? Verifier { get; set; } = null;

        /// <summary>
        /// The fit when last checked, or null.
        /// </summary>
        public SliceFitResultEnum? FitResult { get; set; } = null;

        /// <summary>
        /// Who chose the employee and captain.
        /// </summary>
        public SliceChoiceSourceEnum ChosenBy { get; set; } = SliceChoiceSourceEnum.Planner;

        /// <summary>
        /// The person who changed it, or null.
        /// </summary>
        public string? ChosenByUserId { get; set; } = null;

        /// <summary>
        /// The executive that changed it, or null.
        /// </summary>
        public string? ChosenByEmployeeId { get; set; } = null;

        /// <summary>
        /// Why it was changed, or null.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// The mission that runs the slice (msn_ prefix), once dispatched.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// The employee revision the slice ran with, once it has its mission.
        /// </summary>
        public string? RevisionId { get; set; } = null;

        /// <summary>
        /// The executive whose work this is, or null.
        /// </summary>
        public string? ExecutiveId { get; set; } = null;

        /// <summary>
        /// The lineage of the work.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// The objective the work serves, or null.
        /// </summary>
        public string? ObjectiveId { get; set; } = null;

        /// <summary>
        /// What started the work.
        /// </summary>
        public WorkTriggerKindEnum? TriggerKind { get; set; } = null;

        /// <summary>
        /// The login the slice was given to, or null when it names none.
        /// </summary>
        public string? LoginId { get; set; } = null;

        /// <summary>
        /// When it was first written.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it last changed.
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;
    }
}
