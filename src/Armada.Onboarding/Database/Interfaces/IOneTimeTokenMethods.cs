namespace Armada.Onboarding.Database.Interfaces
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// One-time tokens.
    /// </summary>
    public interface IOneTimeTokenMethods
    {
        /// <summary>
        /// Insert a token.
        /// </summary>
        /// <param name="item">Token row.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The row.</returns>
        Task<OneTimeToken> CreateAsync(OneTimeToken item, CancellationToken token = default);

        /// <summary>
        /// Read by hash.
        /// </summary>
        /// <param name="tokenHash">SHA-256 of the token.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Row or null.</returns>
        Task<OneTimeToken?> ReadByTokenHashAsync(string tokenHash, CancellationToken token = default);

        /// <summary>
        /// Use a token once with a conditional update (unused and unexpired).
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="now">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when used now.</returns>
        Task<bool> TryUseAsync(string id, DateTime now, CancellationToken token = default);
    }
}
