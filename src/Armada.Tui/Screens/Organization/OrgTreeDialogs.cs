namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Moving, retiring and hiring from the org tree. Each asks what is needed, reads the server's preview, and then asks for a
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
                Intro = employee.Name + ". " + _Context.Loc.T("A retired employee takes no new work, and this cannot be undone. Its record, its revisions and its missions stay, and its name stays taken.")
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
                template.Options = new List<SelectOption<string>> { template.Options[0] }
                    .Concat(rows.OrderBy(t => t.Title, StringComparer.OrdinalIgnoreCase).Select(t => new SelectOption<string>(t.Id, t.Title, t.Name))).ToList();
                template.SetValue(kept);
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
                string text = TreeOperationText.Hire(_Context.Loc, preview, managerName);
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
            return String.IsNullOrEmpty(e.Title) ? e.Name : e.Name + ", " + e.Title;
        }

        private static string? Blank(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        #endregion
    }
}
