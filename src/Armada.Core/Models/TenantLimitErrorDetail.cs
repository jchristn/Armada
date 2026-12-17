namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The Data of a 409 for a tenant over one of its entitlements (2.0.0).
    /// </summary>
    public class TenantLimitErrorDetail
    {
        /// <summary>
        /// Always TenantLimitExceeded.
        /// </summary>
        public string Code { get; set; } = TenantLimitExceededException.ErrorCode;

        /// <summary>
        /// Which limit.
        /// </summary>
        public TenantLimitKindEnum Kind { get; set; } = TenantLimitKindEnum.Users;

        /// <summary>
        /// The limit in effect.
        /// </summary>
        public int Limit { get; set; } = 0;

        /// <summary>
        /// Build from the exception.
        /// </summary>
        /// <param name="ex">Exception.</param>
        /// <returns>Detail.</returns>
        /// <exception cref="ArgumentNullException">The exception is missing.</exception>
        public static TenantLimitErrorDetail FromException(TenantLimitExceededException ex)
        {
            if (ex == null) throw new ArgumentNullException(nameof(ex));
            return new TenantLimitErrorDetail { Kind = ex.Kind, Limit = ex.Limit };
        }
    }
}
