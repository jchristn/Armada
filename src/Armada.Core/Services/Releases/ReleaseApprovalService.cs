namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// The cards that ask a person for a version number or for a withdrawal (AG-8.11, AG-8.15). Only a person answers one, and each
    /// is answered once.
    /// </summary>
    public sealed class ReleaseApprovalService : IReleaseApprovalReader
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ReleaseEvents _Events;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="events">Events.</param>
        public ReleaseApprovalService(DatabaseDriver database, ReleaseEvents events)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Events = events ?? throw new ArgumentNullException(nameof(events));
        }

        #endregion

        #region Public-Members

        /// <summary>
        /// What declaring a push lost means. The clients translate it as it is.
        /// </summary>
        public const string LostPushNote = "The release ends as failed. The version may be published, so Armada does not push it again. If the Harbor comes back, Armada corrects the record and pushes nothing.";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Ask for the version of a release.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="vessel">The vessel.</param>
        /// <param name="settings">How it is released.</param>
        /// <param name="registries">The registries it publishes to.</param>
        /// <param name="proposal">What is proposed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The card.</returns>
        public async Task<ReleaseApproval> OpenVersionAsync(ReleaseRun run, Vessel vessel, VesselReleaseSettings settings, List<PackageRegistry> registries, ReleaseProposal proposal, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(vessel);
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(registries);
            ArgumentNullException.ThrowIfNull(proposal);
            ReleaseApproval approval = new ReleaseApproval
            {
                TenantId = run.TenantId, ReleaseId = run.ReleaseId, VesselId = run.VesselId, LineageId = run.LineageId, Kind = ReleaseApprovalKindEnum.Version, CurrentVersion = proposal.CurrentVersion,
                ProposedVersion = run.ProposedVersion ?? proposal.Version, Reason = run.ProposalReason ?? proposal.Reason, CommitHash = proposal.CommitHash, ChangeSetHash = proposal.ChangeSetHash,
                FirstRelease = proposal.CurrentVersion == null, PermanenceNote = Permanence(registries), RequestedByUserId = run.UserId, RequestedByEmployeeId = run.EmployeeId, Lines = LinesOf(vessel, settings, registries, proposal)
            };
            approval.ProposedBump = approval.ProposedVersion == proposal.Version && !approval.FirstRelease ? proposal.Bump : BumpOf(proposal.Alternatives, approval.ProposedVersion);
            return await OpenAsync(approval, "Asked for the version of the next release of " + vessel.Name + ": " + approval.ProposedVersion + " is proposed.", token).ConfigureAwait(false);
        }

        /// <summary>
        /// Ask to take a release back.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="registries">The registries that hold it.</param>
        /// <param name="reason">Why.</param>
        /// <param name="userId">The person that asks, or null.</param>
        /// <param name="employeeId">The employee that asks, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The card. An open one is returned again.</returns>
        public async Task<ReleaseApproval> OpenWithdrawalAsync(ReleaseRun run, List<PackageRegistry> registries, string reason, string? userId, string? employeeId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(registries);
            if (String.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Say why the release should be withdrawn.", nameof(reason));
            ReleaseApproval? open = (await _Database.ReleaseApprovals.EnumerateByReleaseAsync(run.ReleaseId, token).ConfigureAwait(false)).FirstOrDefault(a => a.Kind == ReleaseApprovalKindEnum.Withdrawal && a.State == ReleaseApprovalStateEnum.Open);
            if (open != null) return open;
            List<ReleaseApprovalLine> lines = run.Packages.GroupBy(p => p.RegistryId + " " + p.Package).Select(g => g.First()).Select(p =>
            {
                PackageRegistry? registry = registries.FirstOrDefault(r => r.Id == p.RegistryId);
                return new ReleaseApprovalLine { Kind = ReleaseApprovalLineKindEnum.Package, Label = p.Package + " " + run.ApprovedVersion, Detail = registry == null ? p.RegistryId : registry.Name + ": " + RegistryKindRules.For(registry.Kind).WithdrawalAct, Reference = p.RegistryId };
            }).ToList();
            Number(lines);
            return await OpenAsync(new ReleaseApproval
            {
                TenantId = run.TenantId, ReleaseId = run.ReleaseId, VesselId = run.VesselId, LineageId = run.LineageId, Kind = ReleaseApprovalKindEnum.Withdrawal, CurrentVersion = run.ApprovedVersion, Reason = reason.Trim(),
                CommitHash = run.ReleaseCommit, RequestedByUserId = userId ?? run.UserId, RequestedByEmployeeId = employeeId, Lines = lines,
                PermanenceNote = "Withdrawing hides the version from new installs. Whoever has it keeps it, and the number cannot be used again at most registries."
            }, "Asked to withdraw " + run.ApprovedVersion + ": " + reason.Trim(), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Ask whether a push that nobody can confirm is lost.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="unknown">The intents whose push began.</param>
        /// <param name="registries">Their registries, as far as they exist.</param>
        /// <param name="why">Why nobody knows.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The card.</returns>
        public Task<ReleaseApproval> OpenLostPushAsync(ReleaseRun run, List<PublishIntent> unknown, List<PackageRegistry> registries, string why, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(unknown);
            ArgumentNullException.ThrowIfNull(registries);
            List<ReleaseApprovalLine> lines = unknown.Select(i => new ReleaseApprovalLine { Kind = ReleaseApprovalLineKindEnum.Package, Label = i.Package + " " + i.Version, Detail = registries.FirstOrDefault(r => r.Id == i.RegistryId)?.Name ?? i.RegistryId, Reference = i.RegistryId }).ToList();
            Number(lines);
            return OpenAsync(new ReleaseApproval
            {
                TenantId = run.TenantId, ReleaseId = run.ReleaseId, VesselId = run.VesselId, LineageId = run.LineageId, Kind = ReleaseApprovalKindEnum.LostPush, CurrentVersion = run.ApprovedVersion, Reason = why,
                CommitHash = run.ReleaseCommit, RequestedByUserId = run.UserId, RequestedByEmployeeId = run.EmployeeId, Lines = lines, PermanenceNote = LostPushNote
            }, "Asked whether the push of " + run.ApprovedVersion + " is lost.", token);
        }

        /// <summary>
        /// Read a card that the caller may see.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Card.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The card, or null.</returns>
        public async Task<ReleaseApproval?> ReadAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ReleaseApproval? approval = await _Database.ReleaseApprovals.ReadAsync(caller.IsAdmin ? null : caller.TenantId ?? "", id, token).ConfigureAwait(false);
            return approval == null || caller.IsAdmin || caller.IsTenantAdmin || caller.UserId != null && caller.UserId == approval.RequestedByUserId ? approval : null;
        }

        /// <summary>
        /// List the cards that the caller may see.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Page.</param>
        /// <param name="state">State, or null for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The cards, newest first.</returns>
        public Task<EnumerationResult<ReleaseApproval>> EnumerateAsync(AuthContext caller, EnumerationQuery query, ReleaseApprovalStateEnum? state, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            return _Database.ReleaseApprovals.EnumerateAsync(query, caller.IsAdmin ? null : caller.TenantId ?? "", state, caller.IsAdmin || caller.IsTenantAdmin ? null : caller.UserId ?? "", token);
        }

        /// <summary>
        /// Whether a caller may answer a card: a person who was asked, or who administers the tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="approval">Card.</param>
        /// <returns>True when they may.</returns>
        public static bool MayAnswer(AuthContext caller, ReleaseApproval approval)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(approval);
            if (!CallerKinds.IsPerson(caller)) return false;
            if (caller.IsAdmin) return true;
            return caller.TenantId == approval.TenantId && (caller.IsTenantAdmin || caller.UserId != null && caller.UserId == approval.RequestedByUserId);
        }

        /// <summary>
        /// Close an open card. The first to close it decides.
        /// </summary>
        /// <param name="approval">Card.</param>
        /// <param name="state">The state it closes with.</param>
        /// <param name="caller">The person that answered, or null when Armada closes it.</param>
        /// <param name="version">The approved version, or null.</param>
        /// <param name="comment">A comment, or null.</param>
        /// <param name="message">What happened.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when it was closed meanwhile.</returns>
        public async Task<bool> TryCloseAsync(ReleaseApproval approval, ReleaseApprovalStateEnum state, AuthContext? caller, string? version, string? comment, string message, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(approval);
            approval.State = state;
            approval.ApprovedVersion = version;
            approval.AnsweredByUserId = caller?.UserId;
            approval.AnsweredUtc = DateTime.UtcNow;
            approval.Comment = comment;
            if (!await _Database.ReleaseApprovals.TryCloseAsync(approval, token).ConfigureAwait(false)) return false;
            PublishTelemetry.Approval(approval.Kind, state);
            await _Events.ApprovalAsync(approval, message).ConfigureAwait(false);
            return true;
        }

        /// <inheritdoc />
        public async Task<ReleaseApprovalFacts?> FindAsync(string tenantId, string releaseId, CancellationToken token = default)
        {
            ReleaseRun? run = await _Database.ReleaseRuns.ReadAsync(releaseId, token).ConfigureAwait(false);
            if (run == null || run.TenantId != tenantId || run.ApprovalId == null || run.ApprovedByUserId == null || run.ApprovedVersion == null) return null;
            ReleaseApproval? approval = await _Database.ReleaseApprovals.ReadAsync(tenantId, run.ApprovalId, token).ConfigureAwait(false);
            if (approval == null || approval.State != ReleaseApprovalStateEnum.Approved) return null;
            UserMaster? person = await _Database.Users.ReadAsync(tenantId, run.ApprovedByUserId, token).ConfigureAwait(false);
            return new ReleaseApprovalFacts
            {
                Id = approval.Id, TenantId = tenantId, VesselId = run.VesselId, Version = run.ApprovedVersion, Commit = run.ReleaseCommit ?? approval.CommitHash, LineageId = run.LineageId, ApprovedByUserId = run.ApprovedByUserId,
                ApprovedByName = person == null ? null : String.IsNullOrWhiteSpace(person.FirstName + person.LastName) ? person.Email : (person.FirstName + " " + person.LastName).Trim(), ApprovedUtc = approval.AnsweredUtc ?? approval.LastUpdateUtc
            };
        }

        /// <summary>
        /// What cannot be taken back, for the registries of a release.
        /// </summary>
        /// <param name="registries">Registries.</param>
        /// <returns>One sentence for each kind.</returns>
        public static string Permanence(IEnumerable<PackageRegistry> registries)
        {
            ArgumentNullException.ThrowIfNull(registries);
            List<string> notes = registries.Select(r => r.Kind).Distinct().Select(k => RegistryKindRules.For(k).Name + ": " + RegistryKindRules.For(k).Permanence).ToList();
            return notes.Count == 0 ? "A pushed tag can be fetched by anybody who reads the repository." : String.Join(" ", notes);
        }

        #endregion

        #region Private-Methods

        private async Task<ReleaseApproval> OpenAsync(ReleaseApproval approval, string message, CancellationToken token)
        {
            foreach (ReleaseApprovalLine line in approval.Lines) line.ApprovalId = approval.Id;
            approval = await _Database.ReleaseApprovals.CreateAsync(approval, token).ConfigureAwait(false);
            PublishTelemetry.Approval(approval.Kind, ReleaseApprovalStateEnum.Open);
            await _Events.ApprovalAsync(approval, message).ConfigureAwait(false);
            return approval;
        }

        private static VersionBumpEnum? BumpOf(List<ReleaseApprovalLine> alternatives, string? version)
        {
            string? bump = alternatives.FirstOrDefault(a => a.Label == version)?.Reference;
            return Enum.TryParse(bump, out VersionBumpEnum parsed) ? parsed : null;
        }

        private static List<ReleaseApprovalLine> LinesOf(Vessel vessel, VesselReleaseSettings settings, List<PackageRegistry> registries, ReleaseProposal proposal)
        {
            List<ReleaseApprovalLine> lines = new List<ReleaseApprovalLine>(proposal.Alternatives);
            bool first = proposal.CurrentVersion == null;
            foreach (PackageRegistry registry in registries)
            {
                foreach (RegistryPackage package in registry.Packages.Where(p => p.VesselId == vessel.Id))
                {
                    lines.Add(new ReleaseApprovalLine { Kind = ReleaseApprovalLineKindEnum.Package, Label = package.Package, Detail = registry.Name + " (" + RegistryKindRules.For(registry.Kind).Name + ")", Reference = registry.Id });
                    if (first) lines.Add(new ReleaseApprovalLine { Kind = ReleaseApprovalLineKindEnum.Note, Label = "First release", Detail = "The name " + RegistryKindRules.NormalizePackage(registry.Kind, package.Package) + " at " + registry.Name + " is taken for good by this release.", Reference = registry.Id });
                }
            }

            lines.AddRange(settings.Locations.Select(l => new ReleaseApprovalLine { Kind = ReleaseApprovalLineKindEnum.File, Label = l.Path, Detail = "The version in this file changes." }));
            if (!String.IsNullOrWhiteSpace(settings.ChangelogPath)) lines.Add(new ReleaseApprovalLine { Kind = ReleaseApprovalLineKindEnum.File, Label = settings.ChangelogPath!, Detail = "The changelog." });
            lines.AddRange(proposal.Changes.OrderBy(c => c.Kind).Take(ReleaseApproval.MaxLines - lines.Count - 1).Select(c => new ReleaseApprovalLine { Kind = c.Kind, Label = c.Subject, Reference = c.CommitHash }));
            int shown = lines.Count(l => l.Kind == ReleaseApprovalLineKindEnum.Breaking || l.Kind == ReleaseApprovalLineKindEnum.Feature || l.Kind == ReleaseApprovalLineKindEnum.Fix || l.Kind == ReleaseApprovalLineKindEnum.Other);
            if (shown < proposal.TotalChanges) lines.Add(new ReleaseApprovalLine { Kind = ReleaseApprovalLineKindEnum.Note, Label = "More changes", Detail = (proposal.TotalChanges - shown) + " more changes are not listed here." });
            Number(lines);
            return lines;
        }

        private static void Number(List<ReleaseApprovalLine> lines)
        {
            for (int i = 0; i < lines.Count; i++) lines[i].Ordinal = i;
        }

        #endregion
    }
}
