namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The part of a Plan stage's instructions that lists the employees a slice can name, each with its duties and
    /// envelopes (AG-6.2). It is left out while only built-in employees without envelopes exist, because the stages
    /// already give the work to those.
    /// </summary>
    public static class PlanEmployeesSection
    {
        /// <summary>
        /// Employees listed for the Current prompt variant.
        /// </summary>
        public const int CurrentLimit = 30;

        /// <summary>
        /// Employees listed for the Lean prompt variant.
        /// </summary>
        public const int LeanLimit = 12;

        /// <summary>
        /// Employees listed for the Compact prompt variant.
        /// </summary>
        public const int CompactLimit = 6;

        /// <summary>
        /// Read and render the section for a Plan stage.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="tenantId">Tenant.</param>
        /// <param name="executiveId">Executive that dispatched the work, whose reports come first, or null.</param>
        /// <param name="variant">Prompt variant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The section, or an empty string.</returns>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public static async Task<string> BuildAsync(DatabaseDriver database, string? tenantId, string? executiveId, PromptVariantEnum variant, CancellationToken token = default)
        {
            if (database == null) throw new ArgumentNullException(nameof(database));
            string tenant = String.IsNullOrEmpty(tenantId) ? Constants.DefaultTenantId : tenantId;
            List<Employee> employees = (await database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenant), null, token).ConfigureAwait(false))
                .Where(e => e.Status == EmployeeStatusEnum.Active && e.Duties.Any(IsSliceDuty)).ToList();
            List<EmployeeEnvelope> envelopes = await database.EmployeeEnvelopes.EnumerateByTenantAsync(tenant, token).ConfigureAwait(false);
            HashSet<string> team = new HashSet<string>(StringComparer.Ordinal);
            if (!String.IsNullOrEmpty(executiveId))
            {
                foreach (Employee member in await database.Employees.EnumerateSubtreeAsync(tenant, executiveId, token).ConfigureAwait(false)) team.Add(member.Id);
            }

            return Render(employees, envelopes, team, variant);
        }

        /// <summary>
        /// Render the section. Employees of the team come first, then those with envelopes, then by name.
        /// </summary>
        /// <param name="employees">Employees that hold a duty a slice can have.</param>
        /// <param name="envelopes">Envelopes of any of them.</param>
        /// <param name="team">Ids of the dispatching executive's reports.</param>
        /// <param name="variant">Prompt variant.</param>
        /// <returns>The section, or an empty string.</returns>
        /// <exception cref="ArgumentNullException">Thrown when a list is null.</exception>
        public static string Render(List<Employee> employees, List<EmployeeEnvelope> envelopes, ISet<string> team, PromptVariantEnum variant)
        {
            if (employees == null) throw new ArgumentNullException(nameof(employees));
            if (envelopes == null) throw new ArgumentNullException(nameof(envelopes));
            if (team == null) throw new ArgumentNullException(nameof(team));
            ILookup<string, EmployeeEnvelope> held = envelopes.ToLookup(e => e.EmployeeId, StringComparer.Ordinal);
            if (!employees.Any(e => !e.IsBuiltIn || held[e.Id].Any())) return "";

            int limit = variant == PromptVariantEnum.Compact ? CompactLimit : variant == PromptVariantEnum.Lean ? LeanLimit : CurrentLimit;
            List<Employee> ordered = employees.OrderByDescending(e => team.Contains(e.Id)).ThenByDescending(e => held[e.Id].Any()).ThenBy(e => e.Name, StringComparer.Ordinal).ToList();
            StringBuilder text = new StringBuilder("## Employees for slices\n\n");
            text.Append(variant == PromptVariantEnum.Compact
                ? "Set a slice's `employee` to one of these. Keep `estimate` inside its limit.\n\n"
                : "A slice may name its `employee`, `tier` or `captainTarget`, an `estimate` (files, steps, contextTokens) and a `verifier` who is not its builder. "
                    + "Keep each estimate inside the limit of the employee it goes to; a slice over the limit sends the plan back. Split work until the cheapest employee that can do it fits.\n\n");
            foreach (Employee employee in ordered.Take(limit))
            {
                text.Append("- ").Append(Line(employee.Name)).Append(": ")
                    .Append(String.Join(", ", employee.Duties.Where(IsSliceDuty)));
                List<EmployeeEnvelope> own = held[employee.Id].ToList();
                if (own.Count == 0) text.Append(variant == PromptVariantEnum.Compact ? "" : "; no limit set");
                else if (variant == PromptVariantEnum.Compact) text.Append("; ").Append(Limits(own[0]));
                else text.Append("; ").Append(String.Join("; ", own.Select(e => EnvelopeScopes.Describe(e) + ": " + Limits(e))));
                text.Append('\n');
            }

            if (ordered.Count > limit) text.Append("- and ").Append(ordered.Count - limit).Append(" more\n");
            return text.ToString();
        }

        private static bool IsSliceDuty(DutyEnum duty)
        {
            return PlanSliceRules.SliceDuties().Contains(duty.ToString());
        }

        private static string Limits(EmployeeEnvelope envelope)
        {
            string limits = EnvelopeScopes.DescribeLimits(envelope.MaxFiles, envelope.MaxSteps, envelope.MaxContextTokens);
            return envelope.Capabilities.Count == 0 ? limits : limits + ", needs " + String.Join(" and ", envelope.Capabilities);
        }

        private static string Line(string value)
        {
            return value.Replace('\r', ' ').Replace('\n', ' ');
        }
    }
}
