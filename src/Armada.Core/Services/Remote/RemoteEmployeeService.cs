namespace Armada.Core.Services.Remote
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Peers;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Remote employees (AG-4.13, AG-4.14): adding one, reading it with the changes of a waiting card, fetching its card
    /// again, accepting a changed card, the announcements of agents that hold a peer credential, accepting an announced
    /// agent into a tree, and the sweep that expires announcements and fetches due cards.
    /// </summary>
    public sealed class RemoteEmployeeService
    {
        #region Public-Members

        /// <summary>
        /// Shortest announcement, in seconds.
        /// </summary>
        public const int MinLifetimeSeconds = 60;

        /// <summary>
        /// Longest announcement, in seconds.
        /// </summary>
        public const int MaxLifetimeSeconds = 604800;

        /// <summary>
        /// Called when the agent of a remote employee changes state or card.
        /// </summary>
        public Action<A2APeerChange>? OnChanged { get; set; } = null;

        #endregion

        #region Private-Members

        private const int _MaxDraftsPerPeer = 20;
        private const string _Header = "[RemoteEmployeeService] ";
        private readonly DatabaseDriver _Database;
        private readonly IRemoteAgentClient _Client;
        private readonly IRemoteHire _Hire;
        private readonly ISecretStore _Secrets;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="client">Talks to the agents.</param>
        /// <param name="hire">Hires and places employees.</param>
        /// <param name="secrets">The vault, which holds the credentials of remote agents.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public RemoteEmployeeService(DatabaseDriver database, IRemoteAgentClient client, IRemoteHire hire, ISecretStore secrets, ArmadaSettings settings, LoggingModule logging)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Client = client ?? throw new ArgumentNullException(nameof(client));
            _Hire = hire ?? throw new ArgumentNullException(nameof(hire));
            _Secrets = secrets ?? throw new ArgumentNullException(nameof(secrets));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Add a remote employee: for A2A, its card is fetched under the outbound address policy and its signature checked
        /// when it has one; then the employee is hired with runtime kind Remote.
        /// </summary>
        /// <param name="caller">Who adds it. An employee's authority (Hire) was decided before.</param>
        /// <param name="request">What to add.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The remote employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a value is missing or wrong, the card cannot be read, or its signature fails.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the employee cannot be hired.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the request names a secret and the caller is not a signed-in tenant admin.</exception>
        public async Task<RemoteEmployee> AddAsync(AuthContext caller, RemoteEmployeeRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            CollectionBounds.Validate(request);
            string tenantId = TenantOf(caller);
            string endpoint = Endpoint(request.Endpoint);
            if (!Enum.IsDefined(request.Protocol)) throw new ArgumentException("Protocol must be A2A or Mcp.", nameof(request));
            if (request.Protocol == RemoteProtocolEnum.Mcp && String.IsNullOrWhiteSpace(request.McpTool)) throw new ArgumentException("McpTool is required for an MCP agent.", nameof(request));
            List<DutyEnum> duties = Duties(request.Duties);
            await CheckSecretAsync(caller, tenantId, request.CredentialSecretId, token).ConfigureAwait(false);

            RemoteAgent agent = new RemoteAgent
            {
                TenantId = tenantId,
                Protocol = request.Protocol,
                Endpoint = endpoint,
                McpTool = String.IsNullOrWhiteSpace(request.McpTool) ? null : request.McpTool.Trim(),
                CredentialSecretId = String.IsNullOrWhiteSpace(request.CredentialSecretId) ? null : request.CredentialSecretId.Trim(),
                State = RemoteAgentStateEnum.Available,
                AcceptedUtc = DateTime.UtcNow
            };

            RemoteCardShape? card = null;
            if (request.Protocol == RemoteProtocolEnum.A2A)
            {
                RemoteCardCheck check = await FetchAsync(tenantId, endpoint, null, token).ConfigureAwait(false);
                Accept(agent, check);
                card = RemoteCards.Read(check.Json);
            }

            string name = !String.IsNullOrWhiteSpace(request.Name) ? request.Name.Trim() : card?.Name?.Trim() ?? String.Empty;
            if (name.Length == 0) throw new ArgumentException("Name is required for an agent whose card has no name.", nameof(request));
            Employee employee = NewEmployee(name, request.Description ?? card?.Description, duties, request.ParentEmployeeId);
            Employee hired = Hired(await _Hire.CreateAsync(caller, employee, request.Reason, token).ConfigureAwait(false));
            agent.EmployeeId = hired.Id;
            await _Database.RemoteAgents.CreateAsync(agent, token).ConfigureAwait(false);
            _Logging.Info(_Header + "remote employee " + hired.Id + " added at " + endpoint);
            Changed(agent, "added");
            return new RemoteEmployee { Employee = hired, Agent = agent };
        }

        /// <summary>
        /// Read a remote employee with the changes of a card waiting to be accepted.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Employee id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The remote employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller has no such remote employee.</exception>
        public async Task<RemoteEmployee> ReadAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            Employee? employee = String.IsNullOrWhiteSpace(id) ? null : await EmployeeScopeLookup.ReadAsync(_Database, TenantOf(caller), id.Trim(), caller.IsAdmin || caller.IsTenantAdmin ? null : caller.UserId, token).ConfigureAwait(false);
            RemoteAgent? agent = employee == null || employee.RuntimeKind != EmployeeRuntimeKindEnum.Remote ? null : await _Database.RemoteAgents.ReadAsync(employee.Id, token).ConfigureAwait(false);
            if (employee == null || agent == null) throw new KeyNotFoundException("Remote employee not found: " + id + ".");
            return Describe(employee, agent);
        }

        /// <summary>
        /// Fetch the card again. An unchanged card keeps the employee as it is; a changed one waits for a person to accept
        /// it, and the employee takes no work until then.
        /// </summary>
        /// <param name="caller">Caller. An employee's authority (ConsultOutside) was decided before.</param>
        /// <param name="id">Employee id or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The remote employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller has no such remote employee.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the agent speaks MCP and has no card.</exception>
        public async Task<RemoteEmployee> RefreshAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            RemoteEmployee remote = await ReadAsync(caller, id, token).ConfigureAwait(false);
            if (remote.Agent.Protocol != RemoteProtocolEnum.A2A) throw new InvalidOperationException(remote.Employee.Name + " is reached over MCP and has no Agent Card.");
            await RefreshCoreAsync(remote.Agent, token).ConfigureAwait(false);
            return Describe(remote.Employee, remote.Agent);
        }

        /// <summary>
        /// Accept the changed card of a remote employee, a person's act. It takes work again.
        /// </summary>
        /// <param name="caller">The person.</param>
        /// <param name="id">Employee id or name.</param>
        /// <param name="pendingCardHash"><see cref="RemoteEmployee.PendingCardHash"/> of the card the person read.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The remote employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller has no such remote employee.</exception>
        /// <exception cref="ArgumentException">Thrown when no hash is given.</exception>
        /// <exception cref="InvalidOperationException">Thrown when no changed card waits, or another one than the person read.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is no person.</exception>
        public async Task<RemoteEmployee> AcceptCardAsync(AuthContext caller, string? id, string? pendingCardHash, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (!String.IsNullOrEmpty(caller.EmployeeId) || !String.IsNullOrEmpty(caller.MissionId)) throw new UnauthorizedAccessException("Accepting a changed Agent Card is a person's act.");
            RemoteEmployee remote = await ReadAsync(caller, id, token).ConfigureAwait(false);
            RemoteAgent agent = remote.Agent;
            if (agent.PendingCardJson == null) throw new InvalidOperationException("No changed Agent Card of " + remote.Employee.Name + " waits to be accepted.");
            if (String.IsNullOrWhiteSpace(pendingCardHash)) throw new ArgumentException("PendingCardHash is required: send the one that was read with the changes of the card.", nameof(pendingCardHash));
            if (!String.Equals(pendingCardHash.Trim(), PendingHash(agent), StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("The Agent Card of " + remote.Employee.Name + " changed again after you read it. Read the new changes, then accept them.");
            // The credential goes to the addresses the card names, so a change of them is as much as naming the credential again.
            SecretDestination from = SecretDestination.Of(agent, RemoteCards.Addresses(agent.CardJson));
            SecretDestination to = SecretDestination.Of(agent, RemoteCards.Addresses(agent.PendingCardJson));
            if (SecretDestinationRule.Applies(from, to))
            {
                if (!caller.IsAdmin && !caller.IsTenantAdmin) throw new UnauthorizedAccessException("The changed Agent Card names another address, and a secret is sent there. Only a tenant admin accepts it.");
                await SecretDestinationRule.RequireAsync(_Database, caller, from, to, token).ConfigureAwait(false);
            }

            agent.CardJson = agent.PendingCardJson;
            agent.CardVerified = agent.PendingCardVerified;
            agent.CardSigned = (RemoteCards.Read(agent.CardJson)?.Signatures.Count ?? 0) > 0;
            agent.PendingCardJson = null;
            agent.PendingCardVerified = false;
            agent.CardNote = "Accepted by " + (caller.UserId == null ? "a person" : PersonName.InRecords(await _Database.Users.ReadByIdAsync(caller.UserId, token).ConfigureAwait(false), caller.UserId)) + " at " + DateTime.UtcNow.ToString("o") + ".";
            if (agent.State == RemoteAgentStateEnum.CardChanged) agent.State = agent.AcceptedUtc == null ? RemoteAgentStateEnum.Draft : RemoteAgentStateEnum.Available;
            await _Database.RemoteAgents.UpdateAsync(agent, token).ConfigureAwait(false);
            Changed(agent, "card_accepted");
            return Describe(remote.Employee, agent);
        }

        /// <summary>
        /// An agent with a peer credential announces itself (AG-4.14). The first announcement of an endpoint makes a draft
        /// employee, which takes no work until a person, or an executive with Hire, accepts it into a tree; announcing again
        /// renews it. An announcement that lapses marks the employee unavailable.
        /// </summary>
        /// <param name="peer">The peer.</param>
        /// <param name="announcement">Where its card is and how long the announcement lasts.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee and when the announcement lapses.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a value is wrong or the card cannot be read.</exception>
        public async Task<RemoteAnnouncementResult> AnnounceAsync(A2APeer peer, RemoteAnnouncement announcement, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(peer);
            ArgumentNullException.ThrowIfNull(announcement);
            CollectionBounds.Validate(announcement);
            if (announcement.LifetimeSeconds < MinLifetimeSeconds || announcement.LifetimeSeconds > MaxLifetimeSeconds)
                throw new ArgumentException("LifetimeSeconds must be in range [" + MinLifetimeSeconds + ", " + MaxLifetimeSeconds + "].", nameof(announcement));
            string endpoint = Endpoint(announcement.CardUrl);
            string tenantId = peer.TenantId ?? Constants.DefaultTenantId;
            DateTime expires = DateTime.UtcNow.AddSeconds(announcement.LifetimeSeconds);

            RemoteAgent? known = await _Database.RemoteAgents.ReadAnnouncedAsync(peer.Id, endpoint, token).ConfigureAwait(false);
            Employee? knownEmployee = known == null ? null : await _Database.Employees.ReadAsync(known.EmployeeId, token).ConfigureAwait(false);
            if (known != null && knownEmployee != null && knownEmployee.Status != EmployeeStatusEnum.Retired)
            {
                known.AnnouncementExpiresUtc = expires;
                bool lapsed = known.State == RemoteAgentStateEnum.Unavailable;
                if (lapsed)
                {
                    known.State = known.AcceptedUtc == null ? RemoteAgentStateEnum.Draft : known.PendingCardJson != null ? RemoteAgentStateEnum.CardChanged : RemoteAgentStateEnum.Available;
                    known.LastError = null;
                }

                await _Database.RemoteAgents.UpdateAsync(known, token).ConfigureAwait(false);
                if (lapsed) Changed(known, "announced");
                return new RemoteAnnouncementResult { EmployeeId = known.EmployeeId, Accepted = known.AcceptedUtc != null, ExpiresUtc = expires };
            }

            if (await _Database.RemoteAgents.CountDraftsAsync(peer.Id, token).ConfigureAwait(false) >= _MaxDraftsPerPeer)
                throw new InvalidOperationException("Peer " + peer.Name + " has " + _MaxDraftsPerPeer + " announced agents that nobody has accepted yet, the most it may have. Accept or retire some of them first.");
            RemoteCardCheck check = await FetchAsync(tenantId, endpoint, null, token).ConfigureAwait(false);
            RemoteCardShape? card = RemoteCards.Read(check.Json);
            string name = await FreeNameAsync(tenantId, String.IsNullOrWhiteSpace(card?.Name) ? "Remote agent" : card.Name.Trim(), token).ConfigureAwait(false);
            List<DutyEnum> duties = Duties(announcement.Duties);
            Employee draft = NewEmployee(name, card?.Description, duties, null);
            AuthContext owner = new AuthContext
            {
                IsAuthenticated = true, TenantId = tenantId, UserId = peer.CreatedByUserId, IsTenantAdmin = true, AuthMethod = "peer", PrincipalDisplay = "peer " + peer.Name
            };
            Employee hired = Hired(await _Hire.CreateAsync(owner, draft, "Announced by peer " + peer.Name + ".", token).ConfigureAwait(false));
            RemoteAgent agent = new RemoteAgent
            {
                EmployeeId = hired.Id,
                TenantId = tenantId,
                Protocol = RemoteProtocolEnum.A2A,
                Endpoint = endpoint,
                State = RemoteAgentStateEnum.Draft,
                AnnouncedByPeerId = peer.Id,
                AnnouncementExpiresUtc = expires
            };
            Accept(agent, check);
            await _Database.RemoteAgents.CreateAsync(agent, token).ConfigureAwait(false);
            await _Database.AgentActs.CreateAsync(new[]
            {
                new AgentAct
                {
                    TenantId = tenantId, PeerId = peer.Id, Tool = "announce_remote_employee", SubjectId = hired.Id, Decision = AgentActDecisionEnum.Allowed,
                    Result = AgentActResultEnum.Succeeded, Summary = "Peer " + peer.Name + " announced " + name + " at " + endpoint + "."
                }
            }, token).ConfigureAwait(false);
            _Logging.Info(_Header + "peer " + peer.Id + " announced " + endpoint + " as draft " + hired.Id);
            Changed(agent, "announced");
            return new RemoteAnnouncementResult { EmployeeId = hired.Id, Accepted = false, ExpiresUtc = expires };
        }

        /// <summary>
        /// Accept an announced remote employee into a tree (AG-4.14).
        /// </summary>
        /// <param name="caller">A person, or an executive whose Hire authority was decided before.</param>
        /// <param name="id">Employee id or name.</param>
        /// <param name="request">Its manager and duties.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The remote employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller has no such remote employee.</exception>
        /// <exception cref="InvalidOperationException">Thrown when it was accepted already, or cannot be placed.</exception>
        public async Task<RemoteEmployee> HireAsync(AuthContext caller, string? id, RemoteHireRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            CollectionBounds.Validate(request);
            RemoteEmployee remote = await ReadAsync(caller, id, token).ConfigureAwait(false);
            RemoteAgent agent = remote.Agent;
            if (agent.AcceptedUtc != null) throw new InvalidOperationException(remote.Employee.Name + " was accepted already.");
            await CheckPlacerAsync(caller, request.ParentEmployeeId, token).ConfigureAwait(false);
            List<DutyEnum>? duties = request.Duties == null ? null : Duties(request.Duties);
            Employee placed = Hired(await _Hire.PlaceAsync(caller, remote.Employee, request.ParentEmployeeId, duties, request.Reason, token).ConfigureAwait(false));
            agent.AcceptedUtc = DateTime.UtcNow;
            if (agent.State == RemoteAgentStateEnum.Draft) agent.State = RemoteAgentStateEnum.Available;
            await _Database.RemoteAgents.UpdateAsync(agent, token).ConfigureAwait(false);
            Changed(agent, "accepted");
            return Describe(placed, agent);
        }

        /// <summary>
        /// Expire lapsed announcements and fetch the cards that are due.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many agents changed.</returns>
        public async Task<int> SweepAsync(CancellationToken token = default)
        {
            int changed = 0;
            DateTime now = DateTime.UtcNow;
            foreach (RemoteAgent agent in await _Database.RemoteAgents.EnumerateDueAsync(now, 100, token).ConfigureAwait(false))
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    if (agent.AnnouncementExpiresUtc.HasValue && agent.AnnouncementExpiresUtc.Value <= now && agent.State != RemoteAgentStateEnum.Unavailable)
                    {
                        agent.State = RemoteAgentStateEnum.Unavailable;
                        agent.LastError = "The announcement lapsed at " + agent.AnnouncementExpiresUtc.Value.ToString("o") + " and was not renewed.";
                        await _Database.RemoteAgents.UpdateAsync(agent, token).ConfigureAwait(false);
                        Changed(agent, "expired");
                        changed++;
                        continue;
                    }

                    if (agent.Protocol == RemoteProtocolEnum.A2A && agent.CardRefreshUtc.HasValue && agent.CardRefreshUtc.Value <= now)
                    {
                        RemoteAgentStateEnum before = agent.State;
                        await RefreshCoreAsync(agent, token).ConfigureAwait(false);
                        if (agent.State != before) changed++;
                    }
                }
                catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested))
                {
                    _Logging.Warn(_Header + "sweep of remote employee " + agent.EmployeeId + " failed: " + ex.Message);
                }
            }

            return changed;
        }

        /// <summary>
        /// Record that the agent could not be reached, or that it answered again.
        /// </summary>
        /// <param name="agent">The agent.</param>
        /// <param name="error">The failure, or null when it answered.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when agent is null.</exception>
        public async Task NoteReachAsync(RemoteAgent agent, string? error, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(agent);
            RemoteAgent? current = await _Database.RemoteAgents.ReadAsync(agent.EmployeeId, token).ConfigureAwait(false);
            if (current == null) return;
            if (error == null)
            {
                if (current.LastError == null && current.State != RemoteAgentStateEnum.Unavailable) return;
                current.LastError = null;
                if (current.State == RemoteAgentStateEnum.Unavailable && !Lapsed(current)) current.State = current.PendingCardJson != null ? RemoteAgentStateEnum.CardChanged : RemoteAgentStateEnum.Available;
            }
            else
            {
                current.LastError = error.Length > 1000 ? error.Substring(0, 1000) : error;
            }

            await _Database.RemoteAgents.UpdateAsync(current, token).ConfigureAwait(false);
            Changed(current, error == null ? "available" : "unreached");
        }

        #endregion

        #region Private-Methods

        // An executive's Hire was decided before the call; a person accepts into a tree only under an employee they own,
        // unless they are an admin.
        private async Task CheckPlacerAsync(AuthContext caller, string? parentEmployeeId, CancellationToken token)
        {
            if (!String.IsNullOrEmpty(caller.EmployeeId) || caller.IsAdmin || caller.IsTenantAdmin) return;
            if (String.IsNullOrWhiteSpace(parentEmployeeId)) return;
            Employee? parent = await EmployeeScopeLookup.ReadAsync(_Database, TenantOf(caller), parentEmployeeId.Trim(), caller.UserId, token).ConfigureAwait(false);
            if (parent == null) throw new KeyNotFoundException("Employee not found: " + parentEmployeeId + ".");
            if (!String.Equals(parent.OwnerUserId, caller.UserId, StringComparison.Ordinal) && !String.Equals(parent.UserId, caller.UserId, StringComparison.Ordinal))
                throw new UnauthorizedAccessException("Only the owner of " + parent.Name + " or an admin may place an employee under it.");
        }

        private async Task RefreshCoreAsync(RemoteAgent agent, CancellationToken token)
        {
            DateTime now = DateTime.UtcNow;
            agent.CardFetchedUtc = now;
            agent.CardRefreshUtc = now.AddMinutes(_Settings.RemoteEmployees.CardRefreshMinutes);
            RemoteCardCheck check;
            try
            {
                check = await _Client.FetchCardAsync(agent.TenantId, agent.Endpoint, agent.PendingCardJson == null ? agent.CardETag : null, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException && token.IsCancellationRequested) && !(ex is ArgumentException))
            {
                PeerTelemetry.CardFetch("failed");
                agent.LastError = "The Agent Card could not be fetched: " + ex.Message;
                if (agent.State != RemoteAgentStateEnum.Draft) agent.State = RemoteAgentStateEnum.Unavailable;
                await _Database.RemoteAgents.UpdateAsync(agent, token).ConfigureAwait(false);
                Changed(agent, "unavailable");
                return;
            }

            bool wasUnavailable = agent.State == RemoteAgentStateEnum.Unavailable && !Lapsed(agent);
            agent.LastError = null;
            if (wasUnavailable) agent.State = agent.AcceptedUtc == null ? RemoteAgentStateEnum.Draft : RemoteAgentStateEnum.Available;
            if (check.NotModified || String.Equals(check.Json, agent.CardJson, StringComparison.Ordinal) || RemoteCards.Diff(agent.CardJson, check.Json).Count == 0 && check.Verified == agent.CardVerified)
            {
                PeerTelemetry.CardFetch("unchanged");
                if (!check.NotModified && check.ETag != null) agent.CardETag = check.ETag;
                await _Database.RemoteAgents.UpdateAsync(agent, token).ConfigureAwait(false);
                if (wasUnavailable) Changed(agent, "available");
                return;
            }

            if (check.Signed && !check.Verified)
            {
                PeerTelemetry.CardFetch("refused");
                agent.CardNote = "A changed card was refused: its signature did not verify (" + (check.SignatureError ?? "no trusted key") + ").";
                agent.State = agent.State == RemoteAgentStateEnum.Draft ? RemoteAgentStateEnum.Draft : RemoteAgentStateEnum.Unavailable;
                await _Database.RemoteAgents.UpdateAsync(agent, token).ConfigureAwait(false);
                Changed(agent, "unavailable");
                return;
            }

            PeerTelemetry.CardFetch("changed");
            agent.PendingCardJson = check.Json;
            agent.PendingCardVerified = check.Verified;
            agent.CardETag = check.ETag;
            agent.CardNote = "The Agent Card changed at " + now.ToString("o") + " and waits for a person to accept it.";
            if (agent.State != RemoteAgentStateEnum.Unavailable) agent.State = RemoteAgentStateEnum.CardChanged;
            await _Database.RemoteAgents.UpdateAsync(agent, token).ConfigureAwait(false);
            Changed(agent, "card_changed");
        }

        private async Task<RemoteCardCheck> FetchAsync(string tenantId, string endpoint, string? etag, CancellationToken token)
        {
            RemoteCardCheck check;
            try
            {
                check = await _Client.FetchCardAsync(tenantId, endpoint, etag, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException) && !(ex is ArgumentException))
            {
                PeerTelemetry.CardFetch("failed");
                if (Voltaic.Core.OutboundAddressPolicy.IsRefusal(ex))
                    throw new OutboundUrlRefusedException("The Agent Card under " + endpoint + " was not read: the address is loopback, private or link-local. A tenant administrator can allow the network under Settings > Integrations > Outside Agents (PUT /api/v1/outbound/allowed-networks).", nameof(endpoint));
                throw new ArgumentException("The Agent Card under " + endpoint + " could not be read: " + ex.Message, nameof(endpoint), ex);
            }

            if (check.Signed && !check.Verified)
            {
                PeerTelemetry.CardFetch("refused");
                throw new ArgumentException("The Agent Card under " + endpoint + " is signed, and its signature did not verify: " + (check.SignatureError ?? "no trusted key is known for it") + ".", nameof(endpoint));
            }

            PeerTelemetry.CardFetch("changed");
            return check;
        }

        private void Accept(RemoteAgent agent, RemoteCardCheck check)
        {
            DateTime now = DateTime.UtcNow;
            agent.CardJson = check.Json;
            agent.CardETag = check.ETag;
            agent.CardSigned = check.Signed;
            agent.CardVerified = check.Verified;
            agent.CardNote = check.Signed ? "Signed; the signature verified." : "Unsigned.";
            agent.CardFetchedUtc = now;
            agent.CardRefreshUtc = now.AddMinutes(_Settings.RemoteEmployees.CardRefreshMinutes);
        }

        // Whoever picks the address gets the value, so this is as much as a grant: a signed-in admin's act.
        private async Task CheckSecretAsync(AuthContext caller, string tenantId, string? secretId, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(secretId)) return;
            await SecretDestinationRule.RequireAsync(_Database, caller, null, SecretDestination.Of(new RemoteAgent { CredentialSecretId = secretId }, Array.Empty<string>()), token).ConfigureAwait(false);
            if (!caller.IsAdmin && !caller.IsTenantAdmin) throw new UnauthorizedAccessException("Only a tenant admin has a secret sent to a remote employee.");
            Secret secret = await _Secrets.ReadAsync(tenantId, secretId.Trim(), token).ConfigureAwait(false)
                ?? throw new ArgumentException("Secret not found: " + secretId + ". Store the agent's credential in the vault first.", nameof(secretId));
            await SecretKinds.RequireSendableAsync(_Database, secret, token).ConfigureAwait(false);
        }

        private async Task<string> FreeNameAsync(string tenantId, string name, CancellationToken token)
        {
            string basis = name.Length > 90 ? name.Substring(0, 90) : name;
            string candidate = basis;
            for (int i = 2; await _Database.Employees.ReadByNameAsync(tenantId, candidate, token).ConfigureAwait(false) != null; i++) candidate = basis + " (" + i + ")";
            return candidate;
        }

        private RemoteEmployee Describe(Employee employee, RemoteAgent agent)
        {
            return new RemoteEmployee
            {
                Employee = employee,
                Agent = agent,
                CardChanges = agent.PendingCardJson == null ? new List<string>() : RemoteCards.Diff(agent.CardJson, agent.PendingCardJson),
                PendingCardHash = PendingHash(agent)
            };
        }

        private static string? PendingHash(RemoteAgent agent)
        {
            return agent.PendingCardJson == null ? null : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes((agent.PendingCardVerified ? "verified\n" : "unverified\n") + agent.PendingCardJson))).ToLowerInvariant();
        }

        private void Changed(RemoteAgent agent, string change)
        {
            try { OnChanged?.Invoke(new A2APeerChange { Id = agent.EmployeeId, TenantId = agent.TenantId, Change = change, AgentState = agent.State }); }
            catch (Exception ex) { _Logging.Debug(_Header + "change event of " + agent.EmployeeId + " failed: " + ex.Message); }
        }

        private static bool Lapsed(RemoteAgent agent)
        {
            return agent.AnnouncementExpiresUtc.HasValue && agent.AnnouncementExpiresUtc.Value <= DateTime.UtcNow;
        }

        private static Employee NewEmployee(string name, string? description, List<DutyEnum> duties, string? parentEmployeeId)
        {
            Employee employee = new Employee
            {
                Name = name,
                Description = String.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                Duties = duties,
                ParentEmployeeId = String.IsNullOrWhiteSpace(parentEmployeeId) ? null : parentEmployeeId.Trim()
            };

            // A duty without a template of its own (General) keeps the template every new employee has.
            string? template = DutyCatalog.For(duties[0]).PromptTemplateName;
            if (template != null) employee.PromptTemplateName = template;
            return employee;
        }

        private static Employee Hired(EmployeeWriteResult result)
        {
            if (result.Status == EmployeeWriteStatusEnum.Ok && result.Employee != null) return result.Employee;
            switch (result.Status)
            {
                case EmployeeWriteStatusEnum.NotFound: throw new KeyNotFoundException(result.Message);
                case EmployeeWriteStatusEnum.Forbidden: throw new UnauthorizedAccessException(result.Message);
                case EmployeeWriteStatusEnum.Invalid: throw new ArgumentException(result.Message);
                default: throw new InvalidOperationException(result.Message);
            }
        }

        private static List<DutyEnum> Duties(List<DutyEnum>? requested)
        {
            List<DutyEnum> duties = requested == null || requested.Count == 0 ? new List<DutyEnum> { DutyEnum.General } : requested.Distinct().ToList();
            if (duties.Any(d => !Enum.IsDefined(d))) throw new ArgumentException("Duties holds an unknown duty.");
            List<DutyEnum> refused = RemoteDuties.Refused(duties);
            if (refused.Count > 0)
                throw new ArgumentException("A remote employee returns reports and data and manages no one, so it cannot take " + String.Join(", ", refused) + ".");
            return duties;
        }

        private static string Endpoint(string? value)
        {
            if (String.IsNullOrWhiteSpace(value) || !Uri.TryCreate(value.Trim(), UriKind.Absolute, out Uri? uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                throw new ArgumentException("The endpoint must be an absolute http or https URL.");
            if (!String.IsNullOrEmpty(uri.UserInfo)) throw new ArgumentException("The endpoint must not carry a user name or password; name a secret instead.");
            return uri.GetLeftPart(UriPartial.Path).TrimEnd('/');
        }

        private static string TenantOf(AuthContext caller)
        {
            return String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
        }

        #endregion
    }
}
