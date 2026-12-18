namespace Armada.Core.Services.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Reads the acts a turn made, so the turn after an interrupted one can be told about them.
    /// </summary>
    public interface ITurnActReader
    {
        /// <summary>
        /// Read the acts of a turn, oldest first.
        /// </summary>
        /// <param name="turn">Turn.</param>
        /// <param name="limit">Most acts to read.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The acts.</returns>
        Task<List<TurnAct>> ReadAsync(Turn turn, int limit, CancellationToken token = default);
    }
}
