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
    }
}
