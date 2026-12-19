namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for fan-outs of agent tasks (AG-6.14).
    /// </summary>
    public interface IAgentTaskFanOutMethods
    {
        /// <summary>
        /// Store a fan-out.
        /// </summary>
        /// <param name="fanOut">Fan-out.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The fan-out.</returns>
        Task<AgentTaskFanOut> CreateAsync(AgentTaskFanOut fanOut, CancellationToken token = default);

        /// <summary>
        /// Read a fan-out.
        /// </summary>
        /// <param name="id">Fan-out id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The fan-out, or null.</returns>
        Task<AgentTaskFanOut?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Close an open fan-out with its state and joined result. Only one caller closes it.
        /// </summary>
        /// <param name="fanOut">Fan-out with the closing state and result.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when this call closed it.</returns>
        Task<bool> TryCloseAsync(AgentTaskFanOut fanOut, CancellationToken token = default);

        /// <summary>
        /// Open fan-outs whose deadline has passed, oldest deadline first.
        /// </summary>
        /// <param name="nowUtc">The time now.</param>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The fan-outs.</returns>
        Task<List<AgentTaskFanOut>> EnumerateDueAsync(DateTime nowUtc, int limit, CancellationToken token = default);
    }
}
