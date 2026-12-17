namespace Armada.Core.Services.Interfaces
{
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// The seam between the fleet action runner and Armada's voyage machinery: validate and dispatch one voyage per
    /// Mission target, read a dispatched voyage's outcome, and cancel a voyage. The production implementation wraps
    /// <see cref="IAdmiralService"/>; tests substitute a stub.
    /// </summary>
    public interface IFleetActionMissionDispatcher
    {
        /// <summary>
        /// Validate a single-mission dispatch to a vessel using the same rules as voyage dispatch.
        /// </summary>
        /// <param name="vessel">Target vessel.</param>
        /// <param name="pipelineId">Optional pipeline identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Validation result.</returns>
        Task<DispatchValidationResult> ValidateAsync(Vessel vessel, string? pipelineId, CancellationToken token = default);

        /// <summary>
        /// Dispatch one voyage with a single mission to a vessel.
        /// </summary>
        /// <param name="vessel">Target vessel.</param>
        /// <param name="title">Voyage and mission title.</param>
        /// <param name="prompt">Rendered prompt, used as the mission description.</param>
        /// <param name="pipelineId">Optional pipeline identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The dispatched voyage identifier.</returns>
        Task<string> DispatchAsync(Vessel vessel, string title, string prompt, string? pipelineId, CancellationToken token = default);

        /// <summary>
        /// Dispatch one voyage with a single mission to a vessel, with an optional employee (a Mission fleet action's
        /// <c>Employee</c>). Without a pipeline, the mission runs as a single stage with that employee (vessel and fleet
        /// default pipelines are skipped); see <see cref="MissionDescription.Employee"/> for the pipeline cases.
        /// </summary>
        /// <param name="vessel">Target vessel.</param>
        /// <param name="title">Voyage and mission title.</param>
        /// <param name="prompt">Rendered prompt, used as the mission description.</param>
        /// <param name="pipelineId">Optional pipeline identifier.</param>
        /// <param name="employee">Optional employee name; null or empty behaves like the overload without it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The dispatched voyage identifier.</returns>
        Task<string> DispatchAsync(Vessel vessel, string title, string prompt, string? pipelineId, string? employee, CancellationToken token = default);

        /// <summary>Dispatch with the run's approval snapshot.</summary>
        Task<string> DispatchAsync(Vessel vessel, string title, string prompt, string? pipelineId, string? employee, RunApprovalOptions? approvalOptions, CancellationToken token = default)
            => DispatchAsync(vessel, title, prompt, pipelineId, employee, token);

        /// <summary>
        /// Dispatch one target with its mission and landing modes. The default ignores both modes, for dispatchers that
        /// predate them.
        /// </summary>
        /// <param name="dispatch">What to dispatch.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The dispatched voyage identifier.</returns>
        Task<string> DispatchAsync(FleetActionMissionDispatch dispatch, CancellationToken token = default)
            => DispatchAsync(dispatch.Vessel, dispatch.Title, dispatch.Prompt, dispatch.PipelineId, dispatch.EmployeeName, dispatch.ApprovalOptions, token);

        /// <summary>
        /// Read the captain's final report for a finished voyage: the output of its last finished mission, or null when
        /// there is none.
        /// </summary>
        /// <param name="voyageId">Voyage identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Report text, or null.</returns>
        Task<string?> GetReportAsync(string voyageId, CancellationToken token = default)
            => Task.FromResult<string?>(null);

        /// <summary>
        /// Read the outcome of a dispatched voyage.
        /// </summary>
        /// <param name="voyageId">Voyage identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Outcome.</returns>
        Task<FleetActionVoyageOutcomeEnum> GetOutcomeAsync(string voyageId, CancellationToken token = default);

        /// <summary>
        /// Cancel a voyage that has not landed, using the existing voyage cancel semantics (pending and assigned
        /// missions are cancelled; missions already in progress are left to finish).
        /// </summary>
        /// <param name="voyageId">Voyage identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task CancelVoyageAsync(string voyageId, CancellationToken token = default);
    }
}
