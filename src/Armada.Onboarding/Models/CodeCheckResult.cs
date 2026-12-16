namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Result of a sign-up code check.
    /// </summary>
    public class CodeCheckResult
    {
        /// <summary>
        /// Whether the code can be used.
        /// </summary>
        public bool Valid { get; set; } = false;

        /// <summary>
        /// Plan it grants.
        /// </summary>
        public string? PlanName { get; set; } = null;
    }
}
