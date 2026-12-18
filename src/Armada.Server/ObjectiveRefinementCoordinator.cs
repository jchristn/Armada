namespace Armada.Server
{
    using System.Diagnostics;
    using System.Text;
    using System.Text.Json;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Protocol;
    using Armada.Core.Services;
    using Armada.Core.Services.Localization;
    using Armada.Core.Services.Untrusted;
    using Armada.Core.Settings;
    using Armada.Runtimes;
    using Armada.Runtimes.Interfaces;
    using Armada.Server.WebSocket;
    using SyslogLogging;

    /// <summary>
    /// Coordinates captain-backed backlog refinement sessions without provisioning a dock.
    /// </summary>
    public class ObjectiveRefinementCoordinator
    {
        #region Public-Members

        /// <summary>
        /// Routes refinement turns and summaries to a connected, eligible Harbor or to the Admiral host with the policy
        /// missions use (including requireHarborForLaunch). On a Harbor the turn runs in the vessel's working directory
        /// when it exists there, otherwise in a Harbor scratch directory, and its context file is inlined into the
        /// prompt. Null always runs on the Admiral host.
        /// </summary>
        public CaptainLaunchRouter? LaunchRouter { get; set; } = null;

        #endregion

        private sealed class TurnState
        {
            private volatile bool _StopRequested = false;

            public bool StopRequested
            {
                get { return _StopRequested; }
                set { _StopRequested = value; }
            }
        }

        private readonly string _Header = "[ObjectiveRefinementCoordinator] ";
        private readonly LoggingModule _Logging;
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly AgentRuntimeFactory _RuntimeFactory;
        private readonly Func<string, string, string?, string?, string?, string?, string?, string?, Task> _EmitEventAsync;
        private readonly ArmadaWebSocketHub? _WebSocketHub;
        private const int _MaxRefinementOutputChars = 131072;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, TurnState> _ActiveTurns =
            new System.Collections.Concurrent.ConcurrentDictionary<string, TurnState>(StringComparer.Ordinal);
        private readonly System.Collections.Concurrent.ConcurrentDictionary<string, Task<ObjectiveRefinementSession>> _StopOperations =
            new System.Collections.Concurrent.ConcurrentDictionary<string, Task<ObjectiveRefinementSession>>(StringComparer.Ordinal);

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ObjectiveRefinementCoordinator(
            LoggingModule logging,
            DatabaseDriver database,
            ArmadaSettings settings,
            AgentRuntimeFactory runtimeFactory,
            Func<string, string, string?, string?, string?, string?, string?, string?, Task> emitEventAsync,
            ArmadaWebSocketHub? webSocketHub = null)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _RuntimeFactory = runtimeFactory ?? throw new ArgumentNullException(nameof(runtimeFactory));
            _EmitEventAsync = emitEventAsync ?? throw new ArgumentNullException(nameof(emitEventAsync));
            _WebSocketHub = webSocketHub;
        }

        /// <summary>
        /// Create a refinement session for an objective and reserve the selected captain.
        /// </summary>
        public async Task<ObjectiveRefinementSession> CreateAsync(
            string? tenantId,
            string? userId,
            Objective objective,
            Captain captain,
            Vessel? vessel,
            ObjectiveRefinementSessionCreateRequest request,
            CancellationToken token = default)
        {
            if (objective == null) throw new ArgumentNullException(nameof(objective));
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            if (request == null) throw new ArgumentNullException(nameof(request));

            if (!captain.SupportsPlanningSessions)
                throw new InvalidOperationException(captain.PlanningSessionSupportReason ?? "This captain runtime is not supported for refinement sessions.");
            await new Armada.Core.Services.FreezeGate(_Database).RequireOpenAsync(tenantId, token: token).ConfigureAwait(false);
            Armada.Core.Services.CaptainEligibility.RequireActive(captain);
            if (captain.State != CaptainStateEnum.Idle)
                throw new CaptainNotIdleException(captain.Id, captain.State, "Captain " + captain.Name + " is not idle.");

            List<ObjectiveRefinementSession> captainSessions = await _Database.ObjectiveRefinementSessions
                .EnumerateByCaptainAsync(captain.Id, token)
                .ConfigureAwait(false);
            if (captainSessions.Any(s =>
                s.Status == ObjectiveRefinementSessionStatusEnum.Active
                || s.Status == ObjectiveRefinementSessionStatusEnum.Responding
                || s.Status == ObjectiveRefinementSessionStatusEnum.Stopping))
            {
                throw new InvalidOperationException("Captain " + captain.Name + " already has an active refinement session.");
            }

            ObjectiveRefinementSession session = new ObjectiveRefinementSession
            {
                ObjectiveId = objective.Id,
                TenantId = tenantId,
                UserId = userId,
                CaptainId = captain.Id,
                FleetId = !String.IsNullOrWhiteSpace(request.FleetId) ? request.FleetId : vessel?.FleetId,
                VesselId = !String.IsNullOrWhiteSpace(request.VesselId) ? request.VesselId : vessel?.Id,
                Title = !String.IsNullOrWhiteSpace(request.Title) ? request.Title.Trim() : "Refine: " + objective.Title,
                Status = ObjectiveRefinementSessionStatusEnum.Created,
                CreatedUtc = DateTime.UtcNow,
                LastUpdateUtc = DateTime.UtcNow
            };

            session = await _Database.ObjectiveRefinementSessions.CreateAsync(session, token).ConfigureAwait(false);

            try
            {
                if (!await _Database.Captains.TryClaimExclusiveAsync(captain.Id, session.Id, CaptainStateEnum.Refining, token).ConfigureAwait(false))
                    throw new CaptainNotIdleException(captain.Id, (await _Database.Captains.ReadAsync(captain.Id, token).ConfigureAwait(false))?.State ?? captain.State,
                        "Captain " + captain.Name + " is already reserved or has active missions.");

                session.Status = ObjectiveRefinementSessionStatusEnum.Active;
                session.StartedUtc = DateTime.UtcNow;
                session.LastUpdateUtc = DateTime.UtcNow;
                session = await _Database.ObjectiveRefinementSessions.UpdateAsync(session, token).ConfigureAwait(false);

                captain.State = CaptainStateEnum.Refining;
                captain.CurrentSessionId = session.Id;
                captain.ProcessId = null;
                captain.LastHeartbeatUtc = DateTime.UtcNow;
                captain.LastUpdateUtc = DateTime.UtcNow;
                await UpdateSessionCaptainAsync(captain, session.Id, token).ConfigureAwait(false);
                _WebSocketHub?.BroadcastCaptainChange(captain);

                BroadcastSessionChanged(session);
                await _EmitEventAsync(
                    "objective-refinement-session.created",
                    "Objective refinement session " + session.Id + " created for captain " + captain.Name,
                    "objective-refinement-session",
                    session.Id,
                    captain.Id,
                    null,
                    session.VesselId,
                    null).ConfigureAwait(false);

                if (!String.IsNullOrWhiteSpace(request.InitialMessage))
                {
                    await SendMessageAsync(session, request.InitialMessage, token).ConfigureAwait(false);
                }

                return session;
            }
            catch (Exception ex)
            {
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

                session.Status = ObjectiveRefinementSessionStatusEnum.Failed;
                session.FailureReason = ex.Message;
                session.CompletedUtc = DateTime.UtcNow;
                session.LastUpdateUtc = DateTime.UtcNow;
                await _Database.ObjectiveRefinementSessions.UpdateAsync(session, CancellationToken.None).ConfigureAwait(false);
                BroadcastSessionChanged(session);
                throw;
            }
        }

        /// <summary>
        /// Append a user message and start a background refinement turn.
        /// </summary>
        public async Task<ObjectiveRefinementMessage> SendMessageAsync(
            ObjectiveRefinementSession session,
            string content,
            CancellationToken token = default)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (String.IsNullOrWhiteSpace(content)) throw new ArgumentNullException(nameof(content));

            session = await RequireSessionAsync(session.Id, token).ConfigureAwait(false);
            Armada.Core.Services.CaptainEligibility.RequireActive(await RequireSessionCaptainAsync(session.CaptainId, session.Id, token).ConfigureAwait(false));
            if (session.Status != ObjectiveRefinementSessionStatusEnum.Active)
                throw new InvalidOperationException("Objective refinement session " + session.Id + " is not ready for a new message.");
            await new Armada.Core.Services.FreezeGate(_Database).RequireOpenAsync(session.TenantId, token: token).ConfigureAwait(false);
            TurnState turn = new TurnState();
            if (!_ActiveTurns.TryAdd(session.Id, turn))
                throw new InvalidOperationException("Objective refinement session " + session.Id + " is already generating a response.");

            try
            {
                return await BeginTurnAsync(session, content, turn, token).ConfigureAwait(false);
            }
            catch
            {
                ReleaseTurn(session.Id, turn);
                throw;
            }
        }

        private async Task<ObjectiveRefinementMessage> BeginTurnAsync(
            ObjectiveRefinementSession session,
            string content,
            TurnState turn,
            CancellationToken token)
        {
            List<ObjectiveRefinementMessage> existingMessages = await _Database.ObjectiveRefinementMessages
                .EnumerateBySessionAsync(session.Id, token)
                .ConfigureAwait(false);
            int nextSequence = existingMessages.Count == 0 ? 1 : existingMessages.Max(m => m.Sequence) + 1;

            ObjectiveRefinementMessage userMessage = new ObjectiveRefinementMessage
            {
                ObjectiveRefinementSessionId = session.Id,
                ObjectiveId = session.ObjectiveId,
                TenantId = session.TenantId,
                UserId = session.UserId,
                Role = "User",
                Sequence = nextSequence,
                Content = content.Trim(),
                CreatedUtc = DateTime.UtcNow,
                LastUpdateUtc = DateTime.UtcNow
            };
            userMessage = await _Database.ObjectiveRefinementMessages.CreateAsync(userMessage, token).ConfigureAwait(false);
            BroadcastMessageCreated(userMessage);

            ObjectiveRefinementMessage assistantMessage = new ObjectiveRefinementMessage
            {
                ObjectiveRefinementSessionId = session.Id,
                ObjectiveId = session.ObjectiveId,
                TenantId = session.TenantId,
                UserId = session.UserId,
                Role = "Assistant",
                Sequence = nextSequence + 1,
                Content = String.Empty,
                CreatedUtc = DateTime.UtcNow,
                LastUpdateUtc = DateTime.UtcNow
            };
            assistantMessage = await _Database.ObjectiveRefinementMessages.CreateAsync(assistantMessage, token).ConfigureAwait(false);
            BroadcastMessageCreated(assistantMessage);

            session.Status = ObjectiveRefinementSessionStatusEnum.Responding;
            session.ProcessId = null;
            session.FailureReason = null;
            session.LastUpdateUtc = DateTime.UtcNow;
            session = await _Database.ObjectiveRefinementSessions.UpdateAsync(session, token).ConfigureAwait(false);
            BroadcastSessionChanged(session);

            string sessionId = session.Id;
            string assistantMessageId = assistantMessage.Id;
            _ = Task.Run(() => ExecuteTurnAsync(sessionId, assistantMessageId, turn), CancellationToken.None);
            return userMessage;
        }

        /// <summary>
        /// Mark a session as stopping and stop it asynchronously.
        /// </summary>
        public async Task<ObjectiveRefinementSession> RequestStopAsync(ObjectiveRefinementSession session, CancellationToken token = default)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));

            session = await PrepareStopAsync(session, token).ConfigureAwait(false);
            if (session.Status == ObjectiveRefinementSessionStatusEnum.Stopped || session.Status == ObjectiveRefinementSessionStatusEnum.Failed)
                return session;

            _ = EnsureStopOperation(session.Id);
            return session;
        }

        /// <summary>
        /// Stop a refinement session and release the captain.
        /// </summary>
        public async Task<ObjectiveRefinementSession> StopAsync(ObjectiveRefinementSession session, CancellationToken token = default)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));

            session = await PrepareStopAsync(session, token).ConfigureAwait(false);
            if (session.Status == ObjectiveRefinementSessionStatusEnum.Stopped || session.Status == ObjectiveRefinementSessionStatusEnum.Failed)
                return session;

            Task<ObjectiveRefinementSession> stopTask = EnsureStopOperation(session.Id);
            return await stopTask.ConfigureAwait(false);
        }

        /// <summary>
        /// Generate a structured objective summary from a refinement session. AcceptanceCriteria, NonGoals, and
        /// RolloutConstraints each hold at most <see cref="CollectionLimits.MaxConfigItems"/> items.
        /// </summary>
        /// <exception cref="CollectionLimitExceededException">Thrown when the generated summary has a list over MaxConfigItems.</exception>
        public async Task<ObjectiveRefinementSummaryResponse> SummarizeAsync(
            ObjectiveRefinementSession session,
            ObjectiveRefinementSummaryRequest request,
            CancellationToken token = default)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (request == null) throw new ArgumentNullException(nameof(request));

            session = await RequireSessionAsync(session.Id, token).ConfigureAwait(false);
            TurnState summaryTurn = new TurnState();
            if (!_ActiveTurns.TryAdd(session.Id, summaryTurn))
                throw new InvalidOperationException("Objective refinement session " + session.Id + " is already generating a response.");

            try
            {
                Objective objective = await RequireObjectiveAsync(session.ObjectiveId, token).ConfigureAwait(false);
                ObjectiveRefinementMessage sourceMessage = await ResolveSourceMessageAsync(session, request.MessageId, token).ConfigureAwait(false);
                Captain captain = await RequireSessionCaptainAsync(session.CaptainId, session.Id, token).ConfigureAwait(false);
                Armada.Core.Services.CaptainEligibility.RequireActive(captain);
                Vessel? vessel = await TryReadVesselAsync(session.VesselId, token).ConfigureAwait(false);
                List<ObjectiveRefinementMessage> messages = await _Database.ObjectiveRefinementMessages
                    .EnumerateBySessionAsync(session.Id, token)
                    .ConfigureAwait(false);

                string promptFilePath = await WritePromptFileAsync(session, objective, captain, vessel, messages, token).ConfigureAwait(false);
                string prompt =
                    "Read `" + promptFilePath + "` and the selected refinement message below.\n" +
                    "Produce a structured backlog-refinement summary for Armada.\n" +
                    "Return JSON only with keys `summary`, `acceptanceCriteria`, `nonGoals`, `rolloutConstraints`, `suggestedPipelineId`, and optionally `suggestedSlices`.\n" +
                    "- `suggestedSlices` is an optional list of `{title, parent}` small slices for later planning; `parent` is an earlier 1-based index only when a slice needs another's code, otherwise null.\n" +
                    "- `summary` must be concise and implementation-oriented.\n" +
                    "- Each list must be an array of strings.\n" +
                    "- Keep only concrete items that materially clarify future implementation.\n" +
                    "- Use `suggestedPipelineId` only when the transcript strongly supports a specific pipeline id already known to the user.\n" +
                    "- Do not invent IDs or requirements not grounded in the transcript.\n\n" +
                    "Selected refinement message:\n" +
                    ImportedObjectiveText.Guard(sourceMessage.Content.Trim(), new[] { objective });

                string turnDir = Path.Combine(_Settings.LogDirectory, "objective-refinement-sessions", session.Id);
                Directory.CreateDirectory(turnDir);
                string finalMessageFilePath = Path.Combine(turnDir, "summary-" + Guid.NewGuid().ToString("N") + ".txt");
                string logFilePath = Path.Combine(turnDir, "summary.log");

                ObjectiveRefinementSummaryResponse draft = BuildFallbackSummary(session, sourceMessage);
                try
                {
                    string runtimeOutput = await RunRuntimePromptAsync(session, captain, vessel, prompt, promptFilePath, logFilePath, finalMessageFilePath, token).ConfigureAwait(false);
                    if (TryParseSummaryResponse(runtimeOutput, out ObjectiveRefinementSummaryResponse? parsed) && parsed != null)
                    {
                        parsed.SessionId = session.Id;
                        parsed.MessageId = sourceMessage.Id;
                        if (String.IsNullOrWhiteSpace(parsed.Summary))
                            parsed.Summary = draft.Summary;
                        parsed.AcceptanceCriteria = NormalizeLines(parsed.AcceptanceCriteria);
                        parsed.NonGoals = NormalizeLines(parsed.NonGoals);
                        parsed.RolloutConstraints = NormalizeLines(parsed.RolloutConstraints);
                        parsed.SuggestedPipelineId = Normalize(parsed.SuggestedPipelineId);
                        draft = parsed;
                        draft.Method = "runtime-json";
                    }
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "objective refinement summary fallback for session " + session.Id + ": " + ex.ToString());
                }

                // The lists come from model output; a summary with more items than an objective may store is rejected
                // (CollectionLimitExceeded) rather than cut short.
                CollectionBounds.Validate(draft);

                _WebSocketHub?.BroadcastToTenant(
                    session.TenantId,
                    "objective-refinement-session.summary.created",
                    "Objective refinement summary created",
                    new
                    {
                        sessionId = session.Id,
                        messageId = sourceMessage.Id,
                        summary = draft
                    });

                await _EmitEventAsync(
                    "objective-refinement-session.summary.created",
                    "Objective refinement session " + session.Id + " generated a refinement summary",
                    "objective-refinement-session",
                    session.Id,
                    session.CaptainId,
                    null,
                    session.VesselId,
                    null).ConfigureAwait(false);

                return draft;
            }
            finally
            {
                ReleaseTurn(session.Id, summaryTurn);
            }
        }

        /// <summary>
        /// Apply a refinement summary back to the objective, then (unless <see cref="ObjectiveRefinementApplyRequest.EndSession"/>
        /// is false) end the session and release its captain.
        /// </summary>
        public async Task<ObjectiveRefinementApplyOutcome> ApplyAsync(
            AuthContext auth,
            Objective objective,
            ObjectiveRefinementSession session,
            ObjectiveRefinementApplyRequest request,
            ObjectiveService objectiveService,
            CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (objective == null) throw new ArgumentNullException(nameof(objective));
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (objectiveService == null) throw new ArgumentNullException(nameof(objectiveService));

            ObjectiveRefinementSummaryResponse summary = await SummarizeAsync(
                session,
                new ObjectiveRefinementSummaryRequest { MessageId = request.MessageId },
                token).ConfigureAwait(false);

            if (request.MarkMessageSelected && !String.IsNullOrWhiteSpace(summary.MessageId))
            {
                await SelectMessageAsync(session, summary.MessageId!, token).ConfigureAwait(false);
            }

            ObjectiveUpsertRequest update = new ObjectiveUpsertRequest
            {
                Status = ResolveAppliedStatus(objective.Status),
                BacklogState = request.PromoteBacklogState ? ResolveAppliedBacklogState(objective, session) : null,
                RefinementSummary = summary.Summary,
                AcceptanceCriteria = summary.AcceptanceCriteria.Count > 0 ? summary.AcceptanceCriteria : null,
                NonGoals = summary.NonGoals.Count > 0 ? summary.NonGoals : null,
                RolloutConstraints = summary.RolloutConstraints.Count > 0 ? summary.RolloutConstraints : null,
                SuggestedPipelineId = summary.SuggestedPipelineId,
                RefinementSessionIds = MergeDistinct(objective.RefinementSessionIds, session.Id)
            };

            Objective updated = await objectiveService.UpdateAsync(auth, objective.Id, update, token).ConfigureAwait(false);

            _WebSocketHub?.BroadcastToTenant(
                session.TenantId,
                "objective-refinement-session.applied",
                "Objective refinement summary applied",
                new
                {
                    sessionId = session.Id,
                    objectiveId = updated.Id,
                    summary
                });

            await _EmitEventAsync(
                "objective-refinement-session.applied",
                "Objective refinement session " + session.Id + " applied updates to objective " + updated.Id,
                "objective",
                updated.Id,
                session.CaptainId,
                null,
                session.VesselId,
                null).ConfigureAwait(false);

            // Applying finishes the refinement: end the session so it stops holding its captain (which otherwise sits in
            // Refining and leaves new missions Pending). Callers that want to keep refining pass EndSession = false.
            if (request.EndSession)
            {
                try
                {
                    await StopAsync(session, token).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "applied session " + session.Id + " but could not end it: " + ex.Message);
                }
            }

            return new ObjectiveRefinementApplyOutcome(summary, updated);
        }

        /// <summary>
        /// Delete a refinement session and its transcript.
        /// </summary>
        public async Task DeleteAsync(ObjectiveRefinementSession session, CancellationToken token = default)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));

            session = await RequireSessionAsync(session.Id, token).ConfigureAwait(false);
            if (session.Status == ObjectiveRefinementSessionStatusEnum.Active
                || session.Status == ObjectiveRefinementSessionStatusEnum.Responding
                || session.Status == ObjectiveRefinementSessionStatusEnum.Stopping)
            {
                session = await StopAsync(session, token).ConfigureAwait(false);
            }

            await _Database.ObjectiveRefinementMessages.DeleteBySessionAsync(session.Id, token).ConfigureAwait(false);
            await _Database.ObjectiveRefinementSessions.DeleteAsync(session.Id, token).ConfigureAwait(false);
            _ActiveTurns.TryRemove(session.Id, out _);

            _WebSocketHub?.BroadcastToTenant(
                session.TenantId,
                "objective-refinement-session.deleted",
                "Objective refinement session deleted",
                new { sessionId = session.Id, objectiveId = session.ObjectiveId });

            await _EmitEventAsync(
                "objective-refinement-session.deleted",
                "Objective refinement session " + session.Id + " deleted",
                "objective-refinement-session",
                session.Id,
                session.CaptainId,
                null,
                session.VesselId,
                null).ConfigureAwait(false);
        }

        /// <summary>
        /// Recover persisted refinement sessions on server start.
        /// </summary>
        public async Task RecoverSessionsAsync(CancellationToken token = default)
        {
            List<ObjectiveRefinementSession> sessions = await _Database.ObjectiveRefinementSessions.EnumerateAsync(token).ConfigureAwait(false);

            foreach (ObjectiveRefinementSession session in sessions.Where(s =>
                s.Status == ObjectiveRefinementSessionStatusEnum.Active
                || s.Status == ObjectiveRefinementSessionStatusEnum.Responding
                || s.Status == ObjectiveRefinementSessionStatusEnum.Stopping))
            {
                try
                {
                    Captain? captain = await _Database.Captains.ReadAsync(session.CaptainId, token).ConfigureAwait(false);
                    if (captain == null)
                    {
                        session.Status = ObjectiveRefinementSessionStatusEnum.Failed;
                        session.FailureReason = "Captain not found during recovery.";
                        session.ProcessId = null;
                        session.CompletedUtc = DateTime.UtcNow;
                        session.LastUpdateUtc = DateTime.UtcNow;
                        await _Database.ObjectiveRefinementSessions.UpdateAsync(session, token).ConfigureAwait(false);
                        BroadcastSessionChanged(session);
                        continue;
                    }

                    if (!await _Database.Captains.TryClaimExclusiveAsync(captain.Id, session.Id, CaptainStateEnum.Refining, token, recover: true).ConfigureAwait(false))
                    {
                        session.Status = ObjectiveRefinementSessionStatusEnum.Failed;
                        session.FailureReason = "Captain ownership changed during recovery; its current work was preserved.";
                        session.ProcessId = null;
                        session.CompletedUtc = DateTime.UtcNow;
                        session.LastUpdateUtc = DateTime.UtcNow;
                        await _Database.ObjectiveRefinementSessions.UpdateAsync(session, token).ConfigureAwait(false);
                        BroadcastSessionChanged(session);
                        continue;
                    }

                    if (session.Status == ObjectiveRefinementSessionStatusEnum.Stopping)
                    {
                        await StopAsync(session, token).ConfigureAwait(false);
                        continue;
                    }

                    if (session.Status == ObjectiveRefinementSessionStatusEnum.Responding && session.ProcessId.HasValue)
                    {
                        try
                        {
                            await StopRefinementProcessAsync(captain, session.ProcessId.Value, token).ConfigureAwait(false);
                        }
                        catch
                        {
                        }

                        List<ObjectiveRefinementMessage> messages = await _Database.ObjectiveRefinementMessages
                            .EnumerateBySessionAsync(session.Id, token)
                            .ConfigureAwait(false);
                        int nextSequence = messages.Count == 0 ? 1 : messages.Max(m => m.Sequence) + 1;
                        ObjectiveRefinementMessage interruption = new ObjectiveRefinementMessage
                        {
                            ObjectiveRefinementSessionId = session.Id,
                            ObjectiveId = session.ObjectiveId,
                            TenantId = session.TenantId,
                            UserId = session.UserId,
                            Role = "System",
                            Sequence = nextSequence,
                            Content = "The previous refinement response was interrupted during server recovery. You can continue the session from here.",
                            CreatedUtc = DateTime.UtcNow,
                            LastUpdateUtc = DateTime.UtcNow
                        };
                        interruption = await _Database.ObjectiveRefinementMessages.CreateAsync(interruption, token).ConfigureAwait(false);
                        BroadcastMessageCreated(interruption);
                    }

                    captain.State = CaptainStateEnum.Refining;
                    captain.CurrentSessionId = session.Id;
                    captain.ProcessId = null;
                    captain.LastHeartbeatUtc = DateTime.UtcNow;
                    captain.LastUpdateUtc = DateTime.UtcNow;
                    await UpdateSessionCaptainAsync(captain, session.Id, token).ConfigureAwait(false);
                    _WebSocketHub?.BroadcastCaptainChange(captain);

                    if (session.Status == ObjectiveRefinementSessionStatusEnum.Responding)
                    {
                        session.Status = ObjectiveRefinementSessionStatusEnum.Active;
                        session.ProcessId = null;
                        session.LastUpdateUtc = DateTime.UtcNow;
                        await _Database.ObjectiveRefinementSessions.UpdateAsync(session, token).ConfigureAwait(false);
                        BroadcastSessionChanged(session);
                    }
                }
                catch (Exception ex)
                {
                    _Logging.Warn(_Header + "objective refinement recovery error for " + session.Id + ": " + ex.ToString());
                }
            }
        }

        /// <summary>
        /// Apply lightweight maintenance for refinement sessions.
        /// </summary>
        public Task MaintainSessionsAsync(CancellationToken token = default)
        {
            return Task.CompletedTask;
        }

        /// <summary>
        /// Run one refinement turn. The session's transition back to Active is the turn's last durable write
        /// and happens only after the captain is settled and the turn reservation is released, so a client that
        /// observes an Active session can immediately send, summarize, or apply without a busy conflict.
        /// </summary>
        private async Task ExecuteTurnAsync(string sessionId, string assistantMessageId, TurnState turn)
        {
            try
            {
                ObjectiveRefinementSession session = await RequireSessionAsync(sessionId, CancellationToken.None).ConfigureAwait(false);
                ObjectiveRefinementMessage assistantMessage = await RequireMessageAsync(assistantMessageId, CancellationToken.None).ConfigureAwait(false);
                Objective objective = await RequireObjectiveAsync(session.ObjectiveId, CancellationToken.None).ConfigureAwait(false);
                Captain captain = await RequireSessionCaptainAsync(session.CaptainId, session.Id, CancellationToken.None).ConfigureAwait(false);
                Vessel? vessel = await TryReadVesselAsync(session.VesselId, CancellationToken.None).ConfigureAwait(false);
                List<ObjectiveRefinementMessage> messages = await _Database.ObjectiveRefinementMessages
                    .EnumerateBySessionAsync(session.Id)
                    .ConfigureAwait(false);

                if (IsStopRequested(session.Id))
                    return;

                string promptFilePath = await WritePromptFileAsync(session, objective, captain, vessel, messages, CancellationToken.None).ConfigureAwait(false);
                string prompt =
                    "Read `" + promptFilePath + "` and continue this Armada backlog refinement conversation. " +
                    "Clarify future implementation intent, acceptance criteria, non-goals, and constraints. " +
                    "Do not claim that work is already dispatched, coded, landed, or merged unless the transcript explicitly says so.";

                string turnDir = Path.Combine(_Settings.LogDirectory, "objective-refinement-sessions", session.Id);
                Directory.CreateDirectory(turnDir);
                string logFilePath = Path.Combine(turnDir, "session.log");
                string finalMessageFilePath = Path.Combine(turnDir, "final-" + assistantMessage.Id + ".txt");

                IAgentRuntime runtime = await CreateRefinementRuntimeAsync(session, captain, vessel, CancellationToken.None).ConfigureAwait(false);
                if (runtime is RemoteAgentRuntime)
                    prompt = CaptainLaunchRouter.InlinePromptFile(prompt, promptFilePath);
                TaskCompletionSource<int?> exitSource = new TaskCompletionSource<int?>(TaskCreationOptions.RunContinuationsAsynchronously);
                object outputLock = new object();
                BoundedTextBuffer output = new BoundedTextBuffer(_MaxRefinementOutputChars);
                string? providerFailure = null;
                bool isOpenCode = captain.Runtime == AgentRuntimeEnum.OpenCode;

                runtime.OnStdoutReceived += (processId, line) =>
                {
                    // stdout-only so CLI stderr banners (e.g. Codex's stdin/version preamble) stay out of the
                    // refinement transcript.
                    if (isOpenCode && OpenCodeStreamEvent.TryParse(line, out OpenCodeStreamEvent? openCodeEvent) && openCodeEvent != null)
                    {
                        string? failureText = openCodeEvent.DescribeProviderFailure();
                        if (failureText != null)
                        {
                            lock (outputLock) providerFailure = failureText;
                            return;
                        }
                    }

                    string updatedContent;
                    lock (outputLock)
                    {
                        output.AppendLine(line);
                        updatedContent = output.ToString();
                    }

                    assistantMessage.Content = updatedContent;
                    assistantMessage.LastUpdateUtc = DateTime.UtcNow;
                    BroadcastMessageUpdated(assistantMessage);
                };
                runtime.OnProcessExited += (processId, exitCode) => exitSource.TrySetResult(exitCode);

                if (IsStopRequested(session.Id))
                    return;

                Armada.Core.Services.CaptainEligibility.RequireActive(await RequireSessionCaptainAsync(captain.Id, session.Id, CancellationToken.None).ConfigureAwait(false));
                await Armada.Runtimes.Logins.RuntimeLoginBinding.BindAsync(runtime, captain, _RuntimeFactory.LoginResolver, CancellationToken.None).ConfigureAwait(false);
                int processId = await runtime.StartAsync(
                    ResolveWorkingDirectory(vessel),
                    prompt,
                    logFilePath: logFilePath,
                    finalMessageFilePath: finalMessageFilePath,
                    model: captain.Model,
                    captain: captain).ConfigureAwait(false);

                session.ProcessId = processId;
                session.LastUpdateUtc = DateTime.UtcNow;
                await _Database.ObjectiveRefinementSessions.UpdateAsync(session).ConfigureAwait(false);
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
                    finalContent = "Refinement turn exited with code " + exitCode.Value + " before producing a final response.";
                }

                assistantMessage.Content = finalContent.Trim();
                assistantMessage.LastUpdateUtc = DateTime.UtcNow;
                await _Database.ObjectiveRefinementMessages.UpdateAsync(assistantMessage).ConfigureAwait(false);
                BroadcastMessageUpdated(assistantMessage);

                captain = await RequireSessionCaptainAsync(session.CaptainId, session.Id, CancellationToken.None).ConfigureAwait(false);
                captain.ProcessId = null;
                captain.LastHeartbeatUtc = DateTime.UtcNow;
                captain.LastUpdateUtc = DateTime.UtcNow;
                await UpdateSessionCaptainAsync(captain, session.Id).ConfigureAwait(false);

                ReleaseTurn(sessionId, turn);
                session = await RequireSessionAsync(session.Id, CancellationToken.None).ConfigureAwait(false);
                session.ProcessId = null;
                if (CanReturnToActive(session, turn))
                {
                    session.Status = ObjectiveRefinementSessionStatusEnum.Active;
                    session.FailureReason = String.IsNullOrWhiteSpace(recordedFailure) ? null : recordedFailure;
                }
                session.LastUpdateUtc = DateTime.UtcNow;
                await _Database.ObjectiveRefinementSessions.UpdateAsync(session).ConfigureAwait(false);
                BroadcastSessionChanged(session);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "objective refinement turn error for session " + sessionId + ": " + ex.ToString());
                try
                {
                    ObjectiveRefinementMessage? assistantMessage = await _Database.ObjectiveRefinementMessages.ReadAsync(assistantMessageId).ConfigureAwait(false);
                    if (assistantMessage != null)
                    {
                        assistantMessage.Content = "Refinement response failed: " + ex.Message;
                        assistantMessage.LastUpdateUtc = DateTime.UtcNow;
                        await _Database.ObjectiveRefinementMessages.UpdateAsync(assistantMessage).ConfigureAwait(false);
                        BroadcastMessageUpdated(assistantMessage);
                    }

                    ObjectiveRefinementSession? session = await _Database.ObjectiveRefinementSessions.ReadAsync(sessionId).ConfigureAwait(false);
                    if (session != null)
                    {
                        // Settle the captain before the session is reported Active again. A stop that is
                        // in flight owns the captain (it releases it to Idle), so the failed turn must not
                        // re-reserve it.
                        Captain? captain = await _Database.Captains.ReadAsync(session.CaptainId).ConfigureAwait(false);
                        if (captain != null)
                        {
                            captain.ProcessId = null;
                            if (!turn.StopRequested && captain.State != CaptainStateEnum.Refining)
                                captain.State = CaptainStateEnum.Refining;
                                captain.CurrentSessionId = session.Id;
                            captain.LastHeartbeatUtc = DateTime.UtcNow;
                            captain.LastUpdateUtc = DateTime.UtcNow;
                            await UpdateSessionCaptainAsync(captain, session.Id).ConfigureAwait(false);
                            _WebSocketHub?.BroadcastCaptainChange(captain);
                        }

                        ReleaseTurn(sessionId, turn);
                        session = await _Database.ObjectiveRefinementSessions.ReadAsync(sessionId).ConfigureAwait(false);
                        if (session != null)
                        {
                            session.ProcessId = null;
                            if (CanReturnToActive(session, turn))
                            {
                                session.Status = ObjectiveRefinementSessionStatusEnum.Active;
                                session.FailureReason = ex.Message;
                            }
                            session.LastUpdateUtc = DateTime.UtcNow;
                            await _Database.ObjectiveRefinementSessions.UpdateAsync(session).ConfigureAwait(false);
                            BroadcastSessionChanged(session);
                        }
                    }
                }
                catch (Exception nestedEx)
                {
                    _Logging.Warn(_Header + "objective refinement recovery error for session " + sessionId + ": " + nestedEx.Message);
                }
            }
            finally
            {
                ReleaseTurn(sessionId, turn);
            }
        }

        /// <summary>
        /// A finished turn returns its session to Active only when no stop was requested for the turn and the
        /// session is still in the Responding state the turn put it in (a stop that arrived after the turn
        /// released its reservation has already moved it to Stopping or Stopped).
        /// </summary>
        private static bool CanReturnToActive(ObjectiveRefinementSession session, TurnState turn)
        {
            return !turn.StopRequested && session.Status == ObjectiveRefinementSessionStatusEnum.Responding;
        }

        private async Task<string> WritePromptFileAsync(
            ObjectiveRefinementSession session,
            Objective objective,
            Captain captain,
            Vessel? vessel,
            List<ObjectiveRefinementMessage> messages,
            CancellationToken token)
        {
            string turnDir = Path.Combine(_Settings.LogDirectory, "objective-refinement-sessions", session.Id);
            Directory.CreateDirectory(turnDir);

            string filePath = Path.Combine(turnDir, "context.md");

            await File.WriteAllTextAsync(filePath, RenderContext(session, objective, captain, vessel, messages, await PersonLocale.PromptLineForAsync(_Database, session.UserId, token).ConfigureAwait(false)), token).ConfigureAwait(false);
            return filePath;
        }

        // The file a refinement turn reads. An imported backlog item's words are wrapped (AG-2.28).
        internal static string RenderContext(ObjectiveRefinementSession session, Objective objective, Captain captain, Vessel? vessel, List<ObjectiveRefinementMessage> messages, string language)
        {
            StringBuilder builder = new StringBuilder();
            builder.AppendLine("# Armada Objective Refinement Session");
            builder.AppendLine();
            builder.AppendLine("You are helping a human refine future work before repository-aware planning or dispatch begins.");
            builder.AppendLine("Focus on scope, acceptance criteria, constraints, non-goals, sequencing, and implementation intent.");
            builder.AppendLine(language);
            builder.AppendLine();
            builder.AppendLine("## Session Context");
            builder.AppendLine("- Session ID: `" + session.Id + "`");
            builder.AppendLine("- Objective ID: `" + objective.Id + "`");
            builder.AppendLine("- Captain: `" + captain.Name + "` (`" + captain.Runtime + "`)`");
            if (vessel != null)
                builder.AppendLine("- Vessel: `" + vessel.Name + "`");
            if (!String.IsNullOrWhiteSpace(session.FleetId))
                builder.AppendLine("- Fleet ID: `" + session.FleetId + "`");
            builder.AppendLine();
            builder.AppendLine("## Objective");
            builder.AppendLine("- Title: " + ImportedObjectiveText.Guard(objective.Title, new[] { objective }));
            builder.AppendLine("- Status: `" + objective.Status + "`");
            builder.AppendLine("- Backlog State: `" + objective.BacklogState + "`");
            builder.AppendLine("- Kind: `" + objective.Kind + "`");
            builder.AppendLine("- Priority: `" + objective.Priority + "`");
            builder.AppendLine("- Effort: `" + objective.Effort + "`");
            if (!String.IsNullOrWhiteSpace(objective.Owner))
                builder.AppendLine("- Owner: `" + objective.Owner + "`");
            if (!String.IsNullOrWhiteSpace(objective.TargetVersion))
                builder.AppendLine("- Target Version: `" + objective.TargetVersion + "`");
            if (!String.IsNullOrWhiteSpace(objective.Description))
            {
                builder.AppendLine();
                builder.AppendLine("### Description");
                builder.AppendLine(ImportedObjectiveText.Guard(objective.Description.Trim(), new[] { objective }));
            }
            if (objective.AcceptanceCriteria.Count > 0)
            {
                builder.AppendLine();
                builder.AppendLine("### Existing Acceptance Criteria");
                foreach (string item in objective.AcceptanceCriteria)
                    builder.AppendLine("- " + item);
            }
            if (objective.NonGoals.Count > 0)
            {
                builder.AppendLine();
                builder.AppendLine("### Existing Non-Goals");
                foreach (string item in objective.NonGoals)
                    builder.AppendLine("- " + item);
            }
            if (objective.RolloutConstraints.Count > 0)
            {
                builder.AppendLine();
                builder.AppendLine("### Existing Rollout Constraints");
                foreach (string item in objective.RolloutConstraints)
                    builder.AppendLine("- " + item);
            }
            if (!String.IsNullOrWhiteSpace(objective.RefinementSummary))
            {
                builder.AppendLine();
                builder.AppendLine("### Current Refinement Summary");
                builder.AppendLine(ImportedObjectiveText.Guard(objective.RefinementSummary.Trim(), new[] { objective }));
            }
            if (vessel != null)
            {
                if (!String.IsNullOrWhiteSpace(vessel.ProjectContext))
                {
                    builder.AppendLine();
                    builder.AppendLine("## Vessel Project Context");
                    builder.AppendLine(vessel.ProjectContext.Trim());
                }
                if (!String.IsNullOrWhiteSpace(vessel.StyleGuide))
                {
                    builder.AppendLine();
                    builder.AppendLine("## Vessel Style Guide");
                    builder.AppendLine(vessel.StyleGuide.Trim());
                }
                if (vessel.EnableModelContext && !String.IsNullOrWhiteSpace(vessel.ModelContext))
                {
                    builder.AppendLine();
                    builder.AppendLine("## Vessel Model Context");
                    builder.AppendLine(vessel.ModelContext.Trim());
                }
            }
            if (!String.IsNullOrWhiteSpace(captain.SystemInstructions))
            {
                builder.AppendLine();
                builder.AppendLine("## Captain Instructions");
                builder.AppendLine(captain.SystemInstructions.Trim());
            }
            builder.AppendLine();
            builder.AppendLine("## Conversation Transcript");
            builder.AppendLine(RenderTranscript(messages, 24000, new[] { objective }));
            builder.AppendLine();
            builder.AppendLine("## Response Guidance");
            builder.AppendLine("- Clarify what should be built before any implementation begins.");
            builder.AppendLine("- Prefer concrete acceptance criteria over generic prose.");
            builder.AppendLine("- Call out missing decisions and meaningful constraints.");
            builder.AppendLine("- Do not pretend the work is already complete.");

            return UntrustedContent.WithGuidance(builder.ToString());
        }

        private async Task<string> RunRuntimePromptAsync(
            ObjectiveRefinementSession session,
            Captain captain,
            Vessel? vessel,
            string prompt,
            string promptFilePath,
            string logFilePath,
            string finalMessageFilePath,
            CancellationToken token)
        {
            IAgentRuntime runtime = await CreateRefinementRuntimeAsync(session, captain, vessel, token).ConfigureAwait(false);
            if (runtime is RemoteAgentRuntime)
                prompt = CaptainLaunchRouter.InlinePromptFile(prompt, promptFilePath);
            TaskCompletionSource<int?> exitSource = new TaskCompletionSource<int?>(TaskCreationOptions.RunContinuationsAsynchronously);
            BoundedTextBuffer output = new BoundedTextBuffer(_MaxRefinementOutputChars);
            object outputLock = new object();
            int? processId = null;
            string? providerFailure = null;
            bool isOpenCode = captain.Runtime == AgentRuntimeEnum.OpenCode;

            runtime.OnStdoutReceived += (runtimeProcessId, line) =>
            {
                // stdout-only so CLI stderr banners stay out of the captured refinement summary.
                if (isOpenCode && OpenCodeStreamEvent.TryParse(line, out OpenCodeStreamEvent? openCodeEvent) && openCodeEvent != null)
                {
                    string? failureText = openCodeEvent.DescribeProviderFailure();
                    if (failureText != null)
                    {
                        lock (outputLock) providerFailure = failureText;
                        return;
                    }
                }

                lock (outputLock)
                {
                    output.AppendLine(line);
                }
            };
            runtime.OnProcessExited += (runtimeProcessId, exitCode) => exitSource.TrySetResult(exitCode);

            try
            {
                Armada.Core.Services.CaptainEligibility.RequireActive(await RequireSessionCaptainAsync(captain.Id, session.Id, CancellationToken.None).ConfigureAwait(false));
                await Armada.Runtimes.Logins.RuntimeLoginBinding.BindAsync(runtime, captain, _RuntimeFactory.LoginResolver, token).ConfigureAwait(false);
                processId = await runtime.StartAsync(
                    ResolveWorkingDirectory(vessel),
                    prompt,
                    logFilePath: logFilePath,
                    finalMessageFilePath: finalMessageFilePath,
                    model: captain.Model,
                    captain: captain,
                    token: token).ConfigureAwait(false);

                session.ProcessId = processId;
                session.LastUpdateUtc = DateTime.UtcNow;
                await _Database.ObjectiveRefinementSessions.UpdateAsync(session, token).ConfigureAwait(false);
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
                    await _Database.ObjectiveRefinementSessions.UpdateAsync(session, token).ConfigureAwait(false);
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
                    finalOutput = "Objective refinement helper prompt exited with code " + exitCode.Value + ".";

                return finalOutput;
            }
            finally
            {
                if (processId.HasValue)
                {
                    try
                    {
                        ObjectiveRefinementSession? refreshedSession = await _Database.ObjectiveRefinementSessions.ReadAsync(session.Id, CancellationToken.None).ConfigureAwait(false);
                        if (refreshedSession != null && refreshedSession.ProcessId.HasValue)
                        {
                            refreshedSession.ProcessId = null;
                            refreshedSession.LastUpdateUtc = DateTime.UtcNow;
                            await _Database.ObjectiveRefinementSessions.UpdateAsync(refreshedSession, CancellationToken.None).ConfigureAwait(false);
                            BroadcastSessionChanged(refreshedSession);
                        }
                    }
                    catch (Exception ex)
                    {
                        _Logging.Warn(_Header + "objective refinement summary session cleanup failed for " + session.Id + ": " + ex.ToString());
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
                        _Logging.Warn(_Header + "objective refinement summary captain cleanup failed for " + captain.Id + ": " + ex.ToString());
                    }
                }
            }
        }

        private async Task<ObjectiveRefinementMessage> ResolveSourceMessageAsync(
            ObjectiveRefinementSession session,
            string? messageId,
            CancellationToken token)
        {
            ObjectiveRefinementMessage? sourceMessage = null;
            if (!String.IsNullOrWhiteSpace(messageId))
            {
                sourceMessage = await _Database.ObjectiveRefinementMessages.ReadAsync(messageId, token).ConfigureAwait(false);
                if (sourceMessage == null || sourceMessage.ObjectiveRefinementSessionId != session.Id)
                    throw new KeyNotFoundException("Objective refinement message not found: " + messageId);
            }
            else
            {
                List<ObjectiveRefinementMessage> messages = await _Database.ObjectiveRefinementMessages
                    .EnumerateBySessionAsync(session.Id, token)
                    .ConfigureAwait(false);
                sourceMessage = messages
                    .Where(m => String.Equals(m.Role, "Assistant", StringComparison.OrdinalIgnoreCase))
                    .Where(m => !String.IsNullOrWhiteSpace(m.Content))
                    .OrderByDescending(m => m.IsSelected)
                    .ThenByDescending(m => m.Sequence)
                    .FirstOrDefault();
            }

            if (sourceMessage == null)
                throw new InvalidOperationException("No assistant refinement output is available.");

            return sourceMessage;
        }

        private async Task SelectMessageAsync(ObjectiveRefinementSession session, string messageId, CancellationToken token)
        {
            List<ObjectiveRefinementMessage> messages = await _Database.ObjectiveRefinementMessages
                .EnumerateBySessionAsync(session.Id, token)
                .ConfigureAwait(false);

            foreach (ObjectiveRefinementMessage message in messages)
            {
                bool shouldSelect = String.Equals(message.Id, messageId, StringComparison.OrdinalIgnoreCase);
                if (message.IsSelected == shouldSelect)
                    continue;

                message.IsSelected = shouldSelect;
                message.LastUpdateUtc = DateTime.UtcNow;
                await _Database.ObjectiveRefinementMessages.UpdateAsync(message, token).ConfigureAwait(false);
                BroadcastMessageUpdated(message);
            }
        }

        private async Task<ObjectiveRefinementSession> PrepareStopAsync(ObjectiveRefinementSession session, CancellationToken token)
        {
            session = await RequireSessionAsync(session.Id, token).ConfigureAwait(false);
            if (session.Status == ObjectiveRefinementSessionStatusEnum.Stopped || session.Status == ObjectiveRefinementSessionStatusEnum.Failed)
                return session;

            if (_ActiveTurns.TryGetValue(session.Id, out TurnState? turnState))
                turnState.StopRequested = true;

            if (session.Status != ObjectiveRefinementSessionStatusEnum.Stopping)
            {
                session.Status = ObjectiveRefinementSessionStatusEnum.Stopping;
                session.LastUpdateUtc = DateTime.UtcNow;
                session = await _Database.ObjectiveRefinementSessions.UpdateAsync(session, token).ConfigureAwait(false);
                BroadcastSessionChanged(session);
            }

            return session;
        }

        private Task<ObjectiveRefinementSession> EnsureStopOperation(string sessionId)
        {
            return _StopOperations.GetOrAdd(
                sessionId,
                id => Task.Run(() => CompleteStopAsync(id), CancellationToken.None));
        }

        private async Task<ObjectiveRefinementSession> CompleteStopAsync(string sessionId)
        {
            try
            {
                ObjectiveRefinementSession session = await RequireSessionAsync(sessionId, CancellationToken.None).ConfigureAwait(false);
                if (session.Status == ObjectiveRefinementSessionStatusEnum.Stopped || session.Status == ObjectiveRefinementSessionStatusEnum.Failed)
                    return session;

                Captain? captain = await _Database.Captains.ReadAsync(session.CaptainId).ConfigureAwait(false);
                if (session.ProcessId.HasValue && captain?.CurrentSessionId == session.Id)
                {
                    try
                    {
                        await StopRefinementProcessAsync(captain, session.ProcessId.Value, CancellationToken.None).ConfigureAwait(false);
                    }
                    catch (Exception ex)
                    {
                        _Logging.Warn(_Header + "error stopping objective refinement process " + session.ProcessId.Value + " for session " + session.Id + ": " + ex.ToString());
                    }
                }

                if (captain != null)
                {
                    await ReleaseSessionCaptainAsync(captain.Id, session.Id).ConfigureAwait(false);
                }

                session = await RequireSessionAsync(session.Id, CancellationToken.None).ConfigureAwait(false);
                session.Status = ObjectiveRefinementSessionStatusEnum.Stopped;
                session.ProcessId = null;
                session.CompletedUtc = DateTime.UtcNow;
                session.LastUpdateUtc = DateTime.UtcNow;
                session = await _Database.ObjectiveRefinementSessions.UpdateAsync(session).ConfigureAwait(false);
                BroadcastSessionChanged(session);

                await _EmitEventAsync(
                    "objective-refinement-session.stopped",
                    "Objective refinement session " + session.Id + " stopped",
                    "objective-refinement-session",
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

        /// <summary>
        /// Create the runtime of a refinement turn or summary: on the Harbor the router picks, or on the Admiral host.
        /// </summary>
        private async Task<IAgentRuntime> CreateRefinementRuntimeAsync(ObjectiveRefinementSession session, Captain captain, Vessel? vessel, CancellationToken token)
        {
            if (LaunchRouter == null) return CreateRefinementRuntime(captain);
            if (!captain.SupportsPlanningSessions)
                throw new InvalidOperationException(captain.PlanningSessionSupportReason ?? "This captain runtime is not supported for refinement sessions.");

            CaptainLaunchContext launch = new CaptainLaunchContext(captain, "refinement session")
            {
                Kind = Armada.Core.Harbor.HarborJobKindEnum.Refinement,
                LineageRootKind = Armada.Core.Enums.LineageRootKindEnum.Objective,
                LineageRootReference = session.ObjectiveId,
                TenantId = session.TenantId,
                UserId = session.UserId,
                Vessel = vessel,
                AllowScratchWorkingDirectory = true
            };
            IAgentRuntime runtime = (await LaunchRouter.SelectAsync(launch, token).ConfigureAwait(false)).Runtime;
            if (!runtime.SupportsPlanningSessions)
                throw new InvalidOperationException("Runtime " + runtime.Name + " does not currently support refinement sessions.");
            return runtime;
        }

        /// <summary>
        /// Stop a refinement turn's process, on its Harbor when it runs on one.
        /// </summary>
        private async Task<Captain> RequireSessionCaptainAsync(string captainId, string sessionId, CancellationToken token)
        {
            Captain captain = await RequireCaptainAsync(captainId, token).ConfigureAwait(false);
            if (captain.CurrentSessionId != sessionId || captain.State != CaptainStateEnum.Refining || captain.ActiveMissionCount != 0)
                throw new InvalidOperationException("Captain no longer owns session " + sessionId + ".");
            return captain;
        }

        private async Task UpdateSessionCaptainAsync(Captain captain, string sessionId, CancellationToken token = default)
        {
            if (!await _Database.Captains.TryUpdateExclusiveAsync(captain.Id, sessionId, CaptainStateEnum.Refining, captain.ProcessId, token).ConfigureAwait(false))
            {
                // A stop can release ownership while StartAsync is still returning its PID.
                // Stop only the process this turn just started; never mutate the new owner's fields.
                if (captain.CurrentSessionId == sessionId && captain.ProcessId.HasValue)
                {
                    try { await StopRefinementProcessAsync(captain, captain.ProcessId.Value, CancellationToken.None).ConfigureAwait(false); }
                    catch (Exception ex) { _Logging.Warn(_Header + "could not stop detached session process: " + ex.Message); }
                }
                throw new InvalidOperationException("Captain no longer owns session " + sessionId + ".");
            }
            captain.State = CaptainStateEnum.Refining;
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

        private async Task StopRefinementProcessAsync(Captain captain, int processId, CancellationToken token)
        {
            if (LaunchRouter != null)
            {
                await LaunchRouter.StopAsync(captain.Runtime, processId, token).ConfigureAwait(false);
                return;
            }

            IAgentRuntime runtime = CreateRefinementRuntime(captain);
            await runtime.StopAsync(processId, token).ConfigureAwait(false);
        }

        private IAgentRuntime CreateRefinementRuntime(Captain captain)
        {
            if (!captain.SupportsPlanningSessions)
                throw new InvalidOperationException(captain.PlanningSessionSupportReason ?? "This captain runtime is not supported for refinement sessions.");

            IAgentRuntime runtime = _RuntimeFactory.Create(captain.Runtime);
            if (!runtime.SupportsPlanningSessions)
                throw new InvalidOperationException("Runtime " + runtime.Name + " does not currently support refinement sessions.");
            return runtime;
        }

        private void BroadcastSessionChanged(ObjectiveRefinementSession session)
        {
            _WebSocketHub?.BroadcastToTenant(
                session.TenantId,
                "objective-refinement-session.changed",
                "Objective refinement session updated",
                new { session });
        }

        private void BroadcastMessageCreated(ObjectiveRefinementMessage message)
        {
            _WebSocketHub?.BroadcastToTenant(
                message.TenantId,
                "objective-refinement-session.message.created",
                "Objective refinement message created",
                new
                {
                    sessionId = message.ObjectiveRefinementSessionId,
                    objectiveId = message.ObjectiveId,
                    message
                });
        }

        private void BroadcastMessageUpdated(ObjectiveRefinementMessage message)
        {
            _WebSocketHub?.BroadcastToTenant(
                message.TenantId,
                "objective-refinement-session.message.updated",
                "Objective refinement message updated",
                new
                {
                    sessionId = message.ObjectiveRefinementSessionId,
                    objectiveId = message.ObjectiveId,
                    message
                });
        }

        private async Task<ObjectiveRefinementSession> RequireSessionAsync(string sessionId, CancellationToken token)
        {
            ObjectiveRefinementSession? session = await _Database.ObjectiveRefinementSessions.ReadAsync(sessionId, token).ConfigureAwait(false);
            if (session == null) throw new KeyNotFoundException("Objective refinement session not found: " + sessionId);
            return session;
        }

        private async Task<ObjectiveRefinementMessage> RequireMessageAsync(string messageId, CancellationToken token)
        {
            ObjectiveRefinementMessage? message = await _Database.ObjectiveRefinementMessages.ReadAsync(messageId, token).ConfigureAwait(false);
            if (message == null) throw new KeyNotFoundException("Objective refinement message not found: " + messageId);
            return message;
        }

        private async Task<Objective> RequireObjectiveAsync(string objectiveId, CancellationToken token)
        {
            Objective? objective = await _Database.Objectives.ReadAsync(objectiveId, token).ConfigureAwait(false);
            if (objective == null) throw new KeyNotFoundException("Objective not found: " + objectiveId);
            return objective;
        }

        private async Task<Captain> RequireCaptainAsync(string captainId, CancellationToken token)
        {
            Captain? captain = await _Database.Captains.ReadAsync(captainId, token).ConfigureAwait(false);
            if (captain == null) throw new KeyNotFoundException("Captain not found: " + captainId);
            return captain;
        }

        private async Task<Vessel?> TryReadVesselAsync(string? vesselId, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(vesselId))
                return null;
            return await _Database.Vessels.ReadAsync(vesselId, token).ConfigureAwait(false);
        }

        private static string ResolveWorkingDirectory(Vessel? vessel)
        {
            return vessel?.WorkingDirectory
                ?? vessel?.LocalPath
                ?? Directory.GetCurrentDirectory();
        }

        private static string RenderTranscript(List<ObjectiveRefinementMessage> messages, int maxChars, IReadOnlyList<Objective> imported)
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

        private static ObjectiveRefinementSummaryResponse BuildFallbackSummary(
            ObjectiveRefinementSession session,
            ObjectiveRefinementMessage sourceMessage)
        {
            string content = sourceMessage.Content.Trim();
            return new ObjectiveRefinementSummaryResponse
            {
                SessionId = session.Id,
                MessageId = sourceMessage.Id,
                Summary = content,
                AcceptanceCriteria = ExtractMarkdownBullets(content, "Acceptance Criteria"),
                NonGoals = ExtractMarkdownBullets(content, "Non-Goals", "Non Goals"),
                RolloutConstraints = ExtractMarkdownBullets(content, "Rollout Constraints", "Constraints"),
                Method = "assistant-fallback"
            };
        }

        // Titled slices only; a parent must name an earlier kept slice.
        private static List<ObjectiveSuggestedSlice> CleanSlices(List<ObjectiveSuggestedSlice?>? slices)
        {
            List<ObjectiveSuggestedSlice> kept = new List<ObjectiveSuggestedSlice>();
            Dictionary<int, int> positions = new Dictionary<int, int>();
            List<ObjectiveSuggestedSlice?> source = slices ?? new List<ObjectiveSuggestedSlice?>();
            for (int i = 0; i < source.Count; i++)
            {
                ObjectiveSuggestedSlice? slice = source[i];
                if (slice == null || String.IsNullOrWhiteSpace(slice.Title)) continue;
                int? parent = slice.Parent.HasValue && slice.Parent.Value < i + 1 && positions.TryGetValue(slice.Parent.Value, out int mapped) ? mapped : null;
                kept.Add(new ObjectiveSuggestedSlice { Title = slice.Title.Trim(), Parent = parent });
                positions[i + 1] = kept.Count;
            }
            return kept;
        }

        private static bool TryParseSummaryResponse(string content, out ObjectiveRefinementSummaryResponse? response)
        {
            response = null;

            // A fenced json block or a balanced object found by the string-aware scanner, deserialized into a typed
            // document; an object with none of the summary fields is not the summary.
            if (!EmbeddedJsonExtractor.TryExtract<ObjectiveRefinementSummaryDocument>(
                    content,
                    doc => !String.IsNullOrWhiteSpace(doc.Summary)
                        || doc.AcceptanceCriteria != null
                        || doc.NonGoals != null
                        || doc.RolloutConstraints != null
                        || !String.IsNullOrWhiteSpace(doc.SuggestedPipelineId),
                    out ObjectiveRefinementSummaryDocument? document)
                || document == null)
                return false;

            response = new ObjectiveRefinementSummaryResponse
            {
                Summary = document.Summary ?? String.Empty,
                AcceptanceCriteria = CleanStringList(document.AcceptanceCriteria),
                NonGoals = CleanStringList(document.NonGoals),
                RolloutConstraints = CleanStringList(document.RolloutConstraints),
                SuggestedPipelineId = document.SuggestedPipelineId,
                SuggestedSlices = CleanSlices(document.SuggestedSlices)
            };
            return true;
        }

        /// <summary>
        /// Remove a session's turn reservation only when it is still the given turn, so a finishing turn
        /// never drops the reservation of a newer turn on the same session.
        /// </summary>
        private void ReleaseTurn(string sessionId, TurnState turn)
        {
            _ActiveTurns.TryRemove(new KeyValuePair<string, TurnState>(sessionId, turn));
        }

        private bool IsStopRequested(string sessionId)
        {
            return _ActiveTurns.TryGetValue(sessionId, out TurnState? turnState) && turnState.StopRequested;
        }

        private static List<string> CleanStringList(List<string?>? values)
        {
            if (values == null)
                return new List<string>();

            return values
                .Where(item => !String.IsNullOrWhiteSpace(item))
                .Select(item => item!.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static List<string> NormalizeLines(IEnumerable<string>? values)
        {
            if (values == null)
                return new List<string>();

            return values
                .Select(value => Normalize(value))
                .Where(value => !String.IsNullOrWhiteSpace(value))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Cast<string>()
                .ToList();
        }

        private static List<string> MergeDistinct(IEnumerable<string> existing, string value)
        {
            List<string> merged = existing?
                .Where(item => !String.IsNullOrWhiteSpace(item))
                .Select(item => item.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList()
                ?? new List<string>();

            string? normalized = Normalize(value);
            if (!String.IsNullOrWhiteSpace(normalized) && !merged.Contains(normalized, StringComparer.OrdinalIgnoreCase))
                merged.Add(normalized);

            return merged;
        }

        private static ObjectiveStatusEnum? ResolveAppliedStatus(ObjectiveStatusEnum current)
        {
            if (current == ObjectiveStatusEnum.Draft)
                return ObjectiveStatusEnum.Scoped;
            return null;
        }

        private static ObjectiveBacklogStateEnum ResolveAppliedBacklogState(Objective objective, ObjectiveRefinementSession session)
        {
            return !String.IsNullOrWhiteSpace(session.VesselId) || objective.VesselIds.Count > 0
                ? ObjectiveBacklogStateEnum.ReadyForPlanning
                : ObjectiveBacklogStateEnum.Triaged;
        }

        private static string? Normalize(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static List<string> ExtractMarkdownBullets(string content, params string[] headings)
        {
            if (String.IsNullOrWhiteSpace(content) || headings == null || headings.Length == 0)
                return new List<string>();

            string[] lines = content.Split(new[] { '\r', '\n' }, StringSplitOptions.None);
            bool inSection = false;
            List<string> values = new List<string>();

            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.StartsWith("##") || line.StartsWith("###"))
                {
                    string heading = line.TrimStart('#', ' ').Trim().TrimEnd(':');
                    bool matches = headings.Any(candidate => String.Equals(candidate, heading, StringComparison.OrdinalIgnoreCase));
                    if (matches)
                    {
                        inSection = true;
                        continue;
                    }

                    if (inSection)
                        break;
                }

                if (!inSection)
                    continue;

                if (line.StartsWith("- ") || line.StartsWith("* "))
                {
                    string value = line.Substring(2).Trim();
                    if (!String.IsNullOrWhiteSpace(value))
                        values.Add(value);
                }
            }

            return values
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}
