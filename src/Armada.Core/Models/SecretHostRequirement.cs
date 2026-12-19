namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The host a run must be placed on because of its secrets (AG-8.8).
    /// </summary>
    public class SecretHostRequirement
    {
        #region Public-Members

        /// <summary>
        /// Whether the run would receive a secret anywhere.
        /// </summary>
        public bool ReceivesSecret { get; set; } = false;

        /// <summary>
        /// The Harbor that holds the secret, or that its grant names. Null when the Admiral's host will do.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// Why no host satisfies all of its grants, or null.
        /// </summary>
        public string? Conflict { get; set; } = null;

        /// <summary>
        /// Why only that Harbor will do, or null for a granted secret.
        /// </summary>
        public string? Reason { get; set; } = null;

        #endregion
    }
}
