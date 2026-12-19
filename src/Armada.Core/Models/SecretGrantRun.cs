namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A run that a secret grant would reach (AG-8.4).
    /// </summary>
    public class SecretGrantRun
    {
        #region Public-Members

        /// <summary>
        /// The mission.
        /// </summary>
        public string MissionId { get; set; } = "";

        /// <summary>
        /// Its title.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Its status.
        /// </summary>
        public string? Status { get; set; } = null;

        /// <summary>
        /// Its vessel, or null.
        /// </summary>
        public string? VesselId { get; set; } = null;

        /// <summary>
        /// Its vessel's name, or null.
        /// </summary>
        public string? VesselName { get; set; } = null;

        /// <summary>
        /// Its duty.
        /// </summary>
        public DutyEnum? Duty { get; set; } = null;

        /// <summary>
        /// Why it would not receive the value, or null when it would.
        /// </summary>
        public SecretWithheldEnum? Withheld { get; set; } = null;

        /// <summary>
        /// The same in words, or null.
        /// </summary>
        public string? Message { get; set; } = null;

        #endregion
    }
}
