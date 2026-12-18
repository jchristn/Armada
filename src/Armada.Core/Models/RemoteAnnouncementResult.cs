namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// The answer to an announcement.
    /// </summary>
    public class RemoteAnnouncementResult
    {
        /// <summary>
        /// The draft employee, or the employee it already is.
        /// </summary>
        public string EmployeeId { get; set; } = String.Empty;

        /// <summary>
        /// Whether a person or an executive has accepted it into a tree.
        /// </summary>
        public bool Accepted { get; set; } = false;

        /// <summary>
        /// When it lapses unless announced again.
        /// </summary>
        public DateTime ExpiresUtc { get; set; } = DateTime.UtcNow;
    }
}
