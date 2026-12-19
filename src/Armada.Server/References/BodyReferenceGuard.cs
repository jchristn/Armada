namespace Armada.Server.References
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Database;
    using Armada.Core.Models;

    /// <summary>
    /// Refuses a write that names a record the caller may not see, with the answer for one that does not exist. It runs for every
    /// REST request before the route, and so for every WebSocket command, which the Admiral sends through the same pipeline, and for
    /// the arguments of MCP tools. A
    /// global administrator names any record, as before. Thread safe.
    /// </summary>
    internal sealed class BodyReferenceGuard
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ReferenceVisibility _Visibility;
        private readonly JsonSerializerOptions _Options;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="options">Options to write a stored record with.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        internal BodyReferenceGuard(DatabaseDriver database, JsonSerializerOptions options)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Options = options ?? throw new ArgumentNullException(nameof(options));
            _Visibility = new ReferenceVisibility(database);
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// The first record of a body that the caller may not name.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="method">HTTP method in upper case.</param>
        /// <param name="template">Template of the route the request reaches.</param>
        /// <param name="path">Path of the request, for the record a PUT changes.</param>
        /// <param name="body">Reads the body; called only for a route that names records.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The reference, or null when the request may go on.</returns>
        /// <exception cref="ArgumentNullException">The caller, the template or the body is missing.</exception>
        internal async Task<NamedReference?> FindRefusedAsync(AuthContext caller, string method, string template, string? path, Func<string?> body, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(template);
            ArgumentNullException.ThrowIfNull(body);
            return await FindAsync(caller, BodyReferenceCatalog.Find(method, template), body, method == "PUT" ? () => StoredAsync(caller, template, path, token) : null, token).ConfigureAwait(false);
        }

        /// <summary>
        /// The first record in the arguments of an MCP tool that the caller may not name.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="tool">Tool name.</param>
        /// <param name="arguments">Arguments as JSON, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The reference, or null when the call may go on.</returns>
        /// <exception cref="ArgumentNullException">The caller or the tool is missing.</exception>
        internal Task<NamedReference?> FindRefusedAsync(AuthContext caller, string tool, string? arguments, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(tool);
            return FindAsync(caller, BodyReferenceCatalog.FindTool(tool), () => arguments, null, token);
        }

        #endregion

        #region Private-Methods

        private async Task<NamedReference?> FindAsync(AuthContext caller, IReadOnlyDictionary<string, ReferenceKindEnum>? fields, Func<string?> body, Func<Task<string>>? read, CancellationToken token)
        {
            if (fields == null || !caller.IsAuthenticated || caller.IsAdmin || String.IsNullOrEmpty(caller.TenantId)) return null;
            string? stored = null;
            foreach (NamedReference named in BodyReferenceReader.Read(body(), fields))
            {
                // Some routes take an employee's name in the same field; the route looks that up in the tenant.
                if (named.Kind == ReferenceKindEnum.Employee && !named.Id.StartsWith(Constants.EmployeeIdPrefix, StringComparison.Ordinal)) continue;
                if (await _Visibility.MayNameAsync(caller, named.Kind, named.Id.Trim(), token).ConfigureAwait(false)) continue;

                // A client sends a record back as it read it, and a record it names may be gone by then.
                stored ??= read == null ? String.Empty : await read().ConfigureAwait(false);
                if (!stored.Contains("\"" + named.Id + "\"", StringComparison.Ordinal)) return named;
            }

            return null;
        }

        private async Task<string> StoredAsync(AuthContext caller, string template, string? path, CancellationToken token)
        {
            string tenant = caller.TenantId!;
            string id = Uri.UnescapeDataString((path ?? String.Empty).TrimEnd('/').Split('/')[^1]);
            object? record = null;
            string? owner = tenant;
            switch (template)
            {
                case "/api/v1/captains/{id}": record = await _Database.Captains.ReadAsync(tenant, id, token).ConfigureAwait(false); break;
                case "/api/v1/conversations/{id}": record = await _Database.Conversations.ReadAsync(tenant, caller.UserId!, id, token).ConfigureAwait(false); break;
                case "/api/v1/fleets/{id}": record = await _Database.Fleets.ReadAsync(tenant, id, token).ConfigureAwait(false); break;
                case "/api/v1/vessels/{id}": record = await _Database.Vessels.ReadAsync(tenant, id, token).ConfigureAwait(false); break;
                case "/api/v1/employee-templates/{id}": record = await _Database.EmployeeTemplates.ReadAsync(tenant, id, token).ConfigureAwait(false); break;
                case "/api/v1/memories/{id}": record = await _Database.Memories.ReadAsync(tenant, id, token).ConfigureAwait(false); break;
                case "/api/v1/objectives/{id}": record = await _Database.Objectives.ReadAsync(tenant, id, token).ConfigureAwait(false); break;
                case "/api/v1/standing-orders/{id}":
                    StandingOrder? order = await _Database.StandingOrders.ReadAsync(id, token).ConfigureAwait(false);
                    record = order;
                    owner = order?.TenantId;
                    break;
                case "/api/v1/incidents/{id}":
                    Incident? incident = await _Database.Incidents.ReadAsync(id, null, token).ConfigureAwait(false);
                    record = incident;
                    owner = incident?.TenantId;
                    break;
                case "/api/v1/pipelines/{name}": record = await _Database.Pipelines.ReadByNameAsync(tenant, id, token).ConfigureAwait(false); break;
                case "/api/v1/project-profiles/{id}":
                    ProjectProfile? profile = await _Database.ProjectProfiles.ReadAsync(id, null, token).ConfigureAwait(false);
                    record = profile;
                    owner = profile?.TenantId;
                    break;
            }

            return record == null || !String.Equals(owner, tenant, StringComparison.Ordinal) ? String.Empty : JsonSerializer.Serialize(record, record.GetType(), _Options);
        }

        #endregion
    }
}
