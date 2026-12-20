namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;
    using SyslogLogging;

    /// <summary>
    /// Executes structured check runs using workflow profiles and persists the results. A run executes where the vessel's
    /// checkout lives (see <see cref="VesselHostResolver"/>): in its working directory on the Admiral host, or, when the
    /// Admiral has none, in the checkout of a connected Harbor that can serve the vessel, with the command, its output,
    /// and the expected artifacts carried over the Harbor's link.
    /// </summary>
    public class CheckRunService
    {
        /// <summary>
        /// Optional callback invoked whenever a check run is created or updated.
        /// </summary>
        public Action<CheckRun>? OnCheckRunChanged { get; set; }

        /// <summary>
        /// Finds where a vessel's checkout lives. When null, runs use the working directory on the Admiral host only.
        /// </summary>
        public VesselHostResolver? Hosts { get; set; } = null;

        /// <summary>
        /// Says whether a freeze holds a check run, or null when there are no freezes.
        /// </summary>
        public IFreezeGate Freezes { get; set; }

        /// <summary>
        /// Gives a check the secrets its profile declares and a grant allows (AG-8.6), or null when there is no vault.
        /// </summary>
        public CheckRunSecrets? Secrets { get; set; } = null;

        private readonly string _Header = "[CheckRunService] ";
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, CheckRunStop> _Stops = new System.Collections.Concurrent.ConcurrentDictionary<string, CheckRunStop>(StringComparer.Ordinal);
        private readonly DatabaseDriver _Database;
        private readonly WorkflowProfileService _WorkflowProfiles;
        private readonly VesselReadinessService _Readiness;
        private readonly LoggingModule _Logging;
        private readonly TimeSpan _DefaultTimeout = TimeSpan.FromMinutes(30);
        private const long _MaxArtifactCopyBytes = 16L * 1024L * 1024L;
        private const string _InterruptedRunSummary = "The command died with the process and this record has no verdict.";
        private static readonly TimeSpan _TimeoutOutputDrainLimit = TimeSpan.FromSeconds(1);

        /// <summary>
        /// Instantiate.
        /// </summary>
        public CheckRunService(
            DatabaseDriver database,
            WorkflowProfileService workflowProfiles,
            VesselReadinessService readiness,
            LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            Freezes = new FreezeGate(database);
            _WorkflowProfiles = workflowProfiles ?? throw new ArgumentNullException(nameof(workflowProfiles));
            _Readiness = readiness ?? throw new ArgumentNullException(nameof(readiness));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        /// <summary>
        /// Cancel Armada check runs left <see cref="CheckRunStatusEnum.Running"/> by an earlier process.
        /// A run executes in this process. A Running Armada row whose start is before
        /// <paramref name="processStartUtc"/>, or whose start is absent, has no command left and cannot
        /// reach a verdict. A row started at or after <paramref name="processStartUtc"/> stays Running.
        /// An imported row stays Running.
        /// </summary>
        /// <param name="processStartUtc">The moment this process started. Compared with each row's stored start.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The number of rows cancelled.</returns>
        public async Task<int> CancelInterruptedRunsAsync(DateTime processStartUtc, CancellationToken token = default)
        {
            List<CheckRun> interrupted = new List<CheckRun>();
            CheckRunQuery query = new CheckRunQuery
            {
                Status = CheckRunStatusEnum.Running,
                Source = CheckRunSourceEnum.Armada,
                MaxResults = 200
            };

            while (true)
            {
                EnumerationResult<CheckRun> page = await _Database.CheckRuns.EnumerateAsync(query, token).ConfigureAwait(false);
                foreach (CheckRun run in page.Objects)
                {
                    // A start at or after this process belongs to the running process. RunAsync sets the
                    // start before insert, so a null start was not written by this process and is eligible.
                    if (run.StartedUtc.HasValue && run.StartedUtc.Value >= processStartUtc) continue;
                    interrupted.Add(run);
                }

                if (!query.MoveNext(page)) break;
            }

            int cancelled = 0;
            foreach (CheckRun run in interrupted)
            {
                // Read again so a row that finished, or that started at or after this process, is not overwritten.
                CheckRun? current = await _Database.CheckRuns.ReadAsync(run.Id, null, token).ConfigureAwait(false);
                if (current == null) continue;
                if (current.Status != CheckRunStatusEnum.Running) continue;
                if (current.StartedUtc.HasValue && current.StartedUtc.Value >= processStartUtc) continue;

                current.Status = CheckRunStatusEnum.Canceled;
                current.Summary = _InterruptedRunSummary;
                if (String.IsNullOrEmpty(current.Output))
                {
                    current.Output = _InterruptedRunSummary;
                }

                current.CompletedUtc = DateTime.UtcNow;
                current.LastUpdateUtc = DateTime.UtcNow;

                CheckRun updated = await _Database.CheckRuns.UpdateAsync(current, token).ConfigureAwait(false);
                OnCheckRunChanged?.Invoke(updated);
                cancelled++;
            }

            if (cancelled > 0)
            {
                _Logging.Warn(_Header + "cancelled " + cancelled + " check run" + (cancelled == 1 ? "" : "s") + " left Running by a stopped process");
            }

            return cancelled;
        }

        /// <summary>
        /// Execute a check run synchronously and persist the result. A command override is a command the caller chose, so it
        /// takes what <see cref="HostCommandRule"/> asks (O-26), and so does a retry of a run that had one.
        /// </summary>
        /// <exception cref="PersonOnlyException">Thrown when a command override is refused to the caller.</exception>
        public async Task<CheckRun> RunAsync(AuthContext auth, CheckRunRequest request, CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (String.IsNullOrWhiteSpace(request.VesselId)) throw new ArgumentNullException(nameof(request.VesselId));

            Vessel vessel = await ReadAccessibleVesselAsync(auth, request.VesselId, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Vessel not found or not accessible.");

            await RequireNotFrozenAsync(vessel.TenantId, request.MissionId, token).ConfigureAwait(false);

            // A command the caller chose, here or again in a retry, is a person's act with an elevation (O-26).
            bool chosen = !String.IsNullOrWhiteSpace(request.CommandOverride);
            if (chosen) await HostCommandRule.RequireAsync(_Database, auth, token).ConfigureAwait(false);

            // Where the checkout is: the Admiral host, or a connected Harbor. Throws VesselCheckoutUnavailableException,
            // whose message says what to set, when there is none.
            VesselHost host = Hosts != null
                ? await Hosts.ResolveAsync(vessel, auth.UserId, token).ConfigureAwait(false)
                : VesselHostResolver.LocalOrThrow(vessel, _Logging);
            if (chosen && !host.IsHarbor) await HostCommandRule.RequireAdmiralHostAsync(_Database, auth, token).ConfigureAwait(false);

            VesselReadinessResult readiness = await _Readiness.EvaluateAsync(
                auth,
                vessel,
                host,
                request.WorkflowProfileId,
                String.IsNullOrWhiteSpace(request.CommandOverride) ? request.Type : null,
                request.EnvironmentName,
                includeWorkflowRequirements: String.IsNullOrWhiteSpace(request.CommandOverride),
                token: token).ConfigureAwait(false);
            if (!readiness.IsReady)
            {
                string message = String.Join(" ", readiness.Issues
                    .Where(issue => issue.Severity == ReadinessSeverityEnum.Error)
                    .Select(issue => issue.Message)
                    .Distinct(StringComparer.Ordinal));
                throw new InvalidOperationException(String.IsNullOrWhiteSpace(message)
                    ? "This vessel is not ready for the requested check run."
                    : message);
            }

            WorkflowProfile? profile = await _WorkflowProfiles.ResolveForVesselAsync(auth, vessel, request.WorkflowProfileId, token).ConfigureAwait(false);
            if (profile == null && String.IsNullOrWhiteSpace(request.CommandOverride))
                throw new InvalidOperationException("No active workflow profile could be resolved for this vessel.");

            // One artifact is collected per ExpectedArtifacts entry, so the run's Artifacts list is bounded by the
            // profile's list; reject an oversized profile before anything runs (docs/ENUMERATION.md).
            CollectionLimits.RequireConfigItems(profile?.ExpectedArtifacts, "ExpectedArtifacts");

            string command = !String.IsNullOrWhiteSpace(request.CommandOverride)
                ? request.CommandOverride!.Trim()
                : _WorkflowProfiles.ResolveCommand(profile!, request.Type, request.EnvironmentName)
                    ?? throw new InvalidOperationException("No command is configured for " + request.Type + ".");

            CheckRun run = new CheckRun
            {
                TenantId = vessel.TenantId,
                UserId = auth.UserId,
                WorkflowProfileId = profile?.Id,
                VesselId = vessel.Id,
                MissionId = request.MissionId,
                VoyageId = request.VoyageId,
                DeploymentId = request.DeploymentId,
                Label = request.Label,
                Type = request.Type,
                Source = CheckRunSourceEnum.Armada,
                Status = CheckRunStatusEnum.Running,
                EnvironmentName = request.EnvironmentName,
                Command = command,
                CommandOverridden = !String.IsNullOrWhiteSpace(request.CommandOverride),
                WorkingDirectory = host.WorkingDirectory,
                BranchName = request.BranchName,
                CommitHash = request.CommitHash,
                StartedUtc = DateTime.UtcNow,
                CreatedUtc = DateTime.UtcNow,
                LastUpdateUtc = DateTime.UtcNow
            };

            using CheckRunStop stop = new CheckRunStop(token);
            _Stops[run.Id] = stop;
            try
            {
                return await ExecuteRunAsync(run, host, profile, await DescribeSecretRunAsync(auth, run, host, profile, token).ConfigureAwait(false), stop, token).ConfigureAwait(false);
            }
            finally
            {
                _Stops.TryRemove(run.Id, out _);
            }
        }

        /// <summary>
        /// Cancel a check run. A command that runs in this process is stopped and the run ends Canceled with the reason; a run
        /// that this process does not execute is marked. A run that has ended is left alone.
        /// </summary>
        /// <param name="id">Check run id.</param>
        /// <param name="reason">Why.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The run, or null when it does not exist.</returns>
        /// <exception cref="ArgumentNullException">id is empty.</exception>
        public async Task<CheckRun?> CancelAsync(string id, string reason, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            if (_Stops.TryGetValue(id, out CheckRunStop? stop))
            {
                stop.Request(reason);
                return await _Database.CheckRuns.ReadAsync(id, null, token).ConfigureAwait(false);
            }

            CheckRun? run = await _Database.CheckRuns.ReadAsync(id, null, token).ConfigureAwait(false);
            if (run == null || run.Status != CheckRunStatusEnum.Running) return run;
            run.Status = CheckRunStatusEnum.Canceled;
            run.Summary = reason;
            run.CompletedUtc = DateTime.UtcNow;
            run.LastUpdateUtc = DateTime.UtcNow;
            run = await _Database.CheckRuns.UpdateAsync(run, token).ConfigureAwait(false);
            OnCheckRunChanged?.Invoke(run);
            return run;
        }

        // A check of a mission that a freeze lets finish is part of finishing it. Every other check is new work.
        private async Task RequireNotFrozenAsync(string? tenantId, string? missionId, CancellationToken token)
        {
            Mission? mission = String.IsNullOrEmpty(missionId) ? null : await _Database.Missions.ReadAsync(missionId, token).ConfigureAwait(false);
            FreezeHold? hold = await Freezes.FindHoldAsync(tenantId ?? "", mission?.EmployeeId, mission?.LineageId, token).ConfigureAwait(false);
            if (hold == null) return;
            bool finishing = !hold.CancelsRunningWork && (mission?.Status == MissionStatusEnum.InProgress || mission?.Status == MissionStatusEnum.Testing || mission?.Status == MissionStatusEnum.Verifying);
            if (!finishing) throw new FrozenException(hold);
        }

        private async Task<CheckRun> ExecuteRunAsync(CheckRun run, VesselHost host, WorkflowProfile? profile, SecretRun secretRun, CheckRunStop stop, CancellationToken token)
        {
            run = await _Database.CheckRuns.CreateAsync(run, token).ConfigureAwait(false);
            OnCheckRunChanged?.Invoke(run);

            await CommandAudit.RecordAsync(_Database, new CommandAuditRecord
            {
                Source = "CheckRun",
                Command = run.Command,
                WorkingDirectory = run.WorkingDirectory,
                Host = host.HostLabel,
                TenantId = run.TenantId,
                UserId = run.UserId,
                VesselId = run.VesselId,
                EntityType = "CheckRun",
                EntityId = run.Id
            }, _Logging, token).ConfigureAwait(false);

            // Snapshot the expected artifacts on the host that runs the command, so only files this run wrote are
            // parsed afterward. Results left in the checkout by an earlier run must not stand in for this one.
            List<CheckRunArtifact> artifactsBefore = host.IsHarbor
                ? await StatHarborArtifactsAsync(host, profile?.ExpectedArtifacts, token).ConfigureAwait(false)
                : CollectArtifacts(run.WorkingDirectory!, profile?.ExpectedArtifacts);

            Stopwatch sw = Stopwatch.StartNew();
            CommandExecutionResult execution;
            SecretRunMaterial? secrets = null;

            try
            {
                if (Secrets != null) secrets = await Secrets.PrepareAsync(secretRun, stop.Token).ConfigureAwait(false);
                execution = host.IsHarbor
                    ? await ExecuteOnHostAsync(host, secrets, run.Command, String.IsNullOrWhiteSpace(run.Label) ? run.Type.ToString() : run.Label!, _DefaultTimeout, stop.Token).ConfigureAwait(false)
                    : await ExecuteCommandAsync(run.Command, secrets, run.WorkingDirectory!, _DefaultTimeout, stop.Token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                execution = new CommandExecutionResult
                {
                    ExitCode = -1,
                    Output = ex.Message
                };
            }
            finally
            {
                if (secrets != null)
                {
                    await secrets.DisposeAsync().ConfigureAwait(false);
                    await Secrets!.EndAsync(run.Id, CancellationToken.None).ConfigureAwait(false);
                }
            }

            sw.Stop();

            run.ExitCode = execution.ExitCode;
            run.Output = DeliveredSecrets.Redact(execution.Output);
            run.DurationMs = Convert.ToInt64(Math.Round(sw.Elapsed.TotalMilliseconds));
            run.CompletedUtc = DateTime.UtcNow;
            run.LastUpdateUtc = DateTime.UtcNow;
            run.Status = execution.ExitCode == 0 ? CheckRunStatusEnum.Passed : CheckRunStatusEnum.Failed;
            if (stop.Reason != null) run.Status = CheckRunStatusEnum.Canceled;
            if (host.IsHarbor)
            {
                await ParseHarborResultsAsync(host, run, profile?.ExpectedArtifacts, artifactsBefore, token).ConfigureAwait(false);
            }
            else
            {
                run.Artifacts = CollectArtifacts(run.WorkingDirectory!, profile?.ExpectedArtifacts);
                List<CheckRunArtifact> written = CheckRunArtifactChanges.SelectWrittenDuringRun(artifactsBefore, run.Artifacts);
                run.TestSummary = CheckRunParsingService.ParseTestSummary(run.Output, run.WorkingDirectory, written);
                run.CoverageSummary = CheckRunParsingService.ParseCoverageSummary(run.WorkingDirectory, written);
            }

            run.Summary = DeliveredSecrets.Redact(stop.Reason ?? BuildSummary(run, profile));

            run = await _Database.CheckRuns.UpdateAsync(run, token).ConfigureAwait(false);
            OnCheckRunChanged?.Invoke(run);
            return run;
        }

        /// <summary>
        /// Import an externally-executed check run into Armada history.
        /// </summary>
        public async Task<CheckRun> ImportAsync(AuthContext auth, CheckRunImportRequest request, CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (String.IsNullOrWhiteSpace(request.VesselId)) throw new ArgumentNullException(nameof(request.VesselId));
            CollectionBounds.Validate(request);

            Vessel vessel = await ReadAccessibleVesselAsync(auth, request.VesselId, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Vessel not found or not accessible.");

            WorkflowProfile? profile = await ResolveImportProfileAsync(auth, vessel, request.WorkflowProfileId, token).ConfigureAwait(false);
            CheckRun run = BuildImportedRun(auth, vessel, profile, request);
            run = await _Database.CheckRuns.CreateAsync(run, token).ConfigureAwait(false);
            OnCheckRunChanged?.Invoke(run);
            return run;
        }

        /// <summary>
        /// Import an externally-executed check run, updating an existing record when provider and external ID match.
        /// </summary>
        public async Task<CheckRun> ImportOrUpdateAsync(AuthContext auth, CheckRunImportRequest request, CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (String.IsNullOrWhiteSpace(request.VesselId)) throw new ArgumentNullException(nameof(request.VesselId));
            CollectionBounds.Validate(request);

            Vessel vessel = await ReadAccessibleVesselAsync(auth, request.VesselId, token).ConfigureAwait(false)
                ?? throw new KeyNotFoundException("Vessel not found or not accessible.");

            WorkflowProfile? profile = await ResolveImportProfileAsync(auth, vessel, request.WorkflowProfileId, token).ConfigureAwait(false);
            CheckRun run = BuildImportedRun(auth, vessel, profile, request);

            CheckRun? existing = await FindImportedRunAsync(auth, vessel.Id, run.ProviderName, run.ExternalId, token).ConfigureAwait(false);
            if (existing == null)
            {
                run = await _Database.CheckRuns.CreateAsync(run, token).ConfigureAwait(false);
            }
            else
            {
                run.Id = existing.Id;
                run.CreatedUtc = existing.CreatedUtc;
                run.LastUpdateUtc = DateTime.UtcNow;
                run = await _Database.CheckRuns.UpdateAsync(run, token).ConfigureAwait(false);
            }

            OnCheckRunChanged?.Invoke(run);
            return run;
        }

        /// <summary>
        /// Persist a completed Armada-generated check run without executing a shell command.
        /// </summary>
        public async Task<CheckRun> RecordCompletedAsync(CheckRun run, CancellationToken token = default)
        {
            if (run == null) throw new ArgumentNullException(nameof(run));
            if (String.IsNullOrWhiteSpace(run.VesselId))
                throw new ArgumentNullException(nameof(run.VesselId));
            CollectionBounds.Validate(run);

            if (run.StartedUtc == null)
                run.StartedUtc = DateTime.UtcNow;
            if (run.CompletedUtc == null)
                run.CompletedUtc = DateTime.UtcNow;
            if (!run.DurationMs.HasValue && run.CompletedUtc.HasValue && run.StartedUtc.HasValue)
            {
                run.DurationMs = Convert.ToInt64(Math.Round((run.CompletedUtc.Value - run.StartedUtc.Value).TotalMilliseconds));
            }

            run.CreatedUtc = run.CreatedUtc == default ? DateTime.UtcNow : run.CreatedUtc;
            run.LastUpdateUtc = DateTime.UtcNow;
            if (String.IsNullOrWhiteSpace(run.Summary))
                run.Summary = BuildSummary(run, null);

            CheckRun created = await _Database.CheckRuns.CreateAsync(run, token).ConfigureAwait(false);
            OnCheckRunChanged?.Invoke(created);
            return created;
        }

        /// <summary>
        /// Retry a previously completed check run.
        /// </summary>
        public async Task<CheckRun> RetryAsync(AuthContext auth, string id, CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));

            CheckRunQuery scope = BuildScopeQuery(auth);
            CheckRun? prior = await _Database.CheckRuns.ReadAsync(id, scope, token).ConfigureAwait(false);
            if (prior == null) throw new KeyNotFoundException("Check run not found.");

            return await RunAsync(auth, new CheckRunRequest
            {
                VesselId = prior.VesselId ?? String.Empty,
                WorkflowProfileId = prior.WorkflowProfileId,
                MissionId = prior.MissionId,
                VoyageId = prior.VoyageId,
                DeploymentId = prior.DeploymentId,
                Type = prior.Type,
                EnvironmentName = prior.EnvironmentName,
                Label = prior.Label,
                BranchName = prior.BranchName,
                CommitHash = prior.CommitHash,
                CommandOverride = await RetryOverrideAsync(auth, prior, token).ConfigureAwait(false)
            }, token).ConfigureAwait(false);
        }

        // The profile's command runs again as the profile's, so the run keeps its secrets. Only a command that was an override is
        // passed back as one. An older run does not say; it counts as one unless the profile still has that command.
        private async Task<string?> RetryOverrideAsync(AuthContext auth, CheckRun prior, CancellationToken token)
        {
            if (prior.CommandOverridden.HasValue) return prior.CommandOverridden.Value ? prior.Command : null;
            Vessel? vessel = String.IsNullOrWhiteSpace(prior.VesselId) ? null : await ReadAccessibleVesselAsync(auth, prior.VesselId, token).ConfigureAwait(false);
            WorkflowProfile? profile = vessel == null ? null : await _WorkflowProfiles.ResolveForVesselAsync(auth, vessel, prior.WorkflowProfileId, token).ConfigureAwait(false);
            string? current = profile == null ? null : _WorkflowProfiles.ResolveCommand(profile, prior.Type, prior.EnvironmentName);
            return String.Equals(current, prior.Command, StringComparison.Ordinal) ? null : prior.Command;
        }

        // A check that a mission's run starts gets what its employee holds, one that a person starts what the profile holds. A turn
        // gets nothing.
        private async Task<SecretRun> DescribeSecretRunAsync(AuthContext auth, CheckRun run, VesselHost host, WorkflowProfile? profile, CancellationToken token)
        {
            bool fromRun = CallerKinds.IsRun(auth);
            Mission? mission = fromRun && !String.IsNullOrEmpty(auth.MissionId) ? await _Database.Missions.ReadAsync(auth.MissionId, token).ConfigureAwait(false) : null;
            return new SecretRun
            {
                TenantId = run.TenantId ?? Constants.DefaultTenantId,
                Kind = SecretRunKindEnum.CheckRun,
                RunId = run.Id,
                MissionId = mission?.Id,
                EmployeeId = mission?.EmployeeId,
                Duty = mission == null ? null : DutyResolver.Of(mission),
                VesselId = run.VesselId,
                WorkflowProfileId = profile?.Id,
                HarborId = host.HarborId,
                StartedByPerson = !fromRun,
                CommandOverridden = run.CommandOverridden == true,
                Declared = CheckRunSecrets.Declared(profile, run.EnvironmentName)
            };
        }

        private CheckRunQuery BuildScopeQuery(AuthContext auth)
        {
            return new CheckRunQuery
            {
                TenantId = auth.IsAdmin ? null : auth.TenantId,
                UserId = auth.IsAdmin || auth.IsTenantAdmin ? null : auth.UserId
            };
        }

        private async Task<WorkflowProfile?> ResolveImportProfileAsync(
            AuthContext auth,
            Vessel vessel,
            string? workflowProfileId,
            CancellationToken token)
        {
            WorkflowProfile? profile = null;
            if (!String.IsNullOrWhiteSpace(workflowProfileId))
            {
                profile = await _WorkflowProfiles.ResolveForVesselAsync(auth, vessel, workflowProfileId, token).ConfigureAwait(false);
                if (profile == null)
                    throw new KeyNotFoundException("The supplied workflow profile is not accessible for this vessel.");
            }

            return profile;
        }

        private CheckRun BuildImportedRun(AuthContext auth, Vessel vessel, WorkflowProfile? profile, CheckRunImportRequest request)
        {
            DateTime timestamp = request.CompletedUtc?.ToUniversalTime()
                ?? request.StartedUtc?.ToUniversalTime()
                ?? DateTime.UtcNow;
            string command = !String.IsNullOrWhiteSpace(request.Command)
                ? request.Command.Trim()
                : request.Type + " (external)";

            CheckRun run = new CheckRun
            {
                TenantId = vessel.TenantId,
                UserId = auth.UserId,
                WorkflowProfileId = profile?.Id,
                VesselId = vessel.Id,
                MissionId = request.MissionId,
                VoyageId = request.VoyageId,
                DeploymentId = request.DeploymentId,
                Label = request.Label,
                Type = request.Type,
                Source = CheckRunSourceEnum.External,
                Status = request.Status,
                ProviderName = NormalizeValue(request.ProviderName),
                ExternalId = NormalizeValue(request.ExternalId),
                ExternalUrl = NormalizeValue(request.ExternalUrl),
                EnvironmentName = NormalizeValue(request.EnvironmentName),
                Command = command,
                WorkingDirectory = vessel.WorkingDirectory,
                BranchName = NormalizeValue(request.BranchName),
                CommitHash = NormalizeValue(request.CommitHash),
                ExitCode = request.ExitCode,
                Output = request.Output,
                Summary = NormalizeValue(request.Summary),
                TestSummary = request.TestSummary ?? CheckRunParsingService.ParseTestSummary(request.Output),
                CoverageSummary = request.CoverageSummary,
                Artifacts = request.Artifacts ?? new List<CheckRunArtifact>(),
                DurationMs = request.DurationMs,
                StartedUtc = request.StartedUtc?.ToUniversalTime(),
                CompletedUtc = request.CompletedUtc?.ToUniversalTime(),
                CreatedUtc = timestamp,
                LastUpdateUtc = DateTime.UtcNow
            };

            if (String.IsNullOrWhiteSpace(run.Summary))
                run.Summary = BuildSummary(run, profile);

            return run;
        }

        private async Task<CheckRun?> FindImportedRunAsync(
            AuthContext auth,
            string vesselId,
            string? providerName,
            string? externalId,
            CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(providerName) || String.IsNullOrWhiteSpace(externalId))
                return null;

            CheckRunQuery query = BuildScopeQuery(auth);
            query.VesselId = vesselId;
            query.Source = CheckRunSourceEnum.External;
            query.ProviderName = providerName;
            query.ExternalId = externalId;
            query.MaxResults = 5;

            EnumerationResult<CheckRun> results = await _Database.CheckRuns.EnumerateAsync(query, token).ConfigureAwait(false);
            return results.Objects.FirstOrDefault();
        }

        private async Task<Vessel?> ReadAccessibleVesselAsync(AuthContext auth, string vesselId, CancellationToken token)
        {
            if (auth.IsAdmin)
                return await _Database.Vessels.ReadAsync(vesselId, token).ConfigureAwait(false);
            if (auth.IsTenantAdmin)
                return await _Database.Vessels.ReadAsync(auth.TenantId!, vesselId, token).ConfigureAwait(false);
            return await _Database.Vessels.ReadAsync(auth.TenantId!, auth.UserId!, vesselId, token).ConfigureAwait(false);
        }

        private async Task<CommandExecutionResult> ExecuteCommandAsync(string command, SecretRunMaterial? secrets, string workingDirectory, TimeSpan timeout, CancellationToken token)
        {
            bool isWindows = OperatingSystem.IsWindows();

            ProcessStartInfo startInfo = new ProcessStartInfo
            {
                FileName = isWindows ? "cmd.exe" : "/bin/sh",
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            if (isWindows)
            {
                startInfo.ArgumentList.Add("/c");
                startInfo.ArgumentList.Add(command);
            }
            else
            {
                startInfo.ArgumentList.Add("-lc");
                startInfo.ArgumentList.Add(command);
            }

            // Armada's variables stay with the Admiral (AG-8.5). What a grant gives is added for this command alone.
            LaunchEnvironment.Strip(startInfo.Environment);
            foreach (KeyValuePair<string, string> variable in secrets?.Environment ?? new Dictionary<string, string>()) startInfo.Environment[variable.Key] = variable.Value;

            using Process process = new Process
            {
                StartInfo = startInfo
            };

            if (!process.Start())
                throw new InvalidOperationException("Failed to start check command.");

            Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync();
            Task<string> stderrTask = process.StandardError.ReadToEndAsync();

            using CancellationTokenSource timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeoutCts.CancelAfter(timeout);

            try
            {
                await process.WaitForExitAsync(timeoutCts.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                try
                {
                    if (!process.HasExited)
                        process.Kill(true);
                }
                catch (Exception ex)
                {
                    _Logging.Debug(_Header + "could not stop timed out check command: " + ex.Message);
                }

                Task outputDrain = Task.WhenAll(stdoutTask, stderrTask);
                try
                {
                    await outputDrain.WaitAsync(_TimeoutOutputDrainLimit).ConfigureAwait(false);
                }
                catch (TimeoutException ex)
                {
                    _Logging.Debug(_Header + "timed out check command output drain stopped: " + ex.Message);
                }
                catch (Exception ex)
                {
                    _Logging.Debug(_Header + "could not drain timed out check command output: " + ex.Message);
                }

                string capturedStdout = stdoutTask.IsCompletedSuccessfully ? stdoutTask.Result : String.Empty;
                string capturedStderr = stderrTask.IsCompletedSuccessfully ? stderrTask.Result : String.Empty;
                return new CommandExecutionResult
                {
                    ExitCode = -1,
                    Output = AppendTimeoutMessage(
                        CombineOutput(capturedStdout, capturedStderr),
                        "Check command timed out after " + timeout.TotalMinutes.ToString("0") + " minutes.")
                };
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                try { if (!process.HasExited) process.Kill(true); }
                catch { }
                throw;
            }

            string stdout = await stdoutTask.ConfigureAwait(false);
            string stderr = await stderrTask.ConfigureAwait(false);
            string output = CombineOutput(stdout, stderr);

            _Logging.Debug(_Header + "command exited with code " + process.ExitCode + ": " + FirstNonEmptyLine(stderr, stdout));

            return new CommandExecutionResult
            {
                ExitCode = process.ExitCode,
                Output = output
            };
        }

        /// <summary>
        /// Run the check command through the host's login shell in the checkout (a Harbor, over its link).
        /// </summary>
        private async Task<CommandExecutionResult> ExecuteOnHostAsync(VesselHost host, SecretRunMaterial? secrets, string command, string label, TimeSpan timeout, CancellationToken token)
        {
            int timeoutMs = Convert.ToInt32(Math.Min(timeout.TotalMilliseconds, Int32.MaxValue));
            HostCommandRequest request = host.BuildShellCommand(command, timeoutMs, true);
            request.Kind = HostCommandKindEnum.CheckRun;
            request.Label = label;
            if (host.IsHarbor) request.Secrets = secrets?.ForHarbor.ToList();
            else request.SecretMaterial = secrets;
            HostCommandResult result = await host.Commands.RunAsync(request, token).ConfigureAwait(false);
            if (result.TimedOut)
            {
                return new CommandExecutionResult
                {
                    ExitCode = result.ExitCode == 0 ? -1 : result.ExitCode,
                    Output = AppendTimeoutMessage(
                        CombineOutput(result.StandardOutput, result.StandardError),
                        "Check command timed out after " + timeout.TotalMinutes.ToString("0") + " minutes on " + host.HostLabel + ".")
                };
            }

            _Logging.Debug(_Header + "command on " + host.HostLabel + " exited with code " + result.ExitCode + ": " + FirstNonEmptyLine(result.StandardError, result.StandardOutput));
            return new CommandExecutionResult
            {
                ExitCode = result.ExitCode,
                Output = CombineOutput(result.StandardOutput, result.StandardError)
            };
        }

        /// <summary>
        /// Stat the expected artifacts in the checkout on a Harbor. Sizes and write times are the Harbor's own; a write
        /// time the Harbor does not report stays null.
        /// </summary>
        private async Task<List<CheckRunArtifact>> StatHarborArtifactsAsync(VesselHost host, List<string>? expectedArtifacts, CancellationToken token)
        {
            List<CheckRunArtifact> artifacts = new List<CheckRunArtifact>();
            foreach (string relativePath in (expectedArtifacts ?? new List<string>()).Where(path => !String.IsNullOrWhiteSpace(path)))
            {
                try
                {
                    VesselCheckoutFileInfo info = await host.Files.StatAsync(relativePath, token).ConfigureAwait(false);
                    if (!info.Exists || info.IsDirectory) continue;
                    artifacts.Add(new CheckRunArtifact
                    {
                        Path = relativePath.Replace('\\', '/'),
                        SizeBytes = info.SizeBytes ?? 0,
                        LastWriteUtc = info.LastWriteUtc
                    });
                }
                catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException || ex is InvalidOperationException)
                {
                    _Logging.Debug(_Header + "artifact " + relativePath + " on " + host.HostLabel + " skipped: " + ex.Message);
                }
            }

            return artifacts;
        }

        /// <summary>
        /// Collect the expected artifacts from the checkout on a Harbor and parse test and coverage results from the ones
        /// this run wrote (new, or changed since <paramref name="artifactsBefore"/>): those are copied (up to 16 MB each)
        /// into a temporary folder here and parsed exactly as artifacts on the Admiral host are.
        /// </summary>
        private async Task ParseHarborResultsAsync(
            VesselHost host,
            CheckRun run,
            List<string>? expectedArtifacts,
            List<CheckRunArtifact> artifactsBefore,
            CancellationToken token)
        {
            string copyRoot = Path.Combine(Path.GetTempPath(), "armada-check-" + Guid.NewGuid().ToString("N"));
            try
            {
                run.Artifacts = await StatHarborArtifactsAsync(host, expectedArtifacts, token).ConfigureAwait(false);
                List<CheckRunArtifact> written = CheckRunArtifactChanges.SelectWrittenDuringRun(artifactsBefore, run.Artifacts);
                foreach (CheckRunArtifact artifact in written)
                {
                    try
                    {
                        if ((artifact.SizeBytes ?? 0) > _MaxArtifactCopyBytes) continue;
                        string? text = await host.Files.ReadTextAsync(artifact.Path, _MaxArtifactCopyBytes, token).ConfigureAwait(false);
                        if (text == null) continue;
                        string local = Path.GetFullPath(Path.Combine(copyRoot, artifact.Path.Replace('/', Path.DirectorySeparatorChar)));
                        if (!PathContainment.IsInside(copyRoot, local)) continue;
                        Directory.CreateDirectory(Path.GetDirectoryName(local)!);
                        await File.WriteAllTextAsync(local, text, token).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException || ex is InvalidOperationException)
                    {
                        _Logging.Debug(_Header + "artifact " + artifact.Path + " on " + host.HostLabel + " skipped: " + ex.Message);
                    }
                }

                string? parseRoot = Directory.Exists(copyRoot) ? copyRoot : null;
                run.TestSummary = CheckRunParsingService.ParseTestSummary(run.Output, parseRoot, written);
                run.CoverageSummary = CheckRunParsingService.ParseCoverageSummary(parseRoot, written);
            }
            finally
            {
                try
                {
                    if (Directory.Exists(copyRoot)) Directory.Delete(copyRoot, true);
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                {
                    _Logging.Debug(_Header + "could not delete " + copyRoot + ": " + ex.Message);
                }
            }
        }

        private static string CombineOutput(string stdout, string stderr)
        {
            string trimmedStdout = stdout?.Trim() ?? String.Empty;
            string trimmedStderr = stderr?.Trim() ?? String.Empty;

            if (String.IsNullOrWhiteSpace(trimmedStderr)) return trimmedStdout;
            if (String.IsNullOrWhiteSpace(trimmedStdout)) return trimmedStderr;
            return trimmedStdout + Environment.NewLine + Environment.NewLine + "--- STDERR ---" + Environment.NewLine + trimmedStderr;
        }

        private static string AppendTimeoutMessage(string output, string timeoutMessage)
        {
            return String.IsNullOrWhiteSpace(output)
                ? timeoutMessage
                : output + Environment.NewLine + Environment.NewLine + timeoutMessage;
        }

        private static string FirstNonEmptyLine(string? primary, string? secondary)
        {
            foreach (string source in new[] { primary ?? String.Empty, secondary ?? String.Empty })
            {
                foreach (string line in source.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string trimmed = line.Trim();
                    if (!String.IsNullOrWhiteSpace(trimmed))
                        return trimmed;
                }
            }

            return String.Empty;
        }

        private static List<CheckRunArtifact> CollectArtifacts(string workingDirectory, List<string>? expectedArtifacts)
        {
            List<CheckRunArtifact> results = new List<CheckRunArtifact>();
            if (String.IsNullOrWhiteSpace(workingDirectory) || expectedArtifacts == null) return results;

            string root = Path.GetFullPath(workingDirectory);
            foreach (string relativePath in expectedArtifacts.Where(path => !String.IsNullOrWhiteSpace(path)))
            {
                try
                {
                    string fullPath = Path.GetFullPath(Path.Combine(root, relativePath));
                    if (!PathContainment.IsInside(root, fullPath)) continue;
                    if (!File.Exists(fullPath)) continue;

                    FileInfo info = new FileInfo(fullPath);
                    results.Add(new CheckRunArtifact
                    {
                        Path = relativePath.Replace('\\', '/'),
                        SizeBytes = info.Length,
                        LastWriteUtc = info.LastWriteTimeUtc
                    });
                }
                catch
                {
                }
            }

            return results;
        }

        private static string BuildSummary(CheckRun run, WorkflowProfile? profile)
        {
            string label = !String.IsNullOrWhiteSpace(run.Label)
                ? run.Label!
                : run.Type.ToString();

            string? testDetails = BuildTestSummaryText(run.TestSummary);
            string? coverageDetails = BuildCoverageSummaryText(run.CoverageSummary);

            if (run.Status == CheckRunStatusEnum.Passed)
            {
                List<string> parts = new List<string>();
                if (!String.IsNullOrWhiteSpace(testDetails))
                    parts.Add(testDetails);
                if (run.Artifacts.Count > 0)
                    parts.Add("collected " + run.Artifacts.Count + " artifact(s)");
                if (!String.IsNullOrWhiteSpace(coverageDetails))
                    parts.Add(coverageDetails);

                if (parts.Count > 0)
                    return label + " passed. " + String.Join("; ", parts) + ".";
                return label + " passed.";
            }

            if (!String.IsNullOrWhiteSpace(testDetails))
            {
                if (!String.IsNullOrWhiteSpace(coverageDetails))
                    return label + " failed. " + testDetails + "; " + coverageDetails + ".";
                return label + " failed. " + testDetails + ".";
            }

            string details = FirstNonEmptyLine(run.Output, null);
            if (String.IsNullOrWhiteSpace(details))
                details = "Exit code " + (run.ExitCode?.ToString() ?? "unknown");

            return label + " failed. " + details;
        }

        private static string? BuildTestSummaryText(CheckRunTestSummary? summary)
        {
            if (summary == null)
                return null;

            List<string> parts = new List<string>();
            if (summary.Passed.HasValue)
                parts.Add(summary.Passed.Value + " passed");
            if (summary.Failed.HasValue)
                parts.Add(summary.Failed.Value + " failed");
            if (summary.Skipped.HasValue && summary.Skipped.Value > 0)
                parts.Add(summary.Skipped.Value + " skipped");
            if (summary.Total.HasValue)
                parts.Add(summary.Total.Value + " total");
            if (summary.DurationMs.HasValue)
                parts.Add("in " + FormatDuration(summary.DurationMs.Value));

            return parts.Count > 0 ? String.Join(", ", parts) : null;
        }

        private static string? BuildCoverageSummaryText(CheckRunCoverageSummary? summary)
        {
            if (summary == null)
                return null;

            if (summary.Lines?.Percentage.HasValue == true)
                return "line coverage " + summary.Lines.Percentage.Value.ToString("0.##") + "%";
            if (summary.Statements?.Percentage.HasValue == true)
                return "statement coverage " + summary.Statements.Percentage.Value.ToString("0.##") + "%";
            if (summary.Functions?.Percentage.HasValue == true)
                return "function coverage " + summary.Functions.Percentage.Value.ToString("0.##") + "%";
            if (summary.Branches?.Percentage.HasValue == true)
                return "branch coverage " + summary.Branches.Percentage.Value.ToString("0.##") + "%";
            return null;
        }

        private static string FormatDuration(long durationMs)
        {
            if (durationMs < 1000)
                return durationMs + " ms";

            TimeSpan duration = TimeSpan.FromMilliseconds(durationMs);
            if (duration.TotalMinutes >= 1)
                return duration.TotalMinutes.ToString("0.##") + " min";

            return duration.TotalSeconds.ToString("0.##") + " s";
        }

        private static string? NormalizeValue(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private sealed class CommandExecutionResult
        {
            public int ExitCode { get; set; } = -1;
            public string Output { get; set; } = String.Empty;
        }
    }
}
