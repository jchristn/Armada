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
    using Armada.Core.Services.Organization;
    using Armada.Core.Services.Routing;
    using Armada.Core.Settings;
    using SyslogLogging;

    /// <summary>
    /// Raises and clears the alerts of an organization (AG-9.11): an escalation that waits on a person for a day, an employee whose
    /// first-pass rate fell, a manager at its span limit, and a guard that keeps tripping on one employee. An alert opens when its
    /// condition begins and resolves when it ends, with no one to acknowledge it, and opens again under the same id. Nothing is
    /// pushed: the alerts wait in Needs You. Thread safe.
    /// </summary>
    public sealed class OrgAlertService
    {
        #region Public-Members

        /// <summary>
        /// Least time between two passes of the health check.
        /// </summary>
        public static readonly TimeSpan Interval = TimeSpan.FromMinutes(15);

        /// <summary>
        /// How long an escalation waits on a person before it raises an alert.
        /// </summary>
        public static readonly TimeSpan EscalationWait = TimeSpan.FromDays(1);

        /// <summary>
        /// Days of work whose first-pass rate is compared with the same number of days before.
        /// </summary>
        public const int RateDays = 30;

        /// <summary>
        /// Verified missions each period must have before two rates are compared.
        /// </summary>
        public const int RateMinimum = 8;

        /// <summary>
        /// Trips of one guard on one employee that raise an alert.
        /// </summary>
        public const int GuardTrips = 3;

        /// <summary>
        /// How far back trips count.
        /// </summary>
        public static readonly TimeSpan GuardWindow = TimeSpan.FromDays(7);

        #endregion

        #region Private-Members

        private const string _Header = "[OrgAlertService] ";
        private readonly DatabaseDriver _Database;
        private readonly LoggingModule _Logging;
        private readonly SpanLimitAdvice _Spans;
        private readonly SemaphoreSlim _Pass = new SemaphoreSlim(1, 1);
        private DateTime? _PassedUtc = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="settings">Settings, whose span guard is the limit of direct reports.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="policy">The limits that people set over the settings, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public OrgAlertService(DatabaseDriver database, ArmadaSettings settings, LoggingModule logging, GuardPolicy? policy = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Spans = new SpanLimitAdvice(settings, policy);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Evaluate every tenant when the last pass is <see cref="Interval"/> ago.
        /// </summary>
        /// <param name="nowUtc">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when a pass ran.</returns>
        public async Task<bool> SweepAsync(DateTime nowUtc, CancellationToken token = default)
        {
            if (_PassedUtc.HasValue && nowUtc >= _PassedUtc.Value && nowUtc - _PassedUtc.Value < Interval) return false;
            _PassedUtc = nowUtc;
            List<OrgAlert> open = await _Database.OrgAlerts.EnumerateOpenAsync(null, token).ConfigureAwait(false);
            HashSet<string> tenants = (await _Database.Tenants.EnumerateAsync(token).ConfigureAwait(false)).Select(t => t.Id).Concat(open.Select(a => a.TenantId)).ToHashSet(StringComparer.Ordinal);
            foreach (string tenantId in tenants)
            {
                try
                {
                    await EvaluateAsync(tenantId, nowUtc, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is System.Data.Common.DbException || ex is InvalidOperationException)
                {
                    // One tenant that cannot be read does not hold up the others.
                    _Logging.Warn(_Header + "the alerts of tenant " + tenantId + " were not evaluated: " + ex.Message);
                }
            }

            return true;
        }

        /// <summary>
        /// Raise, keep and resolve the alerts of one tenant.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="nowUtc">Now.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The alerts that are open afterwards.</returns>
        /// <exception cref="ArgumentNullException">Thrown when tenantId is null or empty.</exception>
        public async Task<List<OrgAlert>> EvaluateAsync(string tenantId, DateTime nowUtc, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            await _Pass.WaitAsync(token).ConfigureAwait(false);
            try
            {
                List<Employee> employees = (await _Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenantId), null, token).ConfigureAwait(false)).Where(e => e.Status != EmployeeStatusEnum.Retired).ToList();
                Dictionary<string, Employee> byId = employees.ToDictionary(e => e.Id, StringComparer.Ordinal);
                List<OrgAlert> found = new List<OrgAlert>();
                found.AddRange(await EscalationsAsync(tenantId, nowUtc, token).ConfigureAwait(false));
                found.AddRange(await RatesAsync(tenantId, byId, nowUtc, token).ConfigureAwait(false));
                found.AddRange(await SpansAsync(tenantId, employees, token).ConfigureAwait(false));
                found.AddRange(await GuardsAsync(tenantId, byId, nowUtc, token).ConfigureAwait(false));
                return await StoreAsync(tenantId, found, byId, nowUtc, token).ConfigureAwait(false);
            }
            finally
            {
                _Pass.Release();
            }
        }

        #endregion

        #region Private-Methods

        private async Task<List<OrgAlert>> StoreAsync(string tenantId, List<OrgAlert> found, Dictionary<string, Employee> employees, DateTime nowUtc, CancellationToken token)
        {
            Dictionary<string, OrgAlert> open = (await _Database.OrgAlerts.EnumerateOpenAsync(tenantId, token).ConfigureAwait(false)).ToDictionary(a => a.Key(), StringComparer.Ordinal);
            List<OrgAlert> now = new List<OrgAlert>();
            foreach (OrgAlert alert in found)
            {
                alert.ExecutiveId ??= RootOf(alert.EmployeeId, employees);
                string key = alert.Key();
                bool holds = open.Remove(key, out OrgAlert? before);
                alert.RaisedUtc = holds ? before!.RaisedUtc : nowUtc;
                alert.CreatedUtc = nowUtc;
                alert.LastUpdateUtc = nowUtc;
                if (holds && before!.Numerator == alert.Numerator && before.Denominator == alert.Denominator && before.PreviousNumerator == alert.PreviousNumerator
                    && before.PreviousDenominator == alert.PreviousDenominator && before.ExecutiveId == alert.ExecutiveId)
                {
                    now.Add(before);
                    continue;
                }

                now.Add(await _Database.OrgAlerts.SaveAsync(alert, token).ConfigureAwait(false));
                if (!holds) _Logging.Info(_Header + "raised " + alert.Rule + " for " + (alert.EscalationId ?? alert.EmployeeId));
            }

            foreach (OrgAlert over in open.Values)
            {
                over.Status = OrgAlertStatusEnum.Resolved;
                over.ResolvedUtc = nowUtc;
                over.LastUpdateUtc = nowUtc;
                await _Database.OrgAlerts.SaveAsync(over, token).ConfigureAwait(false);
                _Logging.Info(_Header + "resolved " + over.Rule + " for " + (over.EscalationId ?? over.EmployeeId));
            }

            return now;
        }

        private async Task<List<OrgAlert>> EscalationsAsync(string tenantId, DateTime nowUtc, CancellationToken token)
        {
            List<OrgAlert> found = new List<OrgAlert>();
            EnumerationQuery query = new EnumerationQuery { MaxResults = 500 };
            EscalationCriteria criteria = new EscalationCriteria { State = EscalationStateEnum.Open, Level = EscalationLevelEnum.Person };
            while (true)
            {
                EnumerationResult<Escalation> page = await _Database.Escalations.EnumeratePageAsync(query, ScopedEnumerationFilter.ForTenant(tenantId), criteria, token).ConfigureAwait(false);
                foreach (Escalation escalation in page.Objects.Where(e => nowUtc - e.HeldSinceUtc >= EscalationWait))
                    found.Add(new OrgAlert
                    {
                        TenantId = tenantId, Rule = OrgAlertRuleEnum.EscalationWaiting, EscalationId = escalation.Id, EmployeeId = escalation.EmployeeId, ExecutiveId = escalation.ExecutiveId, LineageId = escalation.LineageId,
                        // Whole days, so that the alert does not change with every pass.
                        Numerator = (long)(nowUtc - escalation.HeldSinceUtc).TotalDays, Denominator = (long)EscalationWait.TotalDays
                    });
                if (!query.MoveNext(page)) return found;
            }
        }

        private async Task<List<OrgAlert>> RatesAsync(string tenantId, Dictionary<string, Employee> employees, DateTime nowUtc, CancellationToken token)
        {
            List<OrgAlert> found = new List<OrgAlert>();
            DateTime split = nowUtc.AddDays(-RateDays);
            foreach (IGrouping<string, JudgedMission> work in (await new FirstPassRateService(_Database).ReadJudgedAsync(tenantId, nowUtc.AddDays(-2 * RateDays), nowUtc, token).ConfigureAwait(false))
                .Where(j => j.Verified && employees.ContainsKey(j.First.EmployeeId!)).GroupBy(j => j.First.EmployeeId!, StringComparer.Ordinal))
            {
                List<JudgedMission> recent = work.Where(j => j.EndedUtc >= split).ToList();
                List<JudgedMission> before = work.Where(j => j.EndedUtc < split).ToList();
                if (recent.Count < RateMinimum || before.Count < RateMinimum) continue;
                int passed = recent.Count(j => j.FirstPass);
                int passedBefore = before.Count(j => j.FirstPass);
                if ((double)passed / recent.Count >= WilsonScoreInterval.Lower(passedBefore, before.Count)) continue;
                found.Add(new OrgAlert
                {
                    TenantId = tenantId, Rule = OrgAlertRuleEnum.FirstPassFell, EmployeeId = work.Key,
                    Numerator = passed, Denominator = recent.Count, PreviousNumerator = passedBefore, PreviousDenominator = before.Count
                });
            }

            return found;
        }

        private async Task<List<OrgAlert>> SpansAsync(string tenantId, List<Employee> employees, CancellationToken token)
        {
            return (await _Spans.ReadAtLimitAsync(tenantId, employees, token).ConfigureAwait(false)).Select(m => new OrgAlert
            {
                TenantId = tenantId, Rule = OrgAlertRuleEnum.SpanLimit, EmployeeId = m.Manager.Id, Numerator = m.Reports, Denominator = m.Limit
            }).ToList();
        }

        private async Task<List<OrgAlert>> GuardsAsync(string tenantId, Dictionary<string, Employee> employees, DateTime nowUtc, CancellationToken token)
        {
            Dictionary<string, OrgAlert> trips = new Dictionary<string, OrgAlert>(StringComparer.Ordinal);
            EnumerationQuery query = new EnumerationQuery { MaxResults = 500, CreatedAfter = nowUtc - GuardWindow };
            while (true)
            {
                EnumerationResult<GuardEvent> page = await _Database.GuardEvents.EnumeratePageAsync(query, ScopedEnumerationFilter.ForTenant(tenantId), null, token).ConfigureAwait(false);
                foreach (GuardEvent trip in page.Objects.Where(g => g.EmployeeId != null && employees.ContainsKey(g.EmployeeId) && g.CreatedUtc >= nowUtc - GuardWindow))
                {
                    OrgAlert alert = new OrgAlert { TenantId = tenantId, Rule = OrgAlertRuleEnum.GuardRepeated, EmployeeId = trip.EmployeeId, Guard = trip.Guard, LineageId = trip.LineageId, Denominator = GuardTrips };
                    if (!trips.TryAdd(alert.Key(), alert)) alert = trips[alert.Key()];
                    alert.Numerator++;
                }

                if (!query.MoveNext(page)) return trips.Values.Where(a => a.Numerator >= GuardTrips).ToList();
            }
        }

        private static string? RootOf(string? employeeId, Dictionary<string, Employee> employees)
        {
            string? root = null;
            string? next = employeeId;
            // The tree has no cycles; the count only keeps a damaged one from looping.
            for (int i = 0; i < employees.Count && next != null && employees.TryGetValue(next, out Employee? employee); i++)
            {
                root = employee.Id;
                next = employee.ParentEmployeeId;
            }

            return root;
        }

        #endregion
    }
}
