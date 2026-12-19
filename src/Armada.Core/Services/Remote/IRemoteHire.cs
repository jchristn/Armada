namespace Armada.Core.Services.Remote
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// How a remote employee is hired and placed in a tree. <see cref="Armada.Core.Services.Hiring.HiringService"/> implements
    /// it (AG-3.1), with the tree's Span and TreeDepth guards.
    /// </summary>
    public interface IRemoteHire
    {
        /// <summary>
        /// Create an employee whose runtime kind is Remote.
        /// </summary>
        /// <param name="caller">Who hires it. Its authority was decided before.</param>
        /// <param name="employee">The employee.</param>
        /// <param name="reason">Why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<EmployeeWriteResult> CreateAsync(AuthContext caller, Employee employee, string? reason, CancellationToken token);

        /// <summary>
        /// Place an announced remote employee under a manager, or under its owner, with its duties.
        /// </summary>
        /// <param name="caller">Who accepts it. Its authority was decided before.</param>
        /// <param name="employee">The employee.</param>
        /// <param name="parentEmployeeId">Its manager, or null.</param>
        /// <param name="duties">Its duties, or null to keep them.</param>
        /// <param name="reason">Why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result.</returns>
        Task<EmployeeWriteResult> PlaceAsync(AuthContext caller, Employee employee, string? parentEmployeeId, List<DutyEnum>? duties, string? reason, CancellationToken token);
    }
}
