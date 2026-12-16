namespace Armada.Onboarding.Models
{
    using Armada.Onboarding.Enums;

    /// <summary>
    /// Staff change of a case.
    /// </summary>
    public class StaffCaseUpdateRequest
    {
        /// <summary>
        /// Status.
        /// </summary>
        public SupportCaseStatusEnum? Status { get; set; } = null;

        /// <summary>
        /// Staff email, or empty to unassign.
        /// </summary>
        public string? AssignedTo { get; set; } = null;
    }
}
