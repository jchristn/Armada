namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What a caller may see and close of the lineages. An administrator sees those of the tenant; anyone else sees the ones
    /// that run for them.
    /// </summary>
    public sealed class LineageService
    {
        #region Private-Members

        private const int _MaxListed = 100;
        private readonly DatabaseDriver _Database;
        private readonly LineageContext _Lineages;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="lineages">Lineage context.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public LineageService(DatabaseDriver database, LineageContext lineages)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Lineages = lineages ?? throw new ArgumentNullException(nameof(lineages));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// One page of the lineages the caller may see.
        /// </summary>
        /// <param name="caller">Who asks.</param>
        /// <param name="query">Paging.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller or the query is null.</exception>
        public Task<EnumerationResult<Lineage>> EnumerateAsync(AuthContext caller, EnumerationQuery query, LineageCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            return _Database.Lineages.EnumeratePageAsync(query, ScopedEnumerationFilter.ForScopedEntity(caller), criteria, token);
        }

        /// <summary>
        /// One lineage with its work, the totals of its root, the freeze that holds it and the guards that tripped.
        /// </summary>
        /// <param name="caller">Who asks.</param>
        /// <param name="id">Lineage ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The lineage.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="KeyNotFoundException">No such lineage, or the caller may not see it.</exception>
        public async Task<LineageDetail> ReadAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            Lineage lineage = await ReadVisibleAsync(caller, id, token).ConfigureAwait(false);
            EnumerationQuery page = new EnumerationQuery(_MaxListed);
            ScopedEnumerationFilter tenant = ScopedEnumerationFilter.ForTenant(lineage.TenantId);
            return new LineageDetail
            {
                Lineage = lineage,
                RootTotals = await _Database.Lineages.ReadTotalsAsync(lineage.RootLineageId, token).ConfigureAwait(false),
                Hold = await _Lineages.Gate.FindHoldAsync(lineage.TenantId ?? "", lineage.RootEmployeeId, lineage.Id, token).ConfigureAwait(false),
                Missions = await _Database.Lineages.EnumerateMissionsAsync(lineage.Id, _MaxListed, token).ConfigureAwait(false),
                Caused = (await _Database.Lineages.EnumeratePageAsync(page, tenant, new LineageCriteria { CausedByLineageId = lineage.Id }, token).ConfigureAwait(false)).Objects,
                GuardEvents = (await _Database.GuardEvents.EnumeratePageAsync(page, tenant, new GuardEventCriteria { RootLineageId = lineage.RootLineageId }, token).ConfigureAwait(false)).Objects
            };
        }

        /// <summary>
        /// Close a lineage whose work is finished.
        /// </summary>
        /// <param name="caller">Who closes it: a person it runs for, or an administrator.</param>
        /// <param name="id">Lineage ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The closed lineage.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="KeyNotFoundException">No such lineage, or the caller may not see it.</exception>
        /// <exception cref="PersonOnlyException">A run asks.</exception>
        /// <exception cref="InvalidOperationException">The lineage has unfinished work.</exception>
        public async Task<Lineage> CloseAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            Lineage lineage = await ReadVisibleAsync(caller, id, token).ConfigureAwait(false);
            if (caller.EmployeeId != null || caller.RunTokenId != null || caller.TurnId != null || caller.MissionId != null) throw new PersonOnlyException("Only a person closes a lineage.");
            return await _Lineages.CloseAsync(lineage, caller.UserId, token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private async Task<Lineage> ReadVisibleAsync(AuthContext caller, string id, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrEmpty(id)) throw new ArgumentNullException(nameof(id));
            Lineage? lineage = await _Database.Lineages.ReadAsync(id, token).ConfigureAwait(false);
            bool visible = lineage != null && (caller.IsAdmin || (lineage.TenantId == caller.TenantId && (caller.IsTenantAdmin || lineage.People.Any(p => p.UserId == caller.UserId))));
            return visible ? lineage! : throw new KeyNotFoundException("Lineage not found: " + id);
        }

        #endregion
    }
}
