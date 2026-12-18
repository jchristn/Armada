namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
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
    /// Parks a mission on a command prompt or a proposal and resumes it (AG-2.24, AG-2.21). Parking stops the process, commits the work to the
    /// mission's branch, gives the dock and the captain back, and leaves the mission in
    /// <see cref="MissionStatusEnum.WaitingForApproval"/>, where no seat, budget or recovery allowance is used. The answer puts
    /// it back to Pending with a note that says what was asked and what was decided.
    /// </summary>
    internal sealed class MissionApprovalParking : ICliPermissionParking, IProposalParking
    {
        internal const string ParkedEvent = "mission.waiting_for_approval";
        internal const string ResumedEvent = "mission.approval_answered";

        private const string _Header = "[MissionApprovalParking] ";
        private const int _MaxProposals = 100;
        private const int _MaxResult = 2000;
        private static readonly MissionStatusEnum[] _Running = new[] { MissionStatusEnum.InProgress, MissionStatusEnum.Testing };
        private static readonly MissionStatusEnum[] _Waiting = new[] { MissionStatusEnum.WaitingForApproval };

        private readonly AdmiralService _Admiral;
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;

        internal MissionApprovalParking(AdmiralService admiral)
        {
            _Admiral = admiral ?? throw new ArgumentNullException(nameof(admiral));
            _Database = admiral.Database;
            _Logging = admiral.Logging;
        }

        /// <inheritdoc />
        public async Task<bool> ParkAsync(CliPermissionRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            return await ParkAsync(request.MissionId, request.Id, request.ToolName, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> ParkAsync(Proposal proposal, CancellationToken token = default)
        {
            if (proposal == null) throw new ArgumentNullException(nameof(proposal));
            bool parked = await ParkAsync(proposal.MissionId, proposal.Id, proposal.ToolName, token).ConfigureAwait(false);

            // The answer may have come while the process stopped.
            Proposal? now = parked ? await _Database.Proposals.ReadAsync(proposal.TenantId!, proposal.Id, token).ConfigureAwait(false) : null;
            if (now != null && now.Status != ProposalStatusEnum.Pending) await ResumeAsync(now, token).ConfigureAwait(false);
            return parked;
        }

        /// <inheritdoc />
        public async Task<bool> ResumeAsync(Proposal proposal, CancellationToken token = default)
        {
            if (proposal == null) throw new ArgumentNullException(nameof(proposal));
            Mission? mission = String.IsNullOrEmpty(proposal.MissionId) ? null : await _Database.Missions.ReadAsync(proposal.MissionId, token).ConfigureAwait(false);
            return mission != null && await ResumeAsync(mission, token).ConfigureAwait(false);
        }

        private async Task<bool> ParkAsync(string? missionId, string askId, string toolName, CancellationToken token)
        {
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

            string? dockId = mission.DockId;
            MissionTransitionRequest wait = new MissionTransitionRequest { To = MissionStatusEnum.WaitingForApproval, ExpectedLastUpdateUtc = mission.LastUpdateUtc };
            wait.AllowedFrom.Add(mission.Status);
            mission.CaptainId = null;
            mission.DockId = null;
            mission.ProcessId = null;
            mission.StartedUtc = null;
            mission.AgentOutput = null;
            if (!await _Admiral.Transitions.TryTransitionAsync(mission, wait, token).ConfigureAwait(false))
            {
                _Logging.Warn(_Header + "mission " + mission.Id + " changed while it was parked on " + askId + "; keeping the newer state");
                return true;
            }

            if (!String.IsNullOrEmpty(dockId))
            {
                Mission holder = mission.AdmissionView();
                holder.DockId = dockId;
                await _Admiral.Recovery.ReclaimDockAsync(captain, holder, token).ConfigureAwait(false);
            }

            await _Admiral.Captains.ReleaseAsync(captain, token).ConfigureAwait(false);
            _Logging.Info(_Header + "mission " + mission.Id + " waits for the answer to " + askId + " (" + toolName + ")");
            await EmitAsync(ParkedEvent, "Waiting for an answer to " + toolName + ": " + mission.Title, mission, captain.Id, token).ConfigureAwait(false);
            _Admiral.RequestDispatch();
            return true;
        }

        /// <inheritdoc />
        public async Task<bool> ResumeAsync(CliPermissionRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            Mission? mission = String.IsNullOrEmpty(request.MissionId) ? null : await _Database.Missions.ReadAsync(request.MissionId, token).ConfigureAwait(false);
            return mission != null && await ResumeAsync(mission, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<int> ReconcileAsync(CancellationToken token = default)
        {
            int resumed = 0;
            foreach (Mission mission in await _Database.Missions.EnumerateByStatusAsync(MissionStatusEnum.WaitingForApproval, token).ConfigureAwait(false))
            {
                if (await ResumeAsync(mission, token).ConfigureAwait(false)) resumed++;
            }

            return resumed;
        }

        private async Task<bool> ResumeAsync(Mission mission, CancellationToken token)
        {
            if (mission.Status != MissionStatusEnum.WaitingForApproval) return false;
            List<CliPermissionRequest> requests = await _Database.CliPermissionRequests.EnumerateAsync(new CliPermissionRequestQuery { MissionId = mission.Id, MaxResults = 1000 }, token).ConfigureAwait(false);
            if (requests.Any(r => r.Status == CliPermissionRequestStatusEnum.Pending)) return false;

            // The landing of its own work is asked for after a mission ends, so it holds nothing here.
            List<Proposal> proposals = (await _Database.Proposals.EnumerateAsync(new ProposalQuery { TenantId = mission.TenantId, MissionId = mission.Id, MaxResults = _MaxProposals }, token).ConfigureAwait(false)).Objects.Where(p => p.OriginKey == null).OrderBy(p => p.CreatedUtc).ToList();
            if (proposals.Any(p => p.Status == ProposalStatusEnum.Pending || p.Status == ProposalStatusEnum.Approved)) return false;
            List<CliPermissionRequest> answers = requests.Where(r => r.ParkedUtc.HasValue && r.DecisionSource == CliPermissionDecisionSourceEnum.Approver && r.AppliedUtc == null).OrderBy(r => r.CreatedUtc).ToList();
            MissionNotes.Set(mission, MissionNoteKindEnum.Resume, Note(answers, proposals));
            if (!await _Admiral.Transitions.TryTransitionAsync(mission, _Waiting, MissionStatusEnum.Pending, null, token).ConfigureAwait(false)) return false;
            _Logging.Info(_Header + "mission " + mission.Id + " starts again with " + (answers.Count + proposals.Count) + " answer(s)");
            await EmitAsync(ResumedEvent, "Answered, starting again: " + mission.Title, mission, null, token).ConfigureAwait(false);
            _Admiral.RequestDispatch();
            return true;
        }

        private static string Note(List<CliPermissionRequest> answers, List<Proposal> proposals)
        {
            string note = "Your previous run was stopped while it waited for a person to answer. Its committed work is on this branch; continue from it rather than starting over.";
            foreach (CliPermissionRequest answer in answers)
            {
                note += "\n- " + answer.ToolName + ": " + answer.SummaryText + "\n  "
                    + (answer.Status == CliPermissionRequestStatusEnum.Allowed ? "Allowed. Make the same call again and it runs." : "Denied. Do not make this call; continue without it or explain what you need.");
                if (!String.IsNullOrWhiteSpace(answer.DecisionMessage)) note += " The approver wrote: " + answer.DecisionMessage;
            }

            foreach (Proposal proposal in proposals) note += "\n- " + proposal.Id + " (" + proposal.ToolName + "): " + proposal.SummaryText + "\n  " + Outcome(proposal);
            return note;
        }

        private static string Outcome(Proposal proposal)
        {
            string why = String.IsNullOrWhiteSpace(proposal.DecisionReason) ? "" : " " + proposal.DecisionReason;
            switch (proposal.Status)
            {
                case ProposalStatusEnum.Executed: return "Approved, and it ran. Do not make this call again." + why + " Result: " + Clip(proposal.ResultText);
                case ProposalStatusEnum.Failed: return "Approved, but it failed: " + Clip(proposal.ErrorText ?? proposal.ResultText) + why;
                case ProposalStatusEnum.Stale: return "It did not run, because what it was based on had changed." + why + " Ask again if it is still needed.";
                case ProposalStatusEnum.Expired: return "It did not run. Nobody answered before your deadline.";
                default: return "Denied. Do not make this call; continue without it or explain what you need." + why;
            }
        }

        private static string Clip(string? text)
        {
            return String.IsNullOrEmpty(text) ? "none" : text.Length <= _MaxResult ? text : text.Substring(0, _MaxResult) + "...";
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
                // A Harbor that cannot confirm the stop. The run goes on, and gets the decision when it asks again.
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
                _Logging.Warn(_Header + "could not commit the work of mission " + mission.Id + " before it was parked: " + ex.Message);
            }
        }

        private Task EmitAsync(string eventType, string message, Mission mission, string? captainId, CancellationToken token)
        {
            return _Admiral.EmitEventAsync(eventType, message, entityType: "mission", entityId: mission.Id, captainId: captainId, missionId: mission.Id,
                vesselId: mission.VesselId, voyageId: mission.VoyageId, token: token, tenantId: mission.TenantId, userId: mission.UserId);
        }
    }
}
