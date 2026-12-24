namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Moves releases from stage to stage (AG-8.10). Everything it needs is in the database, so it goes on where it stopped after a
    /// restart. One release is moved by one caller at a time.
    /// </summary>
    public sealed class ReleaseConductor
    {
        #region Public-Members

        /// <summary>
        /// How often a card that waits for a person is compared with the newest commit.
        /// </summary>
        public static readonly TimeSpan FreshnessInterval = TimeSpan.FromMinutes(5);

        /// <summary>
        /// Publishes the release of a vessel that a workflow of its repository publishes (AG-8.20), or null.
        /// </summary>
        public ReleaseWorkflowStage? WorkflowStage { get; set; } = null;

        /// <summary>
        /// Opens the updates of the vessels that use a package, or null.
        /// </summary>
        public IDependentUpdates? DependentUpdates { get; set; } = null;

        /// <summary>
        /// Puts the release commit on the default branch, or null to leave the branch to a person.
        /// </summary>
        public IMergeQueueService? MergeQueue { get; set; } = null;

        #endregion

        #region Private-Members

        private static readonly TimeSpan _HostAway = TimeSpan.FromMinutes(1);
        private readonly string _Header = "[ReleaseConductor] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly ReleaseGit _Git;
        private readonly ReleaseProposer _Proposer;
        private readonly ReleaseBuilder _Builder;
        private readonly ReleaseMissions _Missions;
        private readonly ReleaseApprovalService _Approvals;
        private readonly RegistryService _Registries;
        private readonly PublishIntentService _Intents;
        private readonly ReleasePreconditions _Preconditions;
        private readonly PackagePublisher _Publisher;
        private readonly PublishStageGate _Gate;
        private readonly ReleaseEvents _Events;
        private readonly IReleaseKeys _Keys;
        private readonly TimeProvider _Time;
        private readonly ConcurrentDictionary<string, CancellationTokenSource> _Advancing = new ConcurrentDictionary<string, CancellationTokenSource>(StringComparer.Ordinal);
        private readonly ConcurrentDictionary<string, SemaphoreSlim> _Locks = new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="parts">The services it drives.</param>
        /// <param name="time">Clock, or null for the system clock.</param>
        public ReleaseConductor(ReleaseParts parts, TimeProvider? time = null)
        {
            ArgumentNullException.ThrowIfNull(parts);
            _Database = parts.Database;
            _Settings = parts.Settings;
            _Logging = parts.Logging;
            _Git = parts.Git;
            _Proposer = parts.Proposer;
            _Builder = parts.Builder;
            _Missions = parts.Missions;
            _Approvals = parts.Approvals;
            _Registries = parts.Registries;
            _Intents = parts.Intents;
            _Preconditions = parts.Preconditions;
            _Publisher = parts.Publisher;
            _Gate = parts.Gate;
            _Events = parts.Events;
            _Keys = parts.Keys;
            _Time = time ?? TimeProvider.System;
            LostPushes = new LostPushes(parts, time);
            CommitSecrets = new Armada.Core.Services.Secrets.CommitSecretCheck(_Database, _Logging, null, null);
        }

        #endregion

        #region Public-Members

        /// <summary>
        /// Looks in commits for the values of secrets before they are pushed or merged (AG-11.4). Without the Admiral's providers it
        /// holds every push of work that was given a secret.
        /// </summary>
        public Armada.Core.Services.Secrets.CommitSecretCheck CommitSecrets { get; set; }

        /// <summary>
        /// The pushes nobody can confirm.
        /// </summary>
        public LostPushes LostPushes { get; }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Hold a release, so that nothing else moves it.
        /// </summary>
        /// <param name="releaseId">Release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Dispose it to let go.</returns>
        public async Task<IDisposable> HoldAsync(string releaseId, CancellationToken token = default)
        {
            SemaphoreSlim held = _Locks.GetOrAdd(releaseId, _ => new SemaphoreSlim(1, 1));
            await held.WaitAsync(token).ConfigureAwait(false);
            return new Holding(held);
        }

        /// <summary>
        /// Move a release as far as it goes now.
        /// </summary>
        /// <param name="releaseId">Release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The release, or null when it has no pipeline.</returns>
        public async Task<ReleaseRun?> AdvanceAsync(string releaseId, CancellationToken token = default)
        {
            using (await HoldAsync(releaseId, token).ConfigureAwait(false))
            using (CancellationTokenSource stop = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                ReleaseRun? run = await _Database.ReleaseRuns.ReadAsync(releaseId, token).ConfigureAwait(false);
                if (run == null) return null;
                _Advancing[releaseId] = stop;
                try
                {
                    await MoveAsync(run, stop.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested && stop.IsCancellationRequested)
                {
                    // Somebody cancels the release and waits for it.
                    run = await _Database.ReleaseRuns.ReadAsync(releaseId, token).ConfigureAwait(false);
                }
                finally
                {
                    _Advancing.TryRemove(releaseId, out _);
                }

                return run;
            }
        }

        /// <summary>
        /// Store where a release is and tell it.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="message">What happened.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        public async Task SaveAsync(ReleaseRun run, string message, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            run.Message = message;
            run.LastUpdateUtc = Now();
            await _Database.ReleaseRuns.UpdateAsync(run, token).ConfigureAwait(false);
            await _Events.MovedAsync(run, message).ConfigureAwait(false);
        }

        /// <summary>
        /// Enter a stage. The caller stores the release.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="stage">Stage.</param>
        public void Enter(ReleaseRun run, ReleaseStageEnum stage)
        {
            ArgumentNullException.ThrowIfNull(run);
            run.Stage = stage;
            run.State = ReleaseRunStateEnum.Running;
            run.StageEnteredUtc = Now();
            run.NextCheckUtc = null;
            run.BlockedCondition = null;
            PublishTelemetry.Entered(stage);
        }

        /// <summary>
        /// Compare the open card of a release with the newest commit, and ask again when more landed.
        /// </summary>
        /// <param name="run">The release, waiting for its version.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when the card is still about the newest commit.</returns>
        public async Task<bool> RefreshApprovalAsync(ReleaseRun run, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ReleaseApproval? card = run.ApprovalId == null ? null : await _Database.ReleaseApprovals.ReadAsync(run.TenantId, run.ApprovalId, token).ConfigureAwait(false);
            if (card != null && card.State == ReleaseApprovalStateEnum.Approved)
            {
                // The answer was stored and Armada stopped before the release knew.
                await ApproveWithAsync(run, card, token).ConfigureAwait(false);
                return true;
            }

            Vessel vessel = await VesselAsync(run, token).ConfigureAwait(false);
            ReleaseRepository repository = await _Git.RefreshAsync(vessel, run.HarborId, run.TenantId, token).ConfigureAwait(false);
            VesselReleaseSettings settings = await _Proposer.SettingsAsync(vessel, repository, run.BaseCommit, token).ConfigureAwait(false);
            ReleaseProposal proposal = await _Proposer.ProposeAsync(vessel, settings, repository, token).ConfigureAwait(false);
            run.NextCheckUtc = Now() + FreshnessInterval;
            if (proposal.CommitHash == run.BaseCommit && proposal.ChangeSetHash == run.ChangeSetHash)
            {
                await _Database.ReleaseRuns.UpdateAsync(run, token).ConfigureAwait(false);
                return true;
            }

            if (card != null && card.State == ReleaseApprovalStateEnum.Open) await _Approvals.TryCloseAsync(card, ReleaseApprovalStateEnum.Stale, null, null, null, "More changes landed, so the question for the version is asked again.", token).ConfigureAwait(false);
            // The new changes can ask for another number. The employee's reason was about the old set.
            Adopt(run, proposal);
            run.ProposalReason = "Asked again, because more changes landed since the last question. " + proposal.Reason;
            await NotesAsync(run, proposal, null, token).ConfigureAwait(false);
            await AskAsync(run, vessel, settings, proposal, "More changes landed since the last question. ", token).ConfigureAwait(false);
            return false;
        }

        /// <summary>
        /// Go on with the version a person approved.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="card">The approved card.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        public async Task ApproveWithAsync(ReleaseRun run, ReleaseApproval card, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(card);
            run.ApprovedVersion = card.ApprovedVersion;
            run.ApprovedByUserId = card.AnsweredByUserId;
            run.ApprovalId = card.Id;
            await SetReleaseVersionAsync(run, run.ProposedVersion, token).ConfigureAwait(false);
            Enter(run, ReleaseStageEnum.BuildAndTest);
            await SaveAsync(run, "A person approved " + run.ApprovedVersion + ".", token).ConfigureAwait(false);
        }

        /// <summary>
        /// End a release.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="state">How it ended.</param>
        /// <param name="message">What happened.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        public async Task EndAsync(ReleaseRun run, ReleaseRunStateEnum state, string message, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(run);
            run.State = state;
            run.CompletedUtc = Now();
            run.NextCheckUtc = null;
            PublishTelemetry.Ended(state, run.DryRun);
            await SaveAsync(run, message, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Stop a build or a proposal that is being made, so that the release can be held.
        /// </summary>
        /// <param name="releaseId">Release.</param>
        public void Interrupt(string releaseId)
        {
            if (!_Advancing.TryGetValue(releaseId, out CancellationTokenSource? advancing)) return;
            try { advancing.Cancel(); }
            catch (ObjectDisposedException) { }
        }

        /// <summary>
        /// Why a version cannot follow the released one, or null.
        /// </summary>
        /// <param name="run">The release.</param>
        /// <param name="version">Version.</param>
        /// <returns>The problem, or null.</returns>
        public static string? VersionProblem(ReleaseRun run, string version)
        {
            ArgumentNullException.ThrowIfNull(run);
            ArgumentNullException.ThrowIfNull(version);
            if (!ReleaseVersion.TryParse(version.Trim(), out ReleaseVersion? parsed) || parsed == null) return version + " is not a version number such as 1.4.0 or 2.0.0-rc.1.";
            return ReleaseVersion.TryParse(run.PreviousVersion, out ReleaseVersion? previous) && previous != null && parsed.CompareTo(previous) <= 0 ? version + " is not above the released " + previous + "." : null;
        }

        /// <summary>
        /// A version as it is stored, without a leading v.
        /// </summary>
        /// <param name="version">Version.</param>
        /// <returns>The version.</returns>
        public static string Canonical(string version)
        {
            return ReleaseVersion.TryParse(version, out ReleaseVersion? parsed) && parsed != null ? parsed.ToString() : version;
        }

        #endregion

        #region Private-Methods

        private DateTime Now()
        {
            return _Time.GetUtcNow().UtcDateTime;
        }

        // What the tools of the registry wrote to their home goes when the mission ended. The files it published stay for a look.
        private async Task ClearWorkspaceAsync(ReleaseRun run, string missionId, CancellationToken token)
        {
            string? path = (await _Database.ScratchWorkspaces.ReadByMissionAsync(missionId, token).ConfigureAwait(false))?.Path;
            if (String.IsNullOrEmpty(path)) return;
            try
            {
                await _Publisher.ClearAsync(run, path, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is System.IO.IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException && run.HarborId != null)
            {
                _Logging.Warn(_Header + "could not clear " + path + " after mission " + missionId + ": " + ex.Message);
            }
        }

        private async Task<Vessel> VesselAsync(ReleaseRun run, CancellationToken token)
        {
            return await _Database.Vessels.ReadAsync(run.TenantId, run.VesselId, token).ConfigureAwait(false) ?? throw new ReleaseStoppedException("The vessel of this release is gone.", failed: true);
        }

        private async Task MoveAsync(ReleaseRun run, CancellationToken token)
        {
            if (run.State == ReleaseRunStateEnum.WaitingForPerson && run.Stage == ReleaseStageEnum.ApproveVersion)
            {
                try
                {
                    await RefreshApprovalAsync(run, token).ConfigureAwait(false);
                }
                catch (ReleaseBlockedException ex) when (run.HarborId != null && ex.Condition == ReleaseConditionEnum.PublishingHost)
                {
                    // The question stays open. The answer asks the Harbor again before it counts.
                    await WaitAsync(run, _HostAway, run.Message ?? ex.Message, token).ConfigureAwait(false);
                }
            }

            while (run.State == ReleaseRunStateEnum.Running)
            {
                token.ThrowIfCancellationRequested();
                bool published = run.Stage == ReleaseStageEnum.Publish;
                bool more = await StepAsync(run, token).ConfigureAwait(false);
                if (published) await LostPushes.RefreshAsync(run, token).ConfigureAwait(false);
                if (!more) break;
            }
        }

        // True when the release moved and the next step can follow at once.
        private async Task<bool> StepAsync(ReleaseRun run, CancellationToken token)
        {
            ReleaseStageEnum stage = run.Stage;
            await LineageTrace.EnsureAsync(_Database, run.LineageId, token).ConfigureAwait(false);
            using IDisposable logScope = RunLogScope.Push(new RunWork { LineageId = run.LineageId, EmployeeId = run.EmployeeId, Duty = DutyEnum.Release });
            using System.Diagnostics.Activity? span = PublishTelemetry.StartSpan("stage", run.LineageId, run.ReleaseId);
            span?.SetTag("armada.release.stage", stage.ToString());
            try
            {
                switch (stage)
                {
                    case ReleaseStageEnum.Prepare: return await PrepareAsync(run, token).ConfigureAwait(false);
                    case ReleaseStageEnum.ApproveVersion: return await ApproveAsync(run, token).ConfigureAwait(false);
                    case ReleaseStageEnum.BuildAndTest: return await BuildAsync(run, token).ConfigureAwait(false);
                    case ReleaseStageEnum.Verify: return await VerifyAsync(run, token).ConfigureAwait(false);
                    case ReleaseStageEnum.Publish: return await PublishAsync(run, token).ConfigureAwait(false);
                    case ReleaseStageEnum.Confirm: return await ConfirmAsync(run, token).ConfigureAwait(false);
                    case ReleaseStageEnum.TagAndNotes: return await TagAsync(run, token).ConfigureAwait(false);
                    case ReleaseStageEnum.Propagate: return await PropagateAsync(run, token).ConfigureAwait(false);
                    default: return false;
                }
            }
            catch (ReleaseHostAwayException ex)
            {
                // Nobody has to decide anything. The stage starts over when the Harbor is back, and each stage can.
                await WaitAsync(run, _HostAway, ex.Message, token).ConfigureAwait(false);
            }
            catch (ReleaseBlockedException ex)
            {
                await StopAsync(run, false, ex.Condition, ex.Message, token).ConfigureAwait(false);
            }
            catch (ReleaseStoppedException ex)
            {
                await StopAsync(run, ex.Failed, ex.Condition, ex.Message, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException || ex is System.IO.IOException || ex is UnauthorizedAccessException || ex is TimeoutException || ex is System.IO.InvalidDataException)
            {
                _Logging.Warn(_Header + "release " + run.ReleaseId + " stopped in " + stage + ": " + ex);
                await StopAsync(run, true, null, stage + " stopped: " + SecretRedactor.Redact(ex.Message), token).ConfigureAwait(false);
            }

            return false;
        }

        private async Task StopAsync(ReleaseRun run, bool failed, ReleaseConditionEnum? condition, string message, CancellationToken token)
        {
            run.State = failed ? ReleaseRunStateEnum.Failed : ReleaseRunStateEnum.WaitingForPerson;
            run.BlockedCondition = condition;
            run.NextCheckUtc = null;
            await SaveAsync(run, message, token).ConfigureAwait(false);
        }

        private async Task WaitAsync(ReleaseRun run, TimeSpan delay, string message, CancellationToken token)
        {
            run.NextCheckUtc = Now() + delay;
            if (run.Message == message) await _Database.ReleaseRuns.UpdateAsync(run, token).ConfigureAwait(false);
            else await SaveAsync(run, message, token).ConfigureAwait(false);
        }

        private static void Adopt(ReleaseRun run, ReleaseProposal proposal)
        {
            run.BaseCommit = proposal.CommitHash;
            run.ChangeSetHash = proposal.ChangeSetHash;
            run.PreviousTag = proposal.PreviousTag;
            run.PreviousVersion = proposal.CurrentVersion;
            run.ProposedVersion = proposal.Version;
            run.ProposalReason = proposal.Reason;
        }

        private async Task NotesAsync(ReleaseRun run, ReleaseProposal? proposal, string? notes, CancellationToken token)
        {
            Release? release = await _Database.Releases.ReadAsync(run.ReleaseId, null, token).ConfigureAwait(false);
            if (release == null) return;
            release.Notes = notes ?? (proposal == null ? release.Notes : ReleaseProposer.NotesOf(proposal.Changes));
            if (release.Status == ReleaseStatusEnum.Draft) release.Version = run.ApprovedVersion ?? run.ProposedVersion;
            release.LastUpdateUtc = Now();
            await _Database.Releases.UpdateAsync(release, token).ConfigureAwait(false);
        }

        private async Task AskAsync(ReleaseRun run, Vessel vessel, VesselReleaseSettings settings, ReleaseProposal proposal, string before, CancellationToken token)
        {
            ReleaseApproval card = await _Approvals.OpenVersionAsync(run, vessel, settings, await _Proposer.RegistriesAsync(run.TenantId, run.VesselId, token).ConfigureAwait(false), proposal, token).ConfigureAwait(false);
            run.ApprovalId = card.Id;
            run.ApprovedVersion = null;
            run.ApprovedByUserId = null;
            run.State = ReleaseRunStateEnum.WaitingForPerson;
            run.NextCheckUtc = Now() + FreshnessInterval;
            await SaveAsync(run, before + "A person approves the version: " + run.ProposedVersion + " is proposed.", token).ConfigureAwait(false);
        }

        private async Task<bool> PrepareAsync(ReleaseRun run, CancellationToken token)
        {
            Vessel vessel = await VesselAsync(run, token).ConfigureAwait(false);
            if (run.PrepareMissionId != null)
            {
                Mission? mission = await _Database.Missions.ReadAsync(run.PrepareMissionId, token).ConfigureAwait(false);
                if (!ReleaseMissions.Ended(mission)) { await WaitAsync(run, TimeSpan.FromMinutes(1), run.Message ?? "The release is being prepared.", token).ConfigureAwait(false); return false; }
                StageReleaseSubmission? submission = mission == null || mission.Status == MissionStatusEnum.Failed || mission.Status == MissionStatusEnum.Cancelled ? null : await SubmissionAsync(mission.Id, token).ConfigureAwait(false);
                if (submission != null && !String.IsNullOrWhiteSpace(submission.Version) && VersionProblem(run, submission.Version) == null)
                {
                    run.ProposedVersion = Canonical(submission.Version);
                    if (!String.IsNullOrWhiteSpace(submission.VersionReason)) run.ProposalReason = UntrustedContent.Unwrap(submission.VersionReason)!.Trim();
                }

                // People read these, and the notes go out with the tag: without the mark that a remote employee's text has in a prompt.
                if (!String.IsNullOrWhiteSpace(submission?.Notes)) await NotesAsync(run, null, UntrustedContent.Unwrap(submission.Notes)!.Trim(), token).ConfigureAwait(false);
                Enter(run, ReleaseStageEnum.ApproveVersion);
                await SaveAsync(run, submission == null ? "The preparing mission gave no result, so Armada's own proposal stands." : "The release was prepared.", token).ConfigureAwait(false);
                return true;
            }

            ReleaseRepository repository = await _Git.RefreshAsync(vessel, run.HarborId, run.TenantId, token).ConfigureAwait(false);
            VesselReleaseSettings settings = await _Proposer.SettingsAsync(vessel, repository, await _Git.TipAsync(repository, vessel, token).ConfigureAwait(false), token).ConfigureAwait(false);
            ReleaseProposal proposal = await _Proposer.ProposeAsync(vessel, settings, repository, token).ConfigureAwait(false);
            if (proposal.TotalChanges == 0)
            {
                // Nobody has to decide anything, and a release that waited here would hold back the next one.
                Release? empty = await _Database.Releases.ReadAsync(run.ReleaseId, null, token).ConfigureAwait(false);
                if (empty != null)
                {
                    empty.Status = ReleaseStatusEnum.NothingToRelease;
                    empty.LastUpdateUtc = Now();
                    await _Database.Releases.UpdateAsync(empty, token).ConfigureAwait(false);
                }

                await EndAsync(run, ReleaseRunStateEnum.Completed, "Nothing landed since " + (proposal.PreviousTag ?? "the start") + ", so nothing was released.", token).ConfigureAwait(false);
                return false;
            }

            if (settings.Locations.Count > 0 && (await _Database.VesselReleaseSettings.ReadAsync(vessel.Id, token).ConfigureAwait(false))?.Locations.Count is null or 0) await _Database.VesselReleaseSettings.SaveAsync(settings, token).ConfigureAwait(false);
            Adopt(run, proposal);
            await NotesAsync(run, proposal, null, token).ConfigureAwait(false);
            if (run.EmployeeId == null)
            {
                Enter(run, ReleaseStageEnum.ApproveVersion);
                await SaveAsync(run, "Armada proposes " + proposal.Version + ".", token).ConfigureAwait(false);
                return true;
            }

            await _Missions.PrepareAsync(run, vessel, proposal, token).ConfigureAwait(false);
            await WaitAsync(run, TimeSpan.FromMinutes(1), "An employee checks the proposed version " + proposal.Version + ".", token).ConfigureAwait(false);
            return false;
        }

        private async Task<bool> ApproveAsync(ReleaseRun run, CancellationToken token)
        {
            if (run.DryRun)
            {
                // Nobody is asked: nothing is published, so there is nothing to approve.
                run.ApprovedVersion = run.ProposedVersion;
                await SetReleaseVersionAsync(run, token).ConfigureAwait(false);
                Enter(run, ReleaseStageEnum.BuildAndTest);
                await SaveAsync(run, "The dry run goes on with " + run.ApprovedVersion + ".", token).ConfigureAwait(false);
                return true;
            }

            Vessel vessel = await VesselAsync(run, token).ConfigureAwait(false);
            ReleaseRepository repository = await _Git.RefreshAsync(vessel, run.HarborId, run.TenantId, token).ConfigureAwait(false);
            VesselReleaseSettings settings = await _Proposer.SettingsAsync(vessel, repository, run.BaseCommit, token).ConfigureAwait(false);
            ReleaseProposal proposal = await _Proposer.ProposeAsync(vessel, settings, repository, token).ConfigureAwait(false);
            if (proposal.CommitHash != run.BaseCommit || proposal.ChangeSetHash != run.ChangeSetHash)
            {
                // More landed while the release was prepared: the notes must describe the set that is asked for.
                Adopt(run, proposal);
                await NotesAsync(run, proposal, null, token).ConfigureAwait(false);
            }

            ReleaseApproval? open = (await _Database.ReleaseApprovals.EnumerateByReleaseAsync(run.ReleaseId, token).ConfigureAwait(false)).FirstOrDefault(a => a.Kind == ReleaseApprovalKindEnum.Version && a.State == ReleaseApprovalStateEnum.Open);
            if (open != null) await _Approvals.TryCloseAsync(open, ReleaseApprovalStateEnum.Closed, null, null, null, "The question for the version is asked again.", token).ConfigureAwait(false);
            await AskAsync(run, vessel, settings, proposal, "", token).ConfigureAwait(false);
            return false;
        }

        private async Task<bool> BuildAsync(ReleaseRun run, CancellationToken token)
        {
            Vessel vessel = await VesselAsync(run, token).ConfigureAwait(false);
            Release release = await _Database.Releases.ReadAsync(run.ReleaseId, null, token).ConfigureAwait(false) ?? throw new ReleaseStoppedException("The release record is gone.", failed: true);
            ReleaseRepository repository = await _Git.RefreshAsync(vessel, run.HarborId, run.TenantId, token).ConfigureAwait(false);
            VesselReleaseSettings settings = await _Proposer.SettingsAsync(vessel, repository, run.BaseCommit, token).ConfigureAwait(false);
            List<PackageRegistry> registries = await _Proposer.RegistriesAsync(run.TenantId, run.VesselId, token).ConfigureAwait(false);
            await RequireLandedAsync(vessel, token).ConfigureAwait(false);
            if (vessel.ReleasePublisher != ReleasePublisherEnum.Agent)
            {
                await WorkflowOf(vessel).AdoptAsync(run, vessel, settings, registries, path => _Git.ReadFileAsync(repository, run.BaseCommit!, path, token), token).ConfigureAwait(false);
                run.VerifyMissionId = null;
                Enter(run, ReleaseStageEnum.Verify);
                await SaveAsync(run, "Commit " + run.ReleaseCommit + " is what the workflow " + vessel.ReleaseWorkflow + " would publish.", token).ConfigureAwait(false);
                return true;
            }

            List<CheckRun> checks = await _Builder.BuildAsync(run, vessel, settings, registries, release.WorkflowProfileId, token).ConfigureAwait(false);
            release.CheckRunIds = release.CheckRunIds.Concat(checks.Select(c => c.Id)).Distinct().ToList();
            release.Artifacts = run.Packages.Where(p => p.ArtifactId != null).GroupBy(p => p.ArtifactId).Select(g => new ReleaseArtifact { SourceType = "Artifact", SourceId = g.Key, Path = g.First().FileName, SizeBytes = g.First().SizeBytes, LastWriteUtc = Now() }).ToList();
            release.Status = run.DryRun ? ReleaseStatusEnum.Draft : ReleaseStatusEnum.Candidate;
            release.LastUpdateUtc = Now();
            await _Database.Releases.UpdateAsync(release, token).ConfigureAwait(false);
            run.VerifyMissionId = null;
            Enter(run, ReleaseStageEnum.Verify);
            await SaveAsync(run, "Built " + run.Packages.Count + (run.Packages.Count == 1 ? " file" : " files") + " from commit " + run.ReleaseCommit + ".", token).ConfigureAwait(false);
            return true;
        }

        private async Task<bool> VerifyAsync(ReleaseRun run, CancellationToken token)
        {
            if (run.VerifyMissionId == null)
            {
                Vessel vessel = await VesselAsync(run, token).ConfigureAwait(false);
                if (run.VerifierEmployeeId == null) throw new ReleaseBlockedException(ReleaseConditionEnum.SeparateEmployees, "No other employee holds the Judge duty, so nobody can verify this release.");
                Release? release = await _Database.Releases.ReadAsync(run.ReleaseId, null, token).ConfigureAwait(false);
                List<CheckRun> checks = new List<CheckRun>();
                foreach (string id in release?.CheckRunIds ?? new List<string>())
                    if (await _Database.CheckRuns.ReadAsync(id, null, token).ConfigureAwait(false) is CheckRun check) checks.Add(check);
                VesselReleaseSettings settings = await _Proposer.SettingsAsync(vessel, await _Git.ReopenAsync(vessel, run.HarborId, run.TenantId, token).ConfigureAwait(false), run.ReleaseCommit, token).ConfigureAwait(false);
                Dictionary<string, List<string>> contents = new Dictionary<string, List<string>>(StringComparer.Ordinal);
                foreach (string id in run.Packages.Where(p => p.ArtifactId != null).Select(p => p.ArtifactId!).Distinct())
                    if (await _Database.Artifacts.ReadAsync(run.TenantId, id, token).ConfigureAwait(false) is Artifact artifact) contents[id] = await _Builder.ContentsAsync(artifact, token).ConfigureAwait(false);
                await _Missions.VerifyAsync(run, vessel, settings, checks, contents, release?.Notes, token).ConfigureAwait(false);
                await WaitAsync(run, TimeSpan.FromMinutes(1), "Another employee verifies what was built.", token).ConfigureAwait(false);
                return false;
            }

            Mission? mission = await _Database.Missions.ReadAsync(run.VerifyMissionId, token).ConfigureAwait(false);
            if (!ReleaseMissions.Ended(mission)) { await WaitAsync(run, TimeSpan.FromMinutes(1), run.Message ?? "Another employee verifies what was built.", token).ConfigureAwait(false); return false; }
            if (mission == null)
            {
                // It was named and never started.
                run.VerifyMissionId = null;
                return true;
            }

            if (mission.EmployeeId == null || mission.EmployeeId == run.EmployeeId) throw new ReleaseBlockedException(ReleaseConditionEnum.SeparateEmployees, "The verification did not run for another employee.");
            JudgeVerdictEnum verdict = mission.Status == MissionStatusEnum.Complete ? JudgeVerdictParser.Parse(StageSubmissionText.EffectiveOutput(mission)) : JudgeVerdictEnum.None;
            // AG-8.39: a person who approved the review of a blocked Verify decided over the Judge, so Verify passes.
            bool overruled = mission.Status == MissionStatusEnum.Complete && mission.ReviewedByUserId != null && mission.ReviewedUtc.HasValue;
            if (verdict != JudgeVerdictEnum.Pass && !overruled)
                throw new ReleaseStoppedException("Verify did not pass (mission " + mission.Id + ", " + (mission.Status == MissionStatusEnum.Complete ? "verdict " + verdict : "status " + mission.Status) + ")" + (mission.Status != MissionStatusEnum.Complete && !String.IsNullOrWhiteSpace(mission.FailureReason) ? ": " + mission.FailureReason.Trim().TrimEnd('.') : "") + ". Nothing was published. Read its findings; cancel the release, or retry it to build and verify again.", failed: true, condition: ReleaseConditionEnum.VerifyPass);
            run.VerifiedCommit = run.ReleaseCommit;
            foreach (ReleasePackage package in run.Packages) package.Verified = true;
            if (run.DryRun) return await FinishDryRunAsync(run, token).ConfigureAwait(false);
            Enter(run, ReleaseStageEnum.Publish);
            run.PublishAttempts = 0;
            run.PublishRegistryId = null;
            run.PublishMissionId = null;
            await SaveAsync(run, verdict == JudgeVerdictEnum.Pass ? "Verify passed." : "Verify passed: a person approved its review over the Judge's verdict " + verdict + ".", token).ConfigureAwait(false);
            return true;
        }

        private async Task<bool> FinishDryRunAsync(ReleaseRun run, CancellationToken token)
        {
            List<PackageRegistry> registries = await _Proposer.RegistriesAsync(run.TenantId, run.VesselId, token).ConfigureAwait(false);
            List<string> without = new List<string>();
            foreach (ReleasePackage package in run.Packages)
            {
                PackageRegistry? registry = registries.FirstOrDefault(r => r.Id == package.RegistryId);
                if (registry == null || package.ArtifactId == null) continue;
                CheckRun? check = await _Publisher.DryRunAsync(run, registry, package, token).ConfigureAwait(false);
                if (check == null) without.Add(RegistryKindRules.For(registry.Kind).Name);
                else if (check.Status != CheckRunStatusEnum.Passed) throw new ReleaseStoppedException("The dry run of " + package.Package + " failed (check " + check.Id + "): " + ReleaseCommands.Tail(check), failed: true);
            }

            Enter(run, ReleaseStageEnum.Finished);
            await EndAsync(run, ReleaseRunStateEnum.Completed, "The dry run is done. It built and verified " + run.ApprovedVersion + " and pushed nothing."
                + (without.Count == 0 ? "" : " No dry run exists for " + String.Join(", ", without.Distinct()) + ", so its last step is not tested."), token).ConfigureAwait(false);
            return false;
        }

        // A release branch that lands only through the merge queue gets no tag before it landed there (AG-8.19).
        private async Task RequireLandedAsync(Vessel vessel, CancellationToken token)
        {
            string? refusal = await Armada.Core.Services.Publishing.ReleaseTagPolicy.RefusalAsync(_Database, vessel, vessel.DefaultBranch, token).ConfigureAwait(false);
            if (refusal != null) throw new ReleaseStoppedException(refusal);
        }

        private ReleaseWorkflowStage WorkflowOf(Vessel vessel)
        {
            return WorkflowStage ?? throw new ReleaseStoppedException("A workflow publishes " + vessel.Name + " and this Admiral cannot start one.", failed: true);
        }

        private async Task<bool> PublishAsync(ReleaseRun run, CancellationToken token)
        {
            List<PackageRegistry> registries = (await _Proposer.RegistriesAsync(run.TenantId, run.VesselId, token).ConfigureAwait(false)).Where(r => run.Packages.Any(p => p.RegistryId == r.Id)).ToList();
            string? missing = run.Packages.Select(p => p.RegistryId).FirstOrDefault(id => !registries.Any(r => r.Id == id));
            if (missing != null) throw new ReleaseBlockedException(ReleaseConditionEnum.RegistryUsable, "Registry " + missing + " is turned off, gone, or no longer holds a package of this vessel.");
            Vessel publishing = await VesselAsync(run, token).ConfigureAwait(false);
            if (publishing.ReleasePublisher != ReleasePublisherEnum.Agent)
            {
                await RequireOwnApprovalAsync(run, token).ConfigureAwait(false);
                string? waiting = await WorkflowOf(publishing).AdvanceAsync(run, publishing, registries, token).ConfigureAwait(false);
                if (waiting != null) { await WaitAsync(run, TimeSpan.FromMinutes(1), waiting, token).ConfigureAwait(false); return false; }
                run.ConfirmAttempts = 0;
                Enter(run, ReleaseStageEnum.Confirm);
                await SaveAsync(run, "The workflow published it.", token).ConfigureAwait(false);
                return true;
            }

            if (run.PublishMissionId != null)
            {
                Mission? mission = await _Database.Missions.ReadAsync(run.PublishMissionId, token).ConfigureAwait(false);
                ReleaseBlockedException? refusal = _Gate.TakeRefusal(run.PublishMissionId);
                if (refusal != null && !ReleaseMissions.Ended(mission)) await _Missions.StopAsync(run.PublishMissionId, token).ConfigureAwait(false);
                if (refusal == null && !ReleaseMissions.Ended(mission)) { await WaitAsync(run, TimeSpan.FromMinutes(1), run.Message ?? "Publishing.", token).ConfigureAwait(false); return false; }
                PackageRegistry? was = registries.FirstOrDefault(r => r.Id == run.PublishRegistryId);
                if (was?.SecretId != null && PackagePublisher.MissionSaysRefused(mission)) await _Registries.RecordKeyUseAsync(was, false, "The registry refused the key during mission " + run.PublishMissionId + ".", token).ConfigureAwait(false);
                await ClearWorkspaceAsync(run, run.PublishMissionId, token).ConfigureAwait(false);
                run.PublishMissionId = null;
                await _Database.ReleaseRuns.UpdateAsync(run, token).ConfigureAwait(false);
                // What the mission said does not count. The registries say below what they hold.
                if (refusal != null && !await AnyPushBeganAsync(run, token).ConfigureAwait(false)) throw refusal;
            }

            await RequireOwnApprovalAsync(run, token).ConfigureAwait(false);
            await ClaimAsync(run, registries, token).ConfigureAwait(false);
            foreach (PackageRegistry registry in registries)
            {
                if (registry.Kind == RegistryKindEnum.GitHubReleases) await PushTagAsync(run, token).ConfigureAwait(false);
                List<PublishIntent> open = new List<PublishIntent>();
                foreach (PublishIntent intent in (await _Database.PublishIntents.EnumerateByReleaseAsync(run.ReleaseId, token).ConfigureAwait(false)).Where(i => i.RegistryId == registry.Id && i.ClaimKey != null))
                {
                    if (intent.State == PublishIntentStateEnum.Pushed || intent.State == PublishIntentStateEnum.Confirmed) continue;
                    RegistryProbeResult probe = await _Registries.ProbeAsync(registry, intent.Package, intent.Version, run.ReleaseId, token).ConfigureAwait(false);
                    if (run.HarborId != null && intent.PushStartedUtc.HasValue && _Intents.WouldPublish(intent, registry, probe, run.PublishConsent))
                    {
                        // Only the Harbor can say that its push is over. Until it does, nothing is pushed again.
                        string? running = await _Publisher.SettleAsync(run, registry, intent, token).ConfigureAwait(false);
                        if (running != null) { await WaitAsync(run, _HostAway, running, token).ConfigureAwait(false); return false; }
                        if (intent.State == PublishIntentStateEnum.Pushed) continue;
                        probe = await _Registries.ProbeAsync(registry, intent.Package, intent.Version, run.ReleaseId, token).ConfigureAwait(false);
                    }

                    PublishDecision decision = await _Intents.SettleAsync(intent, registry, probe, run.PublishConsent, token).ConfigureAwait(false);
                    switch (decision.Settlement)
                    {
                        case PublishSettlementEnum.AlreadyPublished:
                            continue;
                        case PublishSettlementEnum.Publish:
                            open.Add(intent);
                            continue;
                        case PublishSettlementEnum.Burned:
                            throw new ReleaseStoppedException(decision.Reason, failed: true, condition: ReleaseConditionEnum.PublishIntent);
                        case PublishSettlementEnum.WrongDigest:
                            throw new ReleaseStoppedException(decision.Reason + " Nothing was pushed over it. " + (RegistryKindRules.For(registry.Kind).VersionMoves || probe.Digest == null ? "A person decides: cancel this release, or say that it may go on." : "Cancel this release and release another version."), condition: ReleaseConditionEnum.PublishIntent);
                        default:
                            if (run.StageEnteredUtc.HasValue && Now() - run.StageEnteredUtc.Value > TimeSpan.FromMinutes(_Settings.Publishing.ConfirmMinutes + _Settings.Publishing.SettleMinutes))
                                throw new ReleaseStoppedException(registry.Name + " gave no clear answer about " + intent.Package + " " + intent.Version + ": " + decision.Reason + " Nothing is pushed until it does. Retry when the registry answers.", condition: ReleaseConditionEnum.RegistryUsable);
                            await WaitAsync(run, TimeSpan.FromSeconds(_Settings.Publishing.ProbeBackoffSeconds), decision.Reason, token).ConfigureAwait(false);
                            return false;
                    }
                }

                if (open.Count == 0) continue;
                await _Preconditions.RequireAsync(run, registry, token).ConfigureAwait(false);
                if (run.PublishRegistryId != registry.Id) run.PublishAttempts = 0;
                if (run.PublishAttempts >= _Settings.Publishing.MaxPublishAttempts)
                    throw new ReleaseStoppedException("Publishing to " + registry.Name + " was tried " + run.PublishAttempts + (run.PublishAttempts == 1 ? " time" : " times") + " and the registry does not hold " + String.Join(", ", open.Select(i => i.Package + " " + i.Version)) + ". Read the last Publish mission, then retry.");
                ReleaseKeyGrant? grant = registry.SecretId == null ? null : await _Keys.FindGrantAsync(run, registry, run.EmployeeId!, token).ConfigureAwait(false);
                await _Missions.PublishAsync(run, await VesselAsync(run, token).ConfigureAwait(false), registry, open, registry.Brokered || grant?.Brokered == true, await _Publisher.IsWindowsAsync(run, token).ConfigureAwait(false), token).ConfigureAwait(false);
                await WaitAsync(run, TimeSpan.FromMinutes(1), "Publishing to " + registry.Name + ".", token).ConfigureAwait(false);
                return false;
            }

            run.PublishConsent = false;
            run.ConfirmAttempts = 0;
            Enter(run, ReleaseStageEnum.Confirm);
            await SaveAsync(run, registries.Count == 0 ? "This vessel publishes no package." : "Every package is at its registry.", token).ConfigureAwait(false);
            return true;
        }

        private async Task<bool> AnyPushBeganAsync(ReleaseRun run, CancellationToken token)
        {
            return (await _Database.PublishIntents.EnumerateByReleaseAsync(run.ReleaseId, token).ConfigureAwait(false)).Any(i => i.RegistryId == run.PublishRegistryId && i.PushStartedUtc.HasValue && i.State != PublishIntentStateEnum.Confirmed);
        }

        private async Task RequireOwnApprovalAsync(ReleaseRun run, CancellationToken token)
        {
            ReleaseApprovalFacts facts = await _Approvals.FindAsync(run.TenantId, run.ReleaseId, token).ConfigureAwait(false) ?? throw new ReleaseBlockedException(ReleaseConditionEnum.ApprovedVersion, "No person approved a version for this release.");
            string? refusal = DependentUpdates == null ? null : await DependentUpdates.ReleaseRefusalAsync(run.TenantId, run.VesselId, run.ApprovedVersion, run.LineageId, facts, token).ConfigureAwait(false);
            if (refusal != null) throw new ReleaseBlockedException(ReleaseConditionEnum.ApprovedVersion, refusal);
        }

        private async Task ClaimAsync(ReleaseRun run, List<PackageRegistry> registries, CancellationToken token)
        {
            bool changed = false;
            foreach (IGrouping<string, ReleasePackage> group in run.Packages.GroupBy(p => p.RegistryId + " " + p.Package))
            {
                List<ReleasePackage> files = group.OrderBy(p => p.Ordinal).ToList();
                PackageRegistry registry = registries.First(r => r.Id == files[0].RegistryId);
                RegistryKindRule rule = RegistryKindRules.For(registry.Kind);
                List<PublishIntentPart> parts = new List<PublishIntentPart>();
                if (rule.ManyFiles) parts = files.Select((f, i) => new PublishIntentPart { Ordinal = i, Name = f.FileName, Digest = f.Digest }).ToList();
                else if (rule.IndexLast) parts = await _Publisher.PlatformsAsync(run, files[0], token).ConfigureAwait(false);
                PublishClaim claim = await _Intents.ClaimAsync(run, registry, files[0].Package, rule.ManyFiles ? null : files[0].Digest, parts, run.EmployeeId, token).ConfigureAwait(false);
                if (!claim.Held) throw new ReleaseBlockedException(ReleaseConditionEnum.PublishIntent, claim.Message);
                foreach (ReleasePackage file in files.Where(f => f.PublishIntentId != claim.Intent.Id))
                {
                    file.PublishIntentId = claim.Intent.Id;
                    changed = true;
                }
            }

            if (changed) await _Database.ReleaseRuns.UpdateAsync(run, token).ConfigureAwait(false);
        }

        private async Task<bool> ConfirmAsync(ReleaseRun run, CancellationToken token)
        {
            List<PackageRegistry> registries = await _Proposer.RegistriesAsync(run.TenantId, run.VesselId, token).ConfigureAwait(false);
            foreach (PublishIntent intent in (await _Database.PublishIntents.EnumerateByReleaseAsync(run.ReleaseId, token).ConfigureAwait(false)).Where(i => i.State == PublishIntentStateEnum.Pushed))
            {
                PackageRegistry registry = registries.FirstOrDefault(r => r.Id == intent.RegistryId) ?? throw new ReleaseStoppedException("The registry of " + intent.Package + " is turned off or gone, so it cannot be confirmed.");
                RegistryProbeResult probe = await _Registries.ProbeAsync(registry, intent.Package, intent.Version, run.ReleaseId, token).ConfigureAwait(false);
                bool? same = probe.State == RegistryVersionStateEnum.Present || probe.State == RegistryVersionStateEnum.Withdrawn ? PublishIntentRules.Matches(intent, probe) : null;
                if (same == false) throw new ReleaseStoppedException(registry.Name + " serves " + intent.Package + " " + intent.Version + " with other content than was built. Find out who pushed it before anybody installs it.", failed: true, condition: ReleaseConditionEnum.PublishIntent);
                if (same == true || (run.PublishConsent || ReleaseWorkflowStage.Published(run)) && probe.State == RegistryVersionStateEnum.Present)
                {
                    await _Intents.ConfirmAsync(intent, registry, token).ConfigureAwait(false);
                    continue;
                }

                run.ConfirmAttempts++;
                if (run.StageEnteredUtc.HasValue && Now() - run.StageEnteredUtc.Value > TimeSpan.FromMinutes(_Settings.Publishing.ConfirmMinutes))
                    throw new ReleaseStoppedException(registry.Name + " does not serve " + intent.Package + " " + intent.Version + " yet, after " + _Settings.Publishing.ConfirmMinutes + " minutes (" + probe.Message + "). It was pushed, so it is not pushed again. Retry to ask once more.");
                double seconds = Math.Min(300, _Settings.Publishing.ProbeBackoffSeconds * Math.Pow(2, Math.Min(10, run.ConfirmAttempts - 1)));
                await WaitAsync(run, TimeSpan.FromSeconds(seconds), "Waiting for " + registry.Name + " to serve " + intent.Package + " " + intent.Version + ".", token).ConfigureAwait(false);
                return false;
            }

            if (!run.PublishConsent)
            {
                VesselReleaseSettings settings = await _Proposer.SettingsAsync(await VesselAsync(run, token).ConfigureAwait(false), null, null, token).ConfigureAwait(false);
                List<CheckRun> checks = await _Publisher.InstallAsync(run, registries.Where(r => run.Packages.Any(p => p.RegistryId == r.Id)).ToList(), settings.SmokeCommand, token).ConfigureAwait(false);
                await AddChecksAsync(run, checks, token).ConfigureAwait(false);
                CheckRun? bad = checks.FirstOrDefault(c => c.Status != CheckRunStatusEnum.Passed);
                if (bad != null) throw new ReleaseStoppedException(bad.Label + " failed although the registries serve the version (check " + bad.Id + "): " + ReleaseCommands.Tail(bad) + " Retry it, say that the release may go on, or withdraw it.");
            }

            run.PublishConsent = false;
            Enter(run, ReleaseStageEnum.TagAndNotes);
            await SaveAsync(run, "The registries serve what was built.", token).ConfigureAwait(false);
            return true;
        }

        // The remote is asked first. The same commit means it was done; another commit is never overwritten.
        private async Task PushTagAsync(ReleaseRun run, CancellationToken token)
        {
            if (run.TagPushedUtc.HasValue) return;
            Vessel vessel = await VesselAsync(run, token).ConfigureAwait(false);
            await RequireLandedAsync(vessel, token).ConfigureAwait(false);
            VesselReleaseSettings settings = await _Proposer.SettingsAsync(vessel, null, null, token).ConfigureAwait(false);
            string tag = ReleaseProposer.TagOf(settings, run.ApprovedVersion!);
            ReleaseRepository repository = await _Git.RefreshAsync(vessel, run.HarborId, run.TenantId, token).ConfigureAwait(false);
            string? there = await _Git.RemoteTagAsync(repository, tag, token).ConfigureAwait(false);
            if (there != null && there != run.ReleaseCommit) throw new ReleaseStoppedException("The remote already has the tag " + tag + " at commit " + there + " and not at " + run.ReleaseCommit + ". Armada does not move a tag. A person looks at who made it.", condition: ReleaseConditionEnum.PublishIntent);
            if (there == null)
            {
                Armada.Core.Services.Secrets.CommitSecretWork work = new Armada.Core.Services.Secrets.CommitSecretWork { TenantId = run.TenantId, UserId = run.UserId, VesselId = run.VesselId, EntityType = "release", EntityId = run.ReleaseId };
                string tip = await _Git.TipAsync(repository, vessel, token).ConfigureAwait(false);
                Armada.Core.Services.Secrets.CommitSecretHold? hold = await CommitSecrets.FindAsync(work, repository.Host.HarborId, repository.Path, run.ReleaseCommit!, new[] { tip }, token).ConfigureAwait(false);
                if (hold != null) throw new ReleaseStoppedException(hold.ToMessage().Text);
                await _Git.PushTagAsync(repository, tag, run.ReleaseCommit!, token).ConfigureAwait(false);
            }

            CrashPoints.Hit(CrashPointNames.ReleaseTagPushed);
            run.TagPushedUtc = Now();
            await _Database.ReleaseRuns.UpdateAsync(run, token).ConfigureAwait(false);
        }

        private async Task<bool> TagAsync(ReleaseRun run, CancellationToken token)
        {
            await RequireOwnApprovalAsync(run, token).ConfigureAwait(false);
            await PushTagAsync(run, token).ConfigureAwait(false);
            Vessel vessel = await VesselAsync(run, token).ConfigureAwait(false);
            Release release = await _Database.Releases.ReadAsync(run.ReleaseId, null, token).ConfigureAwait(false) ?? throw new ReleaseStoppedException("The release record is gone.", failed: true);
            release.Status = ReleaseStatusEnum.Shipped;
            release.PublishedUtc ??= Now();
            release.LastUpdateUtc = Now();
            release.MissionIds = new[] { run.PrepareMissionId, run.VerifyMissionId }.Where(m => m != null).Select(m => m!).Concat(release.MissionIds).Concat(await LandedAsync(run, vessel, token).ConfigureAwait(false))
                .Distinct().Take(CollectionLimits.MaxLinkedIds).ToList();
            await _Database.Releases.UpdateAsync(release, token).ConfigureAwait(false);
            if ((await _Database.Deployments.EnumerateAllAsync(new DeploymentQuery { TenantId = run.TenantId, ReleaseId = run.ReleaseId }, token).ConfigureAwait(false)).Count == 0)
            {
                await _Database.Deployments.CreateAsync(new Deployment
                {
                    TenantId = run.TenantId, UserId = run.UserId, VesselId = run.VesselId, ReleaseId = run.ReleaseId, Title = "Publish " + run.ApprovedVersion, SourceRef = release.TagName, Summary = String.Join(", ", run.Packages.Select(p => p.Package).Distinct()),
                    EnvironmentName = "registries", Status = DeploymentStatusEnum.Succeeded, VerificationStatus = DeploymentVerificationStatusEnum.Passed, ApprovedByUserId = run.ApprovedByUserId, ApprovedUtc = run.StageEnteredUtc, CheckRunIds = release.CheckRunIds, StartedUtc = run.CreatedUtc, CompletedUtc = Now(), VerifiedUtc = Now()
                }, token).ConfigureAwait(false);
            }

            string branch = "";
            try
            {
                // An Admiral that stopped after the branch joined the queue and before the stage moved on does not queue it twice.
                if (MergeQueue != null && run.ReleaseCommit != run.BaseCommit && !await QueuedAsync(run, token).ConfigureAwait(false))
                    await MergeQueue.EnqueueAsync(new MergeEntry { TenantId = run.TenantId, UserId = run.UserId, VesselId = run.VesselId, BranchName = run.BranchName!, TargetBranch = vessel.DefaultBranch }, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException)
            {
                // The release is out. Only the version number on the default branch is missing.
                branch = " The branch " + run.BranchName + " could not join the merge queue (" + ex.Message + "). Merge it by hand.";
            }

            CrashPoints.Hit(CrashPointNames.ReleaseMergeQueued);

            Enter(run, ReleaseStageEnum.Propagate);
            await SaveAsync(run, "Tagged " + release.TagName + "." + branch, token).ConfigureAwait(false);
            return true;
        }

        private async Task<bool> QueuedAsync(ReleaseRun run, CancellationToken token)
        {
            EnumerationResult<MergeEntry> entries = await _Database.MergeEntries.EnumerateAsync(run.TenantId, new EnumerationQuery { VesselId = run.VesselId, MaxResults = 1000 }, token).ConfigureAwait(false);
            return entries.Objects.Any(e => e.BranchName == run.BranchName && e.Status != MergeStatusEnum.Failed && e.Status != MergeStatusEnum.Cancelled);
        }

        // The missions whose commits the release ships, newest first. An update among them keeps the release in the chain that began
        // it, so its own updates never go back to a repository that was released earlier.
        private async Task<List<string>> LandedAsync(ReleaseRun run, Vessel vessel, CancellationToken token)
        {
            ReleaseRepository repository = await _Git.RefreshAsync(vessel, run.HarborId, run.TenantId, token).ConfigureAwait(false);
            HashSet<string> commits = (await _Git.CommitsAsync(repository, run.PreviousTag, run.ReleaseCommit!, token).ConfigureAwait(false)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            return (await _Database.Missions.EnumerateSummariesByVesselAsync(run.TenantId, vessel.Id, token).ConfigureAwait(false))
                .Where(m => m.CommitHash != null && commits.Contains(m.CommitHash)).OrderByDescending(m => m.CreatedUtc).Select(m => m.Id).ToList();
        }

        private async Task<bool> PropagateAsync(ReleaseRun run, CancellationToken token)
        {
            string after = "";
            HashSet<string> used = (await _Database.Registries.EnumerateForVesselAsync(run.TenantId, run.VesselId, token).ConfigureAwait(false)).Where(r => PublishedPackageSource.EcosystemOf(r.Kind) != null).Select(r => r.Id).ToHashSet(StringComparer.Ordinal);
            List<string> packages = run.Packages.Where(p => used.Contains(p.RegistryId)).Select(p => p.Package).Distinct().ToList();
            if (DependentUpdates != null && packages.Count > 0)
            {
                try
                {
                    Propagation opened = await DependentUpdates.OpenAsync(new PropagationOpening
                    {
                        TenantId = run.TenantId, ReleaseId = run.ReleaseId, Packages = packages, Cause = run.LineageId == null ? null : new LineagePosition { LineageId = run.LineageId }, EmployeeId = run.EmployeeId, UserId = run.UserId
                    }, token).ConfigureAwait(false);
                    after = opened.Targets.Count == 0 ? " No vessel here uses it." : " Updates were opened for " + opened.Targets.Count + (opened.Targets.Count == 1 ? " vessel." : " vessels.");
                }
                catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException || ex is KeyNotFoundException)
                {
                    after = " The vessels that use it were not updated: " + ex.Message;
                }
            }

            Enter(run, ReleaseStageEnum.Finished);
            await EndAsync(run, ReleaseRunStateEnum.Completed, "Released " + run.ApprovedVersion + "." + after, token).ConfigureAwait(false);
            return false;
        }

        private async Task AddChecksAsync(ReleaseRun run, List<CheckRun> checks, CancellationToken token)
        {
            Release? release = checks.Count == 0 ? null : await _Database.Releases.ReadAsync(run.ReleaseId, null, token).ConfigureAwait(false);
            if (release == null) return;
            release.CheckRunIds = release.CheckRunIds.Concat(checks.Select(c => c.Id)).Distinct().ToList();
            await _Database.Releases.UpdateAsync(release, token).ConfigureAwait(false);
        }

        private async Task<StageReleaseSubmission?> SubmissionAsync(string missionId, CancellationToken token)
        {
            List<StageSubmission> submissions = await _Database.StageSubmissions.EnumerateByMissionAsync(missionId, token).ConfigureAwait(false);
            return submissions.OrderByDescending(s => s.CreatedUtc).Select(s => s.Submission.Release).FirstOrDefault(s => s != null);
        }

        private Task SetReleaseVersionAsync(ReleaseRun run, CancellationToken token)
        {
            return SetReleaseVersionAsync(run, null, token);
        }

        private async Task SetReleaseVersionAsync(ReleaseRun run, string? notesWrittenFor, CancellationToken token)
        {
            Release? release = await _Database.Releases.ReadAsync(run.ReleaseId, null, token).ConfigureAwait(false);
            if (release == null) return;
            // A person may approve another number than the proposed one; the notes then name that number, so the Judge and the
            // tag read one version.
            release.Notes = ReleaseNotesNumber.Renumber(release.Notes, notesWrittenFor, run.ApprovedVersion);
            release.Version = run.ApprovedVersion;
            release.TagName = ReleaseProposer.TagOf(await _Proposer.SettingsAsync(await VesselAsync(run, token).ConfigureAwait(false), null, null, token).ConfigureAwait(false), run.ApprovedVersion!);
            release.LastUpdateUtc = Now();
            await _Database.Releases.UpdateAsync(release, token).ConfigureAwait(false);
        }

        private sealed class Holding : IDisposable
        {
            private SemaphoreSlim? _Held;

            public Holding(SemaphoreSlim held)
            {
                _Held = held;
            }

            public void Dispose()
            {
                Interlocked.Exchange(ref _Held, null)?.Release();
            }
        }

        #endregion
    }
}
