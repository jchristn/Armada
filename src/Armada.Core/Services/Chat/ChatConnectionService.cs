namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Chat connections as an admin of the tenant manages them (AG-16.2). Credentials go into the vault, are read only to open
    /// the connection, and are never returned. Thread safe.
    /// </summary>
    public sealed class ChatConnectionService
    {
        #region Public-Members

        /// <summary>
        /// Most connections of one tenant.
        /// </summary>
        public const int MaxConnections = 20;

        /// <summary>
        /// Longest name.
        /// </summary>
        public const int MaxNameLength = 128;

        /// <summary>
        /// Called after a connection was added, changed or deleted, so that the Admiral picks the change up at once.
        /// </summary>
        public Action<ChatConnection>? OnChanged { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ISecretStore _Secrets;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="secrets">Vault.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ChatConnectionService(DatabaseDriver database, ISecretStore secrets)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Secrets = secrets ?? throw new ArgumentNullException(nameof(secrets));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Add a connection.
        /// </summary>
        /// <param name="caller">A signed-in admin of the tenant.</param>
        /// <param name="request">Name, provider and credentials.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The connection, without its credentials.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a value is missing or wrong.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not.</exception>
        /// <exception cref="DuplicateEntityException">Thrown when the name is taken.</exception>
        public async Task<ChatConnection> CreateAsync(AuthContext caller, ChatConnectionRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            string tenantId = ChatAdmin.RequireAdmin(caller, ChatAdmin.ConnectAct);
            if (request.Provider == null) throw new ArgumentException("Provider is required: Slack or Teams.", nameof(request));
            if (await _Database.ChatConnections.CountAsync(tenantId, token).ConfigureAwait(false) >= MaxConnections) throw new ArgumentException("The tenant has " + MaxConnections + " chat connections, the most it may have. Delete one first.", nameof(request));
            ChatConnection connection = new ChatConnection
            {
                TenantId = tenantId,
                Provider = request.Provider.Value,
                Delivery = request.Provider.Value == ChatProviderEnum.Slack ? ChatDeliveryEnum.Socket : ChatDeliveryEnum.Https,
                CreatedByUserId = caller.UserId
            };
            Apply(connection, request);
            if (connection.Provider == ChatProviderEnum.Slack && (Blank(request.BotToken) == null || Blank(request.AppToken) == null))
                throw new ArgumentException("Slack needs BotToken (xoxb-), from the page OAuth & Permissions of the Slack app, and AppToken (xapp-) with connections:write, from its page Basic Information.", nameof(request));
            if (connection.Provider == ChatProviderEnum.Teams && Blank(request.ClientSecret) == null)
                throw new ArgumentException("Teams needs ClientSecret, from the page Certificates & secrets of the app registration.", nameof(request));
            // The name is checked before the vault is written, and the unique index decides a race.
            if (await _Database.ChatConnections.ReadByNameAsync(tenantId, connection.Name, token).ConfigureAwait(false) != null) throw new ArgumentException("The tenant has a chat connection named " + connection.Name + ".", nameof(request));

            try
            {
                await StoreSecretsAsync(connection, request, caller.UserId, token).ConfigureAwait(false);
                await _Database.ChatConnections.CreateAsync(connection, token).ConfigureAwait(false);
            }
            catch
            {
                await DeleteSecretsAsync(connection).ConfigureAwait(false);
                throw;
            }

            await ChatAdmin.AuditAsync(_Database, caller, tenantId, "add_chat_connection", connection.Id, "Connected " + connection.Provider + " as " + connection.Name + ".", token).ConfigureAwait(false);
            return await ChangedAsync(connection.Id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Change a connection. A field left out is kept, and a new credential replaces the stored one.
        /// </summary>
        /// <param name="caller">A signed-in admin of the tenant.</param>
        /// <param name="id">Connection (chc_ prefix).</param>
        /// <param name="request">What changes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The connection, without its credentials.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a value is wrong.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the tenant has no such connection.</exception>
        public async Task<ChatConnection> UpdateAsync(AuthContext caller, string? id, ChatConnectionRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            ChatAdmin.RequireAdmin(caller, ChatAdmin.ConnectAct);
            ChatConnection connection = await ReadAsync(caller, id, token).ConfigureAwait(false);
            if (request.Provider != null && request.Provider.Value != connection.Provider) throw new ArgumentException("The provider of a connection does not change. Add another connection.", nameof(request));
            Apply(connection, request);
            await StoreSecretsAsync(connection, request, caller.UserId, token).ConfigureAwait(false);
            connection.State = connection.Enabled ? ChatConnectionStateEnum.Connecting : ChatConnectionStateEnum.Off;
            connection.LastError = null;
            connection.LastErrorCode = null;
            await _Database.ChatConnections.UpdateAsync(connection, token).ConfigureAwait(false);
            await ChatAdmin.AuditAsync(_Database, caller, connection.TenantId, "update_chat_connection", connection.Id, "Changed the chat connection " + connection.Name + ".", token).ConfigureAwait(false);
            return await ChangedAsync(connection.Id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Delete a connection with its credentials, channel links, linked accounts and history. Conversations stay.
        /// </summary>
        /// <param name="caller">A signed-in admin of the tenant.</param>
        /// <param name="id">Connection (chc_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller may not.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the tenant has no such connection.</exception>
        public async Task DeleteAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ChatAdmin.RequireAdmin(caller, ChatAdmin.ConnectAct);
            ChatConnection connection = await ReadAsync(caller, id, token).ConfigureAwait(false);
            await _Database.ChatConnections.DeleteAsync(connection.TenantId, connection.Id, token).ConfigureAwait(false);
            await DeleteSecretsAsync(connection).ConfigureAwait(false);
            await ChatAdmin.AuditAsync(_Database, caller, connection.TenantId, "delete_chat_connection", connection.Id, "Deleted the chat connection " + connection.Name + ".", token).ConfigureAwait(false);
            connection.Enabled = false;
            connection.State = ChatConnectionStateEnum.Off;
            OnChanged?.Invoke(connection);
        }

        /// <summary>
        /// Read a connection of the caller's tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Connection (chc_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The connection, without its credentials.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the tenant has no such connection.</exception>
        public async Task<ChatConnection> ReadAsync(AuthContext caller, string? id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            string tenantId = ChatAdmin.TenantOf(caller);
            ChatConnection? connection = String.IsNullOrWhiteSpace(id) ? null : await _Database.ChatConnections.ReadAsync(id.Trim(), token).ConfigureAwait(false);
            if (connection == null || connection.TenantId != tenantId) connection = String.IsNullOrWhiteSpace(id) ? null : await _Database.ChatConnections.ReadByNameAsync(tenantId, id.Trim(), token).ConfigureAwait(false);
            if (connection == null) throw new KeyNotFoundException("Chat connection not found: " + id + ".");
            await DescribeAsync(_Database, connection, token).ConfigureAwait(false);
            return connection;
        }

        /// <summary>
        /// One page of the connections of the caller's tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">Paging and filter.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<EnumerationResult<ChatConnection>> EnumerateAsync(AuthContext caller, ChatConnectionEnumerateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            return await EnumerateAsync(_Database, request, ChatAdmin.TenantOf(caller), request.Provider, token).ConfigureAwait(false);
        }

        /// <summary>
        /// One page of the connections of a tenant.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="query">Paging.</param>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="provider">Provider, or null for both.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the database or the query is null.</exception>
        public static async Task<EnumerationResult<ChatConnection>> EnumerateAsync(DatabaseDriver database, EnumerationQuery query, string tenantId, ChatProviderEnum? provider, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(query);
            EnumerationResult<ChatConnection> page = await database.ChatConnections.EnumerateAsync(query, tenantId, provider, token).ConfigureAwait(false);
            foreach (ChatConnection connection in page.Objects) await DescribeAsync(database, connection, token).ConfigureAwait(false);
            return page;
        }

        /// <summary>
        /// Open the credentials of a connection, to connect it. They are for the connector alone.
        /// </summary>
        /// <param name="connection">Connection.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What a connector is made from.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the connection is null.</exception>
        /// <exception cref="ChatConnectorException">Thrown when the vault does not hold them.</exception>
        internal async Task<ChatConnectorContext> OpenAsync(ChatConnection connection, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(connection);
            string? secret = connection.SecretId == null ? null : await _Secrets.UseAsync(connection.TenantId, connection.SecretId, token).ConfigureAwait(false);
            string? app = connection.AppSecretId == null ? null : await _Secrets.UseAsync(connection.TenantId, connection.AppSecretId, token).ConfigureAwait(false);
            if (String.IsNullOrEmpty(secret) || (connection.Provider == ChatProviderEnum.Slack && String.IsNullOrEmpty(app)))
                throw new ChatConnectorException("no_credentials", "The vault does not hold the credentials of this connection, or they cannot be opened. Enter them again.", true);
            return new ChatConnectorContext { Connection = connection, Secret = secret, AppSecret = app ?? String.Empty, ServiceUrl = cancel => ReadServiceUrlAsync(connection.Id, cancel) };
        }

        #endregion

        #region Private-Methods

        // The date is the vault's, so that one place knows when a secret ends.
        private static async Task DescribeAsync(DatabaseDriver database, ChatConnection connection, CancellationToken token)
        {
            if (connection.SecretId != null && connection.Provider == ChatProviderEnum.Teams) connection.SecretExpiresUtc = (await database.VaultSecrets.ReadAsync(connection.TenantId, connection.SecretId, token).ConfigureAwait(false))?.ExpiresUtc;
        }

        private async Task<string?> ReadServiceUrlAsync(string id, CancellationToken token)
        {
            return (await _Database.ChatConnections.ReadAsync(id, token).ConfigureAwait(false))?.ServiceUrl;
        }

        private static void Apply(ChatConnection connection, ChatConnectionRequest request)
        {
            if (request.Name != null) connection.Name = request.Name.Trim();
            if (connection.Name.Length == 0 || connection.Name.Length > MaxNameLength) throw new ArgumentException("Name is required, at most " + MaxNameLength + " characters.", nameof(request));
            if (request.Enabled != null) connection.Enabled = request.Enabled.Value;
            if (!connection.Enabled) connection.State = ChatConnectionStateEnum.Off;
            if (request.Delivery != null) connection.Delivery = request.Delivery.Value;
            bool slack = connection.Provider == ChatProviderEnum.Slack;
            if (slack && request.SecretExpiresUtc != null) throw new ArgumentException("SecretExpiresUtc is for Teams. The tokens of Slack do not run out.", nameof(request));
            if (request.SecretExpiresUtc != null && request.SecretExpiresUtc.Value.ToUniversalTime() <= DateTime.UtcNow) throw new ArgumentException("SecretExpiresUtc is in the past. Create a new client secret and enter its value and its date.", nameof(request));
            if (slack && connection.Delivery != ChatDeliveryEnum.Socket) throw new ArgumentException("Slack connects over a socket that the Admiral opens. Leave Delivery out.", nameof(request));
            if (slack && Blank(request.ClientSecret) != null) throw new ArgumentException("ClientSecret is for Teams. Slack takes BotToken and AppToken.", nameof(request));
            if (!slack && (Blank(request.BotToken) != null || Blank(request.AppToken) != null)) throw new ArgumentException("BotToken and AppToken are for Slack. Teams takes ClientSecret.", nameof(request));
            if (slack)
            {
                CheckToken(request.BotToken, "xoxb-", "BotToken");
                CheckToken(request.AppToken, "xapp-", "AppToken");
                if (Blank(request.BotToken) != null)
                {
                    // Another token may be of another workspace: it is learned again on connecting.
                    connection.WorkspaceId = null;
                    connection.AppId = null;
                }

                return;
            }

            if (request.WorkspaceId != null) connection.WorkspaceId = request.WorkspaceId.Trim();
            if (request.AppId != null) connection.AppId = request.AppId.Trim();
            if (!Guid.TryParseExact(connection.WorkspaceId, "D", out Guid _)) throw new ArgumentException("WorkspaceId is required for Teams: the directory (tenant) id of the app registration, for example 00000000-0000-0000-0000-000000000000.", nameof(request));
            if (!Guid.TryParseExact(connection.AppId, "D", out Guid _)) throw new ArgumentException("AppId is required for Teams: the application (client) id of the app registration, for example 00000000-0000-0000-0000-000000000000.", nameof(request));
        }

        private static void CheckToken(string? value, string prefix, string field)
        {
            string? given = Blank(value);
            if (given != null && !given.StartsWith(prefix, StringComparison.Ordinal)) throw new ArgumentException(field + " starts with " + prefix + ". The value given does not, so it is another kind of token.", field);
        }

        private async Task StoreSecretsAsync(ChatConnection connection, ChatConnectionRequest request, string? userId, CancellationToken token)
        {
            string? main = Blank(connection.Provider == ChatProviderEnum.Slack ? request.BotToken : request.ClientSecret);
            if (main != null) connection.SecretId = await StoreAsync(connection, connection.SecretId, "", main, userId, token).ConfigureAwait(false);
            if (request.SecretExpiresUtc != null && connection.SecretId != null)
            {
                Secret? secret = await _Secrets.ReadAsync(connection.TenantId, connection.SecretId, token).ConfigureAwait(false);
                if (secret != null) await _Secrets.UpdateAsync(secret, new SecretChange { ExpiresUtc = request.SecretExpiresUtc.Value.ToUniversalTime() }, userId, token).ConfigureAwait(false);
            }

            string? app = connection.Provider == ChatProviderEnum.Slack ? Blank(request.AppToken) : null;
            if (app != null) connection.AppSecretId = await StoreAsync(connection, connection.AppSecretId, ".app", app, userId, token).ConfigureAwait(false);
        }

        private async Task<string> StoreAsync(ChatConnection connection, string? secretId, string suffix, string value, string? userId, CancellationToken token)
        {
            Secret? existing = secretId == null ? null : await _Secrets.ReadAsync(connection.TenantId, secretId, token).ConfigureAwait(false);
            if (existing != null) return (await _Secrets.UpdateAsync(existing, null, null, value, userId, token).ConfigureAwait(false)).Id;
            return (await _Secrets.CreateAsync(connection.TenantId, "chat." + connection.Id + suffix, SecretKindEnum.Token, value, "Credential of the chat connection " + connection.Name, userId, token).ConfigureAwait(false)).Id;
        }

        private async Task DeleteSecretsAsync(ChatConnection connection)
        {
            if (connection.SecretId != null) await _Secrets.DeleteAsync(connection.TenantId, connection.SecretId, CancellationToken.None).ConfigureAwait(false);
            if (connection.AppSecretId != null) await _Secrets.DeleteAsync(connection.TenantId, connection.AppSecretId, CancellationToken.None).ConfigureAwait(false);
        }

        private async Task<ChatConnection> ChangedAsync(string id, CancellationToken token)
        {
            ChatConnection stored = (await _Database.ChatConnections.ReadAsync(id, token).ConfigureAwait(false))!;
            await DescribeAsync(_Database, stored, token).ConfigureAwait(false);
            OnChanged?.Invoke(stored);
            return stored;
        }

        private static string? Blank(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        #endregion
    }
}
