namespace Armada.Core.Services.Peers
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services.Interfaces;
    using SyslogLogging;

    /// <summary>
    /// Peers, the outside callers of A2A (AG-4.12): registering, changing and removing them, which is a person's act;
    /// authenticating their credential; deciding whether one may send a task now; and the lineage and the audit row each
    /// of its tasks gets. The A2A server host (AG-4.4) calls <see cref="AuthenticateAsync"/>, <see cref="AdmitAsync"/>,
    /// <see cref="PlaceAsync"/> and <see cref="TaskCreatedAsync"/>.
    /// </summary>
    public sealed class PeerService
    {
        #region Public-Members

        /// <summary>
        /// Prefix of the name of the vault secret that holds a peer's credential; the peer's ID follows.
        /// </summary>
        public const string SecretNamePrefix = "a2a-peer.";

        /// <summary>
        /// The tool name a peer's task is recorded under in the agent audit.
        /// </summary>
        public const string TaskAct = "a2a.task";

        /// <summary>
        /// Called when a peer is registered, changed or removed.
        /// </summary>
        public Action<A2APeerChange>? OnChanged { get; set; } = null;

        #endregion

        #region Private-Members

        private const string _Header = "[PeerService] ";
        private const int _MaxNameLength = 100;
        private readonly DatabaseDriver _Database;
        private readonly ISecretStore? _Secrets;
        private readonly LineageContext? _Lineages;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="secrets">The vault that holds peer credentials, or null for a service that only reads peers.</param>
        /// <param name="lineages">Lineages, or null when tasks are not placed.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">Thrown when database or logging is null.</exception>
        public PeerService(DatabaseDriver database, ISecretStore? secrets, LineageContext? lineages, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Secrets = secrets;
            _Lineages = lineages;
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register a peer. Its credential is in the answer and is not shown again.
        /// </summary>
        /// <param name="caller">The person.</param>
        /// <param name="request">Name, scopes and rates.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The peer and its credential.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a value is missing or out of range.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is no person.</exception>
        /// <exception cref="TenantLimitExceededException">Thrown when the tenant has as many peers as it may.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when the name is taken.</exception>
        public async Task<A2APeerRegistration> RegisterAsync(AuthContext caller, A2APeerRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            RequirePerson(caller);
            CollectionBounds.Validate(request);
            string tenantId = TenantOf(caller);
            if (String.IsNullOrWhiteSpace(request.Name)) throw new ArgumentException("Name is required.", nameof(request));
            await TenantEntitlementGuard.EnsureCanCreateAsync(_Database, tenantId, TenantLimitKindEnum.Peers, token).ConfigureAwait(false);

            ISecretStore vault = _Secrets ?? throw new InvalidOperationException("Peers cannot be registered without the vault.");
            string credential = CredentialTokens.CreatePeer();
            A2APeer peer = new A2APeer
            {
                TenantId = tenantId,
                CreatedByUserId = caller.UserId,
                CredentialPreview = credential.Substring(0, CredentialTokens.PeerPrefix.Length + 4) + "..."
            };
            await ApplyAsync(peer, request, tenantId, token).ConfigureAwait(false);
            Secret secret = await vault.CreateAsync(tenantId, SecretNamePrefix + peer.Id, SecretKindEnum.PeerCredential, credential, "Credential of peer " + peer.Name + ".", caller.UserId, token).ConfigureAwait(false);
            peer.SecretId = secret.Id;
            try
            {
                await _Database.A2APeers.CreateAsync(peer, token).ConfigureAwait(false);
            }
            catch
            {
                await vault.DeleteAsync(tenantId, secret.Id, CancellationToken.None).ConfigureAwait(false);
                throw;
            }

            await AuditAsync(peer, caller, "register_peer", peer.Id, "Registered peer " + peer.Name + "." + Reason(request.Reason), token).ConfigureAwait(false);
            _Logging.Info(_Header + "peer " + peer.Id + " registered in " + tenantId);
            Changed(peer, "registered");
            return new A2APeerRegistration { Peer = peer, Credential = credential };
        }

        /// <summary>
        /// List the peers of the caller's tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">Paging and filter.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public Task<EnumerationResult<A2APeer>> EnumerateAsync(AuthContext caller, A2APeerEnumerateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            return _Database.A2APeers.EnumeratePageAsync(request, TenantOf(caller), request.State, token);
        }

        /// <summary>
        /// Read a peer of the caller's tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Peer id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The peer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the tenant has no such peer.</exception>
        public async Task<A2APeer> ReadAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            A2APeer? peer = String.IsNullOrWhiteSpace(id) ? null : await _Database.A2APeers.ReadAsync(id.Trim(), token).ConfigureAwait(false);
            if (peer == null || (!caller.IsAdmin && !String.Equals(peer.TenantId, TenantOf(caller), StringComparison.Ordinal))) throw new KeyNotFoundException("Peer not found: " + id + ".");
            return peer;
        }

        /// <summary>
        /// Change a peer: its name, scopes, rates, or state between Active and Suspended. Widening it is a person's act.
        /// </summary>
        /// <param name="caller">The person.</param>
        /// <param name="id">Peer id.</param>
        /// <param name="request">The change.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The peer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a value is out of range.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is no person.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the tenant has no such peer.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the peer is removed.</exception>
        public async Task<A2APeer> UpdateAsync(AuthContext caller, string? id, A2APeerRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            RequirePerson(caller);
            CollectionBounds.Validate(request);
            A2APeer peer = await ReadAsync(caller, id, token).ConfigureAwait(false);
            if (peer.State == A2APeerStateEnum.Removed) throw new InvalidOperationException("Peer " + peer.Id + " is removed, and a removed peer does not come back. Register a new one.");
            if (request.State == A2APeerStateEnum.Removed) throw new ArgumentException("Remove a peer with DELETE.", nameof(request));
            await ApplyAsync(peer, request, peer.TenantId!, token).ConfigureAwait(false);
            await _Database.A2APeers.UpdateAsync(peer, token).ConfigureAwait(false);
            await AuditAsync(peer, caller, "update_peer", peer.Id, "Changed peer " + peer.Name + "." + Reason(request.Reason), token).ConfigureAwait(false);
            Changed(peer, "changed");
            return peer;
        }

        /// <summary>
        /// Remove a peer. Its credential never works again; the record stays for the audit.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Peer id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The peer.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the tenant has no such peer.</exception>
        public async Task<A2APeer> RemoveAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            A2APeer peer = await ReadAsync(caller, id, token).ConfigureAwait(false);
            if (peer.State == A2APeerStateEnum.Removed) return peer;
            peer.State = A2APeerStateEnum.Removed;
            await _Database.A2APeers.UpdateAsync(peer, token).ConfigureAwait(false);
            if (_Secrets != null && !String.IsNullOrEmpty(peer.SecretId)) await _Secrets.DeleteAsync(peer.TenantId ?? Constants.DefaultTenantId, peer.SecretId, token).ConfigureAwait(false);
            await AuditAsync(peer, caller, "remove_peer", peer.Id, "Removed peer " + peer.Name + ".", token).ConfigureAwait(false);
            _Logging.Info(_Header + "peer " + peer.Id + " removed");
            Changed(peer, "removed");
            return peer;
        }

        /// <summary>
        /// The active peer a credential belongs to, or null. Records that it called.
        /// </summary>
        /// <param name="credential">The bearer token it sent.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The peer or null.</returns>
        public async Task<A2APeer?> AuthenticateAsync(string? credential, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(credential) || !credential.StartsWith(CredentialTokens.PeerPrefix, StringComparison.Ordinal))
            {
                if (!String.IsNullOrWhiteSpace(credential)) PeerTelemetry.AuthFailure();
                return null;
            }

            Secret? secret = _Secrets == null ? null : await _Secrets.FindPeerCredentialAsync(credential.Trim(), token).ConfigureAwait(false);
            A2APeer? peer = secret == null ? null : await _Database.A2APeers.ReadBySecretIdAsync(secret.Id, token).ConfigureAwait(false);
            if (peer == null || peer.State != A2APeerStateEnum.Active || !String.Equals(peer.TenantId ?? Constants.DefaultTenantId, secret!.TenantId, StringComparison.Ordinal))
            {
                PeerTelemetry.AuthFailure();
                return null;
            }

            DateTime now = DateTime.UtcNow;
            if (peer.LastSeenUtc == null || now - peer.LastSeenUtc.Value > TimeSpan.FromMinutes(1))
            {
                peer.LastSeenUtc = now;
                await _Database.A2APeers.TouchAsync(peer.Id, now, token).ConfigureAwait(false);
            }

            return peer;
        }

        /// <summary>
        /// Whether a peer may send a task to an employee now: the employee or the duty is in its scope, and neither its own
        /// rates nor the tenant's inbound rate (AG-4.20) is used up.
        /// </summary>
        /// <param name="peer">The peer.</param>
        /// <param name="employee">The employee it addressed.</param>
        /// <param name="duty">The duty it asks for, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The admission.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<PeerAdmission> AdmitAsync(A2APeer peer, Employee employee, DutyEnum? duty, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(peer);
            ArgumentNullException.ThrowIfNull(employee);
            PeerAdmission admission = await DecideAsync(peer, employee, duty, token).ConfigureAwait(false);
            PeerTelemetry.PeerTask(admission.Allowed ? PeerTelemetry.Admitted : admission.Code == "SlowDown" ? PeerTelemetry.RateLimited : PeerTelemetry.OutOfScope);
            if (!admission.Allowed) await RefusedAsync(peer, employee, admission.Code, admission.Message, token).ConfigureAwait(false);
            return admission;
        }

        /// <summary>
        /// Where a peer's task goes in the lineages. A task under a context, or naming a task, that Armada itself sent to an
        /// agent attaches to the lineage of that task, so a peer gains nothing by leaving its metadata out. Any other task
        /// opens a lineage whose root is the peer. A hop the peer declares is added to and never trusted below one.
        /// </summary>
        /// <param name="peer">The peer.</param>
        /// <param name="employee">The employee it addressed.</param>
        /// <param name="declaredHop">The hop it declared in metadata, or null.</param>
        /// <param name="contextId">The context it sent, or null.</param>
        /// <param name="referenceTaskIds">Tasks it named, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The lineage, hop and depth of the task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when peer or employee is null.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the service has no lineages.</exception>
        public async Task<LineagePosition> PlaceAsync(A2APeer peer, Employee employee, int? declaredHop, string? contextId, IReadOnlyList<string>? referenceTaskIds, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(peer);
            ArgumentNullException.ThrowIfNull(employee);
            if (_Lineages == null) throw new InvalidOperationException("This server places no peer tasks.");
            int start = Math.Max(1, declaredHop ?? 1);
            string tenantId = peer.TenantId ?? Constants.DefaultTenantId;
            List<string> keys = new List<string>();
            if (!String.IsNullOrWhiteSpace(contextId)) keys.Add(contextId.Trim());
            if (referenceTaskIds != null) keys.AddRange(referenceTaskIds.Where(r => !String.IsNullOrWhiteSpace(r)).Select(r => r.Trim()));
            foreach (string key in keys)
            {
                string? sentId = await _Database.RemoteAgents.FindSentTaskAsync(tenantId, key, token).ConfigureAwait(false);
                AgentTask? sent = sentId == null ? null : await _Database.AgentTasks.ReadAsync(sentId, token).ConfigureAwait(false);
                if (sent == null || String.IsNullOrEmpty(sent.LineageId)) continue;
                LineagePosition joined = new LineagePosition { LineageId = sent.LineageId, Hop = Math.Max(sent.Hop, start) + 1, Depth = sent.Depth + 1 };
                await CheckHopAsync(peer, employee, joined.LineageId, joined.Hop, token).ConfigureAwait(false);
                return joined;
            }

            await CheckHopAsync(peer, employee, null, start + 1, token).ConfigureAwait(false);
            Lineage lineage = await _Lineages.OpenAsync(new LineageOpening
            {
                TenantId = tenantId,
                RootKind = LineageRootKindEnum.Peer,
                RootReference = peer.Id,
                RootEmployeeId = employee.Id,
                UserIds = String.IsNullOrEmpty(peer.CreatedByUserId) ? new List<string>() : new List<string> { peer.CreatedByUserId }
            }, token).ConfigureAwait(false);
            return new LineagePosition { LineageId = lineage.Id, Hop = start + 1, Depth = 1 };
        }

        /// <summary>
        /// Record that a task came from a peer: the task names it, and the audit has a row with the peer as the principal.
        /// </summary>
        /// <param name="peer">The peer.</param>
        /// <param name="task">The stored task.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task TaskCreatedAsync(A2APeer peer, AgentTask task, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(peer);
            ArgumentNullException.ThrowIfNull(task);
            await _Database.A2APeers.SetTaskPeerAsync(task.Id, peer.Id, token).ConfigureAwait(false);
            await _Database.AgentActs.CreateAsync(new[]
            {
                new AgentAct
                {
                    TenantId = peer.TenantId, PeerId = peer.Id, Tool = TaskAct, SubjectId = task.EmployeeId, LineageId = task.LineageId,
                    Decision = AgentActDecisionEnum.Allowed, Result = AgentActResultEnum.Started, Summary = Clip("Peer " + peer.Name + " sent task " + task.Id + ": " + task.Title)
                }
            }, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Whether an employee is in a peer's scope at all, without its rates: what the peer may see of it (its card, its
        /// tasks). <see cref="AdmitAsync"/> decides whether it may send a task now.
        /// </summary>
        /// <param name="peer">The peer.</param>
        /// <param name="employee">The employee.</param>
        /// <param name="duty">The duty asked for, or null.</param>
        /// <returns>The admission, refused with Forbidden when it is out of scope.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static PeerAdmission Scope(A2APeer peer, Employee employee, DutyEnum? duty)
        {
            ArgumentNullException.ThrowIfNull(peer);
            ArgumentNullException.ThrowIfNull(employee);
            if (peer.State != A2APeerStateEnum.Active) return PeerAdmission.Refuse("Forbidden", "Peer " + peer.Name + " is " + peer.State + ".");
            if (!String.Equals(peer.TenantId, employee.TenantId, StringComparison.Ordinal) || employee.Status != EmployeeStatusEnum.Active)
                return PeerAdmission.Refuse("Forbidden", "No such employee is open to this peer.");
            bool named = peer.Employees.Contains(employee.Id, StringComparer.Ordinal);
            bool byDuty = duty.HasValue ? peer.Duties.Contains(duty.Value) && employee.Duties.Contains(duty.Value) : peer.Duties.Any(d => employee.Duties.Contains(d));
            if (!named && !byDuty) return PeerAdmission.Refuse("Forbidden", "Employee " + (employee.Handle ?? employee.Name) + (duty.HasValue ? " for duty " + duty.Value : "") + " is outside the scope of this peer.");
            return PeerAdmission.Allow();
        }

        #endregion

        #region Private-Methods

        // The hop limit holds for a chain that left Armada and came back: the hop a peer declares counts (AG-4.16).
        private async Task CheckHopAsync(A2APeer peer, Employee employee, string? lineageId, int hop, CancellationToken token)
        {
            try
            {
                await _Lineages!.Guard.CheckHopAsync(peer.TenantId, employee.Id, lineageId, hop, token).ConfigureAwait(false);
            }
            catch (GuardTrippedException ex)
            {
                await RefusedAsync(peer, employee, "GuardTripped", ex.Message, token).ConfigureAwait(false);
                throw;
            }
        }

        private Task RefusedAsync(A2APeer peer, Employee employee, string? code, string? message, CancellationToken token)
        {
            return _Database.AgentActs.CreateAsync(new[]
            {
                new AgentAct
                {
                    TenantId = peer.TenantId, PeerId = peer.Id, Tool = TaskAct, SubjectId = employee.Id, Decision = AgentActDecisionEnum.Refused,
                    Result = AgentActResultEnum.NotPerformed, ErrorCode = code, Summary = Clip(message)
                }
            }, token);
        }

        private async Task<PeerAdmission> DecideAsync(A2APeer peer, Employee employee, DutyEnum? duty, CancellationToken token)
        {
            PeerAdmission scope = Scope(peer, employee, duty);
            if (!scope.Allowed) return scope;

            DateTime now = DateTime.UtcNow;
            long open = await _Database.A2APeers.CountOpenTasksAsync(peer.Id, token).ConfigureAwait(false);
            if (await IsOverAsync(peer, employee, "inboundPeerConcurrent", open, peer.TasksAtOnce, token).ConfigureAwait(false))
                return PeerAdmission.Refuse("SlowDown", "This peer has " + open + " unfinished tasks, as many as it may have at once.", 30);
            long hour = await _Database.A2APeers.CountTasksSinceAsync(peer.Id, now.AddHours(-1), token).ConfigureAwait(false);
            if (await IsOverAsync(peer, employee, "inboundPeerRate", hour, peer.TasksPerHour, token).ConfigureAwait(false))
                return PeerAdmission.Refuse("SlowDown", "This peer sent " + hour + " tasks in the last hour, as many as it may.", 300);
            long day = await _Database.A2APeers.CountTasksSinceAsync(peer.Id, now.AddDays(-1), token).ConfigureAwait(false);
            if (await IsOverAsync(peer, employee, "inboundPeerDaily", day, peer.TasksPerDay, token).ConfigureAwait(false))
                return PeerAdmission.Refuse("SlowDown", "This peer sent " + day + " tasks in the last day, as many as it may.", 3600);
            TenantEntitlements? entitlements = await _Database.Tenants.ReadEntitlementsAsync(peer.TenantId!, token).ConfigureAwait(false);
            if (entitlements?.MaxPeerTasksPerHour != null
                && await _Database.A2APeers.CountTenantTasksSinceAsync(peer.TenantId!, now.AddHours(-1), token).ConfigureAwait(false) >= entitlements.MaxPeerTasksPerHour.Value)
                return PeerAdmission.Refuse("SlowDown", "The tenant took " + entitlements.MaxPeerTasksPerHour.Value + " tasks from peers in the last hour, as many as its plan allows.", 300);
            return PeerAdmission.Allow();
        }

        // The stricter of the peer's own rate and the InboundPeerRate guard. The peer's own rate holds when the guard is off.
        private async Task<bool> IsOverAsync(A2APeer peer, Employee employee, string setting, long taken, int own, CancellationToken token)
        {
            GuardEvent? trip = _Lineages == null ? null : await _Lineages.Guard.TestAsync(new GuardCheck
            {
                Guard = GuardEnum.InboundPeerRate, Setting = setting, TenantId = peer.TenantId, EmployeeId = employee.Id, Subject = peer.Id, Used = taken + 1, OwnLimit = own,
                OncePerSinceUtc = DateTime.UtcNow.AddHours(-1), Detail = "Peer " + peer.Name + " sent more tasks than it may."
            }, token).ConfigureAwait(false);
            return trip != null || taken >= own;
        }

        private async Task ApplyAsync(A2APeer peer, A2APeerRequest request, string tenantId, CancellationToken token)
        {
            if (request.Name != null)
            {
                string name = request.Name.Trim();
                if (name.Length == 0 || name.Length > _MaxNameLength) throw new ArgumentException("Name must be 1 to " + _MaxNameLength + " characters.", nameof(request));
                peer.Name = name;
            }

            if (request.Description != null) peer.Description = String.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
            if (request.TasksPerHour.HasValue) peer.TasksPerHour = Range(request.TasksPerHour.Value, 1, 10000, "TasksPerHour");
            if (request.TasksAtOnce.HasValue) peer.TasksAtOnce = Range(request.TasksAtOnce.Value, 1, 1000, "TasksAtOnce");
            if (request.TasksPerDay.HasValue) peer.TasksPerDay = Range(request.TasksPerDay.Value, 1, 100000, "TasksPerDay");
            if (request.State.HasValue) peer.State = request.State.Value;
            if (request.Duties != null)
            {
                if (request.Duties.Any(d => !Enum.IsDefined(d))) throw new ArgumentException("Duties holds an unknown duty.", nameof(request));
                peer.Duties = request.Duties.Distinct().ToList();
            }

            if (request.Employees != null)
            {
                List<string> ids = new List<string>();
                foreach (string named in request.Employees.Where(e => !String.IsNullOrWhiteSpace(e)).Select(e => e.Trim()).Distinct(StringComparer.Ordinal))
                {
                    Employee? employee = await EmployeeScopeLookup.ReadAsync(_Database, tenantId, named, null, token).ConfigureAwait(false);
                    if (employee == null) throw new ArgumentException("Employee not found: " + named + ".", nameof(request));
                    if (!ids.Contains(employee.Id)) ids.Add(employee.Id);
                }

                peer.Employees = ids;
            }
        }

        private async Task AuditAsync(A2APeer peer, AuthContext caller, string tool, string subjectId, string summary, CancellationToken token)
        {
            await _Database.AgentActs.CreateAsync(new[]
            {
                new AgentAct
                {
                    TenantId = peer.TenantId, UserId = caller.UserId, EmployeeId = caller.EmployeeId, RunTokenId = caller.RunTokenId, TurnId = caller.TurnId,
                    MissionId = caller.MissionId, LineageId = caller.LineageId, Tool = tool, SubjectId = subjectId, Decision = AgentActDecisionEnum.Allowed,
                    Result = AgentActResultEnum.Succeeded, Summary = Clip(summary)
                }
            }, token).ConfigureAwait(false);
        }

        private void Changed(A2APeer peer, string change)
        {
            try { OnChanged?.Invoke(new A2APeerChange { Id = peer.Id, TenantId = peer.TenantId, Change = change, PeerState = peer.State }); }
            catch (Exception ex) { _Logging.Debug(_Header + "change event of " + peer.Id + " failed: " + ex.Message); }
        }

        private static void RequirePerson(AuthContext caller)
        {
            if (!String.IsNullOrEmpty(caller.EmployeeId) || !String.IsNullOrEmpty(caller.MissionId) || !String.IsNullOrEmpty(caller.RunTokenId))
                throw new UnauthorizedAccessException("Registering or widening a peer is a person's act.");
        }

        private static string TenantOf(AuthContext caller)
        {
            return String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
        }

        private static int Range(int value, int min, int max, string name)
        {
            if (value < min || value > max) throw new ArgumentException(name + " must be in range [" + min + ", " + max + "].", name);
            return value;
        }

        private static string Reason(string? reason)
        {
            return String.IsNullOrWhiteSpace(reason) ? String.Empty : " " + reason.Trim();
        }

        private static string? Clip(string? text)
        {
            if (text == null) return null;
            return text.Length > AgentAct.MaxSummaryLength ? text.Substring(0, AgentAct.MaxSummaryLength) : text;
        }

        #endregion
    }
}
