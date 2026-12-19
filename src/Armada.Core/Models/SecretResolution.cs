namespace Armada.Core.Models
{
    using System;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// What a provider answered for a reference (AG-8.2). The value stays in memory: it is never serialized, and
    /// <see cref="ToString"/> leaves it out. The caller hands a lease back with
    /// <see cref="Services.Interfaces.ISecretProvider.ReleaseAsync"/> when the run ends.
    /// </summary>
    public sealed class SecretResolution
    {
        #region Public-Members

        /// <summary>
        /// The reference that was asked for.
        /// </summary>
        public SecretReference Reference { get; }

        /// <summary>
        /// What came of it.
        /// </summary>
        public SecretResolutionStateEnum State { get; }

        /// <summary>
        /// Whether the value is there.
        /// </summary>
        public bool IsAvailable
        {
            get { return State == SecretResolutionStateEnum.Available; }
        }

        /// <summary>
        /// Why there is no value, for a person to read, or null. Never holds a value.
        /// </summary>
        public string? Message { get; }

        /// <summary>
        /// The value, or null when there is none or only its presence was checked. Never serialized.
        /// </summary>
        [JsonIgnore]
        public string? Value { get; }

        /// <summary>
        /// When a leased credential stops working, in UTC, or null for a value that is not leased.
        /// </summary>
        public DateTime? ExpiresUtc { get; }

        /// <summary>
        /// The tenant the value was minted for, which a later revocation acts for. Null when nothing was minted.
        /// </summary>
        [JsonIgnore]
        public string? TenantId { get; internal set; } = null;

        #endregion

        #region Constructors-and-Factories

        private SecretResolution(SecretReference reference, SecretResolutionStateEnum state, string? value, string? message, DateTime? expiresUtc)
        {
            Reference = reference ?? throw new ArgumentNullException(nameof(reference));
            State = state;
            Value = value;
            Message = message;
            ExpiresUtc = expiresUtc;
        }

        /// <summary>
        /// The value was resolved.
        /// </summary>
        /// <param name="reference">Reference.</param>
        /// <param name="value">Value.</param>
        /// <param name="expiresUtc">When a lease ends, or null.</param>
        /// <returns>The resolution.</returns>
        /// <exception cref="ArgumentNullException">The reference or the value is null.</exception>
        public static SecretResolution Resolved(SecretReference reference, string value, DateTime? expiresUtc = null)
        {
            ArgumentNullException.ThrowIfNull(value);
            return new SecretResolution(reference, SecretResolutionStateEnum.Available, value, null, expiresUtc);
        }

        /// <summary>
        /// The value exists; it was not read.
        /// </summary>
        /// <param name="reference">Reference.</param>
        /// <returns>The resolution, without a value.</returns>
        /// <exception cref="ArgumentNullException">The reference is null.</exception>
        public static SecretResolution Present(SecretReference reference)
        {
            return new SecretResolution(reference, SecretResolutionStateEnum.Available, null, null, null);
        }

        /// <summary>
        /// There is no value to be had.
        /// </summary>
        /// <param name="reference">Reference.</param>
        /// <param name="state">Why.</param>
        /// <param name="message">What a person should know, without a value.</param>
        /// <returns>The resolution.</returns>
        /// <exception cref="ArgumentNullException">The reference is null.</exception>
        /// <exception cref="ArgumentException">The state says a value is available.</exception>
        public static SecretResolution Unavailable(SecretReference reference, SecretResolutionStateEnum state, string message)
        {
            if (state == SecretResolutionStateEnum.Available) throw new ArgumentException("An available value has no failure.", nameof(state));
            return new SecretResolution(reference, state, null, message, null);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The answer without its value.
        /// </summary>
        /// <returns>Text.</returns>
        public override string ToString()
        {
            return Reference + ": " + State + (Message == null ? "" : " (" + Message + ")");
        }

        #endregion
    }
}
