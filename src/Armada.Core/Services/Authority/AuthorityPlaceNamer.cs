namespace Armada.Core.Services.Authority
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Gives the parts of an authority scope the display names of the records they point at, read in the tenant of the
    /// scope only. A record of another tenant, or one that is gone, keeps no name, and the client shows the id.
    /// Thread-safe (stateless apart from the database).
    /// </summary>
    public sealed class AuthorityPlaceNamer
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public AuthorityPlaceNamer(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Name each part of a scope.
        /// </summary>
        /// <param name="tenantId">Tenant the scope belongs to.</param>
        /// <param name="scopes">Scope rows.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One place part per row, in order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tenantId or scopes is null.</exception>
        public async Task<List<AuthorityPlace>> NameAsync(string tenantId, IEnumerable<AuthorityScope> scopes, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(tenantId);
            ArgumentNullException.ThrowIfNull(scopes);
            List<AuthorityPlace> places = new List<AuthorityPlace>();
            foreach (AuthorityScope scope in scopes)
            {
                string? name = scope.Value == AuthorityScope.Any || String.IsNullOrEmpty(scope.Value) ? null : await NameOfAsync(tenantId, scope, token).ConfigureAwait(false);
                places.Add(new AuthorityPlace { Kind = scope.Kind, Value = scope.Value, Name = String.IsNullOrWhiteSpace(name) ? null : name });
            }

            return places;
        }

        #endregion

        #region Private-Methods

        private async Task<string?> NameOfAsync(string tenantId, AuthorityScope scope, CancellationToken token)
        {
            string id = scope.Value;
            switch (scope.Kind)
            {
                case AuthorityScopeKindEnum.Fleet: return (await _Database.Fleets.ReadAsync(tenantId, id, token).ConfigureAwait(false))?.Name;
                case AuthorityScopeKindEnum.Vessel: return (await _Database.Vessels.ReadAsync(tenantId, id, token).ConfigureAwait(false))?.Name;
                case AuthorityScopeKindEnum.Captain: return (await _Database.Captains.ReadAsync(tenantId, id, token).ConfigureAwait(false))?.Name;
                case AuthorityScopeKindEnum.Login: return (await _Database.RuntimeLogins.ReadAsync(tenantId, id, token).ConfigureAwait(false))?.Name;
                case AuthorityScopeKindEnum.Subtree: return (await _Database.Employees.ReadAsync(tenantId, id, token).ConfigureAwait(false))?.Name;
                case AuthorityScopeKindEnum.Registry: return (await _Database.Registries.ReadAsync(tenantId, id, token).ConfigureAwait(false))?.Name;
                case AuthorityScopeKindEnum.Pipeline:
                    Pipeline? pipeline = await _Database.Pipelines.ReadAsync(id, token).ConfigureAwait(false);
                    return pipeline != null && (pipeline.TenantId == null || String.Equals(pipeline.TenantId, tenantId, StringComparison.Ordinal)) ? pipeline.Name : null;
                case AuthorityScopeKindEnum.Channel:
                    if (id.StartsWith(Constants.ChatLinkIdPrefix, StringComparison.Ordinal)) return (await _Database.ChatLinks.ReadAsync(tenantId, id, token).ConfigureAwait(false))?.ChannelName;
                    if (!id.StartsWith(Constants.ChatConnectionIdPrefix, StringComparison.Ordinal)) return null;
                    ChatConnection? connection = await _Database.ChatConnections.ReadAsync(id, token).ConfigureAwait(false);
                    return connection != null && String.Equals(connection.TenantId, tenantId, StringComparison.Ordinal) ? connection.Name : null;
                default: return null;
            }
        }

        #endregion
    }
}
