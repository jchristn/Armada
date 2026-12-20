namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;
    using Armada.Core.Settings;

    /// <summary>
    /// Tool servers (AG-6.10): registering one, changing and removing it, probing its health, and granting it to an employee
    /// under <c>UseToolServer</c>. A server's credentials are secret references to the vault, and an HTTP server's address
    /// passes the outbound address policy. Callers decide who may act; this service checks what is asked.
    /// </summary>
    public sealed class ToolServerService
    {
        #region Public-Members

        /// <summary>
        /// How long a probe may take.
        /// </summary>
        public static readonly TimeSpan ProbeTimeout = TimeSpan.FromSeconds(20);

        #endregion

        #region Private-Members

        private static readonly Regex _Name = new Regex("^[A-Za-z0-9][A-Za-z0-9_-]*$", RegexOptions.Compiled);
        private static readonly Regex _EnvironmentName = new Regex("^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);
        private static readonly Regex _HeaderName = new Regex("^[A-Za-z0-9!#$%&'*+.^_`|~-]+$", RegexOptions.Compiled);
        private static readonly Regex _ToolName = new Regex("^[A-Za-z0-9_.-]{1,128}$", RegexOptions.Compiled);

        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly ISecretStore? _Secrets;
        private readonly IOutboundAddressPolicy? _Outbound;
        private readonly IToolServerProbe? _Probe;
        private readonly TimeProvider _Clock;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="secrets">The vault, or null when it is not available: a server that names a secret is then refused.</param>
        /// <param name="outbound">The outbound address policy, or null to check addresses only for their form.</param>
        /// <param name="probe">The probe, or null: a probe then answers NotProbed.</param>
        /// <param name="clock">Clock, or null for the system clock.</param>
        /// <exception cref="ArgumentNullException">Thrown when database or settings is null.</exception>
        public ToolServerService(DatabaseDriver database, ArmadaSettings settings, ISecretStore? secrets, IOutboundAddressPolicy? outbound, IToolServerProbe? probe, TimeProvider? clock = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Secrets = secrets;
            _Outbound = outbound;
            _Probe = probe;
            _Clock = clock ?? TimeProvider.System;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// One page of tool servers.
        /// </summary>
        /// <param name="tenantId">Tenant, or null for every tenant.</param>
        /// <param name="query">Paging and filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when query is null.</exception>
        public Task<EnumerationResult<ToolServer>> EnumerateAsync(string? tenantId, EnumerationQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(query);
            return _Database.ToolServers.EnumerateAsync(query, tenantId, token);
        }

        /// <summary>
        /// A server by id or name.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="idOrName">Id (tls_) or name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The server, or null.</returns>
        public async Task<ToolServer?> ReadAsync(string tenantId, string? idOrName, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(tenantId) || String.IsNullOrWhiteSpace(idOrName)) return null;
            string key = idOrName.Trim();
            if (key.StartsWith(Constants.ToolServerIdPrefix, StringComparison.Ordinal))
                return await _Database.ToolServers.ReadAsync(tenantId, key, token).ConfigureAwait(false);
            return await _Database.ToolServers.ReadByNameAsync(tenantId, key, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Register a server.
        /// </summary>
        /// <param name="caller">Who registers it.</param>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="request">What to register.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The server.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the request is not valid.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when the tenant has a server of that name.</exception>
        /// <exception cref="TenantLimitExceededException">Thrown when the tenant has as many tool servers as it may.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the server names a secret or a command to start and the caller may not.</exception>
        public async Task<ToolServer> CreateAsync(AuthContext caller, string tenantId, ToolServerRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            if (String.IsNullOrWhiteSpace(tenantId)) throw new ArgumentException("A tenant is required.", nameof(tenantId));
            if (!request.Transport.HasValue) throw new ArgumentException("Transport is required: Stdio or Http.", nameof(request));
            if (!request.EffectClass.HasValue) throw new ArgumentException("EffectClass is required: ReadOnly, Writes or Outward. A person assigns it.", nameof(request));
            DateTime now = _Clock.GetUtcNow().UtcDateTime;
            ToolServer server = new ToolServer
            {
                TenantId = tenantId,
                CreatedByUserId = caller.UserId,
                CreatedUtc = now,
                LastUpdateUtc = now,
                Health = ToolServerHealthEnum.Unknown
            };
            Apply(server, request);
            await CheckAsync(server, token).ConfigureAwait(false);
            await HostCommandRule.RequireStoreAsync(_Database, caller, null, StoredCommands.Of(server), RunsOnAdmiralHost(server), token).ConfigureAwait(false);
            await SecretDestinationRule.RequireAsync(_Database, caller, null, SecretDestination.Of(server), token).ConfigureAwait(false);
            if (await _Database.ToolServers.ReadByNameAsync(tenantId, server.Name, token).ConfigureAwait(false) != null)
                throw new DuplicateEntityException("ToolServer", "Name", server.Name, "A tool server named " + server.Name + " exists in this tenant.");
            await TenantEntitlementGuard.EnsureCanCreateAsync(_Database, tenantId, TenantLimitKindEnum.ToolServers, token).ConfigureAwait(false);
            return await _Database.ToolServers.CreateAsync(server, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Change a server. A field left out is kept. A change of how it is reached sets its health back to Unknown.
        /// </summary>
        /// <param name="caller">Who changes it.</param>
        /// <param name="server">Server as stored.</param>
        /// <param name="request">What changes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The server.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the result is not valid.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when the new name is taken.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the change decides where a secret is sent, or sets a new command to start,
        /// and the caller may not.</exception>
        public async Task<ToolServer> UpdateAsync(AuthContext caller, ToolServer server, ToolServerRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(server);
            ArgumentNullException.ThrowIfNull(request);
            SecretDestination sent = SecretDestination.Of(server);
            StoredCommands commands = StoredCommands.Of(server);
            string before = server.Endpoint + "|" + server.Transport;
            string oldName = server.Name;
            Apply(server, request);
            await CheckAsync(server, token).ConfigureAwait(false);
            await HostCommandRule.RequireStoreAsync(_Database, caller, commands, StoredCommands.Of(server), RunsOnAdmiralHost(server), token).ConfigureAwait(false);
            await SecretDestinationRule.RequireAsync(_Database, caller, sent, SecretDestination.Of(server), token).ConfigureAwait(false);
            if (!String.Equals(oldName, server.Name, StringComparison.Ordinal))
            {
                ToolServer? other = await _Database.ToolServers.ReadByNameAsync(server.TenantId, server.Name, token).ConfigureAwait(false);
                if (other != null && other.Id != server.Id) throw new DuplicateEntityException("ToolServer", "Name", server.Name, "A tool server named " + server.Name + " exists in this tenant.");
            }

            if (!String.Equals(before, server.Endpoint + "|" + server.Transport, StringComparison.Ordinal))
            {
                server.Health = ToolServerHealthEnum.Unknown;
                server.HealthMessage = null;
                server.ProbedTools = new List<string>();
                server.LastProbeUtc = null;
            }

            server.LastUpdateUtc = _Clock.GetUtcNow().UtcDateTime;
            return await _Database.ToolServers.UpdateAsync(server, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Remove a server and every grant of it.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="id">Server id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it existed.</returns>
        public Task<bool> DeleteAsync(string tenantId, string id, CancellationToken token = default)
        {
            return _Database.ToolServers.DeleteAsync(tenantId, id, token);
        }

        /// <summary>
        /// Ask a server which tools it offers and record its health. A stdio server is probed only when it may run on the
        /// Admiral; one that runs only on Harbors answers NotProbed.
        /// </summary>
        /// <param name="server">Server.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The result, also stored on the server.</returns>
        /// <exception cref="ArgumentNullException">Thrown when server is null.</exception>
        public async Task<ToolServerProbeResult> ProbeAsync(ToolServer server, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(server);
            ToolServerProbeResult result = new ToolServerProbeResult { ToolServerId = server.Id };
            Stopwatch watch = Stopwatch.StartNew();
            if (_Probe == null)
            {
                result.Health = ToolServerHealthEnum.NotProbed;
                result.Message = "This Admiral has no tool server probe.";
            }
            else if (server.Transport == ToolServerTransportEnum.Stdio && _Settings.HostedMode)
            {
                // Also one that was registered before the Admiral was hosted.
                result.Health = ToolServerHealthEnum.NotProbed;
                result.Message = "A hosted Admiral does not start a stdio server. It starts on the Harbor of a run.";
            }
            else if (server.Transport == ToolServerTransportEnum.Stdio && !server.Hosts.Contains(ToolServer.AdmiralHost, StringComparer.Ordinal))
            {
                result.Health = ToolServerHealthEnum.NotProbed;
                result.Message = "A stdio server that runs only on Harbors is not started on the Admiral.";
            }
            else
            {
                ToolServerProbeRequest request = new ToolServerProbeRequest { Server = server, TenantId = server.TenantId };
                try
                {
                    await ResolveAsync(request, token).ConfigureAwait(false);
                    using (CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(token))
                    {
                        timeout.CancelAfter(ProbeTimeout);
                        List<string> tools = await _Probe.ListToolsAsync(request, timeout.Token).ConfigureAwait(false);
                        result.Tools = tools.Distinct(StringComparer.Ordinal).OrderBy(t => t, StringComparer.Ordinal).Take(ToolServer.MaxProbedTools).ToList();
                    }

                    List<string> missing = server.AllowedTools.Where(t => !result.Tools.Contains(t, StringComparer.Ordinal)).ToList();
                    result.Health = ToolServerHealthEnum.Healthy;
                    result.Message = result.Tools.Count + " tool(s)" + (missing.Count > 0 ? "; allowed but not offered: " + String.Join(", ", missing) : "");
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested)
                {
                    result.Health = ToolServerHealthEnum.Unhealthy;
                    result.Message = "No answer within " + (int)ProbeTimeout.TotalSeconds + " seconds.";
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    result.Health = ToolServerHealthEnum.Unhealthy;
                    result.Message = Trim(WithoutValues(ex.Message, request));
                }
            }

            watch.Stop();
            result.DurationMs = watch.ElapsedMilliseconds;
            result.ProbedUtc = _Clock.GetUtcNow().UtcDateTime;
            server.Health = result.Health;
            server.HealthMessage = result.Message;
            server.LastProbeUtc = result.ProbedUtc;
            if (result.Health == ToolServerHealthEnum.Healthy) server.ProbedTools = result.Tools.ToList();
            await _Database.ToolServers.UpdateAsync(server, token).ConfigureAwait(false);
            return result;
        }

        /// <summary>
        /// The servers granted to an employee.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The grants.</returns>
        public async Task<EmployeeToolGrants> ListGrantsAsync(string tenantId, string employeeId, CancellationToken token = default)
        {
            return new EmployeeToolGrants
            {
                EmployeeId = employeeId,
                Grants = await _Database.EmployeeToolGrants.ListByEmployeeAsync(tenantId, employeeId, token).ConfigureAwait(false)
            };
        }

        /// <summary>
        /// Give a server to an employee. Granting it again changes nothing.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="server">Server of the same tenant.</param>
        /// <param name="userId">Who grants it, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The grant.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when they are of different tenants, or the employee has the most servers it may have.</exception>
        public async Task<EmployeeToolGrant> GrantAsync(Employee employee, ToolServer server, string? userId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employee);
            ArgumentNullException.ThrowIfNull(server);
            if (!String.Equals(employee.TenantId ?? Constants.DefaultTenantId, server.TenantId, StringComparison.Ordinal)) throw new ArgumentException("The employee and the tool server are of different tenants.");
            List<EmployeeToolGrant> held = await _Database.EmployeeToolGrants.ListByEmployeeAsync(server.TenantId, employee.Id, token).ConfigureAwait(false);
            if (held.Count >= EmployeeToolGrant.MaxPerEmployee && !held.Any(g => g.ToolServerId == server.Id))
                throw new ArgumentException(employee.Name + " has " + held.Count + " tool servers, the most one employee may have. Revoke one first.");
            EmployeeToolGrant grant = new EmployeeToolGrant
            {
                TenantId = server.TenantId,
                EmployeeId = employee.Id,
                ToolServerId = server.Id,
                ToolServerName = server.Name,
                EffectClass = server.EffectClass,
                GrantedByUserId = userId,
                CreatedUtc = _Clock.GetUtcNow().UtcDateTime
            };
            await _Database.EmployeeToolGrants.GrantAsync(grant, token).ConfigureAwait(false);
            List<EmployeeToolGrant> grants = await _Database.EmployeeToolGrants.ListByEmployeeAsync(server.TenantId, employee.Id, token).ConfigureAwait(false);
            return grants.FirstOrDefault(g => g.ToolServerId == server.Id) ?? grant;
        }

        /// <summary>
        /// Take a server away from an employee.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="employeeId">Employee.</param>
        /// <param name="toolServerId">Server.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it was granted.</returns>
        public Task<bool> RevokeAsync(string tenantId, string employeeId, string toolServerId, CancellationToken token = default)
        {
            return _Database.EmployeeToolGrants.RevokeAsync(tenantId, employeeId, toolServerId, token);
        }

        #endregion

        #region Private-Methods

        // A server that may start on the Admiral itself starts its command there, but not on a hosted Admiral.
        private bool RunsOnAdmiralHost(ToolServer server)
        {
            return !_Settings.HostedMode && (server.Hosts ?? new List<string>()).Contains(ToolServer.AdmiralHost, StringComparer.OrdinalIgnoreCase);
        }

        private static void Apply(ToolServer server, ToolServerRequest request)
        {
            if (request.Name != null) server.Name = request.Name.Trim();
            if (request.Description != null) server.Description = String.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
            if (request.Transport.HasValue) server.Transport = request.Transport.Value;
            if (request.Command != null) server.Command = String.IsNullOrWhiteSpace(request.Command) ? null : request.Command.Trim();
            if (request.Arguments != null) server.Arguments = request.Arguments.ToList();
            if (request.Url != null) server.Url = String.IsNullOrWhiteSpace(request.Url) ? null : request.Url.Trim();
            if (request.Environment != null) server.Environment = request.Environment.Select(Copy).ToList();
            if (request.Headers != null) server.Headers = request.Headers.Select(Copy).ToList();
            if (request.AllowedTools != null) server.AllowedTools = request.AllowedTools.Select(t => (t ?? "").Trim()).Distinct(StringComparer.Ordinal).ToList();
            if (request.Hosts != null) server.Hosts = request.Hosts.Select(h => (h ?? "").Trim()).Distinct(StringComparer.Ordinal).ToList();
            if (request.EffectClass.HasValue) server.EffectClass = request.EffectClass.Value;
        }

        private static ToolServerSecretReference Copy(ToolServerSecretReference? reference)
        {
            return new ToolServerSecretReference { Name = (reference?.Name ?? "").Trim(), Secret = (reference?.Secret ?? "").Trim() };
        }

        private async Task CheckAsync(ToolServer server, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(server.Name) || server.Name.Length > ToolServer.MaxNameLength || !_Name.IsMatch(server.Name))
                throw new ArgumentException("Name: 1 to " + ToolServer.MaxNameLength + " letters, digits, '-' and '_', starting with a letter or digit.");
            if (server.Name.Contains("armada", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Name: a tool server's name may not contain \"armada\", which names Armada's own server in a run's configuration.");
            if (server.Description != null && server.Description.Length > ToolServer.MaxDescriptionLength)
                throw new ArgumentException("Description: at most " + ToolServer.MaxDescriptionLength + " characters.");
            if (!Enum.IsDefined(server.Transport)) throw new ArgumentException("Transport: Stdio or Http.");
            if (!Enum.IsDefined(server.EffectClass)) throw new ArgumentException("EffectClass: ReadOnly, Writes or Outward.");
            if (server.Arguments.Count > ToolServer.MaxListItems || server.AllowedTools.Count > ToolServer.MaxListItems || server.Hosts.Count > ToolServer.MaxListItems
                || server.Environment.Count > ToolServer.MaxListItems || server.Headers.Count > ToolServer.MaxListItems)
                throw new ArgumentException("A list of a tool server holds at most " + ToolServer.MaxListItems + " items.");

            if (server.Transport == ToolServerTransportEnum.Stdio)
            {
                if (String.IsNullOrWhiteSpace(server.Command)) throw new ArgumentException("Command is required for a stdio server.");
                if (server.Url != null) throw new ArgumentException("Url is for an Http server; a stdio server has a Command.");
                if (server.Headers.Count > 0) throw new ArgumentException("Headers are for an Http server; a stdio server takes Environment.");
                if (server.Arguments.Any(a => a == null || a.Length > 4096)) throw new ArgumentException("Arguments: each at most 4096 characters.");
                if (_Settings.HostedMode && server.Hosts.Contains(ToolServer.AdmiralHost, StringComparer.Ordinal))
                    throw new ArgumentException("Hosts: a hosted Admiral does not run stdio servers. Name a Harbor, or register an Http server.");
            }
            else
            {
                if (String.IsNullOrWhiteSpace(server.Url) || !StageSubmissionNoCodeChecks.IsLink(server.Url)) throw new ArgumentException("Url: an http or https address is required for an Http server.");
                if (server.Command != null || server.Arguments.Count > 0) throw new ArgumentException("Command and Arguments are for a stdio server; an Http server has a Url.");
                if (server.Environment.Count > 0) throw new ArgumentException("Environment is for a stdio server; an Http server takes Headers.");
                if (_Outbound != null)
                {
                    string? refusal = await _Outbound.CheckAsync(server.TenantId, server.Url, token).ConfigureAwait(false);
                    if (refusal != null) throw new ArgumentException("Url: " + refusal);
                }
            }

            if (server.Hosts.Count == 0) throw new ArgumentException("Hosts: name at least one place it may run: admiral or a Harbor id (hbr_).");
            foreach (string host in server.Hosts)
            {
                if (host == ToolServer.AdmiralHost) continue;
                if (!host.StartsWith(Constants.HarborIdPrefix, StringComparison.Ordinal)) throw new ArgumentException("Hosts: \"" + host + "\" is neither admiral nor a Harbor id (hbr_).");
                if (await _Database.Harbors.ReadAsync(server.TenantId, host, token).ConfigureAwait(false) == null) throw new ArgumentException("Hosts: no Harbor " + host + " in this tenant.");
            }

            foreach (string tool in server.AllowedTools)
            {
                if (!_ToolName.IsMatch(tool)) throw new ArgumentException("AllowedTools: \"" + tool + "\" is not a tool name (letters, digits, '.', '-' and '_').");
            }

            await CheckReferencesAsync(server, server.Environment, _EnvironmentName, "Environment", token).ConfigureAwait(false);
            await CheckReferencesAsync(server, server.Headers, _HeaderName, "Headers", token).ConfigureAwait(false);
        }

        private async Task CheckReferencesAsync(ToolServer server, List<ToolServerSecretReference> references, Regex names, string field, CancellationToken token)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ToolServerSecretReference reference in references)
            {
                if (!names.IsMatch(reference.Name)) throw new ArgumentException(field + ": \"" + reference.Name + "\" is not a valid name.");
                if (!seen.Add(reference.Name)) throw new ArgumentException(field + ": " + reference.Name + " is named twice.");
                if (String.IsNullOrWhiteSpace(reference.Secret)) throw new ArgumentException(field + ": " + reference.Name + " needs a secret (id or name). A value is never given here: store it in the vault.");
                if (_Secrets == null) throw new ArgumentException(field + ": this Admiral has no vault, so a secret cannot be named.");
                Secret? secret = await _Secrets.ReadAsync(server.TenantId, reference.Secret, token).ConfigureAwait(false);
                if (secret == null) throw new ArgumentException(field + ": no secret " + reference.Secret + " in this tenant.");
                await SecretKinds.RequireSendableAsync(_Database, secret, token).ConfigureAwait(false);
                reference.Secret = secret.Id;
            }
        }

        private async Task ResolveAsync(ToolServerProbeRequest request, CancellationToken token)
        {
            foreach (ToolServerSecretReference reference in request.Server.Environment)
                request.Environment[reference.Name] = await UseAsync(request.Server, reference, token).ConfigureAwait(false);
            foreach (ToolServerSecretReference reference in request.Server.Headers)
                request.Headers[reference.Name] = await UseAsync(request.Server, reference, token).ConfigureAwait(false);
        }

        // A stdio server may print what it was given when it fails, and the message is stored and shown.
        private static string WithoutValues(string message, ToolServerProbeRequest request)
        {
            foreach (string value in request.Environment.Values.Concat(request.Headers.Values).Where(v => v.Length > 0))
                message = message.Replace(value, "***", StringComparison.Ordinal);
            return message;
        }

        private async Task<string> UseAsync(ToolServer server, ToolServerSecretReference reference, CancellationToken token)
        {
            if (_Secrets == null) throw new InvalidOperationException("This Admiral has no vault to read " + reference.Name + " from.");
            string? value = await _Secrets.UseAsync(server.TenantId, reference.Secret, token).ConfigureAwait(false);
            if (value == null) throw new InvalidOperationException("The secret for " + reference.Name + " has no value the Admiral can read.");
            return value;
        }

        private static string Trim(string message)
        {
            string text = (message ?? "").Replace('\r', ' ').Replace('\n', ' ').Trim();
            return text.Length > 500 ? text.Substring(0, 500) : text;
        }

        #endregion
    }
}
