namespace Armada.Core.Services.Secrets
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// When a secret's expiry is worth saying (AG-8.1, AG-8.9): from the point where a quarter of its life remains, and with more
    /// weight in its last three days. Stateless and thread safe.
    /// </summary>
    public static class SecretExpiry
    {
        /// <summary>
        /// The last days of a value.
        /// </summary>
        public static TimeSpan UrgentWindow { get; set; } = TimeSpan.FromDays(3);

        /// <summary>
        /// How close a secret is to its expiry.
        /// </summary>
        /// <param name="secret">Secret.</param>
        /// <param name="nowUtc">Now, in UTC.</param>
        /// <returns>The stage.</returns>
        /// <exception cref="ArgumentNullException">The secret is missing.</exception>
        public static SecretExpiryStageEnum StageOf(Secret secret, DateTime nowUtc)
        {
            ArgumentNullException.ThrowIfNull(secret);
            if (secret.ExpiresUtc == null) return SecretExpiryStageEnum.None;
            TimeSpan left = secret.ExpiresUtc.Value - nowUtc;
            if (left <= TimeSpan.Zero) return SecretExpiryStageEnum.Expired;
            if (left <= UrgentWindow) return SecretExpiryStageEnum.Urgent;
            TimeSpan life = secret.ExpiresUtc.Value - (secret.ValueSetUtc ?? secret.CreatedUtc);
            return left.Ticks <= life.Ticks / 4 ? SecretExpiryStageEnum.Notice : SecretExpiryStageEnum.None;
        }
    }
}
