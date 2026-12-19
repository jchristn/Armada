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
    /// The employees of one tenant with their skills and team connections, read once for a directory answer (AG-3.9).
    /// </summary>
    internal sealed class DirectorySnapshot
    {
        #region Internal-Members

        internal Dictionary<string, Employee> ById { get; } = new Dictionary<string, Employee>(StringComparer.Ordinal);

        internal List<TeamConnection> Connections { get; private set; } = new List<TeamConnection>();

        #endregion

        #region Private-Members

        private readonly Dictionary<string, Skill> _Skills = new Dictionary<string, Skill>(StringComparer.Ordinal);
        private Dictionary<string, List<string>> _Attached = new Dictionary<string, List<string>>(StringComparer.Ordinal);

        #endregion

        #region Internal-Methods

        internal static async Task<DirectorySnapshot> ReadAsync(DatabaseDriver database, string tenantId, CancellationToken token)
        {
            DirectorySnapshot snapshot = new DirectorySnapshot();
            foreach (Employee employee in await database.Employees.EnumerateAsync(ScopedEnumerationFilter.ForTenant(tenantId), null, token).ConfigureAwait(false))
                snapshot.ById[employee.Id] = employee;
            foreach (Skill skill in await database.Skills.EnumerateAllAsync(new SkillQuery { TenantId = tenantId, Active = true, MaxResults = CollectionLimits.MaxPageSize }, token).ConfigureAwait(false))
                snapshot._Skills[skill.Id] = skill;
            snapshot._Attached = await database.EmployeeSkills.ReadByTenantAsync(tenantId, token).ConfigureAwait(false);
            snapshot.Connections = await database.TeamConnections.EnumerateAllAsync(tenantId, token).ConfigureAwait(false);
            return snapshot;
        }

        internal List<Skill> SkillsOf(Employee employee)
        {
            List<Skill> skills = new List<Skill>();
            if (_Attached.TryGetValue(employee.Id, out List<string>? ids))
            {
                foreach (string id in ids)
                {
                    if (_Skills.TryGetValue(id, out Skill? skill)) skills.Add(skill);
                }
            }

            foreach (Skill skill in _Skills.Values.Where(s => s.Reach != SkillReachEnum.Tenant && !String.IsNullOrEmpty(s.ReachEmployeeId)).OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase))
            {
                bool reaches = skill.Reach == SkillReachEnum.Employee
                    ? String.Equals(skill.ReachEmployeeId, employee.Id, StringComparison.Ordinal)
                    : OrganizationLines.InSubtree(ById, employee.Id, skill.ReachEmployeeId!);
                if (reaches && !skills.Any(s => s.Id == skill.Id)) skills.Add(skill);
            }

            return skills;
        }

        internal List<string> TagsOf(Employee employee)
        {
            List<string> tags = new List<string>();
            foreach (DutyEnum duty in employee.Duties.Distinct()) tags.Add(duty.ToString().ToLowerInvariant());
            foreach (Skill skill in SkillsOf(employee))
            {
                if (!String.IsNullOrWhiteSpace(skill.Category)) tags.Add(skill.Category.Trim().ToLowerInvariant());
            }

            return tags.Distinct(StringComparer.Ordinal).ToList();
        }

        internal DirectoryReach ReachFrom(Employee from, Employee to)
        {
            if (String.Equals(from.Id, to.Id, StringComparison.Ordinal)) return new DirectoryReach { Kind = DirectoryReachEnum.Self, Text = "This is you." };
            if (OrganizationLines.Managers(ById, from.Id).Any(m => m.Id == to.Id))
                return new DirectoryReach { Kind = DirectoryReachEnum.Direct, Line = DirectoryLineEnum.Manager, Text = to.Name + " is one of your managers." };
            if (OrganizationLines.Managers(ById, to.Id).Any(m => m.Id == from.Id))
                return new DirectoryReach { Kind = DirectoryReachEnum.Direct, Line = DirectoryLineEnum.Report, Text = to.Name + " is below you." };
            if (to.Shared)
                return new DirectoryReach { Kind = DirectoryReachEnum.Direct, Line = DirectoryLineEnum.Shared, Text = to.Name + " is shared: any organization may give it work." };
            foreach (TeamConnection connection in Connections)
            {
                string? near = null;
                if (OrganizationLines.InSubtree(ById, from.Id, connection.FirstEmployeeId) && OrganizationLines.InSubtree(ById, to.Id, connection.SecondEmployeeId)) near = connection.FirstEmployeeId;
                else if (OrganizationLines.InSubtree(ById, from.Id, connection.SecondEmployeeId) && OrganizationLines.InSubtree(ById, to.Id, connection.FirstEmployeeId)) near = connection.SecondEmployeeId;
                if (near == null) continue;
                string? nearName = ById.TryGetValue(near, out Employee? side) ? side.Name : null;
                return new DirectoryReach
                {
                    Kind = DirectoryReachEnum.Direct,
                    Line = DirectoryLineEnum.TeamConnection,
                    TeamConnectionId = connection.Id,
                    ViaEmployeeId = near,
                    ViaEmployeeName = nearName,
                    Text = "A team connection joins your team (" + (nearName ?? near) + ") with " + to.Name + "'s."
                };
            }

            Employee? common = OrganizationLines.CommonManager(ById, from.Id, to.Id);
            if (common != null)
            {
                return new DirectoryReach
                {
                    Kind = DirectoryReachEnum.ThroughManager,
                    ViaEmployeeId = common.Id,
                    ViaEmployeeName = common.Name,
                    Text = "No line joins you. Go through " + common.Name + ", your common manager, or ask your manager to have the teams connected."
                };
            }

            return new DirectoryReach { Kind = DirectoryReachEnum.Unreachable, Text = to.Name + " is in another organization with no line to yours. A person can connect the two teams." };
        }

        internal DirectoryEntry Entry(Employee employee, DirectoryReach? reach)
        {
            bool full = reach == null || reach.Kind == DirectoryReachEnum.Self || reach.Kind == DirectoryReachEnum.Direct;
            Employee? manager = employee.ParentEmployeeId != null && ById.TryGetValue(employee.ParentEmployeeId, out Employee? m) ? m : null;
            return new DirectoryEntry
            {
                EmployeeId = employee.Id,
                Name = employee.Name,
                Handle = employee.Handle,
                Title = employee.Title,
                Description = full ? employee.Description : null,
                Duties = employee.Duties.Distinct().ToList(),
                Skills = SkillsOf(employee).Select(s => s.Name).ToList(),
                Tags = TagsOf(employee),
                Shared = employee.Shared,
                HasOffice = employee.HasOffice,
                ManagerEmployeeId = employee.ParentEmployeeId,
                ManagerName = manager?.Name,
                Full = full,
                Reach = reach
            };
        }

        #endregion
    }
}
