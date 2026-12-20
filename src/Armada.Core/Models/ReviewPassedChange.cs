namespace Armada.Core.Models
{
    /// <summary>
    /// A review that passed the work with no finding at all: ids only, for the team feeds of chat.
    /// </summary>
    public class ReviewPassedChange
    {
        /// <summary>
        /// The review stage (msn_).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Tenant.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The work it reviewed (msn_), or null when it could not be told.
        /// </summary>
        public string? WorkMissionId { get; set; } = null;
    }
}
