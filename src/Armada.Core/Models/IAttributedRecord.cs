namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// A stored row that says who did the work it records, under whom, for what and at whose start. The values are written
    /// at the moment of work and never computed again, so a transfer or a rename does not rewrite history.
    /// </summary>
    public interface IAttributedRecord
    {
        /// <summary>Employee that did the work (emp_), or null when none did.</summary>
        string? EmployeeId { get; set; }

        /// <summary>Revision the employee ran under (erv_), or null.</summary>
        string? RevisionId { get; set; }

        /// <summary>Root of the employee's tree at the time (emp_). Null with a trigger kind of Person is work a person started directly.</summary>
        string? ExecutiveId { get; set; }

        /// <summary>Lineage the work belongs to (lin_), or null.</summary>
        string? LineageId { get; set; }

        /// <summary>Objective the work was for (obj_), or null.</summary>
        string? ObjectiveId { get; set; }

        /// <summary>Duty of the work, or null.</summary>
        DutyEnum? Duty { get; set; }

        /// <summary>What started the work. Null on a row from before 2.0.0 whose employee is known.</summary>
        WorkTriggerKindEnum? TriggerKind { get; set; }

        /// <summary>Runtime login the work ran on (rlg_). Null is the host's default login, or no run at all.</summary>
        string? LoginId { get; set; }
    }
}
