namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// The stored outcome of a tenant creation sent with an Idempotency-Key (2.0.0), kept 24 hours. A record with no
    /// response is a creation still in progress.
    /// </summary>
    public class TenantCreateRecord
    {
        /// <summary>
        /// The Idempotency-Key header value.
        /// </summary>
        public string IdempotencyKey { get; set; } = "";

        /// <summary>
        /// SHA-256 (hex) of the request body, to refuse a reused key with a different request.
        /// </summary>
        public string RequestHash { get; set; } = "";

        /// <summary>
        /// The created tenant, once creation finished.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// The serialized 201 response, once creation finished.
        /// </summary>
        public string? ResponseJson { get; set; } = null;

        /// <summary>
        /// When the key was first seen, in UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
