namespace Armada.Tui.Screens.Plans
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Gives a slice of a waiting plan to another employee, captain or tier, and says how its fit changed. Use on the UI loop
    /// thread.
    /// </summary>
    public class PlanReviewDialogs
    {
        #region Private-Members

        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public PlanReviewDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The form that changes who does a slice. Whatever is left alone stays as it is.
        /// </summary>
        /// <param name="planId">Plan stage mission id.</param>
        /// <param name="slice">Slice.</param>
        /// <param name="captain">The captain it asks for now, in words.</param>
        /// <param name="changed">Called with the plan as it is after the change.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public FormModal Change(string planId, SliceFit slice, string captain, Action<PlanFitReport> changed)
        {
            ArgumentNullException.ThrowIfNull(planId);
            ArgumentNullException.ThrowIfNull(slice);
            ArgumentNullException.ThrowIfNull(changed);
            bool open = true;
            string now = _Context.Loc.T("Leave as it is");
            FormView form = new FormView();
            SelectField<string> employee = form.AddField("Employee", new SelectField<string>());
            employee.ModalHost = _Context.Modals;
            employee.PickerTitle = "Employee";
            SelectOption<string> keep = new SelectOption<string>("", now + ": " + PlanSliceText.Who(_Context.Loc, slice));
            employee.Options = new List<SelectOption<string>> { keep };
            employee.SetValue("");
            SelectField<CaptainTierEnum?> tier = form.AddField("Tier", new SelectField<CaptainTierEnum?>());
            tier.ModalHost = _Context.Modals;
            tier.PickerTitle = "Tier";
            tier.Options = new List<SelectOption<CaptainTierEnum?>> { new SelectOption<CaptainTierEnum?>(null, now + ": " + _Context.Loc.T(slice.Tier?.ToString() ?? "Any")) };
            tier.Options.AddRange(Enum.GetValues<CaptainTierEnum>().Select(t => new SelectOption<CaptainTierEnum?>(t, _Context.Loc.T(t.ToString()))));
            tier.Choose(tier.Options[0]);
            CaptainTargetSelector target = new CaptainTargetSelector(_Context, () => open, false);
            target.Mode.Options[0] = new SelectOption<CaptainTargetModeEnum>(CaptainTargetModeEnum.Default, now + ": " + captain);
            target.Mode.SetValue(CaptainTargetModeEnum.Default);
            target.AddTo(form, "Captain");
            target.LoadCaptains();
            target.LoadLogins();
            InputField reason = form.AddField("Reason (optional)", new InputField());
            form.MarkClean();
            form.Scope.FocusFirst();
            string before = PlanSliceText.Fit(slice.Result);
            PlanFitReport? report = null;
            FormModal modal = new FormModal(_Context.Loc.T("Who does slice {{number}}", LocalizationArgs.Of("number", slice.Slice)), form, _Context, "Save")
            {
                Intro = (String.IsNullOrEmpty(slice.Title) ? "" : slice.Title + "\n") + _Context.Loc.T("It needs the {{duty}} duty. Its fit is checked again when you change it.", LocalizationArgs.Of("duty", DutyText.Name(slice.Duty, _Context.Loc.T)))
            };
            modal.SubmitAsync = async () =>
            {
                string? problem = target.Validate();
                if (problem != null) return problem;
                SliceTargetRequest request = new SliceTargetRequest
                {
                    Employee = String.IsNullOrEmpty(employee.Value) ? null : employee.Value,
                    CaptainTarget = target.Build(),
                    Tier = tier.Value,
                    Reason = String.IsNullOrWhiteSpace(reason.Value) ? null : reason.Value.Trim()
                };
                if (request.Employee == null && request.CaptainTarget == null && request.Tier == null) return "Choose an employee, a tier or a captain.";
                report = await _Context.Client.Envelopes.SetSliceTargetAsync(planId, slice.Slice, request).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                open = false;
                target.Dispose();
                if (!(result is bool ok) || !ok || report == null) return;
                changed(report);
                SliceFit? after = report.Slices.FirstOrDefault(s => s.Slice == slice.Slice);
                if (after == null) return;
                ScreenOps.Toast(_Context, PlanSliceText.Blocks(after.Result) ? NotificationSeverityEnum.Warning : NotificationSeverityEnum.Success, "Slice {{number}}: was \"{{before}}\", now \"{{after}}\".",
                    LocalizationArgs.Of("number", slice.Slice, "before", _Context.Loc.T(before), "after", _Context.Loc.T(PlanSliceText.Fit(after.Result))));
            });
            ScreenOps.Quiet(_Context, () => EntityLookups.EmployeesAsync(_Context.Client), everyone =>
            {
                if (!open) return;
                employee.Options = new List<SelectOption<string>> { keep };
                employee.Options.AddRange(everyone.Where(e => e.Status == EmployeeStatusEnum.Active && e.Id != slice.EmployeeId && e.Duties.Contains(slice.Duty)).OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
                    .Select(e => new SelectOption<string>(e.Id, e.Name, EmployeeLabel.JobTitle(e.Name, e.Title) ?? "")));
            });
            return modal;
        }

        #endregion
    }
}
