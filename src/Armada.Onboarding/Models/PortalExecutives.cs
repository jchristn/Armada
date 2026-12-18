namespace Armada.Onboarding.Models
{
    /// <summary>
    /// What Getting started says about a tenant's executives.
    /// </summary>
    public class PortalExecutives
    {
        /// <summary>
        /// Name of the executive every tenant starts with, or null when the caller cannot see one.
        /// </summary>
        public string? BuiltInName { get; set; } = null;

        /// <summary>
        /// How many other executives the caller can talk to.
        /// </summary>
        public long Others { get; set; } = 0;
    }
}
