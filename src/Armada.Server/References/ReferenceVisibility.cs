namespace Armada.Server.References
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// Whether a caller may name a record: it is in the caller's tenant, and a private pipeline, playbook, workflow profile or
    /// model endpoint is the caller's own. Thread safe.
    /// </summary>
    internal sealed class ReferenceVisibility
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <exception cref="ArgumentNullException">The database is missing.</exception>
        internal ReferenceVisibility(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// Look a record up.
        /// </summary>
        /// <param name="caller">A caller with a tenant.</param>
        /// <param name="kind">Kind of record.</param>
        /// <param name="id">Id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False for a record that does not exist and for one the caller may not see.</returns>
        /// <exception cref="ArgumentNullException">The caller or the id is missing.</exception>
        internal async Task<bool> MayNameAsync(AuthContext caller, ReferenceKindEnum kind, string id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(id);
            string tenant = caller.TenantId!;
            switch (kind)
            {
                case ReferenceKindEnum.Captain: return await _Database.Captains.ReadAsync(tenant, id, token).ConfigureAwait(false) != null;
                case ReferenceKindEnum.Deployment: return Same(caller, (await _Database.Deployments.ReadAsync(id, null, token).ConfigureAwait(false))?.TenantId);
                case ReferenceKindEnum.Dock: return await _Database.Docks.ReadAsync(tenant, id, token).ConfigureAwait(false) != null;
                case ReferenceKindEnum.Employee: return await _Database.Employees.ReadAsync(tenant, id, token).ConfigureAwait(false) != null;
                case ReferenceKindEnum.Environment: return Same(caller, (await _Database.Environments.ReadAsync(id, null, token).ConfigureAwait(false))?.TenantId);
                case ReferenceKindEnum.Fleet: return await _Database.Fleets.ReadAsync(tenant, id, token).ConfigureAwait(false) != null;
                case ReferenceKindEnum.Harbor: return await _Database.Harbors.ReadAsync(tenant, id, token).ConfigureAwait(false) != null;
                case ReferenceKindEnum.Incident: return Same(caller, (await _Database.Incidents.ReadAsync(id, null, token).ConfigureAwait(false))?.TenantId);
                case ReferenceKindEnum.Login: return await _Database.RuntimeLogins.ReadAsync(tenant, id, token).ConfigureAwait(false) != null;
                case ReferenceKindEnum.Mission: return await _Database.Missions.ReadAsync(tenant, id, token).ConfigureAwait(false) != null;
                case ReferenceKindEnum.Release: return Same(caller, (await _Database.Releases.ReadAsync(id, null, token).ConfigureAwait(false))?.TenantId);
                case ReferenceKindEnum.Vessel: return await _Database.Vessels.ReadAsync(tenant, id, token).ConfigureAwait(false) != null;
                case ReferenceKindEnum.Voyage: return await _Database.Voyages.ReadAsync(tenant, id, token).ConfigureAwait(false) != null;
                case ReferenceKindEnum.ModelEndpoint:
                    ModelEndpoint? endpoint = await _Database.ModelEndpoints.ReadAsync(tenant, id, token).ConfigureAwait(false);
                    return endpoint != null && ScopedVisibility.CanView(caller, endpoint.Scope, endpoint.TenantId, endpoint.UserId);
                case ReferenceKindEnum.ModelProfile:
                    // A profile without a tenant ships with the product or belongs to the whole server.
                    ModelProfile? measured = await _Database.ModelProfiles.ReadAsync(id, token).ConfigureAwait(false);
                    return measured != null && (measured.TenantId == null || Same(caller, measured.TenantId));
                case ReferenceKindEnum.Pipeline:
                    Pipeline? pipeline = await _Database.Pipelines.ReadAsync(id, token).ConfigureAwait(false);
                    return pipeline != null && ScopedVisibility.CanView(caller, pipeline.Scope, pipeline.TenantId, pipeline.UserId);
                case ReferenceKindEnum.Playbook:
                    Playbook? playbook = await _Database.Playbooks.ReadAsync(tenant, id, token).ConfigureAwait(false);
                    return playbook != null && ScopedVisibility.CanView(caller, playbook.Scope, playbook.TenantId, playbook.UserId);
                case ReferenceKindEnum.WorkflowProfile:
                    WorkflowProfile? profile = await _Database.WorkflowProfiles.ReadAsync(id, null, token).ConfigureAwait(false);
                    return profile != null && ScopedVisibility.CanView(caller, profile.OwnershipScope, profile.TenantId, profile.UserId);
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        private static bool Same(AuthContext caller, string? tenantId)
        {
            return tenantId != null && String.Equals(tenantId, caller.TenantId, StringComparison.Ordinal);
        }
    }
}
