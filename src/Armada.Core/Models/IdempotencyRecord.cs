namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// One idempotency key of one caller: the request it was used for and what that request answered.
    /// </summary>
    public class IdempotencyRecord
    {
        #region Public-Members

        /// <summary>Tenant of the caller, or null.</summary>
        public string? TenantId { get; set; } = null;

        /// <summary>Who used the key: a person or an employee. A key belongs to its caller alone.</summary>
        public string Caller { get; set; } = String.Empty;

        /// <summary>The key.</summary>
        public string Key { get; set; } = String.Empty;

        /// <summary>Operation the key was used for: a method with its path, or a tool.</summary>
        public string Operation { get; set; } = String.Empty;

        /// <summary>SHA-256 of the operation and its arguments, in lower case hexadecimal.</summary>
        public string RequestHash { get; set; } = String.Empty;

        /// <summary>Process that holds the key while the call runs.</summary>
        public string ClaimedBy { get; set; } = String.Empty;

        /// <summary>Status code of the answer, or null while the call runs or when it had none.</summary>
        public int? StatusCode { get; set; } = null;

        /// <summary>The answer, or null when it may not be stored.</summary>
        public string? Answer { get; set; } = null;

        /// <summary>Identifier of what the call made, or null.</summary>
        public string? SubjectId { get; set; } = null;

        /// <summary>When the key was first used (UTC).</summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>When the call finished (UTC), or null while it runs.</summary>
        public DateTime? CompletedUtc { get; set; } = null;

        /// <summary>When the key is forgotten (UTC).</summary>
        public DateTime ExpiresUtc { get; set; } = DateTime.UtcNow.AddDays(1);

        #endregion
    }
}
