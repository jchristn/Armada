namespace Armada.Core.Services.Interfaces
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// What a wake reads from and writes to the employee's desk and the people it answers to (AG-5.3, AG-5.4, AG-5.10). The
    /// desk owns the Needs You item a held order raises, the notice to the order's owner, and the digest of what arrived.
    /// <see cref="WakeDesk"/> is the one the Admiral uses.
    /// </summary>
    public interface IWakeDesk
    {
        /// <summary>
        /// Raise the item for an Attention or Escalated outcome (the wake_attention kind), with one push.
        /// </summary>
        /// <param name="order">The order.</param>
        /// <param name="wake">The wake, with its condition and summary.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The item id.</returns>
        Task<string> RaiseAttentionAsync(StandingOrder order, Wake wake, CancellationToken token = default);

        /// <summary>
        /// Update the item in place for a wake that found the same condition, with no new push.
        /// </summary>
        /// <param name="itemId">The item.</param>
        /// <param name="order">The order.</param>
        /// <param name="wake">The wake that looked again.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task UpdateAttentionAsync(string itemId, StandingOrder order, Wake wake, CancellationToken token = default);

        /// <summary>
        /// Withdraw the item: the condition cleared.
        /// </summary>
        /// <param name="itemId">The item.</param>
        /// <param name="order">The order.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task WithdrawAttentionAsync(string itemId, StandingOrder order, CancellationToken token = default);

        /// <summary>
        /// Whether a person answered the item.
        /// </summary>
        /// <param name="itemId">The item.</param>
        /// <param name="order">The order.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it is answered.</returns>
        Task<bool> IsAnsweredAsync(string itemId, StandingOrder order, CancellationToken token = default);

        /// <summary>
        /// Tell the order's owner something about it: that it was paused, and why.
        /// </summary>
        /// <param name="order">The order.</param>
        /// <param name="text">What to say.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task TellOwnerAsync(StandingOrder order, string text, CancellationToken token = default);

        /// <summary>
        /// What arrived for the employee since an instant (its inbox and events on what it watches), bounded, for the wake turn.
        /// </summary>
        /// <param name="employee">The employee.</param>
        /// <param name="sinceUtc">The last wake, or null for the first.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The text, or null for nothing.</returns>
        Task<string?> ReadSinceAsync(Employee employee, DateTime? sinceUtc, CancellationToken token = default);
    }
}
