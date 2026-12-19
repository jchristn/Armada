namespace Armada.Onboarding.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Pending sign-ups.
    /// </summary>
    public interface IPendingSignupMethods
    {
        /// <summary>
        /// Insert a sign-up.
        /// </summary>
        /// <param name="signup">Sign-up.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The sign-up.</returns>
        Task<PendingSignup> CreateAsync(PendingSignup signup, CancellationToken token = default);

        /// <summary>
        /// Read by id.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Sign-up or null.</returns>
        Task<PendingSignup?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read by verification token hash.
        /// </summary>
        /// <param name="tokenHash">SHA-256 of the verification token.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Sign-up or null.</returns>
        Task<PendingSignup?> ReadByTokenHashAsync(string tokenHash, CancellationToken token = default);

        /// <summary>
        /// Newest unverified pending sign-up for an email.
        /// </summary>
        /// <param name="email">Lowercased email.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Sign-up or null.</returns>
        Task<PendingSignup?> ReadLatestOpenByEmailAsync(string email, CancellationToken token = default);

        /// <summary>
        /// Update a sign-up.
        /// </summary>
        /// <param name="signup">Sign-up.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The sign-up.</returns>
        Task<PendingSignup> UpdateAsync(PendingSignup signup, CancellationToken token = default);

        /// <summary>
        /// Give a sign-up a new verification link: succeeds only while it is Pending and not verified.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="tokenHash">SHA-256 of the new verification token.</param>
        /// <param name="expiresUtc">When the link expires.</param>
        /// <param name="now">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the link was replaced.</returns>
        Task<bool> TryRenewLinkAsync(string id, string tokenHash, DateTime expiresUtc, DateTime now, CancellationToken token = default);

        /// <summary>
        /// Record that a sign-up's email was verified, unless it was before. Changes nothing else of the sign-up.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="now">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when this call verified it.</returns>
        Task<bool> SetVerifiedAsync(string id, DateTime now, CancellationToken token = default);

        /// <summary>
        /// Claim a sign-up for provisioning: succeeds only while it is Pending, or Provisioning with a stale claim.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="now">Now.</param>
        /// <param name="staleBefore">A Provisioning claim older than this may be taken over.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when claimed.</returns>
        Task<bool> TryClaimAsync(string id, DateTime now, DateTime staleBefore, CancellationToken token = default);

        /// <summary>
        /// Verified sign-ups waiting for a provisioning retry.
        /// </summary>
        /// <param name="maxAttempts">Attempts limit.</param>
        /// <param name="staleBefore">Provisioning claims older than this are retried too.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Sign-ups.</returns>
        Task<List<PendingSignup>> ListRetryableAsync(int maxAttempts, DateTime staleBefore, CancellationToken token = default);

        /// <summary>
        /// Mark older unverified sign-ups for an email Superseded.
        /// </summary>
        /// <param name="email">Lowercased email.</param>
        /// <param name="exceptId">Id to keep.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Rows changed.</returns>
        Task<int> SupersedeOpenAsync(string email, string exceptId, CancellationToken token = default);
    }
}
