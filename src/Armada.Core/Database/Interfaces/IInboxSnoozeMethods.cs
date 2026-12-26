namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for the inbox items people put off.
    /// </summary>
    public interface IInboxSnoozeMethods
    {
        /// <summary>
        /// Put an item off, or change until when.
        /// </summary>
        /// <param name="snooze">Person, item and time.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when snooze is null.</exception>
        Task SetAsync(InboxSnooze snooze, CancellationToken token = default);

        /// <summary>
        /// Bring an item back.
        /// </summary>
        /// <param name="userId">Person.</param>
        /// <param name="entityId">Id of the item.</param>
        /// <param name="kind">Kind of the item.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was put off.</returns>
        Task<bool> DeleteAsync(string userId, string entityId, string kind, CancellationToken token = default);

        /// <summary>
        /// What a person put off or dismissed and is still away.
        /// </summary>
        /// <param name="userId">Person.</param>
        /// <param name="kind">Kind.</param>
        /// <param name="nowUtc">The present time.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The ids, at most 1000.</returns>
        Task<HashSet<string>> ReadActiveIdsAsync(string userId, string kind, DateTime nowUtc, CancellationToken token = default);

        /// <summary>
        /// What a person put off and will come back, without what they dismissed for good.
        /// </summary>
        /// <param name="userId">Person.</param>
        /// <param name="kind">Kind.</param>
        /// <param name="nowUtc">The present time.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The ids, at most 1000.</returns>
        Task<HashSet<string>> ReadAsideIdsAsync(string userId, string kind, DateTime nowUtc, CancellationToken token = default);

        /// <summary>
        /// What a person dismissed for good in a kind, with the time of each dismissal, so that a later failure of the same
        /// item can come back.
        /// </summary>
        /// <param name="userId">Person.</param>
        /// <param name="kind">Kind.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The dismissals, at most 1000.</returns>
        Task<List<InboxSnooze>> ReadDismissalsAsync(string userId, string kind, CancellationToken token = default);

        /// <summary>
        /// Delete every person's dismissal of an item in a kind, for example when the item left its failed state.
        /// Snoozes that end by themselves stay.
        /// </summary>
        /// <param name="entityId">Id of the item.</param>
        /// <param name="kind">Kind of the item.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were deleted.</returns>
        Task<int> DeleteDismissalsAsync(string entityId, string kind, CancellationToken token = default);

        /// <summary>
        /// The kinds in which a person put something off that is still away, so that only those are read.
        /// </summary>
        /// <param name="userId">Person.</param>
        /// <param name="nowUtc">The present time.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The kinds.</returns>
        Task<HashSet<string>> ReadActiveKindsAsync(string userId, DateTime nowUtc, CancellationToken token = default);

        /// <summary>
        /// Delete the rows whose time has passed, and the dismissals of background jobs, merge entries, missions and deployments
        /// that no longer exist.
        /// </summary>
        /// <param name="nowUtc">The present time.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were deleted.</returns>
        Task<int> DeletePastAsync(DateTime nowUtc, CancellationToken token = default);
    }
}
