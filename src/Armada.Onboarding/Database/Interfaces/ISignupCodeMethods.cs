namespace Armada.Onboarding.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Sign-up codes.
    /// </summary>
    public interface ISignupCodeMethods
    {
        /// <summary>
        /// Insert a code.
        /// </summary>
        /// <param name="code">Code.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The code.</returns>
        Task<SignupCode> CreateAsync(SignupCode code, CancellationToken token = default);

        /// <summary>
        /// Read by id.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Code or null.</returns>
        Task<SignupCode?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read by hash.
        /// </summary>
        /// <param name="codeHash">SHA-256 of the normalized code.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Code or null.</returns>
        Task<SignupCode?> ReadByHashAsync(string codeHash, CancellationToken token = default);

        /// <summary>
        /// Every code, newest first.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Codes.</returns>
        Task<List<SignupCode>> ListAsync(CancellationToken token = default);

        /// <summary>
        /// Deactivate a code.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when found.</returns>
        Task<bool> DeactivateAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Use a code once with a single conditional update: succeeds only while it is active, not expired and under MaxUses.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="now">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when redeemed.</returns>
        Task<bool> TryRedeemAsync(string id, DateTime now, CancellationToken token = default);
    }
}
