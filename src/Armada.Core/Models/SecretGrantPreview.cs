namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// What a secret grant would do (AG-8.4). Nothing is stored.
    /// </summary>
    public class SecretGrantPreview
    {
        #region Public-Members

        /// <summary>
        /// Most runs a preview lists.
        /// </summary>
        public const int MaxRuns = 100;

        /// <summary>
        /// The grant as it would be stored, or null when it is refused.
        /// </summary>
        public SecretGrant? Grant { get; set; } = null;

        /// <summary>
        /// What it gives, in one sentence.
        /// </summary>
        public string Summary { get; set; } = "";

        /// <summary>
        /// Why it would be refused, or null.
        /// </summary>
        public string? Refusal { get; set; } = null;

        /// <summary>
        /// The open missions of the holder, at most <see cref="MaxRuns"/>: those that would receive the value, then those that would not and why.
        /// </summary>
        [CollectionBound(SecretGrantPreview.MaxRuns)]
        public List<SecretGrantRun> Runs { get; set; } = new List<SecretGrantRun>();

        /// <summary>
        /// How many open missions would receive it.
        /// </summary>
        public int ReceivingRuns { get; set; } = 0;

        /// <summary>
        /// Which later runs receive it, in one sentence.
        /// </summary>
        public string Later { get; set; } = "";

        /// <summary>
        /// What the containment level in use protects the secret from.
        /// </summary>
        public ContainmentStatement? Containment { get; set; } = null;

        /// <summary>
        /// What to know before confirming.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> Warnings { get; set; } = new List<string>();

        /// <summary>
        /// Catalog keys of <see cref="Warnings"/>, in the same order.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxConfigItems)]
        public List<string> WarningKeys { get; set; } = new List<string>();

        #endregion
    }
}
