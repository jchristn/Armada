namespace Armada.Core.Services.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Opens and follows the update work that a release causes in the repositories that depend on it (AG-8.16,
    /// docs/PUBLISHING.md). Two rules hold whatever an agent asks for. Every update is a lineage caused by the release, so all
    /// of it counts on one root. And an update is never a release: a repository whose pipeline publishes is left for a person, a
    /// repository that was released earlier in the chain is left for a person, and a release from inside a chain needs an
    /// approval of its own (<see cref="ReleaseRefusalAsync"/>). Thread safe.
    /// </summary>
    public class PropagationService : IDependentUpdates
    {
        /// <summary>
        /// Most open propagations that one pass moves forward.
        /// </summary>
        public const int MaxOpenPerPass = 100;

        /// <summary>
        /// Name of the fleet action runs a propagation starts.
        /// </summary>
        public const string ActionName = "Dependent updates";

        private const int _MaxChain = 256;
        private static readonly Regex _Version = new Regex(@"^[A-Za-z0-9][A-Za-z0-9._+-]{0,99}$", RegexOptions.Compiled);
        private readonly string _Header = "[PropagationService] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly LineageContext _Lineages;
        private readonly FleetDependencyService _Dependencies;
        private readonly FleetActionService _FleetActions;
        private readonly SemaphoreSlim _Pass = new SemaphoreSlim(1, 1);

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Settings; the fan-out width is read when a propagation opens.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="lineages">Opens the lineages of updates.</param>
        /// <param name="dependencies">Who depends on whom.</param>
        /// <param name="fleetActions">Dispatches updates.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public PropagationService(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging, LineageContext lineages, FleetDependencyService dependencies, FleetActionService fleetActions)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Lineages = lineages ?? throw new ArgumentNullException(nameof(lineages));
            _Dependencies = dependencies ?? throw new ArgumentNullException(nameof(dependencies));
            _FleetActions = fleetActions ?? throw new ArgumentNullException(nameof(fleetActions));
        }

        /// <inheritdoc />
        public async Task<Propagation> OpenAsync(PropagationOpening opening, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(opening);
            Release release = await _Database.Releases.ReadAsync(opening.ReleaseId, new ReleaseQuery { TenantId = opening.TenantId }, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Release not found: " + opening.ReleaseId);
            Propagation? before = await _Database.Propagations.ReadByReleaseAsync(opening.TenantId, release.Id, token).ConfigureAwait(false);
            if (before != null) return before;
            if (release.Status != ReleaseStatusEnum.Shipped) throw new InvalidOperationException("Release " + release.Id + " is " + release.Status + ". Its dependents are updated once it has shipped.");
            Vessel vessel = (release.VesselId == null ? null : await _Database.Vessels.ReadAsync(opening.TenantId, release.VesselId, token).ConfigureAwait(false)) ?? throw new KeyNotFoundException("The vessel of release " + release.Id + " was not found.");

            // The version goes into the brief of every update, so it has to be a version and not a sentence.
            if (release.Version == null || !_Version.IsMatch(release.Version)) throw new InvalidOperationException("Release " + release.Id + " has no version that a manifest could ask for.");

            LineagePosition cause = await CauseAsync(opening, release, vessel, token).ConfigureAwait(false);
            Lineage causeLineage = (await _Database.Lineages.ReadAsync(cause.LineageId, token).ConfigureAwait(false))!;
            Employee? employee = opening.EmployeeId == null ? null : await _Database.Employees.ReadAsync(opening.TenantId, opening.EmployeeId, token).ConfigureAwait(false);
            List<Employee> above = employee == null ? new List<Employee>() : await _Database.Employees.EnumerateChainAsync(opening.TenantId, employee.Id, token).ConfigureAwait(false);
            Propagation propagation = new Propagation
            {
                TenantId = opening.TenantId, ReleaseId = release.Id, SourceVesselId = vessel.Id, SourceVesselName = vessel.Name, Version = release.Version,
                CauseLineageId = cause.LineageId, RootLineageId = causeLineage.RootLineageId, Hop = cause.Hop + 1, Depth = cause.Depth + 1, BatchWidth = Width(),
                EmployeeId = employee?.Id, RevisionId = employee?.CurrentRevisionId, ExecutiveId = above.FirstOrDefault(e => e.ParentEmployeeId == null)?.Id,
                UserId = opening.UserId ?? release.UserId ?? vessel.UserId
            };
            propagation.Targets = await TargetsAsync(opening.TenantId, vessel.Id, opening.Packages, cause.LineageId, propagation.Packages, token).ConfigureAwait(false);
            foreach (PropagationTarget target in propagation.Targets) target.PropagationId = propagation.Id;
            propagation.TargetCount = propagation.Targets.Count;
            propagation.LeftForPersonCount = propagation.Targets.Count(t => t.State == PropagationTargetStateEnum.LeftForPerson);
            Settle(propagation);
            if (!await _Database.Propagations.TryCreateAsync(propagation, token).ConfigureAwait(false))
                return (await _Database.Propagations.ReadByReleaseAsync(opening.TenantId, release.Id, token).ConfigureAwait(false))!;

            _Database.Changes.Raise(new RecordChange(RecordChange.PropagationChanged, propagation.TenantId, propagation.Id));
            PublishingTelemetry.RecordPropagation(propagation);
            await RecordAsync(propagation, "propagation.opened", "Release " + release.Id + " of " + vessel.Name + " " + release.Version + " opened updates in " + propagation.TargetCount + " repositories; " + propagation.LeftForPersonCount + " are left for a person.", token).ConfigureAwait(false);
            _Logging.Info(_Header + "opened " + propagation.Id + " for release " + release.Id + ": " + propagation.TargetCount + " targets, " + propagation.LeftForPersonCount + " left for a person");

            if (propagation.State == PropagationStateEnum.Open) await AdvanceOneAsync(propagation.Id, propagation.TenantId, token).ConfigureAwait(false);
            return (await _Database.Propagations.ReadAsync(propagation.TenantId, propagation.Id, token).ConfigureAwait(false))!;
        }

        /// <inheritdoc />
        public Task<List<PropagationTarget>> PreviewAsync(string tenantId, string vesselId, IReadOnlyCollection<string>? packages, string? lineageId, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(vesselId)) throw new ArgumentNullException(nameof(vesselId));
            return TargetsAsync(tenantId, vesselId, packages, lineageId, new List<string>(), token);
        }

        /// <inheritdoc />
        public async Task<string?> ReleaseRefusalAsync(string tenantId, string vesselId, string? version, string? lineageId, ReleaseApprovalFacts? approval, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            if (String.IsNullOrEmpty(vesselId)) throw new ArgumentNullException(nameof(vesselId));
            PropagationTarget? target = null;
            foreach (string lineage in await ChainAsync(lineageId, token).ConfigureAwait(false))
            {
                // The nearest one counts: the update this run belongs to, not one further up.
                target = await _Database.Propagations.FindTargetByLineageAsync(lineage, token).ConfigureAwait(false);
                if (target != null) break;
            }

            if (target == null) return null;
            Propagation? propagation = await _Database.Propagations.ReadAsync(target.TenantId, target.PropagationId, token).ConfigureAwait(false);
            string from = "This run belongs to an update that the release of " + (propagation?.SourceVesselName ?? "another repository") + " " + propagation?.Version + " opened. ";
            const string ask = " Propose the version and let a person approve it.";
            if (approval == null || String.IsNullOrEmpty(approval.ApprovedByUserId)) return from + "That release does not approve this one, which needs an approval of its own." + ask;
            if (approval.TenantId != tenantId || approval.VesselId != vesselId) return from + "The approval is for another vessel." + ask;
            if (version == null || !String.Equals(approval.Version, version, StringComparison.Ordinal)) return from + "The approval is for version " + approval.Version + " and not for " + (version ?? "this one") + "." + ask;
            if (approval.ApprovedUtc < target.CreatedUtc) return from + "The approval is older than the update." + ask;
            if (!(await ChainAsync(approval.LineageId, token).ConfigureAwait(false)).Contains(target.LineageId!)) return from + "The approval was given for other work." + ask;
            return null;
        }

        /// <summary>
        /// Whether a duty is the Release duty. By name, because the duty arrives with the Release pipeline (AG-8.10).
        /// </summary>
        /// <param name="duty">Duty, or null.</param>
        /// <returns>True when it is.</returns>
        public static bool IsRelease(DutyEnum? duty)
        {
            return String.Equals(duty?.ToString(), "Release", StringComparison.Ordinal);
        }

        /// <summary>
        /// Record that a person took care of the repositories a propagation left for them.
        /// </summary>
        /// <param name="propagation">The propagation with its targets, changed.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The propagation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the propagation is null.</exception>
        public async Task<Propagation> SettleLeftAsync(Propagation propagation, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(propagation);
            List<PropagationTarget> left = propagation.Targets.Where(t => t.State == PropagationTargetStateEnum.LeftForPerson).ToList();
            if (left.Count == 0 && propagation.LeftForPersonCount == 0) return propagation;
            foreach (PropagationTarget target in left) await FinishAsync(target, PropagationTargetStateEnum.Skipped, "A person took care of it.", token).ConfigureAwait(false);
            propagation.LeftForPersonCount = 0;
            if (propagation.State == PropagationStateEnum.Completed) Settle(propagation);
            propagation.LastUpdateUtc = DateTime.UtcNow;
            await _Database.Propagations.UpdateAsync(propagation, token).ConfigureAwait(false);
            _Database.Changes.Raise(new RecordChange(RecordChange.PropagationChanged, propagation.TenantId, propagation.Id));
            await RecordAsync(propagation, "propagation.settled", "A person took care of " + String.Join(", ", left.Select(t => t.VesselName)) + ".", token).ConfigureAwait(false);
            return propagation;
        }

        /// <summary>
        /// One page of propagations, without their targets.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="query">Paging and filters.</param>
        /// <param name="releaseId">Release, or null for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        public Task<EnumerationResult<Propagation>> EnumerateAsync(string? tenantId, EnumerationQuery query, string? releaseId, CancellationToken token = default)
        {
            return _Database.Propagations.EnumerateAsync(query, tenantId, releaseId, token);
        }

        /// <summary>
        /// Move every open propagation forward: take in how its updates ended, and start the next batch when the one before it
        /// has finished. Runs with the health check, after the fleet action runs were followed.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task AdvanceAsync(CancellationToken token = default)
        {
            foreach (Propagation propagation in await _Database.Propagations.ListOpenAsync(MaxOpenPerPass, token).ConfigureAwait(false))
            {
                try
                {
                    await AdvanceOneAsync(propagation.Id, propagation.TenantId, token).ConfigureAwait(false);
                }
                catch (Exception e) when (!(e is OperationCanceledException))
                {
                    _Logging.Warn(_Header + "could not move " + propagation.Id + " forward: " + e.Message);
                }
            }
        }

        private async Task AdvanceOneAsync(string id, string tenantId, CancellationToken token)
        {
            // Two passes at once could start one batch twice.
            await _Pass.WaitAsync(token).ConfigureAwait(false);
            try
            {
                Propagation? propagation = await _Database.Propagations.ReadAsync(tenantId, id, token).ConfigureAwait(false);
                if (propagation == null || propagation.State != PropagationStateEnum.Open) return;
                foreach (PropagationTarget target in propagation.Targets.Where(t => t.LineageId != null && !Finished(t))) await FollowAsync(target, token).ConfigureAwait(false);

                List<PropagationTarget> open = propagation.Targets.Where(t => !Finished(t)).ToList();
                if (open.Count > 0)
                {
                    int batch = open.Min(t => t.Batch);
                    List<PropagationTarget> next = open.Where(t => t.Batch == batch && t.State == PropagationTargetStateEnum.Waiting).ToList();
                    if (next.Count > 0) await StartAsync(propagation, next, token).ConfigureAwait(false);
                }

                Settle(propagation);
                propagation.LastUpdateUtc = DateTime.UtcNow;
                await _Database.Propagations.UpdateAsync(propagation, token).ConfigureAwait(false);
                _Database.Changes.Raise(new RecordChange(RecordChange.PropagationChanged, propagation.TenantId, propagation.Id));
                if (propagation.State == PropagationStateEnum.Completed) await RecordAsync(propagation, "propagation.completed", propagation.Message!, token).ConfigureAwait(false);
            }
            finally
            {
                _Pass.Release();
            }
        }

        private async Task FollowAsync(PropagationTarget target, CancellationToken token)
        {
            FleetActionRunTarget? run = await _Database.FleetActionRunTargets.FindByLineageAsync(target.LineageId!, token).ConfigureAwait(false);
            if (run == null)
            {
                // Waiting with a lineage and no run: the Admiral stopped between the two, and the next batch start uses the lineage.
                if (target.State == PropagationTargetStateEnum.Running) await FinishAsync(target, PropagationTargetStateEnum.Failed, "Its fleet action run was deleted. Check the vessel.", token).ConfigureAwait(false);
                return;
            }

            target.FleetActionRunId = run.RunId;
            target.VoyageId = run.VoyageId;
            switch (run.Status)
            {
                case FleetActionTargetStatusEnum.Succeeded:
                    await FinishAsync(target, PropagationTargetStateEnum.Updated, null, token).ConfigureAwait(false);
                    break;
                case FleetActionTargetStatusEnum.Skipped:
                    await FinishAsync(target, PropagationTargetStateEnum.Skipped, run.ErrorText ?? run.SkipReason ?? "Skipped by its fleet action run.", token).ConfigureAwait(false);
                    break;
                case FleetActionTargetStatusEnum.Failed:
                case FleetActionTargetStatusEnum.Cancelled:
                    await FinishAsync(target, PropagationTargetStateEnum.Failed, run.ErrorText ?? run.FailureReason ?? "The update was " + (run.Status == FleetActionTargetStatusEnum.Cancelled ? "cancelled." : "not finished."), token).ConfigureAwait(false);
                    break;
                default:
                    target.State = PropagationTargetStateEnum.Running;
                    target.Message = null;
                    await SaveAsync(target, token).ConfigureAwait(false);
                    break;
            }
        }

        private async Task StartAsync(Propagation propagation, List<PropagationTarget> targets, CancellationToken token)
        {
            FleetActionRunRequest request = new FleetActionRunRequest
            {
                Concurrency = propagation.BatchWidth,
                Definition = new FleetActionUpsertRequest { Name = ActionName, Kind = FleetActionKindEnum.Mission, PromptTemplate = Brief(propagation) }
            };
            List<PropagationTarget> ready = new List<PropagationTarget>();
            foreach (PropagationTarget target in targets)
            {
                if (await _Database.Vessels.ReadAsync(propagation.TenantId, target.VesselId, token).ConfigureAwait(false) == null)
                {
                    await FinishAsync(target, PropagationTargetStateEnum.Skipped, "The vessel no longer exists.", token).ConfigureAwait(false);
                    continue;
                }

                // The pipeline can have changed since the propagation opened.
                if (await PublishesAsync(propagation.TenantId, target.VesselId, token).ConfigureAwait(false))
                {
                    Leave(target, PropagationHoldReasonEnum.PipelinePublishes, _PipelinePublishes);
                    propagation.LeftForPersonCount++;
                    await SaveAsync(target, token).ConfigureAwait(false);
                    continue;
                }

                try
                {
                    if (target.LineageId == null)
                    {
                        LineageOpening opening = new LineageOpening
                        {
                            TenantId = propagation.TenantId, RootKind = LineageRootKindEnum.Release, RootReference = propagation.ReleaseId, RootEmployeeId = propagation.EmployeeId,
                            Cause = new LineagePosition { LineageId = propagation.CauseLineageId, Hop = propagation.Hop, Depth = propagation.Depth }
                        };
                        if (propagation.UserId != null) opening.UserIds.Add(propagation.UserId);
                        target.LineageId = (await _Lineages.OpenAsync(opening, token).ConfigureAwait(false)).Id;

                        // Stored before the run starts, so a restart finds the run by its lineage and starts no second one.
                        await SaveAsync(target, token).ConfigureAwait(false);
                    }
                }
                catch (Exception e) when (e is FrozenException || e is GuardTrippedException)
                {
                    target.Message = e.Message;
                    await SaveAsync(target, token).ConfigureAwait(false);
                    break;
                }

                request.VesselIds.Add(target.VesselId);
                request.LineageIds[target.VesselId] = target.LineageId;
                ready.Add(target);
            }

            if (ready.Count == 0) return;

            // The organization that released updates what depends on it: its nearest Build employee, or the built-in one.
            StageEmployeeResolution builder = await new StageEmployeeResolver(_Database).ResolveAsync(new StageEmployeeRequest
            {
                TenantId = propagation.TenantId, UserId = propagation.UserId, Duty = DutyEnum.Build, DispatchingEmployeeId = propagation.ExecutiveId ?? propagation.EmployeeId
            }, token).ConfigureAwait(false);
            if (builder.Employee != null) request.Definition.Employee = builder.Employee.Id;
            request.Definition.Duty = DutyEnum.Build;
            AuthContext caller = AuthContext.Authenticated(propagation.TenantId, propagation.UserId ?? Constants.DefaultUserId, false, false, "Propagation");
            try
            {
                FleetActionRun run = await _FleetActions.StartRunAsync(caller, null, request, token).ConfigureAwait(false);
                foreach (PropagationTarget target in ready)
                {
                    target.State = PropagationTargetStateEnum.Running;
                    target.FleetActionRunId = run.Id;
                    target.Message = null;
                    await SaveAsync(target, token).ConfigureAwait(false);
                }
            }
            catch (FrozenException e)
            {
                foreach (PropagationTarget target in ready)
                {
                    target.Message = e.Message;
                    await SaveAsync(target, token).ConfigureAwait(false);
                }
            }
        }

        private static bool IsPackage(FleetPackage package, string name)
        {
            return PackageNames.KeyOf(package.Ecosystem, name) == PackageNames.KeyOf(package.Ecosystem, package.Name);
        }

        private async Task<List<PropagationTarget>> TargetsAsync(string tenantId, string vesselId, IReadOnlyCollection<string>? packages, string? lineageId, List<string> published, CancellationToken token)
        {
            await _Dependencies.ScanAsync(tenantId, null, DateTime.UtcNow - FleetDependencyService.FreshFor, token).ConfigureAwait(false);
            List<FleetPackage> own = await _Database.FleetDependencies.ListPackagesAsync(tenantId, vesselId, token).ConfigureAwait(false);
            HashSet<string> wanted = new HashSet<string>((packages ?? Array.Empty<string>()).Where(p => !String.IsNullOrWhiteSpace(p)).Select(p => p.Trim()), StringComparer.OrdinalIgnoreCase);
            if (wanted.Any(w => !own.Any(p => IsPackage(p, w))))
            {
                await _Dependencies.RefreshAsync(tenantId, vesselId, token).ConfigureAwait(false);
                own = await _Database.FleetDependencies.ListPackagesAsync(tenantId, vesselId, token).ConfigureAwait(false);
            }

            List<FleetPackage> released = own.Where(p => wanted.Count == 0 || wanted.Any(w => IsPackage(p, w))).ToList();
            string? unknown = wanted.FirstOrDefault(w => !released.Any(p => IsPackage(p, w)));
            if (unknown != null) throw new ArgumentException("The vessel does not publish a package named " + unknown + ".", nameof(packages));
            published.AddRange(released.Select(p => p.Name).Distinct(StringComparer.Ordinal));
            HashSet<string> keys = released.Select(p => p.Ecosystem + "|" + PackageNames.KeyOf(p.Ecosystem, p.Name)).ToHashSet(StringComparer.Ordinal);

            List<FleetDependency> rows = await _Database.FleetDependencies.ListInternalAsync(tenantId, token).ConfigureAwait(false);
            FleetDependencyGraph graph = new FleetDependencyGraph(rows);
            List<IGrouping<string, FleetDependency>> users = rows.Where(r => r.PublisherVesselId == vesselId && keys.Contains(r.Ecosystem + "|" + PackageNames.KeyOf(r.Ecosystem, r.PackageName))).GroupBy(r => r.VesselId).ToList();
            if (users.Count > PropagationLimits.MaxTargets) throw new CollectionLimitExceededException("Targets", PropagationLimits.MaxTargets, users.Count, "The release would update " + users.Count + " repositories and one propagation holds at most " + PropagationLimits.MaxTargets + ". Name fewer packages.");
            HashSet<string> releasedBefore = await ReleasedInChainAsync(lineageId, token).ConfigureAwait(false);
            Dictionary<string, int> levels = graph.LevelsOf(users.Select(u => u.Key).ToList());
            Dictionary<string, string> names = rows.Where(r => r.VesselName != null).GroupBy(r => r.VesselId).ToDictionary(g => g.Key, g => g.First().VesselName!, StringComparer.Ordinal);

            List<PropagationTarget> targets = new List<PropagationTarget>();
            int width = Width();
            int batch = -1;
            int level = -1;
            int inBatch = 0;
            foreach (IGrouping<string, FleetDependency> user in users.OrderBy(u => levels[u.Key]).ThenBy(u => names[u.Key], StringComparer.Ordinal).ThenBy(u => u.Key, StringComparer.Ordinal))
            {
                string uses = String.Join(", ", user.Select(r => r.PackageName + (r.VersionSpec == null ? "" : " " + r.VersionSpec)).Distinct(StringComparer.Ordinal));
                PropagationTarget target = new PropagationTarget { TenantId = tenantId, VesselId = user.Key, VesselName = names[user.Key], Position = targets.Count, Uses = uses.Length > 2000 ? uses.Substring(0, 2000) : uses };
                if (releasedBefore.Contains(user.Key))
                    Leave(target, PropagationHoldReasonEnum.PropagatesBack, "It was released earlier in the chain that led here, so updating it could release it again and go round.");
                else if (graph.SameCycle(vesselId, user.Key) || graph.InCycle(user.Key))
                    Leave(target, PropagationHoldReasonEnum.Cycle, "It is in a circle of repositories that depend on each other, with " + String.Join(", ", graph.CycleOf(user.Key).Take(10).Select(v => names.TryGetValue(v, out string? name) ? name : v)) + ".");
                else if (await PublishesAsync(tenantId, user.Key, token).ConfigureAwait(false))
                    Leave(target, PropagationHoldReasonEnum.PipelinePublishes, _PipelinePublishes);

                // A batch holds one level and no more than the width. What is left for a person takes no place in it.
                if (batch < 0 || levels[user.Key] != level || (inBatch >= width && target.State == PropagationTargetStateEnum.Waiting)) { batch++; inBatch = 0; level = levels[user.Key]; }
                if (target.State == PropagationTargetStateEnum.Waiting) inBatch++;
                target.Batch = batch;
                targets.Add(target);
            }

            return targets;
        }

        private const string _PipelinePublishes = "Its default pipeline has a Release stage, so an update would go on to publish it. Update it with another pipeline, or approve its release.";

        private async Task<LineagePosition> CauseAsync(PropagationOpening opening, Release release, Vessel vessel, CancellationToken token)
        {
            List<LineagePosition> candidates = new List<LineagePosition>();
            if (opening.Cause != null) candidates.Add(opening.Cause);

            // A release that links the missions of an update belongs to that chain even when somebody else opens its propagation.
            foreach (string missionId in release.MissionIds)
            {
                Mission? mission = await _Database.Missions.ReadAsync(opening.TenantId, missionId, token).ConfigureAwait(false);
                if (!String.IsNullOrEmpty(mission?.LineageId) && !candidates.Any(c => c.LineageId == mission.LineageId && c.Hop >= mission.Hop)) candidates.Add(LineageContext.Of(mission));
            }

            LineagePosition? found = null;
            foreach (LineagePosition candidate in candidates)
            {
                Lineage? lineage = await _Database.Lineages.ReadAsync(candidate.LineageId, token).ConfigureAwait(false);
                if (lineage == null || lineage.TenantId != opening.TenantId) continue;
                found ??= candidate;
                if ((await ReleasedInChainAsync(candidate.LineageId, token).ConfigureAwait(false)).Count > 0) return candidate;
            }

            if (found != null) return found;
            LineageOpening root = new LineageOpening { TenantId = opening.TenantId, RootReference = release.Id };
            string? person = opening.UserId ?? release.UserId ?? vessel.UserId;
            if (person != null) root.UserIds.Add(person);
            return new LineagePosition { LineageId = (await _Lineages.OpenAsync(root, token).ConfigureAwait(false)).Id };
        }

        /// <summary>
        /// The vessels whose releases led to a lineage: the source of every propagation that the lineage, or one that caused it,
        /// is an update of.
        /// </summary>
        private async Task<HashSet<string>> ReleasedInChainAsync(string? lineageId, CancellationToken token)
        {
            HashSet<string> vessels = new HashSet<string>(StringComparer.Ordinal);
            foreach (string lineage in await ChainAsync(lineageId, token).ConfigureAwait(false))
            {
                PropagationTarget? target = await _Database.Propagations.FindTargetByLineageAsync(lineage, token).ConfigureAwait(false);
                Propagation? propagation = target == null ? null : await _Database.Propagations.ReadAsync(target.TenantId, target.PropagationId, token).ConfigureAwait(false);
                if (propagation != null) vessels.Add(propagation.SourceVesselId);
            }

            return vessels;
        }

        private async Task<List<string>> ChainAsync(string? lineageId, CancellationToken token)
        {
            List<string> chain = new List<string>();
            string? next = lineageId;
            while (!String.IsNullOrEmpty(next) && !chain.Contains(next))
            {
                // Longer than any guard allows. Stopping here would hide a propagation, so it is refused instead.
                if (chain.Count == _MaxChain) throw new InvalidOperationException("More than " + _MaxChain + " lineages led to " + lineageId + ".");
                chain.Add(next);
                next = (await _Database.Lineages.ReadAsync(next, token).ConfigureAwait(false))?.CausedByLineageId;
            }

            return chain;
        }

        private async Task<bool> PublishesAsync(string tenantId, string vesselId, CancellationToken token)
        {
            Vessel? vessel = await _Database.Vessels.ReadAsync(tenantId, vesselId, token).ConfigureAwait(false);
            if (vessel == null) return false;

            // The order in which a dispatch without a pipeline of its own resolves one: the vessel's, then its fleet's.
            Pipeline? pipeline = String.IsNullOrEmpty(vessel.DefaultPipelineId) ? null : await _Database.Pipelines.ReadAsync(vessel.DefaultPipelineId, token).ConfigureAwait(false);
            if (pipeline == null && !String.IsNullOrEmpty(vessel.FleetId))
            {
                Fleet? fleet = await _Database.Fleets.ReadAsync(tenantId, vessel.FleetId, token).ConfigureAwait(false);
                pipeline = String.IsNullOrEmpty(fleet?.DefaultPipelineId) ? null : await _Database.Pipelines.ReadAsync(fleet.DefaultPipelineId, token).ConfigureAwait(false);
            }

            foreach (PipelineStage stage in pipeline?.Stages ?? new List<PipelineStage>())
            {
                Employee? employee = String.IsNullOrEmpty(stage.EmployeeName) ? null : await _Database.Employees.ReadByNameAsync(tenantId, stage.EmployeeName, token).ConfigureAwait(false);
                List<DutyEnum> duties = stage.Duty != null ? new List<DutyEnum> { StageEmployeeResolver.DutyOfStage(stage, employee) } : employee?.Duties ?? new List<DutyEnum>();
                if (duties.Any(d => IsRelease(d))) return true;
            }

            return false;
        }

        private static string Brief(Propagation propagation)
        {
            return "Update this repository to version " + propagation.Version + " of what " + propagation.SourceVesselName.Replace("{", "").Replace("}", "") + " released: " + String.Join(", ", propagation.Packages) + ".\n\n"
                + "Change every manifest that names one of these packages, and any lock file that belongs to it. Fix what the new version breaks. Build the repository and run its tests.\n\n"
                + "This is an update and nothing more. Do not raise this repository's own version for a release, do not create a tag or a release, and do not publish a package. A release of this repository needs its own approval by a person.\n\n"
                + "If the repository already uses this version, change nothing and say so.";
        }

        private int Width()
        {
            return _Settings.Guards.FanOutWidth.Enabled ? Math.Max(1, (int)_Settings.Guards.FanOutWidth.Limit) : PropagationLimits.DefaultBatchWidth;
        }

        private static bool Finished(PropagationTarget target)
        {
            return target.State != PropagationTargetStateEnum.Waiting && target.State != PropagationTargetStateEnum.Running;
        }

        private static void Leave(PropagationTarget target, PropagationHoldReasonEnum reason, string message)
        {
            target.State = PropagationTargetStateEnum.LeftForPerson;
            target.HoldReason = reason;
            target.Message = message;
            target.CompletedUtc = DateTime.UtcNow;
        }

        private static void Settle(Propagation propagation)
        {
            List<PropagationTarget> open = propagation.Targets.Where(t => !Finished(t)).ToList();
            if (open.Count > 0)
            {
                propagation.Message = open.Select(t => t.State == PropagationTargetStateEnum.Waiting ? t.Message : null).FirstOrDefault(m => m != null) ?? "Batch " + (open.Min(t => t.Batch) + 1) + " of " + (propagation.Targets.Max(t => t.Batch) + 1) + ".";
                return;
            }

            propagation.State = PropagationStateEnum.Completed;
            propagation.CompletedUtc = DateTime.UtcNow;
            propagation.Message = propagation.Targets.Count == 0 ? "No vessel of this organization uses what was released."
                : propagation.Targets.Count(t => t.State == PropagationTargetStateEnum.Updated) + " updated, " + propagation.Targets.Count(t => t.State == PropagationTargetStateEnum.Failed) + " failed, "
                    + propagation.Targets.Count(t => t.State == PropagationTargetStateEnum.Skipped) + " skipped, " + propagation.Targets.Count(t => t.State == PropagationTargetStateEnum.LeftForPerson) + " left for a person.";
        }

        private Task FinishAsync(PropagationTarget target, PropagationTargetStateEnum state, string? message, CancellationToken token)
        {
            target.State = state;
            target.Message = message;
            target.CompletedUtc = DateTime.UtcNow;
            PublishingTelemetry.RecordUpdate(state);
            return SaveAsync(target, token);
        }

        private async Task SaveAsync(PropagationTarget target, CancellationToken token)
        {
            target.LastUpdateUtc = DateTime.UtcNow;
            await _Database.Propagations.UpdateTargetAsync(target, token).ConfigureAwait(false);
            _Database.Changes.Raise(new RecordChange(RecordChange.PropagationChanged, target.TenantId, target.PropagationId));
        }

        private async Task RecordAsync(Propagation propagation, string type, string message, CancellationToken token)
        {
            await _Database.Events.CreateAsync(new ArmadaEvent(type, message) { TenantId = propagation.TenantId, UserId = propagation.UserId, EntityType = "propagation", EntityId = propagation.Id, VesselId = propagation.SourceVesselId }, token).ConfigureAwait(false);
        }
    }
}
