namespace Armada.Onboarding.Models
{
    using System;

    /// <summary>
    /// An audit log entry: who did what to which account.
    /// </summary>
    public class AuditEntry
    {
        /// <summary>
        /// Identifier (aud_ prefix).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Account the action was for.
        /// </summary>
        public string? AccountId { get; set; } = null;

        /// <summary>
        /// User, Staff or System.
        /// </summary>
        public string ActorType { get; set; } = "System";

        /// <summary>
        /// User or staff id.
        /// </summary>
        public string? ActorId { get; set; } = null;

        /// <summary>
        /// User or staff email.
        /// </summary>
        public string? ActorEmail { get; set; } = null;

        /// <summary>
        /// Who acted, for display: the actor's email, else the actor type.
        /// </summary>
        public string Actor
        {
            get { return String.IsNullOrEmpty(ActorEmail) ? ActorType : ActorEmail!; }
        }

        /// <summary>
        /// Action name, for example account.state or admiral.tenant.state.
        /// </summary>
        public string Action { get; set; } = "";

        /// <summary>
        /// Detail text (never secrets).
        /// </summary>
        public string? Detail { get; set; } = null;

        /// <summary>
        /// Client address.
        /// </summary>
        public string? IpAddress { get; set; } = null;

        /// <summary>
        /// Time.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
