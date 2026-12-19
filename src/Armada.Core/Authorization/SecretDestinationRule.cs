namespace Armada.Core.Authorization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// The one rule on who chooses where a secret goes (O-21). Whoever names a secret in a notification endpoint, a tool server,
    /// a registry or a workflow profile, or changes the address or the command of one that has a secret, decides who receives the
    /// value. That is a signed-in person with an elevation, at the Admiral itself, whose account nobody outside the tenant just
    /// changed. Taking a secret away, and every other change of the record, stays with the role.
    /// </summary>
    public static class SecretDestinationRule
    {
        #region Public-Members

        /// <summary>
        /// The act, as the end of "Only a signed-in person may ...".
        /// </summary>
        public const string Act = "choose where a secret is sent";

        /// <summary>
        /// The rule in a sentence, for the description of each route it holds.
        /// </summary>
        public const string Note = " Naming a secret, or changing the address or a command of a record that has one, takes a signed-in person with an elevation: a token is refused (403 PersonOnly, ElevationRequired or AccountHeld).";

        #endregion

        #region Private-Members

        private static readonly HashSet<string> _Creates = new HashSet<string>(StringComparer.Ordinal) { "create_notification_endpoint", "register_tool_server", "add_registry", "create_workflow_profile" };
        private static readonly HashSet<string> _Updates = new HashSet<string>(StringComparer.Ordinal) { "update_notification_endpoint", "update_tool_server", "update_registry", "update_workflow_profile" };
        private static readonly JsonSerializerOptions _Json = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, Converters = { new JsonStringEnumConverter() } };

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a change decides where a secret goes: it names one the record did not have, or moves one it keeps.
        /// </summary>
        /// <param name="before">The stored record, or null for a new one.</param>
        /// <param name="after">The record as it would be stored.</param>
        /// <returns>True when it does.</returns>
        /// <exception cref="ArgumentNullException">Thrown when after is null.</exception>
        public static bool Applies(SecretDestination? before, SecretDestination after)
        {
            ArgumentNullException.ThrowIfNull(after);
            if (after.Secrets.Count == 0) return false;
            if (before == null || after.Secrets.Except(before.Secrets, StringComparer.Ordinal).Any()) return true;
            return !after.Address.SequenceEqual(before.Address, StringComparer.Ordinal);
        }

        /// <summary>
        /// Refuse a change that decides where a secret goes, unless the caller may make it. Call it before anything is stored.
        /// </summary>
        /// <param name="database">Database, which holds the accounts that are held back.</param>
        /// <param name="caller">Caller.</param>
        /// <param name="before">The stored record, or null for a new one.</param>
        /// <param name="after">The record as it would be stored.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the database, the caller or after is null.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the caller is refused, with the code of the refusal.</exception>
        public static async Task RequireAsync(DatabaseDriver database, AuthContext caller, SecretDestination? before, SecretDestination after, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(caller);
            if (!Applies(before, after)) return;
            await RequireElevatedPersonAsync(database, caller, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Refuse the approval of a proposal that names a secret, or changes a record that has one, before the proposal is used
        /// up. The person is then asked for their password and approves again. Arguments that cannot be read count as naming one.
        /// </summary>
        /// <param name="database">Database, which holds the record that changes.</param>
        /// <param name="caller">Who approves.</param>
        /// <param name="proposal">Proposal.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The refusal, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the database, the caller or the proposal is null.</exception>
        public static async Task<ActRefusal?> CheckApprovalAsync(DatabaseDriver database, AuthContext caller, Proposal proposal, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(proposal);
            bool update = _Updates.Contains(proposal.ToolName);
            if (!update && !_Creates.Contains(proposal.ToolName)) return null;
            SecretDestinationArguments? named = Read(proposal.ArgumentsText);
            if (named != null && !named.NamesSecret && !(update && await HasSecretAsync(database, proposal.TenantId ?? Constants.DefaultTenantId, named, token).ConfigureAwait(false))) return null;
            try
            {
                await RequireElevatedPersonAsync(database, caller, token).ConfigureAwait(false);
                return null;
            }
            catch (PersonOnlyException ex)
            {
                return new ActRefusal(ex.Code, ex.Message);
            }
        }

        /// <summary>
        /// Where a stored or changed workflow profile sends its secrets, those granted to it included.
        /// </summary>
        /// <param name="database">Database, which holds the grants.</param>
        /// <param name="profile">Profile.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The destination.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the database or the profile is null.</exception>
        public static async Task<SecretDestination> ReadAsync(DatabaseDriver database, WorkflowProfile profile, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentNullException.ThrowIfNull(profile);
            List<SecretGrant> grants = await database.SecretGrants.ListByWorkflowProfileAsync(profile.TenantId ?? Constants.DefaultTenantId, profile.Id, token).ConfigureAwait(false);
            DateTime now = DateTime.UtcNow;
            return SecretDestination.Of(profile, grants.Where(g => g.RevokedUtc == null && (g.ExpiresUtc == null || g.ExpiresUtc > now)).Select(g => g.SecretId));
        }

        #endregion

        #region Private-Methods

        private static async Task RequireElevatedPersonAsync(DatabaseDriver database, AuthContext caller, CancellationToken token)
        {
            if (caller.IsRelayed) throw new PersonOnlyException("You cannot " + Act + " through the remote-access Proxy. Open the Admiral directly to do this.");
            PersonProof.Require(caller, Act, true);
            ActRefusal? held = await AccountChangeService.ReadHoldAsync(database, caller, DateTime.UtcNow, token).ConfigureAwait(false);
            if (held != null) throw new PersonOnlyException(held.Message, held.Code);
        }

        private static async Task<bool> HasSecretAsync(DatabaseDriver database, string tenantId, SecretDestinationArguments named, CancellationToken token)
        {
            SecretDestination? stored = null;
            if (!String.IsNullOrWhiteSpace(named.EndpointId))
            {
                NotificationEndpoint? endpoint = await database.NotificationEndpoints.ReadAsync(tenantId, named.EndpointId.Trim(), token).ConfigureAwait(false);
                if (endpoint != null) stored = SecretDestination.Of(endpoint);
            }
            else if (!String.IsNullOrWhiteSpace(named.ToolServerId))
            {
                string key = named.ToolServerId.Trim();
                ToolServer? server = await database.ToolServers.ReadAsync(tenantId, key, token).ConfigureAwait(false) ?? await database.ToolServers.ReadByNameAsync(tenantId, key, token).ConfigureAwait(false);
                if (server != null) stored = SecretDestination.Of(server);
            }
            else if (!String.IsNullOrWhiteSpace(named.RegistryId))
            {
                PackageRegistry? registry = await database.Registries.ReadAsync(tenantId, named.RegistryId.Trim(), token).ConfigureAwait(false);
                if (registry != null) stored = SecretDestination.Of(registry);
            }
            else if (!String.IsNullOrWhiteSpace(named.Id))
            {
                WorkflowProfile? profile = await database.WorkflowProfiles.ReadAsync(named.Id.Trim(), new WorkflowProfileQuery { TenantId = tenantId }, token).ConfigureAwait(false);
                if (profile != null) stored = await ReadAsync(database, profile, token).ConfigureAwait(false);
            }

            return stored?.Secrets.Count > 0;
        }

        private static SecretDestinationArguments? Read(string? arguments)
        {
            if (String.IsNullOrWhiteSpace(arguments)) return null;
            try
            {
                return JsonSerializer.Deserialize<SecretDestinationArguments>(arguments, _Json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        #endregion
    }
}
