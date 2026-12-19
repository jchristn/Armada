namespace Armada.Core.Services.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Core.Settings;

    /// <summary>
    /// Insights (AG-9.4): how an organization does, from the daily rollups, within what the caller may see. Every surface
    /// (REST, WebSocket, MCP, exports, briefs and the digest) reads its numbers here, so they agree.
    /// </summary>
    public sealed class InsightsService
    {
        private const int _MaxDayBuckets = 100;
        private static readonly string[] _TeamMeasures = new[] { InsightCatalog.FirstPassRate, InsightCatalog.ReworkRounds, InsightCatalog.FindingsReceived, InsightCatalog.FindingsUpheld, InsightCatalog.WakeYield, InsightCatalog.AttentionActs };
        private readonly DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly AuthorityService? _Authority;
        private readonly InsightsRollupService _Rollup;

        /// <summary>
        /// Reads what waits for a person. Null makes the backlog unavailable.
        /// </summary>
        public Func<AuthContext, CancellationToken, Task<InboxBacklog>>? Backlog { get; set; } = null;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="rollup">Rollup job.</param>
        /// <param name="authority">Authority, which says whether an employee holds ReadAcross. Null reads as never.</param>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
        public InsightsService(DatabaseDriver database, ArmadaSettings settings, InsightsRollupService rollup, AuthorityService? authority)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Rollup = rollup ?? throw new ArgumentNullException(nameof(rollup));
            _Authority = authority;
        }

        /// <summary>
        /// What every value means.
        /// </summary>
        /// <returns>The definitions, in the order of the views.</returns>
        public static List<InsightDefinition> Definitions()
        {
            return InsightCatalog.All.Select(m => m.Definition).ToList();
        }

        /// <summary>
        /// Read a view.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="view">View.</param>
        /// <param name="query">Range and filters; null for the last seven days.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The view.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the range, a filter or the table is not valid.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when a filter names an employee the caller does not see.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is the run of no employee.</exception>
        public async Task<InsightsReport> ReadAsync(AuthContext caller, InsightViewEnum view, InsightsQuery? query = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            query ??= new InsightsQuery();
            InsightsRequest request = await OpenAsync(caller, query, token).ConfigureAwait(false);
            InsightsReport report = new InsightsReport
            {
                View = view, Bucket = request.Now.Bucket, TimeZone = InsightDays.NameOf(request.Now.Zone), Scope = request.Scope, GeneratedUtc = DateTime.UtcNow,
                Period = PeriodOf(request.Now), Previous = PeriodOf(request.Before)
            };
            report.RolledUtc = await request.Now.LoadDaysAsync().ConfigureAwait(false);
            await request.Before.LoadDaysAsync().ConfigureAwait(false);
            if (request.Now.Rolled.Count > 0) report.FirstRolledDay = InsightDays.Text(request.Now.Rolled.Min());
            if (request.Now.Rolled.Count == 0) report.Notes.Add(InsightsReader.NotRolled + " The rollup job counts days from the upgrade on.");
            else if (request.Now.Rolled.Min() > request.Now.From) report.Notes.Add("Days before " + report.FirstRolledDay + " were not rolled up. They are left out, not counted as zero.");
            if (request.Scope.Kind != InsightScopeKindEnum.Tenant && request.Scope.EmployeeIds.Count == 0) report.Notes.Add("You follow no executive's office, so there is nothing to show. Ask its owner to add you.");

            InsightsViews views = new InsightsViews(_Database, request, token) { ViewerZone = InsightDays.Parse(query.ViewerTimeZone ?? report.TimeZone) };
            string[] headline = InsightsViews.Headline(view);
            report.Values = await request.Now.ValuesAsync(headline).ConfigureAwait(false);
            Dictionary<string, InsightValue> before = await request.Before.ValuesAsync(headline).ConfigureAwait(false);
            if (view == InsightViewEnum.Attention) await AddBacklogAsync(caller, report, token).ConfigureAwait(false);
            int daysBefore = InsightDays.Range(request.Before.From, request.Before.To).Count();
            foreach (string id in headline)
            {
                InsightDefinition definition = InsightCatalog.Get(id).Definition;
                report.Comparisons.Add(InsightNumbers.Compare(definition, InsightNumbers.WholeOnly(definition, before[id], request.Before.Rolled.Count, daysBefore), report.Values[id]));
            }

            if (view == InsightViewEnum.A2a) report.Values[InsightCatalog.RemoteAuthFailures] = InsightNumbers.Unavailable(InsightCatalog.Get(InsightCatalog.RemoteAuthFailures).Definition, "Armada keeps no row of a refused request. See the A2A dashboard in Grafana.");

            List<InsightTableSpec> tables = views.Tables(view);
            if (query.Table != null)
            {
                InsightTableSpec? one = tables.FirstOrDefault(t => String.Equals(t.Id, query.Table, StringComparison.OrdinalIgnoreCase));
                if (one == null) throw new ArgumentException("This view has no table \"" + query.Table + "\". It has " + String.Join(", ", tables.Select(t => t.Id)) + ".");
                tables = new List<InsightTableSpec> { one };
            }

            foreach (InsightTableSpec spec in tables)
            {
                InsightTable table = new InsightTable { Id = spec.Id, Title = spec.Title };
                await spec.Fill(table).ConfigureAwait(false);
                report.Tables.Add(table);
            }

            return report;
        }

        /// <summary>
        /// Read a view with whole tables, for an export.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="view">View.</param>
        /// <param name="query">Range and filters; null for the last seven days.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The view. A table has at most 10,000 rows, and Dropped says when there are more.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the range, a filter or the table is not valid.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when a filter names an employee the caller does not see.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is the run of no employee.</exception>
        public Task<InsightsReport> ExportAsync(AuthContext caller, InsightViewEnum view, InsightsQuery? query = null, CancellationToken token = default)
        {
            query ??= new InsightsQuery();
            query.Export = true;
            return ReadAsync(caller, view, query, token);
        }

        /// <summary>
        /// Measures of an employee before and after a revision.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee.</param>
        /// <param name="number">Revision.</param>
        /// <param name="against">Revision to compare with; null for the last one before it that did work.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The comparison.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the two revisions are the same.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when there is no such employee or revision for the caller.</exception>
        public async Task<RevisionEffect> ReadEffectAsync(AuthContext caller, string employeeId, int number, int? against = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            string tenantId = caller.TenantId ?? Constants.DefaultTenantId;
            EmployeeRevision revision = await RevisionAsync(tenantId, employeeId, number, token).ConfigureAwait(false);
            if (against == number) throw new ArgumentException("Compare a revision with another one.", nameof(against));
            InsightsQuery query = new InsightsQuery { EmployeeId = employeeId, Range = _Settings.Insights.RollupRetentionDays.ToString(CultureInfo.InvariantCulture) + "d", Bucket = InsightBucketEnum.Month };
            InsightsRequest request = await OpenAsync(caller, query, token).ConfigureAwait(false);
            await request.Now.LoadDaysAsync().ConfigureAwait(false);
            string[] ids = new[] { InsightCatalog.FirstPassRate, InsightCatalog.FailureRate, InsightCatalog.ReworkLimitRate, InsightCatalog.ReworkRounds, InsightCatalog.ReviewerCatchRate, InsightCatalog.WakeYield, InsightCatalog.FitRate };

            EmployeeRevision? previous = against.HasValue ? await RevisionAsync(tenantId, employeeId, against.Value, token).ConfigureAwait(false) : null;
            Dictionary<string, InsightValue> before = new Dictionary<string, InsightValue>(StringComparer.Ordinal);
            if (previous != null) before = await OfRevisionAsync(request.Now, previous.Id, ids).ConfigureAwait(false);
            for (int earlier = number - 1; previous == null && earlier >= 1; earlier--)
            {
                EmployeeRevision? candidate = await _Database.EmployeeRevisions.ReadByNumberAsync(tenantId, employeeId, earlier, token).ConfigureAwait(false);
                if (candidate == null || candidate.State == EmployeeRevisionStateEnum.Draft) continue;
                before = await OfRevisionAsync(request.Now, candidate.Id, ids).ConfigureAwait(false);
                if (before.Values.Any(v => v.Denominator > 0) || earlier == 1) previous = candidate;
            }

            RevisionEffect effect = new RevisionEffect
            {
                EmployeeId = employeeId, EmployeeName = request.Now.Tree.Find(employeeId)?.Name ?? employeeId, Number = number, RevisionId = revision.Id, Origin = revision.Origin, AppliedUtc = revision.CreatedUtc,
                PreviousNumber = previous?.Number, PreviousRevisionId = previous?.Id, TimeZone = InsightDays.NameOf(request.Now.Zone)
            };
            Dictionary<string, InsightValue> after = await OfRevisionAsync(request.Now, revision.Id, ids).ConfigureAwait(false);
            foreach (string id in ids)
            {
                InsightDefinition definition = InsightCatalog.Get(id).Definition;
                InsightValue was = before.GetValueOrDefault(id) ?? InsightNumbers.Unavailable(definition, "There is no earlier revision.");
                // A measure that neither revision has work for says nothing about it. The first-pass rate always shows.
                if (id != InsightCatalog.FirstPassRate && (was.Denominator ?? 0) == 0 && (after[id].Denominator ?? 0) == 0) continue;
                effect.Measures.Add(InsightNumbers.Compare(definition, was, after[id]));
            }

            effect.Trials = (await _Database.RetuneTrials.EnumerateAsync(tenantId, new[] { employeeId }, null, null, new EnumerationQuery(100), token).ConfigureAwait(false)).Objects.Where(t => t.RevisionId == revision.Id).ToList();
            List<InsightComparison> moved = effect.Measures.Where(m => m.Verdict == InsightVerdictEnum.Better || m.Verdict == InsightVerdictEnum.Worse).ToList();
            effect.Summary = moved.Count > 0 ? String.Join(". ", moved.Select(m => m.Text)) + "." : effect.Measures[0].Text + ".";
            return effect;
        }

        /// <summary>
        /// How an employee did in the last thirty days, for a decision about it.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="employeeId">Employee.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The values of a scorecard; empty when the caller may not read them.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<List<InsightValue>> ReadPerformanceAsync(AuthContext caller, string employeeId, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            if (String.IsNullOrEmpty(employeeId)) throw new ArgumentNullException(nameof(employeeId));
            try
            {
                InsightsRequest request = await OpenAsync(caller, new InsightsQuery { EmployeeId = employeeId, Range = "30d" }, token).ConfigureAwait(false);
                await request.Now.LoadDaysAsync().ConfigureAwait(false);
                return (await request.Now.ValuesAsync(_TeamMeasures).ConfigureAwait(false)).Values.ToList();
            }
            catch (Exception ex) when (ex is KeyNotFoundException || ex is UnauthorizedAccessException)
            {
                return new List<InsightValue>();
            }
        }

        /// <summary>
        /// How each direct report of a manager does: its own work, not that of its team.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="managerId">Manager, or null for the employee that calls.</param>
        /// <param name="query">Range and filters; null for the last seven days. EmployeeId and SubtreeId are not read.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>A People view with the one table team.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="ArgumentException">Thrown when no manager is given or the range is not valid.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the caller does not see the manager.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is the run of no employee.</exception>
        public async Task<InsightsReport> ReadTeamAsync(AuthContext caller, string? managerId = null, InsightsQuery? query = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            query ??= new InsightsQuery();
            string manager = managerId ?? caller.EmployeeId ?? throw new ArgumentException("Name the manager whose team you want.", nameof(managerId));
            query.EmployeeId = null;
            query.SubtreeId = manager;
            InsightsRequest request = await OpenAsync(caller, query, token).ConfigureAwait(false);
            InsightsReader reader = request.Now;
            InsightsReport report = new InsightsReport { View = InsightViewEnum.People, Bucket = reader.Bucket, TimeZone = InsightDays.NameOf(reader.Zone), Scope = request.Scope, Period = PeriodOf(reader), Previous = PeriodOf(request.Before) };
            report.RolledUtc = await reader.LoadDaysAsync().ConfigureAwait(false);
            List<OrganizationPlace> team = reader.Tree.Places.Where(p => p.ManagerId == manager && !p.Retired).OrderBy(p => p.Name, StringComparer.Ordinal).ThenBy(p => p.Id, StringComparer.Ordinal).ToList();
            InsightTable table = new InsightTable { Id = "team", Title = "Direct reports of " + (reader.Tree.Find(manager)?.Name ?? manager), Columns = _TeamMeasures.ToList(), TotalRows = team.Count };
            reader.Filter.SubtreeId = null;
            foreach (OrganizationPlace member in team.Take(query.Rows))
            {
                reader.Filter.EmployeeId = member.Id;
                table.Rows.Add(new InsightRow { Key = member.Id, Name = member.Name, Group = manager, Values = await reader.ValuesAsync(_TeamMeasures).ConfigureAwait(false) });
            }

            table.Dropped = table.TotalRows - table.Rows.Count;
            report.Tables.Add(table);
            return report;
        }

        /// <summary>
        /// The summary of a lineage: the stored one when it closed, and counted now while it is open.
        /// </summary>
        /// <param name="caller">Caller. An employee reads the lineages opened for its own subtree, and the one it works in.</param>
        /// <param name="lineage">Lineage, which the caller was already found to see.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The summary.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when an employee asks for a lineage outside its subtree.</exception>
        public async Task<LineageSummary> ReadLineageSummaryAsync(AuthContext caller, Lineage lineage, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(lineage);
            await CheckLineageAsync(caller, lineage, token).ConfigureAwait(false);
            LineageSummary? stored = lineage.State == LineageStateEnum.Closed && lineage.TenantId != null ? await _Database.Insights.ReadSummaryAsync(lineage.TenantId, lineage.Id, token).ConfigureAwait(false) : null;
            return stored != null && stored.ClosedUtc == lineage.ClosedUtc ? stored : await _Rollup.SummarizeAsync(lineage, token).ConfigureAwait(false);
        }

        /// <summary>
        /// One page of a lineage's timeline, oldest first. The timeline of a root has everything that was opened under it.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="lineage">Lineage, which the caller was already found to see.</param>
        /// <param name="query">Paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when an employee asks for a lineage outside its subtree.</exception>
        public async Task<EnumerationResult<LineageTimelineEntry>> ReadLineageTimelineAsync(AuthContext caller, Lineage lineage, EnumerationQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(lineage);
            ArgumentNullException.ThrowIfNull(query);
            await CheckLineageAsync(caller, lineage, token).ConfigureAwait(false);
            return await _Database.Insights.EnumerateTimelineAsync(lineage.Id, lineage.Id == lineage.RootLineageId, query, token).ConfigureAwait(false);
        }

        /// <summary>
        /// State of the rollup job for the caller's tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The state.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public async Task<InsightsRollupStatus> ReadStatusAsync(AuthContext caller, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            TenantMetadata tenant = await TenantAsync(caller, token).ConfigureAwait(false);
            InsightsRollupStatus status = await _Rollup.ReadStatusAsync(tenant.Id, token).ConfigureAwait(false);
            status.TimeZone = InsightDays.NameOf(InsightDays.OrUtc(tenant.TimeZone));
            return status;
        }

        /// <summary>
        /// Roll up a range of days of the caller's tenant again.
        /// </summary>
        /// <param name="caller">A tenant administrator.</param>
        /// <param name="request">The range.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What was done.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the range is not valid.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is no tenant administrator.</exception>
        public async Task<InsightsRollupResult> RollUpAsync(AuthContext caller, InsightsRollupRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            RequireAdministrator(caller, "roll up days again");
            TenantMetadata tenant = await TenantAsync(caller, token).ConfigureAwait(false);
            DateOnly from = ReadDay(request.From, "From");
            DateOnly to = ReadDay(request.To, "To");
            int days = await _Rollup.RollRangeAsync(tenant, from, to, token).ConfigureAwait(false);
            return new InsightsRollupResult { Days = days, From = InsightDays.Text(from), To = InsightDays.Text(to), TimeZone = InsightDays.NameOf(InsightDays.OrUtc(tenant.TimeZone)) };
        }

        /// <summary>
        /// Set the time zone in which the caller's tenant counts its days. The next pass rolls up again every day whose rows are
        /// still there; older days keep the time zone they were counted in.
        /// </summary>
        /// <param name="caller">A tenant administrator.</param>
        /// <param name="request">The time zone.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The state of the rollups, with the time zone.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the time zone is not known.</exception>
        /// <exception cref="UnauthorizedAccessException">Thrown when the caller is no tenant administrator.</exception>
        public async Task<InsightsRollupStatus> SetTimeZoneAsync(AuthContext caller, InsightsTimeZoneRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            RequireAdministrator(caller, "set the time zone");
            if (String.IsNullOrWhiteSpace(request.TimeZone)) throw new ArgumentException("TimeZone is required: an IANA name such as \"America/Los_Angeles\", or \"UTC\".");
            TenantMetadata tenant = await TenantAsync(caller, token).ConfigureAwait(false);
            tenant.TimeZone = InsightDays.NameOf(InsightDays.Parse(request.TimeZone));
            await _Database.Tenants.UpdateAsync(tenant, token).ConfigureAwait(false);
            return await ReadStatusAsync(caller, token).ConfigureAwait(false);
        }

        #region Private-Methods

        private static void RequireAdministrator(AuthContext caller, string act)
        {
            if (CallerKinds.IsRun(caller) || !(caller.IsAdmin || caller.IsTenantAdmin)) throw new UnauthorizedAccessException("Only a tenant administrator can " + act + ".");
        }

        private async Task CheckLineageAsync(AuthContext caller, Lineage lineage, CancellationToken token)
        {
            if (!CallerKinds.IsRun(caller) || caller.LineageId == lineage.Id || caller.LineageId == lineage.RootLineageId) return;
            OrganizationTree tree = new OrganizationTree(await _Database.Insights.EnumeratePlacesAsync(caller.TenantId ?? Constants.DefaultTenantId, token).ConfigureAwait(false));
            InsightScope scope = await new InsightsAccess(_Database, _Authority).ResolveAsync(caller, tree, token).ConfigureAwait(false);
            if (scope.Kind == InsightScopeKindEnum.Tenant) return;
            if (lineage.RootEmployeeId == null || !tree.ChainOf(lineage.RootEmployeeId).Any(scope.EmployeeIds.Contains)) throw new KeyNotFoundException("Lineage not found: " + lineage.Id);
        }

        private async Task<TenantMetadata> TenantAsync(AuthContext caller, CancellationToken token)
        {
            string id = caller.TenantId ?? Constants.DefaultTenantId;
            return await _Database.Tenants.ReadAsync(id, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Tenant not found: " + id);
        }

        private async Task<EmployeeRevision> RevisionAsync(string tenantId, string employeeId, int number, CancellationToken token)
        {
            return await _Database.EmployeeRevisions.ReadByNumberAsync(tenantId, employeeId, number, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Employee " + employeeId + " has no revision " + number.ToString(CultureInfo.InvariantCulture) + ".");
        }

        private static async Task<Dictionary<string, InsightValue>> OfRevisionAsync(InsightsReader reader, string revisionId, string[] ids)
        {
            reader.Filter.RevisionId = revisionId;
            try
            {
                return await reader.ValuesAsync(ids).ConfigureAwait(false);
            }
            finally
            {
                reader.Filter.RevisionId = null;
            }
        }

        private async Task AddBacklogAsync(AuthContext caller, InsightsReport report, CancellationToken token)
        {
            InsightDefinition items = InsightCatalog.Get(InsightCatalog.AttentionBacklog).Definition;
            InsightDefinition oldest = InsightCatalog.Get(InsightCatalog.AttentionOldest).Definition;
            if (Backlog == null || CallerKinds.IsRun(caller))
            {
                report.Values[items.Id] = InsightNumbers.Unavailable(items, "The Needs You list is a person's.");
                report.Values[oldest.Id] = InsightNumbers.Unavailable(oldest, "The Needs You list is a person's.");
                return;
            }

            InboxBacklog backlog = await Backlog(caller, token).ConfigureAwait(false);
            report.Values[items.Id] = InsightNumbers.Compute(items, backlog.Items, null);
            report.Values[oldest.Id] = backlog.OldestUtc.HasValue ? InsightNumbers.Compute(oldest, Math.Max(0, (long)(DateTime.UtcNow - backlog.OldestUtc.Value).TotalMilliseconds), null)
                : InsightNumbers.Unavailable(oldest, backlog.Items == 0 ? "Nothing waits for you." : "The items that wait do not say since when.");
        }

        private async Task<InsightsRequest> OpenAsync(AuthContext caller, InsightsQuery query, CancellationToken token)
        {
            TenantMetadata tenant = await TenantAsync(caller, token).ConfigureAwait(false);
            TimeZoneInfo zone = InsightDays.OrUtc(tenant.TimeZone);
            DateOnly today = InsightDays.Of(DateTime.UtcNow, zone);
            DateOnly to = query.To == null ? today : ReadDay(query.To, "to");
            DateOnly from = query.From == null ? to.AddDays(1 - ReadRange(query.Range)) : ReadDay(query.From, "from");
            if (from > to) throw new ArgumentException("The range ends before it begins.");
            if (from > today) throw new ArgumentException("The range begins after today, " + InsightDays.Text(today) + " in " + InsightDays.NameOf(zone) + ".");
            if (to > today) to = today;
            int days = to.DayNumber - from.DayNumber + 1;
            if (days > _Settings.Insights.RollupRetentionDays) throw new ArgumentException("A range is at most " + _Settings.Insights.RollupRetentionDays.ToString(CultureInfo.InvariantCulture) + " days, which is how long rollups are kept (insights.rollupRetentionDays).");
            InsightBucketEnum bucket = query.Bucket ?? (days <= 31 ? InsightBucketEnum.Day : days <= 182 ? InsightBucketEnum.Week : InsightBucketEnum.Month);
            if (bucket == InsightBucketEnum.Day && days > _MaxDayBuckets) throw new ArgumentException("A trend by day covers at most " + _MaxDayBuckets.ToString(CultureInfo.InvariantCulture) + " days. Use bucket Week or Month.");

            OrganizationTree tree = new OrganizationTree(await _Database.Insights.EnumeratePlacesAsync(tenant.Id, token).ConfigureAwait(false));
            InsightScope scope = await new InsightsAccess(_Database, _Authority).ResolveAsync(caller, tree, token).ConfigureAwait(false);
            InsightsAccess.Check(scope, tree, query.ExecutiveId, true);
            InsightsAccess.Check(scope, tree, query.SubtreeId, false);
            InsightsAccess.Check(scope, tree, query.EmployeeId, false);
            InsightRollupFilter filter = new InsightRollupFilter
            {
                TenantId = tenant.Id, SubtreeIds = scope.Kind == InsightScopeKindEnum.Tenant ? null : scope.EmployeeIds, ExecutiveId = query.ExecutiveId, SubtreeId = query.SubtreeId, EmployeeId = query.EmployeeId,
                Duty = query.Duty?.ToString(), CaptainId = query.CaptainId, LoginId = query.LoginId, VesselId = query.VesselId
            };
            TenantEntitlements? plan = await _Database.Tenants.ReadEntitlementsAsync(tenant.Id, token).ConfigureAwait(false);
            return new InsightsRequest
            {
                Scope = scope,
                Now = new InsightsReader(_Database, _Settings, filter, from, to, zone, tree, token) { Bucket = bucket, Limit = query.Rows, Plan = plan },
                Before = new InsightsReader(_Database, _Settings, filter.Copy(), from.AddDays(-days), from.AddDays(-1), zone, tree, token) { Bucket = bucket, Limit = query.Rows, Plan = plan }
            };
        }

        private static InsightPeriod PeriodOf(InsightsReader reader)
        {
            DateTime end = InsightDays.EndUtc(reader.To, reader.Zone);
            DateTime now = DateTime.UtcNow;
            return new InsightPeriod { From = InsightDays.Text(reader.From), To = InsightDays.Text(reader.To), FromUtc = InsightDays.StartUtc(reader.From, reader.Zone), ToUtc = end > now ? now : end };
        }

        private static DateOnly ReadDay(string? text, string name)
        {
            return DateOnly.TryParseExact(text?.Trim(), InsightDays.Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly day) ? day : throw new ArgumentException(name + " is a day written as yyyy-MM-dd.");
        }

        private static int ReadRange(string? range)
        {
            if (String.IsNullOrWhiteSpace(range)) return 7;
            string text = range.Trim().ToLowerInvariant();
            int unit = text[text.Length - 1] == 'd' ? 1 : text[text.Length - 1] == 'w' ? 7 : 0;
            if (unit == 0 || !Int32.TryParse(text.AsSpan(0, text.Length - 1), NumberStyles.None, CultureInfo.InvariantCulture, out int count) || count < 1 || count > 3650)
                throw new ArgumentException("range is a number of days or weeks, such as 7d, 30d or 12w. Use from and to for other ranges.");
            return count * unit;
        }

        #endregion
    }
}
