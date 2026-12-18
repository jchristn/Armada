namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// Base of the stored rows that carry the attribution columns.
    /// </summary>
    public abstract class AttributedRecord : IAttributedRecord
    {
        #region Public-Members

        /// <summary>
        /// Employee that did the work (emp_), or null when none did.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Revision the employee ran under (erv_), or null.
        /// </summary>
        public string? RevisionId { get; set; } = null;

        /// <summary>
        /// Root of the employee's tree at the time (emp_). Null with a trigger kind of Person is work a person started directly.
        /// </summary>
        public string? ExecutiveId { get; set; } = null;

        /// <summary>
        /// Lineage the work belongs to (lin_), or null.
        /// </summary>
        public string? LineageId { get; set; } = null;

        /// <summary>
        /// Objective the work was for (obj_), or null.
        /// </summary>
        public string? ObjectiveId { get; set; } = null;

        /// <summary>
        /// Duty of the work, or null.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// What started the work. Null on a row from before 2.0.0 whose employee is known.
        /// </summary>
        public WorkTriggerKindEnum? TriggerKind { get; set; } = null;

        /// <summary>
        /// Runtime login the work ran on (rlg_). Null is the host's default login, or no run at all.
        /// </summary>
        public string? LoginId { get; set; } = null;

        #endregion
    }
}
