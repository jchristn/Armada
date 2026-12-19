namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Harbor;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Scratch workspaces (AG-6.8): the directory a mission of workspace kind Scratch or None works in instead of a dock.
    /// Armada chooses every path: under <c>{data directory}/scratch</c> on the Admiral, or under the Harbor's own docks
    /// folder on a Harbor, never from an agent. A workspace is created empty, from a template directory under
    /// <c>{data directory}/scratch-templates</c>, or seeded from artifacts. A Mission workspace follows its lineage's
    /// later stages and is removed when its retention runs out after the lineage closes; an Ephemeral one (kind None) is
    /// removed when its mission ends; a Persistent one belongs to an employee and has no expiry. On a hosted Admiral every
    /// workspace lives on a Harbor (AG-6.17).
    /// </summary>
    public class ScratchWorkspaceService
    {
        #region Public-Members

        /// <summary>
        /// Folder name under the data directory for the Admiral's scratch workspaces.
        /// </summary>
        public const string FolderName = "scratch";

        /// <summary>
        /// Folder name under the data directory that holds template directories.
        /// </summary>
        public const string TemplatesFolderName = "scratch-templates";

        /// <summary>
        /// Clock. Tests substitute a fake one.
        /// </summary>
        public TimeProvider Time
        {
            get => _Time;
            set => _Time = value ?? TimeProvider.System;
        }

        /// <summary>
        /// The Harbor dock client, set by the server when Harbors can connect; null keeps every workspace on the Admiral.
        /// </summary>
        public HarborDockClient? Harbors { get; set; } = null;

        /// <summary>
        /// Artifacts, for seeding a workspace; null seeds nothing.
        /// </summary>
        public ArtifactService? Artifacts { get; set; } = null;

        /// <summary>
        /// The Admiral's scratch folder.
        /// </summary>
        public string Root => Path.Combine(_Settings.DataDirectory, FolderName);

        /// <summary>
        /// The folder of template directories.
        /// </summary>
        public string TemplatesRoot => Path.Combine(_Settings.DataDirectory, TemplatesFolderName);

        #endregion

        #region Private-Members

        private readonly string _Header = "[ScratchWorkspaceService] ";
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private TimeProvider _Time = TimeProvider.System;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ScratchWorkspaceService(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Record what a dispatched Scratch mission asked for (a template, seed artifacts, the employee's persistent
        /// workspace) before the mission is admitted, so a restart between dispatch and launch keeps the request. Checks
        /// that the template exists and the artifacts are in the mission's tenant. Does nothing for a Dock or None mission
        /// or a Scratch mission that asked for nothing.
        /// </summary>
        /// <param name="mission">The stored mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The recorded workspace, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the request names a template or artifact that is not there.</exception>
        public async Task<ScratchWorkspace?> RecordRequestAsync(Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            await ValidateRequestAsync(mission, token).ConfigureAwait(false);
            if (mission.WorkspaceKind != WorkspaceKindEnum.Scratch || mission.Workspace == null) return null;
            ScratchWorkspaceRequest request = mission.Workspace;
            string tenantId = TenantOf(mission);

            if (request.Persistent)
            {
                ScratchWorkspace? existing = await _Database.ScratchWorkspaces.ReadPersistentAsync(tenantId, mission.EmployeeId!, token).ConfigureAwait(false);
                if (existing != null)
                {
                    existing.MissionId = mission.Id;
                    existing.LineageId = mission.LineageId;
                    existing.VoyageId = mission.VoyageId;
                    existing.LastUpdateUtc = Now();
                    return await _Database.ScratchWorkspaces.UpdateAsync(existing, token).ConfigureAwait(false);
                }
            }

            ScratchWorkspace workspace = NewWorkspace(mission, request.Persistent ? ScratchWorkspaceKindEnum.Persistent : ScratchWorkspaceKindEnum.Mission);
            workspace.Template = String.IsNullOrWhiteSpace(request.Template) ? null : request.Template.Trim();
            workspace.SeedArtifactIdsJson = request.SeedArtifactIds.Count == 0 ? null : JsonSerializer.Serialize(request.SeedArtifactIds);
            return await _Database.ScratchWorkspaces.CreateAsync(workspace, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Check a mission's workspace fields: a Dock mission asks for no scratch workspace, a persistent workspace needs
        /// an employee, a template is a plain name.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the fields do not fit together.</exception>
        public void ValidateRequest(Mission mission)
        {
            ArgumentNullException.ThrowIfNull(mission);
            if (mission.Workspace == null) return;
            if (mission.WorkspaceKind != WorkspaceKindEnum.Scratch)
                throw new ArgumentException("Workspace applies only to a mission whose WorkspaceKind is Scratch.", nameof(mission));
            if (mission.Workspace.Persistent && String.IsNullOrEmpty(mission.EmployeeId))
                throw new ArgumentException("A persistent scratch workspace belongs to an employee; name one.", nameof(mission));
            if (!String.IsNullOrWhiteSpace(mission.Workspace.Template))
            {
                string template = TemplatePath(mission.Workspace.Template);
                if (!Directory.Exists(template) && !_Settings.HostedMode)
                    throw new ArgumentException("Template " + mission.Workspace.Template + " was not found under " + TemplatesRoot + ".", nameof(mission));
            }
        }

        /// <summary>
        /// <see cref="ValidateRequest"/>, and that every seed artifact is in the mission's tenant.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the request does not hold.</exception>
        public async Task ValidateRequestAsync(Mission mission, CancellationToken token = default)
        {
            ValidateRequest(mission);
            if (mission.Workspace == null) return;
            string tenantId = TenantOf(mission);
            foreach (string artifactId in mission.Workspace.SeedArtifactIds)
            {
                if (await _Database.Artifacts.ReadAsync(tenantId, artifactId, token).ConfigureAwait(false) == null)
                    throw new ArgumentException("Seed artifact " + artifactId + " was not found.", nameof(mission));
            }
        }

        /// <summary>
        /// Where a non-dock mission must run: on the Harbor of the workspace it continues, on a connected Harbor that can
        /// hold scratch workspaces when the Admiral is hosted, or on the Admiral.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="captainRoute">Where the chosen captain would run (its login, its Harbor, launch policy), or null to
        /// use the Admiral.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The placement.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public async Task<DockPlacement> ResolvePlacementAsync(Mission mission, DockPlacement? captainRoute = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            ScratchWorkspace? existing = await FindForMissionAsync(mission, token).ConfigureAwait(false);
            if (existing != null && existing.Status == ScratchWorkspaceStatusEnum.Ready)
            {
                if (String.IsNullOrEmpty(existing.HarborId)) return DockPlacement.OnAdmiral("the scratch workspace " + existing.Id + " is on the Admiral");
                if (Harbors != null && Harbors.Harbors.ConnectedHarborIds.Contains(existing.HarborId))
                    return DockPlacement.OnHarbor(existing.HarborId, "the scratch workspace " + existing.Id + " is on this Harbor");
                return DockPlacement.WaitFor("the scratch workspace " + existing.Id + " is on Harbor " + existing.HarborId + ", which is not connected");
            }

            // The Admiral publishes what a scaffolding mission writes (AG-6.16), so its workspace stays here.
            if ((captainRoute != null && captainRoute.HarborId != null) && await _Database.VesselScaffolds.ReadByMissionAsync(mission.Id, token).ConfigureAwait(false) != null)
                return DockPlacement.WaitFor("a new repository is written on the Admiral, and this captain runs on Harbor " + captainRoute.HarborId + "; it needs a captain on the Admiral");

            if (captainRoute != null && captainRoute.Wait) return captainRoute;
            if (captainRoute?.HarborId != null)
            {
                if (Harbors == null || !Harbors.Harbors.Supports(captainRoute.HarborId, HarborProtocol.ScratchCapability))
                    return DockPlacement.WaitFor("the captain runs on Harbor " + captainRoute.HarborId + ", which cannot hold scratch workspaces; update the Harbor");
                return captainRoute;
            }
            if (!_Settings.HostedMode) return DockPlacement.OnAdmiral(captainRoute?.Reason ?? "scratch workspaces run on the Admiral unless it is hosted");
            if (Harbors == null) return DockPlacement.WaitFor("this Admiral is hosted, so a scratch workspace needs a connected Harbor");
            List<Harbor> candidates = await Harbors.Harbors.ListCandidatesAsync(mission.TenantId, false, null, token).ConfigureAwait(false);
            Harbor? chosen = candidates.FirstOrDefault(h => Harbors.Harbors.Supports(h.Id, HarborProtocol.ScratchCapability));
            if (chosen == null) return DockPlacement.WaitFor("this Admiral is hosted, so a scratch workspace needs a connected Harbor that can hold one; update the Harbor");
            return DockPlacement.OnHarbor(chosen.Id, "this Admiral is hosted: the scratch workspace goes on the tenant's Harbor");
        }

        /// <summary>
        /// Make a mission's workspace ready on the chosen host and return it: the one recorded at dispatch, the one its
        /// dependency used (a later stage continues in it), or a new one.
        /// </summary>
        /// <param name="mission">Mission (WorkspaceKind Scratch or None).</param>
        /// <param name="harborId">The Harbor placement chose, or null for the Admiral.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The ready workspace.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the directory cannot be made.</exception>
        /// <exception cref="StorageLimitExceededException">Thrown when the tenant's scratch storage is used up.</exception>
        /// <exception cref="HostedModeRefusedException">Thrown when a hosted Admiral would make it on its own host.</exception>
        public async Task<ScratchWorkspace> PrepareAsync(Mission mission, string? harborId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            if (mission.WorkspaceKind == WorkspaceKindEnum.Dock) throw new InvalidOperationException("Mission " + mission.Id + " works in a dock, not a scratch workspace.");
            if (String.IsNullOrEmpty(harborId) && _Settings.HostedMode) throw new HostedModeRefusedException("A scratch workspace", "Connect a Harbor that can hold scratch workspaces.");

            ScratchWorkspace? workspace = await FindForMissionAsync(mission, token).ConfigureAwait(false);
            bool created = false;
            if (workspace == null)
            {
                workspace = NewWorkspace(mission, mission.WorkspaceKind == WorkspaceKindEnum.None ? ScratchWorkspaceKindEnum.Ephemeral : ScratchWorkspaceKindEnum.Mission);
                workspace = await _Database.ScratchWorkspaces.CreateAsync(workspace, token).ConfigureAwait(false);
            }
            else if (!String.Equals(workspace.MissionId, mission.Id, StringComparison.Ordinal))
            {
                workspace.MissionId = mission.Id;
                workspace.VoyageId = mission.VoyageId;
            }

            // A workspace over its size cap takes no more work until its owner removes files from it or cleans it.
            if (workspace.Status == ScratchWorkspaceStatusEnum.Ready && workspace.BytesUsed > workspace.MaxBytes)
            {
                workspace = await MeasureAsync(workspace, token).ConfigureAwait(false);
                if (workspace.BytesUsed > workspace.MaxBytes) throw new StorageLimitExceededException("ScratchWorkspace", workspace.MaxBytes, workspace.BytesUsed, 0);
            }

            if (workspace.Status != ScratchWorkspaceStatusEnum.Ready || String.IsNullOrEmpty(workspace.Path))
            {
                await CheckTenantStorageAsync(workspace.TenantId, token).ConfigureAwait(false);
                workspace.HarborId = String.IsNullOrEmpty(harborId) ? null : harborId;
                workspace.Path = await CreateDirectoryAsync(workspace, token).ConfigureAwait(false);
                workspace.Note = await SeedAsync(workspace, token).ConfigureAwait(false);
                workspace.Status = ScratchWorkspaceStatusEnum.Ready;
                created = true;
            }

            workspace.LastUpdateUtc = Now();
            workspace = await _Database.ScratchWorkspaces.UpdateAsync(workspace, token).ConfigureAwait(false);
            if (created)
            {
                ArmadaMetrics.WorkspacesCreated.Add(1, new KeyValuePair<string, object?>("kind", TelemetryLabel.Name(workspace.Kind)));
                _Logging.Info(_Header + "made " + workspace.Kind + " scratch workspace " + workspace.Id + " for mission " + mission.Id + " at " + workspace.Path
                    + (workspace.HarborId != null ? " on Harbor " + workspace.HarborId : " on the Admiral"));
            }
            return workspace;
        }

        /// <summary>
        /// The dock-shaped description of a ready workspace the launch path hands to the runtime: the working directory and
        /// host, nothing to land. It is not stored and has no branch.
        /// </summary>
        /// <param name="workspace">Ready workspace.</param>
        /// <param name="mission">Mission.</param>
        /// <param name="captainId">Captain.</param>
        /// <returns>The dock.</returns>
        /// <exception cref="ArgumentNullException">Thrown when workspace or mission is null.</exception>
        public static Dock AsDock(ScratchWorkspace workspace, Mission mission, string? captainId)
        {
            ArgumentNullException.ThrowIfNull(workspace);
            ArgumentNullException.ThrowIfNull(mission);
            return new Dock(String.IsNullOrEmpty(mission.VesselId) ? WorkspaceVessel.IdFor(mission) : mission.VesselId!)
            {
                Id = workspace.Id,
                TenantId = mission.TenantId,
                UserId = mission.UserId,
                CaptainId = captainId,
                HarborId = workspace.HarborId,
                WorktreePath = workspace.Path,
                // Set so the Harbor-aware file writes (instructions) reach the Harbor's copy; the path is the workspace itself.
                RepositoryPath = workspace.HarborId != null ? workspace.Path : null,
                State = DockStateEnum.Leased
            };
        }

        /// <summary>
        /// The workspace a mission works in, recorded at dispatch or made at launch, or null.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The workspace, or null.</returns>
        public Task<ScratchWorkspace?> ReadForMissionAsync(string missionId, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(missionId)) throw new ArgumentNullException(nameof(missionId));
            return _Database.ScratchWorkspaces.ReadByMissionAsync(missionId, token);
        }

        /// <summary>
        /// Called when a non-dock mission ends: measure its workspace, and remove it at once when it was ephemeral.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public async Task FinishMissionAsync(Mission mission, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            if (mission.WorkspaceKind == WorkspaceKindEnum.Dock) return;
            ScratchWorkspace? workspace = await _Database.ScratchWorkspaces.ReadByMissionAsync(mission.Id, token).ConfigureAwait(false);
            if (workspace == null || workspace.Status == ScratchWorkspaceStatusEnum.Cleaned) return;
            if (workspace.Kind == ScratchWorkspaceKindEnum.Ephemeral)
            {
                await CleanCoreAsync(workspace, "its mission ended", token).ConfigureAwait(false);
                return;
            }
            await MeasureAsync(workspace, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Read a workspace for a caller: within the caller's tenant (an Admiral administrator without a tenant reads any).
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Workspace id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The workspace, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public Task<ScratchWorkspace?> ReadAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));
            return _Database.ScratchWorkspaces.ReadAsync(TenantScope(caller), id, token);
        }

        /// <summary>
        /// Enumerate workspaces, one page.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Query (Status, MissionId, VoyageId, Employee, dates).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public Task<EnumerationResult<ScratchWorkspace>> EnumerateAsync(AuthContext caller, EnumerationQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            return _Database.ScratchWorkspaces.EnumerateAsync(query, TenantScope(caller), token);
        }

        /// <summary>
        /// Whether a caller owns a workspace: the person who started its work, a tenant administrator or an Admiral
        /// administrator. Anyone else in the tenant may browse it read-only.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="workspace">Workspace.</param>
        /// <returns>True for the owner.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static bool IsOwner(AuthContext caller, ScratchWorkspace workspace)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(workspace);
            if (!String.IsNullOrEmpty(caller.RunTokenId)) return false;
            if (caller.IsAdmin || caller.IsTenantAdmin) return true;
            return !String.IsNullOrEmpty(caller.UserId) && String.Equals(caller.UserId, workspace.UserId, StringComparison.Ordinal);
        }

        /// <summary>
        /// Remove a workspace now, at its owner's request. A workspace whose mission still runs is refused.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Workspace id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The cleaned workspace.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when it is not found.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is not its owner.</exception>
        /// <exception cref="InvalidOperationException">Thrown when its mission still runs.</exception>
        public async Task<ScratchWorkspace> CleanAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            ScratchWorkspace workspace = await ReadAsync(caller, id, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Scratch workspace " + id + " not found.");
            if (!IsOwner(caller, workspace)) throw new UnauthorizedAccessException("Only the owner of scratch workspace " + id + " or an administrator may clean it.");
            if (workspace.Status == ScratchWorkspaceStatusEnum.Cleaned) return workspace;
            if (!String.IsNullOrEmpty(workspace.MissionId))
            {
                Mission? mission = await _Database.Missions.ReadAsync(workspace.MissionId, token).ConfigureAwait(false);
                if (mission != null && !MissionStateMachine.IsTerminalOrPostWork(mission.Status) && mission.Status != MissionStatusEnum.Pending)
                    throw new InvalidOperationException("Scratch workspace " + id + " is in use by mission " + mission.Id + " (" + mission.Status + "); stop the mission first.");
            }
            return await CleanCoreAsync(workspace, "cleaned by " + (caller.UserId ?? "an administrator"), token).ConfigureAwait(false);
        }

        /// <summary>
        /// One maintenance pass: an ephemeral workspace whose mission ended is removed; a mission workspace gets its expiry
        /// once its lineage closes (or its mission ends, without a lineage); every expired workspace is removed. A
        /// persistent workspace never expires. A Harbor that is offline leaves its workspace for a later pass.
        /// </summary>
        /// <param name="limit">Most workspaces to look at.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many were removed.</returns>
        public async Task<int> SweepAsync(int limit = 200, CancellationToken token = default)
        {
            int removed = 0;
            DateTime now = Now();
            foreach (ScratchWorkspace workspace in await _Database.ScratchWorkspaces.EnumerateOpenAsync(limit, token).ConfigureAwait(false))
            {
                try
                {
                    if (workspace.Kind == ScratchWorkspaceKindEnum.Persistent || workspace.ExpiresUtc.HasValue) continue;
                    Mission? mission = String.IsNullOrEmpty(workspace.MissionId) ? null : await _Database.Missions.ReadAsync(workspace.MissionId, token).ConfigureAwait(false);
                    bool ended = mission == null || MissionStateMachine.IsTerminal(mission.Status);
                    if (workspace.Kind == ScratchWorkspaceKindEnum.Ephemeral || workspace.Status == ScratchWorkspaceStatusEnum.Pending)
                    {
                        if (ended && await CleanCoreAsync(workspace, "its mission ended", token).ConfigureAwait(false) is ScratchWorkspace done && done.Status == ScratchWorkspaceStatusEnum.Cleaned) removed++;
                        continue;
                    }

                    DateTime? start = null;
                    if (!String.IsNullOrEmpty(workspace.LineageId))
                    {
                        Lineage? lineage = await _Database.Lineages.ReadAsync(workspace.LineageId, token).ConfigureAwait(false);
                        if (lineage == null) start = now;
                        else if (lineage.State == LineageStateEnum.Closed) start = lineage.ClosedUtc ?? now;
                    }
                    else if (ended)
                    {
                        start = mission?.CompletedUtc ?? now;
                    }
                    if (start == null) continue;
                    workspace.ExpiresUtc = start.Value.AddDays(workspace.RetentionDays);
                    workspace.LastUpdateUtc = now;
                    await _Database.ScratchWorkspaces.UpdateAsync(workspace, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _Logging.Warn(_Header + "sweep of scratch workspace " + workspace.Id + " failed: " + ex.Message);
                }
            }

            foreach (ScratchWorkspace expired in await _Database.ScratchWorkspaces.EnumerateExpiredAsync(now, limit, token).ConfigureAwait(false))
            {
                try
                {
                    ScratchWorkspace after = await CleanCoreAsync(expired, "its retention of " + expired.RetentionDays + " days ran out", token).ConfigureAwait(false);
                    if (after.Status == ScratchWorkspaceStatusEnum.Cleaned) removed++;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _Logging.Warn(_Header + "could not remove expired scratch workspace " + expired.Id + ": " + ex.Message);
                }
            }
            return removed;
        }

        /// <summary>
        /// Measure a workspace's disk use and store it.
        /// </summary>
        /// <param name="workspace">Workspace.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The workspace.</returns>
        /// <exception cref="ArgumentNullException">Thrown when workspace is null.</exception>
        public async Task<ScratchWorkspace> MeasureAsync(ScratchWorkspace workspace, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(workspace);
            if (String.IsNullOrEmpty(workspace.Path) || workspace.Status != ScratchWorkspaceStatusEnum.Ready) return workspace;
            long? bytes = null;
            if (String.IsNullOrEmpty(workspace.HarborId))
            {
                if (IsUnderRoot(workspace.Path)) bytes = HarborScratchDirectories.Measure(workspace.Path);
            }
            else if (Harbors != null && Harbors.Harbors.ConnectedHarborIds.Contains(workspace.HarborId))
            {
                HarborDockResult? result = await Harbors.ScratchAsync(workspace.HarborId, HarborDockOperationEnum.MeasureScratch, workspace.Path, token).ConfigureAwait(false);
                if (result != null && result.Success) bytes = result.BytesUsed;
            }
            if (bytes == null) return workspace;
            workspace.BytesUsed = bytes.Value;
            workspace.MeasuredUtc = Now();
            workspace.LastUpdateUtc = workspace.MeasuredUtc.Value;
            if (workspace.BytesUsed > workspace.MaxBytes)
                _Logging.Warn(_Header + "scratch workspace " + workspace.Id + " holds " + workspace.BytesUsed + " bytes, over its cap of " + workspace.MaxBytes);
            return await _Database.ScratchWorkspaces.UpdateAsync(workspace, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The absolute path of a template by name. A name is a single folder name: no separators and no "..".
        /// </summary>
        /// <param name="name">Template name.</param>
        /// <returns>The path.</returns>
        /// <exception cref="ArgumentException">Thrown when the name is not a plain folder name.</exception>
        public string TemplatePath(string name)
        {
            string trimmed = (name ?? String.Empty).Trim();
            if (trimmed.Length == 0 || trimmed == "." || trimmed == ".." || trimmed.IndexOfAny(new[] { '/', '\\', ':' }) >= 0 || trimmed.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                throw new ArgumentException("A template is named by a single folder name under " + TemplatesRoot + ".", nameof(name));
            return Path.Combine(TemplatesRoot, trimmed);
        }

        #endregion

        #region Private-Methods

        private DateTime Now()
        {
            return _Time.GetUtcNow().UtcDateTime;
        }

        private static string TenantOf(Mission mission)
        {
            return String.IsNullOrEmpty(mission.TenantId) ? Constants.DefaultTenantId : mission.TenantId;
        }

        private static string? TenantScope(AuthContext caller)
        {
            if (caller.IsAdmin && String.IsNullOrEmpty(caller.TenantId)) return null;
            return String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
        }

        private ScratchWorkspace NewWorkspace(Mission mission, ScratchWorkspaceKindEnum kind)
        {
            DateTime now = Now();
            return new ScratchWorkspace
            {
                TenantId = TenantOf(mission),
                UserId = mission.UserId,
                Kind = kind,
                Status = ScratchWorkspaceStatusEnum.Pending,
                EmployeeId = mission.EmployeeId,
                MissionId = mission.Id,
                VoyageId = mission.VoyageId,
                LineageId = mission.LineageId,
                MaxBytes = _Settings.Scratch.MaxBytes,
                RetentionDays = _Settings.Scratch.RetentionDays,
                CreatedUtc = now,
                LastUpdateUtc = now
            };
        }

        private async Task<ScratchWorkspace?> FindForMissionAsync(Mission mission, CancellationToken token)
        {
            ScratchWorkspace? own = await _Database.ScratchWorkspaces.ReadByMissionAsync(mission.Id, token).ConfigureAwait(false);
            if (own != null && own.Status != ScratchWorkspaceStatusEnum.Cleaned) return own;
            if (mission.WorkspaceKind != WorkspaceKindEnum.Scratch || String.IsNullOrEmpty(mission.DependsOnMissionId)) return null;

            // A later stage continues in the workspace of the stage before it.
            ScratchWorkspace? previous = await _Database.ScratchWorkspaces.ReadByMissionAsync(mission.DependsOnMissionId, token).ConfigureAwait(false);
            if (previous == null || previous.Status == ScratchWorkspaceStatusEnum.Cleaned || previous.Kind == ScratchWorkspaceKindEnum.Ephemeral) return null;
            if (!String.Equals(previous.TenantId, TenantOf(mission), StringComparison.Ordinal)) return null;
            return previous;
        }

        private async Task CheckTenantStorageAsync(string tenantId, CancellationToken token)
        {
            TenantEntitlements? entitlements = await _Database.Tenants.ReadEntitlementsAsync(tenantId, token).ConfigureAwait(false);
            if (entitlements?.MaxScratchStorageBytes == null) return;
            long used = await _Database.ScratchWorkspaces.SumBytesAsync(tenantId, token).ConfigureAwait(false);
            if (used >= entitlements.MaxScratchStorageBytes.Value)
                throw new StorageLimitExceededException("TenantScratch", entitlements.MaxScratchStorageBytes.Value, used, 0);
        }

        private async Task<string> CreateDirectoryAsync(ScratchWorkspace workspace, CancellationToken token)
        {
            if (String.IsNullOrEmpty(workspace.HarborId))
            {
                string path = Path.Combine(Root, workspace.Id);
                Directory.CreateDirectory(path);
                return path;
            }

            if (Harbors == null) throw new InvalidOperationException("Harbor " + workspace.HarborId + " cannot be reached for scratch workspace " + workspace.Id + ".");
            if (!Harbors.Harbors.Supports(workspace.HarborId, HarborProtocol.ScratchCapability))
                throw new InvalidOperationException("Harbor " + Harbors.Harbors.Describe(workspace.HarborId) + " cannot hold scratch workspaces; update it.");
            HarborDockResult? result = await Harbors.ProvisionScratchAsync(workspace.HarborId, workspace.Id, token).ConfigureAwait(false);
            if (result == null) throw new InvalidOperationException("Harbor " + workspace.HarborId + " did not answer the request for scratch workspace " + workspace.Id + ".");
            if (!result.Success || String.IsNullOrEmpty(result.WorktreePath))
                throw new InvalidOperationException("Harbor " + workspace.HarborId + " could not make scratch workspace " + workspace.Id + ": " + result.Message);
            return result.WorktreePath!;
        }

        private async Task<string?> SeedAsync(ScratchWorkspace workspace, CancellationToken token)
        {
            List<string> notes = new List<string>();
            bool local = String.IsNullOrEmpty(workspace.HarborId);
            VesselScaffold? scaffold = !local || String.IsNullOrEmpty(workspace.MissionId) ? null : await _Database.VesselScaffolds.ReadByMissionAsync(workspace.MissionId, token).ConfigureAwait(false);
            if (scaffold != null && Directory.Exists(scaffold.Directory)) CopyDirectory(scaffold.Directory, workspace.Path!);
            if (!String.IsNullOrEmpty(workspace.Template))
            {
                if (!local) notes.Add("template " + workspace.Template + " is on the Admiral and was not copied to the Harbor");
                else
                {
                    string source = TemplatePath(workspace.Template);
                    if (!Directory.Exists(source)) throw new InvalidOperationException("Template " + workspace.Template + " is gone from " + TemplatesRoot + ".");
                    CopyDirectory(source, workspace.Path!);
                }
            }

            List<string> seeds = String.IsNullOrEmpty(workspace.SeedArtifactIdsJson) ? new List<string>() : JsonSerializer.Deserialize<List<string>>(workspace.SeedArtifactIdsJson) ?? new List<string>();
            if (seeds.Count > 0)
            {
                if (!local || Artifacts == null) notes.Add("seed artifacts are passed by reference: " + String.Join(", ", seeds));
                else
                {
                    foreach (string id in seeds)
                    {
                        Artifact? artifact = await _Database.Artifacts.ReadAsync(workspace.TenantId, id, token).ConfigureAwait(false);
                        if (artifact == null) { notes.Add("seed artifact " + id + " is gone"); continue; }
                        string file = Path.Combine(workspace.Path!, SafeFileName(artifact.Name, artifact.Id));
                        await File.WriteAllBytesAsync(file, await Artifacts.ReadBytesAsync(artifact, token).ConfigureAwait(false), token).ConfigureAwait(false);
                    }
                }
            }
            return notes.Count == 0 ? null : String.Join("; ", notes);
        }

        private static string SafeFileName(string name, string fallback)
        {
            string file = Path.GetFileName(name.Replace('\\', '/'));
            if (String.IsNullOrWhiteSpace(file) || file == "." || file == ".." || file.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) return fallback;
            return file;
        }

        private static void CopyDirectory(string source, string destination)
        {
            DirectoryInfo from = new DirectoryInfo(source);
            Directory.CreateDirectory(destination);
            foreach (FileInfo file in from.EnumerateFiles())
            {
                if ((file.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                file.CopyTo(Path.Combine(destination, file.Name), true);
            }
            foreach (DirectoryInfo directory in from.EnumerateDirectories())
            {
                if ((directory.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                CopyDirectory(directory.FullName, Path.Combine(destination, directory.Name));
            }
        }

        private bool IsUnderRoot(string path)
        {
            string root = Path.GetFullPath(Root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            return full.StartsWith(root, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal) && full.Length > root.Length;
        }

        private async Task<ScratchWorkspace> CleanCoreAsync(ScratchWorkspace workspace, string reason, CancellationToken token)
        {
            if (!String.IsNullOrEmpty(workspace.Path))
            {
                if (String.IsNullOrEmpty(workspace.HarborId))
                {
                    // The dock reclaim pattern: only a folder under the Admiral's own scratch root is ever removed.
                    if (!IsUnderRoot(workspace.Path)) throw new InvalidOperationException("Scratch workspace " + workspace.Id + " has a path outside " + Root + "; it was not removed.");
                    if (Directory.Exists(workspace.Path)) Directory.Delete(workspace.Path, true);
                }
                else
                {
                    if (Harbors == null || !Harbors.Harbors.ConnectedHarborIds.Contains(workspace.HarborId))
                    {
                        _Logging.Debug(_Header + "scratch workspace " + workspace.Id + " waits for Harbor " + workspace.HarborId + " to be removed");
                        return workspace;
                    }
                    HarborDockResult? result = await Harbors.ScratchAsync(workspace.HarborId, HarborDockOperationEnum.ReclaimScratch, workspace.Path, token).ConfigureAwait(false);
                    if (result == null || !result.Success)
                    {
                        _Logging.Warn(_Header + "Harbor " + workspace.HarborId + " did not remove scratch workspace " + workspace.Id + ": " + (result?.Message ?? "no answer"));
                        return workspace;
                    }
                }
            }

            DateTime now = Now();
            workspace.Status = ScratchWorkspaceStatusEnum.Cleaned;
            workspace.CleanedUtc = now;
            workspace.BytesUsed = 0;
            workspace.LastUpdateUtc = now;
            workspace.Note = reason;
            _Logging.Info(_Header + "removed scratch workspace " + workspace.Id + ": " + reason);
            return await _Database.ScratchWorkspaces.UpdateAsync(workspace, token).ConfigureAwait(false);
        }

        #endregion
    }
}
