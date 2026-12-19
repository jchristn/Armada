namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A process about to start, as the rules of secret delivery see it (AG-8.5).
    /// </summary>
    public class SecretRun
    {
        #region Public-Members

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// What it is.
        /// </summary>
        public SecretRunKindEnum Kind { get; set; } = SecretRunKindEnum.Mission;

        /// <summary>
        /// The mission or the check run.
        /// </summary>
        public string RunId { get; set; } = "";

        /// <summary>
        /// The mission, also for a check of its stage, or null.
        /// </summary>
        public string? MissionId { get; set; } = null;

        /// <summary>
        /// The employee it works for, or null.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// Its duty.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Its vessel, or null.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// The registry it publishes to, or null when it does not publish.
        /// </summary>
        public string? RegistryId { get; set; } = null;

        /// <summary>
        /// The workflow profile of a check, or null.
        /// </summary>
        public string? WorkflowProfileId { get; set; } = null;

        /// <summary>
        /// The Harbor it runs on, or null for the Admiral's host.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// Whether it is a shadow run, which only reads.
        /// </summary>
        public bool Shadow { get; set; } = false;

        /// <summary>
        /// Whether a person started the check.
        /// </summary>
        public bool StartedByPerson { get; set; } = false;

        /// <summary>
        /// Whether the check runs another command than its profile's.
        /// </summary>
        public bool CommandOverridden { get; set; } = false;

        /// <summary>
        /// The references a check declares.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<SecretReference> Declared { get; set; } = new List<SecretReference>();

        #endregion
    }
}
