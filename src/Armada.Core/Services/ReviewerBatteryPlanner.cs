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
    /// Pairs each verifying employee with each captain it uses, for a reviewer battery (AG-7.15).
    /// </summary>
    public class ReviewerBatteryPlanner
    {
        private readonly DatabaseDriver _Database;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">database is null.</exception>
        public ReviewerBatteryPlanner(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        /// <summary>
        /// The pairs a request asks for. An employee that uses no captain by name is listed with the reason.
        /// </summary>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="request">Request.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The pairs.</returns>
        /// <exception cref="ArgumentNullException">tenantId or request is missing.</exception>
        /// <exception cref="ArgumentException">A named employee verifies nothing, no employee verifies, or there are too many pairs.</exception>
        /// <exception cref="KeyNotFoundException">A named employee or captain was not found.</exception>
        public async Task<List<ReviewerBatteryPair>> PlanAsync(string tenantId, ReviewerBatteryRequest request, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(tenantId)) throw new ArgumentNullException(nameof(tenantId));
            ArgumentNullException.ThrowIfNull(request);
            List<Employee> reviewers = await ReadReviewersAsync(tenantId, Named(request.Employees, nameof(request.Employees)), token).ConfigureAwait(false);
            List<Captain> named = new List<Captain>();
            foreach (string id in Named(request.CaptainIds, nameof(request.CaptainIds)))
                named.Add(await ReadCaptainAsync(tenantId, id, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Captain not found: " + id + "."));

            List<ReviewerBatteryPair> pairs = new List<ReviewerBatteryPair>();
            foreach (Employee reviewer in reviewers)
            {
                List<Captain> captains = named.Count > 0 ? named : await CaptainsOfAsync(tenantId, reviewer, token).ConfigureAwait(false);
                if (captains.Count == 0)
                    pairs.Add(new ReviewerBatteryPair(reviewer, null, "It has no default captain, names none in its priorities and has reviewed nothing yet. Name the captains in captainIds."));
                foreach (Captain captain in captains) pairs.Add(new ReviewerBatteryPair(reviewer, captain, null));
                if (pairs.Count > CollectionLimits.MaxConfigItems)
                    throw new ArgumentException("This would start more than " + CollectionLimits.MaxConfigItems + " runs. Name fewer employees or captains.", nameof(request));
            }
            return pairs;
        }

        private async Task<List<Employee>> ReadReviewersAsync(string tenantId, List<string> names, CancellationToken token)
        {
            List<Employee> reviewers = new List<Employee>();
            foreach (string name in names)
            {
                Employee? employee = await EmployeeScopeLookup.ReadAsync(_Database, tenantId, name, null, token).ConfigureAwait(false);
                if (employee == null) throw new KeyNotFoundException("Employee not found: " + name + ".");
                if (employee.Status == EmployeeStatusEnum.Retired) throw new ArgumentException("Employee " + employee.Name + " is retired.", nameof(names));
                if (!employee.Duties.Any(Verifies)) throw new ArgumentException("Employee " + employee.Name + " has no duty that verifies work.", nameof(names));
                if (!reviewers.Any(r => r.Id == employee.Id)) reviewers.Add(employee);
            }
            if (reviewers.Count > 0) return reviewers;
            foreach (DutyEnum duty in Enum.GetValues<DutyEnum>().Where(Verifies))
            {
                foreach (Employee employee in await _Database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenantId), new EmployeeCriteria { Duty = duty, ExcludeRetired = true }, token).ConfigureAwait(false))
                    if (!reviewers.Any(r => r.Id == employee.Id)) reviewers.Add(employee);
            }
            if (reviewers.Count == 0) throw new ArgumentException("No employee verifies work.");
            return reviewers;
        }

        private async Task<List<Captain>> CaptainsOfAsync(string tenantId, Employee reviewer, CancellationToken token)
        {
            List<string?> ids = new List<string?> { reviewer.DefaultCaptainId };
            ids.AddRange(reviewer.CaptainPriorities.Select(p => p.CaptainId));
            ids.AddRange((await _Database.EmployeeTrackRecords.EnumerateAsync(tenantId, reviewer.Id, token).ConfigureAwait(false)).Where(r => Verifies(r.Duty)).Select(r => r.CaptainId));
            List<Captain> captains = new List<Captain>();
            foreach (string id in ids.OfType<string>().Where(i => i.Length > 0).Distinct(StringComparer.Ordinal))
            {
                Captain? captain = await ReadCaptainAsync(tenantId, id, token).ConfigureAwait(false);
                if (captain != null) captains.Add(captain);
            }
            return captains;
        }

        private async Task<Captain?> ReadCaptainAsync(string tenantId, string id, CancellationToken token)
        {
            Captain? captain = await _Database.Captains.ReadAsync(id, token).ConfigureAwait(false);
            return captain != null && String.Equals(captain.TenantId, tenantId, StringComparison.Ordinal) ? captain : null;
        }

        private static List<string> Named(List<string>? values, string name)
        {
            List<string> items = (values ?? new List<string>()).Where(v => !String.IsNullOrWhiteSpace(v)).Select(v => v.Trim()).Distinct(StringComparer.Ordinal).ToList();
            CollectionLimits.RequireConfigItems(items, name);
            return items;
        }

        private static bool Verifies(DutyEnum duty)
        {
            return DutyCatalog.For(duty).Verifies;
        }
    }
}
