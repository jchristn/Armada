namespace Armada.Server.Ask
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Asks the approvers whether held work may land, with a proposal that carries its diff (AG-2.14). One run of a mission is
    /// asked about once. The proposal goes to the conversation the work came from when there is one. Thread safe.
    /// </summary>
    public sealed class LandingProposalService : ILandingProposals
    {
        private const int _MaxDiff = 262144;
        private readonly DatabaseDriver _Database;
        private readonly ConversationService _Conversations;
        private readonly ProposalRules _Rules;
        private readonly LandingProposalEvents _Events;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="conversations">Conversation service.</param>
        /// <param name="authority">Authority service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public LandingProposalService(DatabaseDriver database, ConversationService conversations, AuthorityService authority)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Conversations = conversations ?? throw new ArgumentNullException(nameof(conversations));
            _Rules = new ProposalRules(database, authority);
            _Events = new LandingProposalEvents(database);
        }

        /// <inheritdoc />
        public async Task ProposeAsync(LandingProposal landing, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(landing);
            string tenantId = String.IsNullOrEmpty(landing.TenantId) ? Armada.Core.Constants.DefaultTenantId : landing.TenantId;
            Proposal proposal = new Proposal
            {
                TenantId = tenantId,
                UserId = landing.UserId,
                EmployeeId = landing.RequestedByEmployeeId,
                ExecutiveId = await _Rules.FindExecutiveAsync(tenantId, landing.RequestedByEmployeeId, token).ConfigureAwait(false),
                LineageId = landing.LineageId,
                MissionId = landing.MissionId,
                ToolName = HeldLandingDenials.LandingToolName,
                ArgumentsText = JsonSerializer.Serialize(new { missionId = landing.MissionId }),
                SummaryText = "Land \"" + landing.Title + "\"" + (String.IsNullOrEmpty(landing.TargetBranch) ? "" : " on " + landing.TargetBranch)
                    + " (" + landing.FilesChanged + " files, +" + landing.LinesAdded + " -" + landing.LinesRemoved + ")",
                Source = ProposalSourceEnum.Captain,
                Status = ProposalStatusEnum.Pending,
                Reason = AuthorityReasonEnum.NotGranted,
                MissingKind = landing.MissingKind,
                OriginKey = OriginOf(landing.MissionId, landing.RunStartedUtc, null),
                BasisKind = ProposalBasisEnum.BranchHead,
                BasisReference = landing.MissionId,
                BasisValue = landing.CommitHash,
                DiffText = Cut(landing.Diff),
                FilesChanged = landing.FilesChanged,
                LinesAdded = landing.LinesAdded,
                LinesRemoved = landing.LinesRemoved
            };
            Conversation? conversation = await FindConversationAsync(landing, tenantId, token).ConfigureAwait(false);
            if (await FileAsync(_Database, _Conversations, conversation, proposal, token).ConfigureAwait(false)) await _Events.ProposeAsync(landing, token).ConfigureAwait(false);
        }

        // Files the question Armada itself asks about a landing. It carries the diff and answers for the whole run, so it takes the
        // place of one that a retry_landing call filed a moment before. False when it was filed before.
        internal static async Task<bool> FileAsync(DatabaseDriver database, ConversationService conversations, Conversation? conversation, Proposal proposal, CancellationToken token)
        {
            using IDisposable gate = await PendingLandingApprovals.EnterAsync(proposal.MissionId!, token).ConfigureAwait(false);
            string id = proposal.Id;
            Proposal stored = await conversations.CreateProposalAsync(conversation, proposal, true, token).ConfigureAwait(false);
            bool isNew = String.Equals(stored.Id, id, StringComparison.Ordinal);

            // Filing that was cut short after the proposal was stored is taken up here, so this also runs for one filed before.
            Mission? mission = await ProposalRules.ReadMissionAsync(database, stored, stored.MissionId, token).ConfigureAwait(false);
            if (mission == null) return isNew;
            List<Proposal> waiting = await PendingLandingApprovals.FindAsync(database, mission, token).ConfigureAwait(false);
            // One that was answered, lapsed or asks about an earlier run takes nobody's place: a request made since is the one that waits.
            if (!waiting.Any(p => String.Equals(p.Id, stored.Id, StringComparison.Ordinal))) return isNew;
            foreach (Proposal earlier in waiting)
            {
                if (earlier.OriginKey != null) continue;
                ProposalAnswer closed = new ProposalAnswer { Reason = "Armada asks about this landing itself now, with its diff, so nobody has to ask again." };
                if (!await database.Proposals.TryAnswerAsync(earlier.TenantId!, earlier.Id, ProposalStatusEnum.Stale, closed, token).ConfigureAwait(false)) continue;
                Proposal answered = await database.Proposals.ReadAsync(earlier.TenantId!, earlier.Id, token).ConfigureAwait(false) ?? earlier;
                conversations.AnnounceProposal(answered.ConversationId.Length == 0 ? null : await conversations.ReadConversationInternalAsync(answered.ConversationId, token).ConfigureAwait(false), answered);
            }

            return isNew;
        }

        // The run the proposal is about, and the commit when it asks about the same run again.
        internal static string OriginOf(string missionId, DateTime? runStartedUtc, string? commitHash)
        {
            return "landing:" + missionId + ":" + runStartedUtc?.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture) + (commitHash == null ? "" : ":" + commitHash);
        }

        internal static string? Cut(string? diff)
        {
            return diff?.Length > _MaxDiff ? diff.Substring(0, _MaxDiff) + "\n... (cut)" : diff;
        }

        private async Task<Conversation?> FindConversationAsync(LandingProposal landing, string tenantId, CancellationToken token)
        {
            Lineage? lineage = String.IsNullOrEmpty(landing.LineageId) ? null : await _Database.Lineages.ReadAsync(landing.LineageId, token).ConfigureAwait(false);
            if (lineage?.RootKind != LineageRootKindEnum.Person || String.IsNullOrEmpty(lineage.RootReference)) return null;
            Conversation? conversation = await _Conversations.ReadConversationInternalAsync(lineage.RootReference, token).ConfigureAwait(false);
            return conversation != null && String.Equals(conversation.TenantId, tenantId, StringComparison.Ordinal) ? conversation : null;
        }
    }
}
