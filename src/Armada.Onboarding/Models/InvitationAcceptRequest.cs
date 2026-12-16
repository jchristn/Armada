namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Accept an invitation.
    /// </summary>
    public class InvitationAcceptRequest
    {
        /// <summary>
        /// Token from the email.
        /// </summary>
        public string? Token { get; set; } = null;

        /// <summary>
        /// First name.
        /// </summary>
        public string? FirstName { get; set; } = null;

        /// <summary>
        /// Last name.
        /// </summary>
        public string? LastName { get; set; } = null;

        /// <summary>
        /// Password.
        /// </summary>
        public string? Password { get; set; } = null;
    }
}
