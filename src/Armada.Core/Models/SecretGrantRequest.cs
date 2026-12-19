namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What a secret grant asks for (AG-8.4). Name exactly one holder: an employee, a tool server with its employee, or a workflow profile.
    /// </summary>
    public class SecretGrantRequest
    {
        #region Public-Members

        /// <summary>
        /// The secret, by id or name.
        /// </summary>
        public string Secret { get; set; } = "";

        /// <summary>
        /// The employee, by id or name.
        /// </summary>
        public string? Employee { get; set; } = null;

        /// <summary>
        /// The tool server, by id or name. It needs <see cref="Employee"/> too.
        /// </summary>
        public string? ToolServer { get; set; } = null;

        /// <summary>
        /// The workflow profile, by id.
        /// </summary>
        public string? WorkflowProfileId { get; set; } = null;

        /// <summary>
        /// Limits. Name at least one vessel, or * for all.
        /// </summary>
        [CollectionBound(SecretGrant.MaxScopes)]
        public List<SecretGrantScope> Scopes { get; set; } = new List<SecretGrantScope>();

        /// <summary>
        /// How a run is given the value.
        /// </summary>
        public SecretDeliveryModeEnum DeliveryMode { get; set; } = SecretDeliveryModeEnum.EnvironmentVariable;

        /// <summary>
        /// The environment variable that holds the value, or the path of the file.
        /// </summary>
        public string? VariableName { get; set; } = null;

        /// <summary>
        /// Name of the file, or null to use the secret's name.
        /// </summary>
        public string? FileName { get; set; } = null;

        /// <summary>
        /// The Harbor a value that the Admiral holds may be sent to.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// What the key may do at its registry, in the words of the person who grants it.
        /// </summary>
        public string? KeyReach { get; set; } = null;

        /// <summary>
        /// When the grant ends, in UTC, or null.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// Whether the holder may pass it down.
        /// </summary>
        public bool Delegable { get; set; } = false;

        /// <summary>
        /// For a manager that passes a grant down: which of its grants, or null to take the first that covers it.
        /// </summary>
        public string? SourceGrantId { get; set; } = null;

        #endregion
    }
}
