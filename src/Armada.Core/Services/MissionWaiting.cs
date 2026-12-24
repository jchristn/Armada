namespace Armada.Core.Services
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// The one way into and out of a waiting status (AG-7.8). Parking stops the process, commits the work to the mission's
    /// branch and frees the captain. The dock is kept for <see cref="Settings.WaitingSettings.DockKeepMinutes"/>, then its work is
    /// committed again and it is given back. Resuming gives a kept dock back first, because the next run builds its own from
    /// the branch, and then puts the mission back to Pending. Thread safe.
    /// </summary>
    internal sealed class MissionWaiting : IMissionWaiting
    {
        #region Private-Members

        private const string _Header = "[MissionWaiting] ";
        private const int _MaxSweep = 1000;
        private static readonly MissionStatusEnum[] _Running = new[] { MissionStatusEnum.InProgress, MissionStatusEnum.Testing };

        private readonly AdmiralService _Admiral;
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;

        #endregion

        #region Public-Members

        /// <inheritdoc />
        public IManagementTurns? Turns { get; set; } = null;

        #endregion

        #region Internal-Members

        /// <summary>
        /// The time, which a test moves.
        /// </summary>
        internal Func<DateTime> UtcNow { get; set; } = () => DateTime.UtcNow;

        #endregion

        #region Constructors-and-Factories

        internal MissionWaiting(AdmiralService admiral)
        {
            _Admiral = admiral ?? throw new ArgumentNullException(nameof(admiral));
            _Database = admiral.Database;
            _Logging = admiral.Logging;
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public async Task<bool> ParkAsync(string? missionId, MissionStatusEnum status, string referenceId, string what, CancellationToken token = default)
        {
            if (!MissionStateMachine.IsWaiting(status)) throw new ArgumentException(status + " is not a waiting status.", nameof(status));
            Mission? mission = String.IsNullOrEmpty(missionId) ? null : await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            if (mission == null || !_Running.Contains(mission.Status) || String.IsNullOrEmpty(mission.CaptainId)) return false;
            Captain? owner = await _Database.Captains.ReadAsync(mission.CaptainId, token).ConfigureAwait(false);
            if (owner == null) return false;
            Captain captain = owner.ForMission(mission);
            if (!await StopAsync(captain, mission, token).ConfigureAwait(false)) return false;

            // The process wrote its last word while it stopped.
            mission = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
            if (mission == null || !_Running.Contains(mission.Status) || !String.Equals(mission.CaptainId, captain.Id, StringComparison.Ordinal)) return true;
            await KeepWorkAsync(captain, mission, token).ConfigureAwait(false);

            MissionWait wait = new MissionWait { MissionId = mission.Id, TenantId = mission.TenantId, Status = status, ReferenceId = referenceId, CaptainId = captain.Id, SinceUtc = UtcNow() };
            await _Database.MissionWaits.SetAsync(wait, token).ConfigureAwait(false);
            MissionTransitionRequest request = new MissionTransitionRequest { To = status, ExpectedLastUpdateUtc = mission.LastUpdateUtc };
            request.AllowedFrom.Add(mission.Status);
            mission.CaptainId = null;
            mission.ProcessId = null;
            mission.StartedUtc = null;
            mission.AgentOutput = null;
            if (!await _Admiral.Transitions.TryTransitionAsync(mission, request, token).ConfigureAwait(false))
            {
                await _Database.MissionWaits.DeleteAsync(mission.Id, token).ConfigureAwait(false);
                _Logging.Warn(_Header + "mission " + mission.Id + " changed while it was parked on " + referenceId + "; keeping the newer state");
                return true;
            }

            await _Admiral.Captains.ReleaseAsync(captain, token).ConfigureAwait(false);
            if (_Admiral.Settings.Waiting.DockKeepMinutes == 0) await GiveDockBackAsync(mission, wait, false, token).ConfigureAwait(false);
            _Logging.Info(_Header + "mission " + mission.Id + " is " + status + ": " + referenceId + " (" + what + ")");
            await EmitAsync(ParkedEvent(status), "Waiting for " + what + ": " + mission.Title, mission, captain.Id, token).ConfigureAwait(false);
            _Admiral.RequestDispatch();
            return true;
        }

        /// <inheritdoc />
        public async Task<bool> ResumeAsync(string? missionId, MissionStatusEnum status, string note, CancellationToken token = default)
        {
            Mission? mission = String.IsNullOrEmpty(missionId) ? null : await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            if (mission == null || mission.Status != status || !MissionStateMachine.IsWaiting(status)) return false;

            // The branch can be checked out in one worktree only, so a kept dock goes before the next run gets its own.
            MissionWait? wait = await _Database.MissionWaits.ReadAsync(mission.Id, token).ConfigureAwait(false);
            if (!await GiveDockBackAsync(mission, wait, true, token).ConfigureAwait(false)) return false;
            mission = await _Database.Missions.ReadAsync(mission.Id, token).ConfigureAwait(false);
            if (mission == null || mission.Status != status) return false;
            MissionNotes.Set(mission, MissionNoteKindEnum.Resume, note);
            if (!await _Admiral.Transitions.TryTransitionAsync(mission, new[] { status }, MissionStatusEnum.Pending, null, token).ConfigureAwait(false)) return false;
            await _Database.MissionWaits.DeleteAsync(mission.Id, token).ConfigureAwait(false);
            _Logging.Info(_Header + "mission " + mission.Id + " starts again from " + status);
            await EmitAsync(ResumedEvent(status), "Answered, starting again: " + mission.Title, mission, null, token).ConfigureAwait(false);
            _Admiral.RequestDispatch();
            return true;
        }

        /// <inheritdoc />
        public async Task<int> SweepAsync(CancellationToken token = default)
        {
            int acted = 0;
            DateTime now = UtcNow();
            foreach (MissionWait wait in await _Database.MissionWaits.EnumerateAsync(_MaxSweep, token).ConfigureAwait(false))
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    Mission? mission = await _Database.Missions.ReadAsync(wait.MissionId, token).ConfigureAwait(false);
                    if (mission == null || !MissionStateMachine.IsWaiting(mission.Status))
                    {
                        // Cancelled or failed while it waited. A row this young may belong to a run that is being parked.
                        if (mission == null || now - wait.SinceUtc > TimeSpan.FromMinutes(5)) await _Database.MissionWaits.DeleteAsync(wait.MissionId, token).ConfigureAwait(false);
                        continue;
                    }

                    if (wait.DockReclaimedUtc == null && now - wait.SinceUtc >= TimeSpan.FromMinutes(_Admiral.Settings.Waiting.DockKeepMinutes)
                        && await GiveDockBackAsync(mission, wait, true, token).ConfigureAwait(false)) acted++;
                    int notice = _Admiral.Settings.Waiting.ManagerNoticeMinutes;
                    if (wait.ManagerToldUtc == null && notice > 0 && now - wait.SinceUtc >= TimeSpan.FromMinutes(notice) && await TellManagerAsync(mission, wait, now, token).ConfigureAwait(false)) acted++;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "sweep of waiting mission " + wait.MissionId + " failed: " + ex.Message);
                }
            }

            return acted;
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// The event written when a mission begins to wait.
        /// </summary>
        /// <param name="status">Waiting status.</param>
        /// <returns>Event type.</returns>
        internal static string ParkedEvent(MissionStatusEnum status)
        {
            switch (status)
            {
                case MissionStatusEnum.AwaitingAnswer: return "mission.awaiting_answer";
                case MissionStatusEnum.AwaitingAmendment: return "mission.awaiting_amendment";
                default: return "mission.waiting_for_approval";
            }
        }

        /// <summary>
        /// The event written when a waiting mission starts again.
        /// </summary>
        /// <param name="status">The status it waited in.</param>
        /// <returns>Event type.</returns>
        internal static string ResumedEvent(MissionStatusEnum status)
        {
            switch (status)
            {
                case MissionStatusEnum.AwaitingAnswer: return "mission.answer_received";
                case MissionStatusEnum.AwaitingAmendment: return "mission.amendment_received";
                default: return "mission.approval_answered";
            }
        }

        #endregion

        #region Private-Methods

        // True when the mission holds no dock any more. The work was committed when it began to wait; a person may have changed
        // the kept dock since, so it is committed again.
        private async Task<bool> GiveDockBackAsync(Mission mission, MissionWait? wait, bool commit, CancellationToken token)
        {
            string? dockId = mission.DockId;
            if (!String.IsNullOrEmpty(dockId))
            {
                Captain? captain = String.IsNullOrEmpty(wait?.CaptainId) ? null : await _Database.Captains.ReadAsync(wait.CaptainId, token).ConfigureAwait(false);
                if (commit && captain != null) await KeepWorkAsync(captain, mission, token).ConfigureAwait(false);
                MissionStatusEnum status = mission.Status;
                mission.DockId = null;
                if (!await _Database.Missions.TryUpdateIfStatusAsync(mission, new[] { status }, token).ConfigureAwait(false)) return false;
                bool reclaimed = false;
                try
                {
                    reclaimed = await _Admiral.Docks.ReclaimAsync(dockId, token: token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is InvalidOperationException || ex is IOException || ex is TimeoutException || ex is System.Collections.Generic.KeyNotFoundException)
                {
                    _Logging.Warn(_Header + "could not give back dock " + dockId + " of waiting mission " + mission.Id + ": " + ex.Message);
                    reclaimed = ex is System.Collections.Generic.KeyNotFoundException;
                }

                if (!reclaimed)
                {
                    mission.DockId = dockId;
                    await _Database.Missions.TryUpdateIfStatusAsync(mission, new[] { status }, token).ConfigureAwait(false);
                    return false;
                }
            }

            if (wait != null && wait.DockReclaimedUtc == null)
            {
                wait.DockReclaimedUtc = UtcNow();
                await _Database.MissionWaits.SetAsync(wait, token).ConfigureAwait(false);
            }

            return true;
        }

        private async Task<bool> TellManagerAsync(Mission mission, MissionWait wait, DateTime now, CancellationToken token)
        {
            string text = "Mission " + mission.Id + " (" + mission.Title + ") has waited since " + wait.SinceUtc.ToString("yyyy-MM-dd HH:mm") + " UTC: " + Describe(wait) + " Its work is kept and it holds no seat.";
            IManagementTurns? turns = Turns;
            Employee? manager = await new ManagerLine(_Database).FirstAsync(mission.TenantId, mission.EmployeeId, mission.LineageId, token).ConfigureAwait(false);
            if (manager != null && turns == null) return false;
            wait.ManagerToldUtc = now;
            await _Database.MissionWaits.SetAsync(wait, token).ConfigureAwait(false);
            if (manager != null)
            {
                EmployeeInboxItem note = new EmployeeInboxItem
                {
                    TenantId = manager.TenantId ?? Constants.DefaultTenantId, EmployeeId = manager.Id, SenderEmployeeId = mission.EmployeeId, SenderUserId = mission.UserId, LineageId = mission.LineageId,
                    DedupeKey = "mission-waits:" + mission.Id + ":" + wait.ReferenceId, Body = text
                };
                await turns!.FileAsync(manager, note, token).ConfigureAwait(false);
            }

            await EmitAsync("mission.waiting_long", text, mission, null, token).ConfigureAwait(false);
            return true;
        }

        private static string Describe(MissionWait wait)
        {
            switch (wait.Status)
            {
                case MissionStatusEnum.AwaitingAnswer: return DisputeWaits.IsDispute(wait) ? "it is a review that needs the decision of the dispute over finding " + wait.ReferenceId + "." : "it needs the answer to " + wait.ReferenceId + ".";
                case MissionStatusEnum.AwaitingAmendment: return "it needs a change to the plan (" + wait.ReferenceId + ").";
                default: return "it needs a person to answer " + wait.ReferenceId + " in Needs You.";
            }
        }

        private async Task<bool> StopAsync(Captain captain, Mission mission, CancellationToken token)
        {
            if (!captain.ProcessId.HasValue) return true;
            if (_Admiral.Captains.OnStopAgent == null) return false;
            try
            {
                await _Admiral.Captains.OnStopAgent.Invoke(captain).ConfigureAwait(false);
                return true;
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
            {
                // A Harbor that cannot confirm the stop. The run goes on, and gets the answer when it asks again.
                _Logging.Warn(_Header + "could not stop mission " + mission.Id + " to wait for an answer: " + ex.Message);
                return false;
            }
        }

        private async Task KeepWorkAsync(Captain captain, Mission mission, CancellationToken token)
        {
            Dock? dock = String.IsNullOrEmpty(mission.DockId) ? null : await _Database.Docks.ReadAsync(mission.DockId, token).ConfigureAwait(false);
            if (dock == null) return;
            try
            {
                await _Admiral.Missions.CommitDockWorkAsync(mission, captain, dock, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is IOException || ex is TimeoutException)
            {
                _Logging.Warn(_Header + "could not commit the work of mission " + mission.Id + " before it waits: " + ex.Message);
            }
        }

        private Task EmitAsync(string eventType, string message, Mission mission, string? captainId, CancellationToken token)
        {
            return _Admiral.EmitEventAsync(eventType, message, entityType: "mission", entityId: mission.Id, captainId: captainId, missionId: mission.Id,
                vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token, tenantId: mission.TenantId, userId: mission.UserId);
        }

        #endregion
    }
}
