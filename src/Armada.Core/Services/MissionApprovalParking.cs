namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Parks a mission on a command prompt or a proposal and resumes it (AG-2.24, AG-2.21). <see cref="IMissionWaiting"/> ends
    /// the run and keeps its work; this class knows which answers a mission waits for, and starts it again in
    /// <see cref="MissionStatusEnum.WaitingForApproval"/> with a note that says what was asked and what was decided.
    /// </summary>
    internal sealed class MissionApprovalParking : ICliPermissionParking, IProposalParking
    {
        private const int _MaxProposals = 100;
        private const int _MaxResult = 2000;

        private readonly DatabaseDriver _Database;
        private readonly IMissionWaiting _Waiting;

        internal MissionApprovalParking(DatabaseDriver database, IMissionWaiting waiting)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Waiting = waiting ?? throw new ArgumentNullException(nameof(waiting));
        }

        /// <inheritdoc />
        public async Task<bool> ParkAsync(CliPermissionRequest request, CancellationToken token = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            return await _Waiting.ParkAsync(request.MissionId, MissionStatusEnum.WaitingForApproval, request.Id, "an answer to " + request.ToolName, token).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<bool> ParkAsync(Proposal proposal, CancellationToken token = default)
        {
            if (proposal == null) throw new ArgumentNullException(nameof(proposal));
            bool parked = await _Waiting.ParkAsync(proposal.MissionId, MissionStatusEnum.WaitingForApproval, proposal.Id, "an answer to " + proposal.ToolName, token).ConfigureAwait(false);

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
            return await _Waiting.ResumeAsync(mission.Id, MissionStatusEnum.WaitingForApproval, Note(answers, proposals), token).ConfigureAwait(false);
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
    }
}
