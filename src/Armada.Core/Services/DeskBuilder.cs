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
    using Armada.Core.Services.Interfaces;

    /// <summary>
    /// Builds a desk from the records as they stand (AG-5.4): objectives, team, work, proposals, escalations, freezes, wake
    /// outcomes, the reports from below and the last brief. Who asked for a piece of work is named; nothing anyone wrote in a
    /// conversation is read.
    /// </summary>
    public sealed class DeskBuilder
    {
        #region Private-Members

        private const int _MaxSubtree = 500;
        private static readonly TimeSpan _ReportFreshness = TimeSpan.FromDays(7);
        private readonly DatabaseDriver _Database;
        private readonly IDeskWakeReader? _Wakes;
        private readonly Dictionary<string, string> _People = new Dictionary<string, string>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="wakes">Reader of wake outcomes, or null for none.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public DeskBuilder(DatabaseDriver database, IDeskWakeReader? wakes = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Wakes = wakes;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build the desk of an employee as things stand now.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="nowUtc">Now, UTC.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The desk.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employee is null.</exception>
        public async Task<Desk> BuildAsync(Employee employee, DateTime nowUtc, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(employee);
            string tenantId = employee.TenantId ?? Constants.DefaultTenantId;
            Desk desk = new Desk { EmployeeId = employee.Id, TenantId = tenantId, Name = employee.Name, Title = employee.Title, BuiltUtc = nowUtc };

            List<Employee> team = (await _Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenantId), new EmployeeCriteria { ParentEmployeeId = employee.Id, ExcludeRetired = true }, token).ConfigureAwait(false))
                .OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
            foreach (Employee member in team)
            {
                DeskMember entry = new DeskMember
                {
                    EmployeeId = member.Id,
                    Name = member.Name,
                    Duties = member.Duties.Count == 0 ? "no duty" : String.Join(", ", member.Duties),
                    Status = member.Status.ToString(),
                    Incoming = await _Database.EmployeeInbox.CountOpenAsync(member.Id, token).ConfigureAwait(false)
                };
                EnumerationResult<AgentTask> tasks = await _Database.AgentTasks.EnumeratePageAsync(new EnumerationQuery { MaxResults = 50 }, ScopedEnumerationFilter.ForTenant(tenantId), new AgentTaskCriteria { EmployeeId = member.Id }, token).ConfigureAwait(false);
                entry.Doing = tasks.Objects.Where(t => String.Equals(t.EmployeeId, member.Id, StringComparison.Ordinal) && !AgentTaskStates.IsFinal(t.State))
                    .Take(5).Select(t => t.Id + ": " + Line(t.Title, 120) + ", " + t.State).ToList();
                desk.Team.Add(entry);
            }

            Keep(desk, "team", desk.Team);
            desk.Objectives = await ObjectivesAsync(employee, tenantId, token).ConfigureAwait(false);
            Keep(desk, "objectives", desk.Objectives);
            desk.Work = await WorkAsync(employee, tenantId, token).ConfigureAwait(false);
            Keep(desk, "work", desk.Work);

            foreach (Proposal proposal in await _Database.EmployeeInbox.EnumerateOpenProposalsAsync(employee.Id, Desk.MaxEntries + 1, token).ConfigureAwait(false))
                desk.Proposals.Add(new DeskEntry { Id = proposal.Id, Text = Line(proposal.SummaryText, 200), By = await NameOfAsync(proposal.UserId, token).ConfigureAwait(false), Utc = proposal.CreatedUtc });
            Keep(desk, "proposals", desk.Proposals);

            EnumerationResult<EmployeeInboxItem> escalations = await _Database.EmployeeInbox.EnumerateForEmployeeAsync(employee.Id, new EmployeeInboxCriteria { OpenOnly = true, Kind = InboxItemKindEnum.Escalation },
                new EnumerationQuery { MaxResults = Desk.MaxEntries + 1 }, token).ConfigureAwait(false);
            foreach (EmployeeInboxItem item in escalations.Objects)
                desk.Escalations.Add(new DeskEntry { Id = item.Id, Text = Line(item.Body, 200), State = item.Urgency.ToString(), By = await SenderAsync(item, token).ConfigureAwait(false), Utc = item.CreatedUtc });
            Keep(desk, "escalations", desk.Escalations);

            desk.Freezes = await FreezesAsync(employee, team, tenantId, token).ConfigureAwait(false);
            Keep(desk, "freezes", desk.Freezes);

            if (_Wakes != null)
            {
                foreach (DeskWakeOutcome wake in await _Wakes.ReadLastAsync(tenantId, employee.Id, Desk.MaxWakes, token).ConfigureAwait(false))
                    desk.Wakes.Add(new DeskEntry { Id = wake.WakeId, Text = Line(wake.Summary, 200), State = wake.Outcome, By = wake.StandingOrderId, Utc = wake.EndedUtc });
            }

            desk.Reports = await ReportsFromBelowAsync(employee, tenantId, token).ConfigureAwait(false);
            Report? brief = await _Database.Reports.ReadLatestAsync(employee.Id, ReportKindEnum.Brief, token).ConfigureAwait(false);
            if (brief != null) desk.LastBrief = new DeskEntry { Id = brief.Id, Text = Line(brief.Title, 200), State = brief.Health.ToString(), Utc = brief.CreatedUtc };

            await HealthAsync(desk, employee, nowUtc, token).ConfigureAwait(false);
            return desk;
        }

        #endregion

        #region Private-Methods

        private async Task<List<DeskEntry>> ObjectivesAsync(Employee employee, string tenantId, CancellationToken token)
        {
            List<DeskEntry> lines = new List<DeskEntry>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string owner in new[] { employee.Id, employee.Name })
            {
                EnumerationResult<Objective> page = await _Database.Objectives.EnumeratePageAsync(tenantId, null, new ObjectiveQuery { Owner = owner, MaxResults = 100 }, token).ConfigureAwait(false);
                foreach (Objective objective in page.Objects.Where(o => o.Status != ObjectiveStatusEnum.Completed && o.Status != ObjectiveStatusEnum.Cancelled))
                    if (seen.Add(objective.Id)) lines.Add(new DeskEntry { Id = objective.Id, Text = Line(objective.Title, 160), State = objective.Status.ToString(), Utc = objective.CreatedUtc });
            }

            return lines;
        }

        // Missions of the lineages the employee opened, in any conversation, with the people behind each. Who asked is named;
        // what they wrote is not, so work started in a private conversation is visible without its text (AG-2.12).
        private async Task<List<DeskEntry>> WorkAsync(Employee employee, string tenantId, CancellationToken token)
        {
            List<DeskEntry> lines = new List<DeskEntry>();
            foreach (LineageStateEnum state in new[] { LineageStateEnum.Open, LineageStateEnum.Frozen })
            {
                EnumerationResult<Lineage> page = await _Database.Lineages.EnumeratePageAsync(new EnumerationQuery { MaxResults = Desk.MaxEntries + 1 }, ScopedEnumerationFilter.ForTenant(tenantId),
                    new LineageCriteria { RootEmployeeId = employee.Id, State = state }, token).ConfigureAwait(false);
                foreach (Lineage lineage in page.Objects)
                {
                    List<string> askers = new List<string>();
                    foreach (LineagePerson person in lineage.People) askers.Add(await NameOfAsync(person.UserId, token).ConfigureAwait(false));
                    string by = askers.Count == 0 ? "nobody on record" : String.Join(", ", askers.Distinct(StringComparer.Ordinal));
                    foreach (LineageMission mission in await _Database.Lineages.EnumerateMissionsAsync(lineage.Id, Desk.MaxEntries + 1, token).ConfigureAwait(false))
                    {
                        if (MissionStateMachine.IsTerminal(mission.Status)) continue;
                        lines.Add(new DeskEntry { Id = mission.Id, Text = Line(mission.Title, 160), State = mission.Status + (state == LineageStateEnum.Frozen ? ", frozen" : String.Empty), By = by });
                        if (lines.Count > Desk.MaxEntries) return lines;
                    }
                }
            }

            return lines;
        }

        private async Task<List<DeskEntry>> FreezesAsync(Employee employee, List<Employee> team, string tenantId, CancellationToken token)
        {
            HashSet<string> own = new HashSet<string>(team.Select(e => e.Id), StringComparer.Ordinal) { employee.Id };
            List<DeskEntry> frozen = new List<DeskEntry>();
            foreach (Freeze freeze in await _Database.Freezes.EnumerateActiveAsync(tenantId, token).ConfigureAwait(false))
            {
                string? scope = ScopeOf(freeze, team, own);
                if (scope == null) continue;
                string by = freeze.PlacedBy == FreezePlacerEnum.Person ? await NameOfAsync(freeze.PlacedByUserId, token).ConfigureAwait(false) : freeze.PlacedByEmployeeId ?? "Armada";
                frozen.Add(new DeskEntry { Id = freeze.Id, Text = scope + ": " + Line(freeze.Reason, 200), State = freeze.Scope.ToString(), By = by, Utc = freeze.CreatedUtc });
            }

            return frozen;
        }

        // The newest reports from the subtree below: a report for its manager reaches only that manager's desk, one for the chain
        // reaches every desk above it, and one for the owner reaches none.
        private async Task<List<DeskEntry>> ReportsFromBelowAsync(Employee employee, string tenantId, CancellationToken token)
        {
            OrganizationTreeNode? tree = await new OrganizationTreeService(_Database).ReadSubtreeAsync(tenantId, employee.Id, false, token).ConfigureAwait(false);
            Dictionary<string, string?> parents = new Dictionary<string, string?>(StringComparer.Ordinal);
            if (tree != null) Collect(tree, null, parents);
            parents.Remove(employee.Id);
            if (parents.Count == 0) return new List<DeskEntry>();
            List<string> ids = parents.Keys.Take(_MaxSubtree).ToList();
            EnumerationResult<Report> page = await _Database.Reports.EnumerateAsync(new ReportCriteria { TenantId = tenantId, EmployeeIds = ids }, new EnumerationQuery { MaxResults = Desk.MaxReports * 3 }, token).ConfigureAwait(false);
            List<DeskEntry> entries = new List<DeskEntry>();
            foreach (Report report in page.Objects)
            {
                if (report.Audience == ReportAudienceEnum.Owner) continue;
                if (report.Audience == ReportAudienceEnum.Manager && !String.Equals(parents[report.EmployeeId], employee.Id, StringComparison.Ordinal)) continue;
                string by = (await _Database.Employees.ReadAsync(report.EmployeeId, token).ConfigureAwait(false))?.Name ?? report.EmployeeId;
                entries.Add(new DeskEntry { Id = report.Id, Text = report.Kind + ": " + Line(report.Title, 160), State = report.Health.ToString(), By = by, Utc = report.CreatedUtc });
                if (entries.Count == Desk.MaxReports) break;
            }

            return entries;
        }

        private async Task HealthAsync(Desk desk, Employee employee, DateTime nowUtc, CancellationToken token)
        {
            ReportHealthEnum health = ReportHealthEnum.Healthy;
            Report? latest = await _Database.Reports.ReadLatestAsync(employee.Id, null, token).ConfigureAwait(false);
            if (latest != null && latest.CreatedUtc >= nowUtc - _ReportFreshness && latest.Health != ReportHealthEnum.Unknown)
            {
                health = latest.Health;
                desk.HealthReasons.Add("Its latest report (" + latest.Id + ") says " + latest.Health + ".");
            }

            if (desk.Escalations.Count > 0)
            {
                health = Worst(health, ReportHealthEnum.AtRisk);
                desk.HealthReasons.Add(desk.Escalations.Count + " escalation(s) wait for it.");
            }

            if (desk.Freezes.Count > 0)
            {
                health = Worst(health, ReportHealthEnum.AtRisk);
                desk.HealthReasons.Add("A freeze holds it or its team.");
            }

            int unhealthyBelow = desk.Reports.Count(r => r.State == nameof(ReportHealthEnum.Unhealthy));
            if (unhealthyBelow > 0)
            {
                health = Worst(health, ReportHealthEnum.AtRisk);
                desk.HealthReasons.Add(unhealthyBelow + " recent report(s) from below say Unhealthy.");
            }

            if (desk.Wakes.Count > 0 && (desk.Wakes[0].State == "Failed" || desk.Wakes[0].State == "Attention"))
            {
                health = Worst(health, desk.Wakes[0].State == "Failed" ? ReportHealthEnum.Unhealthy : ReportHealthEnum.AtRisk);
                desk.HealthReasons.Add("Its last wake ended " + desk.Wakes[0].State + ".");
            }

            if (desk.HealthReasons.Count == 0) desk.HealthReasons.Add("Nothing measured is wrong, and no recent report says otherwise.");
            desk.Health = health;
        }

        private static ReportHealthEnum Worst(ReportHealthEnum a, ReportHealthEnum b)
        {
            return Rank(a) >= Rank(b) ? a : b;
        }

        private static int Rank(ReportHealthEnum health)
        {
            return health == ReportHealthEnum.Unhealthy ? 3 : health == ReportHealthEnum.AtRisk ? 2 : health == ReportHealthEnum.Healthy ? 1 : 0;
        }

        private static void Collect(OrganizationTreeNode node, string? parent, Dictionary<string, string?> parents)
        {
            parents[node.Employee.Id] = parent;
            foreach (OrganizationTreeNode child in node.Reports) Collect(child, node.Employee.Id, parents);
        }

        private static void Keep<T>(Desk desk, string list, List<T> entries)
        {
            if (entries.Count <= Desk.MaxEntries) return;
            entries.RemoveRange(Desk.MaxEntries, entries.Count - Desk.MaxEntries);
            desk.Truncated.Add(list);
        }

        private static string? ScopeOf(Freeze freeze, List<Employee> team, HashSet<string> own)
        {
            if (freeze.Scope == FreezeScopeEnum.Tenant || freeze.Scope == FreezeScopeEnum.Server) return "Everything";
            if (freeze.ScopeId == null) return freeze.Scope.ToString();
            if (freeze.Scope == FreezeScopeEnum.Lineage) return "Lineage " + freeze.ScopeId;
            if (!own.Contains(freeze.ScopeId)) return null;
            return (team.Find(e => e.Id == freeze.ScopeId)?.Name ?? "You") + (freeze.Scope == FreezeScopeEnum.Employee ? String.Empty : " and everyone below");
        }

        private async Task<string> SenderAsync(EmployeeInboxItem item, CancellationToken token)
        {
            if (!String.IsNullOrEmpty(item.SenderEmployeeId)) return (await _Database.Employees.ReadAsync(item.SenderEmployeeId, token).ConfigureAwait(false))?.Name ?? item.SenderEmployeeId;
            return await NameOfAsync(item.SenderUserId, token).ConfigureAwait(false);
        }

        private async Task<string> NameOfAsync(string? userId, CancellationToken token)
        {
            if (String.IsNullOrEmpty(userId)) return "nobody on record";
            if (_People.TryGetValue(userId, out string? known)) return known;
            string name = PersonName.Of(await _Database.Users.ReadByIdAsync(userId, token).ConfigureAwait(false), userId);
            _People[userId] = name;
            return name;
        }

        private static string Line(string? value, int max)
        {
            string line = (value ?? String.Empty).Replace('\r', ' ').Replace('\n', ' ').Trim();
            return line.Length <= max ? line : line.Substring(0, max) + "...";
        }

        #endregion
    }
}
