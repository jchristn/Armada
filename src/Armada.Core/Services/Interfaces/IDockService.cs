namespace Armada.Core.Services.Interfaces
{
    using System.Runtime.CompilerServices;
    using Armada.Core.Models;

    /// <summary>
    /// Service for dock (worktree) lifecycle management.
    /// </summary>
    public interface IDockService
    {
        /// <summary>
        /// Provision a dock (git worktree) for a captain working on a vessel.
        /// When missionId is provided, the dock path uses {vessel}/{missionId} for uniqueness.
        /// When omitted, falls back to {vessel}/{captain} (legacy behavior).
        /// </summary>
        /// <param name="vessel">Target vessel.</param>
        /// <param name="captain">Captain that will use the dock.</param>
        /// <param name="branchName">Branch name for the worktree.</param>
        /// <param name="missionId">Optional mission ID for per-mission dock paths.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The created dock, or null if provisioning failed.</returns>
        Task<Dock?> ProvisionAsync(Vessel vessel, Captain captain, string branchName, string? missionId = null, CancellationToken token = default);

        /// <summary>
        /// Provision a local dock whose new branch starts at <paramref name="baseBranch"/> instead of the vessel's default
        /// branch (a hierarchy child that forks from its parent's head). Implementations without fork support ignore it.
        /// </summary>
        /// <param name="vessel">Vessel.</param>
        /// <param name="captain">Captain.</param>
        /// <param name="branchName">Branch to create or attach.</param>
        /// <param name="missionId">Mission identifier, or null.</param>
        /// <param name="baseBranch">Start point for a new branch, or null for the vessel default.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The dock, or null when provisioning failed.</returns>
        Task<Dock?> ProvisionAsync(Vessel vessel, Captain captain, string branchName, string? missionId, string? baseBranch, CancellationToken token = default)
            => ProvisionAsync(vessel, captain, branchName, missionId, token);

        /// <summary>
        /// Have a Harbor create a mission dock on its own host: a git worktree of the vessel's checkout there (or of the
        /// Harbor's own clone) under the Harbor's docks directory. The dock records the Harbor and the repository on that
        /// host, so every later operation on it runs on that Harbor.
        /// </summary>
        /// <param name="vessel">Vessel.</param>
        /// <param name="captain">Captain.</param>
        /// <param name="branchName">Mission branch.</param>
        /// <param name="missionId">Mission identifier (the dock folder name).</param>
        /// <param name="harborId">Harbor to create the dock on.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The dock.</returns>
        /// <exception cref="Armada.Core.Services.DockProvisioningException">Thrown when the Harbor could not create the dock;
        /// the message says why and what to change.</exception>
        Task<Dock> ProvisionOnHarborAsync(Vessel vessel, Captain captain, string branchName, string missionId, string harborId, CancellationToken token = default);

        /// <summary>
        /// Provision a Harbor-hosted dock whose new branch starts at <paramref name="baseBranch"/> (which must exist on that
        /// host) instead of the vessel's default branch. Implementations without fork support ignore it.
        /// </summary>
        /// <param name="vessel">Vessel.</param>
        /// <param name="captain">Captain.</param>
        /// <param name="branchName">Branch to create or attach.</param>
        /// <param name="missionId">Mission identifier.</param>
        /// <param name="harborId">Harbor identifier.</param>
        /// <param name="baseBranch">Start point for a new branch, or null for the vessel default.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The dock.</returns>
        Task<Dock> ProvisionOnHarborAsync(Vessel vessel, Captain captain, string branchName, string missionId, string harborId, string? baseBranch, CancellationToken token = default)
            => ProvisionOnHarborAsync(vessel, captain, branchName, missionId, harborId, token);

        /// <summary>
        /// Reclaim a dock by removing the worktree. A dock is leased while a mission that references it is WorkProduced,
        /// Testing, Review, Verifying, PullRequestOpen or LandingFailed, or while a merge queue entry for such a mission is
        /// Queued or Testing; a leased dock is kept (the call is a no-op, logged and recorded as a dock.reclaim_refused
        /// event) unless <paramref name="forceReason"/> says why it may go. Only a worktree that is confirmed removed makes the
        /// dock inactive and is recorded as a dock.reclaimed event naming the caller and the mission's status. Otherwise the
        /// dock stays active in state Reclaiming, without a captain, and <see cref="RetryPendingReclaimsAsync"/> tries again.
        /// </summary>
        /// <param name="dockId">Dock identifier.</param>
        /// <param name="tenantId">Optional tenant ID for tenant-scoped reads. Null for system/admin context.</param>
        /// <param name="token">Cancellation token.</param>
        /// <param name="forceReason">Why a leased dock may be removed anyway (for example a pipeline handoff that moves the
        /// branch to the next stage), or null to respect the lease.</param>
        /// <param name="caller">Code path asking for the reclaim; defaults to the calling member.</param>
        /// <returns>False when the reclaim was refused because the dock is leased. True when the dock is released, or its
        /// release is recorded and tried again: the caller must let go of the dock in both cases.</returns>
        /// <exception cref="ArgumentNullException">Thrown when dockId is null or empty.</exception>
        Task<bool> ReclaimAsync(string dockId, string? tenantId = null, CancellationToken token = default, string? forceReason = null, [CallerMemberName] string caller = "");

        /// <summary>
        /// Try again to remove the worktrees of docks in state Reclaiming. A dock is due 10 seconds, 30 seconds, 1, 2 and then
        /// every 5 minutes after its last attempt, and at once when its Harbor has linked since. A Harbor that is not connected
        /// is not asked.
        /// </summary>
        /// <param name="harborId">Only docks on this Harbor, or null for every dock.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Docks released.</returns>
        Task<int> RetryPendingReclaimsAsync(string? harborId = null, CancellationToken token = default) => Task.FromResult(0);

        /// <summary>
        /// Whether a dock's worktree directory exists on the dock's host (the Admiral's disk, or its Harbor's).
        /// </summary>
        /// <param name="dock">Dock.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True or false, or null when it cannot be told (for example the dock's Harbor does not answer).</returns>
        Task<bool?> WorktreeExistsAsync(Dock dock, CancellationToken token = default) => Task.FromResult<bool?>(null);

        /// <summary>
        /// Take a dock for a landing: withdraw its pending release, unless its worktree is already gone, so that
        /// <see cref="RetryPendingReclaimsAsync"/> cannot remove the worktree while the landing uses it. When the worktree is
        /// gone the release stays pending, and <see cref="RestoreWorktreeAsync"/> can bring the worktree back.
        /// </summary>
        /// <param name="dock">Dock.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Whether the worktree exists, or null when it cannot be told (for example the dock's Harbor does not answer).</returns>
        /// <exception cref="ArgumentNullException">Thrown when dock is null.</exception>
        Task<bool?> TakeForLandingAsync(Dock dock, CancellationToken token = default) => WorktreeExistsAsync(dock, token);

        /// <summary>
        /// Take (and forget) why the last provisioning for a mission failed, or null when none is recorded. ProvisionAsync
        /// returns null on failure; this says which step failed and with what exception.
        /// </summary>
        /// <param name="missionId">Mission identifier.</param>
        /// <returns>The failure, or null.</returns>
        DockProvisionFailure? TakeProvisionFailure(string missionId) => null;

        /// <summary>
        /// Recreate a dock's missing worktree from its branch, on the dock's own host, at the dock's recorded path. Never
        /// creates a branch: when the branch is missing from the dock's repository the restore fails. A restored dock is
        /// recorded as a dock.repaired event.
        /// </summary>
        /// <param name="dockId">Dock identifier.</param>
        /// <param name="trigger">What asked for the repair, for the event.</param>
        /// <param name="reactivate">Whether a dock already marked reclaimed may be restored (and marked active again).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The outcome.</returns>
        Task<DockRestoreResult> RestoreWorktreeAsync(string dockId, string trigger, bool reactivate = false, CancellationToken token = default)
            => Task.FromResult(DockRestoreResult.Failed(dockId, "This dock service cannot restore worktrees."));

        /// <summary>
        /// Repair a dock's worktree.
        /// </summary>
        /// <param name="dockId">Dock identifier.</param>
        /// <param name="tenantId">Optional tenant ID for tenant-scoped reads. Null for system/admin context.</param>
        /// <param name="token">Cancellation token.</param>
        Task RepairAsync(string dockId, string? tenantId = null, CancellationToken token = default);

        /// <summary>
        /// Operator recovery for a wedged dock: release any captain still holding it back to Idle
        /// and reclaim the dock's worktree, so a dock stuck with a non-recoverable captain does not
        /// pin capacity. Committed branch history is preserved (only the worktree is removed).
        /// </summary>
        /// <param name="dockId">Dock identifier.</param>
        /// <param name="tenantId">Optional tenant ID for tenant-scoped reads. Null for system/admin context.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What came of removing the worktree. With any outcome but Removed the captain is released and the dock
        /// stays in state Reclaiming, and <see cref="RetryPendingReclaimsAsync"/> tries again.</returns>
        /// <exception cref="ArgumentNullException">Thrown when dockId is null or empty.</exception>
        /// <exception cref="System.Collections.Generic.KeyNotFoundException">Thrown when the dock does not exist.</exception>
        /// <exception cref="InvalidOperationException">Thrown when an active mission owns the dock.</exception>
        Task<DockRemovalResult> UnstickAsync(string dockId, string? tenantId = null, CancellationToken token = default);

        /// <summary>
        /// Delete a dock by ID, cleaning up its worktree.
        /// Blocked if an active mission is using the dock. The record stays, in state Reclaiming, until the worktree is
        /// confirmed removed.
        /// </summary>
        /// <param name="dockId">Dock identifier.</param>
        /// <param name="tenantId">Optional tenant ID for tenant-scoped reads. Null for system/admin context.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True if deleted, false if blocked by an active mission.</returns>
        /// <exception cref="Armada.Core.Services.DockReleasePendingException">Thrown when the worktree is not confirmed removed.</exception>
        Task<bool> DeleteAsync(string dockId, string? tenantId = null, CancellationToken token = default);

        /// <summary>
        /// Force purge a dock and its worktree, even if a mission references it. The record stays, in state Reclaiming, until
        /// the worktree is confirmed removed, unless the dock's Harbor is no longer registered and so can never confirm it.
        /// </summary>
        /// <param name="dockId">Dock identifier.</param>
        /// <param name="tenantId">Optional tenant ID for tenant-scoped reads. Null for system/admin context.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="Armada.Core.Services.DockReleasePendingException">Thrown when the worktree is not confirmed removed.</exception>
        Task PurgeAsync(string dockId, string? tenantId = null, CancellationToken token = default);
    }
}
