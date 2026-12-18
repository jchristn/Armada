namespace Armada.Core.Services
{
    using System;

    /// <summary>
    /// Thrown when a write would pass a storage limit (AG-6.9, AG-6.17): an artifact over its size limit, a lineage over
    /// its artifact total, or a tenant over its artifact or scratch storage entitlement. REST answers 409 Conflict with
    /// <see cref="ErrorCode"/> in Data.Code; MCP answers Conflict with the same code.
    /// </summary>
    public class StorageLimitExceededException : InvalidOperationException
    {
        #region Public-Members

        /// <summary>
        /// Stable machine-readable code.
        /// </summary>
        public const string ErrorCode = "StorageLimitExceeded";

        /// <summary>
        /// Which limit: Artifact, Lineage, TenantArtifacts, TenantScratch or ScratchWorkspace.
        /// </summary>
        public string Limit { get; }

        /// <summary>
        /// The limit in bytes.
        /// </summary>
        public long LimitBytes { get; }

        /// <summary>
        /// Bytes already used under the limit (0 for the per-artifact limit).
        /// </summary>
        public long UsedBytes { get; }

        /// <summary>
        /// Bytes the write asked for.
        /// </summary>
        public long RequestedBytes { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="limit">Which limit.</param>
        /// <param name="limitBytes">The limit in bytes.</param>
        /// <param name="usedBytes">Bytes already used.</param>
        /// <param name="requestedBytes">Bytes asked for.</param>
        public StorageLimitExceededException(string limit, long limitBytes, long usedBytes, long requestedBytes)
            : base(BuildMessage(limit, limitBytes, usedBytes, requestedBytes))
        {
            Limit = limit ?? String.Empty;
            LimitBytes = limitBytes;
            UsedBytes = usedBytes;
            RequestedBytes = requestedBytes;
        }

        #endregion

        #region Private-Methods

        private static string BuildMessage(string limit, long limitBytes, long usedBytes, long requestedBytes)
        {
            string what;
            switch (limit)
            {
                case "Artifact": what = "An artifact may hold at most " + limitBytes + " bytes; this one has " + requestedBytes + "."; break;
                case "Lineage": what = "The lineage's artifacts may hold " + limitBytes + " bytes together; " + usedBytes + " are used and this artifact adds " + requestedBytes + "."; break;
                case "TenantScratch": what = "The tenant's scratch workspaces may hold " + limitBytes + " bytes; " + usedBytes + " are used."; break;
                case "ScratchWorkspace": what = "The scratch workspace may hold " + limitBytes + " bytes; " + usedBytes + " are used."; break;
                default: what = "The tenant's artifacts may hold " + limitBytes + " bytes; " + usedBytes + " are used and this artifact adds " + requestedBytes + "."; break;
            }
            return what + " Remove something, or ask for a higher limit.";
        }

        #endregion
    }
}
