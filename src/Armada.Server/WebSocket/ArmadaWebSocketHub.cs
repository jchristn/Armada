namespace Armada.Server.WebSocket
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Net.WebSockets;
    using System.Runtime.CompilerServices;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Services.Secrets;
    using SyslogLogging;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.WebSockets;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Push;
    using Armada.Core.Settings;

    /// <summary>
    /// WebSocket hub for real-time event delivery on the main Watson REST server at /ws. Every upgrade must be
    /// authenticated (see <see cref="AuthorizeUpgradeAsync"/>); each connected socket carries its identity and
    /// receives only the events it is entitled to. Mission, voyage, captain, check-run, mission-activity,
    /// captain-selection, and approval events go to sockets that can read that record. Other entity changes go to the entity's tenant
    /// (global admins may opt in to every tenant with <c>{ "Route": "subscribe", "AllTenants": true }</c>).
    /// User-scoped events (conversations) go to that user. Commands go to their REST routes through
    /// <see cref="WebSocketCommandDispatcher"/>. The credential of a socket is checked again before each message and on a
    /// timer (<see cref="SweepCredentialsAsync"/>), and the socket closes when it was revoked, expired or lost a role.
    /// </summary>
    /// <remarks>Thread safety: the session registry is a concurrent dictionary; broadcast methods may be called from any
    /// thread.</remarks>
    public class ArmadaWebSocketHub
    {
        #region Public-Members

        /// <summary>
        /// Time between two checks of the credentials of open sockets: the longest a socket that only listens outlives its
        /// credential.
        /// </summary>
        public static readonly TimeSpan CredentialSweepInterval = TimeSpan.FromSeconds(30);

        /// <summary>
        /// Raised after an entity change is broadcast, with the entity type (mission, voyage, captain, check-run,
        /// merge-entry) and entity id. Used by in-process observers such as the Ask Armada work tracker.
        /// </summary>
        public event Action<string, string>? EntityChanged;

        /// <summary>
        /// Number of connected, authenticated sockets.
        /// </summary>
        public int ConnectionCount => _Clients.Count;

        /// <summary>
        /// Connected clients by connection id (tests register and inspect clients).
        /// </summary>
        internal ConcurrentDictionary<Guid, WebSocketClientState> Clients => _Clients;

        /// <summary>
        /// Per-client output queues by connection id.
        /// </summary>
        internal ConcurrentDictionary<Guid, WebSocketClientOutputQueue> OutputQueues => _OutputQueues;

        /// <summary>
        /// Looks up a running mission's current captain activity (see <see cref="MissionActivityTracker"/>), so
        /// <c>mission.changed</c> events carry it; null when not set or when the captain reports none.
        /// </summary>
        public Func<string, RuntimeActivity?>? MissionActivityLookup { get; set; } = null;

        /// <summary>
        /// Says which sockets came through the remote-access Proxy and refuses blocked commands on them. Null (a hub
        /// without a server) treats every socket as direct.
        /// </summary>
        internal RelayedTrafficGuard? RelayedTraffic { get; set; } = null;

        #endregion

        #region Internal-Members

        /// <summary>
        /// How long a client may stay behind before its socket is closed.
        /// </summary>
        internal TimeSpan MaximumClientWait { get; set; } = WebSocketClientOutputQueue.DefaultMaximumWait;

        #endregion

        #region Private-Members

        private string _Header = "[WebSocketHub] ";
        private readonly MissionAttemptChangeTracker _AttemptChanges = new MissionAttemptChangeTracker();
        private LoggingModule _Logging;
        private IAdmiralService _Admiral;
        private readonly WebSocketCommandDispatcher? _Dispatcher;
        private readonly SemaphoreSlim _SweepLock = new SemaphoreSlim(1, 1);
        private Func<string?, string?, Task<AuthContext>>? _Authenticate;
        private ArmadaSettings? _Settings;
        private PushNotificationService? _Push = null;
        private VoyageBlockerWatch? _VoyageBlockers = null;
        private ConcurrentDictionary<Guid, WebSocketClientState> _Clients = new ConcurrentDictionary<Guid, WebSocketClientState>();
        private ConcurrentDictionary<Guid, WebSocketClientOutputQueue> _OutputQueues = new ConcurrentDictionary<Guid, WebSocketClientOutputQueue>();
        private ConditionalWeakTable<HttpContextBase, WebSocketUpgradeIdentity> _UpgradeIdentities = new ConditionalWeakTable<HttpContextBase, WebSocketUpgradeIdentity>();

        private static readonly JsonSerializerOptions _JsonOptions = WebSocketJson.Options;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate. The hub owns no listener: the server registers <see cref="HandleWebSocketAsync"/> at /ws.
        /// </summary>
        /// <param name="logging">Logging module.</param>
        /// <param name="admiral">Admiral service, for the status snapshot of a subscription.</param>
        /// <param name="settings">Settings, or null.</param>
        /// <param name="dispatcher">Runs commands, or null when the host serves none.</param>
        /// <param name="authenticate">Resolves credentials (Authorization, X-Token) to an identity. When null every
        /// upgrade is refused.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="logging"/> or <paramref name="admiral"/> is null.</exception>
        public ArmadaWebSocketHub(LoggingModule logging, IAdmiralService admiral, ArmadaSettings? settings = null, WebSocketCommandDispatcher? dispatcher = null, Func<string?, string?, Task<AuthContext>>? authenticate = null)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Admiral = admiral ?? throw new ArgumentNullException(nameof(admiral));
            _Dispatcher = dispatcher;
            _Authenticate = authenticate;
            _Settings = settings;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Authenticate a /ws upgrade request before the handshake completes. Credentials are read from the REST headers
        /// (Authorization: Bearer, X-Token), the <c>token</c> query parameter, and the Sec-WebSocket-Protocol
        /// header (see <see cref="WebSocketCredentials"/>). On success the identity is remembered for
        /// <see cref="HandleWebSocketAsync"/>; on failure the caller must reject the upgrade with 401.
        /// </summary>
        /// <param name="ctx">HTTP context of the upgrade request.</param>
        /// <returns>The resolved identity; <see cref="AuthContext.IsAuthenticated"/> is false when rejected.</returns>
        public async Task<AuthContext> AuthorizeUpgradeAsync(HttpContextBase ctx)
        {
            if (ctx == null) throw new ArgumentNullException(nameof(ctx));
            AuthContext result = new AuthContext();
            WebSocketClientCredential? credential = null;
            if (_Authenticate == null) return result;

            WebSocketCredentials credentials = ExtractCredentials(ctx);
            if (!credentials.HasAny) return result;

            try
            {
                if (!String.IsNullOrWhiteSpace(credentials.AuthorizationHeader)
                    || !String.IsNullOrWhiteSpace(credentials.TokenHeader))
                {
                    result = await _Authenticate(credentials.AuthorizationHeader, credentials.TokenHeader).ConfigureAwait(false);
                    if (WebSocketCredentialPolicy.MayConnect(result)) credential = await AcceptedHeaderAsync(result, credentials).ConfigureAwait(false);
                }

                if (!WebSocketCredentialPolicy.MayConnect(result))
                {
                    foreach (string candidate in credentials.TokenCandidates())
                    {
                        result = await _Authenticate(null, candidate).ConfigureAwait(false);
                        credential = WebSocketClientCredential.FromToken(candidate);
                        if (WebSocketCredentialPolicy.MayConnect(result)) break;
                    }
                }
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "upgrade authentication error: " + ex.Message);
                result = new AuthContext();
            }

            if (!WebSocketCredentialPolicy.MayConnect(result)) return new AuthContext();

            _UpgradeIdentities.Remove(ctx);
            _UpgradeIdentities.Add(ctx, new WebSocketUpgradeIdentity(result, credential));
            return result;
        }

        /// <summary>
        /// Watson WebSocket route handler registered at /ws. The upgrade must already have been authorized by
        /// <see cref="AuthorizeUpgradeAsync"/>; an unauthorized session is closed immediately with a policy violation.
        /// </summary>
        /// <param name="ctx">HTTP context for the upgrade request.</param>
        /// <param name="session">Watson WebSocket session.</param>
        public async Task HandleWebSocketAsync(HttpContextBase ctx, WebSocketSession session)
        {
            if (!_UpgradeIdentities.TryGetValue(ctx, out WebSocketUpgradeIdentity? identity))
            {
                _Logging.Warn(_Header + "closing unauthenticated socket from " + session.RemoteIp + ":" + session.RemotePort);
                try { await session.CloseAsync(WebSocketCloseStatus.PolicyViolation, "Authentication required", CancellationToken.None).ConfigureAwait(false); }
                catch { }
                return;
            }

            _UpgradeIdentities.Remove(ctx);
            WebSocketClientState client = new WebSocketClientState(session, identity.Auth, identity.Credential) { IsRelayed = RelayedTraffic?.IsRelayed(ctx) ?? false };
            _Clients.TryAdd(session.Id, client);
            OutputFor(client);
            _Logging.Debug(_Header + "client connected: " + session.RemoteIp + ":" + session.RemotePort + " tenant " + client.TenantId + " user " + client.UserId);

            try
            {
                await foreach (WebSocketMessage message in session.ReadMessagesAsync(ctx.Token))
                {
                    if (message.MessageType != WebSocketMessageType.Text) continue;
                    await HandleMessageAsync(client, message.Text, ctx.Token).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException)
            {
                // Server shutting down or client disconnected normally.
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "session error: " + ex.ToString());
            }
            finally
            {
                _Clients.TryRemove(session.Id, out _);
                if (_OutputQueues.TryRemove(session.Id, out WebSocketClientOutputQueue? ended))
                    ended.Dispose();
                _Logging.Debug(_Header + "client disconnected: " + session.RemoteIp + ":" + session.RemotePort);
            }
        }

        /// <summary>
        /// Deliver an event to every socket of a tenant (plus global admins that opted in to all tenants). A null or
        /// empty tenant reaches only global admins.
        /// </summary>
        /// <param name="tenantId">Tenant that owns the changed entity.</param>
        /// <param name="eventType">Event type string.</param>
        /// <param name="data">Event payload.</param>
        public void BroadcastToTenant(string? tenantId, string eventType, object? data)
        {
            BroadcastToTenant(tenantId, eventType, null, data);
        }

        /// <summary>
        /// Deliver an event with a human-readable message to every socket of a tenant (plus global admins that opted in
        /// to all tenants). A null or empty tenant reaches only global admins.
        /// </summary>
        /// <param name="tenantId">Tenant that owns the changed entity.</param>
        /// <param name="eventType">Event type string.</param>
        /// <param name="message">Optional human-readable message.</param>
        /// <param name="data">Event payload.</param>
        public void BroadcastToTenant(string? tenantId, string eventType, string? message, object? data)
        {
            if (String.IsNullOrEmpty(eventType)) throw new ArgumentNullException(nameof(eventType));
            object payload = BuildPayload(eventType, message, data);
            Deliver(payload, WebSocketEventRecords.KeyOf(eventType, data), client => IsTenantRecipient(client, tenantId));
        }

        /// <summary>
        /// Deliver an event only to the sockets of one user in one tenant (conversation events). Admin all-tenant
        /// opt-in does not apply: user-scoped events are private.
        /// </summary>
        /// <param name="tenantId">Tenant of the user.</param>
        /// <param name="userId">User identifier.</param>
        /// <param name="eventType">Event type string.</param>
        /// <param name="data">Event payload.</param>
        public void SendToUser(string tenantId, string userId, string eventType, object data)
        {
            if (String.IsNullOrEmpty(eventType)) throw new ArgumentNullException(nameof(eventType));
            if (String.IsNullOrEmpty(tenantId) || String.IsNullOrEmpty(userId)) return;
            object payload = BuildPayload(eventType, null, data);
            Deliver(payload, WebSocketEventRecords.KeyOf(eventType, data), client => IsUserRecipient(client, tenantId, userId));
        }

        /// <summary>
        /// Provide the push notification service fed from this hub's broadcast points (mission, voyage, captain, and
        /// deployment changes, approval-needed, and CLI permission requests). Its hooks only enqueue, so a broadcast
        /// never waits on or fails because of push delivery.
        /// </summary>
        /// <param name="service">Service, or null to stop feeding pushes.</param>
        public void SetPushNotificationService(PushNotificationService? service)
        {
            _Push = service;
        }

        /// <summary>
        /// Deliver a CLI permission event (cli_permission.requested or cli_permission.resolved) to the request's
        /// approvers and owner: global admins (of this tenant, or opted in to all tenants), the tenant's tenant admins,
        /// and the owning user. Each recipient's copy carries its own canDecide and canRemember.
        /// </summary>
        /// <param name="eventType">Event type.</param>
        /// <param name="request">Request.</param>
        public void BroadcastCliPermission(string eventType, CliPermissionRequest request)
        {
            if (String.IsNullOrEmpty(eventType)) throw new ArgumentNullException(nameof(eventType));
            if (request == null) return;
            FeedPush(push => push.OnCliPermissionEvent(eventType, request));
            try
            {
                string requestJson = JsonSerializer.Serialize(request, _JsonOptions);
                foreach (KeyValuePair<Guid, WebSocketClientState> kvp in _Clients)
                {
                    WebSocketClientState client = kvp.Value;
                    if (!client.Session.IsConnected)
                    {
                        DropClient(kvp.Key, client, "WebSocket session is closed");
                        continue;
                    }

                    if (!IsCliPermissionRecipient(client, request)) continue;
                    CliPermissionRequest copy = JsonSerializer.Deserialize<CliPermissionRequest>(requestJson, _JsonOptions) ?? request;
                    CliPermissionSettings permissions = _Settings?.Permissions ?? new CliPermissionSettings();
                    copy.CanDecide = copy.Status == CliPermissionRequestStatusEnum.Pending && CliPermissionAccess.CanDecide(client.Auth, copy, permissions);
                    copy.CanRemember = copy.CanDecide && CliPermissionAccess.CanRemember(client.Auth, copy);
                    object payload = BuildPayload(eventType, null, new { requestId = copy.Id, status = copy.Status, request = copy });
                    EnqueueFrame(client, JsonSerializer.Serialize(payload, _JsonOptions));
                }
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "CLI permission broadcast error: " + ex.Message);
            }
        }

        /// <summary>
        /// Whether a socket identity should receive a CLI permission event. Exposed for unit tests.
        /// </summary>
        /// <param name="client">Socket identity.</param>
        /// <param name="request">Request.</param>
        /// <returns>True when the event may be delivered.</returns>
        public static bool IsCliPermissionRecipient(WebSocketClientState client, CliPermissionRequest request)
        {
            if (client == null || request == null) return false;
            if (!CliPermissionAccess.CanView(client.Auth, request)) return false;
            if (client.IsAdmin && !client.AllTenants && !String.Equals(client.TenantId, request.TenantId, StringComparison.Ordinal))
                return String.Equals(client.UserId, request.UserId, StringComparison.Ordinal);
            return true;
        }

        /// <summary>
        /// Whether a socket identity should receive a tenant-scoped event. Exposed for unit tests.
        /// </summary>
        /// <param name="client">Socket identity.</param>
        /// <param name="tenantId">Tenant of the event, or null.</param>
        /// <returns>True when the event may be delivered.</returns>
        public static bool IsTenantRecipient(WebSocketClientState client, string? tenantId)
        {
            if (client == null) return false;
            if (client.IsAdmin && client.AllTenants) return true;
            if (String.IsNullOrEmpty(tenantId)) return client.IsAdmin;
            return String.Equals(client.TenantId, tenantId, StringComparison.Ordinal);
        }

        /// <summary>
        /// Whether a socket identity should receive a user-scoped event. Exposed for unit tests.
        /// </summary>
        /// <param name="client">Socket identity.</param>
        /// <param name="tenantId">Tenant of the target user.</param>
        /// <param name="userId">Target user.</param>
        /// <returns>True when the event may be delivered.</returns>
        public static bool IsUserRecipient(WebSocketClientState client, string tenantId, string userId)
        {
            if (client == null) return false;
            return String.Equals(client.TenantId, tenantId, StringComparison.Ordinal)
                && String.Equals(client.UserId, userId, StringComparison.Ordinal);
        }

        /// <summary>
        /// Whether a socket may receive a record event for a mission, voyage, captain, or check run. A global
        /// administrator receives it when <see cref="IsTenantRecipient"/> already admits that socket. A tenant
        /// administrator of the record's tenant receives it, including when the user id is empty. The owning user
        /// receives it when the tenant and user id match. An empty tenant reaches only those global administrators.
        /// </summary>
        /// <param name="client">Socket identity.</param>
        /// <param name="tenantId">Tenant of the record, or empty when the record has none.</param>
        /// <param name="userId">Owning user, or empty when the record has none.</param>
        /// <returns>True when the event may be delivered.</returns>
        public static bool IsRecordRecipient(WebSocketClientState client, string? tenantId, string? userId)
        {
            if (client == null) return false;
            if (client.IsAdmin && IsTenantRecipient(client, tenantId)) return true;
            if (String.IsNullOrEmpty(tenantId)) return false;
            if (!String.Equals(client.TenantId, tenantId, StringComparison.Ordinal)) return false;
            if (client.Auth.IsTenantAdmin) return true;
            if (String.IsNullOrEmpty(userId)) return false;
            return String.Equals(client.UserId, userId, StringComparison.Ordinal);
        }

        /// <summary>
        /// Broadcast a mission state change to the sockets that can read the mission.
        /// </summary>
        /// <param name="mission">Changed mission.</param>
        /// <param name="statusOverride">Status to report instead of the mission's current status, or null.</param>
        public void BroadcastMissionChange(Mission mission, string? statusOverride = null)
        {
            if (mission == null) return;
            BroadcastToRecordReaders(mission.TenantId, mission.UserId, "mission.changed", new
            {
                id = mission.Id,
                title = mission.Title,
                status = statusOverride ?? mission.Status.ToString(),
                voyageId = mission.VoyageId,
                activity = MissionActivityLookup?.Invoke(mission.Id),
                employee = mission.EmployeeName,
                mode = mission.Mode.ToString(),
                captainId = mission.CaptainId,
                tier = mission.Tier?.ToString(),
                tierUpCount = mission.TierUpCount,
                redispatchAttempts = mission.RedispatchAttempts,
                outputRepairAttempts = mission.OutputRepairAttempts
            });
            foreach (string attemptEvent in _AttemptChanges.Observe(mission))
                BroadcastToRecordReaders(mission.TenantId, mission.UserId, attemptEvent, MissionAttemptChange.From(mission));
            RaiseEntityChanged("mission", mission.Id);
            _VoyageBlockers?.Observe(mission.VoyageId);
            MissionStatusEnum? effective = null;
            if (!String.IsNullOrEmpty(statusOverride) && Enum.TryParse<MissionStatusEnum>(statusOverride, true, out MissionStatusEnum parsed)) effective = parsed;
            FeedPush(push => push.OnMissionChanged(mission, effective));
        }

        /// <summary>
        /// Start raising <c>voyage.blockers_changed</c>: after a voyage's missions or selection state change,
        /// its blockers are recomputed once the burst settles (one second) and broadcast to the sockets that can read the
        /// voyage when the set of blockers changed.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="explainer">The voyage blocker explainer.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public void EnableVoyageBlockerEvents(DatabaseDriver database, VoyageBlockerExplainer explainer)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            if (explainer == null) throw new ArgumentNullException(nameof(explainer));
            _VoyageBlockers = new VoyageBlockerWatch(_Logging, database, explainer, BroadcastVoyageBlockersChange, TimeSpan.FromSeconds(1));
        }

        /// <summary>
        /// Broadcast that a voyage's set of blockers changed to the sockets that can read the voyage.
        /// </summary>
        /// <param name="voyage">The voyage.</param>
        /// <param name="change">The change.</param>
        public void BroadcastVoyageBlockersChange(Voyage voyage, VoyageBlockersChange change)
        {
            if (voyage == null || change == null) return;
            BroadcastToRecordReaders(voyage.TenantId, voyage.UserId, "voyage.blockers_changed", change);
        }

        /// <summary>
        /// Broadcast that a mission's captain-selection state changed to the sockets that can read the mission, scoped
        /// like <c>mission.changed</c>. The payload carries identifiers and the stable outcome only; clients re-fetch
        /// authorized detail through REST or MCP.
        /// </summary>
        /// <param name="change">Committed selection change.</param>
        public void BroadcastCaptainSelectionChange(CaptainSelectionChange change)
        {
            if (change == null || String.IsNullOrEmpty(change.MissionId)) return;
            BroadcastToRecordReaders(change.TenantId, change.UserId, "captain-selection.changed", new
            {
                missionId = change.MissionId,
                voyageId = change.VoyageId,
                decisionId = change.DecisionId,
                outcome = change.Outcome
            });
            _VoyageBlockers?.Observe(change.VoyageId);
        }

        /// <summary>
        /// Broadcast a running mission's latest captain activity (a tool call, text, or reasoning from its runtime's
        /// structured output) to the sockets that can read the mission, as <c>mission.activity</c>. The caller throttles it.
        /// </summary>
        /// <param name="tenantId">The mission's tenant.</param>
        /// <param name="missionId">Mission identifier.</param>
        /// <param name="voyageId">The mission's voyage, or null.</param>
        /// <param name="activity">The activity.</param>
        /// <param name="userId">The mission's owning user, or empty when the mission has none.</param>
        public void BroadcastMissionActivity(string? tenantId, string missionId, string? voyageId, RuntimeActivity activity, string? userId)
        {
            if (String.IsNullOrEmpty(missionId) || activity == null) return;
            BroadcastToRecordReaders(tenantId, userId, "mission.activity", new
            {
                id = missionId,
                voyageId = voyageId,
                activity = activity
            });
        }

        /// <summary>
        /// Broadcast a voyage state change to the sockets that can read the voyage.
        /// </summary>
        /// <param name="voyage">Changed voyage.</param>
        /// <param name="statusOverride">Status to report instead of the voyage's current status, or null.</param>
        public void BroadcastVoyageChange(Voyage voyage, string? statusOverride = null)
        {
            if (voyage == null) return;
            BroadcastToRecordReaders(voyage.TenantId, voyage.UserId, "voyage.changed", new
            {
                id = voyage.Id,
                title = voyage.Title,
                status = statusOverride ?? voyage.Status.ToString()
            });
            RaiseEntityChanged("voyage", voyage.Id);
            _VoyageBlockers?.Observe(voyage.Id);
            VoyageStatusEnum? effective = null;
            if (!String.IsNullOrEmpty(statusOverride) && Enum.TryParse<VoyageStatusEnum>(statusOverride, true, out VoyageStatusEnum parsed)) effective = parsed;
            FeedPush(push => push.OnVoyageChanged(voyage, effective));
        }

        /// <summary>
        /// Broadcast a captain state change to the sockets that can read the captain.
        /// </summary>
        /// <param name="captain">Changed captain.</param>
        public void BroadcastCaptainChange(Captain captain)
        {
            if (captain == null) return;
            BroadcastToRecordReaders(captain.TenantId, captain.UserId, "captain.changed", new
            {
                id = captain.Id,
                name = captain.Name,
                state = captain.State.ToString(),
                loginId = captain.LoginId
            });
            RaiseEntityChanged("captain", captain.Id);
            FeedPush(push => push.OnCaptainChanged(captain));
        }

        /// <summary>
        /// Broadcast a runtime login change (<c>login.changed</c>) to the sockets that can read the login, with the same
        /// visibility as captain events: the login's tenant, and only its owner when it is user-scoped. The payload names
        /// the login, its status and the captain a bind or unbind concerns, never a credential or a directory.
        /// </summary>
        /// <param name="change">The change.</param>
        public void BroadcastRuntimeLoginChange(RuntimeLoginChange change)
        {
            if (change == null) return;
            BroadcastToRecordReaders(change.TenantId, change.UserId, RuntimeLoginChange.EventType, new
            {
                loginId = change.LoginId,
                name = change.Name,
                runtime = change.Runtime.ToString(),
                harborId = change.HarborId,
                kind = change.Kind.ToString(),
                status = change.Status.ToString(),
                captainId = change.CaptainId,
                changedUtc = change.ChangedUtc
            });
            RaiseEntityChanged("runtime_login", change.LoginId);
        }

        /// <summary>
        /// Broadcast an employee change (<c>employee.changed</c>) to the sockets that can read the employee: its tenant, or
        /// only its owner and the admins when it is user-specific.
        /// </summary>
        /// <param name="change">The change.</param>
        public void BroadcastEmployeeChange(EmployeeChange change)
        {
            if (change == null) return;
            object data = new
            {
                employeeId = change.EmployeeId,
                name = change.Name,
                kind = change.Kind.ToString(),
                status = change.Status.ToString(),
                parentEmployeeId = change.ParentEmployeeId,
                revisionId = change.RevisionId,
                changedUtc = change.ChangedUtc
            };
            if (change.UserId == null) BroadcastToTenant(change.TenantId, EmployeeChange.EventType, data);
            else BroadcastToRecordReaders(change.TenantId, change.UserId, EmployeeChange.EventType, data);
            RaiseEntityChanged("employee", change.EmployeeId);
        }

        /// <summary>
        /// Broadcast a retune (<c>employee.retuned</c>) or a trial that started, counted or ended (<c>trial.changed</c>) to
        /// those who may read the employee.
        /// </summary>
        /// <param name="change">The change.</param>
        public void BroadcastOrganizationChange(OrganizationChangeEvent change)
        {
            if (change == null) return;
            object data = change.EventType == OrganizationChangeEvent.TrialChangedEventType
                ? (object)new
                {
                    trialId = change.TrialId,
                    employeeId = change.EmployeeId,
                    revisionId = change.RevisionId,
                    state = change.TrialState?.ToString(),
                    outcome = change.Outcome?.ToString(),
                    changedUtc = change.ChangedUtc
                }
                : (object)new
                {
                    employeeId = change.EmployeeId,
                    revisionId = change.RevisionId,
                    origin = change.Origin?.ToString(),
                    classes = change.Classes.Select(c => c.ToString()).ToList(),
                    effect = change.Effect?.ToString(),
                    trialId = change.TrialId,
                    changedUtc = change.ChangedUtc
                };
            if (change.UserId == null) BroadcastToTenant(change.TenantId, change.EventType, data);
            else BroadcastToRecordReaders(change.TenantId, change.UserId, change.EventType, data);
            if (change.TrialId != null) RaiseEntityChanged("trial", change.TrialId);
        }

        /// <summary>
        /// Broadcast a lineage change (<c>lineage.changed</c>) to the lineage's tenant.
        /// </summary>
        /// <param name="change">The change.</param>
        public void BroadcastLineageChange(LineageChange change)
        {
            if (change == null) return;
            BroadcastToTenant(change.TenantId, LineageChange.EventType, new { id = change.Id, rootLineageId = change.RootLineageId, state = change.State.ToString() });
            RaiseEntityChanged("lineage", change.Id);
        }

        /// <summary>
        /// Broadcast a freeze change (<c>freeze.changed</c>) to the freeze's tenant. A freeze of the server belongs to none, so
        /// only the global administrators get it; the missions it holds change for everyone.
        /// </summary>
        /// <param name="change">The change.</param>
        public void BroadcastFreezeChange(FreezeChange change)
        {
            if (change == null) return;
            BroadcastToTenant(change.TenantId, FreezeChange.EventType, new { id = change.Id, scope = change.Scope.ToString(), scopeId = change.ScopeId, state = change.State.ToString() });
            RaiseEntityChanged("freeze", change.Id);
        }

        /// <summary>
        /// Broadcast that a record of the settings and delivery pages changed, to its tenant. It names the record and nothing of it.
        /// </summary>
        /// <param name="change">The change.</param>
        public void BroadcastRecordChange(RecordChange change)
        {
            if (change == null) return;
            BroadcastToTenant(change.TenantId, change.EventType, new { id = change.Id, employeeId = change.EmployeeId });
        }

        /// <summary>
        /// Broadcast a guard that tripped (<c>guard.tripped</c>) to its tenant. The reason stays in the stored event.
        /// </summary>
        /// <param name="trip">The trip.</param>
        public void BroadcastGuardTripped(GuardTripped trip)
        {
            if (trip == null) return;
            BroadcastToTenant(trip.TenantId, GuardTripped.EventType, new { id = trip.Id, guard = trip.Guard.ToString(), action = trip.Action.ToString(), lineageId = trip.LineageId, employeeId = trip.EmployeeId, freezeId = trip.FreezeId, limit = trip.Limit, used = trip.Used });
        }

        /// <summary>
        /// Tell the admins of a tenant and the owner of a credential that its value was revealed
        /// (<c>credential.revealed</c>). The value is not in it.
        /// </summary>
        /// <param name="reveal">The recorded reveal.</param>
        public void BroadcastCredentialRevealed(Reveal reveal)
        {
            if (reveal == null) return;
            object data = new
            {
                revealId = reveal.Id,
                credentialId = reveal.SubjectId,
                ownerUserId = reveal.OwnerUserId,
                revealedByUserId = reveal.RevealedByUserId,
                reason = reveal.Reason,
                createdUtc = reveal.CreatedUtc
            };
            BroadcastToRecordReaders(reveal.TenantId, reveal.OwnerUserId, Reveal.EventType, data);
        }

        /// <summary>
        /// Tell the admins of a tenant that a secret of the vault was revealed (<c>secret.revealed</c>). The value is not in it.
        /// </summary>
        /// <param name="reveal">The recorded reveal.</param>
        public void BroadcastSecretRevealed(Reveal reveal)
        {
            if (reveal == null) return;
            object data = new
            {
                revealId = reveal.Id,
                secretId = reveal.SubjectId,
                revealedByUserId = reveal.RevealedByUserId,
                tokenId = reveal.TokenId,
                scopedByUserId = reveal.ScopedByUserId,
                reason = reveal.Reason,
                createdUtc = reveal.CreatedUtc
            };
            BroadcastToRecordReaders(reveal.TenantId, null, Secret.RevealedEventType, data);
        }

        /// <summary>
        /// Tell a tenant that a secret was granted or a grant was taken back (<c>secret.granted</c>, <c>secret.grant_revoked</c>).
        /// </summary>
        /// <param name="evt">The recorded event.</param>
        /// <param name="grant">The grant. Any member of the tenant may read it, and it holds no value.</param>
        public void BroadcastSecretGrant(ArmadaEvent evt, SecretGrant grant)
        {
            if (evt == null || grant == null) return;
            BroadcastToTenant(grant.TenantId, evt.EventType, new
            {
                grantId = grant.Id, secretId = grant.SecretId, employeeId = grant.EmployeeId, workflowProfileId = grant.WorkflowProfileId, toolServerId = grant.ToolServerId, message = evt.Message, createdUtc = evt.CreatedUtc
            });
        }

        /// <summary>
        /// Tell a tenant that a run started without a secret that was granted (<c>secret.withheld</c>).
        /// </summary>
        /// <param name="mission">The run's mission.</param>
        /// <param name="missing">The secret, and why it stayed away.</param>
        public void BroadcastSecretWithheld(Mission mission, SecretWithheld missing)
        {
            if (mission == null || missing == null) return;
            BroadcastToTenant(mission.TenantId, SecretGrant.WithheldEventType, new
            {
                grantId = missing.GrantId, secretId = missing.SecretId, missionId = mission.Id, reason = missing.Reason, message = missing.Message, createdUtc = DateTime.UtcNow
            });
        }

        /// <summary>
        /// Tell the admins of a tenant that a secret came closer to its expiry (<c>secret.expiring</c>). The value is not in it.
        /// </summary>
        /// <param name="evt">The recorded event.</param>
        public void BroadcastSecretExpiring(ArmadaEvent evt)
        {
            if (evt == null) return;
            BroadcastToRecordReaders(evt.TenantId, null, Secret.ExpiringEventType, new { secretId = evt.EntityId, stage = evt.Payload, message = evt.Message, createdUtc = evt.CreatedUtc });
        }

        /// <summary>
        /// Tell the admins of a tenant and the person it belongs to that somebody outside the tenant changed an administrator's
        /// account (<c>account.changed_from_outside</c>).
        /// </summary>
        /// <param name="evt">The recorded event.</param>
        public void BroadcastAccountChangedFromOutside(ArmadaEvent evt)
        {
            if (evt == null) return;
            BroadcastToRecordReaders(evt.TenantId, evt.UserId, AccountNotice.EventType, evt);
        }

        /// <summary>
        /// Broadcast a <c>login.renewal_failed</c> notification (a login's idle renewal failed repeatedly) to the sockets that
        /// can read the login.
        /// </summary>
        /// <param name="evt">The recorded event.</param>
        public void BroadcastRuntimeLoginRenewalFailed(ArmadaEvent evt)
        {
            if (evt == null) return;
            BroadcastToRecordReaders(evt.TenantId, evt.UserId, RuntimeLoginService.RenewalFailingEventType, evt);
        }

        /// <summary>
        /// Broadcast a structured check-run change to the sockets that can read the run.
        /// </summary>
        /// <param name="run">Changed check run.</param>
        public void BroadcastCheckRunChange(CheckRun run)
        {
            if (run == null) return;
            BroadcastToRecordReaders(run.TenantId, run.UserId, "check-run.changed", run);
            RaiseEntityChanged("check-run", run.Id);
        }

        /// <summary>
        /// Broadcast an objective change to the objective's tenant.
        /// </summary>
        /// <param name="objective">Changed objective.</param>
        public void BroadcastObjectiveChange(Objective objective)
        {
            if (objective == null) return;
            BroadcastToTenant(objective.TenantId, "objective.changed", objective);
        }

        /// <summary>
        /// Broadcast a deployment change to the deployment's tenant.
        /// </summary>
        /// <param name="deployment">Changed deployment.</param>
        public void BroadcastDeploymentChange(Deployment deployment)
        {
            if (deployment == null) return;
            BroadcastToTenant(deployment.TenantId, "deployment.changed", deployment);
            FeedPush(push => push.OnDeploymentChanged(deployment));

            BroadcastToTenant(deployment.TenantId, "deployment.progress", new
            {
                deployment.Id,
                deployment.Title,
                deployment.Status,
                deployment.VerificationStatus,
                deployment.EnvironmentId,
                deployment.EnvironmentName,
                deployment.StartedUtc,
                deployment.CompletedUtc,
                deployment.LastUpdateUtc
            });

            if (!String.IsNullOrWhiteSpace(deployment.EnvironmentId) || !String.IsNullOrWhiteSpace(deployment.EnvironmentName))
            {
                BroadcastToTenant(deployment.TenantId, "environment.health", new
                {
                    deployment.EnvironmentId,
                    deployment.EnvironmentName,
                    deployment.Id,
                    deployment.Title,
                    deployment.Status,
                    deployment.VerificationStatus,
                    deployment.LastMonitoredUtc,
                    deployment.LastRegressionAlertUtc,
                    deployment.LatestMonitoringSummary,
                    deployment.MonitoringFailureCount
                });
            }
        }

        /// <summary>
        /// Broadcast an incident change to the incident's tenant.
        /// </summary>
        /// <param name="incident">Changed incident.</param>
        public void BroadcastIncidentChange(Incident incident)
        {
            if (incident == null) return;
            BroadcastToTenant(incident.TenantId, "incident.changed", incident);
        }

        /// <summary>
        /// Broadcast a runbook execution change to the execution's tenant.
        /// </summary>
        /// <param name="execution">Changed runbook execution.</param>
        public void BroadcastRunbookExecutionChange(RunbookExecution execution)
        {
            if (execution == null) return;
            BroadcastToTenant(execution.TenantId, "runbook-execution.changed", execution);
        }

        /// <summary>
        /// Broadcast an approval-needed notification to the sockets that can read the mission when a mission enters review.
        /// </summary>
        /// <param name="mission">Mission awaiting approval.</param>
        public void BroadcastApprovalNeeded(Mission mission)
        {
            if (mission == null) return;
            BroadcastToRecordReaders(mission.TenantId, mission.UserId, "approval-needed", new
            {
                entityType = "mission",
                entityId = mission.Id,
                missionId = mission.Id,
                title = mission.Title,
                status = mission.Status.ToString(),
                vesselId = mission.VesselId,
                voyageId = mission.VoyageId,
                reviewRequestedUtc = mission.ReviewRequestedUtc
            });
            FeedPush(push => push.OnMissionChanged(mission));
        }

        /// <summary>
        /// Notify in-process observers that an entity changed without sending anything to sockets (for example a merge
        /// queue entry whose change has no dedicated socket event).
        /// </summary>
        /// <param name="entityType">Entity type.</param>
        /// <param name="entityId">Entity identifier.</param>
        public void NotifyEntityChanged(string entityType, string entityId)
        {
            RaiseEntityChanged(entityType, entityId);
        }

        /// <summary>
        /// Check the credential of every open socket again and close those whose credential was revoked, expired or lost a
        /// role. The server calls it on a timer, so a socket that only listens is closed too; a socket that sends a message
        /// is checked then.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Number of sockets closed.</returns>
        public async Task<int> SweepCredentialsAsync(CancellationToken token = default)
        {
            if (!await _SweepLock.WaitAsync(0, token).ConfigureAwait(false)) return 0;
            int closed = 0;
            try
            {
                foreach (KeyValuePair<Guid, WebSocketClientState> entry in _Clients)
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        if (!await KeepCredentialAsync(entry.Value).ConfigureAwait(false)) closed++;
                    }
                    catch (Exception ex)
                    {
                        // A database that does not answer says nothing about the credential; the next sweep asks again.
                        _Logging.Warn(_Header + "credential check error: " + ex.Message);
                    }
                }
            }
            finally
            {
                _SweepLock.Release();
            }

            return closed;
        }

        #endregion

        #region Private-Methods

        private void BroadcastToRecordReaders(string? tenantId, string? userId, string eventType, object? data)
        {
            if (String.IsNullOrEmpty(eventType)) throw new ArgumentNullException(nameof(eventType));
            object payload = BuildPayload(eventType, null, data);
            Deliver(payload, WebSocketEventRecords.KeyOf(eventType, data), client => IsRecordRecipient(client, tenantId, userId));
        }

        private void FeedPush(Action<PushNotificationService> feed)
        {
            PushNotificationService? push = _Push;
            if (push == null) return;
            try
            {
                feed(push);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "push hook error: " + ex.Message);
            }
        }

        /// <summary>
        /// Which of two presented headers was accepted: the one that alone gives the same credential.
        /// </summary>
        private async Task<WebSocketClientCredential> AcceptedHeaderAsync(AuthContext accepted, WebSocketCredentials credentials)
        {
            if (String.IsNullOrWhiteSpace(credentials.TokenHeader)) return WebSocketClientCredential.FromAuthorization(credentials.AuthorizationHeader!);
            if (String.IsNullOrWhiteSpace(credentials.AuthorizationHeader)) return WebSocketClientCredential.FromToken(credentials.TokenHeader!);
            AuthContext alone = await _Authenticate!(credentials.AuthorizationHeader, null).ConfigureAwait(false);
            return alone.IsAuthenticated && String.Equals(alone.CredentialId, accepted.CredentialId, StringComparison.Ordinal)
                ? WebSocketClientCredential.FromAuthorization(credentials.AuthorizationHeader!)
                : WebSocketClientCredential.FromToken(credentials.TokenHeader!);
        }

        internal static WebSocketCredentials ExtractCredentials(HttpContextBase ctx)
        {
            WebSocketCredentials credentials = new WebSocketCredentials();
            credentials.AuthorizationHeader = ctx.Request.Headers.Get("Authorization");
            credentials.TokenHeader = ctx.Request.Headers.Get("X-Token");
            try { credentials.QueryToken = ctx.Request.Query?.Elements?.Get("token"); }
            catch { credentials.QueryToken = null; }
            credentials.ProtocolTokens = WebSocketCredentials.ParseProtocolTokens(ctx.Request.Headers.Get("Sec-WebSocket-Protocol"));
            return credentials;
        }

        internal async Task HandleMessageAsync(WebSocketClientState client, string body, CancellationToken token = default)
        {
            WebSocketRouteMessage? routeMessage = null;
            try
            {
                routeMessage = JsonSerializer.Deserialize<WebSocketRouteMessage>(body, _JsonOptions);
            }
            catch (JsonException)
            {
                // Non-JSON falls through to the unknown-route reply below.
            }

            string? route = routeMessage?.Route;

            try
            {
                if (!await KeepCredentialAsync(client).ConfigureAwait(false)) return;

                if (string.Equals(route, "subscribe", StringComparison.OrdinalIgnoreCase))
                {
                    client.AllTenants = routeMessage != null && routeMessage.AllTenants;
                    ArmadaStatus status = await _Admiral.GetStatusAsync(client.Auth).ConfigureAwait(false);
                    object initial = new
                    {
                        type = "status.snapshot",
                        data = status,
                        allTenants = client.AllTenants,
                        timestamp = DateTime.UtcNow
                    };
                    EnqueueFrame(client, JsonSerializer.Serialize(initial, _JsonOptions));
                    return;
                }

                if (string.Equals(route, "command", StringComparison.OrdinalIgnoreCase))
                {
                    string reply = _Dispatcher != null
                        ? await _Dispatcher.DispatchAsync(client, body, token).ConfigureAwait(false)
                        : JsonSerializer.Serialize(WebSocketCommandError.Create(null, WebSocketCommandErrorCodeEnum.Unavailable, "This server runs no commands."), _JsonOptions);
                    EnqueueFrame(client, reply);
                    return;
                }

                string errorJson = JsonSerializer.Serialize(
                    new { type = "error", message = (routeMessage == null ? "The message is not a JSON object" : route == null ? "The message has no route" : "Unknown route: " + route)
                        + ". Send a message with route 'subscribe' or 'command', such as {\"route\": \"command\", \"action\": \"status\"}" },
                    _JsonOptions);
                EnqueueFrame(client, errorJson);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                // The socket or the server is closing: there is nobody to answer.
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "error handling message: " + ex.ToString());
                try
                {
                    string errorJson = JsonSerializer.Serialize(WebSocketCommandError.FromException(null, ex), _JsonOptions);
                    EnqueueFrame(client, errorJson);
                }
                catch (Exception replyEx)
                {
                    _Logging.Warn(_Header + "error reply was not queued: " + replyEx.Message);
                }
            }
        }

        private async Task<bool> KeepCredentialAsync(WebSocketClientState client)
        {
            WebSocketClientCredential? credential = client.Credential;
            if (credential == null || _Authenticate == null) return true;
            AuthContext now = await _Authenticate(credential.AuthorizationHeader, credential.TokenHeader).ConfigureAwait(false);
            if (!WebSocketCredentialPolicy.MustClose(client.Auth, now))
            {
                client.Refresh(now);
                return true;
            }

            await CloseForCredentialAsync(client).ConfigureAwait(false);
            return false;
        }

        private async Task CloseForCredentialAsync(WebSocketClientState client)
        {
            // Off the lists first, so no event reaches the client while the close handshake runs.
            _Clients.TryRemove(client.Session.Id, out _);
            if (_OutputQueues.TryRemove(client.Session.Id, out WebSocketClientOutputQueue? queue)) queue.Dispose();
            _Logging.Warn(_Header + "closing the socket of user " + client.UserId + ": its credential ended or lost a role");
            try
            {
                using CancellationTokenSource limit = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await client.Session.CloseAsync(WebSocketCloseStatus.PolicyViolation, "Credential no longer valid", limit.Token).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "close after a credential ended: " + ex.Message);
                try { client.Session.Dispose(); }
                catch (Exception) { }
            }
        }

        private static object BuildPayload(string eventType, string? message, object? data)
        {
            if (message == null)
            {
                return new
                {
                    type = eventType,
                    data = data,
                    timestamp = DateTime.UtcNow
                };
            }

            return new
            {
                type = eventType,
                message = message,
                data = data,
                timestamp = DateTime.UtcNow
            };
        }

        private void RaiseEntityChanged(string entityType, string entityId)
        {
            Action<string, string>? handler = EntityChanged;
            if (handler == null || String.IsNullOrEmpty(entityId)) return;
            try { handler(entityType, entityId); }
            catch (Exception ex) { _Logging.Warn(_Header + "entity change observer error: " + ex.Message); }
        }

        private void Deliver(object payload, string? recordKey, Func<WebSocketClientState, bool> filter)
        {
            try
            {
                string json = DeliveredSecrets.Redact(JsonSerializer.Serialize(payload, _JsonOptions), RedactionStreamEnum.Event);

                foreach (KeyValuePair<Guid, WebSocketClientState> kvp in _Clients)
                {
                    WebSocketClientState client = kvp.Value;
                    WebSocketSession session = client.Session;
                    if (!session.IsConnected)
                    {
                        DropClient(kvp.Key, client, "WebSocket session is closed");
                        continue;
                    }

                    if (!filter(client)) continue;
                    EnqueueFrame(client, json, recordKey);
                }
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "broadcast error: " + ex.ToString());
            }
        }

        private WebSocketClientOutputQueue OutputFor(WebSocketClientState client)
        {
            return _OutputQueues.GetOrAdd(client.Session.Id, _ => new WebSocketClientOutputQueue(
                frame => client.Session.SendTextAsync(frame),
                error => DropClient(
                    client.Session.Id,
                    client,
                    error == null
                        ? "the client stayed behind; it reconnects and reads its state again"
                        : "WebSocket send failed (" + error.Message + "); it reconnects and reads its state again"),
                maximumWait: MaximumClientWait));
        }

        private void EnqueueFrame(WebSocketClientState client, string frame, string? recordKey = null)
        {
            WebSocketClientOutputQueue queue = OutputFor(client);
            queue.TryEnqueue(frame, recordKey);
        }

        private void DropClient(Guid clientId, WebSocketClientState client, string reason)
        {
            bool removedClient = _Clients.TryRemove(clientId, out _);
            bool removedQueue = _OutputQueues.TryRemove(clientId, out WebSocketClientOutputQueue? outputQueue);
            if (!removedClient && !removedQueue) return;
            if (removedQueue && outputQueue != null) outputQueue.Dispose();
            _Logging.Warn(_Header + "disconnected client: " + reason);
            try
            {
                client.Session.Dispose();
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "client abort error: " + ex.Message);
            }
        }

        #endregion
    }
}
