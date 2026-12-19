namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Services;

    /// <summary>
    /// The Data of a 409 for a write past a storage limit (AG-6.9, AG-6.17).
    /// </summary>
    public class StorageLimitErrorDetail
    {
        /// <summary>
        /// Always StorageLimitExceeded.
        /// </summary>
        public string Code { get; set; } = StorageLimitExceededException.ErrorCode;

        /// <summary>
        /// Which limit: Artifact, Lineage, TenantArtifacts, TenantScratch or ScratchWorkspace.
        /// </summary>
        public string Limit { get; set; } = String.Empty;

        /// <summary>
        /// The limit in bytes.
        /// </summary>
        public long LimitBytes { get; set; } = 0;

        /// <summary>
        /// Bytes already used.
        /// </summary>
        public long UsedBytes { get; set; } = 0;

        /// <summary>
        /// Bytes the write asked for.
        /// </summary>
        public long RequestedBytes { get; set; } = 0;

        /// <summary>
        /// Build from the exception.
        /// </summary>
        /// <param name="ex">Exception.</param>
        /// <returns>Detail.</returns>
        /// <exception cref="ArgumentNullException">The exception is missing.</exception>
        public static StorageLimitErrorDetail FromException(StorageLimitExceededException ex)
        {
            if (ex == null) throw new ArgumentNullException(nameof(ex));
            return new StorageLimitErrorDetail { Limit = ex.Limit, LimitBytes = ex.LimitBytes, UsedBytes = ex.UsedBytes, RequestedBytes = ex.RequestedBytes };
        }
    }
}
