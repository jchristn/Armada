namespace Armada.Core.Services.Interfaces
{
    using Armada.Core.BlackBox;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Top-level orchestration service for coordinating missions and captains.
    /// </summary>
    public interface IAdmiralService
    {
        /// <summary>
        /// Black box capture for the failures the Admiral writes (and operator cancellations through it), or null.
        /// </summary>
        IBlackBoxCapture? BlackBox => null;

        /// <summary>
        /// The captain service the Admiral runs captains through. Agent launch and stop are its hooks
        /// (<see cref="ICaptainService.OnLaunchAgent"/>, <see cref="ICaptainService.OnStopAgent"/>).
        /// </summary>
        ICaptainService Captains { get; }

        /// <summary>
        /// The mission service the Admiral runs missions through. Diff capture and completion are its hooks
        /// (<see cref="IMissionService.OnCaptureDiff"/>, <see cref="IMissionService.OnMissionComplete"/>).
        /// </summary>
        IMissionService Missions { get; }

        /// <summary>
        /// Create a voyage and its missions through <see cref="Armada.Core.Services.VoyageCreationService"/>, the one
        /// voyage creation path for every surface, and try to assign each first stage.
        /// </summary>
        /// <param name="caller">Caller, or null when Armada itself dispatches. A caller must see the vessel and
        /// objective; the voyage belongs to the caller.</param>
        /// <param name="request">Request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The created voyage.</returns>
        Task<Voyage> CreateVoyageAsync(AuthContext? caller, VoyageCreationRequest request, CancellationToken token = default);

        /// <summary>
        /// Dispatch a single mission.
        /// </summary>
        /// <param name="mission">Mission to dispatch.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The created and potentially assigned mission.</returns>
        Task<Mission> DispatchMissionAsync(Mission mission, CancellationToken token = default);

        /// <summary>
        /// Dispatch a mission for a caller. When the caller is a run, the mission joins the lineage of the run.
        /// </summary>
        /// <param name="caller">Who dispatches it, or null for Armada itself.</param>
        /// <param name="mission">Mission to dispatch.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Dispatched mission.</returns>
        /// <exception cref="Armada.Core.Services.FrozenException">A run dispatches it and a freeze holds the run's lineage.</exception>
        Task<Mission> DispatchMissionAsync(AuthContext? caller, Mission mission, CancellationToken token = default);

        /// <summary>
        /// Get aggregate status across all active work.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Status summary object.</returns>
        Task<ArmadaStatus> GetStatusAsync(CancellationToken token = default);

        /// <summary>
        /// Get aggregate status scoped to a caller: a global administrator sees every tenant (the same as
        /// <see cref="GetStatusAsync(CancellationToken)"/>); a tenant administrator sees the tenant's captains, missions,
        /// voyages and events, and a member sees the tenant's captain counts and only the missions,
        /// voyages and events that are theirs, as their lists do.
        /// </summary>
        /// <param name="caller">Caller identity.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Status summary object.</returns>
        Task<ArmadaStatus> GetStatusAsync(AuthContext caller, CancellationToken token = default);

        /// <summary>
        /// Cancel a mission on every surface the same way: stop the captain's agent process first (on its Harbor when it
        /// runs there) and wait for the exit to be confirmed, then release the captain when it holds no other active
        /// mission, then mark the mission Cancelled. The dock is kept for inspection.
        /// </summary>
        /// <param name="mission">Mission to cancel, already read with the caller's scope.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated mission.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the agent process could not be stopped or its exit was not
        /// confirmed; the mission, captain and dock are left unchanged so nothing else is assigned while it may still run.</exception>
        Task<Mission> CancelMissionAsync(Mission mission, CancellationToken token = default);

        /// <summary>
        /// Cancel a mission like <see cref="CancelMissionAsync(Mission, CancellationToken)"/>, recording the cancellation
        /// the caller's way: the black box step, failure kind and reason, and capture context in
        /// <paramref name="options"/>, so the cancel records one entry (for example VesselDeleted) instead of an
        /// OperatorTransition the caller then supersedes.
        /// </summary>
        /// <param name="mission">Mission to cancel, already read with the caller's scope.</param>
        /// <param name="options">How to record the cancellation, or null for the default.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated mission.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the agent process could not be stopped or its exit was not
        /// confirmed.</exception>
        Task<Mission> CancelMissionAsync(Mission mission, MissionCancelOptions? options, CancellationToken token = default);

        /// <summary>
        /// Mission status transitions (RS-3.5): the one path every mission status change takes.
        /// </summary>
        MissionTransitions Transitions { get; }

        /// <summary>
        /// Stop a specific captain gracefully.
        /// </summary>
        /// <param name="captainId">Captain identifier.</param>
        /// <param name="token">Cancellation token.</param>
        Task RecallCaptainAsync(string captainId, CancellationToken token = default);

        /// <summary>
        /// Stop a specific captain on an operator's request, recording who stopped it and through which surface on the
        /// mission it was running.
        /// </summary>
        /// <param name="captainId">Captain identifier.</param>
        /// <param name="stop">Who stopped the captain and how; null records a generic recall.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        Task RecallCaptainAsync(string captainId, OperatorStopContext? stop, CancellationToken token = default)
            => RecallCaptainAsync(captainId, token);

        /// <summary>
        /// Stop Admiral-local agent processes without altering mission or dock state.
        /// Harbor-owned mission agents survive shutdown and are reattached before links are accepted
        /// on restart. A freeze with cancel still stops captains on every host.
        /// </summary>
        Task StopAllAgentProcessesAsync(CancellationToken token = default);

        /// <summary>
        /// Run a single health check cycle across all active captains.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        Task HealthCheckAsync(CancellationToken token = default);

        /// <summary>
        /// Reset captains left in Working state with dead processes after a server restart.
        /// Resets orphaned captains to Idle, transitions their active missions back to Pending,
        /// and dispatches any pending missions.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        Task CleanupStaleCaptainsAsync(CancellationToken token = default);

        /// <summary>
        /// Close mission wait intervals a previous Admiral process left open, ending them at this restart.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number of intervals closed.</returns>
        Task<int> CloseInterruptedWaitsAsync(CancellationToken token = default) => Task.FromResult(0);

        /// <summary>
        /// Handle an agent process exit detected via the OnProcessExited event.
        /// Transitions the mission to the appropriate state, releases the captain,
        /// and reclaims the dock.
        /// </summary>
        /// <param name="processId">OS process ID that exited.</param>
        /// <param name="exitCode">Exit code, or null if unavailable.</param>
        /// <param name="captainId">Captain identifier.</param>
        /// <param name="missionId">Mission identifier.</param>
        /// <param name="token">Cancellation token.</param>
        Task HandleProcessExitAsync(int processId, int? exitCode, string captainId, string missionId, CancellationToken token = default);

        /// <summary>
        /// Handle an agent process exit with its typed exit outcome (exit code plus the structured provider error the
        /// runtime reported). Quarantine, stall, and crash-loop policy read <see cref="RuntimeExitInfo.FailureKind"/>.
        /// </summary>
        /// <param name="processId">OS process ID that exited.</param>
        /// <param name="exitInfo">Typed exit outcome.</param>
        /// <param name="captainId">Captain identifier.</param>
        /// <param name="missionId">Mission identifier.</param>
        /// <param name="token">Cancellation token.</param>
        Task HandleProcessExitAsync(int processId, RuntimeExitInfo exitInfo, string captainId, string missionId, CancellationToken token = default);

        /// <summary>
        /// Dry-run the vessel's auto-land predicate against a mission's captured diff without landing it.
        /// </summary>
        /// <param name="missionId">Mission identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The auto-land decision, or null when the mission/vessel is missing.</returns>
        Task<AutoLandDecision?> EvaluateAutoLandAsync(string missionId, CancellationToken token = default);

        /// <summary>
        /// Validate a voyage-dispatch request once for both the REST and MCP surfaces: check that a linked
        /// objective exists, resolve a pipeline by id or name, and decide whether the request is a bare
        /// voyage. Returns a typed result the caller maps to its own error shape.
        /// </summary>
        /// <param name="objectiveId">Optional objective id to link (must exist when supplied).</param>
        /// <param name="pipelineId">Optional explicit pipeline id.</param>
        /// <param name="pipelineName">Optional pipeline name to resolve (used when no id is supplied).</param>
        /// <param name="vesselId">Target vessel id.</param>
        /// <param name="missionCount">Number of missions in the request. At most CollectionLimits.MaxRequestItems.</param>
        /// <param name="allowBareVoyage">Whether the request asks for a bare voyage, which needs no vessel and takes no missions.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The typed validation result.</returns>
        /// <exception cref="Armada.Core.Services.CollectionLimitExceededException">Thrown when the request carries more than
        /// CollectionLimits.MaxRequestItems missions.</exception>
        Task<DispatchValidationResult> ValidateDispatchAsync(
            string? objectiveId,
            string? pipelineId,
            string? pipelineName,
            string? vesselId,
            int missionCount,
            bool allowBareVoyage,
            CancellationToken token = default);
    }
}
