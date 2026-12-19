namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Told when <see cref="LineageContext"/> closes a lineage, by a person or by the sweep, once per close. A failure is logged
    /// and never undoes the close.
    /// </summary>
    public interface ILineageCloseHandler
    {
        /// <summary>
        /// A lineage closed.
        /// </summary>
        /// <param name="lineage">The closed lineage.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task LineageClosedAsync(Lineage lineage, CancellationToken token = default);
    }
}
