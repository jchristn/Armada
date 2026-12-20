namespace Armada.Tui.Screens.Configuration
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Modals;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;
    using TUIKit.Input;

    /// <summary>
    /// Put a pipeline together for one piece of work (dashboard <c>PipelineCompose.tsx</c>). The server's objections stand
    /// beside the step they are about, and are read again after every change.
    /// </summary>
    public class PipelineComposeScreen : GridScreen<PipelineStage>
    {
        #region Public-Members

        /// <summary>
        /// The steps, in order.
        /// </summary>
        public List<PipelineStage> Steps { get; } = new List<PipelineStage>();

        /// <summary>
        /// What the server said about the steps as they are now, or null while it is being asked.
        /// </summary>
        public PipelineComposition? Checked { get; private set; } = null;

        /// <summary>
        /// True when the pipeline can be used or saved.
        /// </summary>
        public bool Ready
        {
            get { return Steps.Count > 0 && Checked != null && Checked.Valid; }
        }

        #endregion

        #region Private-Members

        private readonly TextBlock _WorkLine = new TextBlock("", t => t.Muted) { Translate = false };
        private readonly TextBlock _Verdict = new TextBlock { Translate = false };
        private List<Employee>? _Employees = null;
        private string _Work = "";
        private JudgeStrengthPolicyEnum _JudgeStrength = JudgeStrengthPolicyEnum.Wait;
        private string? _CheckError = null;
        private int _Version = 0;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public PipelineComposeScreen(RouteMatch route, TuiContext context)
            : base(route, context, "Put a pipeline together", "Choose who does each step. Objections show beside the step.", "pipeline-compose", s => s.Id)
        {
            Header.AddButton("Add a step", OnCreate, "n");
            Header.AddButton("The work", DescribeWork, "w");
            Header.AddButton("Suggest a pipeline", Suggest, "g");
            Header.AddButton("Use it in Dispatch", Use, "u");
            Header.AddButton("Save to Pipelines", Save, "k");
            AddFixed(Header, w => Header.HeightFor(w));
            AddFixed(_WorkLine, w => _Work.Length == 0 ? 0 : 1);
            Grid.AddColumn(new GridColumn<PipelineStage>("order", "Step", s => (Steps.IndexOf(s) + 1).ToString()) { Width = 6, Pinned = true });
            Grid.AddColumn(new GridColumn<PipelineStage>("employee", "Employee", s => s.EmployeeName) { Weight = 2, MinWidth = 12, Pinned = true });
            Grid.AddColumn(new GridColumn<PipelineStage>("duty", "Duty", DutyOf) { Weight = 1, MinWidth = 9 });
            Grid.AddColumn(new GridColumn<PipelineStage>("finding", "Objection", s => String.Join(" ", Findings(s).Select(f => T(ComposerText.Rule(f.Rule))))) { Weight = 4, MinWidth = 16, Style = (s, t) => t.Warning });
            Grid.AddColumn(new GridColumn<PipelineStage>("review", "Approval", s => s.RequiresReview ? T("Yes") : "-") { Width = 10 });
            Grid.EmptyText = "No steps yet. Press n to add the first one, or g to start from a pipeline that did similar work.";
            Grid.MultiSelect = false;
            Grid.ShowPagingBar = false;
            BindPreferences(null, false, 25);
            AddFill(Grid);
            AddFixed(_Verdict, w => Math.Min(8, Math.Max(1, _Verdict.Lines(Math.Max(1, w)).Count)));
            Grid.CursorChanged += (s, row) => Say();
            Scope.Focus(Grid);
            Grid.SetLocalRows(Steps);
            Say();
            ScreenOps.Run(Context, () => EntityLookups.EmployeesAsync(Context.Client), found =>
            {
                _Employees = found.Where(e => e.Status == EmployeeStatusEnum.Active).OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();
                Changed(null);
            }, "The employees could not be read.");
        }

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public override void Refresh()
        {
            Changed(Grid.Current);
        }

        /// <inheritdoc />
        public override bool HandleKey(KeyEvent key)
        {
            // Alt with an arrow moves a step, as in the other lists that have an order; the grid would move its cursor.
            if ((key.Modifiers & KeyModifiers.Alt) != 0 && (key.Code == KeyCode.Up || key.Code == KeyCode.Down))
            {
                Move(key.Code == KeyCode.Up ? -1 : 1);
                return true;
            }

            return base.HandleKey(key);
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override bool SupportsCreate()
        {
            return true;
        }

        /// <inheritdoc />
        protected override bool CanCreate()
        {
            return _Employees != null;
        }

        /// <inheritdoc />
        protected override void OnCreate()
        {
            Edit(null);
        }

        /// <inheritdoc />
        protected override bool SupportsDelete()
        {
            return true;
        }

        /// <inheritdoc />
        protected override void OnDeleteRow(PipelineStage row)
        {
            int at = Steps.IndexOf(row);
            if (at < 0) return;
            Steps.RemoveAt(at);
            Changed(Steps.Count == 0 ? null : Steps[Math.Min(at, Steps.Count - 1)]);
        }

        /// <inheritdoc />
        protected override void OnActivate(PipelineStage row)
        {
            Edit(row);
        }

        /// <inheritdoc />
        protected override IEnumerable<ActionMenuItem> RowMenu(PipelineStage row)
        {
            return new List<ActionMenuItem>
            {
                new ActionMenuItem("Edit", () => Edit(row), "Enter"),
                new ActionMenuItem("Move up", () => Move(-1), "Alt+Up"),
                new ActionMenuItem("Move down", () => Move(1), "Alt+Down"),
                new ActionMenuItem("Remove", () => OnDeleteRow(row), "Del")
            };
        }

        /// <inheritdoc />
        protected override IEnumerable<ArmadaCommand> ExtraCommands()
        {
            return new List<ArmadaCommand>
            {
                Command(ScreenKey + ".work", "The work", DescribeWork, null, "w"),
                Command(ScreenKey + ".suggest", "Suggest a pipeline", Suggest, null, "g"),
                Command(ScreenKey + ".judge", "Judge strength", ChooseJudgeStrength, null, "t"),
                Command(ScreenKey + ".use", "Use it in Dispatch", Use, null, "u"),
                Command(ScreenKey + ".save", "Save to Pipelines", Save, null, "k")
            };
        }

        #endregion

        #region Private-Methods

        private string DutyOf(PipelineStage step)
        {
            if (step.Duty.HasValue) return DutyText.Name(step.Duty.Value, Context.Loc.T);
            Employee? employee = _Employees?.FirstOrDefault(e => e.Name == step.EmployeeName);
            return employee == null || employee.Duties.Count == 0 ? T("Default duty") : DutyText.Name(employee.Duties[0], Context.Loc.T);
        }

        private IEnumerable<PipelineCompositionFinding> Findings(PipelineStage? step)
        {
            int? order = step == null ? null : Steps.IndexOf(step) + 1;
            return Checked == null ? Enumerable.Empty<PipelineCompositionFinding>() : Checked.Findings.Where(f => f.StageOrder == order);
        }

        private PipelineComposeRequest Request()
        {
            for (int i = 0; i < Steps.Count; i++) Steps[i].Order = i + 1;
            return new PipelineComposeRequest { Stages = Steps.ToList(), Description = _Work.Length == 0 ? null : _Work, JudgeStrength = _JudgeStrength };
        }

        // The steps are drawn again and checked again. An answer about older steps is dropped.
        private void Changed(PipelineStage? selected)
        {
            int version = ++_Version;
            Checked = null;
            _CheckError = null;
            Grid.SetLocalRows(Steps);
            if (selected != null) Grid.MoveCursor(Steps.IndexOf(selected));
            Say();
            if (Steps.Count == 0) return;
            ScreenOps.Run(Context, () => Context.Client.Pipelines.ComposeAsync(Request(), true), found =>
            {
                if (version != _Version) return;
                Checked = found;
                Say();
            }, "The steps could not be checked.", ex =>
            {
                if (version != _Version) return;
                _CheckError = ex.Message;
                Say();
            });
        }

        // Below the list: what is wrong with the selected step in full, what is wrong with the whole, or that nothing is.
        private void Say()
        {
            _WorkLine.Text = T("The work") + ": " + _Work.Replace('\n', ' ');
            List<string> lines = new List<string>();
            if (Steps.Count == 0) lines.Add(_Employees == null ? T("Loading...") : "");
            else if (_CheckError != null) lines.Add(T("The steps could not be checked.") + " " + _CheckError);
            else if (Checked == null) lines.Add(T("Checking the steps..."));
            else if (Checked.Valid) lines.Add(T("Nothing speaks against this pipeline."));
            else
            {
                lines.Add(Checked.Findings.Count == 1 ? T("1 thing to fix before it can run.") : Context.Loc.T("{{count}} things to fix before it can run.", LocalizationArgs.Of("count", Checked.Findings.Count)));
                foreach (PipelineCompositionFinding finding in Findings(null)) lines.Add(T(ComposerText.Rule(finding.Rule)));
                PipelineStage? current = Grid.Current;
                if (current != null)
                {
                    foreach (PipelineCompositionFinding finding in Findings(current))
                        lines.Add(Context.Loc.T("Step {{number}}", LocalizationArgs.Of("number", finding.StageOrder ?? 0)) + ": " + T(ComposerText.Rule(finding.Rule)));
                }
            }

            _Verdict.Text = String.Join("\n", lines);
            _Verdict.Style = Checked != null && Checked.Valid ? t => t.Success : _CheckError != null ? t => t.Error : t => t.Warning;
        }

        private void Edit(PipelineStage? step)
        {
            if (_Employees == null) return;
            FormView form = new FormView();
            SelectField<string> employee = form.AddField("Employee", new SelectField<string>());
            employee.ModalHost = Context.Modals;
            employee.PickerTitle = "Choose an employee";
            employee.Placeholder = "Choose an employee";
            employee.Options = EntityLookups.Options(_Employees, e => e.Name, e => e.Name, e => DutyText.Names(e.Duties, Context.Loc.T));
            if (step != null) employee.SetValue(step.EmployeeName);
            SelectField<DutyEnum?> duty = form.AddField("Duty", new SelectField<DutyEnum?>());
            duty.ModalHost = Context.Modals;
            duty.PickerTitle = "Duty";
            Action<DutyEnum?> offer = chosen =>
            {
                List<DutyEnum> duties = _Employees.FirstOrDefault(e => e.Name == employee.Value)?.Duties ?? new List<DutyEnum>();
                duty.Options = new List<SelectOption<DutyEnum?>> { new SelectOption<DutyEnum?>(null, duties.Count == 0 ? Context.Loc.T("Default duty") : Context.Loc.T("Default duty ({{duty}})", LocalizationArgs.Of("duty", DutyText.Name(duties[0], Context.Loc.T)))) };
                duty.Options.AddRange(duties.Select(d => new SelectOption<DutyEnum?>(d, DutyText.Name(d, Context.Loc.T))));
                duty.Choose(duty.Options.FirstOrDefault(o => o.Value == chosen) ?? duty.Options[0]);
            };
            offer(step?.Duty);
            employee.ValueChanged += (s, e) => offer(null);
            CheckField review = form.AddField("", new CheckField("A person approves this step", step?.RequiresReview ?? false));
            form.MarkClean();
            form.Scope.FocusFirst();
            FormModal modal = new FormModal(step == null ? "Add a step" : Context.Loc.T("Step {{number}}", LocalizationArgs.Of("number", Steps.IndexOf(step) + 1)), form, Context, "Save");
            modal.SubmitAsync = () => System.Threading.Tasks.Task.FromResult<string?>(String.IsNullOrEmpty(employee.Value) ? "Choose an employee" : null);
            Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                PipelineStage edited = step ?? new PipelineStage();
                edited.EmployeeName = employee.Value!;
                edited.EmployeeId = _Employees.FirstOrDefault(e => e.Name == employee.Value)?.Id;
                edited.Duty = duty.Value;
                edited.RequiresReview = review.Value;
                if (step == null) Steps.Add(edited);
                Changed(edited);
            });
        }

        private void Move(int by)
        {
            PipelineStage? step = Grid.Current;
            int at = step == null ? -1 : Steps.IndexOf(step);
            if (at < 0 || at + by < 0 || at + by >= Steps.Count) return;
            Steps.RemoveAt(at);
            Steps.Insert(at + by, step!);
            Changed(step);
        }

        private void DescribeWork()
        {
            AskWork(null);
        }

        private void AskWork(Action? then)
        {
            FormView form = new FormView();
            MultilineField what = form.AddField("What needs doing (optional)", new MultilineField(_Work) { Dispatcher = Context.Dispatcher, WordWrap = true }, null, 6);
            what.ExternalEditor = value => Context.External.EditTextAsync(value);
            form.MarkClean();
            form.Scope.FocusFirst();
            FormModal modal = new FormModal("The work", form, Context, "Save");
            modal.SubmitAsync = () => System.Threading.Tasks.Task.FromResult<string?>(then != null && what.Value.Trim().Length == 0 ? "Describe the work first." : null);
            Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                _Work = what.Value.Trim();
                Say();
                then?.Invoke();
            });
        }

        private void Suggest()
        {
            if (_Work.Length == 0)
            {
                AskWork(Suggest);
                return;
            }

            string title = _Work.Split('\n')[0].Trim();
            PipelineSuggestRequest request = new PipelineSuggestRequest { Title = title.Length > 200 ? title.Substring(0, 200) : title, Description = _Work, MaxResults = 5 };
            ScreenOps.Run(Context, () => Context.Client.Pipelines.SuggestAsync(request), found =>
            {
                if (found == null || found.Suggestions.Count == 0)
                {
                    ScreenOps.Toast(Context, NotificationSeverityEnum.Info, "There is no pipeline to suggest yet.");
                    return;
                }

                PickerModal<string> picker = new PickerModal<string>("Suggested pipelines", found.Suggestions.Select(s => new SelectOption<string>(s.PipelineName, s.PipelineName + " - " + ComposerText.Record(Context.Loc, s))), Context.Loc, Context.Theme.Current);
                Context.Modals.Show(picker, result =>
                {
                    if (result is SelectOption<string> chosen) StartFrom(chosen.Value);
                });
            }, "No pipeline could be suggested.");
        }

        private void StartFrom(string name)
        {
            ScreenOps.Run(Context, () => Context.Client.Pipelines.GetAsync(name), pipeline =>
            {
                if (pipeline == null) return;
                Steps.Clear();
                foreach (PipelineStage stage in pipeline.Stages.OrderBy(s => s.Order))
                {
                    // The steps become part of another pipeline, so they get ids of their own.
                    stage.Id = new PipelineStage().Id;
                    stage.PipelineId = null;
                    Steps.Add(stage);
                }

                Changed(Steps.FirstOrDefault());
            }, "No pipeline could be suggested.");
        }

        private void ChooseJudgeStrength()
        {
            PickerModal<string> picker = new PickerModal<string>("Judge strength", PipelineForms.JudgeStrengthOptions(Context), Context.Loc, Context.Theme.Current);
            picker.List.SelectValue(_JudgeStrength.ToString());
            Context.Modals.Show(picker, result =>
            {
                if (!(result is SelectOption<string> chosen) || !Enum.TryParse(chosen.Value, out JudgeStrengthPolicyEnum strength)) return;
                _JudgeStrength = strength;
                Changed(Grid.Current);
            });
        }

        // A key that does nothing would leave the person guessing, so what is in the way is said.
        private bool NotReady()
        {
            if (Ready) return false;
            ScreenOps.Toast(Context, NotificationSeverityEnum.Warning, Steps.Count == 0 ? "Add at least one step." : Checked == null && _CheckError == null ? "Checking the steps..." : "Something speaks against these steps. It is listed below them.");
            return true;
        }

        private void Use()
        {
            if (NotReady()) return;
            ScreenOps.Run(Context, () => Context.Client.Pipelines.ComposeAsync(Request()), made =>
            {
                if (made == null || !made.Valid || made.Pipeline == null)
                {
                    Checked = made;
                    Say();
                    return;
                }

                Context.Navigate(OpsHandoff.Composed(made.Pipeline, _Work));
            }, "The pipeline could not be made.");
        }

        private void Save()
        {
            if (NotReady()) return;
            FormView form = new FormView();
            InputField name = form.AddField("Name", new InputField());
            form.MarkClean();
            form.Scope.FocusFirst();
            Pipeline? saved = null;
            FormModal modal = new FormModal("Save to Pipelines", form, Context, "Save");
            modal.SubmitAsync = async () =>
            {
                if (name.Value.Trim().Length == 0) return "Enter a name.";
                PipelineComposeRequest request = Request();
                Pipeline body = new Pipeline(name.Value.Trim()) { Description = request.Description, Stages = request.Stages, JudgeStrength = _JudgeStrength };
                saved = await Context.Client.Pipelines.CreateAsync(body).ConfigureAwait(false);
                return null;
            };
            Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok || saved == null) return;
                ScreenOps.Toast(Context, NotificationSeverityEnum.Success, "Pipeline \"{{name}}\" created.", LocalizationArgs.Of("name", saved.Name));
                Context.Navigate("/pipelines/" + Uri.EscapeDataString(saved.Name));
            });
        }

        #endregion
    }
}
