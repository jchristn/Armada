namespace Armada.Core.Services.Organization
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
    /// Writes the employees a caller may see, or one subtree of them, as an organization manifest. Built-in employees exist on
    /// every Admiral and are named only as managers. Secrets and secret grants are never written.
    /// </summary>
    internal sealed class ManifestExporter
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ManifestDirectoryServices _Directory;
        private readonly ManifestWorkPlanner _Work;

        #endregion

        #region Constructors-and-Factories

        internal ManifestExporter(DatabaseDriver database, ManifestDirectoryServices directory)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Directory = directory ?? throw new ArgumentNullException(nameof(directory));
            _Work = new ManifestWorkPlanner(database);
        }

        #endregion

        #region Internal-Methods

        internal async Task<ManifestExport> ExportAsync(AuthContext caller, ManifestExportRequest request, CancellationToken token)
        {
            ManifestContext context = await ManifestContext.ReadAsync(_Database, caller, token).ConfigureAwait(false);
            List<Employee> active = context.Employees.Where(e => e.Status != EmployeeStatusEnum.Retired).ToList();
            Employee? root = null;
            if (!String.IsNullOrWhiteSpace(request.RootEmployeeId))
            {
                root = context.Employee(request.RootEmployeeId) ?? throw new KeyNotFoundException("Employee not found: " + request.RootEmployeeId + ". List the employees to see their names and ids.");
                HashSet<string> below = new HashSet<string>((await _Database.Employees.EnumerateSubtreeAsync(context.TenantId, root.Id, token).ConfigureAwait(false)).Select(e => e.Id), StringComparer.Ordinal);
                active = active.Where(e => below.Contains(e.Id)).ToList();
            }

            // A remote employee is an agent at an address with a credential of this Admiral. A file that named only its duties
            // would hire a local employee in its place, on any captain.
            List<Employee> written = active.Where(e => !e.IsBuiltIn && e.RuntimeKind != EmployeeRuntimeKindEnum.Remote).ToList();
            HashSet<string> writtenIds = new HashSet<string>(written.Select(e => e.Id), StringComparer.Ordinal);
            OrganizationManifest manifest = new OrganizationManifest { Name = String.IsNullOrWhiteSpace(request.Name) ? root?.Name : request.Name!.Trim() };
            ManifestExport export = new ManifestExport();
            foreach (Employee remote in active.Where(e => !e.IsBuiltIn && e.RuntimeKind == EmployeeRuntimeKindEnum.Remote).OrderBy(e => e.Name, StringComparer.Ordinal))
                export.Notes.Add(remote.Name + " is a remote employee and is not written: its agent's address and credential belong to this Admiral. Add it where the file is applied with armada remote add.");
            Dictionary<string, Skill> skills = (await _Database.Skills.EnumerateAllAsync(new SkillQuery { TenantId = context.TenantId, MaxResults = CollectionLimits.MaxPageSize }, token).ConfigureAwait(false))
                .ToDictionary(s => s.Id, s => s, StringComparer.Ordinal);
            foreach (Employee employee in TopDown(written))
            {
                Employee? manager = context.Employee(employee.ParentEmployeeId);
                // A manager that is not written must exist where the file is applied: a built-in one does everywhere.
                string? managerName = manager == null ? null : writtenIds.Contains(manager.Id) || manager.IsBuiltIn ? manager.Name : null;
                if (manager != null && managerName == null)
                    export.Notes.Add(employee.Name + " is written at the top of a tree: its manager " + manager.Name + " is outside what was exported.");
                ManifestEmployee entry = await EntryAsync(employee, managerName, context, token).ConfigureAwait(false);
                await AddDirectoryFieldsAsync(entry, employee, skills, export, token).ConfigureAwait(false);
                await _Work.ExportAsync(entry, employee, context, export, token).ConfigureAwait(false);
                manifest.Employees.Add(entry);
            }

            // A connection is written when both teams are: the employee at each end is written, or built in.
            foreach (TeamConnection connection in await _Directory.Connections.ReadAllAsync(context.TenantId, token).ConfigureAwait(false))
            {
                Employee? first = context.Employee(connection.FirstEmployeeId);
                Employee? second = context.Employee(connection.SecondEmployeeId);
                if (first == null || second == null || first.Status == EmployeeStatusEnum.Retired || second.Status == EmployeeStatusEnum.Retired) continue;
                if (!(writtenIds.Contains(first.Id) || first.IsBuiltIn) || !(writtenIds.Contains(second.Id) || second.IsBuiltIn)) continue;
                if (!writtenIds.Contains(first.Id) && !writtenIds.Contains(second.Id)) continue;
                manifest.TeamConnections.Add(new ManifestTeamConnection { Between = new List<string> { first.Name, second.Name }, Reason = connection.Reason });
            }

            export.Text = ManifestYamlWriter.Write(manifest);
            export.EmployeeCount = manifest.Employees.Count;
            export.Notes.Add("Secrets, secret grants, people and ids are never written. Captains, logins, employees, fleets, vessels and pipelines are named by name.");
            return export;
        }

        #endregion

        #region Private-Methods

        private async Task<ManifestEmployee> EntryAsync(Employee employee, string? managerName, ManifestContext context, CancellationToken token)
        {
            ManifestEmployee entry = new ManifestEmployee
            {
                Name = employee.Name,
                Title = employee.Title,
                Description = employee.Description,
                Executive = employee.HasOffice,
                Manager = managerName,
                Shared = employee.Shared,
                Duties = employee.Duties.ToList(),
                PromptTemplate = employee.PromptTemplateName
            };
            if (!ManifestPlanner.IsDutyTemplate(employee.PromptTemplateName))
            {
                PromptTemplate? template = await _Database.PromptTemplates.ReadByNameAsync(employee.PromptTemplateName, token).ConfigureAwait(false);
                if (template != null && !template.IsBuiltIn && template.Content.Trim().Length > 0) entry.Instructions = template.Content;
            }

            ManifestRouting routing = new ManifestRouting
            {
                DefaultCaptain = employee.DefaultCaptainId == null ? null : context.Captain(employee.DefaultCaptainId)?.Name ?? employee.DefaultCaptainId,
                SelectionStrategy = employee.SelectionStrategy,
                PriorityAvailability = employee.PriorityAvailability == EmployeePriorityAvailabilityEnum.FallThrough ? null : employee.PriorityAvailability,
                PriorityExhaustion = employee.PriorityExhaustion == EmployeePriorityExhaustionEnum.Wait ? null : employee.PriorityExhaustion,
                CaptainPriorities = employee.CaptainPriorities.Select(m => Matcher(m, context)).ToList(),
                Ladder = employee.Ladder.Select(m => Matcher(m, context)).ToList(),
                FirstResponseTimeoutMs = employee.FirstResponseTimeoutMs,
                StageBudgetMinutes = employee.StageBudgetMinutes,
                OverrunAction = employee.OverrunAction
            };
            bool any = routing.DefaultCaptain != null || routing.SelectionStrategy != null || routing.PriorityAvailability != null || routing.PriorityExhaustion != null
                || routing.CaptainPriorities.Count > 0 || routing.Ladder.Count > 0 || routing.FirstResponseTimeoutMs != null || routing.StageBudgetMinutes != null || routing.OverrunAction != null;
            entry.Routing = any ? routing : null;

            List<AuthorityItem> items = await _Database.AuthorityItems.EnumerateHeldAsync(context.TenantId, employee.Id, token).ConfigureAwait(false);
            foreach (AuthorityItem item in items.Where(i => i.RevokedUtc == null && (i.ExpiresUtc == null || i.ExpiresUtc > DateTime.UtcNow)).OrderBy(i => i.Kind).ThenBy(i => i.CreatedUtc))
            {
                entry.Authority.Add(new ManifestAuthorityRequest
                {
                    Kind = item.Kind,
                    Scopes = item.Scopes.Select(s => new AuthorityScope(s.Kind, context.ScopeName(s))).ToList(),
                    Delegable = item.Delegable,
                    ParallelLimit = item.ParallelLimit,
                    HeadcountLimit = item.HeadcountLimit,
                    DepthLimit = item.DepthLimit,
                    RetuneLimit = item.RetuneLimit,
                    RetunePeriodHours = item.RetunePeriodHours,
                    TrialRequired = item.TrialRequired,
                    AfterUntrusted = item.AfterUntrusted,
                    RatePerHour = item.RatePerHour,
                    Reason = item.Reason
                });
            }

            return entry;
        }

        private async Task AddDirectoryFieldsAsync(ManifestEmployee entry, Employee employee, Dictionary<string, Skill> skills, ManifestExport export, CancellationToken token)
        {
            entry.Handle = employee.Handle;
            foreach (string id in await _Database.EmployeeSkills.ReadSkillIdsAsync(employee.Id, token).ConfigureAwait(false))
            {
                if (skills.TryGetValue(id, out Skill? skill)) entry.Skills.Add(skill.Name);
            }

            AgentCardOverrides overrides = await _Database.AgentCardOverrides.ReadAsync(employee.Id, token).ConfigureAwait(false);
            entry.Card = ManifestCardFields.ToFields(overrides);
            if (overrides.Skills.Count > 0)
                export.Notes.Add("What is written over the skills on the Agent Card of " + employee.Name + " is not written; an apply keeps it as it is.");
        }

        private static ManifestCaptainMatcher Matcher(EmployeeCaptainPriority priority, ManifestContext context)
        {
            return new ManifestCaptainMatcher
            {
                Captain = priority.CaptainId == null ? null : context.Captain(priority.CaptainId)?.Name ?? priority.CaptainId,
                Login = priority.LoginId == null ? null : context.Login(priority.LoginId)?.Name ?? priority.LoginId,
                Runtime = priority.Runtime,
                Model = priority.Model,
                Endpoint = priority.Endpoint,
                MinimumTier = priority.MinimumTier
            };
        }

        // Managers before their reports, then by name, so that the file reads from the top.
        private static List<Employee> TopDown(List<Employee> employees)
        {
            Dictionary<string, Employee> byId = employees.ToDictionary(e => e.Id, e => e, StringComparer.Ordinal);
            return employees.OrderBy(e =>
            {
                int depth = 0;
                Employee? current = e;
                while (current?.ParentEmployeeId != null && byId.TryGetValue(current.ParentEmployeeId, out current) && depth <= employees.Count) depth++;
                return depth;
            }).ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        #endregion
    }
}
