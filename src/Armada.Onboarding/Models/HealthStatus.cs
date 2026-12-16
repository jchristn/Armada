namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Health response.
    /// </summary>
    public class HealthStatus
    {
        /// <summary>
        /// Status.
        /// </summary>
        public string Status { get; set; } = "Healthy";

        /// <summary>
        /// Service version.
        /// </summary>
        public string Version { get; set; } = "";
    }
}
