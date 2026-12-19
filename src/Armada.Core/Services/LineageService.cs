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
    /// that run for them, and those of an executive whose office they belong to.
    /// </summary>
    public sealed class LineageService
    {
        #region Public-Members

        /// <summary>
        /// Counts what a lineage took. Set at startup.
        /// </summary>
        public LineageRetrospectiveService? Retrospectives { get; set; } = null;

        #endregion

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
        /// One page of the lineages the caller may see. Filtered to the root employee of an executive whose office the caller belongs to, it
        /// holds that executive's lineages whoever they run for.
        /// </summary>
        /// <param name="caller">Who asks.</param>
        /// <param name="query">Paging.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the caller or the query is null.</exception>
        public async Task<EnumerationResult<Lineage>> EnumerateAsync(AuthContext caller, EnumerationQuery query, LineageCriteria? criteria = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            ScopedEnumerationFilter scope = ScopedEnumerationFilter.ForScopedEntity(caller);
            if (scope.RestrictToViewer && await FollowsExecutiveAsync(caller, caller.TenantId, criteria?.RootEmployeeId, token).ConfigureAwait(false))
                scope = ScopedEnumerationFilter.ForTenant(caller.TenantId);
            EnumerationResult<Lineage> page = await _Database.Lineages.EnumeratePageAsync(query, scope, criteria, token).ConfigureAwait(false);
            await _Database.Lineages.ReadTitlesAsync(page.Objects, token).ConfigureAwait(false);
            return page;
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
            LineageDetail detail = new LineageDetail
            {
                Lineage = lineage,
                RootTotals = await _Database.Lineages.ReadTotalsAsync(lineage.RootLineageId, token).ConfigureAwait(false),
                Hold = await _Lineages.Gate.FindHoldAsync(lineage.TenantId ?? "", lineage.RootEmployeeId, lineage.Id, token).ConfigureAwait(false),
                Missions = await _Database.Lineages.EnumerateMissionsAsync(lineage.Id, _MaxListed, token).ConfigureAwait(false),
                Caused = (await _Database.Lineages.EnumeratePageAsync(page, tenant, new LineageCriteria { CausedByLineageId = lineage.Id }, token).ConfigureAwait(false)).Objects,
                GuardEvents = (await _Database.GuardEvents.EnumeratePageAsync(page, tenant, new GuardEventCriteria { RootLineageId = lineage.RootLineageId }, token).ConfigureAwait(false)).Objects
            };
            await _Database.Lineages.ReadTitlesAsync(detail.Caused.Append(lineage).ToList(), token).ConfigureAwait(false);
            return detail;
        }

        /// <summary>
        /// A lineage the caller may see, without its work.
        /// </summary>
        /// <param name="caller">Who asks.</param>
        /// <param name="id">Lineage ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The lineage.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="KeyNotFoundException">No such lineage, or the caller may not see it.</exception>
        public Task<Lineage> FindAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            return ReadVisibleAsync(caller, id, token);
        }

        /// <summary>
        /// What a lineage took: stored when it closed, or counted now for an open one.
        /// </summary>
        /// <param name="caller">Who asks.</param>
        /// <param name="id">Lineage ID.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The retrospective.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="KeyNotFoundException">No such lineage, or the caller may not see it.</exception>
        /// <exception cref="InvalidOperationException">This service was started without retrospectives.</exception>
        public async Task<LineageRetrospective> ReadRetrospectiveAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            Lineage lineage = await ReadVisibleAsync(caller, id, token).ConfigureAwait(false);
            if (Retrospectives == null) throw new InvalidOperationException("Retrospectives are not available here.");
            return await Retrospectives.ReadAsync(lineage, token).ConfigureAwait(false);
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
            bool visible = lineage != null && (caller.IsAdmin || (lineage.TenantId == caller.TenantId && (caller.IsTenantAdmin || lineage.People.Any(p => p.UserId == caller.UserId)
                || await FollowsExecutiveAsync(caller, lineage.TenantId, lineage.RootEmployeeId, token).ConfigureAwait(false))));
            return visible ? lineage! : throw new KeyNotFoundException("Lineage not found: " + id);
        }

        // The owner and the members of an executive's office see the work it does for any of them (AG-2.12), and never the
        // conversation that asked for it: a lineage names its root, not the words. An executive with no owner, such as the
        // built-in one after an upgrade, has no office yet, so each person keeps seeing only their own work, as in 1.8.0.
        private async Task<bool> FollowsExecutiveAsync(AuthContext caller, string? tenantId, string? employeeId, CancellationToken token)
        {
            if (String.IsNullOrEmpty(employeeId) || String.IsNullOrEmpty(caller.UserId) || !String.Equals(caller.TenantId, tenantId, StringComparison.Ordinal)) return false;
            Employee? executive = await _Database.Employees.ReadAsync(employeeId, token).ConfigureAwait(false);
            return executive != null && executive.HasOffice && executive.OwnerUserId != null && await new OfficeService(_Database).CanConverseAsync(caller, executive, token).ConfigureAwait(false);
        }

        #endregion
    }
}
