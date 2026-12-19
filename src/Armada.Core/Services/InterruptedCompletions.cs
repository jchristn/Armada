namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Finishes completions that an Admiral stop or an error cut off after the run was WorkProduced. Their checks (scope,
    /// boundary scan, findings, verdict, Definition of Done, review gate) start again; until then the work is not landed and not
    /// handed on.
    /// </summary>
    internal sealed class InterruptedCompletions
    {
        internal const int MaxResumptions = 3;
        private const string _Header = "[InterruptedCompletions] ";
        private static readonly TimeSpan _Kept = TimeSpan.FromDays(3650);
        private readonly MissionService _Service;
        private readonly MissionServiceContext _Context;
        private readonly RecoveryStateStore _Store;

        internal InterruptedCompletions(MissionService service, MissionServiceContext context)
        {
            _Service = service ?? throw new ArgumentNullException(nameof(service));
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Store = new RecoveryStateStore(context.Database, context.Logging);
        }

        internal Task BeginAsync(string missionId, int resumptions, CancellationToken token)
        {
            return _Store.SaveAsync(RecoveryStateKinds.Completion, missionId, new CompletionMark { Resumptions = resumptions }, DateTime.UtcNow.Add(_Kept), token);
        }

        // Not cancelled: a mark that stays would run the checks of finished work again.
        internal async Task EndAsync(string missionId)
        {
            await _Store.DeleteAsync(RecoveryStateKinds.Completion, missionId, CancellationToken.None).ConfigureAwait(false);

            // Missions below this one wait for the end of its checks.
            _Service.DispatchRequested?.Invoke();
        }

        internal async Task<bool> IsOpenAsync(string missionId, CancellationToken token)
        {
            return await _Context.Database.RecoveryState.ReadAsync(RecoveryStateKinds.Completion, missionId, token).ConfigureAwait(false) != null;
        }

        internal async Task<int> ResumeAsync(CancellationToken token)
        {
            int resumed = 0;
            foreach (KeyValuePair<string, CompletionMark> open in await _Store.LoadAsync<CompletionMark>(RecoveryStateKinds.Completion, token).ConfigureAwait(false))
            {
                if (_Context.CompletionRuns.IsInFlight(open.Key)) continue;
                try
                {
                    if (await ResumeOneAsync(open.Key, open.Value.Resumptions, token).ConfigureAwait(false)) resumed++;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                {
                    _Context.Logging.Warn(_Header + "the completion of mission " + open.Key + " was cut off again: " + ex.ToString());
                }
            }

            return resumed;
        }

        private async Task<bool> ResumeOneAsync(string missionId, int resumptions, CancellationToken token)
        {
            Mission? mission = await _Context.Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            if (mission?.Status != MissionStatusEnum.WorkProduced)
            {
                // A run that is not WorkProduced yet stores its mark just before it is.
                if (mission == null || !RecoveryDecisionTable.StoppedStatuses.Contains(mission.Status) || mission.Status == MissionStatusEnum.Review) await EndAsync(missionId).ConfigureAwait(false);
                return false;
            }

            Dock? dock = await MissionDockResolver.ReadAsync(_Context.Database, mission, token).ConfigureAwait(false);
            if (_Context.StageCheckRunner.IsWaitingForHarbor(dock)) return false;

            // Its checks ended when the stages of its plan exist or its work was sent back. The stage that goes on needs the branch.
            if (mission.FanOutCompletedUtc.HasValue || await WasSentBackAsync(mission, token).ConfigureAwait(false))
            {
                if (dock != null) await _Context.Docks.ReclaimAsync(dock.Id, token: token, forceReason: "pipeline handoff: the next stage takes over branch " + (mission.BranchName ?? dock.BranchName), caller: "InterruptedCompletion").ConfigureAwait(false);
                await EndAsync(missionId).ConfigureAwait(false);
                return true;
            }

            if (resumptions >= MaxResumptions)
            {
                mission.CompletedUtc = DateTime.UtcNow;
                mission.FailureKind = MissionFailureKindEnum.Infra;
                mission.FailureReason = "The checks of this work were cut off " + (resumptions + 1) + " times, so it was not landed. Its commits are kept on branch " + (mission.BranchName ?? "(none)") + ". Restart the mission to run it again.";
                if (await _Service.Transitions.TryTransitionAsync(mission, new[] { MissionStatusEnum.WorkProduced }, MissionStatusEnum.Failed, null, token).ConfigureAwait(false))
                {
                    await _Context.MissionFailureCapture.RecordFailureAsync(mission, MissionStatusEnum.WorkProduced, BlackBoxStepEnum.Interrupted, dock, null, token).ConfigureAwait(false);
                    await _Context.MissionHandoffService.CancelDependentPipelineStagesAsync(mission, token).ConfigureAwait(false);
                    await _Context.MissionHandoffService.UpdateVoyageTerminalStatusAsync(mission.VoyageId, token).ConfigureAwait(false);
                }

                await EndAsync(missionId).ConfigureAwait(false);
                return false;
            }

            _Context.Logging.Info(_Header + "the completion of mission " + missionId + " was cut off; running its checks again (" + (resumptions + 1) + " of " + MaxResumptions + ")");
            await BeginAsync(missionId, resumptions + 1, token).ConfigureAwait(false);
            Captain? captain = String.IsNullOrEmpty(mission.CaptainId) ? null : await _Context.Database.Captains.ReadAsync(mission.CaptainId, token).ConfigureAwait(false);
            await _Context.StageCompletionHandler.ResumeCompletionAsync(captain ?? new Captain(), missionId, token).ConfigureAwait(false);
            return true;
        }

        private async Task<bool> WasSentBackAsync(Mission mission, CancellationToken token)
        {
            if (String.IsNullOrEmpty(mission.VoyageId)) return false;
            List<Mission> voyage = await _Context.Database.Missions.EnumerateByVoyageAsync(mission.VoyageId, token).ConfigureAwait(false);
            return voyage.Any(m => m.DependsOnMissionId == mission.Id && m.ReworkRound > 0 && DutyResolver.Of(m) == DutyEnum.Build);
        }
    }
}
