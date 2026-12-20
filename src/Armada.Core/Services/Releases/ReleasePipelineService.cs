namespace Armada.Core.Services.Releases
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Releases as their callers see them (AG-8.10 to AG-8.15): start, preview, answer, retry, cancel and withdraw, and what the
    /// employee of a release may ask. <see cref="ReleaseConductor"/> does the stages.
    /// </summary>
    public sealed class ReleasePipelineService : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// The services it works with.
        /// </summary>
        public ReleaseParts Parts { get; }

        /// <summary>
        /// Moves releases through their stages.
        /// </summary>
        public ReleaseConductor Conductor { get; }

        #endregion

        #region Private-Members

        private readonly string _Header = "[ReleasePipelineService] ";
        private readonly WorkflowProfileService _Profiles;
        private readonly LineageContext _Lineages;
        private int _Reconciling = 0;
        private readonly ConcurrentDictionary<string, int> _Woken = new ConcurrentDictionary<string, int>(StringComparer.Ordinal);
        private readonly CancellationTokenSource _Stop = new CancellationTokenSource();

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="parts">The services it works with.</param>
        /// <param name="conductor">Moves releases.</param>
        /// <param name="profiles">Workflow profiles.</param>
        /// <param name="lineages">Lineages.</param>
        public ReleasePipelineService(ReleaseParts parts, ReleaseConductor conductor, WorkflowProfileService profiles, LineageContext lineages)
        {
            Parts = parts ?? throw new ArgumentNullException(nameof(parts));
            Conductor = conductor ?? throw new ArgumentNullException(nameof(conductor));
            _Profiles = profiles ?? throw new ArgumentNullException(nameof(profiles));
            _Lineages = lineages ?? throw new ArgumentNullException(nameof(lineages));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Show what a release would do. Nothing is changed.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">What to release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The preview.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the vessel does not exist for the caller.</exception>
        public async Task<ReleasePreview> PreviewAsync(AuthContext caller, ReleaseStartRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            Vessel vessel = await VesselAsync(caller, request.VesselId, token).ConfigureAwait(false);
            string tenantId = vessel.TenantId ?? caller.TenantId ?? "";
            List<PackageRegistry> registries = await Parts.Proposer.RegistriesAsync(tenantId, vessel.Id, token).ConfigureAwait(false);
            ReleasePlacement placement = await Parts.Hosts.ChooseAsync(vessel, tenantId, registries, token).ConfigureAwait(false);
            // A hosted Admiral has nothing to show without a Harbor. Another one still shows what it would do, and what stops it.
            if (placement.Problem != null && Parts.Settings.HostedMode) throw new ReleaseBlockedException(ReleaseConditionEnum.PublishingHost, placement.Problem);
            ReleaseRepository repository = await Parts.Git.RefreshAsync(vessel, placement.HarborId, tenantId, token).ConfigureAwait(false);
            string tip = await Parts.Git.TipAsync(repository, vessel, token).ConfigureAwait(false);
            VesselReleaseSettings settings = await Parts.Proposer.SettingsAsync(vessel, repository, tip, token).ConfigureAwait(false);
            ReleaseProposal proposal = await Parts.Proposer.ProposeAsync(vessel, settings, repository, token).ConfigureAwait(false);
            ReleaseRun run = new ReleaseRun { TenantId = tenantId, VesselId = vessel.Id, UserId = caller.UserId, DryRun = true, HarborId = placement.HarborId };
            await ChooseEmployeesAsync(run, request.EmployeeId, token).ConfigureAwait(false);
            string version = proposal.Version;
            string tag = ReleaseProposer.TagOf(settings, version);
            ReleasePreview preview = new ReleasePreview
            {
                VesselId = vessel.Id, HarborId = placement.HarborId, EmployeeId = run.EmployeeId, VerifierEmployeeId = run.VerifierEmployeeId, TagName = tag, FirstRelease = proposal.CurrentVersion == null, Proposal = proposal,
                PermanenceNote = ReleaseApprovalService.Permanence(registries), Containment = await Parts.Keys.ContainmentAsync(run, token).ConfigureAwait(false)
            };
            preview.Files = settings.Locations.Select((l, i) => new ReleaseApprovalLine { Ordinal = i, Kind = ReleaseApprovalLineKindEnum.File, Label = l.Path }).ToList();
            if (settings.ChangelogPath != null) preview.Files.Add(new ReleaseApprovalLine { Ordinal = preview.Files.Count, Kind = ReleaseApprovalLineKindEnum.File, Label = settings.ChangelogPath });

            WorkflowProfile? profile = await _Profiles.ResolveForVesselAsync(caller, vessel, null, token).ConfigureAwait(false);
            AddCommand(preview, ReleaseStageEnum.BuildAndTest, "Write the version", profile?.ReleaseVersioningCommand, version);
            AddCommand(preview, ReleaseStageEnum.BuildAndTest, "Write the changelog", profile?.ChangelogGenerationCommand, version);
            AddCommand(preview, ReleaseStageEnum.BuildAndTest, "Build", profile?.BuildCommand, version);
            AddCommand(preview, ReleaseStageEnum.BuildAndTest, "Test", profile?.UnitTestCommand, version);
            AddCommand(preview, ReleaseStageEnum.BuildAndTest, "Package", profile?.PackageCommand, version);
            foreach (PackageRegistry registry in registries)
            {
                RegistryKindRule rule = RegistryKindRules.For(registry.Kind);
                ReleaseKeyGrant? grant = registry.SecretId == null ? null : run.EmployeeId == null ? new ReleaseKeyGrant { Problem = "No employee publishes." } : await Parts.Keys.FindGrantAsync(run, registry, run.EmployeeId, token).ConfigureAwait(false);
                foreach (RegistryPackage package in registry.Packages.Where(p => p.VesselId == vessel.Id))
                {
                    preview.Packages.Add(new ReleaseApprovalLine { Ordinal = preview.Packages.Count, Kind = ReleaseApprovalLineKindEnum.Package, Label = package.Package, Detail = registry.Name + " (" + rule.Name + ", " + registry.Url + "), from " + package.ArtifactPattern, Reference = registry.Id });
                    bool image = registry.Kind == RegistryKindEnum.Oci && (registry.Brokered || grant?.Brokered == true);
                    preview.Commands.Add(new ReleaseCommandPreview
                    {
                        Stage = ReleaseStageEnum.Publish, Label = "Publish " + package.Package + (registry.Brokered || grant?.Brokered == true ? " (Armada pushes it)" : ""),
                        Command = image ? "push " + package.Package + ":" + version : RegistryKindRules.Fill((package.PublishCommand ?? rule.PublishCommand).Replace("{tag}", tag, StringComparison.Ordinal).Replace("{artifact}", "ARTIFACT", StringComparison.Ordinal), registry, package.Package, version, null)
                    });
                }

                if (grant != null)
                {
                    RegistryKeyStatus? key = await Parts.Registries.StatusAsync(registry, token).ConfigureAwait(false);
                    preview.Secrets.Add(new ReleaseSecretPreview { RegistryId = registry.Id, SecretName = grant.SecretName ?? key?.SecretName, Variable = grant.Variable ?? (registry.Brokered || grant.Brokered ? null : rule.KeyVariable), KeyReach = grant.KeyReach ?? registry.KeyReach, Granted = grant.Problem == null });
                }

                preview.Conditions.AddRange(await Parts.Preconditions.CheckStandingAsync(run, registry, token).ConfigureAwait(false));
            }

            AddCommand(preview, ReleaseStageEnum.Confirm, "Smoke test", settings.SmokeCommand, version);
            preview.Commands.Add(new ReleaseCommandPreview { Stage = ReleaseStageEnum.TagAndNotes, Label = "Push the tag", Command = "git push origin COMMIT:refs/tags/" + tag });
            List<string> used = registries.Where(r => PublishedPackageSource.EcosystemOf(r.Kind) != null).SelectMany(r => r.Packages).Where(p => p.VesselId == vessel.Id).Select(p => p.Package).Distinct().ToList();
            if (Conductor.DependentUpdates != null && used.Count > 0)
                preview.Dependents = (await Conductor.DependentUpdates.PreviewAsync(tenantId, vessel.Id, used, null, token).ConfigureAwait(false))
                    .Select(t => new ReleaseDependent { VesselId = t.VesselId, Name = t.VesselName, Detail = t.Uses }).ToList();
            if (vessel.ReleasePublisher != ReleasePublisherEnum.Agent)
            {
                // The workflow builds and pushes, with its own key or none.
                preview.Commands.RemoveAll(c => c.Stage == ReleaseStageEnum.BuildAndTest || c.Stage == ReleaseStageEnum.Publish);
                preview.Commands.Insert(0, new ReleaseCommandPreview { Stage = ReleaseStageEnum.Publish, Label = "Start the workflow", Command = vessel.ReleasePublisher == ReleasePublisherEnum.WorkflowOnTag ? "push tag " + tag + " for " + vessel.ReleaseWorkflow : "dispatch " + vessel.ReleaseWorkflow });
                preview.Files.Clear();
                preview.Secrets.Clear();
                preview.Conditions.RemoveAll(c => c.Condition == ReleaseConditionEnum.RegistryGrant);
            }

            string? refused = StartProblem(vessel, settings, registries) ?? placement.Problem;
            if (refused != null) preview.Conditions.Add(new ReleaseConditionResult { Condition = ReleaseConditionEnum.PublishingHost, Holds = false, Message = refused });
            if (registries.Count == 0 && (run.EmployeeId == null || run.VerifierEmployeeId == null)) preview.Conditions.Add(new ReleaseConditionResult { Condition = ReleaseConditionEnum.SeparateEmployees, Holds = false, Message = EmployeeProblem(run) });
            preview.Ready = proposal.TotalChanges > 0 && preview.Conditions.All(c => c.Holds);
            return preview;
        }

        /// <summary>
        /// Start a release, or a dry run that builds and verifies and pushes nothing.
        /// </summary>
        /// <param name="caller">A person.</param>
        /// <param name="request">What to release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The release.</returns>
        /// <exception cref="OrganizationRefusedException">Thrown when the vessel has a release under way, or releases another way.</exception>
        public async Task<ReleaseRun> StartAsync(AuthContext caller, ReleaseStartRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            RequirePerson(caller, "start a release");
            Vessel vessel = await VesselAsync(caller, request.VesselId, token).ConfigureAwait(false);
            string tenantId = vessel.TenantId ?? caller.TenantId ?? "";
            VesselReleaseSettings settings = await Parts.Proposer.SettingsAsync(vessel, null, null, token).ConfigureAwait(false);
            List<PackageRegistry> registries = await Parts.Proposer.RegistriesAsync(tenantId, vessel.Id, token).ConfigureAwait(false);
            ReleasePlacement placement = await Parts.Hosts.ChooseAsync(vessel, tenantId, registries, token).ConfigureAwait(false);
            string? problem = StartProblem(vessel, settings, registries) ?? placement.Problem;
            if (problem != null) throw new ReleaseBlockedException(ReleaseConditionEnum.PublishingHost, problem);

            ReleaseRun run = new ReleaseRun { TenantId = tenantId, UserId = caller.UserId, VesselId = vessel.Id, DryRun = request.DryRun, HarborId = placement.HarborId };
            await ChooseEmployeesAsync(run, request.EmployeeId, token).ConfigureAwait(false);
            if (run.VerifierEmployeeId == null || !request.DryRun && run.EmployeeId == null) throw new ReleaseBlockedException(ReleaseConditionEnum.SeparateEmployees, EmployeeProblem(run));
            using (await Conductor.HoldAsync("vessel:" + vessel.Id, token).ConfigureAwait(false))
            {
                ReleaseRun? open = (await Parts.Database.ReleaseRuns.EnumerateOpenForVesselAsync(vessel.Id, token).ConfigureAwait(false)).FirstOrDefault();
                if (open != null) throw new OrganizationRefusedException("Conflict", "Vessel " + vessel.Name + " has release " + open.ReleaseId + " under way (" + open.Stage + ", " + open.State + "). Finish or cancel it first.");
                Release release = await Parts.Database.Releases.CreateAsync(new Release
                {
                    TenantId = tenantId, UserId = caller.UserId, VesselId = vessel.Id, Title = String.IsNullOrWhiteSpace(request.Title) ? (request.DryRun ? "Dry run of " : "Release of ") + vessel.Name : request.Title.Trim(), Status = ReleaseStatusEnum.Draft
                }, token).ConfigureAwait(false);
                run.ReleaseId = release.Id;
                Lineage lineage = await _Lineages.OpenAsync(new LineageOpening { TenantId = tenantId, RootKind = LineageRootKindEnum.Release, RootReference = release.Id, Cause = await _Lineages.PositionOfAsync(caller, token).ConfigureAwait(false), UserIds = caller.UserId == null ? new List<string>() : new List<string> { caller.UserId }, WorkTraceParents = await ShippedWork.TracesAsync(Parts.Database, tenantId, vessel.Id, token).ConfigureAwait(false) }, token).ConfigureAwait(false);
                run.LineageId = lineage.Id;
                Conductor.Enter(run, ReleaseStageEnum.Prepare);
                run.Message = "Started.";
                await Parts.Database.ReleaseRuns.CreateAsync(run, token).ConfigureAwait(false);
                await Parts.Events.MovedAsync(run, (request.DryRun ? "Started a dry run of " : "Started a release of ") + vessel.Name + ".").ConfigureAwait(false);
            }

            _ = Wake(run.ReleaseId);
            return run;
        }

        /// <summary>
        /// Read the pipeline of a release.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="releaseId">Release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>It, or null when the caller has no such release.</returns>
        public async Task<ReleaseRun?> ReadAsync(AuthContext caller, string releaseId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ReleaseRun? run = String.IsNullOrEmpty(releaseId) ? null : await Parts.Database.ReleaseRuns.ReadAsync(releaseId, token).ConfigureAwait(false);
            return run != null && (caller.IsAdmin || run.TenantId == caller.TenantId) ? run : null;
        }

        /// <summary>
        /// Answer a card: approve or reject a version, or a withdrawal.
        /// </summary>
        /// <param name="caller">A person who was asked, or an administrator.</param>
        /// <param name="approvalId">Card.</param>
        /// <param name="answer">The answer.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The closed card.</returns>
        /// <exception cref="ReleaseStaleException">Thrown when more landed since. It names the new card.</exception>
        /// <exception cref="OrganizationRefusedException">Thrown when the caller may not answer, or it was answered.</exception>
        public async Task<ReleaseApproval> AnswerAsync(AuthContext caller, string approvalId, ReleaseAnswerRequest answer, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(answer);
            ReleaseApproval card = await Parts.Approvals.ReadAsync(caller, approvalId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Release approval " + approvalId + " was not found.");
            if (!ReleaseApprovalService.MayAnswer(caller, card)) throw new OrganizationRefusedException("PersonOnly", "Only the person who was asked, or an administrator, answers this in their own session.");
            using (await Conductor.HoldAsync(card.ReleaseId, token).ConfigureAwait(false))
            {
                card = await Parts.Database.ReleaseApprovals.ReadAsync(card.TenantId, approvalId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Release approval " + approvalId + " was not found.");
                ReleaseRun run = await Parts.Database.ReleaseRuns.ReadAsync(card.ReleaseId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("The release of this card is gone.");
                if (card.State == ReleaseApprovalStateEnum.Stale || card.State == ReleaseApprovalStateEnum.Closed && card.Kind == ReleaseApprovalKindEnum.Version && run.ApprovalId != card.Id) throw new ReleaseStaleException("This question was asked again, because what would be released changed.", run.ApprovalId);
                if (card.State != ReleaseApprovalStateEnum.Open) throw new OrganizationRefusedException("Conflict", "This was answered already (" + card.State + ").");
                if (card.Kind == ReleaseApprovalKindEnum.LostPush) return await AnswerLostPushAsync(caller, card, run, answer, token).ConfigureAwait(false);
                return card.Kind == ReleaseApprovalKindEnum.Withdrawal ? await AnswerWithdrawalAsync(caller, card, run, answer, token).ConfigureAwait(false) : await AnswerVersionAsync(caller, card, run, answer, token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Let a release that stopped try its stage again.
        /// </summary>
        /// <param name="caller">A person.</param>
        /// <param name="releaseId">Release.</param>
        /// <param name="request">Whether what stopped it is accepted.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The release.</returns>
        public async Task<ReleaseRun> ResumeAsync(AuthContext caller, string releaseId, ReleaseResumeRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            ReleaseRun run = await ManagedAsync(caller, releaseId, "retry a release", token).ConfigureAwait(false);
            using (await Conductor.HoldAsync(releaseId, token).ConfigureAwait(false))
            {
                run = (await Parts.Database.ReleaseRuns.ReadAsync(releaseId, token).ConfigureAwait(false))!;
                if (run.State != ReleaseRunStateEnum.Failed && run.State != ReleaseRunStateEnum.WaitingForPerson || run.Stage == ReleaseStageEnum.ApproveVersion && run.State == ReleaseRunStateEnum.WaitingForPerson)
                    throw new OrganizationRefusedException("Conflict", run.Stage == ReleaseStageEnum.ApproveVersion ? "This release waits for its version to be approved." : "This release did not stop (" + run.State + ").");
                if (request.Accept && run.Stage != ReleaseStageEnum.Publish && run.Stage != ReleaseStageEnum.Confirm) throw new OrganizationRefusedException("Conflict", "There is nothing to accept in the stage " + run.Stage + ".");
                ReleaseStageEnum stage = run.Stage == ReleaseStageEnum.Verify ? ReleaseStageEnum.BuildAndTest : run.Stage;
                if (stage == ReleaseStageEnum.Prepare) run.PrepareMissionId = null;
                run.PublishAttempts = 0;
                run.ConfirmAttempts = 0;
                run.PublishConsent = request.Accept;
                Conductor.Enter(run, stage);
                await Conductor.SaveAsync(run, request.Accept ? "A person said to go on." : "A person started this stage again.", token).ConfigureAwait(false);
            }

            _ = Wake(releaseId);
            return run;
        }

        /// <summary>
        /// Cancel a release. What a registry took already stays there.
        /// </summary>
        /// <param name="caller">A person.</param>
        /// <param name="releaseId">Release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The release.</returns>
        /// <exception cref="OrganizationRefusedException">Thrown while it is not known whether a push arrived.</exception>
        public async Task<ReleaseRun> CancelAsync(AuthContext caller, string releaseId, CancellationToken token = default)
        {
            ReleaseRun run = await ManagedAsync(caller, releaseId, "cancel a release", token).ConfigureAwait(false);
            if (run.Stage < ReleaseStageEnum.Publish) Conductor.Interrupt(releaseId);
            using (await Conductor.HoldAsync(releaseId, token).ConfigureAwait(false))
            {
                run = (await Parts.Database.ReleaseRuns.ReadAsync(releaseId, token).ConfigureAwait(false))!;
                if (run.State == ReleaseRunStateEnum.Completed || run.State == ReleaseRunStateEnum.Cancelled) throw new OrganizationRefusedException("Conflict", "This release ended already (" + run.State + ").");
                List<PublishIntent> intents = await Parts.Database.PublishIntents.EnumerateByReleaseAsync(releaseId, token).ConfigureAwait(false);
                PublishIntent? unknown = intents.FirstOrDefault(LostPushes.IsUnknown);
                if (unknown != null) throw new OrganizationRefusedException("Conflict", "A push of " + unknown.Package + " " + unknown.Version + " began and the registry has not said yet whether it arrived. Wait for its answer, or retry the release to ask again. If its Harbor is gone for good, answer the question about the lost push in Needs You.");
                await EndOpenWorkAsync(run, intents, "The release was cancelled.", token).ConfigureAwait(false);
                List<string> stay = intents.Where(i => i.State != PublishIntentStateEnum.Abandoned && i.State != PublishIntentStateEnum.Burned).Select(i => i.Package + " " + i.Version).ToList();
                await Conductor.EndAsync(run, ReleaseRunStateEnum.Cancelled, "Cancelled." + (stay.Count == 0 ? " Nothing was published." : " " + String.Join(", ", stay) + " is published and stays. Withdraw it if nobody should install it."), token).ConfigureAwait(false);
                await SetStatusAsync(run, ReleaseStatusEnum.Failed, token).ConfigureAwait(false);
            }

            return run;
        }

        /// <summary>
        /// Propose to take a release back. A person approves it, also when a person proposed it.
        /// </summary>
        /// <param name="caller">A person, or the employee of the release.</param>
        /// <param name="releaseId">Release.</param>
        /// <param name="request">Why.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The card.</returns>
        public async Task<ReleaseApproval> ProposeWithdrawalAsync(AuthContext caller, string releaseId, ReleaseWithdrawRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            ReleaseRun run = await ReadAsync(caller, releaseId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Release " + releaseId + " was not found, or Armada did not publish it.");
            if (!CallerKinds.IsPerson(caller) && (caller.EmployeeId == null || caller.EmployeeId != run.EmployeeId)) throw new OrganizationRefusedException("Forbidden", "Only a person or the employee of the release proposes its withdrawal.");
            using (await Conductor.HoldAsync(releaseId, token).ConfigureAwait(false))
            {
                run = (await Parts.Database.ReleaseRuns.ReadAsync(releaseId, token).ConfigureAwait(false))!;
                if (run.State == ReleaseRunStateEnum.Running) throw new OrganizationRefusedException("Conflict", "This release still runs. Let it finish or stop first.");
                List<PublishIntent> intents = await Parts.Database.PublishIntents.EnumerateByReleaseAsync(releaseId, token).ConfigureAwait(false);
                if (!intents.Any(i => i.State == PublishIntentStateEnum.Pushed || i.State == PublishIntentStateEnum.Confirmed || i.State == PublishIntentStateEnum.Partial)) throw new OrganizationRefusedException("Conflict", "This release has nothing at a registry to withdraw.");
                return await Parts.Approvals.OpenWithdrawalAsync(run, await AllRegistriesAsync(run, token).ConfigureAwait(false), request.Reason, CallerKinds.IsPerson(caller) ? caller.UserId : run.UserId, caller.EmployeeId, token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Propose another number while a release has none yet. The person is asked again.
        /// </summary>
        /// <param name="caller">A person, or the employee of the release.</param>
        /// <param name="request">The number and the reason.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The release.</returns>
        public async Task<ReleaseRun> ProposeVersionAsync(AuthContext caller, ReleaseVersionProposalRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            ReleaseRun run = await ReadAsync(caller, request.ReleaseId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Release " + request.ReleaseId + " was not found.");
            if (!(CallerKinds.IsPerson(caller) ? MayManage(caller, run) : caller.EmployeeId != null && caller.EmployeeId == run.EmployeeId)) throw new OrganizationRefusedException("Forbidden", "Only the employee of the release, the person who started it or an administrator proposes its version.");
            if (String.IsNullOrWhiteSpace(request.Reason)) throw new ArgumentException("Say why this number fits.", nameof(request));
            using (await Conductor.HoldAsync(run.ReleaseId, token).ConfigureAwait(false))
            {
                run = (await Parts.Database.ReleaseRuns.ReadAsync(run.ReleaseId, token).ConfigureAwait(false))!;
                bool asked = run.Stage == ReleaseStageEnum.ApproveVersion && run.State == ReleaseRunStateEnum.WaitingForPerson;
                if (!asked && !(run.Stage == ReleaseStageEnum.Prepare && run.State == ReleaseRunStateEnum.Running)) throw new OrganizationRefusedException("Conflict", "The version of this release is decided (" + run.Stage + ").");
                string? problem = ReleaseConductor.VersionProblem(run, request.Version);
                if (problem != null) throw new ArgumentException(problem, nameof(request));
                run.ProposedVersion = ReleaseConductor.Canonical(request.Version);
                run.ProposalReason = request.Reason.Trim();
                if (asked) Conductor.Enter(run, ReleaseStageEnum.ApproveVersion);
                await Conductor.SaveAsync(run, run.ProposedVersion + " is proposed: " + run.ProposalReason, token).ConfigureAwait(false);
            }

            if (run.Stage == ReleaseStageEnum.ApproveVersion) _ = Wake(run.ReleaseId);
            return run;
        }

        /// <summary>
        /// The publish intents that a Publish mission works on.
        /// </summary>
        /// <param name="caller">The run of the Publish mission.</param>
        /// <param name="releaseId">Release.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The intents of its registry.</returns>
        public async Task<List<PublishIntent>> ClaimAsync(AuthContext caller, string releaseId, CancellationToken token = default)
        {
            ReleaseRun run = await PublishingAsync(caller, releaseId, token).ConfigureAwait(false);
            return (await Parts.Database.PublishIntents.EnumerateByReleaseAsync(run.ReleaseId, token).ConfigureAwait(false)).Where(i => i.RegistryId == run.PublishRegistryId && i.ClaimKey != null).ToList();
        }

        /// <summary>
        /// Push one package for a Publish mission that gets no key.
        /// </summary>
        /// <param name="caller">The run of the Publish mission.</param>
        /// <param name="intentId">Publish intent.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What happened.</returns>
        /// <exception cref="ReleaseBlockedException">Thrown when a condition does not hold.</exception>
        public async Task<string> PublishPackageAsync(AuthContext caller, string intentId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            PublishIntent intent = await Parts.Database.PublishIntents.ReadAsync(intentId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Publish intent " + intentId + " was not found.");
            await PublishingAsync(caller, intent.ReleaseId, token).ConfigureAwait(false);
            using (await Conductor.HoldAsync(intent.ReleaseId, token).ConfigureAwait(false))
            {
                ReleaseRun run = await PublishingAsync(caller, intent.ReleaseId, token).ConfigureAwait(false);
                intent = (await Parts.Database.PublishIntents.ReadAsync(intentId, token).ConfigureAwait(false))!;
                if (intent.State == PublishIntentStateEnum.Pushed || intent.State == PublishIntentStateEnum.Confirmed) return intent.Package + " " + intent.Version + " is at the registry already.";
                if (intent.RegistryId != run.PublishRegistryId) throw new ReleaseBlockedException(ReleaseConditionEnum.PublishIntent, "This mission publishes to another registry.");
                PackageRegistry registry = await Parts.Database.Registries.ReadAsync(run.TenantId, intent.RegistryId, token).ConfigureAwait(false) ?? throw new ReleaseBlockedException(ReleaseConditionEnum.RegistryUsable, "The registry is gone.");
                ReleaseKeyGrant? grant = registry.SecretId == null ? null : await Parts.Keys.FindGrantAsync(run, registry, run.EmployeeId!, token).ConfigureAwait(false);
                if (!registry.Brokered && grant?.Brokered != true) throw new ReleaseBlockedException(ReleaseConditionEnum.CommandPolicy, "This registry is not brokered. Run the scripts in the workspace.");
                return await Parts.Publisher.PushAsync(run, registry, intent, caller.MissionId!, token).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Give up a publish intent that pushed nothing, so another release can use its version.
        /// </summary>
        /// <param name="caller">A person who administers the tenant or started the release.</param>
        /// <param name="intentId">Intent.</param>
        /// <param name="reason">Why.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The intent.</returns>
        /// <exception cref="OrganizationRefusedException">Thrown when a push may have begun, or its release still runs.</exception>
        public async Task<PublishIntent> AbandonAsync(AuthContext caller, string intentId, string reason, CancellationToken token = default)
        {
            PublishIntent intent = await ReadIntentAsync(caller, intentId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Publish intent " + intentId + " was not found.");
            if (String.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Say why the claim is given up.", nameof(reason));
            await ManagedAsync(caller, intent.ReleaseId, "give up a publish intent", token).ConfigureAwait(false);
            using (await Conductor.HoldAsync(intent.ReleaseId, token).ConfigureAwait(false))
            {
                ReleaseRun run = (await Parts.Database.ReleaseRuns.ReadAsync(intent.ReleaseId, token).ConfigureAwait(false))!;
                if (run.State == ReleaseRunStateEnum.Running) throw new OrganizationRefusedException("Conflict", "Release " + run.ReleaseId + " still runs. Cancel it instead.");
                PackageRegistry? registry = await Parts.Database.Registries.ReadAsync(intent.TenantId, intent.RegistryId, token).ConfigureAwait(false);
                if (!await Parts.Intents.TryAbandonAsync(intent, registry ?? new PackageRegistry { Id = intent.RegistryId, Name = intent.RegistryId }, reason.Trim(), token).ConfigureAwait(false))
                    throw new OrganizationRefusedException("Conflict", "A push of " + intent.Package + " " + intent.Version + " began, so its claim stays. A version that was pushed is never free again.");
                return intent;
            }
        }

        /// <summary>
        /// Read a publish intent of the caller's tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="intentId">Intent.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>It, or null.</returns>
        public async Task<PublishIntent?> ReadIntentAsync(AuthContext caller, string intentId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            PublishIntent? intent = String.IsNullOrEmpty(intentId) ? null : await Parts.Database.PublishIntents.ReadAsync(intentId, token).ConfigureAwait(false);
            return intent != null && (caller.IsAdmin || intent.TenantId == caller.TenantId) ? intent : null;
        }

        /// <summary>
        /// List the publish intents of the caller's tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Page.</param>
        /// <param name="state">State, or null.</param>
        /// <param name="releaseId">Release, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The intents.</returns>
        public Task<EnumerationResult<PublishIntent>> EnumerateIntentsAsync(AuthContext caller, EnumerationQuery query, PublishIntentStateEnum? state, string? releaseId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            return Parts.Database.PublishIntents.EnumerateAsync(query, caller.IsAdmin ? null : caller.TenantId ?? "", state, releaseId, token);
        }

        /// <summary>
        /// How a vessel is released. Version locations that nobody set are looked for in its clone.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="vesselId">Vessel.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The settings.</returns>
        public async Task<VesselReleaseSettings> ReadSettingsAsync(AuthContext caller, string vesselId, CancellationToken token = default)
        {
            Vessel vessel = await VesselAsync(caller, vesselId, token).ConfigureAwait(false);
            VesselReleaseSettings settings = await Parts.Proposer.SettingsAsync(vessel, null, null, token).ConfigureAwait(false);
            if (settings.Locations.Count > 0 || vessel.LocalPath == null) return settings;
            try
            {
                ReleaseRepository? repository = await Parts.Git.ReopenAsync(vessel, null, vessel.TenantId ?? "", token).ConfigureAwait(false);
                return await Parts.Proposer.SettingsAsync(vessel, repository, await Parts.Git.TipAsync(repository!, vessel, token).ConfigureAwait(false), token).ConfigureAwait(false);
            }
            catch (InvalidOperationException)
            {
                return settings;
            }
        }

        /// <summary>
        /// Change how a vessel is released.
        /// </summary>
        /// <param name="caller">A person.</param>
        /// <param name="vesselId">Vessel.</param>
        /// <param name="settings">New settings.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stored settings.</returns>
        public async Task<VesselReleaseSettings> SaveSettingsAsync(AuthContext caller, string vesselId, VesselReleaseSettings settings, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(settings);
            RequirePerson(caller, "change how a vessel is released");
            Vessel vessel = await VesselAsync(caller, vesselId, token).ConfigureAwait(false);
            settings.VesselId = vessel.Id;
            settings.TenantId = vessel.TenantId ?? caller.TenantId ?? "";
            settings.TagPattern = (settings.TagPattern ?? "").Trim();
            if (settings.TagPattern.Split("{version}").Length != 2) throw new ArgumentException("The tag pattern names {version} once, such as v{version}.", nameof(settings));
            RegistryKindRules.Plain(settings.TagPattern.Replace("{version}", "1.0.0", StringComparison.Ordinal), "tag pattern");
            settings.Locations ??= new List<VersionLocation>();
            if (settings.Locations.Count > 50) throw new ArgumentException("A vessel has at most 50 version locations.", nameof(settings));
            string? wrong = settings.Locations.Select(VersionGuard.Problem).FirstOrDefault(p => p != null);
            if (wrong != null) throw new ArgumentException(wrong, nameof(settings));
            settings.LastUpdateUtc = DateTime.UtcNow;
            return await Parts.Database.VesselReleaseSettings.SaveAsync(settings, token).ConfigureAwait(false);
        }

        /// <summary>
        /// List the versions that work for an objective may write outside a release.
        /// </summary>
        /// <param name="objective">An objective the caller may read.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The approvals.</returns>
        public Task<List<ObjectiveVersionApproval>> EnumerateObjectiveVersionsAsync(Objective objective, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(objective);
            return Parts.Database.VesselReleaseSettings.EnumerateObjectiveVersionsAsync(objective.Id, token);
        }

        /// <summary>
        /// Let the work of an objective write a version into a version location. Only a person does this.
        /// </summary>
        /// <param name="caller">A person.</param>
        /// <param name="objective">An objective the caller may read.</param>
        /// <param name="version">Version.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The approval.</returns>
        public async Task<ObjectiveVersionApproval> ApproveObjectiveVersionAsync(AuthContext caller, Objective objective, string version, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(objective);
            RequirePerson(caller, "approve a version");
            if (!ReleaseVersion.TryParse(version, out ReleaseVersion? parsed) || parsed == null) throw new ArgumentException("'" + version + "' is not a version number such as 1.4.0.", nameof(version));
            return await Parts.Database.VesselReleaseSettings.SaveObjectiveVersionAsync(new ObjectiveVersionApproval { ObjectiveId = objective.Id, TenantId = objective.TenantId ?? caller.TenantId ?? "", Version = parsed.ToString(), ApprovedByUserId = caller.UserId ?? "" }, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Take such an approval back.
        /// </summary>
        /// <param name="caller">A person.</param>
        /// <param name="objective">An objective the caller may read.</param>
        /// <param name="version">Version.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when there was none.</returns>
        public Task<bool> RevokeObjectiveVersionAsync(AuthContext caller, Objective objective, string version, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(objective);
            RequirePerson(caller, "take the approval of a version back");
            // An approval is stored as the version reads without its v, as ApproveObjectiveVersionAsync writes it.
            string stored = ReleaseVersion.TryParse(version, out ReleaseVersion? parsed) && parsed != null ? parsed.ToString() : version;
            return Parts.Database.VesselReleaseSettings.DeleteObjectiveVersionAsync(objective.Id, stored, token);
        }

        /// <summary>
        /// Go on with a release in the background. Calls for a release that is being moved already are joined.
        /// </summary>
        /// <param name="releaseId">Release.</param>
        /// <returns>Ends when the release moved as far as it goes now. It does not fail.</returns>
        public Task Wake(string releaseId)
        {
            // One moves it and one waits, which sees everything that changed until then.
            if (_Woken.AddOrUpdate(releaseId, 1, (_, n) => n + 1) > 2)
            {
                _Woken.AddOrUpdate(releaseId, 0, (_, n) => n - 1);
                return Task.CompletedTask;
            }

            return Task.Run(async () =>
            {
                try
                {
                    await Conductor.AdvanceAsync(releaseId, _Stop.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                }
                catch (Exception ex)
                {
                    // The release stays where it was and the sweep tries it again.
                    Parts.Logging.Warn(_Header + "release " + releaseId + " could not go on: " + ex);
                }
                finally
                {
                    _Woken.AddOrUpdate(releaseId, 0, (_, n) => n - 1);
                }
            });
        }

        /// <summary>
        /// Wake every release whose time has come.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The work that was started.</returns>
        public async Task<List<Task>> SweepAsync(CancellationToken token = default)
        {
            DateTime now = DateTime.UtcNow;
            List<ReleaseRun> due = await Parts.Database.ReleaseRuns.EnumerateDueAsync(now, 100, token).ConfigureAwait(false);
            due.AddRange((await Parts.Database.ReleaseRuns.EnumerateWaitingAsync(null, 500, token).ConfigureAwait(false)).Where(r => r.State == ReleaseRunStateEnum.WaitingForPerson && r.Stage == ReleaseStageEnum.ApproveVersion && (r.NextCheckUtc == null || r.NextCheckUtc <= now)));
            List<Task> started = due.Select(r => Wake(r.ReleaseId)).ToList();
            if (Interlocked.CompareExchange(ref _Reconciling, 1, 0) == 0) started.Add(ReconcileAsync());
            return started;
        }

        /// <summary>
        /// Wake the release that a mission belongs to, once the mission ended or the gate refused to start it.
        /// </summary>
        /// <param name="mission">A mission that changed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The work that was started.</returns>
        public async Task MissionChangedAsync(Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            if (!ReleaseMissions.Ended(mission) && !(mission.Status == MissionStatusEnum.Pending && Parts.Gate.HasRefusal(mission.Id))) return;
            ReleaseRun? run = await Parts.Database.ReleaseRuns.ReadByMissionAsync(mission.Id, token).ConfigureAwait(false);
            if (run != null && run.State == ReleaseRunStateEnum.Running) await Wake(run.ReleaseId).ConfigureAwait(false);
        }

        /// <summary>
        /// Whether a caller may retry, cancel and change a release: a person who started it, or an administrator.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="run">Release.</param>
        /// <returns>True when they may.</returns>
        public static bool MayManage(AuthContext caller, ReleaseRun run)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(run);
            return CallerKinds.IsPerson(caller) && (caller.IsAdmin || caller.TenantId == run.TenantId && (caller.IsTenantAdmin || caller.UserId != null && caller.UserId == run.UserId));
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _Stop.Cancel();
            _Stop.Dispose();
        }

        #endregion

        #region Private-Methods

        private static void RequirePerson(AuthContext caller, string act)
        {
            if (!CallerKinds.IsPerson(caller)) throw new OrganizationRefusedException("PersonOnly", "Only a person can " + act + ".");
        }

        private static void AddCommand(ReleasePreview preview, ReleaseStageEnum stage, string label, string? command, string version)
        {
            if (!String.IsNullOrWhiteSpace(command)) preview.Commands.Add(new ReleaseCommandPreview { Stage = stage, Label = label, Command = ReleaseCommands.WithVersion(command, version) });
        }

        private static string EmployeeProblem(ReleaseRun run)
        {
            return run.EmployeeId == null ? "No employee holds the Release duty, or several do. Hire one, or name the employee that publishes." : "No other employee holds the Judge duty, so nobody can verify the release.";
        }

        private static string? StartProblem(Vessel vessel, VesselReleaseSettings settings, List<PackageRegistry> registries)
        {
            // A workflow publishes it: the pipeline starts the workflow it names, so it must name one.
            if (vessel.ReleasePublisher != ReleasePublisherEnum.Agent && String.IsNullOrWhiteSpace(vessel.ReleaseWorkflow))
                return "Vessel " + vessel.Name + " is published by a workflow (" + vessel.ReleasePublisher + ") and names none. Set ReleaseWorkflow to the file name of the workflow that publishes, such as release.yml, or set its release publisher to Agent.";
            if (registries.Any(r => r.Kind == RegistryKindEnum.GitHubReleases) && settings.TagPattern != "v{version}" && settings.TagPattern != "{version}") return "A GitHub release needs the tag pattern v{version} or {version}.";
            return null;
        }

        private async Task<Vessel> VesselAsync(AuthContext caller, string vesselId, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrWhiteSpace(vesselId)) throw new ArgumentException("Name the vessel.", nameof(vesselId));
            Vessel? vessel = caller.IsAdmin ? await Parts.Database.Vessels.ReadAsync(vesselId, token).ConfigureAwait(false) : caller.TenantId == null ? null
                : caller.IsTenantAdmin || caller.UserId == null ? await Parts.Database.Vessels.ReadAsync(caller.TenantId, vesselId, token).ConfigureAwait(false) : await Parts.Database.Vessels.ReadAsync(caller.TenantId, caller.UserId, vesselId, token).ConfigureAwait(false);
            return vessel ?? throw new KeyNotFoundException("Vessel " + vesselId + " was not found.");
        }

        private async Task ChooseEmployeesAsync(ReleaseRun run, string? employee, CancellationToken token)
        {
            List<Employee> everybody = (await Parts.Database.Employees.EnumerateAsync(new ScopedEnumerationFilter { TenantId = run.TenantId }, null, token).ConfigureAwait(false)).Where(e => e.Status == EmployeeStatusEnum.Active).ToList();
            if (!String.IsNullOrWhiteSpace(employee))
            {
                Employee named = everybody.FirstOrDefault(e => e.Id == employee.Trim() || String.Equals(e.Name, employee.Trim(), StringComparison.OrdinalIgnoreCase)) ?? throw new ArgumentException("Employee " + employee + " was not found or is not active.", nameof(employee));
                if (!named.Duties.Contains(DutyEnum.Release)) throw new ArgumentException("Employee " + named.Name + " does not hold the Release duty.", nameof(employee));
                run.EmployeeId = named.Id;
            }
            else
            {
                List<Employee> publishers = everybody.Where(e => e.Duties.Contains(DutyEnum.Release)).ToList();
                Employee? chosen = ReleasePipeline.Named(await ReleasePipeline.StageAsync(Parts.Database, ReleaseStageEnum.Publish, token).ConfigureAwait(false), publishers);
                run.EmployeeId = chosen?.Id ?? (publishers.Count == 1 ? publishers[0].Id : null);
            }

            // One the stage names, unless that is the built-in Judge of a pipeline nobody changed. Then one of the organization
            // that publishes, then a shared one, then the built-in Judge. One that only judges comes before one that also does other work.
            List<Employee> judges = everybody.Where(e => e.Duties.Contains(DutyEnum.Judge) && !e.Duties.Contains(DutyEnum.Release) && e.Id != run.EmployeeId).ToList();
            Employee? judge = ReleasePipeline.Named(await ReleasePipeline.StageAsync(Parts.Database, ReleaseStageEnum.Verify, token).ConfigureAwait(false), judges);
            if (judge != null && judge.IsBuiltIn) judge = null;
            string? organization = run.EmployeeId == null ? null : await OrganizationAsync(run.TenantId, run.EmployeeId, token).ConfigureAwait(false);
            HashSet<string> colleagues = new HashSet<string>(StringComparer.Ordinal);
            foreach (Employee own in judges.Where(e => !e.IsBuiltIn && !e.HasOffice))
            {
                if (organization != null && await OrganizationAsync(run.TenantId, own.Id, token).ConfigureAwait(false) == organization) colleagues.Add(own.Id);
            }

            run.VerifierEmployeeId = judge?.Id ?? judges.OrderBy(e => colleagues.Contains(e.Id) ? 0 : e.IsBuiltIn ? 2 : e.Shared ? 1 : 3).ThenBy(e => e.Duties.Count).ThenBy(e => e.Name, StringComparer.Ordinal).FirstOrDefault()?.Id;
        }

        // The executive an employee works under, or blank for one that works under none.
        private async Task<string> OrganizationAsync(string tenantId, string employeeId, CancellationToken token)
        {
            List<Employee> chain = await Parts.Database.Employees.EnumerateChainAsync(tenantId, employeeId, token).ConfigureAwait(false);
            return chain.FirstOrDefault(e => e.ParentEmployeeId == null && e.HasOffice)?.Id ?? "";
        }

        private async Task<ReleaseRun> ManagedAsync(AuthContext caller, string releaseId, string act, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            RequirePerson(caller, act);
            ReleaseRun run = await ReadAsync(caller, releaseId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Release " + releaseId + " was not found, or it has no pipeline.");
            return MayManage(caller, run) ? run : throw new OrganizationRefusedException("Forbidden", "Only the person who started this release or an administrator can " + act + ".");
        }

        private async Task<ReleaseRun> PublishingAsync(AuthContext caller, string releaseId, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ReleaseRun? run = await ReadAsync(caller, releaseId, token).ConfigureAwait(false);
            if (run == null || caller.MissionId == null || caller.MissionId != run.PublishMissionId || caller.EmployeeId != run.EmployeeId || run.Stage != ReleaseStageEnum.Publish || run.State != ReleaseRunStateEnum.Running)
                throw new ReleaseBlockedException(ReleaseConditionEnum.PublishIntent, "Only the Publish mission of a release that is publishing does this.");
            return run;
        }

        private async Task<List<PackageRegistry>> AllRegistriesAsync(ReleaseRun run, CancellationToken token)
        {
            List<PackageRegistry> registries = new List<PackageRegistry>();
            foreach (string id in run.Packages.Select(p => p.RegistryId).Distinct())
                if (await Parts.Database.Registries.ReadAsync(run.TenantId, id, token).ConfigureAwait(false) is PackageRegistry registry) registries.Add(registry);
            return registries;
        }

        private async Task EndOpenWorkAsync(ReleaseRun run, List<PublishIntent> intents, string reason, CancellationToken token)
        {
            foreach (string? mission in new[] { run.PrepareMissionId, run.VerifyMissionId, run.PublishMissionId })
            {
                try
                {
                    await Parts.Missions.StopAsync(mission, token).ConfigureAwait(false);
                }
                catch (InvalidOperationException ex) when (run.HarborId != null && !Parts.Hosts.Connected().Contains(run.HarborId))
                {
                    // Nobody can stop an agent on a Harbor that is gone. It can push nothing any more, because its release ended.
                    Parts.Logging.Warn(_Header + "mission " + mission + " of release " + run.ReleaseId + " was not stopped: " + ex.Message);
                }
            }

            foreach (ReleaseApproval card in (await Parts.Database.ReleaseApprovals.EnumerateByReleaseAsync(run.ReleaseId, token).ConfigureAwait(false)).Where(a => a.State == ReleaseApprovalStateEnum.Open))
                await Parts.Approvals.TryCloseAsync(card, ReleaseApprovalStateEnum.Closed, null, null, null, reason, token).ConfigureAwait(false);
            foreach (PublishIntent intent in intents.Where(i => i.State == PublishIntentStateEnum.Intent))
            {
                PackageRegistry? registry = await Parts.Database.Registries.ReadAsync(run.TenantId, intent.RegistryId, token).ConfigureAwait(false);
                await Parts.Intents.TryAbandonAsync(intent, registry ?? new PackageRegistry { Id = intent.RegistryId, Name = intent.RegistryId }, reason, token).ConfigureAwait(false);
            }
        }

        private async Task SetStatusAsync(ReleaseRun run, ReleaseStatusEnum status, CancellationToken token)
        {
            Release? release = await Parts.Database.Releases.ReadAsync(run.ReleaseId, null, token).ConfigureAwait(false);
            if (release == null) return;
            release.Status = status;
            release.LastUpdateUtc = DateTime.UtcNow;
            await Parts.Database.Releases.UpdateAsync(release, token).ConfigureAwait(false);
        }

        private async Task<ReleaseApproval> AnswerVersionAsync(AuthContext caller, ReleaseApproval card, ReleaseRun run, ReleaseAnswerRequest answer, CancellationToken token)
        {
            if (!answer.Approve)
            {
                if (!await Parts.Approvals.TryCloseAsync(card, ReleaseApprovalStateEnum.Rejected, caller, null, answer.Comment, "The release was rejected.", token).ConfigureAwait(false)) throw new OrganizationRefusedException("Conflict", "This was answered already.");
                // The answer is stored and cannot be given again, so a caller that leaves does not keep the release waiting for it.
                token = CancellationToken.None;
                await Conductor.EndAsync(run, ReleaseRunStateEnum.Cancelled, "A person rejected the release." + (String.IsNullOrWhiteSpace(answer.Comment) ? "" : " " + answer.Comment.Trim()), token).ConfigureAwait(false);
                await SetStatusAsync(run, ReleaseStatusEnum.Failed, token).ConfigureAwait(false);
                return card;
            }

            string version = String.IsNullOrWhiteSpace(answer.Version) ? card.ProposedVersion ?? "" : answer.Version;
            string? problem = ReleaseConductor.VersionProblem(run, version);
            if (problem != null) throw new ArgumentException(problem, nameof(answer));
            version = ReleaseConductor.Canonical(version);
            foreach (PackageRegistry registry in await Parts.Proposer.RegistriesAsync(run.TenantId, run.VesselId, token).ConfigureAwait(false)) RegistryKindRules.NormalizeVersion(registry.Kind, version);
            if (!await Conductor.RefreshApprovalAsync(run, token).ConfigureAwait(false)) throw new ReleaseStaleException("More changes landed since this was asked. Look at the new question.", run.ApprovalId);

            Vessel vessel = await Parts.Database.Vessels.ReadAsync(run.TenantId, run.VesselId, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("The vessel is gone.");
            string tag = ReleaseProposer.TagOf(await Parts.Proposer.SettingsAsync(vessel, null, null, token).ConfigureAwait(false), version);
            ReleaseRepository repository = await Parts.Git.ReopenAsync(vessel, run.HarborId, run.TenantId, token).ConfigureAwait(false) ?? throw new InvalidOperationException("The clone of " + vessel.Name + " is gone.");
            if (!await Parts.Git.IsTagNameAsync(repository, tag, token).ConfigureAwait(false)) throw new ArgumentException(tag + " cannot be a tag.", nameof(answer));
            if (await Parts.Git.RemoteTagAsync(repository, tag, token).ConfigureAwait(false) != null) throw new ArgumentException("The tag " + tag + " exists already. Choose another version.", nameof(answer));
            if (!await Parts.Approvals.TryCloseAsync(card, ReleaseApprovalStateEnum.Approved, caller, version, answer.Comment, "Version " + version + " was approved.", token).ConfigureAwait(false)) throw new OrganizationRefusedException("Conflict", "This was answered already.");
            await Conductor.ApproveWithAsync(run, card, CancellationToken.None).ConfigureAwait(false);
            _ = Wake(run.ReleaseId);
            return card;
        }

        // Once at a time and beside the releases, because a Harbor or a registry can take long to answer.
        private async Task ReconcileAsync()
        {
            try
            {
                await Conductor.LostPushes.ReconcileAsync(Conductor, _Stop.Token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is OperationCanceledException || ex is InvalidOperationException || ex is System.Data.Common.DbException || ex is ObjectDisposedException)
            {
                if (!(ex is OperationCanceledException)) Parts.Logging.Warn("[ReleasePipelineService] lost pushes were not looked at: " + ex.Message);
            }
            finally
            {
                Interlocked.Exchange(ref _Reconciling, 0);
            }
        }

        private async Task<ReleaseApproval> AnswerLostPushAsync(AuthContext caller, ReleaseApproval card, ReleaseRun run, ReleaseAnswerRequest answer, CancellationToken token)
        {
            if (!answer.Approve) throw new OrganizationRefusedException("Conflict", "Armada waits for the Harbor as long as this is open, so there is nothing to reject. Snooze it to see it later.");
            if (String.IsNullOrWhiteSpace(answer.Comment)) throw new ArgumentException("Say why the push is lost.", nameof(answer));
            string reason = answer.Comment.Trim();
            if (await Conductor.LostPushes.WhyAsync(run, token).ConfigureAwait(false) == null)
            {
                await Parts.Approvals.TryCloseAsync(card, ReleaseApprovalStateEnum.Closed, null, null, null, "The question about the lost push is not needed any more.", token).ConfigureAwait(false);
                _ = Wake(run.ReleaseId);
                throw new OrganizationRefusedException("Conflict", "Armada can ask about this push again and does so now, so it is not declared lost.");
            }

            // From the first push that is declared lost on, the release has to end, also when the caller leaves.
            List<string> lost = await Conductor.LostPushes.DeclareAsync(run, reason, CancellationToken.None).ConfigureAwait(false);
            if (lost.Count == 0)
            {
                if (!await Parts.Approvals.TryCloseAsync(card, ReleaseApprovalStateEnum.Closed, null, null, null, "The registry holds the version, so the push is not lost and the release goes on.", CancellationToken.None).ConfigureAwait(false)) throw new OrganizationRefusedException("Conflict", "This was answered already.");
                if (run.State != ReleaseRunStateEnum.Running) Conductor.Enter(run, ReleaseStageEnum.Publish);
                run.NextCheckUtc = null;
                await Conductor.SaveAsync(run, "The registry holds the version, so the release goes on.", CancellationToken.None).ConfigureAwait(false);
                _ = Wake(run.ReleaseId);
                return card;
            }

            string message = "A person declared the push of " + String.Join(", ", lost) + " lost: " + reason;
            if (!await Parts.Approvals.TryCloseAsync(card, ReleaseApprovalStateEnum.Approved, caller, null, reason, message, CancellationToken.None).ConfigureAwait(false)) throw new OrganizationRefusedException("Conflict", "This was answered already.");
            await EndOpenWorkAsync(run, await Parts.Database.PublishIntents.EnumerateByReleaseAsync(run.ReleaseId, CancellationToken.None).ConfigureAwait(false), "The push was declared lost.", CancellationToken.None).ConfigureAwait(false);
            await Conductor.EndAsync(run, ReleaseRunStateEnum.Failed, message + (message.EndsWith('.') ? "" : ".") + " The version may be published, so it is not pushed again. Cancel this release to release another version, or retry it to ask the registry once more.", CancellationToken.None).ConfigureAwait(false);
            await SetStatusAsync(run, ReleaseStatusEnum.Failed, CancellationToken.None).ConfigureAwait(false);
            return card;
        }

        private async Task<ReleaseApproval> AnswerWithdrawalAsync(AuthContext caller, ReleaseApproval card, ReleaseRun run, ReleaseAnswerRequest answer, CancellationToken token)
        {
            if (!answer.Approve)
            {
                if (!await Parts.Approvals.TryCloseAsync(card, ReleaseApprovalStateEnum.Rejected, caller, null, answer.Comment, "The release stays published.", token).ConfigureAwait(false)) throw new OrganizationRefusedException("Conflict", "This was answered already.");
                return card;
            }

            List<string> done;
            try
            {
                done = await Parts.Publisher.WithdrawAsync(run, await AllRegistriesAsync(run, token).ConfigureAwait(false), token).ConfigureAwait(false);
            }
            catch (ReleaseStoppedException ex)
            {
                // The card stays open, so the person can approve it again when the cause is gone. Every withdrawal can run twice.
                throw new ReleaseBlockedException(ex.Condition ?? ReleaseConditionEnum.RegistryUsable, ex.Message);
            }

            string message = "Withdrawn. " + String.Join(" ", done);
            if (!await Parts.Approvals.TryCloseAsync(card, ReleaseApprovalStateEnum.Approved, caller, null, answer.Comment, message, token).ConfigureAwait(false)) throw new OrganizationRefusedException("Conflict", "This was answered already.");
            await SetStatusAsync(run, ReleaseStatusEnum.RolledBack, token).ConfigureAwait(false);
            if (run.State == ReleaseRunStateEnum.Completed) await Conductor.SaveAsync(run, message, token).ConfigureAwait(false);
            else await Conductor.EndAsync(run, ReleaseRunStateEnum.Cancelled, message, token).ConfigureAwait(false);
            return card;
        }

        #endregion
    }
}
