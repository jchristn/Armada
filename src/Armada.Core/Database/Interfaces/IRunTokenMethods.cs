namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Stored run tokens.
    /// </summary>
    public interface IRunTokenMethods
    {
        /// <summary>
        /// Store a token.
        /// </summary>
        /// <param name="runToken">Token to store, with its hash.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored token.</returns>
        Task<RunToken> CreateAsync(RunToken runToken, CancellationToken token = default);

        /// <summary>
        /// Read the token whose value has the given hash.
        /// </summary>
        /// <param name="tokenHash">SHA-256 of the value, as lower-case hex.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The token, or null.</returns>
        Task<RunToken?> ReadByHashAsync(string tokenHash, CancellationToken token = default);

        /// <summary>
        /// Revoke the tokens of a mission that are not revoked yet.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <param name="captainId">Only the tokens minted for this captain, or null for all.</param>
        /// <param name="reason">Why.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of tokens revoked.</returns>
        Task<int> RevokeForMissionAsync(string missionId, string? captainId, string reason, CancellationToken token = default);

        /// <summary>
        /// Revoke one token. A token that is already revoked keeps its first reason.
        /// </summary>
        /// <param name="id">Token id (rtk_).</param>
        /// <param name="reason">Why.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the token was revoked by this call.</returns>
        Task<bool> RevokeAsync(string id, string reason, CancellationToken token = default);

        /// <summary>
        /// Revoke the tokens of a turn that are not revoked yet.
        /// </summary>
        /// <param name="turnId">Turn id.</param>
        /// <param name="reason">Why.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of tokens revoked.</returns>
        Task<int> RevokeForTurnAsync(string turnId, string reason, CancellationToken token = default);

        /// <summary>
        /// Delete the tokens that expired before a time.
        /// </summary>
        /// <param name="beforeUtc">Time (UTC).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of tokens deleted.</returns>
        Task<int> DeleteExpiredAsync(DateTime beforeUtc, CancellationToken token = default);
    }
}
