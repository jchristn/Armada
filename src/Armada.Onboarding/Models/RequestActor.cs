namespace Armada.Onboarding.Models
{
    /// <summary>
    /// Who is acting, for the audit log.
    /// </summary>
    public class RequestActor
    {
        /// <summary>
        /// User, Staff or System.
        /// </summary>
        public string Type { get; set; } = "System";

        /// <summary>
        /// User or staff id.
        /// </summary>
        public string? Id { get; set; } = null;

        /// <summary>
        /// Email.
        /// </summary>
        public string? Email { get; set; } = null;

        /// <summary>
        /// Client address.
        /// </summary>
        public string? IpAddress { get; set; } = null;

        /// <summary>
        /// The background jobs.
        /// </summary>
        public static RequestActor System
        {
            get { return new RequestActor { Type = "System" }; }
        }
    }
}
