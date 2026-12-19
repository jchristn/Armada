namespace Armada.Core.Services
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using SyslogLogging;

    /// <summary>
    /// Creates, updates, executes, verifies, and rolls back first-class deployments.
    /// </summary>
    public class DeploymentService
    {
        /// <summary>
        /// Optional callback invoked whenever a deployment changes.
        /// </summary>
        public Action<Deployment>? OnDeploymentChanged { get; set; }

        /// <summary>
        /// The outbound URL guard, or null. On a hosted Admiral (2.0.0) health checks and verification requests are sent
        /// only to addresses the guard allows (never loopback, private, link-local or other internal addresses), through
        /// its transport; a refused URL is recorded as a failed check run.
        /// </summary>
        public OutboundUrlGuard? OutboundGuard
        {
            get { return _Probes.OutboundGuard; }
            set { _Probes.OutboundGuard = value; }
        }

        private readonly string _Header = "[DeploymentService] ";
        private readonly DatabaseDriver _Database;
        private readonly WorkflowProfileService _WorkflowProfiles;
        private readonly DeploymentEnvironmentService _Environments;
        private readonly CheckRunService _CheckRuns;
        private readonly DeploymentProbeRunner _Probes;
        private readonly LoggingModule _Logging;
        // The deployments this process deploys, verifies, rolls back or monitors now. One thing at a time happens to each.
        private readonly ConcurrentDictionary<string, byte> _Acting = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);

        /// <summary>
        /// Instantiate.
        /// </summary>
        public DeploymentService(
            DatabaseDriver database,
            WorkflowProfileService workflowProfiles,
            DeploymentEnvironmentService environments,
            CheckRunService checkRuns,
            LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _WorkflowProfiles = workflowProfiles ?? throw new ArgumentNullException(nameof(workflowProfiles));
            _Environments = environments ?? throw new ArgumentNullException(nameof(environments));
            _CheckRuns = checkRuns ?? throw new ArgumentNullException(nameof(checkRuns));
            _Probes = new DeploymentProbeRunner(_CheckRuns);
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        /// <summary>
        /// Enumerate deployments within the caller scope.
        /// </summary>
        public async Task<EnumerationResult<Deployment>> EnumerateAsync(
            AuthContext auth,
            DeploymentQuery query,
            CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));

            DeploymentQuery scopedQuery = query ?? new DeploymentQuery();
            ApplyScope(auth, scopedQuery);
            return await _Database.Deployments.EnumerateAsync(scopedQuery, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Read one deployment within the caller scope.
        /// </summary>
        public async Task<Deployment?> ReadAsync(AuthContext auth, string id, CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));

            return await _Database.Deployments.ReadAsync(id, BuildScopeQuery(auth), token).ConfigureAwait(false);
        }

        /// <summary>
        /// Create a deployment and execute it immediately when approval is not required.
        /// </summary>
        public async Task<Deployment> CreateAsync(
            AuthContext auth,
            DeploymentUpsertRequest request,
            CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (request == null) throw new ArgumentNullException(nameof(request));
            CollectionBounds.Validate(request);

            ResolvedDeploymentDraft draft = await ResolveDraftAsync(auth, null, request, token).ConfigureAwait(false);
            bool autoExecute = request.AutoExecute ?? true;
            Deployment deployment = new Deployment
            {
                TenantId = draft.Vessel.TenantId,
                UserId = auth.UserId,
                VesselId = draft.Vessel.Id,
                WorkflowProfileId = draft.WorkflowProfile?.Id,
                EnvironmentId = draft.Environment.Id,
                EnvironmentName = draft.Environment.Name,
                ReleaseId = draft.Release?.Id,
                MissionId = draft.Mission?.Id,
                VoyageId = draft.Voyage?.Id,
                Title = draft.Title,
                SourceRef = draft.SourceRef,
                Summary = draft.Summary,
                Notes = draft.Notes,
                // One that does not start now waits for somebody to start it: nothing would ever run a Running one.
                Status = draft.ApprovalRequired || !autoExecute ? DeploymentStatusEnum.PendingApproval : DeploymentStatusEnum.Running,
                VerificationStatus = DeploymentVerificationStatusEnum.NotRun,
                ApprovalRequired = draft.ApprovalRequired,
                CreatedUtc = DateTime.UtcNow,
                LastUpdateUtc = DateTime.UtcNow
            };

            deployment = await ActAsync(deployment.Id, async () =>
            {
                Deployment created = await _Database.Deployments.CreateAsync(deployment, token).ConfigureAwait(false);
                EmitChanged(created);
                return created.Status == DeploymentStatusEnum.Running
                    ? await ExecuteAsync(auth, created, draft.WorkflowProfile, draft.Environment, token).ConfigureAwait(false)
                    : created;
            }).ConfigureAwait(false);

            _Logging.Info(_Header + "created deployment " + deployment.Id + " for vessel " + deployment.VesselId);
            return deployment;
        }

        /// <summary>
        /// Update deployment metadata.
        /// </summary>
        public async Task<Deployment> UpdateAsync(
            AuthContext auth,
            string id,
            DeploymentUpsertRequest request,
            CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));
            if (request == null) throw new ArgumentNullException(nameof(request));
            CollectionBounds.Validate(request);

            return await HoldAsync(id, () => UpdateCoreAsync(auth, id, request, token)).ConfigureAwait(false);
        }

        private async Task<Deployment> UpdateCoreAsync(AuthContext auth, string id, DeploymentUpsertRequest request, CancellationToken token)
        {
            Deployment existing = await ReadAsync(auth, id, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Deployment not found.");

            if (existing.Status == DeploymentStatusEnum.Running || existing.Status == DeploymentStatusEnum.RollingBack)
                throw new InvalidOperationException("Deployments cannot be edited while they are executing.");

            ResolvedDeploymentDraft draft = await ResolveDraftAsync(auth, existing, request, token).ConfigureAwait(false);
            existing.VesselId = draft.Vessel.Id;
            existing.WorkflowProfileId = draft.WorkflowProfile?.Id;
            existing.EnvironmentId = draft.Environment.Id;
            existing.EnvironmentName = draft.Environment.Name;
            existing.ReleaseId = draft.Release?.Id;
            existing.MissionId = draft.Mission?.Id;
            existing.VoyageId = draft.Voyage?.Id;
            existing.Title = draft.Title;
            existing.SourceRef = draft.SourceRef;
            existing.Summary = draft.Summary;
            existing.Notes = draft.Notes;
            existing.ApprovalRequired = draft.ApprovalRequired;
            existing.LastUpdateUtc = DateTime.UtcNow;

            existing = await _Database.Deployments.UpdateAsync(existing, token).ConfigureAwait(false);
            EmitChanged(existing);
            return existing;
        }

        /// <summary>
        /// Approve and execute a pending deployment.
        /// </summary>
        public async Task<Deployment> ApproveAsync(
            AuthContext auth,
            string id,
            string? comment = null,
            CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));

            return await ActAsync(id, () => ApproveCoreAsync(auth, id, comment, token)).ConfigureAwait(false);
        }

        private async Task<Deployment> ApproveCoreAsync(AuthContext auth, string id, string? comment, CancellationToken token)
        {
            Deployment deployment = await ReadAsync(auth, id, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Deployment not found.");
            if (deployment.Status != DeploymentStatusEnum.PendingApproval)
                throw new InvalidOperationException("Only pending deployments can be approved.");

            if (String.IsNullOrWhiteSpace(deployment.VesselId) || String.IsNullOrWhiteSpace(deployment.EnvironmentId))
                throw new InvalidOperationException("Deployment is missing required vessel or environment links.");

            Vessel vessel = await ReadAccessibleVesselAsync(auth, deployment.VesselId, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Vessel not found or not accessible.");
            DeploymentEnvironment environment = await _Environments.ReadAsync(auth, deployment.EnvironmentId, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Environment not found or not accessible.");
            WorkflowProfile? profile = await _WorkflowProfiles.ResolveForVesselAsync(auth, vessel, deployment.WorkflowProfileId, token).ConfigureAwait(false);

            deployment.ApprovedByUserId = auth.UserId;
            deployment.ApprovedUtc = DateTime.UtcNow;
            deployment.ApprovalComment = Normalize(comment);
            deployment.Status = DeploymentStatusEnum.Running;
            deployment.LastUpdateUtc = DateTime.UtcNow;
            deployment = await _Database.Deployments.UpdateAsync(deployment, token).ConfigureAwait(false);
            EmitChanged(deployment);

            return await ExecuteAsync(auth, deployment, profile, environment, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Deny a pending deployment.
        /// </summary>
        public async Task<Deployment> DenyAsync(
            AuthContext auth,
            string id,
            string? comment = null,
            CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));

            return await ActAsync(id, () => DenyCoreAsync(auth, id, comment, token)).ConfigureAwait(false);
        }

        private async Task<Deployment> DenyCoreAsync(AuthContext auth, string id, string? comment, CancellationToken token)
        {
            Deployment deployment = await ReadAsync(auth, id, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Deployment not found.");
            if (deployment.Status != DeploymentStatusEnum.PendingApproval)
                throw new InvalidOperationException("Only pending deployments can be denied.");

            deployment.ApprovedByUserId = auth.UserId;
            deployment.ApprovedUtc = DateTime.UtcNow;
            deployment.ApprovalComment = Normalize(comment);
            deployment.Status = DeploymentStatusEnum.Denied;
            deployment.CompletedUtc = DateTime.UtcNow;
            deployment.LastUpdateUtc = DateTime.UtcNow;
            deployment = await _Database.Deployments.UpdateAsync(deployment, token).ConfigureAwait(false);
            EmitChanged(deployment);
            return deployment;
        }

        /// <summary>
        /// Re-run post-deploy verification for an existing deployment.
        /// </summary>
        public async Task<Deployment> VerifyAsync(
            AuthContext auth,
            string id,
            CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));

            return await ActAsync(id, () => VerifyCoreAsync(auth, id, token)).ConfigureAwait(false);
        }

        private async Task<Deployment> VerifyCoreAsync(AuthContext auth, string id, CancellationToken token)
        {
            Deployment deployment = await ReadAsync(auth, id, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Deployment not found.");
            if (String.IsNullOrWhiteSpace(deployment.VesselId) || String.IsNullOrWhiteSpace(deployment.EnvironmentId))
                throw new InvalidOperationException("Deployment is missing required vessel or environment links.");

            Vessel vessel = await ReadAccessibleVesselAsync(auth, deployment.VesselId, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Vessel not found or not accessible.");
            DeploymentEnvironment environment = await _Environments.ReadAsync(auth, deployment.EnvironmentId, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Environment not found or not accessible.");
            WorkflowProfile? profile = await _WorkflowProfiles.ResolveForVesselAsync(auth, vessel, deployment.WorkflowProfileId, token).ConfigureAwait(false);
            await RequireDeployedAsync(deployment, token).ConfigureAwait(false);

            deployment.VerificationStatus = DeploymentVerificationStatusEnum.Running;
            deployment.LastUpdateUtc = DateTime.UtcNow;
            deployment = await _Database.Deployments.UpdateAsync(deployment, token).ConfigureAwait(false);
            EmitChanged(deployment);

            return await RunPostDeployVerificationAsync(auth, deployment, profile, environment, token).ConfigureAwait(false);
        }

        // A verification that passes ends as Succeeded, so there must be a deploy that worked to verify.
        private async Task RequireDeployedAsync(Deployment deployment, CancellationToken token)
        {
            if (DeploymentActs.CanVerify(deployment.Status)) return;
            if (deployment.Status == DeploymentStatusEnum.Failed && deployment.DeployCheckRunId != null && deployment.RollbackCheckRunId == null)
            {
                // The deploy worked and its verification was cut off.
                CheckRun? deploy = await _Database.CheckRuns.ReadAsync(deployment.DeployCheckRunId, null, token).ConfigureAwait(false);
                if (deploy?.Status == CheckRunStatusEnum.Passed) return;
            }

            throw new InvalidOperationException("There is no finished deploy to verify (status " + deployment.Status + ").");
        }

        /// <summary>
        /// Execute a rollback for an existing deployment.
        /// </summary>
        public async Task<Deployment> RollbackAsync(
            AuthContext auth,
            string id,
            CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));

            return await ActAsync(id, () => RollbackCoreAsync(auth, id, token)).ConfigureAwait(false);
        }

        private async Task<Deployment> RollbackCoreAsync(AuthContext auth, string id, CancellationToken token)
        {
            Deployment deployment = await ReadAsync(auth, id, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Deployment not found.");
            if (!DeploymentActs.CanRollBack(deployment.Status))
                throw new InvalidOperationException("There is no deploy to roll back (status " + deployment.Status + ").");
            if (String.IsNullOrWhiteSpace(deployment.VesselId) || String.IsNullOrWhiteSpace(deployment.EnvironmentName))
                throw new InvalidOperationException("Deployment is missing required vessel or environment links.");

            Vessel vessel = await ReadAccessibleVesselAsync(auth, deployment.VesselId, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Vessel not found or not accessible.");
            WorkflowProfile? profile = await _WorkflowProfiles.ResolveForVesselAsync(auth, vessel, deployment.WorkflowProfileId, token).ConfigureAwait(false);
            if (profile == null)
                throw new InvalidOperationException("No active workflow profile could be resolved for rollback.");

            if (String.IsNullOrWhiteSpace(_WorkflowProfiles.ResolveCommand(profile, CheckRunTypeEnum.Rollback, deployment.EnvironmentName)))
                throw new InvalidOperationException("No rollback command is configured for environment " + deployment.EnvironmentName + ".");

            deployment.Status = DeploymentStatusEnum.RollingBack;
            deployment.LastUpdateUtc = DateTime.UtcNow;
            deployment = await _Database.Deployments.UpdateAsync(deployment, token).ConfigureAwait(false);
            EmitChanged(deployment);

            CheckRun rollbackRun = await _CheckRuns.RunAsync(auth, new CheckRunRequest
            {
                VesselId = vessel.Id,
                WorkflowProfileId = profile.Id,
                MissionId = deployment.MissionId,
                VoyageId = deployment.VoyageId,
                DeploymentId = deployment.Id,
                Type = CheckRunTypeEnum.Rollback,
                EnvironmentName = deployment.EnvironmentName,
                Label = "Rollback " + deployment.EnvironmentName
            }, token).ConfigureAwait(false);
            DeploymentProbeRunner.Link(deployment, rollbackRun.Id);
            deployment.RollbackCheckRunId = rollbackRun.Id;

            if (rollbackRun.Status != CheckRunStatusEnum.Passed)
            {
                deployment.Status = DeploymentStatusEnum.Failed;
                deployment.Summary = rollbackRun.Summary ?? "Rollback failed.";
                deployment.CompletedUtc = DateTime.UtcNow;
                deployment.LastUpdateUtc = DateTime.UtcNow;
                deployment.RequestHistorySummary = await BuildRequestHistorySummaryAsync(auth, deployment.CreatedUtc, deployment.CompletedUtc.Value, token).ConfigureAwait(false);
                deployment = await _Database.Deployments.UpdateAsync(deployment, token).ConfigureAwait(false);
                EmitChanged(deployment);
                return deployment;
            }

            string? rollbackVerificationCommand = _WorkflowProfiles.ResolveCommand(profile, CheckRunTypeEnum.RollbackVerification, deployment.EnvironmentName);
            if (!String.IsNullOrWhiteSpace(rollbackVerificationCommand))
            {
                CheckRun verificationRun = await _CheckRuns.RunAsync(auth, new CheckRunRequest
                {
                    VesselId = vessel.Id,
                    WorkflowProfileId = profile.Id,
                    MissionId = deployment.MissionId,
                    VoyageId = deployment.VoyageId,
                    DeploymentId = deployment.Id,
                    Type = CheckRunTypeEnum.RollbackVerification,
                    EnvironmentName = deployment.EnvironmentName,
                    Label = "Rollback Verify " + deployment.EnvironmentName
                }, token).ConfigureAwait(false);
                DeploymentProbeRunner.Link(deployment, verificationRun.Id);
                deployment.RollbackVerificationCheckRunId = verificationRun.Id;
                if (verificationRun.Status != CheckRunStatusEnum.Passed)
                {
                    deployment.Status = DeploymentStatusEnum.Failed;
                    deployment.VerificationStatus = DeploymentVerificationStatusEnum.Failed;
                    deployment.Summary = verificationRun.Summary ?? "Rollback verification failed.";
                    deployment.CompletedUtc = DateTime.UtcNow;
                    deployment.LastUpdateUtc = DateTime.UtcNow;
                    deployment.RequestHistorySummary = await BuildRequestHistorySummaryAsync(auth, deployment.CreatedUtc, deployment.CompletedUtc.Value, token).ConfigureAwait(false);
                    deployment = await _Database.Deployments.UpdateAsync(deployment, token).ConfigureAwait(false);
                    EmitChanged(deployment);
                    return deployment;
                }
            }

            deployment.Status = DeploymentStatusEnum.RolledBack;
            deployment.VerificationStatus = deployment.RollbackVerificationCheckRunId != null
                ? DeploymentVerificationStatusEnum.Passed
                : deployment.VerificationStatus;
            deployment.RolledBackUtc = DateTime.UtcNow;
            deployment.CompletedUtc = DateTime.UtcNow;
            deployment.LastUpdateUtc = DateTime.UtcNow;
            deployment.Summary = "Rollback completed successfully.";
            deployment.RequestHistorySummary = await BuildRequestHistorySummaryAsync(auth, deployment.CreatedUtc, deployment.CompletedUtc.Value, token).ConfigureAwait(false);
            deployment = await _Database.Deployments.UpdateAsync(deployment, token).ConfigureAwait(false);
            EmitChanged(deployment);
            return deployment;
        }

        /// <summary>
        /// Delete one deployment.
        /// </summary>
        public async Task DeleteAsync(AuthContext auth, string id, CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));

            await HoldAsync(id, async () =>
            {
                Deployment? existing = await ReadAsync(auth, id, token).ConfigureAwait(false);
                if (existing == null)
                    throw new KeyNotFoundException("Deployment not found.");

                await _Database.Deployments.DeleteAsync(id, BuildScopeQuery(auth), token).ConfigureAwait(false);
                _Logging.Info(_Header + "deleted deployment " + id);
                return existing;
            }).ConfigureAwait(false);
        }

        /// <summary>
        /// Append existing check runs to a deployment when external systems provide additional evidence.
        /// </summary>
        public async Task<Deployment> LinkCheckRunsAsync(
            AuthContext auth,
            string deploymentId,
            IEnumerable<string> checkRunIds,
            CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (String.IsNullOrWhiteSpace(deploymentId)) throw new ArgumentNullException(nameof(deploymentId));
            if (checkRunIds == null) throw new ArgumentNullException(nameof(checkRunIds));

            return await HoldAsync(deploymentId, () => LinkCoreAsync(auth, deploymentId, checkRunIds, token)).ConfigureAwait(false);
        }

        private async Task<Deployment> LinkCoreAsync(AuthContext auth, string deploymentId, IEnumerable<string> checkRunIds, CancellationToken token)
        {
            Deployment deployment = await ReadAsync(auth, deploymentId, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Deployment not found.");

            bool changed = false;
            foreach (string checkRunId in checkRunIds)
            {
                string? normalized = Normalize(checkRunId);
                if (String.IsNullOrWhiteSpace(normalized))
                    continue;

                DeploymentProbeRunner.Link(deployment, normalized);
                changed = true;
            }

            if (!changed)
                return deployment;

            deployment.LastUpdateUtc = DateTime.UtcNow;
            deployment = await _Database.Deployments.UpdateAsync(deployment, token).ConfigureAwait(false);
            EmitChanged(deployment);
            return deployment;
        }

        // Two approvals at once would deploy twice, and a rollback during a deploy would race it on the same environment, so the
        // second is refused. What ends in an exception or a cancel ends Failed, since nothing else would end it.
        private async Task<Deployment> ActAsync(string id, Func<Task<Deployment>> act)
        {
            return await HoldAsync(id, async () =>
            {
                try
                {
                    return await act().ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    try
                    {
                        await FailInterruptedAsync(id, ex is OperationCanceledException ? "The call was cancelled while this ran." : ex.Message, CancellationToken.None).ConfigureAwait(false);
                    }
                    catch (Exception failed)
                    {
                        _Logging.Warn(_Header + "could not store that deployment " + id + " failed: " + failed.Message);
                    }

                    throw;
                }
            }).ConfigureAwait(false);
        }

        // An edit, a link or a delete writes the whole row, so it too waits its turn: it would undo what a running act stored.
        private async Task<Deployment> HoldAsync(string id, Func<Task<Deployment>> act)
        {
            if (!_Acting.TryAdd(id, 0)) throw new InvalidOperationException("Deployment " + id + " is being worked on. Wait until that ends.");
            try
            {
                return await act().ConfigureAwait(false);
            }
            finally
            {
                _Acting.TryRemove(id, out _);
            }
        }

        private async Task<bool> FailInterruptedAsync(string id, string reason, CancellationToken token)
        {
            Deployment? deployment = await _Database.Deployments.ReadAsync(id, null, token).ConfigureAwait(false);
            if (deployment == null) return false;
            bool executing = deployment.Status == DeploymentStatusEnum.Running || deployment.Status == DeploymentStatusEnum.RollingBack;
            if (!executing && deployment.VerificationStatus != DeploymentVerificationStatusEnum.Running) return false;
            if (deployment.VerificationStatus == DeploymentVerificationStatusEnum.Running) deployment.VerificationStatus = DeploymentVerificationStatusEnum.NotRun;
            // The deploy check is stored only when the deploy worked, so what was cut off is its verification.
            bool deployed = deployment.Status == DeploymentStatusEnum.Running && deployment.DeployCheckRunId != null;
            string what = !executing || deployed ? "The verification" : deployment.Status == DeploymentStatusEnum.RollingBack ? "The rollback" : "The deployment";
            deployment.Summary = what + " did not finish. " + reason + (executing && !deployed ? " Check the environment before you go on." : " Verify again.");
            if (executing)
            {
                deployment.Status = deployed ? DeploymentStatusEnum.VerificationFailed : DeploymentStatusEnum.Failed;
                deployment.CompletedUtc = DateTime.UtcNow;
            }

            deployment.LastUpdateUtc = DateTime.UtcNow;
            deployment = await _Database.Deployments.UpdateAsync(deployment, token).ConfigureAwait(false);
            EmitChanged(deployment);
            return true;
        }

        // Deployments that say they run, or are verified, and that no call of this process works on: the Admiral that ran them stopped.
        private async Task FailAbandonedAsync(CancellationToken token)
        {
            DeploymentQuery[] unfinished = new[]
            {
                new DeploymentQuery { Status = DeploymentStatusEnum.Running },
                new DeploymentQuery { Status = DeploymentStatusEnum.RollingBack },
                new DeploymentQuery { VerificationStatus = DeploymentVerificationStatusEnum.Running }
            };
            foreach (DeploymentQuery query in unfinished)
            {
                foreach (Deployment open in await _Database.Deployments.EnumerateAllAsync(query, token).ConfigureAwait(false))
                {
                    if (!_Acting.TryAdd(open.Id, 0)) continue;
                    try
                    {
                        if (await FailInterruptedAsync(open.Id, "Armada stopped while it ran.", token).ConfigureAwait(false))
                            _Logging.Warn(_Header + "deployment " + open.Id + " was cut off by a stop of the Admiral");
                    }
                    finally
                    {
                        _Acting.TryRemove(open.Id, out _);
                    }
                }
            }
        }

        private async Task<Deployment> ExecuteAsync(
            AuthContext auth,
            Deployment deployment,
            WorkflowProfile? profile,
            DeploymentEnvironment environment,
            CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(deployment.VesselId))
                throw new InvalidOperationException("Deployment is missing a vessel link.");

            Vessel vessel = await ReadAccessibleVesselAsync(auth, deployment.VesselId, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Vessel not found or not accessible.");
            WorkflowProfile? resolvedProfile = profile ?? await _WorkflowProfiles.ResolveForVesselAsync(auth, vessel, deployment.WorkflowProfileId, token).ConfigureAwait(false);
            if (resolvedProfile == null)
                throw new InvalidOperationException("No active workflow profile could be resolved for this deployment.");
            if (String.IsNullOrWhiteSpace(_WorkflowProfiles.ResolveCommand(resolvedProfile, CheckRunTypeEnum.Deploy, environment.Name)))
                throw new InvalidOperationException("No deploy command is configured for environment " + environment.Name + ".");

            deployment.WorkflowProfileId = resolvedProfile.Id;
            deployment.EnvironmentId = environment.Id;
            deployment.EnvironmentName = environment.Name;
            deployment.Status = DeploymentStatusEnum.Running;
            deployment.VerificationStatus = DeploymentVerificationStatusEnum.NotRun;
            deployment.StartedUtc = deployment.StartedUtc ?? DateTime.UtcNow;
            deployment.CompletedUtc = null;
            deployment.LastUpdateUtc = DateTime.UtcNow;
            deployment = await _Database.Deployments.UpdateAsync(deployment, token).ConfigureAwait(false);
            EmitChanged(deployment);

            CheckRun deployRun = await _CheckRuns.RunAsync(auth, new CheckRunRequest
            {
                VesselId = vessel.Id,
                WorkflowProfileId = resolvedProfile.Id,
                MissionId = deployment.MissionId,
                VoyageId = deployment.VoyageId,
                DeploymentId = deployment.Id,
                Type = CheckRunTypeEnum.Deploy,
                EnvironmentName = environment.Name,
                Label = "Deploy " + environment.Name,
                BranchName = deployment.SourceRef
            }, token).ConfigureAwait(false);
            DeploymentProbeRunner.Link(deployment, deployRun.Id);
            deployment.DeployCheckRunId = deployRun.Id;

            if (deployRun.Status != CheckRunStatusEnum.Passed)
            {
                deployment.Status = DeploymentStatusEnum.Failed;
                deployment.Summary = deployRun.Summary ?? "Deployment failed.";
                deployment.CompletedUtc = DateTime.UtcNow;
                deployment.LastUpdateUtc = DateTime.UtcNow;
                deployment.RequestHistorySummary = await BuildRequestHistorySummaryAsync(auth, deployment.StartedUtc ?? deployment.CreatedUtc, deployment.CompletedUtc.Value, token).ConfigureAwait(false);
                deployment = await _Database.Deployments.UpdateAsync(deployment, token).ConfigureAwait(false);
                EmitChanged(deployment);
                return deployment;
            }

            // Stored before the verification, which may be cut off: the deploy itself is done.
            deployment.Summary = deployRun.Summary ?? "Deployment command completed.";
            deployment = await _Database.Deployments.UpdateAsync(deployment, token).ConfigureAwait(false);
            return await RunPostDeployVerificationAsync(auth, deployment, resolvedProfile, environment, token).ConfigureAwait(false);
        }

        private async Task<Deployment> RunPostDeployVerificationAsync(
            AuthContext auth,
            Deployment deployment,
            WorkflowProfile? profile,
            DeploymentEnvironment environment,
            CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(deployment.VesselId))
                throw new InvalidOperationException("Deployment is missing a vessel link.");

            Vessel vessel = await ReadAccessibleVesselAsync(auth, deployment.VesselId, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Vessel not found or not accessible.");
            WorkflowProfile? resolvedProfile = profile ?? await _WorkflowProfiles.ResolveForVesselAsync(auth, vessel, deployment.WorkflowProfileId, token).ConfigureAwait(false);

            List<CheckRun> verificationRuns = new List<CheckRun>();
            bool anyVerificationConfigured = false;

            string? smokeCommand = resolvedProfile != null
                ? _WorkflowProfiles.ResolveCommand(resolvedProfile, CheckRunTypeEnum.SmokeTest, environment.Name)
                : null;
            if (!String.IsNullOrWhiteSpace(smokeCommand))
            {
                anyVerificationConfigured = true;
                CheckRun smokeRun = await _CheckRuns.RunAsync(auth, new CheckRunRequest
                {
                    VesselId = vessel.Id,
                    WorkflowProfileId = resolvedProfile!.Id,
                    MissionId = deployment.MissionId,
                    VoyageId = deployment.VoyageId,
                    DeploymentId = deployment.Id,
                    Type = CheckRunTypeEnum.SmokeTest,
                    EnvironmentName = environment.Name,
                    Label = "Smoke " + environment.Name
                }, token).ConfigureAwait(false);
                verificationRuns.Add(smokeRun);
                DeploymentProbeRunner.Link(deployment, smokeRun.Id);
                deployment.SmokeTestCheckRunId = smokeRun.Id;
            }

            string? baseUrl = Normalize(environment.BaseUrl);
            string? healthEndpoint = Normalize(environment.HealthEndpoint);
            if (!String.IsNullOrWhiteSpace(baseUrl) && !String.IsNullOrWhiteSpace(healthEndpoint))
            {
                anyVerificationConfigured = true;
                CheckRun healthRun = await _Probes.CheckHealthAsync(deployment, baseUrl!, healthEndpoint!, token).ConfigureAwait(false);
                verificationRuns.Add(healthRun);
                DeploymentProbeRunner.Link(deployment, healthRun.Id);
                deployment.HealthCheckRunId = healthRun.Id;
            }

            List<DeploymentVerificationDefinition> definitions = environment.VerificationDefinitions
                .Where(definition => definition.Active)
                .ToList();
            if (definitions.Count > 0)
            {
                anyVerificationConfigured = true;
                List<CheckRun> definitionRuns = await _Probes.VerifyAsync(
                    deployment,
                    environment,
                    definitions,
                    "Verify ",
                    token).ConfigureAwait(false);

                if (definitionRuns.Count > 0)
                {
                    verificationRuns.AddRange(definitionRuns);
                    deployment.DeploymentVerificationCheckRunId = definitionRuns[definitionRuns.Count - 1].Id;
                }
            }

            string? verificationCommand = resolvedProfile != null
                ? _WorkflowProfiles.ResolveCommand(resolvedProfile, CheckRunTypeEnum.DeploymentVerification, environment.Name)
                : null;
            if (!String.IsNullOrWhiteSpace(verificationCommand))
            {
                anyVerificationConfigured = true;
                CheckRun verifyRun = await _CheckRuns.RunAsync(auth, new CheckRunRequest
                {
                    VesselId = vessel.Id,
                    WorkflowProfileId = resolvedProfile!.Id,
                    MissionId = deployment.MissionId,
                    VoyageId = deployment.VoyageId,
                    DeploymentId = deployment.Id,
                    Type = CheckRunTypeEnum.DeploymentVerification,
                    EnvironmentName = environment.Name,
                    Label = "Deploy Verify " + environment.Name
                }, token).ConfigureAwait(false);
                verificationRuns.Add(verifyRun);
                DeploymentProbeRunner.Link(deployment, verifyRun.Id);
                deployment.DeploymentVerificationCheckRunId = verifyRun.Id;
            }

            DeploymentVerificationStatusEnum verificationStatus = DetermineVerificationStatus(verificationRuns, anyVerificationConfigured);
            deployment.VerificationStatus = verificationStatus;
            deployment.VerifiedUtc = verificationStatus == DeploymentVerificationStatusEnum.Passed ? DateTime.UtcNow : deployment.VerifiedUtc;
            deployment.CompletedUtc = DateTime.UtcNow;
            deployment.LastUpdateUtc = DateTime.UtcNow;
            deployment.RequestHistorySummary = await BuildRequestHistorySummaryAsync(auth, deployment.StartedUtc ?? deployment.CreatedUtc, deployment.CompletedUtc.Value, token).ConfigureAwait(false);

            if (verificationStatus == DeploymentVerificationStatusEnum.Failed)
            {
                deployment.Status = DeploymentStatusEnum.VerificationFailed;
                deployment.Summary = "Deployment completed but post-deploy verification failed.";
                deployment.MonitoringWindowEndsUtc = null;
                deployment.LastMonitoredUtc = null;
                deployment.LastRegressionAlertUtc = null;
                deployment.LatestMonitoringSummary = "Post-deploy verification failed.";
                deployment.MonitoringFailureCount = Math.Max(deployment.MonitoringFailureCount, 1);
            }
            else
            {
                deployment.Status = DeploymentStatusEnum.Succeeded;
                deployment.Summary = verificationStatus == DeploymentVerificationStatusEnum.Skipped
                    ? "Deployment completed. No post-deploy verification steps were configured."
                    : "Deployment and post-deploy verification completed successfully.";
                if (verificationStatus == DeploymentVerificationStatusEnum.Passed
                    && HasRolloutMonitoringConfigured(environment)
                    && HasMonitoringChecksConfigured(environment))
                {
                    deployment.MonitoringWindowEndsUtc = DateTime.UtcNow.AddMinutes(environment.RolloutMonitoringWindowMinutes);
                    deployment.LastMonitoredUtc = DateTime.UtcNow;
                    deployment.LastRegressionAlertUtc = null;
                    deployment.LatestMonitoringSummary = "Monitoring window opened after successful verification.";
                    deployment.MonitoringFailureCount = 0;
                }
                else
                {
                    deployment.MonitoringWindowEndsUtc = null;
                    deployment.LastMonitoredUtc = null;
                    deployment.LastRegressionAlertUtc = null;
                    deployment.LatestMonitoringSummary = verificationStatus == DeploymentVerificationStatusEnum.Skipped
                        ? "No post-deploy verification or rollout monitoring steps were configured."
                        : "Deployment verification passed.";
                    deployment.MonitoringFailureCount = 0;
                }
            }

            deployment = await _Database.Deployments.UpdateAsync(deployment, token).ConfigureAwait(false);
            EmitChanged(deployment);
            return deployment;
        }

        /// <summary>
        /// Run configured rollout-monitoring checks for deployments whose monitoring windows are still active.
        /// </summary>
        public async Task<int> MonitorRolloutWindowsAsync(CancellationToken token = default)
        {
            await FailAbandonedAsync(token).ConfigureAwait(false);
            DateTime utcNow = DateTime.UtcNow;
            List<Deployment> deployments = await _Database.Deployments.EnumerateAllAsync(new DeploymentQuery { Status = DeploymentStatusEnum.Succeeded }, token).ConfigureAwait(false);

            int monitoredCount = 0;
            foreach (Deployment deployment in deployments)
            {
                if (!ShouldMonitorDeployment(deployment, utcNow))
                    continue;
                if (String.IsNullOrWhiteSpace(deployment.EnvironmentId))
                    continue;

                AuthContext internalAuth = BuildInternalAuthContext(deployment.TenantId, deployment.UserId);
                DeploymentEnvironment? environment = await _Environments.ReadAsync(internalAuth, deployment.EnvironmentId, token).ConfigureAwait(false);
                if (environment == null || !environment.Active || !HasMonitoringChecksConfigured(environment))
                    continue;

                int monitoringIntervalSeconds = Math.Max(30, environment.RolloutMonitoringIntervalSeconds);
                if (deployment.LastMonitoredUtc.HasValue
                    && deployment.LastMonitoredUtc.Value.AddSeconds(monitoringIntervalSeconds) > utcNow)
                {
                    continue;
                }

                if (!_Acting.TryAdd(deployment.Id, 0)) continue;
                try
                {
                    // A rollback or a new check may have ended since the list was read.
                    Deployment? current = await _Database.Deployments.ReadAsync(deployment.Id, null, token).ConfigureAwait(false);
                    if (current == null || !ShouldMonitorDeployment(current, utcNow)) continue;
                    Deployment updated = await RunRolloutMonitoringPassAsync(current, environment, token).ConfigureAwait(false);
                    monitoredCount += 1;

                    if (updated.Status == DeploymentStatusEnum.VerificationFailed
                        && environment.AlertOnRegression
                        && (!updated.LastRegressionAlertUtc.HasValue
                            || updated.LastRegressionAlertUtc.Value < updated.LastMonitoredUtc))
                    {
                        updated.LastRegressionAlertUtc = updated.LastMonitoredUtc;
                        updated.LastUpdateUtc = DateTime.UtcNow;
                        updated = await _Database.Deployments.UpdateAsync(updated, token).ConfigureAwait(false);
                        EmitChanged(updated);
                    }
                }
                catch (CollectionLimitExceededException limit)
                {
                    // The deployment has as many linked check runs as it may hold; stop monitoring it rather than run
                    // checks whose results could not be linked.
                    _Logging.Warn(_Header + "rollout monitoring skipped for deployment " + deployment.Id + ": " + limit.Message);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // One deployment that cannot be checked does not keep the others from being watched.
                    _Logging.Warn(_Header + "rollout monitoring of deployment " + deployment.Id + " failed: " + ex.Message);
                }
                finally
                {
                    _Acting.TryRemove(deployment.Id, out _);
                }
            }

            return monitoredCount;
        }

        private async Task<Deployment> RunRolloutMonitoringPassAsync(
            Deployment deployment,
            DeploymentEnvironment environment,
            CancellationToken token)
        {
            List<CheckRun> verificationRuns = new List<CheckRun>();
            bool anyVerificationConfigured = false;

            List<DeploymentVerificationDefinition> definitions = environment.VerificationDefinitions
                .Where(definition => definition.Active)
                .ToList();
            if (definitions.Count > 0)
            {
                anyVerificationConfigured = true;
                List<CheckRun> definitionRuns = await _Probes.VerifyAsync(
                    deployment,
                    environment,
                    definitions,
                    "Monitor ",
                    token).ConfigureAwait(false);
                verificationRuns.AddRange(definitionRuns);
                if (definitionRuns.Count > 0)
                    deployment.DeploymentVerificationCheckRunId = definitionRuns[definitionRuns.Count - 1].Id;
            }

            string? baseUrl = Normalize(environment.BaseUrl);
            string? healthEndpoint = Normalize(environment.HealthEndpoint);
            if (!String.IsNullOrWhiteSpace(baseUrl) && !String.IsNullOrWhiteSpace(healthEndpoint))
            {
                anyVerificationConfigured = true;
                CheckRun healthRun = await _Probes.CheckHealthAsync(deployment, baseUrl!, healthEndpoint!, token).ConfigureAwait(false);
                verificationRuns.Add(healthRun);
                DeploymentProbeRunner.Link(deployment, healthRun.Id);
                deployment.HealthCheckRunId = healthRun.Id;
            }

            DateTime utcNow = DateTime.UtcNow;
            deployment.LastMonitoredUtc = utcNow;
            deployment.LastUpdateUtc = utcNow;

            DeploymentVerificationStatusEnum monitoringStatus = DetermineVerificationStatus(verificationRuns, anyVerificationConfigured);
            if (monitoringStatus == DeploymentVerificationStatusEnum.Failed)
            {
                deployment.Status = DeploymentStatusEnum.VerificationFailed;
                deployment.VerificationStatus = DeploymentVerificationStatusEnum.Failed;
                deployment.MonitoringFailureCount += 1;
                deployment.LatestMonitoringSummary = BuildMonitoringSummary(environment.Name, verificationRuns, false);
                deployment.Summary = "Rollout monitoring detected a regression.";
            }
            else
            {
                deployment.VerificationStatus = monitoringStatus == DeploymentVerificationStatusEnum.Skipped
                    ? deployment.VerificationStatus
                    : DeploymentVerificationStatusEnum.Passed;
                if (deployment.Status == DeploymentStatusEnum.VerificationFailed)
                    deployment.Status = DeploymentStatusEnum.Succeeded;
                deployment.MonitoringFailureCount = 0;
                deployment.LatestMonitoringSummary = BuildMonitoringSummary(environment.Name, verificationRuns, true);
                if (monitoringStatus == DeploymentVerificationStatusEnum.Passed)
                    deployment.VerifiedUtc = utcNow;
            }

            deployment = await _Database.Deployments.UpdateAsync(deployment, token).ConfigureAwait(false);
            EmitChanged(deployment);
            return deployment;
        }

        private async Task<RequestHistorySummaryResult> BuildRequestHistorySummaryAsync(
            AuthContext auth,
            DateTime fromUtc,
            DateTime toUtc,
            CancellationToken token)
        {
            RequestHistoryQuery query = new RequestHistoryQuery
            {
                TenantId = auth.IsAdmin ? null : auth.TenantId,
                UserId = auth.IsAdmin || auth.IsTenantAdmin ? null : auth.UserId,
                FromUtc = fromUtc.ToUniversalTime(),
                ToUtc = toUtc.ToUniversalTime(),
                BucketMinutes = 5
            };

            List<RequestHistoryEntry> entries = await _Database.RequestHistory.EnumerateForSummaryAsync(query, token).ConfigureAwait(false);
            return RequestHistorySummaryBuilder.Build(entries, query);
        }

        private async Task<ResolvedDeploymentDraft> ResolveDraftAsync(
            AuthContext auth,
            Deployment? existing,
            DeploymentUpsertRequest request,
            CancellationToken token)
        {
            string? explicitReleaseId = Normalize(request.ReleaseId) ?? Normalize(existing?.ReleaseId);
            Release? release = null;
            if (!String.IsNullOrWhiteSpace(explicitReleaseId))
            {
                release = await ReadAccessibleReleaseAsync(auth, explicitReleaseId, token).ConfigureAwait(false)
                    ?? throw new KeyNotFoundException("Release not found or not accessible.");
            }

            string? explicitMissionId = Normalize(request.MissionId) ?? Normalize(existing?.MissionId);
            Mission? mission = null;
            if (!String.IsNullOrWhiteSpace(explicitMissionId))
            {
                mission = await ReadAccessibleMissionAsync(auth, explicitMissionId, token).ConfigureAwait(false)
                    ?? throw new KeyNotFoundException("Mission not found or not accessible.");
            }

            string? explicitVoyageId = Normalize(request.VoyageId) ?? Normalize(existing?.VoyageId);
            Voyage? voyage = null;
            if (!String.IsNullOrWhiteSpace(explicitVoyageId))
            {
                voyage = await ReadAccessibleVoyageAsync(auth, explicitVoyageId, token).ConfigureAwait(false)
                    ?? throw new KeyNotFoundException("Voyage not found or not accessible.");
            }

            HashSet<string> candidateVesselIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            AddCandidate(candidateVesselIds, Normalize(request.VesselId));
            AddCandidate(candidateVesselIds, Normalize(existing?.VesselId));
            AddCandidate(candidateVesselIds, release?.VesselId);
            AddCandidate(candidateVesselIds, mission?.VesselId);
            if (candidateVesselIds.Count == 0 && voyage != null)
            {
                List<Mission> voyageMissions = await ReadAccessibleMissionsForVoyageAsync(auth, voyage.Id, token).ConfigureAwait(false);
                foreach (Mission voyageMission in voyageMissions)
                    AddCandidate(candidateVesselIds, voyageMission.VesselId);
            }

            if (candidateVesselIds.Count == 0)
                throw new InvalidOperationException("A vessel must be supplied or inferable from the linked release, mission, or voyage.");
            if (candidateVesselIds.Count > 1)
                throw new InvalidOperationException("Linked records must all belong to a single vessel.");

            string resolvedVesselId = candidateVesselIds.First();
            Vessel vessel = await ReadAccessibleVesselAsync(auth, resolvedVesselId, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Vessel not found or not accessible.");

            string? explicitWorkflowProfileId = Normalize(request.WorkflowProfileId)
                ?? Normalize(existing?.WorkflowProfileId)
                ?? Normalize(release?.WorkflowProfileId);
            WorkflowProfile? workflowProfile = await _WorkflowProfiles.ResolveForVesselAsync(auth, vessel, explicitWorkflowProfileId, token).ConfigureAwait(false);
            if (!String.IsNullOrWhiteSpace(explicitWorkflowProfileId) && workflowProfile == null)
                throw new KeyNotFoundException("Workflow profile not found or not accessible.");

            DeploymentEnvironment environment = await ResolveEnvironmentAsync(
                auth,
                vessel,
                Normalize(request.EnvironmentId) ?? Normalize(existing?.EnvironmentId),
                Normalize(request.EnvironmentName) ?? Normalize(existing?.EnvironmentName),
                token).ConfigureAwait(false);

            string sourceRef = Normalize(request.SourceRef)
                ?? Normalize(existing?.SourceRef)
                ?? Normalize(release?.TagName)
                ?? Normalize(release?.Version)
                ?? Normalize(mission?.BranchName)
                ?? vessel.DefaultBranch;

            string title = Normalize(request.Title)
                ?? Normalize(existing?.Title)
                ?? BuildTitle(vessel, environment, release);
            string? notes = Normalize(request.Notes) ?? Normalize(existing?.Notes);
            string? summary = Normalize(request.Summary) ?? Normalize(existing?.Summary);

            return new ResolvedDeploymentDraft
            {
                Vessel = vessel,
                WorkflowProfile = workflowProfile,
                Environment = environment,
                Release = release,
                Mission = mission,
                Voyage = voyage,
                Title = title,
                SourceRef = sourceRef,
                Summary = summary,
                Notes = notes,
                ApprovalRequired = environment.RequiresApproval
            };
        }

        private async Task<DeploymentEnvironment> ResolveEnvironmentAsync(
            AuthContext auth,
            Vessel vessel,
            string? environmentId,
            string? environmentName,
            CancellationToken token)
        {
            if (!String.IsNullOrWhiteSpace(environmentId))
            {
                DeploymentEnvironment? byId = await _Environments.ReadAsync(auth, environmentId, token).ConfigureAwait(false);
                if (byId == null)
                    throw new KeyNotFoundException("Environment not found or not accessible.");
                if (!String.Equals(byId.VesselId, vessel.Id, StringComparison.Ordinal))
                    throw new InvalidOperationException("The selected environment does not belong to the resolved vessel.");
                return byId;
            }

            DeploymentEnvironmentQuery query = BuildEnvironmentScopeQuery(auth);
            query.VesselId = vessel.Id;
            query.MaxResults = 500;
            List<DeploymentEnvironment> matches = await _Database.Environments.EnumerateAllAsync(query, token).ConfigureAwait(false);

            if (!String.IsNullOrWhiteSpace(environmentName))
            {
                DeploymentEnvironment? named = matches.FirstOrDefault(item =>
                    String.Equals(item.Name, environmentName, StringComparison.OrdinalIgnoreCase));
                if (named == null)
                    throw new KeyNotFoundException("Environment " + environmentName + " was not found for vessel " + vessel.Name + ".");
                return named;
            }

            DeploymentEnvironment? defaultEnvironment = matches.FirstOrDefault(item => item.IsDefault && item.Active);
            if (defaultEnvironment != null)
                return defaultEnvironment;

            DeploymentEnvironment? singleActive = matches.Where(item => item.Active).Take(2).Count() == 1
                ? matches.First(item => item.Active)
                : null;
            if (singleActive != null)
                return singleActive;

            throw new InvalidOperationException("No active default environment is available for vessel " + vessel.Name + ".");
        }

        private async Task<Vessel?> ReadAccessibleVesselAsync(AuthContext auth, string vesselId, CancellationToken token)
        {
            if (auth.IsAdmin)
                return await _Database.Vessels.ReadAsync(vesselId, token).ConfigureAwait(false);
            if (auth.IsTenantAdmin)
                return await _Database.Vessels.ReadAsync(auth.TenantId!, vesselId, token).ConfigureAwait(false);
            return await _Database.Vessels.ReadAsync(auth.TenantId!, auth.UserId!, vesselId, token).ConfigureAwait(false);
        }

        private async Task<Release?> ReadAccessibleReleaseAsync(AuthContext auth, string releaseId, CancellationToken token)
        {
            return await _Database.Releases.ReadAsync(releaseId, new ReleaseQuery
            {
                TenantId = auth.IsAdmin ? null : auth.TenantId,
                UserId = auth.IsAdmin || auth.IsTenantAdmin ? null : auth.UserId
            }, token).ConfigureAwait(false);
        }

        private async Task<Mission?> ReadAccessibleMissionAsync(AuthContext auth, string missionId, CancellationToken token)
        {
            if (auth.IsAdmin)
                return await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            if (auth.IsTenantAdmin)
                return await _Database.Missions.ReadAsync(auth.TenantId!, missionId, token).ConfigureAwait(false);
            return await _Database.Missions.ReadAsync(auth.TenantId!, auth.UserId!, missionId, token).ConfigureAwait(false);
        }

        private async Task<Voyage?> ReadAccessibleVoyageAsync(AuthContext auth, string voyageId, CancellationToken token)
        {
            if (auth.IsAdmin)
                return await _Database.Voyages.ReadAsync(voyageId, token).ConfigureAwait(false);
            if (auth.IsTenantAdmin)
                return await _Database.Voyages.ReadAsync(auth.TenantId!, voyageId, token).ConfigureAwait(false);
            return await _Database.Voyages.ReadAsync(auth.TenantId!, auth.UserId!, voyageId, token).ConfigureAwait(false);
        }

        private async Task<List<Mission>> ReadAccessibleMissionsForVoyageAsync(AuthContext auth, string voyageId, CancellationToken token)
        {
            if (auth.IsAdmin)
                return await _Database.Missions.EnumerateByVoyageAsync(voyageId, token).ConfigureAwait(false);
            if (auth.IsTenantAdmin)
                return await _Database.Missions.EnumerateByVoyageAsync(auth.TenantId!, voyageId, token).ConfigureAwait(false);

            List<Mission> tenantMissions = await _Database.Missions.EnumerateByVoyageAsync(auth.TenantId!, voyageId, token).ConfigureAwait(false);
            return tenantMissions
                .Where(mission => String.Equals(mission.UserId, auth.UserId, StringComparison.Ordinal))
                .ToList();
        }

        private static DeploymentQuery BuildScopeQuery(AuthContext auth)
        {
            DeploymentQuery query = new DeploymentQuery();
            ApplyScope(auth, query);
            return query;
        }

        private static DeploymentEnvironmentQuery BuildEnvironmentScopeQuery(AuthContext auth)
        {
            DeploymentEnvironmentQuery query = new DeploymentEnvironmentQuery();
            ApplyScope(auth, query);
            return query;
        }

        private static void ApplyScope(AuthContext auth, DeploymentQuery query)
        {
            if (auth.IsAdmin)
                return;

            query.TenantId = auth.TenantId;
            if (!auth.IsTenantAdmin)
                query.UserId = auth.UserId;
        }

        private static void ApplyScope(AuthContext auth, DeploymentEnvironmentQuery query)
        {
            if (auth.IsAdmin)
                return;

            query.TenantId = auth.TenantId;
            if (!auth.IsTenantAdmin)
                query.UserId = auth.UserId;
        }

        private void EmitChanged(Deployment deployment)
        {
            OnDeploymentChanged?.Invoke(deployment);
        }

        private static string BuildTitle(Vessel vessel, DeploymentEnvironment environment, Release? release)
        {
            if (release != null)
                return release.Title + " -> " + environment.Name;
            return vessel.Name + " -> " + environment.Name;
        }

        private static DeploymentVerificationStatusEnum DetermineVerificationStatus(List<CheckRun> runs, bool anyVerificationConfigured)
        {
            if (!anyVerificationConfigured || runs.Count == 0)
                return DeploymentVerificationStatusEnum.Skipped;

            bool anyFailed = runs.Any(run => run.Status != CheckRunStatusEnum.Passed);
            bool allPassed = runs.All(run => run.Status == CheckRunStatusEnum.Passed);
            if (allPassed)
                return DeploymentVerificationStatusEnum.Passed;
            if (anyFailed)
                return DeploymentVerificationStatusEnum.Failed;
            return DeploymentVerificationStatusEnum.Partial;
        }

        private static void AddCandidate(HashSet<string> values, string? value)
        {
            if (!String.IsNullOrWhiteSpace(value))
                values.Add(value);
        }

        private static AuthContext BuildInternalAuthContext(string? tenantId, string? userId)
        {
            if (!String.IsNullOrWhiteSpace(tenantId))
            {
                return AuthContext.Authenticated(
                    tenantId,
                    !String.IsNullOrWhiteSpace(userId) ? userId : Constants.SystemUserId,
                    false,
                    true,
                    "Internal",
                    null,
                    "Armada Internal");
            }

            return AuthContext.Authenticated(
                Constants.SystemTenantId,
                !String.IsNullOrWhiteSpace(userId) ? userId : Constants.SystemUserId,
                true,
                true,
                "Internal",
                null,
                "Armada Internal");
        }

        private static bool HasRolloutMonitoringConfigured(DeploymentEnvironment environment)
        {
            return environment.RolloutMonitoringWindowMinutes > 0;
        }

        private static bool HasMonitoringChecksConfigured(DeploymentEnvironment environment)
        {
            bool hasDefinitions = environment.VerificationDefinitions.Any(definition => definition.Active);
            bool hasHealth = !String.IsNullOrWhiteSpace(environment.BaseUrl) && !String.IsNullOrWhiteSpace(environment.HealthEndpoint);
            return hasDefinitions || hasHealth;
        }

        private static bool ShouldMonitorDeployment(Deployment deployment, DateTime utcNow)
        {
            return deployment.Status == DeploymentStatusEnum.Succeeded
                && deployment.MonitoringWindowEndsUtc.HasValue
                && deployment.MonitoringWindowEndsUtc.Value > utcNow;
        }

        private static string BuildMonitoringSummary(string? environmentName, List<CheckRun> runs, bool success)
        {
            if (runs.Count == 0)
                return "No rollout monitoring checks were executed.";

            string target = String.IsNullOrWhiteSpace(environmentName) ? "environment" : environmentName;
            string joined = String.Join("; ", runs.Select(run => run.Label + ": " + (run.Summary ?? run.Status.ToString())));
            return success
                ? "Rollout monitoring passed for " + target + ". " + joined
                : "Rollout monitoring detected a regression for " + target + ". " + joined;
        }

        private static string? Normalize(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private sealed class ResolvedDeploymentDraft
        {
            public Vessel Vessel { get; set; } = new Vessel();
            public WorkflowProfile? WorkflowProfile { get; set; } = null;
            public DeploymentEnvironment Environment { get; set; } = new DeploymentEnvironment();
            public Release? Release { get; set; } = null;
            public Mission? Mission { get; set; } = null;
            public Voyage? Voyage { get; set; } = null;
            public string Title { get; set; } = "Deployment";
            public string SourceRef { get; set; } = "main";
            public string? Summary { get; set; } = null;
            public string? Notes { get; set; } = null;
            public bool ApprovalRequired { get; set; } = false;
        }
    }
}
