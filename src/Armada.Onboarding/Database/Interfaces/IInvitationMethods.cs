namespace Armada.Onboarding.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Invitations.
    /// </summary>
    public interface IInvitationMethods
    {
        /// <summary>
        /// Insert an invitation.
        /// </summary>
        /// <param name="invitation">Invitation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The invitation.</returns>
        Task<Invitation> CreateAsync(Invitation invitation, CancellationToken token = default);

        /// <summary>
        /// Read by id.
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Invitation or null.</returns>
        Task<Invitation?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read by token hash.
        /// </summary>
        /// <param name="tokenHash">SHA-256 of the token.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Invitation or null.</returns>
        Task<Invitation?> ReadByTokenHashAsync(string tokenHash, CancellationToken token = default);

        /// <summary>
        /// An account's open and accepted invitations, newest first.
        /// </summary>
        /// <param name="accountId">Account id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Invitations.</returns>
        Task<List<Invitation>> ListByAccountAsync(string accountId, CancellationToken token = default);

        /// <summary>
        /// Mark accepted with a conditional update (not accepted, not revoked, not expired).
        /// </summary>
        /// <param name="id">Id.</param>
        /// <param name="now">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when accepted now.</returns>
        Task<bool> TryAcceptAsync(string id, DateTime now, CancellationToken token = default);

        /// <summary>
        /// Update an invitation.
        /// </summary>
        /// <param name="invitation">Invitation.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The invitation.</returns>
        Task<Invitation> UpdateAsync(Invitation invitation, CancellationToken token = default);
    }
}
