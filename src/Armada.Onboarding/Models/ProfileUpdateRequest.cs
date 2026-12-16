namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Profile update.
    /// </summary>
    public class ProfileUpdateRequest
    {
        /// <summary>
        /// First name.
        /// </summary>
        public string? FirstName { get; set; } = null;

        /// <summary>
        /// Last name.
        /// </summary>
        public string? LastName { get; set; } = null;
    }
}
