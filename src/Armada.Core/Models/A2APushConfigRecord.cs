namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// A stored push notification configuration of an A2A task (AG-4.11). The webhook's token and credentials are a
    /// secret in the vault, named by <see cref="SecretId"/>.
    /// </summary>
    public class A2APushConfigRecord
    {
        #region Public-Members

        /// <summary>
        /// Row id (apc_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.A2APushConfigIdPrefix, 24);

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The agent: the tenant id and the employee's handle, joined by a slash.
        /// </summary>
        public string AgentId { get; set; } = String.Empty;

        /// <summary>
        /// The task id the A2A caller uses.
        /// </summary>
        public string ProtocolTaskId { get; set; } = String.Empty;

        /// <summary>
        /// The configuration id the caller named or was given.
        /// </summary>
        public string ConfigId { get; set; } = String.Empty;

        /// <summary>
        /// The principal that registered it.
        /// </summary>
        public string? Principal { get; set; } = null;

        /// <summary>
        /// The webhook URL.
        /// </summary>
        public string Url { get; set; } = String.Empty;

        /// <summary>
        /// The vault secret (sec_) that holds the token and authentication of the webhook; null when it has none.
        /// </summary>
        public string? SecretId { get; set; } = null;

        /// <summary>
        /// When it was stored.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        #endregion
    }
}
