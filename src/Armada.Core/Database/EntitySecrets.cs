namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;

    /// <summary>
    /// Keeps the key of a model endpoint and the GitHub token of a vessel in the vault (AG-8.3), for both providers. A write
    /// stores the value first and names the secret on the record after, so a write that is interrupted in between loses
    /// nothing: the next one finds the secret by its name. Stateless and thread safe.
    /// </summary>
    internal static class EntitySecrets
    {
        /// <summary>
        /// Store an endpoint's key when it changed, and name its secret on the endpoint.
        /// </summary>
        internal static async Task StoreKeyAsync(DatabaseDriver database, ModelEndpoint endpoint, CancellationToken token)
        {
            if (String.IsNullOrWhiteSpace(endpoint.ApiKey))
            {
                // A key that did not open stays: only an endpoint that names no secret has none.
                endpoint.ApiKeySecretId = await OwnAsync(database, EntitySecretColumn.ModelEndpointKey, endpoint.TenantId, endpoint.Id, endpoint.ApiKeySecretId, token).ConfigureAwait(false);
                if (endpoint.ApiKeySecretId == null) await ForgetAsync(database, EntitySecretColumn.ModelEndpointKey, endpoint.TenantId, endpoint.Id, token).ConfigureAwait(false);
                return;
            }

            if (endpoint.ApiKeySecretId != null && String.Equals(endpoint.ApiKey, endpoint.StoredApiKey, StringComparison.Ordinal)) return;
            endpoint.ApiKeySecretId = await StoreAsync(database, EntitySecretColumn.ModelEndpointKey, endpoint.TenantId, endpoint.Id, endpoint.ApiKey, token).ConfigureAwait(false);
            endpoint.StoredApiKey = endpoint.ApiKey;
        }

        /// <summary>
        /// Fill in the key of an endpoint that was read. A key that cannot be opened is left out, and the endpoint still says it has one.
        /// </summary>
        internal static async Task FillKeyAsync(DatabaseDriver database, ModelEndpoint? endpoint, CancellationToken token)
        {
            if (endpoint?.ApiKeySecretId == null) return;
            string? value = await OpenAsync(database, EntitySecretColumn.ModelEndpointKey, endpoint.TenantId, endpoint.Id, endpoint.ApiKeySecretId, token).ConfigureAwait(false);
            if (value == null) return;
            endpoint.ApiKey = value;
            endpoint.StoredApiKey = value;
        }

        /// <summary>
        /// Fill in the keys of endpoints that were read.
        /// </summary>
        internal static async Task FillKeysAsync(DatabaseDriver database, List<ModelEndpoint> endpoints, CancellationToken token)
        {
            foreach (ModelEndpoint endpoint in endpoints) await FillKeyAsync(database, endpoint, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Store a vessel's token when the caller gave one, and name its secret on the vessel.
        /// </summary>
        internal static async Task StoreTokenAsync(DatabaseDriver database, Vessel vessel, CancellationToken token)
        {
            if (!String.IsNullOrWhiteSpace(vessel.GitHubTokenOverride))
            {
                vessel.GitHubTokenSecretId = await StoreAsync(database, EntitySecretColumn.VesselToken, vessel.TenantId, vessel.Id, vessel.GitHubTokenOverride, token).ConfigureAwait(false);
                return;
            }

            vessel.GitHubTokenSecretId = await OwnAsync(database, EntitySecretColumn.VesselToken, vessel.TenantId, vessel.Id, vessel.GitHubTokenSecretId, token).ConfigureAwait(false);
            if (vessel.GitHubTokenSecretId == null) await ForgetAsync(database, EntitySecretColumn.VesselToken, vessel.TenantId, vessel.Id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The GitHub token of a vessel, or null when it has none that opens.
        /// </summary>
        internal static async Task<string?> ReadTokenAsync(DatabaseDriver database, Vessel vessel, CancellationToken token)
        {
            if (!String.IsNullOrWhiteSpace(vessel.GitHubTokenOverride)) return vessel.GitHubTokenOverride.Trim();
            string? value = vessel.GitHubTokenSecretId == null ? null : await OpenAsync(database, EntitySecretColumn.VesselToken, vessel.TenantId, vessel.Id, vessel.GitHubTokenSecretId, token).ConfigureAwait(false);
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Delete the secret of a record that was deleted.
        /// </summary>
        internal static async Task ForgetDeletedAsync(DatabaseDriver database, string? secretId, bool recordExists, CancellationToken token)
        {
            if (secretId == null || recordExists) return;
            Secret? secret = await database.VaultSecrets.ReadByIdAsync(secretId, token).ConfigureAwait(false);
            if (secret != null) await database.VaultSecrets.DeleteAsync(secret.TenantId, secret.Id, token).ConfigureAwait(false);
        }

        // Deletes the secret a record had, after its value was taken away.
        private static async Task ForgetAsync(DatabaseDriver database, EntitySecretColumn column, string? tenantId, string recordId, CancellationToken token)
        {
            string tenant = String.IsNullOrEmpty(tenantId) ? Constants.DefaultTenantId : tenantId;
            Secret? secret = await database.VaultSecrets.ReadByNameAsync(tenant, column.SecretName(recordId), token).ConfigureAwait(false);
            if (secret != null) await database.VaultSecrets.DeleteAsync(tenant, secret.Id, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The record a secret belongs to, for a person ("API key of model endpoint Name"), or null when it belongs to none.
        /// </summary>
        internal static async Task<string?> FindOwnerAsync(DatabaseDriver database, Secret secret, CancellationToken token)
        {
            string? endpointId = EntitySecretColumn.ModelEndpointKey.RecordOf(secret.Name);
            ModelEndpoint? endpoint = endpointId == null ? null : await database.ModelEndpoints.ReadAsync(endpointId, token).ConfigureAwait(false);
            if (endpoint?.ApiKeySecretId == secret.Id) return EntitySecretColumn.ModelEndpointKey.Describe(endpoint.Name);
            string? vesselId = EntitySecretColumn.VesselToken.RecordOf(secret.Name);
            Vessel? vessel = vesselId == null ? null : await database.Vessels.ReadAsync(vesselId, token).ConfigureAwait(false);
            return vessel?.GitHubTokenSecretId == secret.Id ? EntitySecretColumn.VesselToken.Describe(vessel.Name) : null;
        }

        private static async Task<string> StoreAsync(DatabaseDriver database, EntitySecretColumn column, string? tenantId, string recordId, string value, CancellationToken token)
        {
            if (database.Secrets == null) throw new MasterKeyUnavailableException("The " + column.Describe(recordId) + " cannot be stored: this process has no master key.");
            SecretStore store = new SecretStore(database, database.Secrets);
            string tenant = String.IsNullOrEmpty(tenantId) ? Constants.DefaultTenantId : tenantId;
            Secret? secret = await store.ReadAsync(tenant, column.SecretName(recordId), token).ConfigureAwait(false);
            if (secret == null)
                return (await store.CreateAsync(tenant, column.SecretName(recordId), SecretKindEnum.Token, value, column.Describe(recordId), null, token).ConfigureAwait(false)).Id;
            if (!String.Equals(await store.ReadValueAsync(secret, token).ConfigureAwait(false), value, StringComparison.Ordinal))
                await store.UpdateAsync(secret, null, null, value, null, token).ConfigureAwait(false);
            return secret.Id;
        }

        /// <summary>
        /// Whether a name is one that Armada gives to the secret of a record. Who could take such a name for another secret
        /// would have Armada send that secret to the address of the record.
        /// </summary>
        /// <param name="name">Name, or null.</param>
        /// <returns>True for the name of a record's own secret.</returns>
        internal static bool IsRecordName(string? name)
        {
            return name != null && EntitySecretColumn.All.Any(column => column.RecordOf(name.Trim()) != null);
        }

        // A request can name any secret on a record. Only the one that Armada stored for this record counts: anything else would
        // send a secret of the tenant, or of another tenant, to an address that the record names.
        private static bool IsOwn(Secret secret, EntitySecretColumn column, string? tenantId, string recordId)
        {
            string tenant = String.IsNullOrEmpty(tenantId) ? Constants.DefaultTenantId : tenantId;
            return String.Equals(secret.TenantId, tenant, StringComparison.Ordinal) && String.Equals(secret.Name, column.SecretName(recordId), StringComparison.Ordinal);
        }

        // The id when it is the record's own secret, otherwise the id of the record's own secret if it has one.
        private static async Task<string?> OwnAsync(DatabaseDriver database, EntitySecretColumn column, string? tenantId, string recordId, string? secretId, CancellationToken token)
        {
            if (secretId == null) return null;
            Secret? named = await database.VaultSecrets.ReadByIdAsync(secretId, token).ConfigureAwait(false);
            if (named != null && IsOwn(named, column, tenantId, recordId)) return secretId;
            string tenant = String.IsNullOrEmpty(tenantId) ? Constants.DefaultTenantId : tenantId;
            return (await database.VaultSecrets.ReadByNameAsync(tenant, column.SecretName(recordId), token).ConfigureAwait(false))?.Id;
        }

        private static async Task<string?> OpenAsync(DatabaseDriver database, EntitySecretColumn column, string? tenantId, string recordId, string secretId, CancellationToken token)
        {
            if (database.Secrets == null) return null;
            Secret? secret = await database.VaultSecrets.ReadByIdAsync(secretId, token).ConfigureAwait(false);
            if (secret == null || !IsOwn(secret, column, tenantId, recordId)) return null;
            try
            {
                return await new SecretStore(database, database.Secrets).ReadValueAsync(secret, token).ConfigureAwait(false);
            }
            catch (MasterKeyUnavailableException)
            {
                return null;
            }
        }
    }
}
