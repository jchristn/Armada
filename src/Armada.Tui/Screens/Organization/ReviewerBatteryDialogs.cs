namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Activity;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Starts a measurement of the employees that check work. The person chooses the captain and the number of runs, then sees
    /// what runs and roughly what it uses, and only then starts it. UI-thread only.
    /// </summary>
    public class ReviewerBatteryDialogs
    {
        private const int _MostRuns = 10;
        private const int _UsualRuns = 3;
        private const int _MostLines = 8;

        private readonly TuiContext _Context;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public ReviewerBatteryDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        /// <summary>
        /// Whether the person may start a measurement: an administrator of the server or the tenant.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <returns>True for an administrator.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public static bool CanStart(TuiContext context)
        {
            ArgumentNullException.ThrowIfNull(context);
            return context.Session.IsGlobalAdmin || context.Session.IsTenantAdmin;
        }

        /// <summary>
        /// Read the captains, then open the form.
        /// </summary>
        /// <param name="employee">Employee to measure, or null for every employee that checks work.</param>
        /// <param name="started">Called once the runs are queued, or null.</param>
        public void Open(Employee? employee, Action? started = null)
        {
            ScreenOps.Run(_Context, () => EntityLookups.CaptainsAsync(_Context.Client), captains => Choose(employee, captains, started), "The list could not be loaded.");
        }

        private void Choose(Employee? employee, IReadOnlyList<Captain> captains, Action? started)
        {
            FormView form = new FormView();
            SelectField<string> captain = form.AddField("Captain", new SelectField<string> { ModalHost = _Context.Modals, PickerTitle = "Captain" });
            List<SelectOption<string>> options = new List<SelectOption<string>> { new SelectOption<string>("", _Context.Loc.T(employee == null ? "The captains they use" : "The captains it uses")) };
            options.AddRange(captains.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).Select(c => new SelectOption<string>(c.Id, c.Name)));
            captain.Options = options;
            captain.SetValue("");
            InputField runs = form.AddField("Runs of each change", new InputField { Value = _UsualRuns.ToString(System.Globalization.CultureInfo.InvariantCulture) }, "More runs give a surer result and use more.");
            form.MarkClean();
            form.Scope.FocusFirst();
            ReviewerBatteryRequest request = new ReviewerBatteryRequest();
            ReviewerBatteryResult? plan = null;
            FormModal modal = new FormModal(employee == null ? "Measure the reviewers" : _Context.Loc.T("Measure {{name}}", LocalizationArgs.Of("name", employee.Name)), form, _Context, "Show What Runs")
            {
                Intro = _Context.Loc.T("Each reviewer checks the same changes, some with planted defects and some clean. Armada counts what it finds and what it stops by mistake.")
                    + " " + _Context.Loc.T("A result holds for one captain and its model. Choose a captain to measure only that one.")
            };
            modal.SubmitAsync = async () =>
            {
                string? wrong = Armada.Tui.Screens.Admin.ServerSettingsRules.WholeNumberRange(_Context.Loc, runs.Value ?? "", 1, _MostRuns);
                if (wrong != null) return wrong;
                request = new ReviewerBatteryRequest { RunCount = Armada.Tui.Screens.Admin.ServerSettingsRules.ParseInt(runs.Value), Preview = true };
                if (employee != null) request.Employees.Add(employee.Id);
                if (!String.IsNullOrEmpty(captain.Value)) request.CaptainIds.Add(captain.Value);
                plan = await _Context.Client.Battery.RunReviewersAsync(request).ConfigureAwait(false);
                return plan == null || plan.Runs.All(r => r.SkippedReason != null) ? "Nothing can run: no captain is named for this employee. Choose a captain." : null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (result is bool ok && ok && plan != null) Ask(request, plan, started);
            });
        }

        private void Ask(ReviewerBatteryRequest request, ReviewerBatteryResult plan, Action? started)
        {
            _Context.Confirm("Start this measurement?", Plan(plan), () =>
            {
                request.Preview = false;
                request.CreateFixtureVessel = true;
                ScreenOps.Run(_Context, () => _Context.Client.Battery.RunReviewersAsync(request), _ =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "The measurement is queued. Its results come to the track record as the reviews finish.");
                    started?.Invoke();
                }, "The measurement could not be started.");
            }, "Start");
        }

        private string Plan(ReviewerBatteryResult plan)
        {
            List<string> lines = new List<string>();
            foreach (ReviewerBatteryRun run in plan.Runs.Take(_MostLines)) lines.Add(Line(run));
            if (plan.Runs.Count > _MostLines) lines.Add(_Context.Loc.T("and {{count}} more", LocalizationArgs.Of("count", _Context.Loc.FormatNumber(plan.Runs.Count - _MostLines))));
            List<ReviewerBatteryRun> runs = plan.Runs.Where(r => r.SkippedReason == null).ToList();
            lines.Add("");
            lines.Add(_Context.Loc.T("Reviews in all: {{count}}.", LocalizationArgs.Of("count", _Context.Loc.FormatNumber((long)runs.Count * plan.ReviewsPerRun))) + " " + Estimate(runs));
            lines.Add(_Context.Loc.T("They run as real missions and count against the allowance of these captains."));
            return String.Join("\n", lines);
        }

        private string Line(ReviewerBatteryRun run)
        {
            if (run.SkippedReason != null) return run.EmployeeName + ": " + _Context.Loc.T("Uses no captain by name, so it is left out.");
            string uses = run.EstimatedTokens.HasValue ? _Context.Loc.T("About {{tokens}} tokens", LocalizationArgs.Of("tokens", TokenUsageFormat.Tokens(run.EstimatedTokens.Value))) : _Context.Loc.T("Not known yet");
            return run.EmployeeName + ", " + (run.CaptainName ?? run.CaptainId) + ": " + uses;
        }

        private string Estimate(IReadOnlyList<ReviewerBatteryRun> runs)
        {
            List<ReviewerBatteryRun> known = runs.Where(r => r.EstimatedTokens.HasValue).ToList();
            string tokens = TokenUsageFormat.Tokens(known.Sum(r => r.EstimatedTokens ?? 0));
            if (known.Count == 0) return _Context.Loc.T("Nobody can tell yet how many tokens this uses: there is no earlier measurement on these captains.");
            return _Context.Loc.T(known.Count < runs.Count ? "About {{tokens}} tokens, judged by earlier measurements, and more for the captains without one." : "About {{tokens}} tokens, judged by earlier measurements.", LocalizationArgs.Of("tokens", tokens));
        }
    }
}
