namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Insights;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Reports and briefs (AG-5.10). An employee's run files a report; it is never changed after. A report for its manager
    /// reaches the manager's desk, one for the chain every desk above it, and one for the owner only the owner. A Brief is filed
    /// by a root executive for its owner, in its owner's language; Armada opens it with stored counts, each with a link to its
    /// source: what the organization did without asking since the last brief, and what waits for the owner in Needs You. A
    /// number the model wrote is kept, marked as not counted.
    /// </summary>
    public sealed class ReportService
    {
        #region Public-Members

        /// <summary>
        /// Called with a report after it is stored, or null: the server announces it, pushes a brief to its owner and marks
        /// desks stale.
        /// </summary>
        public Action<Report>? OnFiled { get; set; } = null;

        /// <summary>
        /// Notification events (report.unhealthy, brief.filed), or null.
        /// </summary>
        public INotificationEvents? Notifications { get; set; } = null;

        /// <summary>
        /// Insights, from which a brief takes its numbers about the week, or null.
        /// </summary>
        public InsightsService? Insights { get; set; } = null;

        /// <summary>
        /// Authority, which says whose reports an employee with ReadAcross reads. Null reads as never.
        /// </summary>
        public AuthorityService? Authority { get; set; } = null;

        /// <summary>
        /// Settings, whose retention section says from what age a report is archived and left out of the lists. Null archives none.
        /// </summary>
        public ArmadaSettings? Settings { get; set; } = null;

        /// <summary>
        /// How far back the first brief counts acts.
        /// </summary>
        public static readonly TimeSpan FirstBriefWindow = TimeSpan.FromDays(1);

        #endregion

        #region Private-Members

        private readonly string _Header = "[ReportService] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly TimeProvider _Time;
        private readonly OrganizationTreeService _Tree;
        private readonly OfficeService _Offices;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="logging">Logging module.</param>
        /// <param name="time">Clock, or null for the system's.</param>
        /// <exception cref="ArgumentNullException">Thrown when database or logging is null.</exception>
        public ReportService(DatabaseDriver database, LoggingModule logging, TimeProvider? time = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Time = time ?? TimeProvider.System;
            _Tree = new OrganizationTreeService(database);
            _Offices = new OfficeService(database);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// File a report for an employee's run.
        /// </summary>
        /// <param name="employee">The employee filing it.</param>
        /// <param name="filing">What it says.</param>
        /// <param name="turnId">The run's turn, or null.</param>
        /// <param name="lineageId">The run's lineage, or null.</param>
        /// <param name="missionId">The run's mission, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The report.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employee or filing is null.</exception>
        /// <exception cref="ArgumentException">Thrown when a field is not accepted.</exception>
        /// <exception cref="InvalidOperationException">Thrown when an employee that is not a root executive files a Brief.</exception>
        public async Task<Report> FileAsync(Employee employee, ReportFiling filing, string? turnId, string? lineageId, string? missionId = null, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employee);
            ArgumentNullException.ThrowIfNull(filing);
            string tenantId = employee.TenantId ?? Constants.DefaultTenantId;
            DateTime now = _Time.GetUtcNow().UtcDateTime;
            Report report = new Report
            {
                TenantId = tenantId,
                EmployeeId = employee.Id,
                EmployeeName = employee.Name,
                Kind = filing.Kind ?? ReportKindEnum.Status,
                Health = filing.Health ?? ReportHealthEnum.Unknown,
                Audience = filing.Audience ?? ReportAudienceEnum.Manager,
                Title = Text(filing.Title, "Title", Report.MaxTitleLength, true)!,
                Body = Text(filing.Body, "Body", Report.MaxBodyLength, false),
                Issues = Lines(filing.Issues, "Issues"),
                Decisions = Lines(filing.Decisions, "Decisions"),
                TurnId = turnId,
                LineageId = lineageId,
                WakeId = await WakeOfAsync(employee, filing.WakeId, turnId, token).ConfigureAwait(false),
                CreatedUtc = now
            };
            List<ReportMetric> written = filing.Metrics ?? new List<ReportMetric>();
            if (written.Count > Report.MaxEntries) throw new ArgumentException("A report has at most " + Report.MaxEntries + " metrics.");
            foreach (ReportMetric metric in written)
            {
                if (metric == null || String.IsNullOrWhiteSpace(metric.Name)) throw new ArgumentException("Every metric needs a name.");
                if (Double.IsNaN(metric.Value) || Double.IsInfinity(metric.Value)) throw new ArgumentException("Metric " + metric.Name + " needs a finite value.");
                metric.Counted = false;
                report.Metrics.Add(metric);
            }

            if (report.Kind == ReportKindEnum.Brief)
            {
                if (!String.IsNullOrEmpty(employee.ParentEmployeeId) || !employee.HasOffice)
                    throw new InvalidOperationException("Only a root executive files a Brief; file a Status report for your manager.");
                report.Audience = ReportAudienceEnum.Owner;
                UserMaster? owner = String.IsNullOrEmpty(employee.OwnerUserId) ? null : await _Database.Users.ReadByIdAsync(employee.OwnerUserId, token).ConfigureAwait(false);
                report.Locale = owner?.Locale;
                Report? last = await _Database.Reports.ReadLatestAsync(employee.Id, ReportKindEnum.Brief, token).ConfigureAwait(false);
                report.PeriodStartUtc = last?.CreatedUtc ?? now - FirstBriefWindow;
                report.Metrics.InsertRange(0, await BriefFactsAsync(employee, owner, report.PeriodStartUtc.Value, now, token).ConfigureAwait(false));
            }
            else if (report.Audience != ReportAudienceEnum.Owner && String.IsNullOrEmpty(employee.ParentEmployeeId))
            {
                // A root has no manager or chain above it: its report is for its owner.
                report.Audience = ReportAudienceEnum.Owner;
            }
            else if (await OwnerReportReads.HasAsync(_Database, tenantId, turnId, missionId, token).ConfigureAwait(false))
            {
                // What it read for an owner goes to that owner, whom its own organization shares, and to nobody else.
                report.Audience = ReportAudienceEnum.Owner;
            }

            await _Database.Reports.CreateAsync(report, token).ConfigureAwait(false);
            _Logging.Info(_Header + employee.Id + " filed " + report.Kind + " report " + report.Id + " (" + report.Health + ", for " + report.Audience + ")");
            try
            {
                OnFiled?.Invoke(report);
            }
            catch (Exception ex)
            {
                _Logging.Debug(_Header + "report listener failed for " + report.Id + ": " + ex.Message);
            }

            if (report.Health == ReportHealthEnum.Unhealthy)
                await RaiseAsync(report, NotificationEventCatalog.ReportUnhealthy, employee.Name + " reports Unhealthy: " + report.Title, token).ConfigureAwait(false);
            if (report.Kind == ReportKindEnum.Brief)
                await RaiseAsync(report, NotificationEventCatalog.BriefFiled, employee.Name + " filed a brief: " + report.Title, token).ConfigureAwait(false);
            return report;
        }

        /// <summary>
        /// Whether a caller may read a report: a tenant admin, the root's owner, or for a report that is not for the owner,
        /// anyone who may talk to the root executive's office. An employee's run reads as <see cref="CanEmployeeReadAsync"/> says,
        /// and a report for an owner that it reads through ReadAcross is remembered for its turn (<see cref="OwnerReportReads"/>).
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="report">Report.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when they may.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<bool> CanReadAsync(AuthContext caller, Report report, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(report);
            if (!String.IsNullOrEmpty(caller.EmployeeId))
            {
                Employee? reader = await _Database.Employees.ReadAsync(caller.EmployeeId, token).ConfigureAwait(false);
                if (reader == null || !await CanEmployeeReadAsync(reader, report, token).ConfigureAwait(false)) return false;
                if (await CanReadByPositionAsync(reader, report, token).ConfigureAwait(false)) return true;
                return await ReadsAcrossAsync(caller, report, token).ConfigureAwait(false);
            }

            if (caller.IsAdmin) return true;
            if (!String.Equals(caller.TenantId, report.TenantId, StringComparison.Ordinal)) return false;
            if (caller.IsTenantAdmin) return true;
            Employee? root = await _Tree.ReadRootAsync(report.TenantId, report.EmployeeId, token).ConfigureAwait(false);
            if (root == null) return false;
            if (IsOwner(caller, root)) return true;
            if (report.Audience == ReportAudienceEnum.Owner) return root.OwnerUserId == null && root.HasOffice;
            return await _Offices.CanConverseAsync(caller, root, token).ConfigureAwait(false);
        }

        /// <summary>
        /// Whether an employee may read a report: its own, one for its manager when it is that manager, one for the chain when it
        /// stands above, and one for the owner when it is the root that filed it. With ReadAcross it also reads what the teams its
        /// authority names filed; a report for an owner then only when its own owner may read it.
        /// </summary>
        /// <param name="reader">The reading employee.</param>
        /// <param name="report">Report.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when it may.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<bool> CanEmployeeReadAsync(Employee reader, Report report, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(reader);
            ArgumentNullException.ThrowIfNull(report);
            if (await CanReadByPositionAsync(reader, report, token).ConfigureAwait(false)) return true;
            if (!String.Equals(reader.TenantId ?? Constants.DefaultTenantId, report.TenantId, StringComparison.Ordinal)) return false;
            List<Employee> above = await _Tree.ReadAncestorsAsync(report.TenantId, report.EmployeeId, token).ConfigureAwait(false);
            ReadAcrossScope across = await ReadAcrossScope.ReadAsync(_Database, Authority, report.TenantId, reader.Id, token).ConfigureAwait(false);
            if (!across.Everything && !across.Tops.Contains(report.EmployeeId) && !above.Any(e => across.Tops.Contains(e.Id))) return false;
            return report.Audience != ReportAudienceEnum.Owner || await SharesOwnerAsync(reader, report.TenantId, report.EmployeeId, token).ConfigureAwait(false);
        }

        /// <summary>
        /// One page of the reports a caller may read, newest first. An employee's run reads as <see cref="EnumerateForEmployeeAsync"/> does.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">Filters and paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<EnumerationResult<Report>> EnumerateAsync(AuthContext caller, ReportEnumerateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            if (!String.IsNullOrEmpty(caller.EmployeeId))
            {
                Employee? reader = await _Database.Employees.ReadAsync(caller.EmployeeId, token).ConfigureAwait(false);
                if (reader == null) return new EnumerationResult<Report>();
                EnumerationResult<Report> page = await EnumerateForEmployeeAsync(reader, request, token).ConfigureAwait(false);
                List<Report> readable = new List<Report>();
                foreach (Report report in page.Objects)
                    if (await CanReadByPositionAsync(reader, report, token).ConfigureAwait(false) || await ReadsAcrossAsync(caller, report, token).ConfigureAwait(false)) readable.Add(report);
                page.Objects = readable;
                return page;
            }

            string tenantId = caller.TenantId ?? Constants.DefaultTenantId;
            ReportCriteria criteria = new ReportCriteria { TenantId = caller.IsAdmin ? null : tenantId, Kind = request.Kind, Health = request.Health };
            if (!caller.IsAdmin && !caller.IsTenantAdmin)
            {
                criteria.EmployeeIds = new List<string>();
                criteria.OwnerAudienceEmployeeIds = new List<string>();
                EnumerationResult<OrganizationTreeNode> trees = await _Tree.ReadTreesAsync(tenantId, false, new EnumerationQuery { MaxResults = 1000 }, token).ConfigureAwait(false);
                foreach (OrganizationTreeNode tree in trees.Objects)
                {
                    if (!tree.Employee.HasOffice || !await _Offices.CanConverseAsync(caller, tree.Employee, token).ConfigureAwait(false)) continue;
                    List<string> ids = new List<string>();
                    Collect(tree, ids);
                    criteria.EmployeeIds.AddRange(ids);
                    if (IsOwner(caller, tree.Employee) || tree.Employee.OwnerUserId == null) criteria.OwnerAudienceEmployeeIds.AddRange(ids);
                }
            }

            List<string>? asked = null;
            if (!String.IsNullOrWhiteSpace(request.EmployeeId)) asked = new List<string> { request.EmployeeId.Trim() };
            if (!String.IsNullOrWhiteSpace(request.BelowEmployeeId))
            {
                OrganizationTreeNode? below = await _Tree.ReadSubtreeAsync(caller.IsAdmin ? (await _Database.Employees.ReadAsync(request.BelowEmployeeId.Trim(), token).ConfigureAwait(false))?.TenantId ?? tenantId : tenantId, request.BelowEmployeeId.Trim(), false, token).ConfigureAwait(false);
                List<string> ids = new List<string>();
                if (below != null) foreach (OrganizationTreeNode child in below.Reports) Collect(child, ids);
                asked = asked == null ? ids : asked.Intersect(ids, StringComparer.Ordinal).ToList();
            }

            if (asked != null) criteria.EmployeeIds = criteria.EmployeeIds == null ? asked : criteria.EmployeeIds.Intersect(asked, StringComparer.Ordinal).ToList();
            criteria.NotBeforeUtc = NotArchived(request);
            EnumerationResult<Report> found = await _Database.Reports.EnumerateAsync(criteria, request, token).ConfigureAwait(false);
            await NameFilersAsync(found.Objects, token).ConfigureAwait(false);
            return found;
        }

        /// <summary>
        /// Put the name of the employee that filed it on each report, so that no client shows an id for a name.
        /// </summary>
        /// <param name="reports">Reports the caller may read.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="reports"/> is null.</exception>
        public async Task NameFilersAsync(IReadOnlyCollection<Report> reports, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(reports);
            foreach (IGrouping<string, Report> filed in reports.Where(r => r.EmployeeName == null).GroupBy(r => r.EmployeeId, StringComparer.Ordinal))
            {
                string? name = (await _Database.Employees.ReadAsync(filed.Key, token).ConfigureAwait(false))?.Name;
                foreach (Report report in filed) report.EmployeeName = name;
            }
        }

        /// <summary>
        /// One page of the reports an employee's run may read: its own, those filed below it for it or the chain, and with ReadAcross those of the
        /// teams its authority names, newest first.
        /// Reports it may not read are dropped from the page, so a page can hold fewer than asked.
        /// </summary>
        /// <param name="reader">The reading employee.</param>
        /// <param name="request">Filters and paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<EnumerationResult<Report>> EnumerateForEmployeeAsync(Employee reader, ReportEnumerateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(reader);
            ArgumentNullException.ThrowIfNull(request);
            string tenantId = reader.TenantId ?? Constants.DefaultTenantId;
            List<string> ids = new List<string> { reader.Id };
            OrganizationTreeNode? subtree = await _Tree.ReadSubtreeAsync(tenantId, reader.Id, false, token).ConfigureAwait(false);
            if (subtree != null) foreach (OrganizationTreeNode child in subtree.Reports) Collect(child, ids);
            List<string> owned = new List<string> { reader.Id };
            ReadAcrossScope across = await ReadAcrossScope.ReadAsync(_Database, Authority, tenantId, reader.Id, token).ConfigureAwait(false);
            if (across.Everything || across.Tops.Count > 0)
            {
                EnumerationResult<OrganizationTreeNode> trees = await _Tree.ReadTreesAsync(tenantId, false, new EnumerationQuery { MaxResults = 1000 }, token).ConfigureAwait(false);
                foreach (OrganizationTreeNode tree in trees.Objects)
                {
                    List<string> seen = new List<string>();
                    CollectAcross(tree, across, across.Everything, seen);
                    ids.AddRange(seen);
                    if (seen.Count > 0 && await SharesOwnerAsync(reader, tenantId, tree.Employee.Id, token).ConfigureAwait(false)) owned.AddRange(seen);
                }

                ids = ids.Distinct(StringComparer.Ordinal).ToList();
            }

            if (!String.IsNullOrWhiteSpace(request.EmployeeId)) ids = ids.Where(i => String.Equals(i, request.EmployeeId.Trim(), StringComparison.Ordinal)).ToList();
            ReportCriteria criteria = new ReportCriteria
            {
                TenantId = tenantId,
                Kind = request.Kind,
                Health = request.Health,
                EmployeeIds = ids,
                OwnerAudienceEmployeeIds = owned.Distinct(StringComparer.Ordinal).ToList()
            };
            criteria.NotBeforeUtc = NotArchived(request);
            EnumerationResult<Report> page = await _Database.Reports.EnumerateAsync(criteria, request, token).ConfigureAwait(false);
            List<Report> kept = new List<Report>();
            foreach (Report report in page.Objects)
                if (await CanEmployeeReadAsync(reader, report, token).ConfigureAwait(false)) kept.Add(report);
            page.Objects = kept;
            await NameFilersAsync(kept, token).ConfigureAwait(false);
            return page;
        }

        #endregion

        #region Private-Methods

        // Its own report, and what the line below files for it. This needs no authority.
        private async Task<bool> CanReadByPositionAsync(Employee reader, Report report, CancellationToken token)
        {
            if (String.Equals(reader.Id, report.EmployeeId, StringComparison.Ordinal)) return true;
            if (!String.Equals(reader.TenantId ?? Constants.DefaultTenantId, report.TenantId, StringComparison.Ordinal)) return false;
            List<Employee> above = await _Tree.ReadAncestorsAsync(report.TenantId, report.EmployeeId, token).ConfigureAwait(false);
            if (report.Audience == ReportAudienceEnum.Manager) return above.Count > 0 && String.Equals(above[0].Id, reader.Id, StringComparison.Ordinal);
            return report.Audience == ReportAudienceEnum.Chain && above.Any(e => String.Equals(e.Id, reader.Id, StringComparison.Ordinal));
        }

        private async Task<bool> ReadsAcrossAsync(AuthContext caller, Report report, CancellationToken token)
        {
            if (!await CanAskerReadAsync(caller, report, token).ConfigureAwait(false)) return false;
            if (report.Audience == ReportAudienceEnum.Owner) await OwnerReportReads.RecordAsync(_Database, caller, report, token).ConfigureAwait(false);
            return true;
        }

        // ReadAcross is lent to the employee, not to whoever talks to it: in a person's turn it adds only what that person may
        // read, and no report for an owner where others read along.
        private async Task<bool> CanAskerReadAsync(AuthContext caller, Report report, CancellationToken token)
        {
            Turn? turn = String.IsNullOrEmpty(caller.TurnId) ? null : await _Database.Turns.ReadAsync(report.TenantId, caller.TurnId, token).ConfigureAwait(false);
            if (turn == null || turn.Kind != TurnKindEnum.Message) return true;
            UserMaster? person = await _Database.Users.ReadByIdAsync(turn.UserId, token).ConfigureAwait(false);
            if (person == null || !person.Active) return false;
            if (report.Audience == ReportAudienceEnum.Owner && !String.IsNullOrEmpty(turn.ConversationId))
            {
                Conversation? conversation = await _Database.Conversations.ReadByIdAsync(turn.ConversationId, token).ConfigureAwait(false);
                if (conversation == null || conversation.Shared) return false;
            }

            return await CanReadAsync(AuthContext.Authenticated(person.TenantId, person.Id, person.IsAdmin, person.IsTenantAdmin, "Turn"), report, token).ConfigureAwait(false);
        }

        // Archived reports leave the lists; a caller that names dates asks for what it names.
        private DateTime? NotArchived(EnumerationQuery query)
        {
            if (Settings == null || query.CreatedAfter.HasValue || query.CreatedBefore.HasValue) return null;
            return ReportRetention.ArchivedBefore(Settings.Retention, _Time.GetUtcNow().UtcDateTime);
        }

        // The wake a report answers: the one named, which must be the employee's, or else the one the filing turn holds.
        private async Task<string?> WakeOfAsync(Employee employee, string? named, string? turnId, CancellationToken token)
        {
            if (!String.IsNullOrWhiteSpace(named))
            {
                Wake? wake = await _Database.Wakes.ReadAsync(named.Trim(), token).ConfigureAwait(false);
                if (wake == null || !String.Equals(wake.EmployeeId, employee.Id, StringComparison.Ordinal)) throw new ArgumentException("Wake " + named.Trim() + " is not one of yours. Leave WakeId out: a report filed in the turn of a wake is linked to it.", "WakeId");
                return wake.Id;
            }

            if (String.IsNullOrEmpty(turnId)) return null;
            List<EmployeeInboxItem> held = await _Database.EmployeeInbox.EnumerateByTurnAsync(turnId, token).ConfigureAwait(false);
            if (held.Count == 0) return null;
            List<Wake> wakes = await _Database.Wakes.EnumerateByInboxItemsAsync(held.Select(i => i.Id).ToList(), token).ConfigureAwait(false);
            return wakes.Count == 0 ? null : wakes[0].Id;
        }

        // The counts a brief opens with. Each is read from the records, with the address of the list it came from.
        private async Task<List<ReportMetric>> BriefFactsAsync(Employee root, UserMaster? owner, DateTime sinceUtc, DateTime nowUtc, CancellationToken token)
        {
            List<ReportMetric> facts = new List<ReportMetric>();
            OrganizationTreeNode? tree = await _Tree.ReadSubtreeAsync(root.TenantId ?? Constants.DefaultTenantId, root.Id, false, token).ConfigureAwait(false);
            List<string> ids = new List<string>();
            if (tree != null) Collect(tree, ids);
            string since = sinceUtc.ToString("o", CultureInfo.InvariantCulture);
            AgentActQuery acts = new AgentActQuery { Decision = AgentActDecisionEnum.Allowed, CreatedAfter = sinceUtc, CreatedBefore = nowUtc, MaxResults = 1 };
            EnumerationResult<AgentAct> done = await _Database.AgentActs.EnumerateAsync(acts, new AgentActScopeFilter { TenantId = root.TenantId ?? Constants.DefaultTenantId, EmployeeIds = ids }, token).ConfigureAwait(false);
            facts.Add(new ReportMetric
            {
                Name = "acts_without_asking",
                Label = "Acts the organization took without asking since the last brief",
                Value = done.TotalRecords,
                Source = "/activity?source=agent-acts&decision=Allowed&createdAfter=" + Uri.EscapeDataString(since),
                Counted = true
            });

            if (owner != null)
            {
                InboxService inbox = new InboxService(_Database, _Logging);
                AuthContext person = AuthContext.Authenticated(owner.TenantId, owner.Id, owner.IsAdmin, owner.IsTenantAdmin, "brief");
                foreach (InboxTierEnum tier in new[] { InboxTierEnum.Decision, InboxTierEnum.Problem, InboxTierEnum.Notice })
                {
                    List<string> kinds = InboxKindCatalog.All.Where(k => k.Tier == tier).Select(k => k.Name).ToList();
                    long waiting = await inbox.CountAsync(person, kinds, token).ConfigureAwait(false);
                    facts.Add(new ReportMetric
                    {
                        Name = "waiting_" + tier.ToString().ToLowerInvariant(),
                        Label = TierLabel(tier) + " waiting for you",
                        Value = waiting,
                        Source = "/inbox?tier=" + tier,
                        Counted = true
                    });
                }
            }

            if (Insights != null) facts.AddRange(await WeekAsync(root, token).ConfigureAwait(false));
            return facts;
        }

        // The week as Insights shows it to the owner. A number that is unavailable or rests on too little is left out, not sent as zero.
        private async Task<List<ReportMetric>> WeekAsync(Employee root, CancellationToken token)
        {
            List<ReportMetric> facts = new List<ReportMetric>();
            try
            {
                AuthContext reader = new AuthContext { IsAuthenticated = true, TenantId = root.TenantId ?? Constants.DefaultTenantId, EmployeeId = root.Id, AuthMethod = "Brief" };
                foreach (InsightViewEnum view in new[] { InsightViewEnum.Attention, InsightViewEnum.Organization, InsightViewEnum.Capacity })
                {
                    InsightsReport report = await Insights!.ReadAsync(reader, view, new InsightsQuery { SubtreeId = root.Id, Table = "trend" }, token).ConfigureAwait(false);
                    foreach (InsightDefinition definition in InsightsDigestService.BriefMeasures(view))
                    {
                        if (!report.Values.TryGetValue(definition.Id, out InsightValue? value) || !value.Value.HasValue) continue;
                        bool rate = value.Unit == InsightUnitEnum.Rate;
                        facts.Add(new ReportMetric
                        {
                            Name = "week_" + definition.Id, Label = definition.Name + ", last seven days" + (rate || value.Denominator.HasValue ? ": " + value.Text : ""), Value = Math.Round(rate ? value.Value.Value * 100 : value.Value.Value, 2), Unit = rate ? "%" : null,
                            Source = "/insights?tab=" + view.ToString().ToLowerInvariant() + "&range=7d&subtreeId=" + Uri.EscapeDataString(root.Id), Counted = true
                        });
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // A brief is filed without its week rather than not at all.
                _Logging.Warn(_Header + "Insights for the brief of " + root.Id + " failed: " + ex.Message);
            }

            return facts;
        }

        private static string TierLabel(InboxTierEnum tier)
        {
            return tier == InboxTierEnum.Decision ? "Decisions work waits on" : tier == InboxTierEnum.Problem ? "Problems that stopped work" : "Notices";
        }

        private async Task RaiseAsync(Report report, string eventName, string title, CancellationToken token)
        {
            if (Notifications == null) return;
            try
            {
                await Notifications.RaiseAsync(new NotificationOccurrence
                {
                    TenantId = report.TenantId,
                    EventName = eventName,
                    SubjectType = "report",
                    SubjectId = report.Id,
                    Title = title.Length > 300 ? title.Substring(0, 300) : title,
                    Link = "/executives/" + report.EmployeeId + "?tab=reports",
                    DedupeKey = eventName + ":" + report.Id,
                    OccurredUtc = report.CreatedUtc
                }, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (!(ex is OperationCanceledException))
            {
                _Logging.Warn(_Header + "could not raise " + eventName + " for " + report.Id + ": " + ex.Message);
            }
        }

        private static void Collect(OrganizationTreeNode node, List<string> ids)
        {
            ids.Add(node.Employee.Id);
            foreach (OrganizationTreeNode child in node.Reports) Collect(child, ids);
        }

        // Both organizations report to the same person, or the other one has no owner, whose reports everybody reads.
        private async Task<bool> SharesOwnerAsync(Employee reader, string tenantId, string employeeId, CancellationToken token)
        {
            Employee? theirs = await _Tree.ReadRootAsync(tenantId, employeeId, token).ConfigureAwait(false);
            if (theirs == null) return false;
            if (theirs.OwnerUserId == null) return theirs.HasOffice;
            Employee? own = await _Tree.ReadRootAsync(tenantId, reader.Id, token).ConfigureAwait(false);
            return String.Equals(own?.OwnerUserId, theirs.OwnerUserId, StringComparison.Ordinal);
        }

        private static void CollectAcross(OrganizationTreeNode node, ReadAcrossScope across, bool inside, List<string> ids)
        {
            bool within = inside || across.Tops.Contains(node.Employee.Id);
            if (within) ids.Add(node.Employee.Id);
            foreach (OrganizationTreeNode child in node.Reports) CollectAcross(child, across, within, ids);
        }

        private static bool IsOwner(AuthContext caller, Employee root)
        {
            return !String.IsNullOrEmpty(caller.UserId) && String.Equals(caller.UserId, root.OwnerUserId, StringComparison.Ordinal);
        }

        private static string? Text(string? value, string field, int max, bool required)
        {
            string? text = value?.Trim();
            if (String.IsNullOrEmpty(text))
            {
                if (required) throw new ArgumentException(field + " is required.");
                return null;
            }

            if (text.Length > max) throw new ArgumentException(field + " is at most " + max + " characters.");
            return text;
        }

        private static List<string> Lines(List<string>? lines, string field)
        {
            List<string> kept = (lines ?? new List<string>()).Where(l => !String.IsNullOrWhiteSpace(l)).Select(l => l.Trim()).ToList();
            if (kept.Count > Report.MaxEntries) throw new ArgumentException(field + " has at most " + Report.MaxEntries + " entries.");
            if (kept.Any(l => l.Length > 2000)) throw new ArgumentException("An entry of " + field + " is at most 2000 characters.");
            return kept;
        }

        #endregion
    }
}
