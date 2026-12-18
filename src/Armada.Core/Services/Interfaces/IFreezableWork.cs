namespace Armada.Core.Services.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// One kind of work that a freeze can hold and stop. Register it with FreezeService.Register.
    /// </summary>
    public interface IFreezableWork
    {
        /// <summary>
        /// The kind.
        /// </summary>
        FreezableWorkKindEnum Kind { get; }

        /// <summary>
        /// The unfinished work in the reach of a freeze: what runs, and what would start.
        /// </summary>
        /// <param name="reach">What the freeze holds.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The work.</returns>
        Task<List<FreezableWorkItem>> ListAsync(FreezeReach reach, CancellationToken token = default);

        /// <summary>
        /// Stop one running piece of work, keeping what it produced. Work that has ended meanwhile is left alone.
        /// </summary>
        /// <param name="item">The work, as <see cref="ListAsync"/> returned it.</param>
        /// <param name="freeze">The freeze that stops it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task CancelAsync(FreezableWorkItem item, Freeze freeze, CancellationToken token = default);
    }
}
