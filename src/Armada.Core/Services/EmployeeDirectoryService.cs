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
    /// The directory (AG-3.9): how employees find each other by duty, skill, tag or text, and how they reach what they found.
    /// A run searches from its own employee and sees its whole organization, the shared employees and the teams a connection
    /// joins to its own; it reads its managers, the employees below it and the shared ones in full. A person searches every
    /// employee they can see, and from an employee when they name one. It also writes the colleagues section of a mission's
    /// prompt and the organization part of whoami. Thread safe.
    /// </summary>
    public sealed class EmployeeDirectoryService
    {
        #region Public-Members

        /// <summary>
        /// The placeholder of the colleagues section in an employee's prompt template.
        /// </summary>
        public const string PromptPlaceholder = "{EmployeeDirectory}";

        /// <summary>
        /// The parameter that fills the placeholder.
        /// </summary>
        public const string PromptParameter = "EmployeeDirectory";

        /// <summary>
        /// The heading of the colleagues section.
        /// </summary>
        public const string PromptHeading = "## Your colleagues";

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <exception cref="ArgumentNullException">Thrown when database is null.</exception>
        public EmployeeDirectoryService(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Search the directory.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">Filters and paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>One page of matches, the ones reached directly first, each with the way to reach it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller or request is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when From names no employee the caller sees.</exception>
        public async Task<EnumerationResult<DirectoryEntry>> SearchAsync(AuthContext caller, DirectorySearchRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            string tenantId = String.IsNullOrEmpty(caller.TenantId) ? Constants.DefaultTenantId : caller.TenantId;
            DirectorySnapshot snapshot = await DirectorySnapshot.ReadAsync(_Database, tenantId, token).ConfigureAwait(false);
            bool run = !String.IsNullOrEmpty(caller.EmployeeId);
            string? fromId = run ? caller.EmployeeId : String.IsNullOrWhiteSpace(request.From) ? null : request.From.Trim();
            Employee? from = null;
            if (fromId != null && (!snapshot.ById.TryGetValue(fromId, out from) || (!run && !Visible(caller, from))))
                throw new KeyNotFoundException("Employee not found: " + fromId + ". List the employees to see their names and ids.");

            request.BindTo(tenantId, fromId, request.Duty, request.Skill, request.Tag, request.Text);
            List<DirectoryEntry> matches = new List<DirectoryEntry>();
            foreach (Employee employee in snapshot.ById.Values.Where(e => e.Status != EmployeeStatusEnum.Retired && Visible(caller, e)))
            {
                if (!Matches(snapshot, employee, request)) continue;
                DirectoryReach? reach = from == null ? null : snapshot.ReachFrom(from, employee);
                if (run && reach!.Kind == DirectoryReachEnum.Unreachable) continue;
                matches.Add(snapshot.Entry(employee, reach));
            }

            List<DirectoryEntry> ordered = matches.OrderBy(e => e.Reach == null ? 0 : (int)e.Reach.Kind).ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ThenBy(e => e.EmployeeId, StringComparer.Ordinal).ToList();
            List<DirectoryEntry> page = ordered.Skip(request.Offset).Take(request.Limit).ToList();
            DirectoryTelemetry.Lookup(run, ordered.Count);
            return EnumerationResult<DirectoryEntry>.Create(request, page, ordered.Count);
        }

        /// <summary>
        /// Add to a run's whoami its managers, its direct reports and its skills.
        /// </summary>
        /// <param name="self">What whoami answers.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArgumentNullException">Thrown when self is null.</exception>
        public async Task DescribeSelfAsync(EmployeeSelf self, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(self);
            Employee employee = self.Employee;
            DirectorySnapshot snapshot = await DirectorySnapshot.ReadAsync(_Database, employee.TenantId ?? Constants.DefaultTenantId, token).ConfigureAwait(false);
            if (!snapshot.ById.TryGetValue(employee.Id, out Employee? stored)) return;
            self.Managers = OrganizationLines.Managers(snapshot.ById, stored.Id).Select(m => snapshot.Entry(m, snapshot.ReachFrom(stored, m))).ToList();
            self.DirectReports = snapshot.ById.Values
                .Where(e => String.Equals(e.ParentEmployeeId, stored.Id, StringComparison.Ordinal) && e.Status != EmployeeStatusEnum.Retired)
                .OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
                .Select(e => snapshot.Entry(e, snapshot.ReachFrom(stored, e))).ToList();
            self.Skills = snapshot.SkillsOf(stored).Select(s => s.Name).ToList();
        }

        /// <summary>
        /// The colleagues section of a mission's prompt: its employee's manager, its direct reports and the employees of the
        /// other stages of its voyage, one line each, and when to search the directory. Lean and Compact prompts list fewer.
        /// Empty when the mission has no employee or the employee has nobody to name.
        /// </summary>
        /// <param name="mission">Mission.</param>
        /// <param name="variant">Prompt variant.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The section, starting with a blank line, or an empty string.</returns>
        /// <exception cref="ArgumentNullException">Thrown when mission is null.</exception>
        public async Task<string> RenderPromptSectionAsync(Mission mission, PromptVariantEnum variant, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(mission);
            if (String.IsNullOrEmpty(mission.EmployeeId)) return "";
            string tenantId = String.IsNullOrEmpty(mission.TenantId) ? Constants.DefaultTenantId : mission.TenantId;
            DirectorySnapshot snapshot = await DirectorySnapshot.ReadAsync(_Database, tenantId, token).ConfigureAwait(false);
            if (!snapshot.ById.TryGetValue(mission.EmployeeId, out Employee? self)) return "";

            int max = variant == PromptVariantEnum.Compact ? 3 : variant == PromptVariantEnum.Lean ? 5 : 10;
            List<string> lines = new List<string>();
            HashSet<string> named = new HashSet<string>(StringComparer.Ordinal) { self.Id };
            if (self.ParentEmployeeId != null && snapshot.ById.TryGetValue(self.ParentEmployeeId, out Employee? manager) && named.Add(manager.Id))
                lines.Add("- Manager: " + Line(manager));
            foreach (Employee report in snapshot.ById.Values.Where(e => String.Equals(e.ParentEmployeeId, self.Id, StringComparison.Ordinal) && e.Status != EmployeeStatusEnum.Retired).OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase))
            {
                if (named.Add(report.Id)) lines.Add("- Reports to you: " + Line(report));
            }

            if (!String.IsNullOrEmpty(mission.VoyageId))
            {
                List<Mission> stages = await _Database.Missions.EnumerateByVoyageAsync(tenantId, mission.VoyageId, token).ConfigureAwait(false);
                foreach (string id in stages.Where(m => !String.IsNullOrEmpty(m.EmployeeId)).OrderBy(m => m.CreatedUtc).Select(m => m.EmployeeId!).Distinct(StringComparer.Ordinal))
                {
                    if (snapshot.ById.TryGetValue(id, out Employee? peer) && named.Add(peer.Id)) lines.Add("- In this pipeline: " + Line(peer));
                }
            }

            if (lines.Count == 0) return "";
            StringBuilder section = new StringBuilder("\n\n" + PromptHeading + "\n");
            foreach (string line in lines.Take(max)) section.Append(line).Append('\n');
            if (lines.Count > max) section.Append("- and ").Append(lines.Count - max).Append(" more\n");
            section.Append("To find someone else by duty or skill, call find_employees; it says how to reach each one. Use it before you guess who owns something.");
            return section.ToString();
        }

        /// <summary>
        /// Append the colleagues section to a rendered employee prompt whose template has no placeholder for it (a template
        /// a person edited before 2.0.0). The stored template is not changed.
        /// </summary>
        /// <param name="employeePrompt">Rendered prompt.</param>
        /// <param name="templateContent">The template it was rendered from, or null.</param>
        /// <param name="section">The section, possibly empty.</param>
        /// <returns>The prompt, with the section when it was missing.</returns>
        public static string EnsurePromptSection(string employeePrompt, string? templateContent, string? section)
        {
            if (String.IsNullOrEmpty(section)) return employeePrompt ?? "";
            if (templateContent == null || templateContent.Contains(PromptPlaceholder, StringComparison.Ordinal)) return employeePrompt ?? "";
            if ((employeePrompt ?? "").Contains(PromptHeading, StringComparison.Ordinal)) return employeePrompt!;
            return (employeePrompt ?? "").TrimEnd('\n') + section + "\n";
        }

        #endregion

        #region Private-Methods

        private static bool Visible(AuthContext caller, Employee employee)
        {
            return ScopedVisibility.CanView(caller, employee.Scope, employee.TenantId, employee.UserId);
        }

        private static bool Matches(DirectorySnapshot snapshot, Employee employee, DirectorySearchRequest request)
        {
            if (request.Duty.HasValue && !employee.Duties.Contains(request.Duty.Value)) return false;
            if (!String.IsNullOrWhiteSpace(request.Skill))
            {
                string wanted = request.Skill.Trim();
                if (!snapshot.SkillsOf(employee).Any(s => String.Equals(s.Id, wanted, StringComparison.Ordinal) || String.Equals(s.Name, wanted, StringComparison.OrdinalIgnoreCase))) return false;
            }

            if (!String.IsNullOrWhiteSpace(request.Tag) && !snapshot.TagsOf(employee).Contains(request.Tag.Trim().ToLowerInvariant(), StringComparer.Ordinal)) return false;
            if (!String.IsNullOrWhiteSpace(request.Text))
            {
                string haystack = String.Join(" ", employee.Name, employee.Handle, employee.Title, employee.Description);
                foreach (string word in request.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    if (haystack.IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0) return false;
                }
            }

            return true;
        }

        private static string Line(Employee employee)
        {
            string duties = String.Join(", ", employee.Duties.Distinct().Select(d => d.ToString()));
            return employee.Name + (String.IsNullOrWhiteSpace(employee.Title) ? "" : " (" + employee.Title.Trim() + ")") + (duties.Length == 0 ? "" : ": " + duties);
        }

        #endregion
    }
}
