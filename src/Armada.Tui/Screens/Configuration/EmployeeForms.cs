namespace Armada.Tui.Screens.Configuration
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Approvals;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Employee forms shared by the Employees tab and the employee detail screen (dashboard <c>Employees.tsx</c> and
    /// <c>EmployeeDetail.tsx</c>): the create/edit modal (name, description, prompt template, duties, scope), the detail edit
    /// modal (description, prompt template, duties, default captain), and Duplicate. Use on the UI loop thread.
    /// </summary>
    public static class EmployeeForms
    {
        #region Public-Methods

        /// <summary>
        /// Open the create (null) or edit form from the Employees tab.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="existing">Employee to edit, or null to create.</param>
        /// <param name="onSaved">Runs on the UI loop after a save.</param>
        public static void OpenListForm(TuiContext context, Employee? existing, Action onSaved)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            EntityUi.Run(context, ct => EntityLookups.PromptTemplatesAsync(context.Client, ct), templates =>
            {
                EntityForm form = new EntityForm(context);
                InputField? name = null;
                if (existing == null) name = form.Text("Name", "", "", true);
                TextAreaField description = form.Area("Description", existing?.Description, 3, false, null);
                description.Placeholder = "Optional description of this employee...";
                SelectField<string> template = RequiredSelect(form, "Prompt Template Name", TemplateOptions(templates), existing?.PromptTemplateName, "Select a template...");
                MultiSelectField<string> duties = DutyField(form, existing);
                SelectField<string> scope = form.Scope(existing?.Scope ?? ScopeRules.ResolveCreateScope(context.Session, null));
                EmployeePriorityEditor priorities = new EmployeePriorityEditor(context, form, existing);
                form.MarkClean();
                string title = existing != null ? "Edit Employee" : "Create Employee";
                string savedName = existing?.Name ?? "";
                EntityUi.ShowForm(context, title, form, "Save", async ct =>
                {
                    ScopeEnum chosenScope = EntityForm.EnumValue(scope, ScopeEnum.TenantWide);
                    if (existing != null)
                    {
                        Employee body = Copy(existing);
                        body.Description = EntityUi.Blank(description.Value) ?? "";
                        body.PromptTemplateName = template.Value ?? existing.PromptTemplateName;
                        body.Scope = chosenScope;
                        body.Duties = Duties(duties);
                        priorities.Apply(body);
                        await context.Client.Employees.UpdateAsync(existing.Id, UpdateOf(body), ct).ConfigureAwait(false);
                    }
                    else
                    {
                        Employee body = new Employee();
                        body.Name = name!.Value.Trim();
                        body.Description = EntityUi.Blank(description.Value);
                        body.PromptTemplateName = template.Value ?? "";
                        body.Scope = ScopeRules.ResolveCreateScope(context.Session, chosenScope);
                        body.Duties = Duties(duties);
                        priorities.Apply(body);
                        savedName = body.Name;
                        await context.Client.Employees.CreateAsync(CreateOf(body), ct).ConfigureAwait(false);
                    }

                    return null;
                }, () =>
                {
                    string text = existing != null
                        ? EntityUi.T(context, "Employee \"{{name}}\" saved.", "name", savedName)
                        : EntityUi.T(context, "Employee \"{{name}}\" created.", "name", savedName);
                    EntityUi.Toast(context, NotificationSeverityEnum.Success, text);
                    onSaved?.Invoke();
                });
            }, "Failed to load employees.");
        }

        /// <summary>
        /// Open the detail edit form (description, prompt template, duties, default captain).
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="employee">Employee.</param>
        /// <param name="templates">Prompt templates.</param>
        /// <param name="captains">Captains.</param>
        /// <param name="onSaved">Runs on the UI loop after a save.</param>
        public static void OpenDetailForm(TuiContext context, Employee employee, List<PromptTemplate> templates, List<Captain> captains, Action onSaved)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            EntityForm form = new EntityForm(context);
            TextAreaField description = form.Area("Description", employee.Description, 4);
            SelectField<string> template = RequiredSelect(form, "Prompt Template Name", TemplateOptions(templates), employee.PromptTemplateName, "Select a template...");
            MultiSelectField<string> duties = DutyField(form, employee);
            SelectField<string> captain = form.Select("Default Captain", EntityLookups.Options(captains, c => c.Id, c => c.Name, c => c.Id), employee.DefaultCaptainId, "None (default routing)", false,
                "Used only when captain priorities is empty.");
            EmployeePriorityEditor priorities = new EmployeePriorityEditor(context, form, employee);
            StageTimeInputs stageTime = new StageTimeInputs(context, employee.FirstResponseTimeoutMs, employee.StageBudgetMinutes, employee.OverrunAction);
            form.View.AddField(StageTimeInputs.FirstResponseLabel, stageTime.FirstResponse, StageTimeInputs.FirstResponseHint);
            form.View.AddField(StageTimeInputs.BudgetLabel, stageTime.Budget, StageTimeInputs.BudgetHint);
            form.View.AddField(StageTimeInputs.ActionLabel, stageTime.Action, StageTimeInputs.ActionHint);
            bool canManagePolicy = context.Session.IsGlobalAdmin || context.Session.IsTenantAdmin;
            SelectField<string> policy = form.Select("CLI tool permissions", CliPermissionPolicyChoice.Options(context.Loc, true, null, canManagePolicy, employee.CliPermissionPolicy), CliPermissionPolicyChoice.ValueOf(employee.CliPermissionPolicy), null, false,
                "How this employee handles shell commands, file edits, and fetches that need permission. Inherit uses the policy of its captain, then the server default.");
            policy.CanFocus = canManagePolicy;
            CliPermissionPolicyChoice.GuardBypass(context, policy, () => canManagePolicy);
            form.MarkClean();
            EntityUi.ShowForm(context, "Edit Employee", form, "Save", async ct =>
            {
                Employee body = Copy(employee);
                body.Description = description.Value;
                body.PromptTemplateName = template.Value ?? employee.PromptTemplateName;
                body.DefaultCaptainId = EntityUi.Blank(captain.Value);
                body.Duties = Duties(duties);
                priorities.Apply(body);
                body.FirstResponseTimeoutMs = stageTime.FirstResponseTimeoutMs;
                body.StageBudgetMinutes = stageTime.StageBudgetMinutes;
                body.OverrunAction = stageTime.OverrunAction;
                await context.Client.Employees.UpdateAsync(employee.Id, UpdateOf(body), ct).ConfigureAwait(false);
                CliPermissionPolicyEnum? chosen = CliPermissionPolicyChoice.Parse(policy.Value);
                if (canManagePolicy && chosen != employee.CliPermissionPolicy) await context.Client.CliPermissions.SetEmployeePolicyAsync(employee.Id, chosen, ct).ConfigureAwait(false);
                return null;
            }, () =>
            {
                EntityUi.Toast(context, NotificationSeverityEnum.Success, EntityUi.T(context, "Employee \"{{name}}\" saved.", "name", employee.Name));
                onSaved?.Invoke();
            });
        }

        /// <summary>
        /// Duplicate an employee ("Name (Copy)") and open the copy.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="employee">Employee.</param>
        public static void Duplicate(TuiContext context, Employee employee)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            EntityUi.Run<Employee?>(context, ct =>
            {
                Employee body = new Employee();
                body.Name = DuplicateName(employee.Name);
                body.Description = employee.Description;
                body.Duties = employee.Duties;
                body.PromptTemplateName = employee.PromptTemplateName;
                body.CaptainPriorities = employee.CaptainPriorities.Select(EmployeePriorityEditor.Copy).ToList();
                body.Ladder = employee.Ladder.Select(EmployeePriorityEditor.Copy).ToList();
                body.SelectionStrategy = employee.SelectionStrategy;
                body.FirstResponseTimeoutMs = employee.FirstResponseTimeoutMs;
                body.StageBudgetMinutes = employee.StageBudgetMinutes;
                body.OverrunAction = employee.OverrunAction;
                body.PriorityAvailability = employee.PriorityAvailability;
                body.PriorityExhaustion = employee.PriorityExhaustion;
                return context.Client.Employees.CreateAsync(CreateOf(body), ct);
            }, created =>
            {
                if (created == null) return;
                EntityUi.Toast(context, NotificationSeverityEnum.Success, EntityUi.T(context, "Employee \"{{name}}\" duplicated.", "name", created.Name));
                context.Navigate("/employees/" + Uri.EscapeDataString(created.Id));
            }, "Duplicate failed.");
        }

        /// <summary>
        /// The dashboard's duplicate name: "Name (Copy)".
        /// </summary>
        /// <param name="name">Name.</param>
        /// <returns>Copy name.</returns>
        public static string DuplicateName(string? name)
        {
            string trimmed = (name ?? "").Trim();
            return trimmed.Length > 0 ? trimmed + " (Copy)" : "Copy";
        }

        /// <summary>
        /// Add a required select with a placeholder and no empty option (the field is invalid until a value is chosen).
        /// </summary>
        /// <param name="form">Form.</param>
        /// <param name="label">English label.</param>
        /// <param name="options">Options.</param>
        /// <param name="value">Initial value, or null.</param>
        /// <param name="placeholder">English placeholder.</param>
        /// <returns>The field.</returns>
        public static SelectField<string> RequiredSelect(EntityForm form, string label, List<SelectOption<string>> options, string? value, string placeholder)
        {
            if (form == null) throw new ArgumentNullException(nameof(form));
            SelectField<string> field = form.Select(label, options, value, null, true);
            field.Placeholder = placeholder;
            return field;
        }

        /// <summary>
        /// Options for prompt template names.
        /// </summary>
        /// <param name="templates">Templates.</param>
        /// <returns>Options.</returns>
        public static List<SelectOption<string>> TemplateOptions(IEnumerable<PromptTemplate>? templates)
        {
            return EntityLookups.Options(templates, t => t.Name, t => t.Name, t => t.Category);
        }

        #endregion

        #region Private-Methods

        private static MultiSelectField<string> DutyField(EntityForm form, Employee? employee)
        {
            MultiSelectField<string> field = form.Multi("Duties", Enum.GetValues<DutyEnum>().Select(duty => new SelectOption<string>(duty.ToString(), DutyText.Name(duty, form.Context.Loc.T))),
                employee?.Duties.Select(duty => duty.ToString()), DutyText.Name(DutyEnum.General, form.Context.Loc.T),
                form.Context.Loc.T(DutyText.Explanation) + " " + form.Context.Loc.T("Work that names this employee and no duty runs with its default duty."));
            form.View.Rows[form.View.Rows.Count - 1].HintRows = 4;
            return field;
        }

        private static List<DutyEnum> Duties(MultiSelectField<string> field)
        {
            List<DutyEnum> duties = field.Values.Select(duty => Enum.Parse<DutyEnum>(duty)).ToList();
            return duties.Count > 0 ? duties : new List<DutyEnum> { DutyEnum.General };
        }

        private static EmployeeCreateRequest CreateOf(Employee body)
        {
            EmployeeCreateRequest request = new EmployeeCreateRequest();
            request.Name = body.Name;
            request.Description = body.Description;
            request.Scope = body.Scope;
            request.PromptTemplateName = body.PromptTemplateName;
            request.Duties = body.Duties;
            request.DefaultCaptainId = body.DefaultCaptainId;
            request.CaptainPriorities = body.CaptainPriorities;
            request.Ladder = body.Ladder;
            request.SelectionStrategy = body.SelectionStrategy;
            request.PriorityAvailability = body.PriorityAvailability;
            request.PriorityExhaustion = body.PriorityExhaustion;
            request.FirstResponseTimeoutMs = body.FirstResponseTimeoutMs;
            request.StageBudgetMinutes = body.StageBudgetMinutes;
            request.OverrunAction = body.OverrunAction;
            return request;
        }

        private static EmployeeUpdateRequest UpdateOf(Employee body)
        {
            EmployeeUpdateRequest request = new EmployeeUpdateRequest();
            request.Description = body.Description;
            request.Scope = body.Scope;
            request.PromptTemplateName = body.PromptTemplateName;
            request.Duties = body.Duties;
            request.DefaultCaptainId = body.DefaultCaptainId;
            request.DefaultCaptainIdPresent = true;
            request.CaptainPriorities = body.CaptainPriorities;
            request.Ladder = body.Ladder;
            request.SelectionStrategy = body.SelectionStrategy;
            request.SelectionStrategyPresent = true;
            request.PriorityAvailability = body.PriorityAvailability;
            request.PriorityExhaustion = body.PriorityExhaustion;
            request.FirstResponseTimeoutMs = body.FirstResponseTimeoutMs;
            request.FirstResponseTimeoutMsPresent = true;
            request.StageBudgetMinutes = body.StageBudgetMinutes;
            request.StageBudgetMinutesPresent = true;
            request.OverrunAction = body.OverrunAction;
            request.OverrunActionPresent = true;
            return request;
        }

        private static Employee Copy(Employee source)
        {
            Employee copy = new Employee();
            copy.Id = source.Id;
            copy.TenantId = source.TenantId;
            copy.UserId = source.UserId;
            copy.Scope = source.Scope;
            copy.Name = source.Name;
            copy.Description = source.Description;
            copy.PromptTemplateName = source.PromptTemplateName;
            copy.IsBuiltIn = source.IsBuiltIn;
            copy.Status = source.Status;
            copy.Duties = source.Duties;
            copy.DefaultCaptainId = source.DefaultCaptainId;
            copy.CaptainPriorities = source.CaptainPriorities;
            copy.PriorityAvailability = source.PriorityAvailability;
            copy.PriorityExhaustion = source.PriorityExhaustion;
            copy.SelectionStrategy = source.SelectionStrategy;
            copy.FirstResponseTimeoutMs = source.FirstResponseTimeoutMs;
            copy.StageBudgetMinutes = source.StageBudgetMinutes;
            copy.OverrunAction = source.OverrunAction;
            copy.Ladder = source.Ladder;
            copy.CreatedUtc = source.CreatedUtc;
            copy.LastUpdateUtc = source.LastUpdateUtc;
            return copy;
        }

        #endregion
    }
}
