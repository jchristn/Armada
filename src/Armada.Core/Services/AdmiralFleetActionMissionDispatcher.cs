namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.BlackBox;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Production <see cref="IFleetActionMissionDispatcher"/>: validates and dispatches through
    /// <see cref="IAdmiralService"/>, maps voyage status to a target outcome, and cancels voyages with the same
    /// semantics as <c>DELETE /api/v1/voyages/{id}</c> and the <c>cancel_voyage</c> MCP tool.
    /// </summary>
    public class AdmiralFleetActionMissionDispatcher : IFleetActionMissionDispatcher
    {
        /// <summary>
        /// Mission status transitions (RS-3.5); the server replaces this with the instance shared across services.
        /// </summary>
        public MissionTransitions Transitions { get; set; }

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly IAdmiralService _Admiral;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="admiral">Admiral service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public AdmiralFleetActionMissionDispatcher(DatabaseDriver database, IAdmiralService admiral)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            Transitions = new MissionTransitions(database);
            _Admiral = admiral ?? throw new ArgumentNullException(nameof(admiral));
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<DispatchValidationResult> ValidateAsync(Vessel vessel, string? pipelineId, CancellationToken token = default)
        {
            if (vessel == null) throw new ArgumentNullException(nameof(vessel));
            return await _Admiral.ValidateDispatchAsync(null, pipelineId, null, vessel.Id, 1, false, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public Task<string> DispatchAsync(Vessel vessel, string title, string prompt, string? pipelineId, CancellationToken token = default)
        {
            return DispatchAsync(vessel, title, prompt, pipelineId, null, token);
        }

        /// <inheritdoc />
        public async Task<string> DispatchAsync(Vessel vessel, string title, string prompt, string? pipelineId, string? employee, CancellationToken token = default)
        {
            return await DispatchAsync(vessel, title, prompt, pipelineId, employee, null, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<string> DispatchAsync(Vessel vessel, string title, string prompt, string? pipelineId, string? employee, RunApprovalOptions? approvalOptions, CancellationToken token = default)
        {
            if (vessel == null) throw new ArgumentNullException(nameof(vessel));
            FleetActionMissionDispatch dispatch = new FleetActionMissionDispatch(vessel)
            {
                Title = title,
                Prompt = prompt ?? String.Empty,
                PipelineId = pipelineId,
                EmployeeName = employee,
                ApprovalOptions = approvalOptions
            };
            return await DispatchAsync(dispatch, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<string> DispatchAsync(FleetActionMissionDispatch dispatch, CancellationToken token = default)
        {
            if (dispatch == null) throw new ArgumentNullException(nameof(dispatch));
            if (String.IsNullOrEmpty(dispatch.Title)) throw new ArgumentNullException(nameof(dispatch.Title));

            List<MissionDescription> missions = new List<MissionDescription>
            {
                new MissionDescription(dispatch.Title, dispatch.Prompt)
                {
                    Employee = dispatch.EmployeeId ?? (String.IsNullOrWhiteSpace(dispatch.EmployeeName) ? null : dispatch.EmployeeName.Trim()),
                    Duty = dispatch.Duty,
                    Mode = dispatch.MissionMode
                }
            };

            Voyage voyage = await _Admiral.CreateVoyageAsync(null, new VoyageCreationRequest
            {
                Title = dispatch.Title,
                Description = dispatch.Prompt,
                VesselId = dispatch.Vessel.Id,
                Missions = missions,
                PipelineId = dispatch.PipelineId,
                PipelineIsDefault = dispatch.PipelineIsDefault,
                KeepDefaultReview = dispatch.PipelineIsDefault && dispatch.Lineage == null,
                // Only the updates of a propagation bring their lineage; their employee is not a matter of their text.
                SkipRoutingCheck = dispatch.Lineage != null,
                LandingMode = dispatch.LandingMode,
                ApprovalOptions = dispatch.ApprovalOptions,
                Lineage = dispatch.Lineage
            }, token).ConfigureAwait(false);
            return voyage.Id;
        }

        /// <inheritdoc />
        public async Task<string?> GetReportAsync(string voyageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(voyageId)) throw new ArgumentNullException(nameof(voyageId));

            List<Mission> missions = await _Database.Missions.EnumerateByVoyageAsync(voyageId, token).ConfigureAwait(false);
            Mission? last = missions
                .Where(m => m.CompletedUtc.HasValue && !String.IsNullOrWhiteSpace(m.AgentOutput))
                .OrderByDescending(m => m.CompletedUtc)
                .FirstOrDefault();
            return last?.AgentOutput;
        }

        /// <inheritdoc />
        public async Task<FleetActionVoyageOutcomeEnum> GetOutcomeAsync(string voyageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(voyageId)) throw new ArgumentNullException(nameof(voyageId));

            Voyage? voyage = await _Database.Voyages.ReadAsync(voyageId, token).ConfigureAwait(false);
            if (voyage == null) return FleetActionVoyageOutcomeEnum.Missing;

            switch (voyage.Status)
            {
                case VoyageStatusEnum.Complete:
                    List<Mission> missions = await _Database.Missions.EnumerateByVoyageAsync(voyageId, token).ConfigureAwait(false);
                    if (missions.Count > 0 && missions.All(m => m.Status == MissionStatusEnum.Cancelled))
                        return FleetActionVoyageOutcomeEnum.Cancelled;
                    return FleetActionVoyageOutcomeEnum.Succeeded;
                case VoyageStatusEnum.Failed:
                    return FleetActionVoyageOutcomeEnum.Failed;
                case VoyageStatusEnum.Cancelled:
                    return FleetActionVoyageOutcomeEnum.Cancelled;
                default:
                    return FleetActionVoyageOutcomeEnum.Running;
            }
        }

        /// <inheritdoc />
        public async Task CancelVoyageAsync(string voyageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(voyageId)) throw new ArgumentNullException(nameof(voyageId));

            Voyage? voyage = await _Database.Voyages.ReadAsync(voyageId, token).ConfigureAwait(false);
            if (voyage == null) return;
            if (voyage.Status == VoyageStatusEnum.Complete || voyage.Status == VoyageStatusEnum.Failed || voyage.Status == VoyageStatusEnum.Cancelled) return;

            List<Mission> missions = await _Database.Missions.EnumerateByVoyageAsync(voyageId, token).ConfigureAwait(false);
            foreach (Mission mission in missions)
            {
                if (mission.Status != MissionStatusEnum.Pending && mission.Status != MissionStatusEnum.Assigned && mission.Status != MissionStatusEnum.Blocked
                    && !MissionStateMachine.IsWaiting(mission.Status)) continue;

                MissionStatusEnum missionStatusBefore = mission.Status;
                mission.CompletedUtc = DateTime.UtcNow;
                if (!await Transitions.TryTransitionAsync(mission, new[] { missionStatusBefore }, MissionStatusEnum.Cancelled, null, token).ConfigureAwait(false)) continue;
                if (!String.IsNullOrEmpty(mission.CaptainId))
                {
                    Captain? owner = await _Database.Captains.ReadAsync(mission.CaptainId, token).ConfigureAwait(false);
                    // Legacy snapshots may have other work without durable slots until reconciliation.
                    bool legacySibling = owner?.ActiveMissionCount == 0 &&
                        (await _Database.Missions.EnumerateByCaptainAsync(mission.CaptainId, token).ConfigureAwait(false))
                        .Any(other => other.Id != mission.Id && (other.Status == MissionStatusEnum.Assigned || other.Status == MissionStatusEnum.InProgress));
                    if (!legacySibling)
                        await _Database.Captains.TryReleaseFromMissionAsync(mission.CaptainId, mission.Id, token).ConfigureAwait(false);
                }
                await _Admiral.BlackBox.RecordMissionFailureAsync(mission, missionStatusBefore, BlackBoxStepEnum.OperatorTransition,
                    context => context.Reason = "The fleet action run that dispatched voyage " + voyageId + " was cancelled.", token).ConfigureAwait(false);
            }

            VoyageStatusEnum voyageStatusBefore = voyage.Status;
            voyage.Status = VoyageStatusEnum.Cancelled;
            voyage.CompletedUtc = DateTime.UtcNow;
            voyage.LastUpdateUtc = DateTime.UtcNow;
            await _Database.Voyages.UpdateAsync(voyage, token).ConfigureAwait(false);
            await _Admiral.BlackBox.RecordVoyageFailureAsync(voyage, voyageStatusBefore, BlackBoxStepEnum.Cancelled,
                "The fleet action run that dispatched this voyage was cancelled.", null, token).ConfigureAwait(false);
        }

        #endregion
    }
}
