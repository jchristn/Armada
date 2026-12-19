namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for the retrospectives of lineages (AG-7.13).
    /// </summary>
    public interface ILineageRetrospectiveMethods
    {
        /// <summary>
        /// Store a retrospective in place of the one the lineage has. The id of the first one stays, so that evidence which cites it
        /// still finds it.
        /// </summary>
        /// <param name="retrospective">Retrospective. Its Id is set to the one that is kept.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The retrospective.</returns>
        /// <exception cref="ArgumentNullException">retrospective is null.</exception>
        Task<LineageRetrospective> SaveAsync(LineageRetrospective retrospective, CancellationToken token = default);

        /// <summary>
        /// Read a retrospective by its id.
        /// </summary>
        /// <param name="id">Retrospective id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The retrospective, or null.</returns>
        /// <exception cref="ArgumentNullException">id is empty.</exception>
        Task<LineageRetrospective?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read the retrospective of a lineage.
        /// </summary>
        /// <param name="lineageId">Lineage id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The retrospective, or null.</returns>
        /// <exception cref="ArgumentNullException">lineageId is empty.</exception>
        Task<LineageRetrospective?> ReadByLineageAsync(string lineageId, CancellationToken token = default);

        /// <summary>
        /// Closed lineages whose retrospective is missing or older than their last close: what an Admiral that stopped between
        /// the two left behind.
        /// </summary>
        /// <param name="closedSinceUtc">Closed since then.</param>
        /// <param name="limit">Most ids to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Lineage ids, the oldest close first.</returns>
        Task<List<string>> EnumerateMissingAsync(DateTime closedSinceUtc, int limit, CancellationToken token = default);

        /// <summary>
        /// Count what some lineages took: missions, rework rounds, guard trips, attention, tokens and who worked.
        /// </summary>
        /// <param name="retrospective">Receives the counts.</param>
        /// <param name="wholeRoot">True to count everything under its root, false for the lineage alone.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">retrospective is null.</exception>
        Task CountAsync(LineageRetrospective retrospective, bool wholeRoot, CancellationToken token = default);
    }
}
