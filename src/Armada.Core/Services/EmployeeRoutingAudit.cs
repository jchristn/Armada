namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Finds employee captain priorities that no existing captain can match. Such a priority is skipped silently at
    /// dispatch, so a typo in a Mux endpoint name or a deleted captain quietly turns a fallback off (found on a live
    /// Admiral: Worker, Linter, Test Engineer and Recorder named a Mux endpoint no captain used).
    /// </summary>
    public static class EmployeeRoutingAudit
    {
        private const int _MaxNamed = 20;

        /// <summary>
        /// Describe every active employee priority that matches none of the active captains in the employee's tenant.
        /// </summary>
        /// <param name="employees">Employees to check.</param>
        /// <param name="captains">Captains to match against.</param>
        /// <returns>One line per unmatched priority, for example "Worker priority 3 (Runtime Mux, Endpoint x)".</returns>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        public static List<string> FindUnmatchedPriorities(IEnumerable<Employee> employees, IReadOnlyList<Captain> captains)
        {
            if (employees == null) throw new ArgumentNullException(nameof(employees));
            if (captains == null) throw new ArgumentNullException(nameof(captains));
            List<string> unmatched = new List<string>();
            foreach (Employee employee in employees.Where(p => p != null && p.Status == EmployeeStatusEnum.Active).OrderBy(p => p.Name, StringComparer.Ordinal))
            {
                List<Captain> candidates = captains.Where(c => c.Active && SameTenant(employee.TenantId, c.TenantId)).ToList();
                for (int i = 0; i < employee.CaptainPriorities.Count; i++)
                {
                    EmployeeCaptainPriority priority = employee.CaptainPriorities[i];
                    if (candidates.Any(c => EmployeeCaptainPrioritySelector.Matches(priority, c))) continue;
                    unmatched.Add(employee.Name + " priority " + (i + 1) + " (" + Describe(priority) + ")");
                }
            }

            return unmatched;
        }

        /// <summary>
        /// Say why priorities match no captain, one line per cause with the priorities it concerns, for example
        /// "there is no active Codex captain (Worker priority 2, Judge priority 2)".
        /// </summary>
        /// <param name="employees">Employees to check.</param>
        /// <param name="captains">Captains to match against.</param>
        /// <returns>One line per cause, in the order of the employees.</returns>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        public static List<string> ExplainUnmatchedPriorities(IEnumerable<Employee> employees, IReadOnlyList<Captain> captains)
        {
            if (employees == null) throw new ArgumentNullException(nameof(employees));
            if (captains == null) throw new ArgumentNullException(nameof(captains));
            List<string> causes = new List<string>();
            Dictionary<string, List<string>> concerned = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (Employee employee in employees.Where(p => p != null && p.Status == EmployeeStatusEnum.Active).OrderBy(p => p.Name, StringComparer.Ordinal))
            {
                List<Captain> candidates = captains.Where(c => c.Active && SameTenant(employee.TenantId, c.TenantId)).ToList();
                for (int i = 0; i < employee.CaptainPriorities.Count; i++)
                {
                    EmployeeCaptainPriority priority = employee.CaptainPriorities[i];
                    if (candidates.Any(c => EmployeeCaptainPrioritySelector.Matches(priority, c))) continue;
                    string cause = Cause(priority, candidates);
                    if (!concerned.TryGetValue(cause, out List<string>? names))
                    {
                        names = new List<string>();
                        concerned[cause] = names;
                        causes.Add(cause);
                    }

                    names.Add(employee.Name + " priority " + (i + 1));
                }
            }

            return causes.Select(c => c + " (" + String.Join(", ", concerned[c].Take(_MaxNamed)) + (concerned[c].Count > _MaxNamed ? " and " + (concerned[c].Count - _MaxNamed) + " more" : "") + ")").ToList();
        }

        /// <summary>
        /// Describe every pipeline stage that names an employee no employee answers to: it runs with no routing of its own.
        /// </summary>
        /// <param name="pipelines">Pipelines with their stages.</param>
        /// <param name="employees">Employees, retired ones included.</param>
        /// <returns>One line per stage, for example "Reviewed stage 2 (Security Judge)".</returns>
        /// <exception cref="ArgumentNullException">A parameter is null.</exception>
        public static List<string> FindUnknownStages(IEnumerable<Pipeline> pipelines, IReadOnlyList<Employee> employees)
        {
            if (pipelines == null) throw new ArgumentNullException(nameof(pipelines));
            if (employees == null) throw new ArgumentNullException(nameof(employees));
            List<string> unknown = new List<string>();
            // A release chooses its employees by duty and says itself when there is none.
            foreach (Pipeline pipeline in pipelines.Where(p => !Armada.Core.Services.Releases.ReleasePipeline.Is(p)).OrderBy(p => p.Name, StringComparer.Ordinal))
            {
                foreach (PipelineStage stage in pipeline.Stages.OrderBy(s => s.Order))
                {
                    if (String.IsNullOrWhiteSpace(stage.EmployeeName)) continue;
                    bool known = employees.Any(e => SameTenant(e.TenantId, pipeline.TenantId ?? Constants.DefaultTenantId)
                        && (e.Id == stage.EmployeeId || LegacyPersonaDuties.Find(stage.EmployeeName, new[] { e }) != null));
                    if (!known) unknown.Add(pipeline.Name + " stage " + stage.Order + " (" + stage.EmployeeName + ")");
                }
            }

            return unknown;
        }

        private static bool SameTenant(string? employeeTenant, string? captainTenant)
        {
            // A built-in employee with no tenant can route to any tenant's captains.
            return String.IsNullOrEmpty(employeeTenant) || String.Equals(employeeTenant, captainTenant, StringComparison.Ordinal);
        }

        private static string Cause(EmployeeCaptainPriority priority, List<Captain> candidates)
        {
            if (priority.Runtime.HasValue && !candidates.Any(c => c.Runtime == priority.Runtime.Value)) return "there is no active " + priority.Runtime.Value + " captain";
            if (priority.Endpoint != null && priority.Runtime == AgentRuntimeEnum.Mux && priority.Model == null && priority.CaptainId == null && priority.LoginId == null)
            {
                List<string> used = candidates.Where(c => c.Runtime == AgentRuntimeEnum.Mux).Select(MuxEndpointOf).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(e => e, StringComparer.Ordinal).ToList();
                if (!used.Contains(priority.Endpoint, StringComparer.OrdinalIgnoreCase))
                    return "no Mux captain uses the endpoint " + priority.Endpoint + (used.Count == 0 ? "" : ", they use " + String.Join(", ", used.Take(_MaxNamed)));
            }

            return "no active captain is " + Describe(priority);
        }

        private static string? MuxEndpointOf(Captain captain)
        {
            try { return CaptainRuntimeOptions.Deserialize<MuxCaptainOptions>(captain.RuntimeOptionsJson)?.Endpoint; }
            catch (JsonException) { return null; }
        }

        private static string Describe(EmployeeCaptainPriority priority)
        {
            List<string> parts = new List<string>();
            if (priority.CaptainId != null) parts.Add("Captain " + priority.CaptainId);
            if (priority.LoginId != null) parts.Add("Login " + priority.LoginId);
            if (priority.Runtime.HasValue) parts.Add("Runtime " + priority.Runtime.Value);
            if (priority.Model != null) parts.Add("Model " + priority.Model);
            if (priority.Endpoint != null) parts.Add("Endpoint " + priority.Endpoint);
            if (priority.MinimumTier.HasValue) parts.Add("Tier " + priority.MinimumTier.Value + " or higher");
            return parts.Count == 0 ? "any captain" : String.Join(", ", parts);
        }
    }
}
