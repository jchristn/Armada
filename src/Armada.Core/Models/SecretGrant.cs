namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A secret one employee, tool server or workflow profile may be given, and where (AG-8.4). Only a person creates the first one; a manager may pass a delegable one down with the same or a narrower scope. It carries no value.
    /// </summary>
    public class SecretGrant
    {
        #region Public-Members

        /// <summary>
        /// Longest name of a variable or a file.
        /// </summary>
        public const int MaxNameLength = 128;

        /// <summary>
        /// Longest description of the key's reach.
        /// </summary>
        public const int MaxKeyReachLength = 512;

        /// <summary>
        /// Most scopes of one grant.
        /// </summary>
        public const int MaxScopes = 100;

        /// <summary>
        /// Event raised when a secret was granted.
        /// </summary>
        public const string GrantedEventType = "secret.granted";

        /// <summary>
        /// Event raised when a secret grant was revoked.
        /// </summary>
        public const string RevokedEventType = "secret.grant_revoked";

        /// <summary>
        /// Event raised when a run that matches a grant was started without the secret.
        /// </summary>
        public const string WithheldEventType = "secret.withheld";

        /// <summary>
        /// Unique identifier (prefix: sgr_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.SecretGrantIdPrefix, 24);

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The secret (sec_).
        /// </summary>
        public string SecretId { get; set; } = "";

        /// <summary>
        /// The secret's name, filled when read.
        /// </summary>
        public string? SecretName { get; set; } = null;

        /// <summary>
        /// Who holds it.
        /// </summary>
        public SecretGranteeKindEnum GranteeKind { get; set; } = SecretGranteeKindEnum.Employee;

        /// <summary>
        /// The employee (emp_): the holder, or the employee whose runs start the tool server. Null for a workflow profile.
        /// </summary>
        public string? EmployeeId { get; set; } = null;

        /// <summary>
        /// The tool server (tls_), or null.
        /// </summary>
        public string? ToolServerId { get; set; } = null;

        /// <summary>
        /// The workflow profile, or null.
        /// </summary>
        public string? WorkflowProfileId { get; set; } = null;

        /// <summary>
        /// The holder's name, filled when read.
        /// </summary>
        public string? GranteeName { get; set; } = null;

        /// <summary>
        /// What it is limited to. At least one vessel scope; a kind that is absent does not limit it.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<SecretGrantScope> Scopes { get; set; } = new List<SecretGrantScope>();

        /// <summary>
        /// How a run is given the value.
        /// </summary>
        public SecretDeliveryModeEnum DeliveryMode { get; set; } = SecretDeliveryModeEnum.EnvironmentVariable;

        /// <summary>
        /// The environment variable that holds the value, or for a file its path. Null for a brokered grant and for a tool server, whose registration names its variables and headers.
        /// </summary>
        public string? VariableName { get; set; } = null;

        /// <summary>
        /// Name of the file, or null to use the secret's name.
        /// </summary>
        public string? FileName { get; set; } = null;

        /// <summary>
        /// The Harbor (hbr_) a value that the Admiral holds may be sent to, or null for none.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// What the key may do at its registry (packages, owner), as the person who granted it entered it.
        /// </summary>
        public string? KeyReach { get; set; } = null;

        /// <summary>
        /// When the grant ends, in UTC, or null.
        /// </summary>
        public DateTime? ExpiresUtc { get; set; } = null;

        /// <summary>
        /// Whether the holder may pass it down to an employee below it.
        /// </summary>
        public bool Delegable { get; set; } = false;

        /// <summary>
        /// The person who granted it. A grant that was passed down keeps the person of the first one.
        /// </summary>
        public string? GrantedByUserId { get; set; } = null;

        /// <summary>
        /// The manager who passed it down, or null.
        /// </summary>
        public string? GrantedByEmployeeId { get; set; } = null;

        /// <summary>
        /// The grant it was passed down from (sgr_), or null.
        /// </summary>
        public string? SourceGrantId { get; set; } = null;

        /// <summary>
        /// Whether it still gives anything, filled when read.
        /// </summary>
        public SecretGrantStateEnum State { get; set; } = SecretGrantStateEnum.Active;

        /// <summary>
        /// What the containment level in use protects this secret from, filled when read by a caller.
        /// </summary>
        public ContainmentStatement? Containment { get; set; } = null;

        /// <summary>
        /// When it was revoked, in UTC, or null.
        /// </summary>
        public DateTime? RevokedUtc { get; set; } = null;

        /// <summary>
        /// Who revoked it, or null.
        /// </summary>
        public string? RevokedByUserId { get; set; } = null;

        /// <summary>
        /// The manager who revoked it, or null.
        /// </summary>
        public string? RevokedByEmployeeId { get; set; } = null;

        /// <summary>
        /// When it last gave a run the value, in UTC, or null.
        /// </summary>
        public DateTime? LastUsedUtc { get; set; } = null;

        /// <summary>
        /// Granted, in UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
