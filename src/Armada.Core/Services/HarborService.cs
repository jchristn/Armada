namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Creates, updates, enumerates, and enables/disables registered Harbors (host runners), and applies
    /// the runtime state reported over the Harbor link (handshake registration and connection status).
    /// Operator edits (name, capacity, enabled) are kept separate from runtime state (capabilities,
    /// connection status, last-seen), which is owned by the connection manager.
    /// </summary>
    public class HarborService
    {
        #region Private-Members

        private readonly string _Header = "[HarborService] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly HarborServerSettings? _ServerSettings;
        // A heartbeat, a handshake and an operator's edit each read a row and write all of it, so they take turns. Without
        // that a heartbeat could turn a Harbor back on that was disabled a moment before.
        private readonly SemaphoreSlim _Writes = new SemaphoreSlim(1, 1);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        public HarborService(DatabaseDriver database, LoggingModule logging)
            : this(database, logging, null)
        {
        }

        /// <summary>
        /// Instantiate with the Admiral's Harbor settings, read live: a Harbor that registers through its handshake
        /// without advertising a capacity gets <see cref="HarborServerSettings.DefaultMaxJobsPerHarbor"/>.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="serverSettings">Harbor server settings, or null to use the built-in default capacity (4).</param>
        public HarborService(DatabaseDriver database, LoggingModule logging, HarborServerSettings? serverSettings)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _ServerSettings = serverSettings;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Every Harbor visible to the caller (all for an admin, otherwise the caller's tenant), newest first. For
        /// in-process routing decisions that must consider every Harbor; REST and MCP read Harbors one page at a time
        /// through <see cref="EnumeratePageAsync"/>.
        /// </summary>
        /// <param name="auth">Authentication context.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>List of Harbors.</returns>
        /// <exception cref="ArgumentNullException">Thrown when auth is null.</exception>
        public async Task<List<Harbor>> EnumerateAsync(AuthContext auth, CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (auth.IsAdmin || String.IsNullOrEmpty(auth.TenantId))
                return await _Database.Harbors.EnumerateAsync(token).ConfigureAwait(false);
            return await _Database.Harbors.EnumerateAsync(auth.TenantId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// One page of the Harbors visible to the caller (all for an admin or a caller without a tenant, otherwise the
        /// caller's tenant), newest first by default, counted and cut in the database.
        /// </summary>
        /// <param name="auth">Authentication context.</param>
        /// <param name="query">Paging (MaxResults 1 to 1000, default 10), Order, CreatedAfter, and CreatedBefore.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page with exact totals for the caller.</returns>
        /// <exception cref="ArgumentNullException">Thrown when auth or query is null.</exception>
        public async Task<EnumerationResult<Harbor>> EnumeratePageAsync(AuthContext auth, EnumerationQuery query, CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (query == null) throw new ArgumentNullException(nameof(query));
            ScopedEnumerationFilter filter = auth.IsAdmin || String.IsNullOrEmpty(auth.TenantId)
                ? new ScopedEnumerationFilter()
                : ScopedEnumerationFilter.ForTenant(auth.TenantId);
            return await _Database.Harbors.EnumeratePageAsync(query, filter, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Read a single Harbor within the caller scope, or null when not found or not visible.
        /// </summary>
        /// <param name="auth">Authentication context.</param>
        /// <param name="id">Harbor identifier.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The Harbor or null.</returns>
        public async Task<Harbor?> ReadAsync(AuthContext auth, string id, CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));

            Harbor? harbor = await _Database.Harbors.ReadAsync(id, token).ConfigureAwait(false);
            if (harbor == null) return null;
            if (!IsVisible(auth, harbor)) return null;
            return harbor;
        }

        /// <summary>
        /// Register a Harbor. The caller's tenant and user own the record. A name is required.
        /// </summary>
        /// <param name="auth">Authentication context.</param>
        /// <param name="harbor">Harbor to create.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The created Harbor.</returns>
        /// <exception cref="ArgumentException">Thrown when the name is missing.</exception>
        /// <exception cref="CollectionLimitExceededException">Thrown when Capabilities holds more than <see cref="CollectionLimits.MaxConfigItems"/> entries.</exception>
        public async Task<Harbor> CreateAsync(AuthContext auth, Harbor harbor, CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (harbor == null) throw new ArgumentNullException(nameof(harbor));
            if (String.IsNullOrWhiteSpace(harbor.Name)) throw new ArgumentException("Harbor name is required.");
            CollectionBounds.Validate(harbor);

            if (!Armada.Core.Authorization.CallerKinds.IsPerson(auth)) harbor.PublishingHost = false;
            harbor.TenantId = auth.TenantId;
            harbor.UserId = auth.UserId;
            harbor.ConnectionStatus = HarborConnectionStatusEnum.Unknown;
            harbor.LastSeenUtc = null;
            harbor.LastConnectedUtc = null;
            harbor.CreatedUtc = DateTime.UtcNow;
            harbor.LastUpdateUtc = DateTime.UtcNow;

            _Logging.Info(_Header + "registering harbor " + harbor.Id + " (" + harbor.Name + ")");
            await TenantEntitlementGuard.EnsureCanCreateAsync(_Database, harbor.TenantId, TenantLimitKindEnum.Harbors, token).ConfigureAwait(false);
            return await _Database.Harbors.CreateAsync(harbor, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Update a Harbor's operator-editable fields (name, capacity, enabled). Runtime state
        /// (capabilities, connection status, last-seen) is left untouched.
        /// </summary>
        /// <param name="auth">Authentication context.</param>
        /// <param name="harbor">Harbor carrying updated fields (its Id selects the record).</param>
        /// <param name="publishingHost">Whether it is a publishing host from now on, or null to leave that as it is (AG-8.8). Only a person changes it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated Harbor.</returns>
        /// <exception cref="UnauthorizedAccessException">Thrown when a run or an automation token changes whether the Harbor publishes.</exception>
        public async Task<Harbor> UpdateAsync(AuthContext auth, Harbor harbor, bool? publishingHost = null, CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (harbor == null) throw new ArgumentNullException(nameof(harbor));

            await _Writes.WaitAsync(token).ConfigureAwait(false);
            try
            {
                Harbor? existing = await _Database.Harbors.ReadAsync(harbor.Id, token).ConfigureAwait(false);
                if (existing == null || !IsVisible(auth, existing)) throw new KeyNotFoundException("Harbor not found: " + harbor.Id);
                if (String.IsNullOrWhiteSpace(harbor.Name)) throw new ArgumentException("Harbor name is required.");

                existing.Name = harbor.Name;
                existing.MaxConcurrentJobs = harbor.MaxConcurrentJobs;
                existing.Enabled = harbor.Enabled;
                if (publishingHost.HasValue && publishingHost.Value != existing.PublishingHost)
                {
                    if (!Armada.Core.Authorization.CallerKinds.IsPerson(auth)) throw new UnauthorizedAccessException("A person decides whether a Harbor is a publishing host.");
                    existing.PublishingHost = publishingHost.Value;
                }

                existing.LastUpdateUtc = DateTime.UtcNow;

                _Logging.Info(_Header + "updating harbor " + existing.Id);
                return await _Database.Harbors.UpdateAsync(existing, token).ConfigureAwait(false);
            }
            finally
            {
                _Writes.Release();
            }
        }

        /// <summary>
        /// Enable or disable a Harbor for routing within the caller scope.
        /// </summary>
        /// <param name="auth">Authentication context.</param>
        /// <param name="id">Harbor identifier.</param>
        /// <param name="enabled">Whether the Harbor should receive new missions.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated Harbor.</returns>
        public async Task<Harbor> SetEnabledAsync(AuthContext auth, string id, bool enabled, CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));

            await _Writes.WaitAsync(token).ConfigureAwait(false);
            try
            {
                Harbor? existing = await _Database.Harbors.ReadAsync(id, token).ConfigureAwait(false);
                if (existing == null || !IsVisible(auth, existing)) throw new KeyNotFoundException("Harbor not found: " + id);

                existing.Enabled = enabled;
                existing.LastUpdateUtc = DateTime.UtcNow;
                return await _Database.Harbors.UpdateAsync(existing, token).ConfigureAwait(false);
            }
            finally
            {
                _Writes.Release();
            }
        }

        /// <summary>
        /// Delete a Harbor within the caller scope.
        /// </summary>
        /// <param name="auth">Authentication context.</param>
        /// <param name="id">Harbor identifier.</param>
        /// <param name="token">Cancellation token.</param>
        public async Task DeleteAsync(AuthContext auth, string id, CancellationToken token = default)
        {
            if (auth == null) throw new ArgumentNullException(nameof(auth));
            if (String.IsNullOrWhiteSpace(id)) throw new ArgumentNullException(nameof(id));

            // Under the same lock as handshakes and heartbeats, so none of them writes capability rows of a Harbor being deleted.
            await _Writes.WaitAsync(token).ConfigureAwait(false);
            try
            {
                Harbor? existing = await _Database.Harbors.ReadAsync(id, token).ConfigureAwait(false);
                if (existing == null || !IsVisible(auth, existing)) throw new KeyNotFoundException("Harbor not found: " + id);

                _Logging.Info(_Header + "deleting harbor " + id);
                await _Database.Harbors.DeleteAsync(id, token).ConfigureAwait(false);
            }
            finally
            {
                _Writes.Release();
            }

            // Its metrics go with it.
            await _Database.HarborJobs.DeleteByHarborAsync(id, token).ConfigureAwait(false);
            await _Database.HarborLinkSamples.DeleteByHarborAsync(id, token).ConfigureAwait(false);
            await _Database.HarborLinkEvents.DeleteByHarborAsync(id, token).ConfigureAwait(false);
            await _Database.HostToolchains.ReplaceForHostAsync(id, Array.Empty<HostToolchain>(), token).ConfigureAwait(false);

            // Its runtime logins are kept, marked Unreachable, so their captains can be moved (ML-1.6).
            if (_Database.RuntimeLogins != null)
                await _Database.RuntimeLogins.MarkHarborUnreachableAsync(id, "Harbor " + id + " was deleted.", token).ConfigureAwait(false);
        }

        /// <summary>
        /// Register or refresh a Harbor from a handshake. Creates the record when it does not exist,
        /// otherwise updates its advertised capabilities, capacity, platform, protocol version, and marks it
        /// connected. Called by the connection manager with the tenant/user resolved from the Harbor's
        /// credential; not an operator-facing operation.
        /// </summary>
        /// <param name="harborId">Harbor identifier (hbr_ prefix).</param>
        /// <param name="tenantId">Owning tenant identifier.</param>
        /// <param name="userId">Owning user identifier.</param>
        /// <param name="name">Advertised name.</param>
        /// <param name="protocolVersion">Advertised protocol version.</param>
        /// <param name="osPlatform">Advertised OS platform.</param>
        /// <param name="architecture">Advertised architecture.</param>
        /// <param name="maxConcurrentJobs">Advertised capacity. Zero or less means the Harbor did not advertise one: a new
        /// registration gets <see cref="HarborServerSettings.DefaultMaxJobsPerHarbor"/> and an existing one keeps its
        /// capacity.</param>
        /// <param name="capabilities">Advertised capabilities.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The registered Harbor.</returns>
        /// <exception cref="UnauthorizedAccessException">Thrown when the id is already registered to another tenant or user.</exception>
        /// <exception cref="CollectionLimitExceededException">Thrown when the handshake advertises more than <see cref="CollectionLimits.MaxConfigItems"/> capabilities.</exception>
        public async Task<Harbor> UpsertFromHandshakeAsync(
            string harborId,
            string? tenantId,
            string? userId,
            string name,
            string protocolVersion,
            string? osPlatform,
            string? architecture,
            int maxConcurrentJobs,
            List<HarborCapability> capabilities,
            CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            if (String.IsNullOrWhiteSpace(name)) throw new ArgumentException("Harbor name is required.");
            CollectionLimits.RequireConfigItems(capabilities, "Capabilities");

            await _Writes.WaitAsync(token).ConfigureAwait(false);
            try
            {
                DateTime now = DateTime.UtcNow;
                Harbor? existing = await _Database.Harbors.ReadAsync(harborId, token).ConfigureAwait(false);
                if (existing == null)
                {
                    Harbor created = new Harbor
                    {
                        Id = harborId,
                        TenantId = tenantId,
                        UserId = userId,
                        Name = name,
                        ProtocolVersion = protocolVersion,
                        OsPlatform = osPlatform,
                        Architecture = architecture,
                        MaxConcurrentJobs = maxConcurrentJobs > 0 ? maxConcurrentJobs : (_ServerSettings?.DefaultMaxJobsPerHarbor ?? 4),
                        Capabilities = capabilities ?? new List<HarborCapability>(),
                        ConnectionStatus = HarborConnectionStatusEnum.Connected,
                        LastSeenUtc = now,
                        LastConnectedUtc = now,
                        CreatedUtc = now,
                        LastUpdateUtc = now
                    };
                    _Logging.Info(_Header + "harbor " + harborId + " connected (new registration)");
                    await TenantEntitlementGuard.EnsureCanCreateAsync(_Database, created.TenantId, TenantLimitKindEnum.Harbors, token).ConfigureAwait(false);
                    return await _Database.Harbors.CreateAsync(created, token).ConfigureAwait(false);
                }

                // A Harbor id stays bound to the identity that registered it: a link authenticated as another tenant or
                // user cannot take over the registration (and with it the jobs routed to that Harbor). O-04. The registration
                // keeps its tenant when a 1.x Harbor without an owner links with a global administrator's credential for it.
                bool same = String.Equals(existing.TenantId ?? String.Empty, tenantId ?? String.Empty, StringComparison.Ordinal)
                    && String.Equals(existing.UserId ?? String.Empty, userId ?? String.Empty, StringComparison.Ordinal);
                UserMaster? linking = same || String.IsNullOrEmpty(userId) ? null : await _Database.Users.ReadByIdAsync(userId, token).ConfigureAwait(false);
                if (!same && (linking == null || !AcceptsCredentialOf(existing, linking)))
                {
                    throw new UnauthorizedAccessException("Harbor " + harborId + " is registered to a different identity; delete the Harbor or link with its owner's credential.");
                }

                if (linking != null && String.IsNullOrEmpty(existing.TenantId) && String.IsNullOrEmpty(existing.UserId) && await IsOnlyTenantAsync(linking.TenantId, token).ConfigureAwait(false))
                {
                    // A Harbor on the Admiral's machine connects before anybody pairs it, so it registers without an owner.
                    // Who pairs it owns it. Where there are more tenants it serves them all, and stays as it is.
                    existing.TenantId = linking.TenantId;
                    existing.UserId = linking.Id;
                }

                existing.Name = name;
                existing.ProtocolVersion = protocolVersion;
                existing.OsPlatform = osPlatform;
                existing.Architecture = architecture;
                if (maxConcurrentJobs > 0) existing.MaxConcurrentJobs = maxConcurrentJobs;
                existing.Capabilities = capabilities ?? new List<HarborCapability>();
                existing.ConnectionStatus = HarborConnectionStatusEnum.Connected;
                existing.LastSeenUtc = now;
                existing.LastConnectedUtc = now;
                existing.LastUpdateUtc = now;
                _Logging.Info(_Header + "harbor " + harborId + " reconnected");
                return await _Database.Harbors.UpdateAsync(existing, token).ConfigureAwait(false);
            }
            finally
            {
                _Writes.Release();
            }
        }

        /// <summary>
        /// Record a connection-status change for a Harbor (heartbeat, degrade, or disconnect). Called by the
        /// connection manager; not an operator-facing operation. No-op when the Harbor is unknown.
        /// </summary>
        /// <param name="harborId">Harbor identifier.</param>
        /// <param name="status">New connection status.</param>
        /// <param name="seen">Whether to advance the last-seen timestamp.</param>
        /// <param name="token">Cancellation token.</param>
        public async Task MarkConnectionAsync(string harborId, HarborConnectionStatusEnum status, bool seen, CancellationToken token = default)
        {
            if (String.IsNullOrWhiteSpace(harborId)) throw new ArgumentNullException(nameof(harborId));
            await _Writes.WaitAsync(token).ConfigureAwait(false);
            try
            {
                Harbor? existing = await _Database.Harbors.ReadAsync(harborId, token).ConfigureAwait(false);
                if (existing == null) return;

                existing.ConnectionStatus = status;
                if (seen) existing.LastSeenUtc = DateTime.UtcNow;
                existing.LastUpdateUtc = DateTime.UtcNow;
                await _Database.Harbors.UpdateAsync(existing, token).ConfigureAwait(false);
            }
            finally
            {
                _Writes.Release();
            }
        }

        /// <summary>
        /// Whether a user's credential may link a registered Harbor: the user who registered it, or a global administrator
        /// when nobody in particular did. 1.x registered a Harbor without an owner when it linked without a credential, and
        /// for the system identity when it linked with the API key, which 2.0.0 does not have.
        /// </summary>
        /// <param name="harbor">Registered Harbor.</param>
        /// <param name="owner">Owner of the credential.</param>
        /// <returns>True when it may.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static bool AcceptsCredentialOf(Harbor harbor, UserMaster owner)
        {
            if (harbor == null) throw new ArgumentNullException(nameof(harbor));
            if (owner == null) throw new ArgumentNullException(nameof(owner));
            if (String.Equals(harbor.TenantId, owner.TenantId, StringComparison.Ordinal) && String.Equals(harbor.UserId, owner.Id, StringComparison.Ordinal)) return true;
            bool nobodys = String.IsNullOrEmpty(harbor.UserId) || String.Equals(harbor.UserId, Constants.SystemUserId, StringComparison.Ordinal);
            return nobodys && owner.IsAdmin && owner.Active;
        }

        #endregion

        #region Private-Methods

        private async Task<bool> IsOnlyTenantAsync(string tenantId, CancellationToken token)
        {
            List<TenantMetadata> tenants = await _Database.Tenants.EnumerateAsync(token).ConfigureAwait(false);
            return tenants.All(tenant => String.Equals(tenant.Id, tenantId, StringComparison.Ordinal) || String.Equals(tenant.Id, Constants.SystemTenantId, StringComparison.Ordinal));
        }

        private static bool IsVisible(AuthContext auth, Harbor harbor)
        {
            if (auth.IsAdmin) return true;
            if (String.IsNullOrEmpty(auth.TenantId)) return true;
            return String.Equals(auth.TenantId, harbor.TenantId, StringComparison.Ordinal);
        }

        #endregion
    }
}
