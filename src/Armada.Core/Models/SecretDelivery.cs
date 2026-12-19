namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One secret a run is handed (AG-8.5). It names the value and does not hold it.
    /// </summary>
    public class SecretDelivery
    {
        #region Public-Members

        /// <summary>
        /// The grant (sgr_).
        /// </summary>
        public string GrantId { get; set; } = "";

        /// <summary>
        /// The secret's name.
        /// </summary>
        public string SecretName { get; set; } = "";

        /// <summary>
        /// Where the value is read.
        /// </summary>
        public SecretReference Reference { get; set; } = new SecretReference();

        /// <summary>
        /// How it is delivered.
        /// </summary>
        public SecretDeliveryModeEnum Mode { get; set; } = SecretDeliveryModeEnum.EnvironmentVariable;

        /// <summary>
        /// The environment variable, or the header of an HTTP tool server.
        /// </summary>
        public string? VariableName { get; set; } = null;

        /// <summary>
        /// Name of the file for a file delivery, or null.
        /// </summary>
        public string? FileName { get; set; } = null;

        /// <summary>
        /// The tool server it is for, or null for the process itself.
        /// </summary>
        public string? ToolServerId { get; set; } = null;

        /// <summary>
        /// Whether it is a header of an HTTP tool server.
        /// </summary>
        public bool IsHeader { get; set; } = false;

        /// <summary>
        /// Whether the Admiral reads the value. Otherwise the Harbor of the run does, and the Admiral never sees it.
        /// </summary>
        public bool FromAdmiral { get; set; } = true;

        #endregion
    }
}
