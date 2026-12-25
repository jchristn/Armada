namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Moving, retiring, bringing back and hiring from the org tree. Each asks what is needed, reads the server's preview, and then asks for a
    /// confirmation that says what will happen. A refused preview is shown and nothing is sent. Use on the UI loop thread.
    /// </summary>
    public class OrgTreeDialogs
    {
        #region Private-Members

        private const string _Top = "";
        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public OrgTreeDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Every employee of a tree, managers before their reports.
        /// </summary>
        /// <param name="roots">Roots.</param>
        /// <returns>Employees.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="roots"/> is null.</exception>
        public static List<Employee> Flatten(IEnumerable<OrganizationTreeNode> roots)
        {
            ArgumentNullException.ThrowIfNull(roots);
            List<Employee> all = new List<Employee>();
            Stack<OrganizationTreeNode> stack = new Stack<OrganizationTreeNode>(roots.Reverse());
            while (stack.Count > 0)
            {
                OrganizationTreeNode node = stack.Pop();
                all.Add(node.Employee);
                for (int i = node.Reports.Count - 1; i >= 0; i--) stack.Push(node.Reports[i]);
            }

            return all;
        }

        /// <summary>
        /// Ask where to move an employee, preview the move, and confirm it.
        /// </summary>
        /// <param name="node">The employee, with everyone below it.</param>
        /// <param name="everyone">Every employee of the tree, for the choice of manager.</param>
        /// <param name="moved">Called on the UI loop after the move, or null.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="node"/> or <paramref name="everyone"/> is null.</exception>
        public FormModal Move(OrganizationTreeNode node, IReadOnlyList<Employee> everyone, Action? moved = null)
        {
            ArgumentNullException.ThrowIfNull(node);
            ArgumentNullException.ThrowIfNull(everyone);
            Employee employee = node.Employee;
            FormView form = new FormView();
            SelectField<string> manager = form.AddField("New manager", Managers(node, everyone, "No manager (top of the tree)", "New manager"));
            manager.SetValue(employee.ParentEmployeeId ?? _Top);
            InputField reason = form.AddField("Reason (optional)", new InputField());
            form.MarkClean();
            form.Scope.FocusFirst();
            MoveRequest request = new MoveRequest();
            MovePreview? preview = null;
            FormModal modal = new FormModal("Move To", form, _Context, "Continue")
            {
                Intro = employee.Name + ". " + _Context.Loc.T("Everyone below it moves with it.")
            };
            modal.SubmitAsync = async () =>
            {
                string chosen = manager.Value ?? _Top;
                if (String.Equals(chosen, employee.ParentEmployeeId ?? _Top, StringComparison.Ordinal)) return "Choose a different manager.";
                request = new MoveRequest { ManagerId = chosen.Length == 0 ? null : chosen, Reason = Blank(reason.Value) };
                preview = await _Context.Client.Employees.PreviewMoveAsync(employee.Id, request).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok || preview == null) return;
                string text = TreeOperationText.Move(_Context.Loc, preview);
                if (preview.Refusals.Count > 0)
                {
                    ScreenOps.ShowText(_Context, _Context.Loc.T("The move is refused"), text);
                    return;
                }

                _Context.Confirm("Move this employee?", text, () => ScreenOps.Run(_Context, () => _Context.Client.Employees.MoveAsync(employee.Id, request), _ =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "{{name}} moved.", LocalizationArgs.Of("name", employee.Name));
                    moved?.Invoke();
                }, "The employee could not be moved."), "Move");
            });
            return modal;
        }

        /// <summary>
        /// Ask who takes an employee's reports, preview the retirement, and confirm it.
        /// </summary>
        /// <param name="node">The employee, with everyone below it.</param>
        /// <param name="everyone">Every employee of the tree, for the choice of successor.</param>
        /// <param name="retired">Called on the UI loop after the retirement, or null.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="node"/> or <paramref name="everyone"/> is null.</exception>
        public FormModal Retire(OrganizationTreeNode node, IReadOnlyList<Employee> everyone, Action? retired = null)
        {
            ArgumentNullException.ThrowIfNull(node);
            ArgumentNullException.ThrowIfNull(everyone);
            Employee employee = node.Employee;
            FormView form = new FormView();
            SelectField<string> successor = form.AddField("Who takes its reports", Managers(node, everyone, "Its manager", "Who takes its reports"));
            successor.SetValue(_Top);
            InputField reason = form.AddField("Reason (optional)", new InputField());
            form.MarkClean();
            form.Scope.FocusFirst();
            RetireRequest request = new RetireRequest();
            RetirePreview? preview = null;
            FormModal modal = new FormModal("Retire", form, _Context, "Continue")
            {
                Intro = employee.Name + ". " + _Context.Loc.T("A retired employee takes no new work until a person brings it back. Its record, its revisions and its missions stay, and its name stays taken.")
            };
            modal.SubmitAsync = async () =>
            {
                string chosen = successor.Value ?? _Top;
                request = new RetireRequest { SuccessorId = chosen.Length == 0 ? null : chosen, Reason = Blank(reason.Value) };
                preview = await _Context.Client.Employees.PreviewRetireTreeAsync(employee.Id, request).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok || preview == null) return;
                string text = TreeOperationText.Retire(_Context.Loc, preview);
                if (preview.Refusals.Count > 0)
                {
                    ScreenOps.ShowText(_Context, _Context.Loc.T("The retirement is refused"), text);
                    return;
                }

                ConfirmDialog confirm = _Context.Confirm(_Context.Loc.T("Retire {{name}}", LocalizationArgs.Of("name", employee.Name)), text, () => ScreenOps.Run(_Context, () => _Context.Client.Employees.RetireWithReasonAsync(employee.Id, request), _ =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Warning, "{{name}} is retired.", LocalizationArgs.Of("name", employee.Name));
                    retired?.Invoke();
                }, "The employee could not be retired."), "Retire");
                confirm.Destructive = true;
            });
            return modal;
        }

        /// <summary>
        /// Retire an employee from a screen that does not show the tree: read the tree, then ask as the tree does.
        /// </summary>
        /// <param name="employee">Employee to retire.</param>
        /// <param name="retired">Runs after the retirement.</param>
        /// <exception cref="ArgumentNullException">Thrown when the employee is null.</exception>
        public void Retire(Employee employee, Action? retired = null)
        {
            ArgumentNullException.ThrowIfNull(employee);
            ScreenOps.Run(_Context, () => ArmadaPaging.ReadAllAsync(new PagedQuery { MaxResults = 100 }, (page, ct) => _Context.Client.Organization.GetTreeAsync(page, false, ct)), roots =>
            {
                OrganizationTreeNode node = Find(roots, employee.Id) ?? new OrganizationTreeNode(employee, 0);
                Retire(node, Flatten(roots), retired);
            }, "Failed to load the organization.");
        }

        /// <summary>
        /// Whether the signed-in person may bring this employee back: it is retired, and theirs to edit.
        /// </summary>
        /// <param name="session">Session.</param>
        /// <param name="employee">Employee.</param>
        /// <returns>True when Bring back is offered.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static bool CanRestore(SessionService session, Employee employee)
        {
            ArgumentNullException.ThrowIfNull(session);
            ArgumentNullException.ThrowIfNull(employee);
            return employee.Status == EmployeeStatusEnum.Retired && ScopeRules.CanEdit(session, employee.Scope, employee.TenantId, employee.UserId);
        }

        /// <summary>
        /// Bring a retired employee back: say what returns and what does not, and send it only after yes.
        /// </summary>
        /// <param name="employee">The retired employee.</param>
        /// <param name="restored">Runs on the UI loop after it is back, or null.</param>
        /// <returns>The confirmation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the employee is null.</exception>
        public ConfirmDialog Restore(Employee employee, Action? restored = null)
        {
            ArgumentNullException.ThrowIfNull(employee);
            return _Context.Confirm(_Context.Loc.T("Bring {{name}} back?", LocalizationArgs.Of("name", employee.Name)),
                _Context.Loc.T("It takes work again with the definition it had, under its old manager if that one still works here. Permissions that stopped stay stopped, and the employees that moved stay where they are."),
                () => ScreenOps.Run(_Context, () => _Context.Client.Employees.RestoreAsync(employee.Id), _ =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "{{name}} is back.", LocalizationArgs.Of("name", employee.Name));
                    restored?.Invoke();
                }, "The employee could not be brought back."), "Bring back");
        }

        /// <summary>
        /// Change a hire request before it is approved: the form holds what was asked for, and approving hires what it says then.
        /// </summary>
        /// <param name="requestId">Id of the hire request.</param>
        /// <param name="answered">Runs after the request is approved.</param>
        /// <exception cref="ArgumentNullException">Thrown when the id is null.</exception>
        public void EditRequest(string requestId, Action? answered = null)
        {
            ArgumentNullException.ThrowIfNull(requestId);
            ScreenOps.Run(_Context, () => _Context.Client.Hiring.GetRequestAsync(requestId), request =>
            {
                if (request == null) return;
                ScreenOps.Run(_Context, () => ArmadaPaging.ReadAllAsync(new PagedQuery { MaxResults = 100 }, (page, ct) => _Context.Client.Organization.GetTreeAsync(page, false, ct)),
                    roots => EditRequest(request, Flatten(roots), answered), "Failed to load the organization.");
            }, "The details could not be loaded.");
        }

        /// <summary>
        /// The hire form: who, from which template or with which duties, and under whom. Continue previews the hire; the
        /// confirmation says whether it is hired now or goes to Needs You as a hire request.
        /// </summary>
        /// <param name="everyone">Every employee of the tree, for the choice of manager.</param>
        /// <param name="managerId">Manager filled in, or null for the top of the tree.</param>
        /// <param name="hired">Called on the UI loop with the result, or null.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="everyone"/> is null.</exception>
        public FormModal Hire(IReadOnlyList<Employee> everyone, string? managerId, Action<HireResult>? hired = null)
        {
            ArgumentNullException.ThrowIfNull(everyone);
            FormView form = new FormView();
            InputField name = form.AddField("Name", new InputField());
            InputField title = form.AddField("Title (optional)", new InputField());
            SelectField<string> template = form.AddField("Template", new SelectField<string>());
            template.ModalHost = _Context.Modals;
            template.PickerTitle = "Template";
            template.Options = new List<SelectOption<string>> { new SelectOption<string>("", _Context.Loc.T("None, I choose the duties")) };
            template.SetValue("");
            MultiSelectField<DutyEnum> duties = form.AddField("Duties", new MultiSelectField<DutyEnum>(), _Context.Loc.T(DutyText.Explanation));
            duties.ModalHost = _Context.Modals;
            duties.PickerTitle = "Duties";
            duties.Placeholder = "None";
            duties.Options = Enum.GetValues<DutyEnum>().Select(d => new SelectOption<DutyEnum>(d, DutyText.Name(d, _Context.Loc.T))).ToList();
            SelectField<string> manager = form.AddField("Reports to", new SelectField<string>());
            manager.ModalHost = _Context.Modals;
            manager.PickerTitle = "Reports to";
            manager.Options = new List<SelectOption<string>> { new SelectOption<string>(_Top, _Context.Loc.T("No manager (top of the tree)")) }
                .Concat(everyone.Where(e => e.Status != EmployeeStatusEnum.Retired).Select(e => new SelectOption<string>(e.Id, Label(e)))).ToList();
            manager.SetValue(managerId ?? _Top);
            InputField reason = form.AddField("Reason (optional)", new InputField());
            ScreenOps.Quiet(_Context, () => ArmadaPaging.ReadAllAsync(new EmployeeTemplateEnumerateRequest(), (q, ct) => _Context.Client.EmployeeTemplates.EnumerateAsync(q, ct)), rows =>
            {
                string? kept = template.Value;
                form.Fill(() =>
                {
                    template.Options = new List<SelectOption<string>> { template.Options[0] }
                        .Concat(rows.OrderBy(t => t.Title, StringComparer.OrdinalIgnoreCase).Select(t => new SelectOption<string>(t.Id, t.Title, t.Name))).ToList();
                    template.SetValue(kept);
                });
            });
            form.MarkClean();
            form.Scope.FocusFirst();
            HireRequest request = new HireRequest();
            HirePreview? preview = null;
            FormModal modal = new FormModal("Hire", form, _Context, "Continue")
            {
                Intro = _Context.Loc.T("A hire inside the limits happens at once; one outside them goes to Needs You for a person to approve.")
            };
            modal.SubmitAsync = async () =>
            {
                if (String.IsNullOrWhiteSpace(name.Value)) return "Enter a name.";
                string chosenTemplate = template.Value ?? "";
                if (chosenTemplate.Length == 0 && duties.Values.Count == 0) return "Choose a template or at least one duty.";
                string chosenManager = manager.Value ?? _Top;
                request = new HireRequest
                {
                    Name = name.Value.Trim(),
                    Title = Blank(title.Value),
                    TemplateId = chosenTemplate.Length == 0 ? null : chosenTemplate,
                    Duties = duties.Values.Count == 0 ? null : duties.Values.ToList(),
                    ParentEmployeeId = chosenManager.Length == 0 ? null : chosenManager,
                    Reason = Blank(reason.Value)
                };
                preview = await _Context.Client.Hiring.PreviewAsync(request).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok || preview == null) return;
                string? managerName = everyone.FirstOrDefault(e => e.Id == request.ParentEmployeeId)?.Name;
                string text = TreeOperationText.Hire(_Context.Loc, preview, managerName, template.Options.FirstOrDefault(o => o.Value.Length > 0 && o.Value == preview.TemplateId)?.Label);
                if (preview.Outcome == HireOutcomeEnum.Refused)
                {
                    ScreenOps.ShowText(_Context, _Context.Loc.T("The hire is refused"), text);
                    return;
                }

                _Context.Confirm(preview.Outcome == HireOutcomeEnum.Hired ? "Hire this employee?" : "Send this hire request?", text, () => ScreenOps.Run(_Context, () => _Context.Client.Hiring.HireAsync(request), hire =>
                {
                    if (hire == null) return;
                    if (hire.Outcome == HireOutcomeEnum.Hired) ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "{{name}} is hired.", LocalizationArgs.Of("name", request.Name));
                    else if (hire.Outcome == HireOutcomeEnum.Requested) ScreenOps.Toast(_Context, NotificationSeverityEnum.Info, "The hire waits in Needs You for a person to approve it.");
                    else ScreenOps.Toast(_Context, NotificationSeverityEnum.Error, hire.Message);
                    hired?.Invoke(hire);
                }, "The employee could not be hired."), preview.Outcome == HireOutcomeEnum.Hired ? "Hire" : "Send");
            });
            return modal;
        }

        #endregion

        #region Private-Methods

        private static OrganizationTreeNode? Find(IEnumerable<OrganizationTreeNode> nodes, string id)
        {
            foreach (OrganizationTreeNode node in nodes)
            {
                OrganizationTreeNode? found = node.Employee.Id == id ? node : Find(node.Reports, id);
                if (found != null) return found;
            }

            return null;
        }

        private void EditRequest(HireRequestRecord request, IReadOnlyList<Employee> everyone, Action? answered)
        {
            HireRequest hire = request.Hire;
            FormView form = new FormView();
            InputField name = form.AddField("Name", new InputField { Value = hire.Name ?? "" });
            InputField title = form.AddField("Title (optional)", new InputField { Value = hire.Title ?? "" });
            MultiSelectField<DutyEnum> duties = form.AddField("Duties", new MultiSelectField<DutyEnum>());
            duties.ModalHost = _Context.Modals;
            duties.PickerTitle = "Duties";
            duties.Placeholder = "None";
            duties.Options = Enum.GetValues<DutyEnum>().Select(d => new SelectOption<DutyEnum>(d, DutyText.Name(d, _Context.Loc.T))).ToList();
            duties.SetValues(hire.Duties ?? new List<DutyEnum>());
            SelectField<string> manager = form.AddField("Reports to", new SelectField<string>());
            manager.ModalHost = _Context.Modals;
            manager.PickerTitle = "Reports to";
            manager.Options = new List<SelectOption<string>> { new SelectOption<string>(_Top, _Context.Loc.T("The employee that asks")) }
                .Concat(everyone.Where(e => e.Status != EmployeeStatusEnum.Retired).Select(e => new SelectOption<string>(e.Id, Label(e)))).ToList();
            manager.SetValue(hire.ParentEmployeeId ?? _Top);
            TextAreaField instructions = form.AddField("Instructions", new TextAreaField { Value = hire.Instructions ?? "" });
            form.MarkClean();
            form.Scope.FocusFirst();
            string summary = request.Summary;
            FormModal modal = new FormModal("Change and approve", form, _Context, "Approve")
            {
                Intro = summary + (summary.Length == 0 ? "" : "\n") + _Context.Loc.T("Approving hires what this form says. Nothing is hired before that.")
            };
            modal.SubmitAsync = async () =>
            {
                if (String.IsNullOrWhiteSpace(name.Value)) return "Enter a name.";
                if (String.IsNullOrEmpty(hire.TemplateId) && duties.Values.Count == 0) return "Choose a template or at least one duty.";
                string chosen = manager.Value ?? _Top;
                hire.Name = name.Value.Trim();
                hire.Title = Blank(title.Value);
                hire.Duties = duties.Values.Count == 0 ? null : duties.Values.ToList();
                hire.ParentEmployeeId = chosen.Length == 0 ? null : chosen;
                hire.Instructions = Blank(instructions.Value);
                await _Context.Client.Hiring.ApproveRequestAsync(request.Id, new HireRequestAnswer { Hire = hire, ArgumentsBasis = request.ArgumentsBasis }).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "{{name}} is hired.", LocalizationArgs.Of("name", hire.Name));
                answered?.Invoke();
            });
        }

        // Who an employee can go under: anyone not retired, except itself and everyone below it.
        private SelectField<string> Managers(OrganizationTreeNode node, IReadOnlyList<Employee> everyone, string topLabel, string pickerTitle)
        {
            HashSet<string> below = new HashSet<string>(Flatten(new[] { node }).Select(e => e.Id), StringComparer.Ordinal);
            SelectField<string> field = new SelectField<string>();
            field.ModalHost = _Context.Modals;
            field.PickerTitle = pickerTitle;
            field.Options = new List<SelectOption<string>> { new SelectOption<string>(_Top, _Context.Loc.T(topLabel)) }
                .Concat(everyone.Where(e => !below.Contains(e.Id) && e.Status != EmployeeStatusEnum.Retired).Select(e => new SelectOption<string>(e.Id, Label(e)))).ToList();
            return field;
        }

        private static string Label(Employee e)
        {
            return EmployeeLabel.NameAndTitle(e.Name, e.Title);
        }

        private static string? Blank(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        #endregion
    }
}
