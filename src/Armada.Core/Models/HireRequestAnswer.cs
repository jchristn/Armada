namespace Armada.Core.Models
{
    /// <summary>
    /// A person's answer to a hire request. Approving with Hire set approves the hire as edited.
    /// </summary>
    public class HireRequestAnswer
    {
        /// <summary>
        /// The hire as the person edited it, or null to approve it as asked. Ignored on a denial.
        /// </summary>
        public HireRequest? Hire { get; set; } = null;

        /// <summary>
        /// Why, for the employee that asked.
        /// </summary>
        public string? Reason { get; set; } = null;

        /// <summary>
        /// The ArgumentsBasis of the hire request as the person read it, before any edit, or null. When the proposal asks for something else by now,
        /// the approval is refused with the code ProposalChanged and nothing runs. Every Armada client sends it.
        /// </summary>
        public string? ArgumentsBasis { get; set; } = null;
    }
}
