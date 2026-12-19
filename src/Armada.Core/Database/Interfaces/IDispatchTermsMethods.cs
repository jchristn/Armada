namespace Armada.Core.Database.Interfaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for the terms that work was dispatched under: the allowed captains, the landing hold and its
    /// release, and who asked for the work.
    /// </summary>
    public interface IDispatchTermsMethods
    {
        /// <summary>
        /// Store a set of allowed captains. A set is never changed afterward.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="captainIds">Captains, possibly none.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Id of the set.</returns>
        /// <exception cref="ArgumentNullException">captainIds is null.</exception>
        Task<string> CreateSetAsync(string? tenantId, IReadOnlyCollection<string> captainIds, CancellationToken token = default);

        /// <summary>
        /// Captains of a set.
        /// </summary>
        /// <param name="setId">Set id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Captain ids; empty when the set allows none.</returns>
        /// <exception cref="ArgumentNullException">setId is null or empty.</exception>
        Task<List<string>> ReadSetAsync(string setId, CancellationToken token = default);

        /// <summary>
        /// Put a stored mission under new terms. A landing that is already held stays held, and terms without an allowed
        /// set keep the set of the mission.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <param name="terms">Terms.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        Task ApplyToMissionAsync(string missionId, DispatchTerms terms, CancellationToken token = default);

        /// <summary>
        /// Lift the limit on the captains of one mission.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">missionId is null or empty.</exception>
        Task ClearAllowedSetAsync(string missionId, CancellationToken token = default);

        /// <summary>
        /// Record that a held landing may go ahead.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <param name="releasedBy">User or employee id.</param>
        /// <param name="releasedUtc">When.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the mission exists and its landing is held.</returns>
        /// <exception cref="ArgumentNullException">missionId is null or empty.</exception>
        Task<bool> ReleaseLandingAsync(string missionId, string? releasedBy, DateTime releasedUtc, CancellationToken token = default);

        /// <summary>
        /// Record that a held landing was put before its approvers.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <param name="proposedUtc">When.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">missionId is null or empty.</exception>
        Task MarkLandingProposedAsync(string missionId, DateTime proposedUtc, CancellationToken token = default);

        /// <summary>
        /// Count the unfinished work that an employee asked for. A voyage counts once, however many missions it has.
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number of voyages and of missions outside one.</returns>
        /// <exception cref="ArgumentNullException">employeeId is null or empty.</exception>
        Task<long> CountRunningAsync(string tenantId, string employeeId, CancellationToken token = default);

        /// <summary>
        /// The missions an employee asked for that have started and not finished: what holds its Dispatch parallel limit (AG-6.12).
        /// </summary>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The missions, oldest first.</returns>
        /// <exception cref="ArgumentNullException">employeeId is null or empty.</exception>
        Task<List<DispatchRunningMission>> EnumerateStartedAsync(string tenantId, string employeeId, CancellationToken token = default);
    }
}
