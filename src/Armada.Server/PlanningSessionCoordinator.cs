namespace Armada.Server
{
    using System.Diagnostics;
    using System.Text;
    using System.Text.Json;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Protocol;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Localization;
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Server.WebSocket;
    using SyslogLogging;

    /// <summary>
    /// Coordinates planning session lifecycle, captain reservation, dock ownership, turn execution, and dispatch conversion.
    /// </summary>
    public class PlanningSessionCoordinator
    {
        #region Public-Members

        /// <summary>
        /// Routes planning turns and summaries to a connected, eligible Harbor or to the Admiral host with the policy
        /// missions use (dock affinity, the vessel's preferred Harbor and required capabilities, requireHarborForLaunch).
        /// On a Harbor the turn runs in the dock's path when it exists there, otherwise in a Harbor scratch directory, and
        /// its context file is inlined into the prompt. Null always runs on the Admiral host.
        /// </summary>
        public CaptainLaunchRouter? LaunchRouter { get; set; } = null;

        /// <summary>
        /// Chooses where a session's dock is created, as for a mission dock: on a connected Harbor that can serve the
        /// vessel (the session's turns then run in that dock on the Harbor), or on the Admiral host. When the placement
        /// says to wait (requireHarborForLaunch with no Harbor able to serve the vessel), the session is not created and
        /// the error says why. Null always creates the dock on the Admiral host.
        /// </summary>
        public Func<DockPlacementRequest, Task<DockPlacement>>? PlaceDockAsync { get; set; } = null;

        #endregion

        #region Private-Members

        private sealed class TurnState
        {
            public bool StopRequested { get; set; } = false;

            /// <summary>
            /// Whether to surface the model's reasoning for this turn (Ask-Armada parity).
            /// </summary>
            public bool ShowThinking { get; set; } = false;

            /// <summary>
            /// Whether to stream the reply incrementally. When false the reply is broadcast once at the end.
            /// </summary>
            public bool Stream { get; set; } = true;
        }

        private readonly string _Header = "[PlanningSessionCoordinator] ";
        private readonly LoggingModule _Logging;
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly IDockService _Docks;
        private readonly IAdmiralService _Admiral;
        private readonly AgentRuntimeFactory _RuntimeFactory;
        private readonly Func<string, string, string?, string?, string?, string?, string?, string?, Task> _EmitEventAsync;
        private readonly ArmadaWebSocketHub? _WebSocketHub;
        private readonly PlaybookService _Playbooks;
        private const int _MaxPlanningOutputChars = 131072;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> _SessionTenants =
            new System.Collections.Concurrent.ConcurrentDictionary<string, string>(StringComparer.Ordinal);
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, TurnState> _ActiveTurns =
            new System.Collections.Concurrent.ConcurrentDictionary<string, TurnState>(StringComparer.Ordinal);
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, Task<PlanningSession>> _StopOperations =
            new System.Collections.Concurrent.ConcurrentDictionary<string, Task<PlanningSession>>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public PlanningSessionCoordinator(
            LoggingModule logging,
            DatabaseDriver database,
            ArmadaSettings settings,
            IDockService docks,
            IAdmiralService admiral,
            AgentRuntimeFactory runtimeFactory,
            Func<string, string, string?, string?, string?, string?, string?, string?, Task> emitEventAsync,
            ArmadaWebSocketHub? webSocketHub = null)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Docks = docks ?? throw new ArgumentNullException(nameof(docks));
            _Admiral = admiral ?? throw new ArgumentNullException(nameof(admiral));
            _RuntimeFactory = runtimeFactory ?? throw new ArgumentNullException(nameof(runtimeFactory));
            _EmitEventAsync = emitEventAsync ?? throw new ArgumentNullException(nameof(emitEventAsync));
            _WebSocketHub = webSocketHub;
            _Playbooks = new PlaybookService(_Database, _Logging);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Create and provision a planning session.
        /// </summary>
        public async Task<PlanningSession> CreateAsync(
            string? tenantId,
            string? userId,
            Captain captain,
            Vessel vessel,
            PlanningSessionCreateRequest request,
            CancellationToken token = default)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (vessel == null) throw new ArgumentNullException(nameof(vessel));
            if (request == null) throw new ArgumentNullException(nameof(request));
            CollectionBounds.Validate(request);

            if (!captain.SupportsPlanningSessions)
                throw new InvalidOperationException(captain.PlanningSessionSupportReason ?? "This captain runtime is not supported for planning sessions.");

            await new Armada.Core.Services.FreezeGate(_Database).RequireOpenAsync(tenantId, token: token).ConfigureAwait(false);
            Armada.Core.Services.CaptainEligibility.RequireActive(captain);
            if (captain.State != CaptainStateEnum.Idle)
                throw new CaptainNotIdleException(captain.Id, captain.State, "Captain " + captain.Name + " is not idle.");

            List<PlanningSession> captainSessions = await _Database.PlanningSessions
                .EnumerateByCaptainAsync(captain.Id, token)
                .ConfigureAwait(false);
            if (captainSessions.Any(s => s.Status == PlanningSessionStatusEnum.Active || s.Status == PlanningSessionStatusEnum.Responding || s.Status == PlanningSessionStatusEnum.Stopping))
                throw new InvalidOperationException("Captain " + captain.Name + " already has an active planning session.");

            if (!String.IsNullOrEmpty(tenantId) && request.SelectedPlaybooks.Count > 0)
            {
                await _Playbooks.ResolveSelectionsAsync(tenantId, request.SelectedPlaybooks, token).ConfigureAwait(false);
            }

            PlanningSession session = new PlanningSession
            {
                TenantId = tenantId,
                UserId = userId,
                CaptainId = captain.Id,
                VesselId = vessel.Id,
                FleetId = request.FleetId ?? vessel.FleetId,
                Title = !String.IsNullOrWhiteSpace(request.Title) ? request.Title.Trim() : "Planning: " + vessel.Name,
                Status = PlanningSessionStatusEnum.Created,
                PipelineId = request.PipelineId,
                SelectedPlaybooks = request.SelectedPlaybooks ?? new List<SelectedPlaybook>(),
                CreatedUtc = DateTime.UtcNow,
                LastUpdateUtc = DateTime.UtcNow
            };

            session = await _Database.PlanningSessions.CreateAsync(session, token).ConfigureAwait(false);

            try
            {
                if (!await _Database.Captains.TryClaimExclusiveAsync(captain.Id, session.Id, CaptainStateEnum.Planning, token).ConfigureAwait(false))
                    throw new CaptainNotIdleException(captain.Id, (await _Database.Captains.ReadAsync(captain.Id, token).ConfigureAwait(false))?.State ?? captain.State,
                        "Captain " + captain.Name + " is already reserved or has active missions.");

                string branchName = Constants.BranchPrefix + "planning/" + session.Id;
                Dock? dock;
                DockPlacement placement = PlaceDockAsync != null
                    ? await PlaceDockAsync(new DockPlacementRequest(captain, vessel)
                    {
                        Purpose = "planning session " + session.Id,
                        TenantId = tenantId,
                        UserId = userId,
                        BranchName = branchName,
                        RequestedHarborId = String.IsNullOrWhiteSpace(request.HarborId) ? null : request.HarborId.Trim()
                    }).ConfigureAwait(false)
                    : DockPlacement.OnAdmiral("no dock placement is configured");
                if (placement.Wait)
                    throw new HarborLaunchUnavailableException(null, true, "The planning session for vessel " + vessel.Name + " cannot start: " + placement.Reason + ".");
                if (placement.HarborId != null)
                    dock = await _Docks.ProvisionOnHarborAsync(vessel, captain, branchName, session.Id, placement.HarborId, token).ConfigureAwait(false);
                else
                    dock = await _Docks.ProvisionAsync(vessel, captain, branchName, session.Id, token).ConfigureAwait(false);
                if (dock == null)
                    throw new DockProvisioningException(vessel.Id, branchName, "Dock provisioning failed for planning session " + session.Id + ".");

                session.DockId = dock.Id;
                session.BranchName = branchName;
                session.Status = PlanningSessionStatusEnum.Active;
                session.StartedUtc = DateTime.UtcNow;
                session.LastUpdateUtc = DateTime.UtcNow;
                await _Database.PlanningSessions.UpdateAsync(session, token).ConfigureAwait(false);

                captain.State = CaptainStateEnum.Planning;
                captain.CurrentSessionId = session.Id;
                captain.ProcessId = null;
                captain.LastHeartbeatUtc = DateTime.UtcNow;
                captain.LastUpdateUtc = DateTime.UtcNow;
                await UpdateSessionCaptainAsync(captain, session.Id, token).ConfigureAwait(false);
                _WebSocketHub?.BroadcastCaptainChange(captain);

                BroadcastSessionChanged(session);
                await _EmitEventAsync(
                    "planning-session.created",
                    "Planning session " + session.Id + " created for captain " + captain.Name,
                    "planning-session",
                    session.Id,
                    captain.Id,
                    null,
                    vessel.Id,
                    null).ConfigureAwait(false);

                return session;
            }
            catch (Exception ex)
            {
                if (!String.IsNullOrWhiteSpace(session.DockId))
                {
                    try
                    {
                        await _Docks.ReclaimAsync(session.DockId, session.TenantId, CancellationToken.None).ConfigureAwait(false);
                    }
                    catch
                    {
                    }
                }

                try
                {
                    Captain? failedCaptain = await _Database.Captains.ReadAsync(captain.Id, CancellationToken.None).ConfigureAwait(false);
                    if (failedCaptain != null)
                    {
                        await ReleaseSessionCaptainAsync(failedCaptain.Id, session.Id).ConfigureAwait(false);
                    }
                }
                catch
                {
                }

                session.Status = PlanningSessionStatusEnum.Failed;
                session.FailureReason = ex.Message;
                session.CompletedUtc = DateTime.UtcNow;
                session.LastUpdateUtc = DateTime.UtcNow;
                await _Database.PlanningSessions.UpdateAsync(session, CancellationToken.None).ConfigureAwait(false);
                BroadcastSessionChanged(session);
                throw;
            }
        }

        /// <summary>
        /// Append a user message and start a background planning turn.
        /// </summary>
        public async Task<PlanningSessionMessage> SendMessageAsync(PlanningSession session, string content, bool showThinking = false, bool stream = true, CancellationToken token = default)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (String.IsNullOrWhiteSpace(content)) throw new ArgumentNullException(nameof(content));

            session = await RequireSessionAsync(session.Id, token).ConfigureAwait(false);
            Armada.Core.Services.CaptainEligibility.RequireActive(await RequireSessionCaptainAsync(session.CaptainId, session.Id, token).ConfigureAwait(false));
            if (session.Status != PlanningSessionStatusEnum.Active)
                throw new InvalidOperationException("Planning session " + session.Id + " is not ready for a new message.");
            await new Armada.Core.Services.FreezeGate(_Database).RequireOpenAsync(session.TenantId, token: token).ConfigureAwait(false);

            TurnState turnState = new TurnState { ShowThinking = showThinking, Stream = stream };
            if (!_ActiveTurns.TryAdd(session.Id, turnState))
                throw new InvalidOperationException("Planning session " + session.Id + " is already generating a response.");

            List<PlanningSessionMessage> existingMessages = await _Database.PlanningSessionMessages
                .EnumerateBySessionAsync(session.Id, token)
                .ConfigureAwait(false);
            int nextSequence = existingMessages.Count == 0 ? 1 : existingMessages.Max(m => m.Sequence) + 1;

            PlanningSessionMessage userMessage = new PlanningSessionMessage
            {
                PlanningSessionId = session.Id,
                TenantId = session.TenantId,
                UserId = session.UserId,
                Role = "User",
                Sequence = nextSequence,
                Content = content.Trim(),
                CreatedUtc = DateTime.UtcNow,
                LastUpdateUtc = DateTime.UtcNow
            };
            userMessage = await _Database.PlanningSessionMessages.CreateAsync(userMessage, token).ConfigureAwait(false);
            BroadcastMessageCreated(userMessage);

            PlanningSessionMessage assistantMessage = new PlanningSessionMessage
            {
                PlanningSessionId = session.Id,
                TenantId = session.TenantId,
                UserId = session.UserId,
                Role = "Assistant",
                Sequence = nextSequence + 1,
                Content = String.Empty,
                CreatedUtc = DateTime.UtcNow,
                LastUpdateUtc = DateTime.UtcNow
            };
            assistantMessage = await _Database.PlanningSessionMessages.CreateAsync(assistantMessage, token).ConfigureAwait(false);
            BroadcastMessageCreated(assistantMessage);

            session.Status = PlanningSessionStatusEnum.Responding;
            session.ProcessId = null;
            session.FailureReason = null;
            session.LastUpdateUtc = DateTime.UtcNow;
            session = await _Database.PlanningSessions.UpdateAsync(session, token).ConfigureAwait(false);
            BroadcastSessionChanged(session);

            _ = Task.Run(() => ExecuteTurnAsync(session.Id, assistantMessage.Id), CancellationToken.None);
            return userMessage;
        }

        /// <summary>
        /// Stop a planning session and release its resources.
        /// </summary>
        public async Task<PlanningSession> StopAsync(PlanningSession session, CancellationToken token = default)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));

            session = await PrepareStopAsync(session, token).ConfigureAwait(false);
            if (session.Status == PlanningSessionStatusEnum.Stopped || session.Status == PlanningSessionStatusEnum.Failed)
                return session;

            Task<PlanningSession> stopTask = EnsureStopOperation(session.Id);
            return await stopTask.ConfigureAwait(false);
        }

        /// <summary>
        /// Mark a planning session as stopping and let cleanup continue in the background.
        /// </summary>
        public async Task<PlanningSession> RequestStopAsync(PlanningSession session, CancellationToken token = default)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));

            session = await PrepareStopAsync(session, token).ConfigureAwait(false);
            if (session.Status == PlanningSessionStatusEnum.Stopped || session.Status == PlanningSessionStatusEnum.Failed)
                return session;

            _ = EnsureStopOperation(session.Id);
            return session;
        }

        /// <summary>
        /// Abort the in-flight planning turn without ending the session. Kills the current turn's captain
        /// runtime process; the background turn task then finalizes the assistant reply with whatever streamed
        /// so far and returns the session to <see cref="PlanningSessionStatusEnum.Active"/> on its own (no
        /// session-level stop is requested, so the completion path re-activates it). No-op unless the session
        /// is currently <see cref="PlanningSessionStatusEnum.Responding"/>. Mirrors Ask Armada's Stop, which
        /// cancels the runtime while leaving the chat usable.
        /// </summary>
        public async Task<PlanningSession> AbortTurnAsync(PlanningSession session, CancellationToken token = default)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));

            session = await RequireSessionAsync(session.Id, token).ConfigureAwait(false);
            if (session.Status != PlanningSessionStatusEnum.Responding)
                return session;

            if (session.ProcessId.HasValue)
            {
                Captain? captain = await _Database.Captains.ReadAsync(session.CaptainId, token).ConfigureAwait(false);
                if (captain?.CurrentSessionId == session.Id)
                {
                    try
                    {
                        await StopPlanningProcessAsync(captain, session.ProcessId.Value, token).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        _Logging.Warn(_Header + "error aborting planning turn process " + session.ProcessId.Value + " for session " + session.Id + ": " + ex.ToString());
                    }
                }
            }

            return session;
        }

        /// <summary>
        /// Create a voyage from a planning session. The voyage of a person belongs to the owner of the vessel. One that the run
        /// of an employee dispatches is placed in the lineage of the run and settled under the authority of the employee.
        /// </summary>
        public async Task<Voyage> DispatchAsync(PlanningSession session, PlanningSessionDispatchRequest request, CancellationToken token = default, AuthContext? caller = null)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (request == null) throw new ArgumentNullException(nameof(request));

            session = await RequireSessionAsync(session.Id, token).ConfigureAwait(false);
            PlanningSessionMessage sourceMessage = await ResolveSourceMessageAsync(session, request.MessageId, token).ConfigureAwait(false);

            string title = !String.IsNullOrWhiteSpace(request.Title)
                ? request.Title.Trim()
                : BuildDefaultDispatchTitle(session, sourceMessage);
            string description = !String.IsNullOrWhiteSpace(request.Description)
                ? request.Description.Trim()
                : sourceMessage.Content.Trim();

            // A tree draft dispatches one mission per entry with its key, parent and owned paths; otherwise the draft is
            // the single mission.
            List<PlanningDraftMission> drafted = NormalizeDraftMissions(request.Missions);
            List<MissionDescription> missions = drafted.Count > 1
                ? drafted.Select(d => new MissionDescription(d.Title, d.Description)
                {
                    Key = d.Key, ParentKey = d.ParentKey, OwnedPaths = d.OwnedPaths.Count == 0 ? null : d.OwnedPaths
                }).ToList()
                : new List<MissionDescription> { new MissionDescription(title, description) { OwnedPaths = drafted.Count == 1 && drafted[0].OwnedPaths.Count > 0 ? drafted[0].OwnedPaths : null } };
            // ML-5: an optional dispatch-wide captain target applies to every mission; the voyage creation checks it.
            CaptainTargetDefaults.Apply(missions, request.CaptainTarget);

            // The voyage description is the drafted objective: Architect slices give it to every Worker as the overall
            // objective. The planning session is linked through SourcePlanningSessionId, not through this text.
            Voyage voyage = await _Admiral.CreateVoyageAsync(DispatchTermsService.ActsAlone(caller) ? caller : null, new VoyageCreationRequest
            {
                Title = title,
                Description = description,
                VesselId = session.VesselId,
                Missions = missions,
                PipelineId = session.PipelineId,
                SelectedPlaybooks = session.SelectedPlaybooks ?? new List<SelectedPlaybook>(),
                SourcePlanningSessionId = session.Id,
                SourcePlanningMessageId = sourceMessage.Id
            }, token).ConfigureAwait(false);

            _WebSocketHub?.BroadcastToTenant(
                session.TenantId,
                "planning-session.dispatch.created",
                "Dispatch created from planning session " + session.Id,
                new
                {
                    sessionId = session.Id,
                    voyageId = voyage.Id,
                    messageId = sourceMessage.Id
                });

            await _EmitEventAsync(
                "planning-session.dispatch.created",
                "Planning session " + session.Id + " created voyage " + voyage.Id,
                "planning-session",
                session.Id,
                session.CaptainId,
                null,
                session.VesselId,
                voyage.Id).ConfigureAwait(false);

            // The planning session has served its purpose once the work is dispatched, so release the reserved
            // captain and dock automatically instead of leaving them pinned until the operator ends the session
            // by hand. Best-effort: a release failure must not fail the dispatch that already succeeded.
            try
            {
                await RequestStopAsync(session, token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error releasing planning session " + session.Id + " after dispatch: " + ex.ToString());
            }

            return voyage;
        }

        /// <summary>
        /// Generate a dispatch-ready draft from a planning session without launching the voyage yet.
        /// </summary>
        public async Task<PlanningSessionSummaryResponse> SummarizeAsync(
            PlanningSession session,
            PlanningSessionSummaryRequest request,
            CancellationToken token = default)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (request == null) throw new ArgumentNullException(nameof(request));

            session = await RequireSessionAsync(session.Id, token).ConfigureAwait(false);
            if (!_ActiveTurns.TryAdd(session.Id, new TurnState()))
            {
                bool available = await WaitForTurnAvailabilityAsync(session.Id, TimeSpan.FromSeconds(10), token).ConfigureAwait(false);
                session = await RequireSessionAsync(session.Id, token).ConfigureAwait(false);
                if (!available || !_ActiveTurns.TryAdd(session.Id, new TurnState()))
                    throw new InvalidOperationException("Planning session " + session.Id + " is already generating a response.");
            }
            try
            {
                PlanningSessionMessage sourceMessage = await ResolveSourceMessageAsync(session, request.MessageId, token).ConfigureAwait(false);
                Captain captain = await RequireSessionCaptainAsync(session.CaptainId, session.Id, token).ConfigureAwait(false);
                Vessel vessel = await RequireVesselAsync(session.VesselId, token).ConfigureAwait(false);
                Dock dock = await RequireDockAsync(session.DockId, token).ConfigureAwait(false);
                List<PlanningSessionMessage> messages = await _Database.PlanningSessionMessages.EnumerateBySessionAsync(session.Id, token).ConfigureAwait(false);

                string promptFilePath = await WritePromptFileAsync(session, captain, vessel, dock, messages, token).ConfigureAwait(false);
                string preferredTitle = !String.IsNullOrWhiteSpace(request.Title) ? request.Title.Trim() : BuildDefaultDispatchTitle(session, sourceMessage);
                string prompt =
                    "Read `" + promptFilePath + "` and the selected planning message below.\n" +
                    "Produce a dispatch draft for Armada.\n" +
                    "Return JSON only with keys `title`, `description` and, when the work splits, `missions`.\n" +
                    "- `title` must be concise, actionable, and 80 characters or less.\n" +
                    "- `description` must be mission-ready markdown that tells a captain exactly what to do.\n" +
                    "- Small work is one mission: omit `missions`. Otherwise `missions` is a list of `{key, parentKey, title, description, ownedPaths}`: " +
                    "small missions (one coherent change each), `parentKey` naming an earlier mission's `key` only when a mission needs that mission's code, " +
                    "and `ownedPaths` (files or `dir/` prefixes it may change) that never overlap between missions that can run at the same time. " +
                    "This vessel runs at most " + (vessel.MaxParallelMissionsPerVoyage == 0 ? "an unlimited number of" : vessel.MaxParallelMissionsPerVoyage.ToString(System.Globalization.CultureInfo.InvariantCulture)) + " missions of a voyage at once.\n" +
                    "- Preserve the user's concrete intent and constraints.\n" +
                    "- Do not mention that this was generated from a planning session.\n" +
                    "- If the existing session title is already strong, keep it close to `" + preferredTitle.Replace("`", "'") + "`.\n\n" +
                    "Selected planning message:\n" +
                    ImportedObjectiveText.Guard(sourceMessage.Content.Trim(), await new ImportedObjectiveText(_Database).ForPlanningSessionAsync(session, token).ConfigureAwait(false));

                string turnDir = Path.Combine(_Settings.LogDirectory, "planning-sessions", session.Id);
                Directory.CreateDirectory(turnDir);
                string finalMessageFilePath = Path.Combine(turnDir, "summary-" + Guid.NewGuid().ToString("N") + ".txt");
                string logFilePath = Path.Combine(turnDir, "summary.log");

                PlanningSessionSummaryResponse draft = BuildFallbackSummary(session, sourceMessage, request.Title);
                try
                {
                    string runtimeOutput = await RunRuntimePromptAsync(session, captain, vessel, prompt, promptFilePath, logFilePath, finalMessageFilePath, token).ConfigureAwait(false);

                    if (TryParseSummaryResponse(runtimeOutput, out PlanningSessionSummaryResponse? parsed) && parsed != null)
                    {
                        parsed.SessionId = session.Id;
                        parsed.MessageId = sourceMessage.Id;
                        if (String.IsNullOrWhiteSpace(parsed.Title))
                            parsed.Title = draft.Title;
                        if (String.IsNullOrWhiteSpace(parsed.Description))
                            parsed.Description = draft.Description;
                        draft = parsed;
                        draft.Method = "runtime-json";
                    }
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "planning summary fallback for session " + session.Id + ": " + ex.ToString());
                }

                _WebSocketHub?.BroadcastToTenant(
                    session.TenantId,
                    "planning-session.summary.created",
                    "Dispatch draft summarized from planning session " + session.Id,
                    new
                    {
                        sessionId = session.Id,
                        messageId = sourceMessage.Id,
                        draft
                    });

                await _EmitEventAsync(
                    "planning-session.summary.created",
                    "Planning session " + session.Id + " generated a dispatch draft",
                    "planning-session",
                    session.Id,
                    session.CaptainId,
                    null,
                    session.VesselId,
                    null).ConfigureAwait(false);

                return draft;
            }
            finally
            {
                _ActiveTurns.TryRemove(session.Id, out _);
            }
        }

        /// <summary>
        /// Delete a planning session and its transcript.
        /// Active sessions are stopped first.
        /// </summary>
        public async Task DeleteAsync(PlanningSession session, CancellationToken token = default)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));

            session = await RequireSessionAsync(session.Id, token).ConfigureAwait(false);
            if (session.Status == PlanningSessionStatusEnum.Active ||
                session.Status == PlanningSessionStatusEnum.Responding ||
                session.Status == PlanningSessionStatusEnum.Stopping)
            {
                session = await StopAsync(session, token).ConfigureAwait(false);
            }

            await _Database.PlanningSessions.DeleteAsync(session.Id, token).ConfigureAwait(false);
            _ActiveTurns.TryRemove(session.Id, out _);

            _WebSocketHub?.BroadcastToTenant(
                session.TenantId,
                "planning-session.deleted",
                "Planning session deleted",
                new { sessionId = session.Id });

            await _EmitEventAsync(
                "planning-session.deleted",
                "Planning session " + session.Id + " deleted",
                "planning-session",
                session.Id,
                session.CaptainId,
                null,
                session.VesselId,
                null).ConfigureAwait(false);
        }

        /// <summary>
        /// Apply planning-session inactivity and retention maintenance.
        /// </summary>
        public async Task MaintainSessionsAsync(CancellationToken token = default)
        {
            if (_Settings.PlanningSessionInactivityTimeoutMinutes <= 0
                && _Settings.PlanningSessionAbandonmentTimeoutMinutes <= 0
                && _Settings.PlanningSessionRetentionDays <= 0)
                return;

            List<PlanningSession> sessions = await _Database.PlanningSessions.EnumerateAsync(token).ConfigureAwait(false);
            DateTime nowUtc = DateTime.UtcNow;
            HashSet<string> sessionsToStop = new HashSet<string>(StringComparer.Ordinal);

            if (_Settings.PlanningSessionInactivityTimeoutMinutes > 0)
            {
                DateTime inactivityCutoff = nowUtc.AddMinutes(-_Settings.PlanningSessionInactivityTimeoutMinutes);
                foreach (PlanningSession session in sessions.Where(s => ShouldStopForInactivity(s, inactivityCutoff)))
                {
                    sessionsToStop.Add(session.Id);
                }
            }

            if (_Settings.PlanningSessionAbandonmentTimeoutMinutes > 0)
            {
                DateTime abandonmentCutoff = nowUtc.AddMinutes(-_Settings.PlanningSessionAbandonmentTimeoutMinutes);
                foreach (PlanningSession session in sessions.Where(s => ShouldStopForAbandonment(s, abandonmentCutoff)))
                {
                    sessionsToStop.Add(session.Id);
                }
            }

            foreach (PlanningSession session in sessions.Where(s => sessionsToStop.Contains(s.Id)))
            {
                try
                {
                    await StopAsync(session, token).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "planning inactivity stop failed for " + session.Id + ": " + ex.ToString());
                }
            }

            if (_Settings.PlanningSessionRetentionDays > 0)
            {
                DateTime retentionCutoff = nowUtc.AddDays(-_Settings.PlanningSessionRetentionDays);
                foreach (PlanningSession session in sessions.Where(s =>
                    (s.Status == PlanningSessionStatusEnum.Stopped || s.Status == PlanningSessionStatusEnum.Failed) &&
                    (s.CompletedUtc ?? s.LastUpdateUtc) < retentionCutoff))
                {
                    try
                    {
                        await DeleteAsync(session, token).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        _Logging.Warn(_Header + "planning retention delete failed for " + session.Id + ": " + ex.ToString());
                    }
                }
            }
        }

        /// <summary>
        /// Recover persisted planning sessions on server start.
        /// </summary>
        public async Task RecoverSessionsAsync(CancellationToken token = default)
        {
            List<PlanningSession> active = await _Database.PlanningSessions
                .EnumerateAsync(token)
                .ConfigureAwait(false);
            DateTime nowUtc = DateTime.UtcNow;

            foreach (PlanningSession session in active.Where(s =>
                s.Status == PlanningSessionStatusEnum.Active ||
                s.Status == PlanningSessionStatusEnum.Responding ||
                s.Status == PlanningSessionStatusEnum.Stopping))
            {
                try
                {
                    Captain? captain = await _Database.Captains.ReadAsync(session.CaptainId, token).ConfigureAwait(false);
                    if (captain == null)
                    {
                        session.Status = PlanningSessionStatusEnum.Failed;
                        session.FailureReason = "Captain not found during recovery.";
                        session.ProcessId = null;
                        session.CompletedUtc = DateTime.UtcNow;
                        await _Database.PlanningSessions.UpdateAsync(session, token).ConfigureAwait(false);
                        continue;
                    }

                    if (!await _Database.Captains.TryClaimExclusiveAsync(captain.Id, session.Id, CaptainStateEnum.Planning, token, recover: true).ConfigureAwait(false))
                    {
                        session.Status = PlanningSessionStatusEnum.Failed;
                        session.FailureReason = "Captain ownership changed during recovery; its current work was preserved.";
                        session.ProcessId = null;
                        session.CompletedUtc = DateTime.UtcNow;
                        session.LastUpdateUtc = DateTime.UtcNow;
                        await _Database.PlanningSessions.UpdateAsync(session, token).ConfigureAwait(false);
                        BroadcastSessionChanged(session);
                        continue;
                    }

                    if (session.Status == PlanningSessionStatusEnum.Stopping)
                    {
                        await StopAsync(session, token).ConfigureAwait(false);
                        continue;
                    }

                    if (ShouldStopOnRecovery(session, nowUtc))
                    {
                        await StopAsync(session, token).ConfigureAwait(false);
                        continue;
                    }

                    if (session.Status == PlanningSessionStatusEnum.Responding && session.ProcessId.HasValue)
                    {
                        bool running = false;
                        try
                        {
                            Process process = Process.GetProcessById(session.ProcessId.Value);
                            running = !process.HasExited;
                        }
                        catch
                        {
                            running = false;
                        }

                        if (running)
                        {
                            try
                            {
                                await StopPlanningProcessAsync(captain, session.ProcessId.Value, token).ConfigureAwait(false);
                            }
                            catch
                            {
                            }
                        }

                        List<PlanningSessionMessage> messages = await _Database.PlanningSessionMessages
                            .EnumerateBySessionAsync(session.Id, token)
                            .ConfigureAwait(false);
                        int nextSequence = messages.Count == 0 ? 1 : messages.Max(m => m.Sequence) + 1;
                        PlanningSessionMessage interruption = new PlanningSessionMessage
                        {
                            PlanningSessionId = session.Id,
                            TenantId = session.TenantId,
                            UserId = session.UserId,
                            Role = "System",
                            Sequence = nextSequence,
                            Content = "The previous planning response was interrupted during server recovery. You can continue the session from here.",
                            CreatedUtc = DateTime.UtcNow,
                            LastUpdateUtc = DateTime.UtcNow
                        };
                        await _Database.PlanningSessionMessages.CreateAsync(interruption, token).ConfigureAwait(false);
                    }

                    PlanningSession recoveredSession = await RequireSessionAsync(session.Id, token).ConfigureAwait(false);
                    if (ShouldStopOnRecovery(recoveredSession, nowUtc))
                    {
                        await StopAsync(recoveredSession, token).ConfigureAwait(false);
                        continue;
                    }

                    captain.State = CaptainStateEnum.Planning;
                    captain.CurrentSessionId = session.Id;
                    captain.ProcessId = null;
                    captain.LastHeartbeatUtc = DateTime.UtcNow;
                    captain.LastUpdateUtc = DateTime.UtcNow;
                    await UpdateSessionCaptainAsync(captain, session.Id, token).ConfigureAwait(false);
                    _WebSocketHub?.BroadcastCaptainChange(captain);

                    if (recoveredSession.Status == PlanningSessionStatusEnum.Responding)
                    {
                        recoveredSession.Status = PlanningSessionStatusEnum.Active;
                        recoveredSession.ProcessId = null;
                        recoveredSession.LastUpdateUtc = DateTime.UtcNow;
                        await _Database.PlanningSessions.UpdateAsync(recoveredSession, token).ConfigureAwait(false);
                    }
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "planning session recovery error for " + session.Id + ": " + ex.ToString());
                }
            }
        }

        #endregion

        #region Private-Methods

        private async Task ExecuteTurnAsync(string sessionId, string assistantMessageId)
        {
            try
            {
                PlanningSession session = await RequireSessionAsync(sessionId, CancellationToken.None).ConfigureAwait(false);
                PlanningSessionMessage assistantMessage = await RequireMessageAsync(assistantMessageId, CancellationToken.None).ConfigureAwait(false);
                Captain captain = await RequireSessionCaptainAsync(session.CaptainId, session.Id, CancellationToken.None).ConfigureAwait(false);
                Vessel vessel = await RequireVesselAsync(session.VesselId, CancellationToken.None).ConfigureAwait(false);
                Dock dock = await RequireDockAsync(session.DockId, CancellationToken.None).ConfigureAwait(false);
                List<PlanningSessionMessage> messages = await _Database.PlanningSessionMessages.EnumerateBySessionAsync(session.Id).ConfigureAwait(false);

                if (IsStopRequested(session.Id))
                    return;

                string promptFilePath = await WritePromptFileAsync(session, captain, vessel, dock, messages, CancellationToken.None).ConfigureAwait(false);
                string prompt = "Read `" + promptFilePath + "` and continue this Armada planning conversation. Stay in planning mode and answer the latest user message directly.";

                string turnDir = Path.Combine(_Settings.LogDirectory, "planning-sessions", session.Id);
                Directory.CreateDirectory(turnDir);
                string logFilePath = Path.Combine(turnDir, "session.log");
                string finalMessageFilePath = Path.Combine(turnDir, "final-" + assistantMessage.Id + ".txt");

                Armada.Runtimes.Interfaces.IAgentRuntime runtime = await CreatePlanningRuntimeAsync(session, captain, vessel, dock.HarborId, CancellationToken.None).ConfigureAwait(false);
                if (runtime is RemoteAgentRuntime)
                    prompt = InlinePromptFile(prompt, promptFilePath);
                TaskCompletionSource<int?> exitSource = new TaskCompletionSource<int?>(TaskCreationOptions.RunContinuationsAsynchronously);
                object outputLock = new object();
                BoundedTextBuffer output = new BoundedTextBuffer(_MaxPlanningOutputChars);
                // Turn telemetry is recorded by the same component as conversation turns, on the monotonic clock: a
                // wall-clock difference grows by however long the host slept during the turn (or goes negative on a
                // backward NTP step).
                Armada.Core.Services.ChatTurnTelemetryRecorder telemetry = new Armada.Core.Services.ChatTurnTelemetryRecorder();

                bool isMux = captain.Runtime == AgentRuntimeEnum.Mux;
                bool isOpenCode = captain.Runtime == AgentRuntimeEnum.OpenCode;
                string? providerFailure = null;

                // Claude Code streams token-by-token only in streaming-JSON mode. Enable it for the interactive
                // planning turn so the reply renders incrementally (matching Ask Armada); the delta events are
                // parsed in ExtractPlanningStreamText. Other planning flows (summaries) keep --print text.
                bool isClaudeStream = captain.Runtime == AgentRuntimeEnum.ClaudeCode;
                if (isClaudeStream && runtime is ClaudeCodeRuntime claudePlanningRuntime)
                {
                    claudePlanningRuntime.StreamJsonOutput = true;
                }
                else if (isClaudeStream && runtime is RemoteAgentRuntime remotePlanningRuntime)
                {
                    remotePlanningRuntime.StreamJsonOutput = true;
                }
                _ActiveTurns.TryGetValue(session.Id, out TurnState? currentTurn);
                bool showThinking = currentTurn?.ShowThinking ?? false;
                bool streamReply = currentTurn?.Stream ?? true;

                // For non-Mux runtimes (no native thinking channel), ask the model to emit a delimited
                // reasoning block that we lift out of the final reply, as in a conversation.
                if (showThinking && !isMux)
                {
                    prompt = prompt + " Before your final answer, briefly work through your reasoning inside a single block delimited by <thinking> and </thinking>, then write the answer after the closing </thinking> tag.";
                }

                runtime.OnStdoutReceived += (processId, line) =>
                {
                    // For Mux, parse the structured protocol events: stream assistant_text into the reply and
                    // surface tool-call activity to the transcript. Other runtimes stream plain text lines.
                    // Subscribing to stdout-only keeps CLI stderr banners out of the captured transcript.
                    if (isOpenCode && OpenCodeStreamEvent.TryParse(line, out OpenCodeStreamEvent? openCodeEvent) && openCodeEvent != null)
                    {
                        string? failureText = openCodeEvent.DescribeProviderFailure();
                        if (failureText != null)
                        {
                            lock (outputLock) providerFailure = failureText;
                            return;
                        }
                    }

                    telemetry.ObserveLine(captain.Runtime, line);
                    string? delta = ExtractPlanningStreamText(isMux, isClaudeStream, session.Id, assistantMessage.Id, line);
                    if (String.IsNullOrEmpty(delta)) return;

                    string updatedContent;
                    lock (outputLock)
                    {
                        if (isMux || isClaudeStream)
                        {
                            // Mux assistant_text and Claude text_delta events are partial tokens: append raw
                            // (no line breaks) so the streamed reply reads naturally.
                            output.Append(delta);
                        }
                        else
                        {
                            output.AppendLine(delta);
                        }
                        updatedContent = output.ToString();
                    }

                    assistantMessage.Content = updatedContent;
                    assistantMessage.LastUpdateUtc = DateTime.UtcNow;
                    if (streamReply) BroadcastMessageUpdated(assistantMessage);
                };
                runtime.OnProcessExited += (processId, exitCode) => exitSource.TrySetResult(exitCode);

                if (IsStopRequested(session.Id))
                    return;

                Armada.Core.Services.CaptainEligibility.RequireActive(await RequireSessionCaptainAsync(captain.Id, session.Id, CancellationToken.None).ConfigureAwait(false));
                await Armada.Runtimes.Logins.RuntimeLoginBinding.BindAsync(runtime, captain, _RuntimeFactory.LoginResolver, CancellationToken.None).ConfigureAwait(false);
                int processId = await runtime.StartAsync(
                    dock.WorktreePath ?? vessel.WorkingDirectory ?? vessel.LocalPath ?? Directory.GetCurrentDirectory(),
                    prompt,
                    logFilePath: logFilePath,
                    finalMessageFilePath: finalMessageFilePath,
                    model: captain.Model,
                    captain: captain,
                    showThinking: showThinking).ConfigureAwait(false);

                session.ProcessId = processId;
                session.LastUpdateUtc = DateTime.UtcNow;
                await _Database.PlanningSessions.UpdateAsync(session).ConfigureAwait(false);
                BroadcastSessionChanged(session);

                captain.ProcessId = processId;
                captain.LastHeartbeatUtc = DateTime.UtcNow;
                captain.LastUpdateUtc = DateTime.UtcNow;
                await UpdateSessionCaptainAsync(captain, session.Id).ConfigureAwait(false);

                int? exitCode = await exitSource.Task.ConfigureAwait(false);

                string? recordedFailure;
                lock (outputLock) recordedFailure = providerFailure;

                string finalContent = assistantMessage.Content ?? String.Empty;
                if (!String.IsNullOrWhiteSpace(recordedFailure))
                {
                    finalContent = recordedFailure!;
                }
                else
                {
                    try
                    {
                        if (File.Exists(finalMessageFilePath))
                        {
                            string artifact = await File.ReadAllTextAsync(finalMessageFilePath).ConfigureAwait(false);
                            if (!String.IsNullOrWhiteSpace(artifact))
                                finalContent = artifact.Trim();
                        }
                    }
                    catch
                    {
                    }
                }

                if (String.IsNullOrWhiteSpace(finalContent) && exitCode.HasValue && exitCode.Value != 0)
                {
                    finalContent = "Planning turn exited with code " + exitCode.Value + " before producing a final response.";
                }

                // Lift the prompt-instructed reasoning out of a non-Mux reply into the thinking channel.
                if (showThinking && !isMux)
                {
                    string reply = finalContent;
                    string extractedThinking = ExtractThinkingBlock(ref reply);
                    if (!String.IsNullOrEmpty(extractedThinking))
                    {
                        finalContent = reply;
                        EmitPlanningThinking(session.Id, new { sessionId = session.Id, messageId = assistantMessage.Id, delta = extractedThinking });
                    }
                }

                assistantMessage.Content = finalContent.Trim();
                assistantMessage.LastUpdateUtc = DateTime.UtcNow;
                assistantMessage.Metrics = telemetry.Build(assistantMessage.Content, null);

                // Best-effort token accounting for the planning turn: the runtime's reported usage where it has one
                // (Claude Code's result event, Codex, OpenCode, pi, mux's run_completed usage), otherwise output estimated from the reply.
                using IDisposable planned = Armada.Core.Services.WorkContext.Push(new WorkAttribution { TriggerKind = WorkTriggerKindEnum.Person });
                await Armada.Core.Services.TokenUsageCapture.CaptureAsync(
                    _Database, _Logging, "planning",
                    model: captain.Model,
                    runtime: captain.Runtime.ToString(),
                    tenantId: session.TenantId,
                    userId: null,
                    vesselId: String.IsNullOrEmpty(session.VesselId) ? null : session.VesselId,
                    captainId: captain.Id,
                    sourceId: session.Id,
                    inputTokens: telemetry.InputTokens,
                    outputTokens: telemetry.OutputTokens,
                    cachedTokens: telemetry.CachedTokens,
                    inputText: null,
                    outputText: assistantMessage.Content,
                    token: CancellationToken.None,
                    harborId: (runtime as RemoteAgentRuntime)?.HarborId).ConfigureAwait(false);

                await _Database.PlanningSessionMessages.UpdateAsync(assistantMessage).ConfigureAwait(false);
                BroadcastMessageUpdated(assistantMessage);

                captain = await RequireSessionCaptainAsync(session.CaptainId, session.Id, CancellationToken.None).ConfigureAwait(false);
                captain.ProcessId = null;
                captain.LastHeartbeatUtc = DateTime.UtcNow;
                captain.LastUpdateUtc = DateTime.UtcNow;
                await UpdateSessionCaptainAsync(captain, session.Id).ConfigureAwait(false);

                session = await RequireSessionAsync(session.Id, CancellationToken.None).ConfigureAwait(false);
                bool stopRequested = _ActiveTurns.TryGetValue(session.Id, out TurnState? turnState) && turnState.StopRequested;
                session.ProcessId = null;
                if (!stopRequested && session.Status == PlanningSessionStatusEnum.Responding)
                {
                    session.Status = PlanningSessionStatusEnum.Active;
                    session.FailureReason = String.IsNullOrWhiteSpace(recordedFailure) ? null : recordedFailure;
                }
                session.LastUpdateUtc = DateTime.UtcNow;
                await _Database.PlanningSessions.UpdateAsync(session).ConfigureAwait(false);
                BroadcastSessionChanged(session);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "planning turn error for session " + sessionId + ": " + ex.ToString());
                try
                {
                    PlanningSession? session = await _Database.PlanningSessions.ReadAsync(sessionId).ConfigureAwait(false);
                    PlanningSessionMessage? assistantMessage = await _Database.PlanningSessionMessages.ReadAsync(assistantMessageId).ConfigureAwait(false);
                    if (assistantMessage != null)
                    {
                        assistantMessage.Content = "Planning response failed: " + ex.Message;
                        assistantMessage.LastUpdateUtc = DateTime.UtcNow;
                        await _Database.PlanningSessionMessages.UpdateAsync(assistantMessage).ConfigureAwait(false);
                        BroadcastMessageUpdated(assistantMessage);
                    }

                    if (session != null)
                    {
                        session.ProcessId = null;
                        if (session.Status == PlanningSessionStatusEnum.Responding && (!_ActiveTurns.TryGetValue(session.Id, out TurnState? turnState) || !turnState.StopRequested))
                        {
                            session.Status = PlanningSessionStatusEnum.Active;
                            session.FailureReason = ex.Message;
                        }
                        session.LastUpdateUtc = DateTime.UtcNow;
                        await _Database.PlanningSessions.UpdateAsync(session).ConfigureAwait(false);
                        BroadcastSessionChanged(session);
                    }

                    if (session != null)
                    {
                        Captain? captain = await _Database.Captains.ReadAsync(session.CaptainId).ConfigureAwait(false);
                        if (captain != null)
                        {
                            captain.ProcessId = null;
                            if (captain.State != CaptainStateEnum.Planning)
                                captain.State = CaptainStateEnum.Planning;
                                captain.CurrentSessionId = session.Id;
                            captain.LastHeartbeatUtc = DateTime.UtcNow;
                            captain.LastUpdateUtc = DateTime.UtcNow;
                            await UpdateSessionCaptainAsync(captain, session.Id).ConfigureAwait(false);
                            _WebSocketHub?.BroadcastCaptainChange(captain);
                        }
                    }
                }
                catch (Exception nestedEx)
                {
                    _Logging.Warn(_Header + "planning turn recovery error for session " + sessionId + ": " + nestedEx.Message);
                }
            }
            finally
            {
                _ActiveTurns.TryRemove(sessionId, out _);
            }
        }

        private async Task<bool> WaitForTurnAvailabilityAsync(string sessionId, TimeSpan timeout, CancellationToken token)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            while (stopwatch.Elapsed < timeout)
            {
                if (!_ActiveTurns.ContainsKey(sessionId))
                    return true;

                await Task.Delay(100, token).ConfigureAwait(false);
            }

            return !_ActiveTurns.ContainsKey(sessionId);
        }

        private bool ShouldStopOnRecovery(PlanningSession session, DateTime nowUtc)
        {
            if (_Settings.PlanningSessionInactivityTimeoutMinutes > 0)
            {
                DateTime inactivityCutoff = nowUtc.AddMinutes(-_Settings.PlanningSessionInactivityTimeoutMinutes);
                if (ShouldStopForInactivity(session, inactivityCutoff))
                    return true;
            }

            if (_Settings.PlanningSessionAbandonmentTimeoutMinutes > 0)
            {
                DateTime abandonmentCutoff = nowUtc.AddMinutes(-_Settings.PlanningSessionAbandonmentTimeoutMinutes);
                if (ShouldStopForAbandonment(session, abandonmentCutoff))
                    return true;
            }

            return false;
        }

        private static bool ShouldStopForInactivity(PlanningSession session, DateTime inactivityCutoffUtc)
        {
            return IsIdleSessionWithoutRunningProcess(session)
                && session.LastUpdateUtc < inactivityCutoffUtc;
        }

        private static bool ShouldStopForAbandonment(PlanningSession session, DateTime abandonmentCutoffUtc)
        {
            return IsIdleSessionWithoutRunningProcess(session)
                && session.LastUpdateUtc < abandonmentCutoffUtc;
        }

        private static bool IsIdleSessionWithoutRunningProcess(PlanningSession session)
        {
            return (session.Status == PlanningSessionStatusEnum.Active || session.Status == PlanningSessionStatusEnum.Responding)
                && !session.ProcessId.HasValue;
        }

        private async Task<string> WritePromptFileAsync(
            PlanningSession session,
            Captain captain,
            Vessel vessel,
            Dock dock,
            List<PlanningSessionMessage> messages,
            CancellationToken token)
        {
            string turnDir = Path.Combine(_Settings.LogDirectory, "planning-sessions", session.Id);
            Directory.CreateDirectory(turnDir);

            string filePath = Path.Combine(turnDir, "context.md");
            string playbookMarkdown = await RenderPlaybooksMarkdownAsync(session, token).ConfigureAwait(false);

            List<Objective> imported = await new ImportedObjectiveText(_Database).ForPlanningSessionAsync(session, token).ConfigureAwait(false);
            await File.WriteAllTextAsync(filePath, RenderContext(session, captain, vessel, dock, messages, playbookMarkdown, imported, await PersonLocale.PromptLineForAsync(_Database, session.UserId, token).ConfigureAwait(false)), token).ConfigureAwait(false);
            return filePath;
        }

        // The file a planning turn reads. What the conversation quotes from an imported backlog item is wrapped (AG-2.28).
        internal static string RenderContext(PlanningSession session, Captain captain, Vessel vessel, Dock dock, List<PlanningSessionMessage> messages, string playbookMarkdown, IReadOnlyList<Objective> imported, string language)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("# Armada Planning Session");
            builder.AppendLine();
            builder.AppendLine("You are helping a human plan work before dispatching it through Armada.");
            builder.AppendLine("Stay in planning mode. You may inspect the repository and reason concretely, but do not claim that work has been dispatched, landed, or merged unless the transcript explicitly says that already happened.");
            builder.AppendLine(language);
            builder.AppendLine();
            builder.AppendLine("## Session Context");
            builder.AppendLine("- Session ID: `" + session.Id + "`");
            builder.AppendLine("- Captain: `" + captain.Name + "` (`" + captain.Runtime + "`)");
            builder.AppendLine("- Vessel: `" + vessel.Name + "`");
            builder.AppendLine("- Branch: `" + (dock.BranchName ?? session.BranchName ?? vessel.DefaultBranch) + "`");
            if (!String.IsNullOrWhiteSpace(session.PipelineId))
                builder.AppendLine("- Pipeline ID: `" + session.PipelineId + "`");
            if (!String.IsNullOrWhiteSpace(captain.SystemInstructions))
            {
                builder.AppendLine();
                builder.AppendLine("## Captain Instructions");
                builder.AppendLine(captain.SystemInstructions.Trim());
            }
            if (!String.IsNullOrWhiteSpace(vessel.ProjectContext))
            {
                builder.AppendLine();
                builder.AppendLine("## Project Context");
                builder.AppendLine(vessel.ProjectContext.Trim());
            }
            if (!String.IsNullOrWhiteSpace(vessel.StyleGuide))
            {
                builder.AppendLine();
                builder.AppendLine("## Style Guide");
                builder.AppendLine(vessel.StyleGuide.Trim());
            }
            if (vessel.EnableModelContext && !String.IsNullOrWhiteSpace(vessel.ModelContext))
            {
                builder.AppendLine();
                builder.AppendLine("## Model Context");
                builder.AppendLine(vessel.ModelContext.Trim());
            }
            if (!String.IsNullOrWhiteSpace(playbookMarkdown))
            {
                builder.AppendLine();
                builder.AppendLine("## Selected Playbooks");
                builder.AppendLine(playbookMarkdown);
            }
            builder.AppendLine();
            builder.AppendLine("## Conversation Transcript");
            builder.AppendLine(RenderTranscript(messages, 24000, imported));
            builder.AppendLine();
            builder.AppendLine("## Response Guidance");
            builder.AppendLine("- Continue the conversation naturally.");
            builder.AppendLine("- Be concrete about architecture, implementation order, and risk when relevant.");
            builder.AppendLine("- If useful, include a short `Dispatch Draft` section that could be sent to Armada: one mission, or a few small missions naming the earlier mission each builds on (only when it needs that code) and the files each owns, with no file owned by two missions that can run at the same time.");

            return UntrustedContent.WithGuidance(builder.ToString());
        }

        private async Task<string> RenderPlaybooksMarkdownAsync(PlanningSession session, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(session.TenantId) || session.SelectedPlaybooks.Count == 0)
                return String.Empty;

            try
            {
                List<Playbook> playbooks = await _Playbooks.ResolveSelectionsAsync(session.TenantId!, session.SelectedPlaybooks, token).ConfigureAwait(false);
                List<string> sections = new List<string>();
                for (int i = 0; i < playbooks.Count; i++)
                {
                    Playbook playbook = playbooks[i];
                    SelectedPlaybook selection = session.SelectedPlaybooks[i];
                    sections.Add(
                        "### " + playbook.FileName + "\n" +
                        "- Delivery Mode: `" + selection.DeliveryMode + "`\n" +
                        (!String.IsNullOrWhiteSpace(playbook.Description) ? playbook.Description!.Trim() + "\n\n" : "\n") +
                        playbook.Content.Trim());
                }

                return String.Join("\n\n", sections);
            }
            catch (Exception ex)
            {
                return "_Playbook context could not be loaded: " + ex.Message + "_";
            }
        }

        private static string RenderTranscript(List<PlanningSessionMessage> messages, int maxChars, IReadOnlyList<Objective> imported)
        {
            List<string> parts = messages
                .OrderBy(m => m.Sequence)
                .Select(m => "### " + m.Role + "\n" + ImportedObjectiveText.Guard((m.Content ?? String.Empty).Trim(), imported))
                .ToList();
            string transcript = String.Join("\n\n", parts).Trim();
            if (transcript.Length <= maxChars)
                return transcript;

            return "... transcript truncated ...\n\n" + UntrustedContent.KeepBoundaries(transcript.Substring(transcript.Length - maxChars, maxChars));
        }

        private async Task<string> RunRuntimePromptAsync(
            PlanningSession session,
            Captain captain,
            Vessel vessel,
            string prompt,
            string promptFilePath,
            string logFilePath,
            string finalMessageFilePath,
            CancellationToken token)
        {
            string? pinnedHarborId = null;
            if (session.DockId != null)
                pinnedHarborId = (await RequireDockAsync(session.DockId, token).ConfigureAwait(false)).HarborId;
            Armada.Runtimes.Interfaces.IAgentRuntime runtime = await CreatePlanningRuntimeAsync(session, captain, vessel, pinnedHarborId, token).ConfigureAwait(false);
            if (runtime is RemoteAgentRuntime)
                prompt = InlinePromptFile(prompt, promptFilePath);
            TaskCompletionSource<int?> exitSource = new TaskCompletionSource<int?>(TaskCreationOptions.RunContinuationsAsynchronously);
            BoundedTextBuffer output = new BoundedTextBuffer(_MaxPlanningOutputChars);
            object outputLock = new object();
            int? processId = null;
            string? providerFailure = null;

            runtime.OnStdoutReceived += (processId, line) =>
            {
                // Drop structured protocol events so only assistant/summary text is captured. Subscribing
                // to stdout-only keeps CLI stderr banners (e.g. Codex's stdin/version preamble) out of the
                // captured reply.
                if (captain.Runtime == AgentRuntimeEnum.Mux && MuxRuntime.IsProtocolEventLine(line)) return;
                if (captain.Runtime == AgentRuntimeEnum.Pi && PiRuntime.IsProtocolEventLine(line))
                {
                    // pi streams reply text as text_delta fragments: join them without adding line breaks, and drop
                    // every other record (session header, thinking, tool calls, usage).
                    string? piText = PiRuntime.TryExtractAssistantText(line);
                    if (!String.IsNullOrEmpty(piText))
                    {
                        lock (outputLock)
                        {
                            output.Append(piText);
                        }
                    }
                    return;
                }

                if (captain.Runtime == AgentRuntimeEnum.Antigravity && AntigravityRuntime.IsProtocolEventLine(line))
                {
                    // agy streams reply text as text_delta fragments of agent_response steps: join them, and drop the
                    // init, tool step and result records (the result repeats the reply).
                    string? antigravityText = AntigravityRuntime.TryExtractAssistantText(line);
                    if (!String.IsNullOrEmpty(antigravityText))
                    {
                        lock (outputLock)
                        {
                            output.Append(antigravityText);
                        }
                    }
                    return;
                }

                if (captain.Runtime == AgentRuntimeEnum.OpenCode && OpenCodeRuntime.IsProtocolEventLine(line))
                {
                    if (OpenCodeStreamEvent.TryParse(line, out OpenCodeStreamEvent? openCodeEvent) && openCodeEvent != null)
                    {
                        string? failureText = openCodeEvent.DescribeProviderFailure();
                        if (failureText != null)
                        {
                            lock (outputLock) providerFailure = failureText;
                            return;
                        }
                    }

                    // Surface any human-visible text from the OpenCode event; drop the raw JSON envelope.
                    string? openCodeText = OpenCodeRuntime.TryExtractAssistantText(line);
                    if (!String.IsNullOrEmpty(openCodeText))
                    {
                        lock (outputLock)
                        {
                            output.AppendLine(openCodeText!);
                        }
                    }
                    return;
                }

                lock (outputLock)
                {
                    output.AppendLine(line);
                }
            };
            runtime.OnProcessExited += (processId, exitCode) => exitSource.TrySetResult(exitCode);

            try
            {
                Armada.Core.Services.CaptainEligibility.RequireActive(await RequireSessionCaptainAsync(captain.Id, session.Id, CancellationToken.None).ConfigureAwait(false));
                await Armada.Runtimes.Logins.RuntimeLoginBinding.BindAsync(runtime, captain, _RuntimeFactory.LoginResolver, token).ConfigureAwait(false);
                processId = await runtime.StartAsync(
                    session.DockId != null
                        ? (await RequireDockAsync(session.DockId, token).ConfigureAwait(false)).WorktreePath ?? vessel.WorkingDirectory ?? vessel.LocalPath ?? Directory.GetCurrentDirectory()
                        : vessel.WorkingDirectory ?? vessel.LocalPath ?? Directory.GetCurrentDirectory(),
                    prompt,
                    logFilePath: logFilePath,
                    finalMessageFilePath: finalMessageFilePath,
                    model: captain.Model,
                    captain: captain,
                    token: token).ConfigureAwait(false);

                session.ProcessId = processId;
                session.LastUpdateUtc = DateTime.UtcNow;
                await _Database.PlanningSessions.UpdateAsync(session, token).ConfigureAwait(false);
                BroadcastSessionChanged(session);

                captain.ProcessId = processId;
                captain.LastHeartbeatUtc = DateTime.UtcNow;
                captain.LastUpdateUtc = DateTime.UtcNow;
                await UpdateSessionCaptainAsync(captain, session.Id, token).ConfigureAwait(false);
                _WebSocketHub?.BroadcastCaptainChange(captain);

                int? exitCode = await exitSource.Task.ConfigureAwait(false);

                string? recordedFailure;
                string finalOutput;
                lock (outputLock)
                {
                    recordedFailure = providerFailure;
                    finalOutput = output.ToString().Trim();
                }

                if (!String.IsNullOrWhiteSpace(recordedFailure))
                {
                    finalOutput = recordedFailure!;
                    session.FailureReason = recordedFailure;
                    session.LastUpdateUtc = DateTime.UtcNow;
                    await _Database.PlanningSessions.UpdateAsync(session, token).ConfigureAwait(false);
                }
                else
                {
                    try
                    {
                        if (File.Exists(finalMessageFilePath))
                        {
                            string artifact = await File.ReadAllTextAsync(finalMessageFilePath, token).ConfigureAwait(false);
                            if (!String.IsNullOrWhiteSpace(artifact))
                                finalOutput = artifact.Trim();
                        }
                    }
                    catch
                    {
                    }
                }

                if (String.IsNullOrWhiteSpace(finalOutput) && exitCode.HasValue && exitCode.Value != 0)
                    finalOutput = "Planning helper prompt exited with code " + exitCode.Value + ".";

                return finalOutput;
            }
            finally
            {
                if (processId.HasValue)
                {
                    try
                    {
                        PlanningSession? refreshedSession = await _Database.PlanningSessions.ReadAsync(session.Id, CancellationToken.None).ConfigureAwait(false);
                        if (refreshedSession != null && refreshedSession.ProcessId.HasValue)
                        {
                            refreshedSession.ProcessId = null;
                            refreshedSession.LastUpdateUtc = DateTime.UtcNow;
                            await _Database.PlanningSessions.UpdateAsync(refreshedSession, CancellationToken.None).ConfigureAwait(false);
                            BroadcastSessionChanged(refreshedSession);
                        }
                    }
                    catch (Exception ex)
                    {
                        _Logging.Warn(_Header + "planning summary session cleanup failed for " + session.Id + ": " + ex.ToString());
                    }

                    try
                    {
                        Captain? refreshedCaptain = await _Database.Captains.ReadAsync(captain.Id, CancellationToken.None).ConfigureAwait(false);
                        if (refreshedCaptain != null && refreshedCaptain.ProcessId.HasValue)
                        {
                            refreshedCaptain.ProcessId = null;
                            refreshedCaptain.LastHeartbeatUtc = DateTime.UtcNow;
                            refreshedCaptain.LastUpdateUtc = DateTime.UtcNow;
                            await UpdateSessionCaptainAsync(refreshedCaptain, session.Id, CancellationToken.None).ConfigureAwait(false);
                            _WebSocketHub?.BroadcastCaptainChange(refreshedCaptain);
                        }
                    }
                    catch (Exception ex)
                    {
                        _Logging.Warn(_Header + "planning summary captain cleanup failed for " + captain.Id + ": " + ex.ToString());
                    }
                }
            }
        }

        private async Task<PlanningSessionMessage> ResolveSourceMessageAsync(PlanningSession session, string? messageId, CancellationToken token)
        {
            PlanningSessionMessage? sourceMessage = null;
            if (!String.IsNullOrWhiteSpace(messageId))
            {
                sourceMessage = await _Database.PlanningSessionMessages.ReadAsync(messageId, token).ConfigureAwait(false);
                if (sourceMessage == null || sourceMessage.PlanningSessionId != session.Id)
                    throw new KeyNotFoundException("Planning message not found: " + messageId);
            }
            else
            {
                List<PlanningSessionMessage> messages = await _Database.PlanningSessionMessages
                    .EnumerateBySessionAsync(session.Id, token)
                    .ConfigureAwait(false);
                sourceMessage = messages
                    .Where(m => String.Equals(m.Role, "Assistant", StringComparison.OrdinalIgnoreCase))
                    .Where(m => !String.IsNullOrWhiteSpace(m.Content))
                    .OrderByDescending(m => m.Sequence)
                    .FirstOrDefault();
            }

            if (sourceMessage == null)
                throw new InvalidOperationException("No assistant planning output is available.");

            return sourceMessage;
        }

        private string BuildDefaultDispatchTitle(PlanningSession session, PlanningSessionMessage sourceMessage)
        {
            if (!String.IsNullOrWhiteSpace(session.Title))
                return session.Title.Trim();

            string content = sourceMessage.Content.Trim();
            if (String.IsNullOrWhiteSpace(content))
                return "Planning Dispatch";

            string firstLine = content
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault()?
                .Trim() ?? "Planning Dispatch";
            if (firstLine.Length <= 80)
                return firstLine;

            return firstLine.Substring(0, 80).TrimEnd();
        }

        private PlanningSessionSummaryResponse BuildFallbackSummary(PlanningSession session, PlanningSessionMessage sourceMessage, string? preferredTitle)
        {
            string title = !String.IsNullOrWhiteSpace(preferredTitle)
                ? preferredTitle.Trim()
                : BuildDefaultDispatchTitle(session, sourceMessage);

            return new PlanningSessionSummaryResponse
            {
                SessionId = session.Id,
                MessageId = sourceMessage.Id,
                Title = title,
                Description = sourceMessage.Content.Trim(),
                Method = "assistant-fallback"
            };
        }

        // Keep entries that have a title; trim keys and drop a parentKey that names the mission itself.
        private static List<PlanningDraftMission> NormalizeDraftMissions(List<PlanningDraftMission>? missions)
        {
            List<PlanningDraftMission> kept = new List<PlanningDraftMission>();
            foreach (PlanningDraftMission? mission in missions ?? new List<PlanningDraftMission>())
            {
                if (mission == null || String.IsNullOrWhiteSpace(mission.Title)) continue;
                string? key = String.IsNullOrWhiteSpace(mission.Key) ? null : mission.Key.Trim();
                string? parentKey = String.IsNullOrWhiteSpace(mission.ParentKey) ? null : mission.ParentKey.Trim();
                kept.Add(new PlanningDraftMission
                {
                    Key = key,
                    ParentKey = parentKey != null && parentKey == key ? null : parentKey,
                    Title = mission.Title.Trim(),
                    Description = String.IsNullOrWhiteSpace(mission.Description) ? mission.Title.Trim() : mission.Description.Trim(),
                    OwnedPaths = (mission.OwnedPaths ?? new List<string>()).Select(OwnedPathMatcher.Normalize).Where(p => p.Length > 0).Distinct(StringComparer.Ordinal).ToList()
                });
            }
            return kept;
        }

        private bool TryParseSummaryResponse(string content, out PlanningSessionSummaryResponse? response)
        {
            response = null;

            // A fenced json block or a balanced object found by the string-aware scanner, deserialized into a typed
            // document; an object without a title or description is not the summary.
            if (!EmbeddedJsonExtractor.TryExtract<PlanningSummaryDraftDocument>(
                    content,
                    doc => !String.IsNullOrWhiteSpace(doc.Title) || !String.IsNullOrWhiteSpace(doc.Description),
                    out PlanningSummaryDraftDocument? document)
                || document == null)
                return false;

            response = new PlanningSessionSummaryResponse
            {
                Title = document.Title ?? String.Empty,
                Description = document.Description ?? String.Empty,
                Missions = NormalizeDraftMissions(document.Missions)
            };
            return true;
        }

        private bool IsStopRequested(string sessionId)
        {
            return _ActiveTurns.TryGetValue(sessionId, out TurnState? turnState) && turnState.StopRequested;
        }

        private async Task<PlanningSession> PrepareStopAsync(PlanningSession session, CancellationToken token)
        {
            session = await RequireSessionAsync(session.Id, token).ConfigureAwait(false);
            if (session.Status == PlanningSessionStatusEnum.Stopped || session.Status == PlanningSessionStatusEnum.Failed)
                return session;

            if (_ActiveTurns.TryGetValue(session.Id, out TurnState? turnState))
                turnState.StopRequested = true;

            if (session.Status != PlanningSessionStatusEnum.Stopping)
            {
                session.Status = PlanningSessionStatusEnum.Stopping;
                session.LastUpdateUtc = DateTime.UtcNow;
                session = await _Database.PlanningSessions.UpdateAsync(session, token).ConfigureAwait(false);
                BroadcastSessionChanged(session);
            }

            return session;
        }

        private Task<PlanningSession> EnsureStopOperation(string sessionId)
        {
            return _StopOperations.GetOrAdd(
                sessionId,
                id => Task.Run(() => CompleteStopAsync(id), CancellationToken.None));
        }

        private async Task<PlanningSession> CompleteStopAsync(string sessionId)
        {
            try
            {
                PlanningSession session = await RequireSessionAsync(sessionId, CancellationToken.None).ConfigureAwait(false);
                if (session.Status == PlanningSessionStatusEnum.Stopped || session.Status == PlanningSessionStatusEnum.Failed)
                    return session;

                Captain? captain = await _Database.Captains.ReadAsync(session.CaptainId).ConfigureAwait(false);

                if (session.ProcessId.HasValue && captain?.CurrentSessionId == session.Id)
                {
                    try
                    {
                        await StopPlanningProcessAsync(captain, session.ProcessId.Value, CancellationToken.None).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        _Logging.Warn(_Header + "error stopping planning process " + session.ProcessId.Value + " for session " + session.Id + ": " + ex.ToString());
                    }
                }

                if (!String.IsNullOrEmpty(session.DockId))
                {
                    try
                    {
                        await _Docks.ReclaimAsync(session.DockId, session.TenantId, CancellationToken.None).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        _Logging.Warn(_Header + "error reclaiming planning dock " + session.DockId + " for session " + session.Id + ": " + ex.ToString());
                    }
                }

                if (captain != null)
                {
                    await ReleaseSessionCaptainAsync(captain.Id, session.Id).ConfigureAwait(false);
                }

                session = await RequireSessionAsync(session.Id, CancellationToken.None).ConfigureAwait(false);
                session.Status = PlanningSessionStatusEnum.Stopped;
                session.ProcessId = null;
                session.CompletedUtc = DateTime.UtcNow;
                session.LastUpdateUtc = DateTime.UtcNow;
                session = await _Database.PlanningSessions.UpdateAsync(session).ConfigureAwait(false);
                BroadcastSessionChanged(session);

                await _EmitEventAsync(
                    "planning-session.stopped",
                    "Planning session " + session.Id + " stopped",
                    "planning-session",
                    session.Id,
                    session.CaptainId,
                    null,
                    session.VesselId,
                    null).ConfigureAwait(false);

                return session;
            }
            finally
            {
                _StopOperations.TryRemove(sessionId, out _);
            }
        }

        private string? ExtractPlanningStreamText(bool isMux, bool isClaudeStream, string sessionId, string messageId, string line)
        {
            // Claude Code streaming-JSON: the concatenation of the typed text deltas is the full reply; every other
            // event (init, message framing, result, tool use) and any non-event line yields nothing.
            if (isClaudeStream)
                return ClaudeStreamLine.TryParse(line, out ClaudeStreamLine? claudeEvent) && claudeEvent != null ? claudeEvent.TextDelta : null;

            if (!isMux) return line;
            if (!MuxProtocolEvent.TryParse(line, out MuxProtocolEvent? muxEvent) || muxEvent == null) return line;

            switch (muxEvent.EventType)
            {
                case MuxProtocolEvent.AssistantText:
                    return muxEvent.Text;

                case MuxProtocolEvent.AssistantThinking:
                    // Mux reasoning channel (--show-thinking): stream it as its own event, as in a conversation.
                    if (!String.IsNullOrEmpty(muxEvent.Text))
                        EmitPlanningThinking(sessionId, new { sessionId, messageId, delta = muxEvent.Text });
                    break;

                case MuxProtocolEvent.ToolCallProposed:
                    if (muxEvent.ToolCall != null)
                    {
                        EmitPlanningTool(sessionId, new
                        {
                            sessionId,
                            messageId,
                            phase = "started",
                            id = muxEvent.ToolCall.Id,
                            name = muxEvent.ToolCall.Name,
                            arguments = TruncateJson(muxEvent.ToolCall.Arguments, 4000)
                        });
                    }
                    break;

                case MuxProtocolEvent.ToolCallCompleted:
                    {
                        bool? ok = muxEvent.Result?.Success;
                        string? resultJson = muxEvent.Result == null
                            ? null
                            : TruncateJson(muxEvent.Result.Content ?? JsonSerializer.Serialize(muxEvent.Result), 16000);
                        EmitPlanningTool(sessionId, new { sessionId, messageId, phase = "completed", id = muxEvent.ToolCallId, name = muxEvent.ToolName, ok, elapsedMs = muxEvent.ElapsedMs, result = resultJson });
                    }
                    break;

                default:
                    break;
            }

            return null;
        }

        private void EmitPlanningTool(string sessionId, object payload)
        {
            try { _WebSocketHub?.BroadcastToTenant(ResolveSessionTenant(sessionId), "planning-session.tool", String.Empty, payload); }
            catch { }
        }

        private void EmitPlanningThinking(string sessionId, object payload)
        {
            try { _WebSocketHub?.BroadcastToTenant(ResolveSessionTenant(sessionId), "planning-session.thinking", String.Empty, payload); }
            catch { }
        }

        private string? ResolveSessionTenant(string sessionId)
        {
            if (String.IsNullOrEmpty(sessionId)) return null;
            if (_SessionTenants.TryGetValue(sessionId, out string? cached)) return cached;
            try
            {
                PlanningSession? session = _Database.PlanningSessions.ReadAsync(sessionId).GetAwaiter().GetResult();
                string? tenantId = session?.TenantId;
                if (tenantId != null) _SessionTenants[sessionId] = tenantId;
                return tenantId;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Lift the prompt-instructed reasoning out of a non-Mux reply: return the concatenated text of
        /// every &lt;thinking&gt;...&lt;/thinking&gt; block and rewrite <paramref name="reply"/> to the answer with
        /// those blocks removed. If removing them would leave no answer, the reply is left intact and empty
        /// is returned.
        /// </summary>
        private static string ExtractThinkingBlock(ref string reply)
        {
            if (String.IsNullOrEmpty(reply)) return String.Empty;

            System.Text.RegularExpressions.MatchCollection matches = System.Text.RegularExpressions.Regex.Matches(
                reply, "<thinking>(.*?)</thinking>",
                System.Text.RegularExpressions.RegexOptions.Singleline | System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (matches.Count == 0) return String.Empty;

            StringBuilder collected = new StringBuilder();
            foreach (System.Text.RegularExpressions.Match match in matches)
            {
                string piece = match.Groups[1].Value.Trim();
                if (piece.Length == 0) continue;
                if (collected.Length > 0) collected.AppendLine();
                collected.Append(piece);
            }

            string stripped = System.Text.RegularExpressions.Regex.Replace(
                reply, "<thinking>.*?</thinking>", String.Empty,
                System.Text.RegularExpressions.RegexOptions.Singleline | System.Text.RegularExpressions.RegexOptions.IgnoreCase).Trim();
            if (String.IsNullOrWhiteSpace(stripped)) return String.Empty;

            reply = stripped;
            return collected.ToString().Trim();
        }

        private static string? TruncateJson(string? value, int max)
        {
            if (String.IsNullOrEmpty(value) || value!.Length <= max) return value;
            return value.Substring(0, max) + "... (truncated)";
        }

        /// <summary>
        /// Create the runtime of a planning turn or summary: on the Harbor the router picks (the dock's Harbor when the
        /// dock is pinned), or on the Admiral host.
        /// </summary>
        private async Task<Armada.Runtimes.Interfaces.IAgentRuntime> CreatePlanningRuntimeAsync(PlanningSession session, Captain captain, Vessel vessel, string? pinnedHarborId, CancellationToken token)
        {
            if (LaunchRouter == null) return CreatePlanningRuntime(captain);
            if (!captain.SupportsPlanningSessions)
                throw new InvalidOperationException(captain.PlanningSessionSupportReason ?? "This captain runtime is not supported for planning sessions.");

            CaptainLaunchContext launch = new CaptainLaunchContext(captain, "planning session")
            {
                Kind = Armada.Core.Harbor.HarborJobKindEnum.Planning,
                LineageRootKind = Armada.Core.Enums.LineageRootKindEnum.Person,
                LineageRootReference = session.Id,
                TenantId = session.TenantId,
                UserId = session.UserId,
                Vessel = vessel,
                PinnedHarborId = pinnedHarborId,
                AllowScratchWorkingDirectory = true
            };
            Armada.Runtimes.Interfaces.IAgentRuntime runtime = (await LaunchRouter.SelectAsync(launch, token).ConfigureAwait(false)).Runtime;
            if (!runtime.SupportsPlanningSessions)
                throw new InvalidOperationException("Runtime " + runtime.Name + " does not currently support planning sessions.");
            return runtime;
        }

        /// <summary>
        /// Stop a planning turn's process, on its Harbor when it runs on one.
        /// </summary>
        private async Task<Captain> RequireSessionCaptainAsync(string captainId, string sessionId, CancellationToken token)
        {
            Captain captain = await RequireCaptainAsync(captainId, token).ConfigureAwait(false);
            if (captain.CurrentSessionId != sessionId || captain.State != CaptainStateEnum.Planning || captain.ActiveMissionCount != 0)
                throw new InvalidOperationException("Captain no longer owns session " + sessionId + ".");
            return captain;
        }

        private async Task UpdateSessionCaptainAsync(Captain captain, string sessionId, CancellationToken token = default)
        {
            if (!await _Database.Captains.TryUpdateExclusiveAsync(captain.Id, sessionId, CaptainStateEnum.Planning, captain.ProcessId, token).ConfigureAwait(false))
            {
                // A stop can release ownership while StartAsync is still returning its PID.
                // Stop only the process this turn just started; never mutate the new owner's fields.
                if (captain.CurrentSessionId == sessionId && captain.ProcessId.HasValue)
                {
                    try { await StopPlanningProcessAsync(captain, captain.ProcessId.Value, CancellationToken.None).ConfigureAwait(false); }
                    catch (Exception ex) { _Logging.Warn(_Header + "could not stop detached session process: " + ex.Message); }
                }
                throw new InvalidOperationException("Captain no longer owns session " + sessionId + ".");
            }
            captain.State = CaptainStateEnum.Planning;
            captain.CurrentSessionId = sessionId;
        }

        private async Task ReleaseSessionCaptainAsync(string captainId, string sessionId)
        {
            if (await _Database.Captains.TryReleaseExclusiveAsync(captainId, sessionId, CancellationToken.None).ConfigureAwait(false))
            {
                Captain? released = await _Database.Captains.ReadAsync(captainId, CancellationToken.None).ConfigureAwait(false);
                if (released != null) _WebSocketHub?.BroadcastCaptainChange(released);
            }
        }

        private async Task StopPlanningProcessAsync(Captain captain, int processId, CancellationToken token)
        {
            if (LaunchRouter != null)
            {
                await LaunchRouter.StopAsync(captain.Runtime, processId, token).ConfigureAwait(false);
                return;
            }

            Armada.Runtimes.Interfaces.IAgentRuntime runtime = CreatePlanningRuntime(captain);
            await runtime.StopAsync(processId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Inline the Admiral-side context file into the prompt of a turn that runs on a Harbor, which cannot read it.
        /// </summary>
        private static string InlinePromptFile(string prompt, string promptFilePath)
        {
            return CaptainLaunchRouter.InlinePromptFile(prompt, promptFilePath);
        }

        private Armada.Runtimes.Interfaces.IAgentRuntime CreatePlanningRuntime(Captain captain)
        {
            if (!captain.SupportsPlanningSessions)
                throw new InvalidOperationException(captain.PlanningSessionSupportReason ?? "This captain runtime is not supported for planning sessions.");

            Armada.Runtimes.Interfaces.IAgentRuntime runtime = _RuntimeFactory.Create(captain.Runtime);
            if (!runtime.SupportsPlanningSessions)
                throw new InvalidOperationException("Runtime " + runtime.Name + " does not currently support planning sessions.");

            return runtime;
        }

        private void BroadcastSessionChanged(PlanningSession session)
        {
            _WebSocketHub?.BroadcastToTenant(
                session.TenantId,
                "planning-session.changed",
                "Planning session updated",
                new { session });
        }

        private void BroadcastMessageCreated(PlanningSessionMessage message)
        {
            _WebSocketHub?.BroadcastToTenant(
                message.TenantId,
                "planning-session.message.created",
                "Planning session message created",
                new
                {
                    sessionId = message.PlanningSessionId,
                    message
                });
        }

        private void BroadcastMessageUpdated(PlanningSessionMessage message)
        {
            _WebSocketHub?.BroadcastToTenant(
                message.TenantId,
                "planning-session.message.updated",
                "Planning session message updated",
                new
                {
                    sessionId = message.PlanningSessionId,
                    message
                });
        }

        private async Task<PlanningSession> RequireSessionAsync(string sessionId, CancellationToken token)
        {
            PlanningSession? session = await _Database.PlanningSessions.ReadAsync(sessionId, token).ConfigureAwait(false);
            if (session == null) throw new KeyNotFoundException("Planning session not found: " + sessionId);
            return session;
        }

        private async Task<PlanningSessionMessage> RequireMessageAsync(string messageId, CancellationToken token)
        {
            PlanningSessionMessage? message = await _Database.PlanningSessionMessages.ReadAsync(messageId, token).ConfigureAwait(false);
            if (message == null) throw new KeyNotFoundException("Planning session message not found: " + messageId);
            return message;
        }

        private async Task<Captain> RequireCaptainAsync(string captainId, CancellationToken token)
        {
            Captain? captain = await _Database.Captains.ReadAsync(captainId, token).ConfigureAwait(false);
            if (captain == null) throw new KeyNotFoundException("Captain not found: " + captainId);
            return captain;
        }

        private async Task<Vessel> RequireVesselAsync(string vesselId, CancellationToken token)
        {
            Vessel? vessel = await _Database.Vessels.ReadAsync(vesselId, token).ConfigureAwait(false);
            if (vessel == null) throw new KeyNotFoundException("Vessel not found: " + vesselId);
            return vessel;
        }

        private async Task<Dock> RequireDockAsync(string? dockId, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(dockId))
                throw new InvalidOperationException("Planning session does not have a dock.");
            Dock? dock = await _Database.Docks.ReadAsync(dockId, token).ConfigureAwait(false);
            if (dock == null) throw new KeyNotFoundException("Dock not found: " + dockId);
            return dock;
        }

        #endregion
    }
}
