namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The Trials panel of an employee, beside its revisions: each trial and shadow run of a draft revision with its counts
    /// and outcome. A draft revision is tried from the Revisions list; a running trial is stopped after a confirmation, which
    /// rolls its revision back. Use on the UI loop thread.
    /// </summary>
    public class EmployeeTrialsPanel
    {
        #region Public-Members

        /// <summary>
        /// The trials, paged by the server.
        /// </summary>
        public ArmadaGrid<RetuneTrial> Grid { get; } = new ArmadaGrid<RetuneTrial>(t => t.Id);

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;
        private readonly Action _Changed;
        private Employee? _Employee = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="changed">Runs on the UI loop after a trial starts or stops; reads the employee again.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public EmployeeTrialsPanel(TuiContext context, Action changed)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Changed = changed ?? throw new ArgumentNullException(nameof(changed));
            Grid.Dispatcher = context.Dispatcher;
            Grid.ModalHost = context.Modals;
            Grid.MultiSelect = false;
            Grid.EmptyText = "No trials yet. A draft revision is tried from the Revisions list.";
            Grid.AddColumn(new GridColumn<RetuneTrial>("revision", "Revision", t => t.RevisionNumber.ToString(CultureInfo.InvariantCulture)) { Width = 9 });
            Grid.AddColumn(new GridColumn<RetuneTrial>("kind", "Kind", t => T(Kind(t.Kind))) { Width = 11 });
            Grid.AddColumn(new GridColumn<RetuneTrial>("state", "State", t => T(t.State.ToString())) { Width = 9, Style = (t, th) => t.State == RetuneTrialStateEnum.Running ? th.Warning : th.Muted });
            Grid.AddColumn(new GridColumn<RetuneTrial>("outcome", "Outcome", t => t.Outcome.HasValue ? T(t.Outcome.Value.ToString()) : "-") { Width = 13, Style = (t, th) => t.Outcome == RetuneTrialOutcomeEnum.Better ? th.Success : t.Outcome == RetuneTrialOutcomeEnum.Worse ? th.Error : th.Text });
            Grid.AddColumn(new GridColumn<RetuneTrial>("candidate", "New revision", t => Passed(t.CandidatePassed, t.CandidateRuns)) { Width = 13 });
            Grid.AddColumn(new GridColumn<RetuneTrial>("baseline", "Before", t => Passed(t.BaselinePassed, t.BaselineRuns)) { Width = 10 });
            Grid.AddColumn(new GridColumn<RetuneTrial>("summary", "Summary", t => EntityUi.Dash(t.Summary ?? t.Reason)) { Weight = 4, MinWidth = 14, Primary = true });
            Grid.AddColumn(new GridColumn<RetuneTrial>("createdUtc", "Started", t => EntityUi.When(_Context, t.CreatedUtc)) { Width = 12 });
            Grid.Activated += (s, t) => Read();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Show the trials of an employee, or read them again.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employee"/> is null.</exception>
        public void Show(Employee employee)
        {
            _Employee = employee ?? throw new ArgumentNullException(nameof(employee));
            string id = employee.Id;
            Grid.Loader = async (query, token) =>
            {
                TrialEnumerateRequest request = new TrialEnumerateRequest { EmployeeId = id };
                request.CopyPagingFrom(query.Paging);
                EnumerationResult<RetuneTrial>? page = await _Context.Client.Retune.EnumerateTrialsAsync(request, token).ConfigureAwait(false);
                return page == null ? new GridPage<RetuneTrial>() : new GridPage<RetuneTrial>(page.Objects, page.TotalRecords);
            };
            Grid.Reload();
        }

        /// <summary>
        /// Whether the selected trial is running and can be stopped.
        /// </summary>
        /// <returns>True when it can.</returns>
        public bool CanStop()
        {
            return Grid.Current != null && Grid.Current.State == RetuneTrialStateEnum.Running;
        }

        /// <summary>
        /// Read the selected trial.
        /// </summary>
        public void Read()
        {
            RetuneTrial? trial = Grid.Current;
            if (trial == null) return;
            ScreenOps.ShowText(_Context, EntityUi.T(_Context, "Trial of revision {{number}}", "number", trial.RevisionNumber), Describe(_Context.Loc, trial));
        }

        /// <summary>
        /// Ask how to try a draft revision, then start the trial or shadow run after a confirmation.
        /// </summary>
        /// <param name="revision">The draft revision.</param>
        /// <returns>The form, or null when there is no employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="revision"/> is null.</exception>
        public FormModal? Start(EmployeeRevision revision)
        {
            ArgumentNullException.ThrowIfNull(revision);
            Employee? employee = _Employee;
            if (employee == null) return null;
            FormView form = new FormView();
            SelectField<string> kind = form.AddField("How to try it", new SelectField<string>());
            kind.ModalHost = _Context.Modals;
            kind.PickerTitle = "How to try it";
            kind.Options = new List<SelectOption<string>>
            {
                new SelectOption<string>(RetuneTrialKindEnum.Trial.ToString(), T("Trial: a share of real missions use it")),
                new SelectOption<string>(RetuneTrialKindEnum.Shadow.ToString(), T("Shadow run: replay finished missions; nothing is written"))
            };
            kind.SetValue(RetuneTrialKindEnum.Trial.ToString());
            InputField share = form.AddField("Share of missions (%)", new InputField { Value = "20" });
            InputField window = form.AddField("Missions that end the trial", new InputField { Value = "10" });
            InputField replays = form.AddField("Missions to replay", new InputField { Value = "10" });
            InputField reason = form.AddField("Reason (optional)", new InputField());

            void Arrange()
            {
                bool trial = kind.Value == RetuneTrialKindEnum.Trial.ToString();
                share.Visible = trial;
                window.Visible = trial;
                replays.Visible = !trial;
            }

            kind.ValueChanged += (s, e) => Arrange();
            Arrange();
            form.MarkClean();
            form.Scope.FocusFirst();
            TrialStartRequest request = new TrialStartRequest();
            FormModal modal = new FormModal("Try this revision", form, _Context, "Continue")
            {
                Intro = EntityUi.T(_Context, "Revision {{number}}", "number", revision.Number) + (String.IsNullOrEmpty(revision.Reason) ? "" : ": " + revision.Reason)
            };
            modal.Submit = () =>
            {
                RetuneTrialKindEnum chosen = Enum.Parse<RetuneTrialKindEnum>(kind.Value!);
                RetuneTrialOptions options = new RetuneTrialOptions { Kind = chosen };
                if (chosen == RetuneTrialKindEnum.Trial)
                {
                    if (!Number(share.Value, 1, 100, out int percent)) return "Enter a share from 1 to 100.";
                    if (!Number(window.Value, 1, 200, out int missions)) return "Enter a number of missions from 1 to 200.";
                    options.SharePercent = percent;
                    options.WindowMissions = missions;
                }
                else
                {
                    if (!Number(replays.Value, 1, 200, out int count)) return "Enter a number of missions from 1 to 200.";
                    options.ReplayCount = count;
                }

                request = new TrialStartRequest { RevisionNumber = revision.Number, Options = options, Reason = String.IsNullOrWhiteSpace(reason.Value) ? null : reason.Value.Trim() };
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                _Context.Confirm("Start this trial?", StartText(_Context.Loc, employee.Name, request), () => ScreenOps.Run(_Context, () => _Context.Client.Retune.StartTrialAsync(employee.Id, request), _ =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "The trial started.");
                    _Changed();
                }, "The trial could not be started."), "Start");
            });
            return modal;
        }

        /// <summary>
        /// Ask for a reason, then stop the selected running trial; its revision is rolled back.
        /// </summary>
        /// <returns>The form, or null when no running trial is selected.</returns>
        public FormModal? Stop()
        {
            RetuneTrial? trial = Grid.Current;
            if (trial == null || !CanStop()) return null;
            FormView form = new FormView();
            InputField reason = form.AddField("Reason (optional)", new InputField());
            form.MarkClean();
            form.Scope.FocusFirst();
            FormModal modal = new FormModal("Stop Trial", form, _Context, "Stop Trial")
            {
                SubmitOnEnter = true,
                Intro = EntityUi.T(_Context, "Stop the trial of revision {{number}}? The revision is rolled back and the one before it is used again.", "number", trial.RevisionNumber)
            };
            modal.SubmitAsync = async () =>
            {
                await _Context.Client.Retune.StopTrialAsync(trial.Id, new TrialStopRequest { Reason = String.IsNullOrWhiteSpace(reason.Value) ? null : reason.Value.Trim() }).ConfigureAwait(false);
                return null;
            };
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "The trial stopped.");
                _Changed();
            });
            return modal;
        }

        /// <summary>
        /// A trial in words.
        /// </summary>
        /// <param name="loc">Translations.</param>
        /// <param name="trial">Trial.</param>
        /// <returns>Translated lines.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Describe(ITextLocalizer loc, RetuneTrial trial)
        {
            ArgumentNullException.ThrowIfNull(loc);
            ArgumentNullException.ThrowIfNull(trial);
            List<string> lines = new List<string>
            {
                loc.T("Kind") + ": " + loc.T(Kind(trial.Kind)),
                loc.T("State") + ": " + loc.T(trial.State.ToString()) + (trial.Outcome.HasValue ? ", " + loc.T(trial.Outcome.Value.ToString()) : ""),
                loc.T("New revision") + ": " + Passed(trial.CandidatePassed, trial.CandidateRuns),
                loc.T("Before") + ": " + Passed(trial.BaselinePassed, trial.BaselineRuns)
            };
            if (trial.Kind == RetuneTrialKindEnum.Trial)
                lines.Add(loc.T("{{percent}}% of missions, until {{count}} have finished.", LocalizationArgs.Of("percent", trial.SharePercent, "count", trial.WindowMissions)));
            if (!String.IsNullOrEmpty(trial.Summary)) lines.Add(trial.Summary!);
            if (!String.IsNullOrEmpty(trial.Reason)) lines.Add(loc.T("Reason") + ": " + trial.Reason);
            return String.Join("\n", lines);
        }

        #endregion

        #region Private-Methods

        private static string Kind(RetuneTrialKindEnum kind)
        {
            return kind == RetuneTrialKindEnum.Shadow ? "Shadow run" : "Trial";
        }

        private static string Passed(int passed, int runs)
        {
            return passed.ToString(CultureInfo.InvariantCulture) + "/" + runs.ToString(CultureInfo.InvariantCulture);
        }

        private static bool Number(string text, int min, int max, out int value)
        {
            return Int32.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value) && value >= min && value <= max;
        }

        private static string StartText(ITextLocalizer loc, string name, TrialStartRequest request)
        {
            string how = request.Options.Kind == RetuneTrialKindEnum.Trial
                ? loc.T("{{percent}}% of the missions of {{name}} use revision {{number}} until {{count}} have finished; then the better revision stays.", new Dictionary<string, object?> { ["percent"] = request.Options.SharePercent, ["name"] = name, ["number"] = request.RevisionNumber, ["count"] = request.Options.WindowMissions })
                : loc.T("Revision {{number}} replays {{count}} finished missions of {{name}}. Nothing it does is written or landed.", LocalizationArgs.Of("number", request.RevisionNumber, "count", request.Options.ReplayCount, "name", name));
            return how;
        }

        private string T(string text)
        {
            return _Context.Loc.T(text);
        }

        #endregion
    }
}
