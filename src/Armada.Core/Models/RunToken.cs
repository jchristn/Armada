namespace Armada.Core.Models
{
    using System;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// The credential of one run (a turn or a mission) of an employee. The row holds the hash of the value; the value
    /// itself is handed to the run's process once and never stored. A token works only while its run is going.
    /// </summary>
    public class RunToken
    {
        #region Public-Members

        /// <summary>Unique identifier (rtk_ prefix).</summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.RunTokenIdPrefix, 24);

        /// <summary>Tenant of the run.</summary>
        public string TenantId { get; set; } = String.Empty;

        /// <summary>Person the run works for. The run never sees more than this person.</summary>
        public string UserId { get; set; } = String.Empty;

        /// <summary>Employee the run acts as, or null when none could be resolved.</summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>What the token belongs to.</summary>
        public RunTokenScopeEnum Scope { get; set; } = RunTokenScopeEnum.Mission;

        /// <summary>Mission the token belongs to, for scope Mission.</summary>
        public string? MissionId { get; set; } = null;

        /// <summary>Turn the token belongs to, for scope Turn.</summary>
        public string? TurnId { get; set; } = null;

        /// <summary>Captain the run was launched on.</summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>Lineage of the run, or null.</summary>
        public string? LineageId { get; set; } = null;

        /// <summary>SHA-256 of the token value, as lower-case hex. Never sent.</summary>
        [JsonIgnore]
        public string TokenHash { get; set; } = String.Empty;

        /// <summary>When the token stops working even if its run is still going (UTC).</summary>
        public DateTime ExpiresUtc { get; set; } = DateTime.UtcNow;

        /// <summary>When the token was revoked (UTC), or null.</summary>
        public DateTime? RevokedUtc { get; set; } = null;

        /// <summary>Why the token was revoked, or null.</summary>
        public string? RevokedReason { get; set; } = null;

        /// <summary>When the token was minted (UTC).</summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public RunToken()
        {
        }

        #endregion
    }
}
