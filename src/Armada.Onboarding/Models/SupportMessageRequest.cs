namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Reply on a case.
    /// </summary>
    public class SupportMessageRequest
    {
        /// <summary>
        /// Text.
        /// </summary>
        public string? Body { get; set; } = null;

        /// <summary>
        /// Internal note (staff only).
        /// </summary>
        public bool Internal { get; set; } = false;
    }
}
