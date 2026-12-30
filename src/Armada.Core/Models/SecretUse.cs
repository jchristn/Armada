namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One delivery of a secret to a run (AG-8.5). It carries no value.
    /// </summary>
    public class SecretUse : AttributedRecord
    {
        #region Public-Members

        /// <summary>
        /// Unique identifier (prefix: sus_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.SecretUseIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The grant that gave it (sgr_).
        /// </summary>
        public string GrantId { get; set; } = "";

        /// <summary>
        /// The secret (sec_).
        /// </summary>
        public string SecretId { get; set; } = "";

        /// <summary>
        /// The secret's name at the time.
        /// </summary>
        public string SecretName { get; set; } = "";

        /// <summary>
        /// What received it.
        /// </summary>
        public SecretRunKindEnum RunKind { get; set; } = SecretRunKindEnum.Mission;

        /// <summary>
        /// The mission, the check run or the conversation.
        /// </summary>
        public string RunId { get; set; } = "";

        /// <summary>
        /// The mission, also for a check of its stage, or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// The vessel, or null.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// The registry the run publishes to, or null.
        /// </summary>
        public string? RegistryId { get; set; } = null;

        /// <summary>
        /// The Harbor it was delivered on, or null for the Admiral's host.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// How it was delivered.
        /// </summary>
        public SecretDeliveryModeEnum DeliveryMode { get; set; } = SecretDeliveryModeEnum.EnvironmentVariable;

        /// <summary>
        /// The variable or header that named it, or null when the run fetched it with get_secret.
        /// </summary>
        public string? VariableName { get; set; } = null;

        /// <summary>
        /// The tool server it was for, or null.
        /// </summary>
        public string? ToolServerId { get; set; } = null;

        /// <summary>
        /// When the run that had it ended, in UTC, or null.
        /// </summary>
        public DateTime? EndedUtc { get; set; } = null;

        /// <summary>
        /// When, in UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
