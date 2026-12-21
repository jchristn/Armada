namespace Armada.Core.Services.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Hiring;

    /// <summary>
    /// Turns a manifest that reads well into the steps an apply runs, checked against the organization: which employees are
    /// hired, changed, moved or retired, which templates and authority come with them, what a run of an employee may do
    /// itself and what a person still has to provide.
    /// </summary>
    internal sealed class ManifestPlanner
    {
        #region Private-Members

        private const int _ShownLength = 200;
        private readonly DatabaseDriver _Database;
        private readonly AuthorityService _Authority;
        private readonly ManifestWorkPlanner _Work;

        #endregion

        #region Constructors-and-Factories

        internal ManifestPlanner(DatabaseDriver database, AuthorityService authority)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Authority = authority ?? throw new ArgumentNullException(nameof(authority));
            _Work = new ManifestWorkPlanner(database);
        }

        #endregion

        #region Internal-Methods

        internal async Task<List<ManifestPlannedStep>> PlanAsync(AuthContext caller, ManifestDocument document, ManifestApplyRequest request, ManifestContext context, ManifestChecklistBuilder checklist, CancellationToken token)
        {
            OrganizationManifest manifest = document.Manifest!;
            HashSet<string> only = new HashSet<string>(request.Only.Where(n => !String.IsNullOrWhiteSpace(n)).Select(n => n.Trim()), StringComparer.OrdinalIgnoreCase);
            foreach (string name in only.Where(n => !manifest.Employees.Any(e => String.Equals(e.Name, n, StringComparison.OrdinalIgnoreCase))))
                document.Error("", "Only names " + name + ", which the manifest does not hold.");
            List<Skill> skills = (await _Database.Skills.EnumerateAllAsync(new SkillQuery { TenantId = context.TenantId, MaxResults = CollectionLimits.MaxPageSize }, token).ConfigureAwait(false))
                .Where(s => ScopedVisibility.CanView(caller, s.Scope, s.TenantId, s.UserId)).ToList();
            await CheckReferencesAsync(document, manifest, context, token).ConfigureAwait(false);
            if (!document.Valid) return new List<ManifestPlannedStep>();

            List<ManifestPlannedStep> templates = new List<ManifestPlannedStep>();
            List<ManifestPlannedStep> creates = new List<ManifestPlannedStep>();
            List<ManifestPlannedStep> changes = new List<ManifestPlannedStep>();
            List<ManifestPlannedStep> moves = new List<ManifestPlannedStep>();
            List<ManifestPlannedStep> retires = new List<ManifestPlannedStep>();
            List<ManifestPlannedStep> grants = new List<ManifestPlannedStep>();
            List<ManifestPlannedStep> directory = new List<ManifestPlannedStep>();
            foreach (int index in TopDown(manifest))
            {
                ManifestEmployee entry = manifest.Employees[index];
                if (only.Count > 0 && !only.Contains(entry.Name)) continue;
                string path = "employees[" + index + "]";
                int line = document.LineOf(path);
                Employee? existing = context.Employee(entry.Name);
                if (existing == null && entry.Retired) continue;

                string? templateName = await PlanTemplateAsync(caller, entry, existing, path, line, templates, token).ConfigureAwait(false);
                if (existing == null)
                {
                    creates.Add(PlanCreate(document, entry, path, line, templateName, context, checklist));
                }
                else if (existing.Status == EmployeeStatusEnum.Retired)
                {
                    if (!entry.Retired)
                        changes.Add(Refused(ManifestStepKindEnum.Change, entry, existing, line, existing.Name + " is retired. A manifest does not bring it back: restore it first (armada employee restore), or give the entry another name."));
                }
                else if (entry.Retired)
                {
                    retires.Add(existing.IsBuiltIn
                        ? Refused(ManifestStepKindEnum.Retire, entry, existing, line, "A built-in employee cannot be retired.")
                        : new ManifestPlannedStep(Step(ManifestStepKindEnum.Retire, entry, existing, line), entry));
                }
                else
                {
                    if (entry.Executive != existing.HasOffice)
                        changes.Add(Refused(ManifestStepKindEnum.Change, entry, existing, line, existing.Name + (existing.HasOffice ? " is an executive, and the manifest" : " is no executive, and the manifest") + " says otherwise. A manifest cannot change that; a person does it on the employee's page."));
                    ManifestPlannedStep? change = PlanChange(document, entry, existing, path, line, templateName, context, checklist);
                    if (change != null) changes.Add(change);
                    string? manager = String.IsNullOrWhiteSpace(entry.Manager) ? null : entry.Manager.Trim();
                    Employee? currentManager = context.Employee(existing.ParentEmployeeId);
                    bool sameManager = manager == null ? existing.ParentEmployeeId == null : currentManager != null && String.Equals(currentManager.Id, context.Employee(manager)?.Id, StringComparison.Ordinal);
                    if (!sameManager && (manager != null || document.Has(path + ".manager")))
                    {
                        ManifestPlannedStep move = new ManifestPlannedStep(Step(ManifestStepKindEnum.Move, entry, existing, line), entry) { ManagerName = manager };
                        move.Step.Changes.Add(new ManifestFieldChange { Field = "manager", Before = currentManager?.Name ?? existing.ParentEmployeeId, After = manager });
                        moves.Add(move);
                    }
                }

                if (!entry.Retired && (existing == null || existing.Status != EmployeeStatusEnum.Retired))
                {
                    await PlanDirectoryAsync(document, entry, existing, path, line, skills, checklist, directory, token).ConfigureAwait(false);
                    await _Work.PlanAsync(document, entry, existing, path, context, directory, token).ConfigureAwait(false);
                }

                await PlanGrantsAsync(document, request, entry, existing, path, line, context, checklist, grants, token).ConfigureAwait(false);
            }

            List<ManifestPlannedStep> connections = await PlanConnectionsAsync(document, manifest, only, context, token).ConfigureAwait(false);
            List<ManifestPlannedStep> steps = templates.Concat(creates).Concat(changes).Concat(moves).Concat(directory).Concat(retires.AsEnumerable().Reverse()).Concat(connections).Concat(grants).ToList();
            for (int index = 0; index < steps.Count; index++) steps[index].Step.Order = index + 1;
            if (CallerKinds.IsRun(caller)) await MarkRequestsAsync(caller, steps, context, token).ConfigureAwait(false);
            else if (!CallerKinds.IsPerson(caller))
            {
                foreach (ManifestPlannedStep step in steps.Where(s => s.Draft != null && s.Draft.HasOffice && s.Step.Outcome == ManifestStepOutcomeEnum.Planned))
                {
                    step.Step.Outcome = ManifestStepOutcomeEnum.Refused;
                    step.Step.Message = "Only a signed-in person creates an executive.";
                    checklist.Add(ManifestChecklistKindEnum.Executive, "Sign in and apply the manifest again to create the executive " + step.Entry.Name + ".", new[] { step.Entry.Name });
                }
            }

            return steps;
        }

        #endregion

        #region Private-Methods

        // What an employee template gives an entry that leaves a field out: the same defaults a hire from it gets.
        private static void FillFromTemplate(ManifestEmployee entry, EmployeeTemplate template)
        {
            if (entry.Title == null && !String.IsNullOrWhiteSpace(template.Title)) entry.Title = template.Title;
            if (entry.Description == null && !String.IsNullOrWhiteSpace(template.Description)) entry.Description = template.Description;
            if (entry.Duties.Count == 0) entry.Duties.AddRange(template.Duties.Distinct());
            if (entry.Instructions == null && entry.PromptTemplate == null)
            {
                if (!String.IsNullOrWhiteSpace(template.Instructions)) entry.Instructions = template.Instructions;
                else if (!String.IsNullOrWhiteSpace(template.PromptTemplateName)) entry.PromptTemplate = template.PromptTemplateName;
            }
        }

        private async Task CheckReferencesAsync(ManifestDocument document, OrganizationManifest manifest, ManifestContext context, CancellationToken token)
        {
            HashSet<string> inFile = new HashSet<string>(manifest.Employees.Select(e => e.Name), StringComparer.OrdinalIgnoreCase);
            HashSet<string> handles = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < manifest.Employees.Count; index++)
            {
                ManifestEmployee entry = manifest.Employees[index];
                string path = "employees[" + index + "]";
                if (!String.IsNullOrWhiteSpace(entry.Template))
                {
                    EmployeeTemplate? template = await EmployeeTemplateService.FindAsync(_Database, context.TenantId, entry.Template, token).ConfigureAwait(false);
                    if (template == null) document.Error(path + ".template", "Employee template " + entry.Template + " does not exist. Name one from armada employee-template list, or import it first.");
                    else FillFromTemplate(entry, template);
                }

                CheckDirectoryFields(document, entry, path, context, handles);
                ManifestWorkPlanner.CheckFields(document, entry, path, context);
                if (!String.IsNullOrWhiteSpace(entry.Manager) && !inFile.Contains(entry.Manager))
                {
                    Employee? manager = context.Employee(entry.Manager);
                    if (manager == null) document.Error(path + ".manager", "Manager " + entry.Manager + " is neither in the manifest nor in this organization. Add it to the file, or name another manager.");
                    else if (manager.Status == EmployeeStatusEnum.Retired) document.Error(path + ".manager", "Manager " + entry.Manager + " is retired. Name another manager.");
                }

                if (entry.Instructions == null && !String.IsNullOrWhiteSpace(entry.PromptTemplate) && !IsDutyTemplate(entry.PromptTemplate)
                    && await _Database.PromptTemplates.ReadByNameAsync(entry.PromptTemplate.Trim(), token).ConfigureAwait(false) == null)
                    document.Error(path + ".promptTemplate", "Prompt template " + entry.PromptTemplate + " does not exist on this Admiral. Add instructions with its text, or name another template.");
                if (entry.Instructions != null && entry.Instructions.Trim().Length == 0)
                    document.Error(path + ".instructions", "instructions is empty. Leave it out to keep the template as it is.");
            }

            if (manifest.TeamConnections.Count > OrganizationManifest.MaxTeamConnections) document.Error("teamConnections", "A manifest holds at most " + OrganizationManifest.MaxTeamConnections + " team connections.");
            for (int index = 0; index < manifest.TeamConnections.Count; index++)
            {
                foreach (string name in manifest.TeamConnections[index].Between.Where(n => n.Length > 0 && !inFile.Contains(n) && context.Employee(n) == null))
                    document.Error("teamConnections[" + index + "].between", "Team connection names " + name + ", which is neither in the manifest nor in this organization.");
                List<string> between = manifest.TeamConnections[index].Between.Where(n => n.Length > 0).ToList();
                if (between.Count != 2 || String.Equals(between[0], between[1], StringComparison.OrdinalIgnoreCase))
                    document.Error("teamConnections[" + index + "].between", "A team connection names two different employees, the tops of the two teams.");
            }
        }

        // The handle, skills and card of an entry: a handle has its shape and is free, each card field is known.
        private static void CheckDirectoryFields(ManifestDocument document, ManifestEmployee entry, string path, ManifestContext context, HashSet<string> handles)
        {
            Employee? existing = context.Employee(entry.Name);
            if (!String.IsNullOrWhiteSpace(entry.Handle))
            {
                string handle = entry.Handle.Trim();
                Employee? holder = context.Employees.FirstOrDefault(e => String.Equals(e.Handle, handle, StringComparison.Ordinal));
                if (!EmployeeHandles.IsValid(handle)) document.Error(path + ".handle", "A handle is " + EmployeeHandles.Shape + ": " + handle + ".");
                else if (!handles.Add(handle)) document.Error(path + ".handle", "Two employees of the manifest have the handle " + handle + ".");
                else if (existing != null && !String.Equals(existing.Handle, handle, StringComparison.Ordinal))
                    document.Error(path + ".handle", existing.Name + " has the handle " + existing.Handle + ", and a handle does not change. Write that one or leave handle out.");
                else if (existing == null && holder != null) document.Error(path + ".handle", "The handle " + handle + " belongs to " + holder.Name + ". Choose another one.");
            }

            if (entry.Skills.Count > EmployeeSkillsRequest.MaxSkills) document.Error(path + ".skills", "An employee has at most " + EmployeeSkillsRequest.MaxSkills + " skills.");
            if (entry.Authority.Count > OrganizationManifest.MaxAuthorityAsks) document.Error(path + ".authority", "An employee asks for at most " + OrganizationManifest.MaxAuthorityAsks + " authority items.");
            foreach (string key in entry.Card.Keys.Where(k => !ManifestCardFields.IsKnown(k)))
                document.Error(path + ".card." + key, "An Agent Card has no field " + key + ". The fields are " + String.Join(", ", ManifestCardFields.Names) + ".");
        }

        private static Skill? FindSkill(List<Skill> skills, string reference)
        {
            string wanted = reference.Trim();
            return skills.FirstOrDefault(s => String.Equals(s.Id, wanted, StringComparison.Ordinal))
                ?? skills.FirstOrDefault(s => String.Equals(s.Name, wanted, StringComparison.OrdinalIgnoreCase));
        }

        // The skills and the card of an entry, each one step when it changes what the employee has. A skill this Admiral does not
        // have goes on the checklist, as a captain does, and then nothing the employee has is taken away, since the file may mean it.
        private async Task PlanDirectoryAsync(ManifestDocument document, ManifestEmployee entry, Employee? existing, string path, int line, List<Skill> skills, ManifestChecklistBuilder checklist, List<ManifestPlannedStep> directory, CancellationToken token)
        {
            if (document.Has(path + ".skills") && (existing != null || entry.Skills.Count > 0))
            {
                List<string> held = existing == null ? new List<string>() : await _Database.EmployeeSkills.ReadSkillIdsAsync(existing.Id, token).ConfigureAwait(false);
                List<string> wanted = new List<string>();
                bool missing = false;
                foreach (string reference in entry.Skills)
                {
                    Skill? skill = FindSkill(skills, reference);
                    if (skill != null)
                    {
                        wanted.Add(skill.Id);
                        continue;
                    }

                    missing = true;
                    checklist.Skill(reference, entry.Name);
                }

                wanted = (missing ? held.Concat(wanted) : wanted).Distinct(StringComparer.Ordinal).ToList();
                if (!new HashSet<string>(held, StringComparer.Ordinal).SetEquals(wanted))
                {
                    ManifestStep step = Step(ManifestStepKindEnum.SetSkills, entry, existing, line);
                    Add(step, "skills", held.Count == 0 ? null : SkillNames(skills, held), wanted.Count == 0 ? null : SkillNames(skills, wanted));
                    directory.Add(new ManifestPlannedStep(step, entry) { SkillIds = wanted });
                }
            }

            if (document.Has(path + ".card") && (existing != null || entry.Card.Count > 0))
            {
                AgentCardOverrides current = existing == null ? new AgentCardOverrides() : await _Database.AgentCardOverrides.ReadAsync(existing.Id, token).ConfigureAwait(false);
                AgentCardOverrides wanted = ManifestCardFields.ToOverrides(entry.Card, current);
                Dictionary<string, string> before = ManifestCardFields.ToFields(current);
                Dictionary<string, string> after = ManifestCardFields.ToFields(wanted);
                ManifestStep step = Step(ManifestStepKindEnum.SetCard, entry, existing, line);
                foreach (string field in ManifestCardFields.Names)
                {
                    string? was = before.TryGetValue(field, out string? b) ? b : null;
                    string? will = after.TryGetValue(field, out string? a) ? a : null;
                    if (!String.Equals(was, will, StringComparison.Ordinal)) Add(step, "card." + field, Shown(was), Shown(will));
                }

                if (step.Changes.Count > 0) directory.Add(new ManifestPlannedStep(step, entry) { Card = wanted });
            }
        }

        private static string SkillNames(List<Skill> skills, List<string> ids)
        {
            return String.Join(", ", ids.Select(id => skills.FirstOrDefault(s => s.Id == id)?.Name ?? id));
        }

        // A connection the organization lacks between two teams the manifest names. With Only, those that touch a named employee.
        private async Task<List<ManifestPlannedStep>> PlanConnectionsAsync(ManifestDocument document, OrganizationManifest manifest, HashSet<string> only, ManifestContext context, CancellationToken token)
        {
            List<ManifestPlannedStep> steps = new List<ManifestPlannedStep>();
            for (int index = 0; index < manifest.TeamConnections.Count; index++)
            {
                ManifestTeamConnection connection = manifest.TeamConnections[index];
                List<string> between = connection.Between.Where(n => n.Length > 0).ToList();
                if (only.Count > 0 && !between.Any(only.Contains)) continue;
                Employee? first = context.Employee(between[0]);
                Employee? second = context.Employee(between[1]);
                if (first != null && second != null && await _Database.TeamConnections.ReadPairAsync(context.TenantId, first.Id, second.Id, token).ConfigureAwait(false) != null) continue;
                ManifestEmployee entry = manifest.Employees.FirstOrDefault(e => String.Equals(e.Name, between[0], StringComparison.OrdinalIgnoreCase)) ?? new ManifestEmployee { Name = between[0] };
                ManifestStep step = Step(ManifestStepKindEnum.ConnectTeams, entry, first, document.LineOf("teamConnections[" + index + "]"));
                Add(step, "teamConnection", null, (first?.Name ?? between[0]) + " and " + (second?.Name ?? between[1]) + (String.IsNullOrWhiteSpace(connection.Reason) ? "" : ": " + connection.Reason!.Trim()));
                steps.Add(new ManifestPlannedStep(step, entry) { Connection = connection });
            }

            return steps;
        }

        // Managers before their reports, so that a hire finds its manager.
        private static List<int> TopDown(OrganizationManifest manifest)
        {
            Dictionary<string, int> byName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < manifest.Employees.Count; index++) byName[manifest.Employees[index].Name] = index;
            List<KeyValuePair<int, int>> depths = new List<KeyValuePair<int, int>>();
            for (int index = 0; index < manifest.Employees.Count; index++)
            {
                int depth = 0;
                string? manager = manifest.Employees[index].Manager;
                while (!String.IsNullOrWhiteSpace(manager) && byName.TryGetValue(manager, out int above) && depth <= manifest.Employees.Count)
                {
                    depth++;
                    manager = manifest.Employees[above].Manager;
                }

                depths.Add(new KeyValuePair<int, int>(index, depth));
            }

            return depths.OrderBy(d => d.Value).ThenBy(d => d.Key).Select(d => d.Key).ToList();
        }

        private async Task<string?> PlanTemplateAsync(AuthContext caller, ManifestEmployee entry, Employee? existing, string path, int line, List<ManifestPlannedStep> templates, CancellationToken token)
        {
            if (entry.Instructions == null) return String.IsNullOrWhiteSpace(entry.PromptTemplate) ? null : entry.PromptTemplate.Trim();
            string name = !String.IsNullOrWhiteSpace(entry.PromptTemplate) ? entry.PromptTemplate.Trim()
                : existing != null && !IsDutyTemplate(existing.PromptTemplateName) ? existing.PromptTemplateName
                : "custom." + Slug(entry.Name);
            PromptTemplate? template = await _Database.PromptTemplates.ReadByNameAsync(name, token).ConfigureAwait(false);
            if (template != null && String.Equals(template.Content, entry.Instructions, StringComparison.Ordinal)) return name;
            if (templates.Any(t => String.Equals(t.TemplateName, name, StringComparison.Ordinal)))
            {
                ManifestPlannedStep same = templates.First(t => String.Equals(t.TemplateName, name, StringComparison.Ordinal));
                if (!String.Equals(same.TemplateContent, entry.Instructions, StringComparison.Ordinal))
                    templates.Add(Refused(template == null ? ManifestStepKindEnum.CreateTemplate : ManifestStepKindEnum.ChangeTemplate, entry, existing, line, "Prompt template " + name + " gets other instructions from " + same.Entry.Name + ". Give one of them its own promptTemplate."));
                return name;
            }

            ManifestStep step = Step(template == null ? ManifestStepKindEnum.CreateTemplate : ManifestStepKindEnum.ChangeTemplate, entry, existing, line);
            step.Changes.Add(new ManifestFieldChange { Field = "instructions", Before = Shown(template?.Content), After = Shown(entry.Instructions) });
            ManifestPlannedStep planned = new ManifestPlannedStep(step, entry) { TemplateName = name, TemplateContent = entry.Instructions };
            if (template != null && (template.IsBuiltIn || IsDutyTemplate(name)))
            {
                step.Outcome = ManifestStepOutcomeEnum.Refused;
                step.Message = "Prompt template " + name + " ships with Armada and a manifest does not change it. Name the employee's own promptTemplate.";
            }
            else if (template != null && !ScopedVisibility.CanEdit(caller, template.Scope, template.TenantId, template.UserId))
            {
                step.Outcome = ManifestStepOutcomeEnum.Refused;
                step.Message = "You may not change prompt template " + name + ". Name another promptTemplate.";
            }

            templates.Add(planned);
            return name;
        }

        private ManifestPlannedStep PlanCreate(ManifestDocument document, ManifestEmployee entry, string path, int line, string? templateName, ManifestContext context, ManifestChecklistBuilder checklist)
        {
            ManifestStep step = Step(ManifestStepKindEnum.Create, entry, null, line);
            List<DutyEnum> duties = entry.Duties.Count > 0 ? entry.Duties.ToList() : new List<DutyEnum> { DutyEnum.General };
            Employee draft = new Employee
            {
                Name = entry.Name,
                Title = Empty(entry.Title),
                Description = Empty(entry.Description),
                Shared = entry.Shared,
                HasOffice = entry.Executive,
                Duties = duties,
                Handle = String.IsNullOrWhiteSpace(entry.Handle) ? null : entry.Handle.Trim(),
                PromptTemplateName = templateName ?? DutyCatalog.For(duties[0]).PromptTemplateName ?? DutyCatalog.For(DutyEnum.Build).PromptTemplateName!
            };
            ManifestPlannedStep planned = new ManifestPlannedStep(step, entry) { Draft = draft, ManagerName = String.IsNullOrWhiteSpace(entry.Manager) ? null : entry.Manager.Trim() };
            try
            {
                ApplyRouting(document, entry, path, draft, null, context, checklist);
            }
            catch (ArgumentOutOfRangeException ex)
            {
                step.Outcome = ManifestStepOutcomeEnum.Refused;
                step.Message = ex.Message;
            }

            Add(step, "title", null, draft.Title);
            Add(step, "handle", null, draft.Handle);
            Add(step, "description", null, Shown(draft.Description));
            Add(step, "manager", null, planned.ManagerName);
            Add(step, "duties", null, String.Join(", ", draft.Duties));
            Add(step, "promptTemplate", null, draft.PromptTemplateName);
            if (draft.Shared) Add(step, "shared", null, "true");
            if (draft.HasOffice) Add(step, "executive", null, "true");
            Add(step, "routing.defaultCaptain", null, context.Captain(draft.DefaultCaptainId)?.Name);
            if (draft.CaptainPriorities.Count > 0) Add(step, "routing.captainPriorities", null, Describe(draft.CaptainPriorities, context));
            if (draft.Ladder.Count > 0) Add(step, "routing.ladder", null, Describe(draft.Ladder, context));
            return planned;
        }

        private ManifestPlannedStep? PlanChange(ManifestDocument document, ManifestEmployee entry, Employee existing, string path, int line, string? templateName, ManifestContext context, ManifestChecklistBuilder checklist)
        {
            ManifestStep step = Step(ManifestStepKindEnum.Change, entry, existing, line);
            EmployeeUpdateRequest update = new EmployeeUpdateRequest();
            if (document.Has(path + ".title") && !Same(existing.Title, entry.Title))
            {
                update.Title = entry.Title ?? "";
                Add(step, "title", existing.Title, Empty(entry.Title));
            }

            if (document.Has(path + ".description") && !Same(existing.Description, entry.Description))
            {
                update.Description = entry.Description ?? "";
                Add(step, "description", Shown(existing.Description), Shown(Empty(entry.Description)));
            }

            if (document.Has(path + ".shared") && existing.Shared != entry.Shared)
            {
                update.Shared = entry.Shared;
                Add(step, "shared", existing.Shared ? "true" : "false", entry.Shared ? "true" : "false");
            }

            // Duties are stored without an order, so the order in the file is no change.
            if (entry.Duties.Count > 0 && !entry.Duties.ToHashSet().SetEquals(existing.Duties))
            {
                update.Duties = entry.Duties.ToList();
                Add(step, "duties", String.Join(", ", existing.Duties), String.Join(", ", entry.Duties));
            }

            if (templateName != null && !String.Equals(templateName, existing.PromptTemplateName, StringComparison.Ordinal))
            {
                update.PromptTemplateName = templateName;
                Add(step, "promptTemplate", existing.PromptTemplateName, templateName);
            }

            Employee desired = new Employee
            {
                DefaultCaptainId = existing.DefaultCaptainId,
                CaptainPriorities = existing.CaptainPriorities.ToList(),
                Ladder = existing.Ladder.ToList(),
                SelectionStrategy = existing.SelectionStrategy,
                PriorityAvailability = existing.PriorityAvailability,
                PriorityExhaustion = existing.PriorityExhaustion,
                OverrunAction = existing.OverrunAction
            };
            try
            {
                desired.FirstResponseTimeoutMs = existing.FirstResponseTimeoutMs;
                desired.StageBudgetMinutes = existing.StageBudgetMinutes;
                ApplyRouting(document, entry, path, desired, existing, context, checklist);
            }
            catch (ArgumentOutOfRangeException ex)
            {
                step.Outcome = ManifestStepOutcomeEnum.Refused;
                step.Message = ex.Message;
            }

            if (!String.Equals(desired.DefaultCaptainId, existing.DefaultCaptainId, StringComparison.Ordinal))
            {
                update.DefaultCaptainId = desired.DefaultCaptainId;
                update.DefaultCaptainIdPresent = true;
                Add(step, "routing.defaultCaptain", context.Captain(existing.DefaultCaptainId)?.Name ?? existing.DefaultCaptainId, context.Captain(desired.DefaultCaptainId)?.Name);
            }

            if (Describe(desired.CaptainPriorities, context) != Describe(existing.CaptainPriorities, context))
            {
                update.CaptainPriorities = desired.CaptainPriorities;
                Add(step, "routing.captainPriorities", Describe(existing.CaptainPriorities, context), Describe(desired.CaptainPriorities, context));
            }

            if (Describe(desired.Ladder, context) != Describe(existing.Ladder, context))
            {
                update.Ladder = desired.Ladder;
                Add(step, "routing.ladder", Describe(existing.Ladder, context), Describe(desired.Ladder, context));
            }

            if (desired.SelectionStrategy != existing.SelectionStrategy)
            {
                update.SelectionStrategy = desired.SelectionStrategy;
                update.SelectionStrategyPresent = true;
                Add(step, "routing.selectionStrategy", existing.SelectionStrategy?.ToString(), desired.SelectionStrategy?.ToString());
            }

            if (desired.PriorityAvailability != existing.PriorityAvailability)
            {
                update.PriorityAvailability = desired.PriorityAvailability;
                Add(step, "routing.priorityAvailability", existing.PriorityAvailability.ToString(), desired.PriorityAvailability.ToString());
            }

            if (desired.PriorityExhaustion != existing.PriorityExhaustion)
            {
                update.PriorityExhaustion = desired.PriorityExhaustion;
                Add(step, "routing.priorityExhaustion", existing.PriorityExhaustion.ToString(), desired.PriorityExhaustion.ToString());
            }

            if (desired.FirstResponseTimeoutMs != existing.FirstResponseTimeoutMs)
            {
                update.FirstResponseTimeoutMs = desired.FirstResponseTimeoutMs;
                update.FirstResponseTimeoutMsPresent = true;
                Add(step, "routing.firstResponseTimeoutMs", existing.FirstResponseTimeoutMs?.ToString(), desired.FirstResponseTimeoutMs?.ToString());
            }

            if (desired.StageBudgetMinutes != existing.StageBudgetMinutes)
            {
                update.StageBudgetMinutes = desired.StageBudgetMinutes;
                update.StageBudgetMinutesPresent = true;
                Add(step, "routing.stageBudgetMinutes", existing.StageBudgetMinutes?.ToString(), desired.StageBudgetMinutes?.ToString());
            }

            if (desired.OverrunAction != existing.OverrunAction)
            {
                update.OverrunAction = desired.OverrunAction;
                update.OverrunActionPresent = true;
                Add(step, "routing.overrunAction", existing.OverrunAction?.ToString(), desired.OverrunAction?.ToString());
            }

            if (step.Changes.Count == 0 && step.Outcome == ManifestStepOutcomeEnum.Planned) return null;
            return new ManifestPlannedStep(step, entry) { Update = update };
        }

        // Sets the routing the manifest writes on an employee. A captain or login this Admiral lacks is left out and goes on the checklist.
        private static void ApplyRouting(ManifestDocument document, ManifestEmployee entry, string path, Employee target, Employee? existing, ManifestContext context, ManifestChecklistBuilder checklist)
        {
            ManifestRouting? routing = entry.Routing;
            if (routing == null) return;
            string at = path + ".routing";
            bool create = existing == null;
            if (create || document.Has(at + ".defaultCaptain"))
            {
                if (String.IsNullOrWhiteSpace(routing.DefaultCaptain)) target.DefaultCaptainId = null;
                else
                {
                    Captain? captain = context.Captain(routing.DefaultCaptain);
                    if (captain != null) target.DefaultCaptainId = captain.Id;
                    else checklist.Captain(routing.DefaultCaptain, entry.Name);
                }
            }

            if (create || document.Has(at + ".captainPriorities")) target.CaptainPriorities = Matchers(routing.CaptainPriorities, entry, context, checklist);
            if (create || document.Has(at + ".ladder")) target.Ladder = Matchers(routing.Ladder, entry, context, checklist);
            if (create || document.Has(at + ".selectionStrategy")) target.SelectionStrategy = routing.SelectionStrategy;
            if (routing.PriorityAvailability.HasValue) target.PriorityAvailability = routing.PriorityAvailability.Value;
            if (routing.PriorityExhaustion.HasValue) target.PriorityExhaustion = routing.PriorityExhaustion.Value;
            if (create || document.Has(at + ".firstResponseTimeoutMs")) target.FirstResponseTimeoutMs = routing.FirstResponseTimeoutMs;
            if (create || document.Has(at + ".stageBudgetMinutes")) target.StageBudgetMinutes = routing.StageBudgetMinutes;
            if (create || document.Has(at + ".overrunAction")) target.OverrunAction = routing.OverrunAction;
        }

        private static List<EmployeeCaptainPriority> Matchers(List<ManifestCaptainMatcher> rows, ManifestEmployee entry, ManifestContext context, ManifestChecklistBuilder checklist)
        {
            List<EmployeeCaptainPriority> matchers = new List<EmployeeCaptainPriority>();
            foreach (ManifestCaptainMatcher row in rows)
            {
                EmployeeCaptainPriority matcher = new EmployeeCaptainPriority { Runtime = row.Runtime, Model = row.Model, Endpoint = row.Endpoint, MinimumTier = row.MinimumTier };
                if (!String.IsNullOrWhiteSpace(row.Captain))
                {
                    Captain? captain = context.Captain(row.Captain);
                    if (captain == null)
                    {
                        checklist.Captain(row.Captain, entry.Name);
                        continue;
                    }

                    matcher.CaptainId = captain.Id;
                }

                if (!String.IsNullOrWhiteSpace(row.Login))
                {
                    RuntimeLogin? login = context.Login(row.Login);
                    if (login == null)
                    {
                        checklist.Login(row.Login, entry.Name);
                        continue;
                    }

                    matcher.LoginId = login.Id;
                }

                matchers.Add(matcher);
            }

            return matchers;
        }

        private async Task PlanGrantsAsync(ManifestDocument document, ManifestApplyRequest request, ManifestEmployee entry, Employee? existing, string path, int line, ManifestContext context, ManifestChecklistBuilder checklist, List<ManifestPlannedStep> grants, CancellationToken token)
        {
            if (entry.Authority.Count == 0 || entry.Retired) return;
            List<AuthorityItem> held = existing == null ? new List<AuthorityItem>()
                : (await _Database.AuthorityItems.EnumerateHeldAsync(context.TenantId, existing.Id, token).ConfigureAwait(false))
                    .Where(i => i.RevokedUtc == null && (i.ExpiresUtc == null || i.ExpiresUtc > DateTime.UtcNow)).ToList();
            foreach (ManifestAuthorityRequest wanted in entry.Authority.Where(a => a.Kind.HasValue))
            {
                List<AuthorityScope> scopes = wanted.Scopes.Select(s => new AuthorityScope(s.Kind, context.ScopeId(s))).ToList();
                if (held.Any(i => i.Kind == wanted.Kind!.Value && SameScopes(i.Scopes, scopes))) continue;
                string text = "Grant " + wanted.Kind + " to " + entry.Name + (scopes.Count > 0 ? " for " + String.Join(", ", scopes.Select(s => s.Kind + "=" + s.Value)) : "") + ".";
                if (!request.GrantAuthority)
                {
                    string command = "armada authority grant \"" + entry.Name + "\" " + wanted.Kind + String.Concat(wanted.Scopes.Select(s => " --scope " + s.Kind + "=" + s.Value))
                        + (wanted.Delegable ? " --delegable" : "") + Limit("--parallel", wanted.ParallelLimit) + Limit("--headcount", wanted.HeadcountLimit) + Limit("--depth", wanted.DepthLimit)
                        + Limit("--retunes", wanted.RetuneLimit) + Limit("--retune-hours", wanted.RetunePeriodHours) + (wanted.TrialRequired ? " --trial-required" : "")
                        + Limit("--rate", wanted.RatePerHour) + (wanted.AfterUntrusted ? " --after-untrusted" : "") + (String.IsNullOrWhiteSpace(wanted.Reason) ? "" : " --reason \"" + wanted.Reason + "\"");
                    checklist.Add(ManifestChecklistKindEnum.Authority, text, new[] { entry.Name }, command);
                    continue;
                }

                ManifestStep step = Step(ManifestStepKindEnum.GrantAuthority, entry, existing, line);
                step.Changes.Add(new ManifestFieldChange { Field = "authority", After = text });
                grants.Add(new ManifestPlannedStep(step, entry)
                {
                    Grant = new AuthorityGrantRequest
                    {
                        Kind = wanted.Kind,
                        Scopes = wanted.Scopes.Select(s => new AuthorityScope(s.Kind, s.Value)).ToList(),
                        Delegable = wanted.Delegable,
                        ParallelLimit = wanted.ParallelLimit,
                        HeadcountLimit = wanted.HeadcountLimit,
                        DepthLimit = wanted.DepthLimit,
                        RetuneLimit = wanted.RetuneLimit,
                        RetunePeriodHours = wanted.RetunePeriodHours,
                        TrialRequired = wanted.TrialRequired,
                        AfterUntrusted = wanted.AfterUntrusted,
                        RatePerHour = wanted.RatePerHour,
                        Reason = String.IsNullOrWhiteSpace(wanted.Reason) ? "Asked for by an organization manifest." : wanted.Reason
                    }
                });
            }
        }

        // What a run of an employee may not do itself waits for a person, with the reason the authority check gives.
        private async Task MarkRequestsAsync(AuthContext caller, List<ManifestPlannedStep> steps, ManifestContext context, CancellationToken token)
        {
            foreach (ManifestPlannedStep step in steps.Where(s => s.Step.Outcome == ManifestStepOutcomeEnum.Planned))
            {
                string? refusal = null;
                switch (step.Step.Kind)
                {
                    case ManifestStepKindEnum.Create:
                        refusal = step.Draft!.HasOffice ? "Only a signed-in person creates an executive."
                            : steps.Any(s => (s.Step.Kind == ManifestStepKindEnum.CreateTemplate || s.Step.Kind == ManifestStepKindEnum.ChangeTemplate) && ReferenceEquals(s.Entry, step.Entry))
                            ? "Its instructions wait for a person, because only a person changes prompt templates from a manifest."
                            : TakesMoreThanAHire(step.Draft) ? "It is shared, or sets routing that a hire does not take (ladder, strategies or budgets), so a person applies it."
                            : await CheckHireAsync(caller, step.Draft, NearestExisting(step.ManagerName, steps, context), token).ConfigureAwait(false);
                        break;
                    case ManifestStepKindEnum.Change:
                        refusal = ChangesDefinition(step.Step) ? "It changes a definition, and a manifest carries no evidence and no diff a person accepted. Use retune_employee, or let a person apply it."
                            : await CheckAsync(caller, "update_employee", new { employeeId = step.Step.EmployeeId, shared = step.Update?.Shared }, token).ConfigureAwait(false);
                        break;
                    case ManifestStepKindEnum.Move:
                        refusal = await CheckAsync(caller, "update_employee", new { employeeId = step.Step.EmployeeId, parentEmployeeId = context.Employee(step.ManagerName)?.Id }, token).ConfigureAwait(false);
                        break;
                    case ManifestStepKindEnum.Retire:
                        refusal = await CheckAsync(caller, "retire_employee", new { employeeId = step.Step.EmployeeId }, token).ConfigureAwait(false);
                        break;
                    case ManifestStepKindEnum.GrantAuthority:
                        refusal = "Only a person grants authority.";
                        break;
                    case ManifestStepKindEnum.SetSkills:
                    case ManifestStepKindEnum.SetCard:
                        if (steps.Any(s => s.Step.Kind == ManifestStepKindEnum.Create && s.Step.Outcome == ManifestStepOutcomeEnum.Requested && String.Equals(s.Entry.Name, step.Entry.Name, StringComparison.OrdinalIgnoreCase)))
                        {
                            refusal = "It waits for the hire of " + step.Entry.Name + ".";
                            break;
                        }

                        refusal = await BelowAsync(caller, step, steps, context, token).ConfigureAwait(false)
                            ? null : "You change the skills and Agent Cards of employees below you only. " + step.Step.EmployeeName + " is not one.";
                        break;
                    case ManifestStepKindEnum.ConnectTeams:
                        break;
                    case ManifestStepKindEnum.SetStandingOrder:
                    case ManifestStepKindEnum.SetEnvelope:
                        refusal = step.Step.EmployeeId == null ? "The standing orders and envelopes of a new hire wait for a person. Set them yourself once " + step.Step.EmployeeName + " is hired."
                            : await CheckAsync(caller, step.Envelope != null ? "set_employee_envelope" : step.OrderId != null ? "update_standing_order" : "create_standing_order",
                                WorkArguments(step), token).ConfigureAwait(false);
                        break;
                    default:
                        refusal = "Only a person changes prompt templates from a manifest.";
                        break;
                }

                if (refusal == null) continue;
                step.Step.Outcome = ManifestStepOutcomeEnum.Requested;
                step.Step.Message = refusal;
            }
        }

        private static object WorkArguments(ManifestPlannedStep step)
        {
            if (step.Envelope != null)
                return new { employeeId = step.Step.EmployeeId, maxFiles = step.Envelope.MaxFiles, maxSteps = step.Envelope.MaxSteps, maxContextTokens = step.Envelope.MaxContextTokens, capabilities = step.Envelope.Capabilities };
            return new { employeeId = step.Step.EmployeeId, standingOrderId = step.OrderId };
        }

        // Whether the employee of a step stands below the run's employee, or is hired in this apply under one that does.
        private async Task<bool> BelowAsync(AuthContext caller, ManifestPlannedStep step, List<ManifestPlannedStep> steps, ManifestContext context, CancellationToken token)
        {
            string? id = step.Step.EmployeeId ?? NearestExisting(steps.FirstOrDefault(s => s.Step.Kind == ManifestStepKindEnum.Create && String.Equals(s.Entry.Name, step.Entry.Name, StringComparison.OrdinalIgnoreCase))?.ManagerName, steps, context);
            if (id == null || String.IsNullOrEmpty(caller.EmployeeId)) return false;
            if (step.Step.EmployeeId == null && String.Equals(id, caller.EmployeeId, StringComparison.Ordinal)) return true;
            return await OrganizationLines.IsBelowAsync(_Database, context.TenantId, id, caller.EmployeeId, token).ConfigureAwait(false);
        }

        // Whether a change step reaches past the title and the sharing of an employee, into what a retune governs.
        private static bool ChangesDefinition(ManifestStep step)
        {
            return step.Changes.Any(c => c.Field != "title" && c.Field != "shared");
        }

        // Whether the draft says something that hire_employee has no field for.
        private static bool TakesMoreThanAHire(Employee draft)
        {
            return draft.Shared || draft.Ladder.Count > 0 || draft.SelectionStrategy.HasValue || draft.PriorityAvailability != EmployeePriorityAvailabilityEnum.FallThrough || draft.PriorityExhaustion != EmployeePriorityExhaustionEnum.Wait
                || draft.FirstResponseTimeoutMs.HasValue || draft.StageBudgetMinutes.HasValue || draft.OverrunAction.HasValue;
        }

        // A hire from a manifest is the act hire_employee is, so it takes the same authority. Null when it is covered.
        internal Task<string?> CheckHireAsync(AuthContext caller, Employee draft, string? managerId, CancellationToken token)
        {
            return CheckAsync(caller, HiringService.Tool, new
            {
                name = draft.Name, parentEmployeeId = managerId, duties = draft.Duties, defaultCaptainId = draft.DefaultCaptainId,
                captainPriorities = draft.CaptainPriorities.Count == 0 ? null : draft.CaptainPriorities
            }, token);
        }

        private async Task<string?> CheckAsync(AuthContext caller, string tool, object arguments, CancellationToken token)
        {
            AuthorityDecision decision = await _Authority.EvaluateAsync(caller, AuthorityAct.ForTool(tool, JsonSerializer.Serialize(arguments)), token).ConfigureAwait(false);
            return decision.IsAllowed ? null : String.IsNullOrWhiteSpace(decision.Message) ? "It is outside your authority." : decision.Message;
        }

        // The manager a hire would have, or for a manager that is hired in the same apply the nearest one above it that exists.
        private static string? NearestExisting(string? managerName, List<ManifestPlannedStep> steps, ManifestContext context)
        {
            string? name = managerName;
            for (int hops = 0; name != null && hops <= steps.Count; hops++)
            {
                Employee? existing = context.Employee(name);
                if (existing != null) return existing.Id;
                name = steps.FirstOrDefault(s => s.Step.Kind == ManifestStepKindEnum.Create && String.Equals(s.Entry.Name, name, StringComparison.OrdinalIgnoreCase))?.ManagerName;
            }

            return null;
        }

        private static string Limit(string option, int? value)
        {
            return value.HasValue ? " " + option + " " + value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : "";
        }

        private static bool SameScopes(List<AuthorityScope> a, List<AuthorityScope> b)
        {
            HashSet<string> left = new HashSet<string>(a.Select(s => s.Kind + "=" + s.Value), StringComparer.OrdinalIgnoreCase);
            HashSet<string> right = new HashSet<string>(b.Select(s => s.Kind + "=" + s.Value), StringComparer.OrdinalIgnoreCase);
            return left.SetEquals(right);
        }

        private static ManifestStep Step(ManifestStepKindEnum kind, ManifestEmployee entry, Employee? existing, int line)
        {
            return new ManifestStep { Kind = kind, EmployeeName = existing?.Name ?? entry.Name, EmployeeId = existing?.Id, Line = line };
        }

        private static ManifestPlannedStep Refused(ManifestStepKindEnum kind, ManifestEmployee entry, Employee? existing, int line, string message)
        {
            ManifestStep step = Step(kind, entry, existing, line);
            step.Outcome = ManifestStepOutcomeEnum.Refused;
            step.Message = message;
            return new ManifestPlannedStep(step, entry);
        }

        private static void Add(ManifestStep step, string field, string? before, string? after)
        {
            if (before == null && after == null) return;
            step.Changes.Add(new ManifestFieldChange { Field = field, Before = before, After = after });
        }

        internal static string Describe(List<EmployeeCaptainPriority> matchers, ManifestContext context)
        {
            return String.Join("; ", matchers.Select(m => String.Join(" ", new[]
            {
                m.CaptainId == null ? null : "captain=" + (context.Captain(m.CaptainId)?.Name ?? m.CaptainId),
                m.LoginId == null ? null : "login=" + (context.Login(m.LoginId)?.Name ?? m.LoginId),
                m.Runtime == null ? null : "runtime=" + m.Runtime,
                m.Model == null ? null : "model=" + m.Model,
                m.Endpoint == null ? null : "endpoint=" + m.Endpoint,
                m.MinimumTier == null ? null : "minimumTier=" + m.MinimumTier
            }.Where(p => p != null))));
        }

        internal static bool IsDutyTemplate(string? name)
        {
            return !String.IsNullOrEmpty(name) && DutyCatalog.Rows.Any(d => String.Equals(d.PromptTemplateName, name, StringComparison.Ordinal));
        }

        private static bool Same(string? a, string? b)
        {
            return String.Equals(Empty(a), Empty(b), StringComparison.Ordinal);
        }

        private static string? Empty(string? value)
        {
            return String.IsNullOrEmpty(value) ? null : value;
        }

        private static string? Shown(string? text)
        {
            if (text == null) return null;
            return text.Length <= _ShownLength ? text : text.Substring(0, _ShownLength) + "... (" + text.Length + " characters)";
        }

        private static string Slug(string name)
        {
            string slug = new string(name.ToLowerInvariant().Select(c => Char.IsLetterOrDigit(c) && c < 128 ? c : '-').ToArray());
            while (slug.Contains("--", StringComparison.Ordinal)) slug = slug.Replace("--", "-", StringComparison.Ordinal);
            slug = slug.Trim('-');
            return slug.Length == 0 ? "employee" : slug;
        }

        #endregion
    }
}
