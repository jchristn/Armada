namespace Armada.Tui.Screens.Plans
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Sets the largest task an employee does reliably, takes over the measured size, and removes one. Use on the UI loop thread.
    /// </summary>
    public class EnvelopeDialogs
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
        public EnvelopeDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The form that sets a size.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="row">Row to change, or null for a new one.</param>
        /// <param name="saved">Called after the change.</param>
        /// <returns>The form.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employee"/> is null.</exception>
        public FormModal Set(Employee employee, EnvelopeRow? row, Action? saved = null)
        {
            ArgumentNullException.ThrowIfNull(employee);
            CaptainTarget? target = row?.Configured?.CaptainTarget;
            int? files = row?.Configured != null ? row.Configured.MaxFiles : row?.Measured?.MaxFiles;
            int? steps = row?.Configured != null ? row.Configured.MaxSteps : row?.Measured?.MaxSteps;
            int? context = row?.Configured != null ? row.Configured.MaxContextTokens : row?.Measured?.MaxContextTokens;
            FormView form = new FormView();
            SelectField<DutyEnum?> duty = new SelectField<DutyEnum?>();
            SelectField<CaptainTierEnum?> tier = new SelectField<CaptainTierEnum?>();
            if (row == null)
            {
                form.AddField("For which work", duty);
                duty.ModalHost = _Context.Modals;
                duty.PickerTitle = "For which work";
                duty.Options = new List<SelectOption<DutyEnum?>> { new SelectOption<DutyEnum?>(null, _Context.Loc.T("Any work")) };
                duty.Options.AddRange(employee.Duties.Select(d => new SelectOption<DutyEnum?>(d, DutyText.Name(d, _Context.Loc.T))));
                duty.Choose(duty.Options.Count == 2 ? duty.Options[1] : duty.Options[0]);
                form.AddField("On which captains", tier);
                tier.ModalHost = _Context.Modals;
                tier.PickerTitle = "On which captains";
                tier.Options = new List<SelectOption<CaptainTierEnum?>> { new SelectOption<CaptainTierEnum?>(null, _Context.Loc.T("Any captain")) };
                tier.Options.AddRange(Enum.GetValues<CaptainTierEnum>().Select(t => new SelectOption<CaptainTierEnum?>(t, _Context.Loc.T(t.ToString()))));
                tier.Choose(tier.Options[0]);
            }

            InputField filesField = form.AddField("Most files", new InputField { Value = Text(files) });
            InputField stepsField = form.AddField("Most steps", new InputField { Value = Text(steps) });
            InputField contextField = form.AddField("Most context (tokens)", new InputField { Value = Text(context) });
            InputField reason = form.AddField("Reason (optional)", new InputField());
            form.MarkClean();
            form.Scope.FocusFirst();
            FormModal modal = new FormModal("Largest task it does reliably", form, _Context)
            {
                Intro = _Context.Loc.T("A plan compares each slice with these numbers before it is dispatched. Leave a number empty to set no limit for it.")
            };
            modal.SubmitAsync = async () =>
            {
                if (!TryNumber(filesField.Value, out int? maxFiles) || !TryNumber(stepsField.Value, out int? maxSteps) || !TryNumber(contextField.Value, out int? maxContext)) return "Write whole numbers above zero, or leave a field empty.";
                if (maxFiles == null && maxSteps == null && maxContext == null) return "Write at least one number.";
                await _Context.Client.Envelopes.SetAsync(employee.Id, new EmployeeEnvelopeRequest
                {
                    Duty = row == null ? duty.Value : row.Duty,
                    Tier = row == null ? tier.Value : row.Tier,
                    CaptainTarget = target,
                    MaxFiles = maxFiles,
                    MaxSteps = maxSteps,
                    MaxContextTokens = maxContext,
                    Capabilities = row?.Configured?.Capabilities,
                    Reason = String.IsNullOrWhiteSpace(reason.Value) ? null : reason.Value.Trim()
                }).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "Saved.");
                saved?.Invoke();
            });
            return modal;
        }

        /// <summary>
        /// Use the measured size from now on, after a confirmation.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="row">Row with a measured size.</param>
        /// <param name="what">The row in words.</param>
        /// <param name="size">The measured size in words.</param>
        /// <param name="saved">Called after the change.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public void Accept(Employee employee, EnvelopeRow row, string what, string size, Action? saved = null)
        {
            ArgumentNullException.ThrowIfNull(employee);
            ArgumentNullException.ThrowIfNull(row);
            _Context.Confirm("Use the measured size?", _Context.Loc.T("From now on a plan compares the slices of {{name}} with: {{size}}.", LocalizationArgs.Of("name", employee.Name + " (" + what + ")", "size", size)) + "\n\n" + (row.Measured?.Summary ?? ""), () =>
                Send(employee.Id, new EmployeeEnvelopeRequest { Duty = row.Duty, Tier = row.Tier, AcceptMeasured = true }, saved), "Use it");
        }

        /// <summary>
        /// Remove a size somebody set, after a confirmation.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="row">Row with a set size.</param>
        /// <param name="what">The row in words.</param>
        /// <param name="saved">Called after the change.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public void Clear(Employee employee, EnvelopeRow row, string what, Action? saved = null)
        {
            ArgumentNullException.ThrowIfNull(employee);
            ArgumentNullException.ThrowIfNull(row);
            _Context.Confirm("Remove this size?", _Context.Loc.T("A plan no longer says whether a slice is too large for {{name}}.", LocalizationArgs.Of("name", employee.Name + " (" + what + ")")), () =>
                Send(employee.Id, new EmployeeEnvelopeRequest { Duty = row.Duty, Tier = row.Tier, CaptainTarget = row.Configured?.CaptainTarget }, saved), "Remove");
        }

        #endregion

        #region Private-Methods

        private void Send(string employeeId, EmployeeEnvelopeRequest request, Action? saved)
        {
            ScreenOps.Run(_Context, () => _Context.Client.Envelopes.SetAsync(employeeId, request), _ =>
            {
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "Saved.");
                saved?.Invoke();
            }, "The change could not be saved.");
        }

        private static string Text(int? value)
        {
            return value.HasValue ? value.Value.ToString(CultureInfo.InvariantCulture) : "";
        }

        private static bool TryNumber(string text, out int? value)
        {
            value = null;
            string digits = text.Trim();
            if (digits.Length == 0) return true;
            if (!Int32.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int number) || number < 1) return false;
            value = number;
            return true;
        }

        #endregion
    }
}
