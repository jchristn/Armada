namespace Armada.Core.Database.Interfaces
{
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for captains.
    /// </summary>
    public interface ICaptainMethods
    {
        /// <summary>
        /// Create a captain.
        /// </summary>
        Task<Captain> CreateAsync(Captain captain, CancellationToken token = default);

        /// <summary>
        /// Read a captain by identifier.
        /// </summary>
        Task<Captain?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Read a captain by name.
        /// </summary>
        Task<Captain?> ReadByNameAsync(string name, CancellationToken token = default);

        /// <summary>
        /// Update a captain.
        /// </summary>
        /// <remarks>Set updateActive only for an intentional configuration edit; operational snapshots preserve eligibility.</remarks>
        Task<Captain> UpdateAsync(Captain captain, CancellationToken token = default, bool updateActive = false, bool updateConcurrency = false);

        /// <summary>
        /// Set or clear a captain's CLI tool permission policy. <see cref="UpdateAsync"/> never writes this column, so
        /// ordinary captain updates (state, heartbeats, edits) cannot change it.
        /// </summary>
        /// <param name="id">Captain identifier.</param>
        /// <param name="policy">Policy, or null to inherit.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when a row was updated.</returns>
        Task<bool> UpdateCliPermissionPolicyAsync(string id, CliPermissionPolicyEnum? policy, CancellationToken token = default);

        /// <summary>Set the credential Harbor without overwriting concurrent mission or dock state.</summary>
        Task<bool> UpdateUsageCaptureHarborAsync(string tenantId, string id, string? harborId, CancellationToken token = default);

        /// <summary>
        /// Set or clear the captain's runtime login (captains.login_id) without overwriting concurrent mission, dock or
        /// process state. The caller validates the binding first.
        /// </summary>
        /// <param name="tenantId">Tenant id, or null for any tenant.</param>
        /// <param name="id">Captain identifier.</param>
        /// <param name="loginId">Login id (rlg_ prefix), or null for the host default login.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when a row was updated.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null or empty.</exception>
        Task<bool> UpdateLoginAsync(string? tenantId, string id, string? loginId, CancellationToken token = default);

        /// <summary>
        /// Captains bound to a runtime login, ordered by name.
        /// </summary>
        /// <param name="tenantId">Tenant id, or null for any tenant.</param>
        /// <param name="loginId">Login id (rlg_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Bound captains.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="loginId"/> is null or empty.</exception>
        Task<List<Captain>> EnumerateByLoginAsync(string? tenantId, string loginId, CancellationToken token = default);

        /// <summary>
        /// Delete a captain by identifier.
        /// </summary>
        Task DeleteAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Enumerate all captains.
        /// </summary>
        Task<List<Captain>> EnumerateAsync(CancellationToken token = default);

        /// <summary>
        /// Enumerate captains with pagination and filtering.
        /// </summary>
        Task<EnumerationResult<Captain>> EnumerateAsync(EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// Enumerate captains by state.
        /// </summary>
        Task<List<Captain>> EnumerateByStateAsync(CaptainStateEnum state, CancellationToken token = default);

        /// <summary>
        /// Update captain state.
        /// </summary>
        Task UpdateStateAsync(string id, CaptainStateEnum state, CancellationToken token = default);

        /// <summary>
        /// Update captain heartbeat timestamp.
        /// </summary>
        Task UpdateHeartbeatAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Update the captain's process-liveness timestamp without advancing the output heartbeat.
        /// Refreshed while the agent's OS process is alive but silent, so liveness telemetry stays
        /// current without masking a stall (which is measured from the output heartbeat).
        /// </summary>
        Task UpdateProcessAliveAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Check if a captain exists by identifier.
        /// </summary>
        Task<bool> ExistsAsync(string id, CancellationToken token = default);

        /// <summary>
        /// Atomically claim a captain for a mission. Sets state to Working and assigns
        /// mission/dock IDs, when the captain has a free slot and is Idle or Working.
        /// Returns true if the claim succeeded, false if no slot was available. The mission assignment and slot claim commit together.
        /// The dock may be null when the captain is claimed before its dock is provisioned; attach it later with
        /// <see cref="TrySetDockAsync"/>.
        /// </summary>
        Task<bool> TryClaimAsync(string captainId, string missionId, string? dockId, CancellationToken token = default, int ceiling = 256);

        /// <summary>Atomically reserve an idle captain with no mission slots for an exclusive session. Recovery may adopt an unowned legacy session state; an existing matching owner is idempotent.</summary>
        Task<bool> TryClaimExclusiveAsync(string captainId, string sessionId, CaptainStateEnum state, CancellationToken token = default, bool recover = false);

        /// <summary>Update runtime fields only while the caller still owns the exclusive session.</summary>
        Task<bool> TryUpdateExclusiveAsync(string captainId, string sessionId, CaptainStateEnum state, int? processId, CancellationToken token = default);

        /// <summary>Release only the matching exclusive session, never another session or a mission assignment.</summary>
        Task<bool> TryReleaseExclusiveAsync(string captainId, string sessionId, CancellationToken token = default);

        /// <summary>Reconcile durable slot ownership/counters from Assigned and InProgress missions after interruption.</summary>
        Task ReconcileMissionSlotsAsync(CancellationToken token = default);

        /// <summary>Retain verification exit ownership while releasing its execution capacity.</summary>
        Task<bool> ReleaseVerificationCapacityAsync(string captainId, string missionId, int processId, DateTime version, CancellationToken token = default);

        /// <summary>Atomically readmit a verified repair only while the version and captain capacity still allow it.</summary>
        Task<bool> TryResumeVerificationAsync(string captainId, string missionId, DateTime version, int ceiling, CancellationToken token = default);

        /// <summary>Read a slot's last process handle for durable exit replay after the mission PID was claimed.</summary>
        Task<int?> ReadMissionProcessAsync(string captainId, string missionId, CancellationToken token = default);

        /// <summary>
        /// Atomically release a captain from a mission: sets it Idle and clears its mission, dock, process identifier
        /// and recovery attempts, only while that mission still owns its slot. Sibling assignments and quarantine state are preserved. A captain that
        /// has already moved on to another mission, or was quarantined, is left alone.
        /// </summary>
        /// <param name="captainId">Captain identifier.</param>
        /// <param name="missionId">Mission the caller expects the captain to hold.</param>
        /// <param name="token">Cancellation token.</param>
        /// <param name="emptyState">Optional state retained when the last slot closes after an unavailable runtime.</param>
        /// <returns>True when the captain was released.</returns>
        /// <exception cref="ArgumentNullException">Thrown when captainId or missionId is null or empty.</exception>
        Task<bool> TryReleaseFromMissionAsync(string captainId, string missionId, CancellationToken token = default, CaptainStateEnum? emptyState = null);

        /// <summary>
        /// Atomically record the dock of a captain's current mission, only while the captain still holds that mission.
        /// </summary>
        /// <param name="captainId">Captain identifier.</param>
        /// <param name="missionId">Mission the caller expects the captain to hold.</param>
        /// <param name="dockId">Dock identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the dock was recorded.</returns>
        /// <exception cref="ArgumentNullException">Thrown when captainId, missionId or dockId is null or empty.</exception>
        Task<bool> TrySetDockAsync(string captainId, string missionId, string dockId, CancellationToken token = default);

        /// <summary>
        /// Atomically record the process handle of a captain's current mission, only while the captain still holds that
        /// mission. A fast agent whose exit already released the captain is therefore never re-marked as running.
        /// </summary>
        /// <param name="captainId">Captain identifier.</param>
        /// <param name="missionId">Mission the caller expects the captain to hold.</param>
        /// <param name="processId">Process handle.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the process handle was recorded.</returns>
        /// <exception cref="ArgumentNullException">Thrown when captainId or missionId is null or empty.</exception>
        Task<bool> TrySetProcessAsync(string captainId, string missionId, int processId, CancellationToken token = default);

        /// <summary>
        /// Read a captain by tenant and identifier (tenant-scoped).
        /// </summary>
        Task<Captain?> ReadAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Delete a captain by tenant and identifier (tenant-scoped).
        /// </summary>
        Task DeleteAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Enumerate all captains in a tenant (tenant-scoped).
        /// </summary>
        Task<List<Captain>> EnumerateAsync(string tenantId, CancellationToken token = default);

        /// <summary>
        /// Enumerate captains with pagination and filtering (tenant-scoped).
        /// </summary>
        Task<EnumerationResult<Captain>> EnumerateAsync(string tenantId, EnumerationQuery query, CancellationToken token = default);

        /// <summary>
        /// Read a captain by tenant and name (tenant-scoped).
        /// </summary>
        Task<Captain?> ReadByNameAsync(string tenantId, string name, CancellationToken token = default);

        /// <summary>
        /// Enumerate captains by tenant and state (tenant-scoped).
        /// </summary>
        Task<List<Captain>> EnumerateByStateAsync(string tenantId, CaptainStateEnum state, CancellationToken token = default);

        /// <summary>
        /// Update captain state (tenant-scoped).
        /// </summary>
        Task UpdateStateAsync(string tenantId, string id, CaptainStateEnum state, CancellationToken token = default);

        /// <summary>
        /// Update captain heartbeat timestamp (tenant-scoped).
        /// </summary>
        Task UpdateHeartbeatAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Check if a captain exists by tenant and identifier (tenant-scoped).
        /// </summary>
        Task<bool> ExistsAsync(string tenantId, string id, CancellationToken token = default);

        /// <summary>
        /// Atomically claim a captain for a mission (tenant-scoped). Sets state to Working
        /// and assigns mission/dock IDs, but only if the captain is currently Idle and belongs
        /// to the specified tenant. Returns true if the claim succeeded.
        /// </summary>
        Task<bool> TryClaimAsync(string tenantId, string captainId, string missionId, string dockId, CancellationToken token = default);

        /// <summary>
        /// Atomically reserve an Idle captain for non-mission work (for example a fleet categorization job) by moving
        /// it to the given busy state. Only succeeds when the captain is currently Idle in the tenant.
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="captainId">Captain identifier.</param>
        /// <param name="state">Busy state to set; must not be Idle.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the captain was reserved; false when it was not Idle or does not exist.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tenantId or captainId is null or empty.</exception>
        /// <exception cref="ArgumentException">Thrown when state is Idle.</exception>
        Task<bool> TryReserveAsync(string tenantId, string captainId, CaptainStateEnum state, CancellationToken token = default);

        /// <summary>
        /// Atomically release a captain reserved with <see cref="TryReserveAsync"/>: sets it back to Idle and clears its
        /// process identifier, but only while it is still in the given busy state (a stop or recall that already moved
        /// it elsewhere is left alone).
        /// </summary>
        /// <param name="tenantId">Tenant identifier.</param>
        /// <param name="captainId">Captain identifier.</param>
        /// <param name="state">Busy state the reservation used.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the captain was released.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tenantId or captainId is null or empty.</exception>
        Task<bool> TryReleaseAsync(string tenantId, string captainId, CaptainStateEnum state, CancellationToken token = default);

        /// <summary>
        /// Read a captain by tenant, user, and identifier (user-scoped).
        /// </summary>
        Task<Captain?> ReadAsync(string tenantId, string userId, string id, CancellationToken token = default);

        /// <summary>
        /// Delete a captain by tenant, user, and identifier (user-scoped).
        /// </summary>
        Task DeleteAsync(string tenantId, string userId, string id, CancellationToken token = default);

        /// <summary>
        /// Enumerate all captains owned by a user within a tenant (user-scoped).
        /// </summary>
        Task<List<Captain>> EnumerateAsync(string tenantId, string userId, CancellationToken token = default);

        /// <summary>
        /// Enumerate captains with pagination and filtering (user-scoped).
        /// </summary>
        Task<EnumerationResult<Captain>> EnumerateAsync(string tenantId, string userId, EnumerationQuery query, CancellationToken token = default);
    }
}
