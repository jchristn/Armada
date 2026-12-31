namespace Armada.Tui.Screens.Operations
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Build;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Text;
    using Armada.Tui.Widgets;
    using TUIKit;
    using TUIKit.Input;
    using TUIKit.Widgets;

    /// <summary>
    /// Create Voyage (W3.9, <c>/voyages/create</c>), the dashboard's VoyageCreate page: title, description, vessel,
    /// pipeline (or inherit), landing mode (or inherit), playbooks with a delivery mode, and the
    /// missions list (title, priority, description; <c>Ctrl+N</c> adds, <c>Ctrl+D</c> removes the focused one).
    /// <c>Alt+P</c> previews the black box overlap warnings and brief lint of each mission, <c>Ctrl+S</c> creates the voyage and opens it (showing any warnings the response carries); <c>Esc</c> returns to Voyages. Not thread-safe.
    /// </summary>
    public class VoyageCreateScreen : OpsScreen
    {
        #region Public-Members

        /// <summary>
        /// The form (rebuilt when missions are added or removed).
        /// </summary>
        public FormView Form { get; private set; } = new FormView();

        /// <summary>
        /// Title.
        /// </summary>
        public InputField VoyageTitle { get; } = new InputField();

        /// <summary>
        /// Description.
        /// </summary>
        public OpsTextArea VoyageDescription { get; } = new OpsTextArea();

        /// <summary>
        /// Vessel.
        /// </summary>
        public SelectField<string> Vessel { get; }

        /// <summary>
        /// Pipeline (value: name; empty inherits).
        /// </summary>
        public SelectField<string> Pipeline { get; }

        /// <summary>
        /// Landing mode (value: enum name; empty inherits the vessel's mode, then the global default).
        /// </summary>
        public SelectField<string> LandingMode { get; }

        /// <summary>
        /// Playbooks.
        /// </summary>
        public MultiSelectField<string> Playbooks { get; } = new MultiSelectField<string>();

        /// <summary>
        /// Delivery mode for the selected playbooks.
        /// </summary>
        public SelectField<string> DeliveryMode { get; }

        /// <summary>
        /// Mission titles.
        /// </summary>
        public List<InputField> MissionTitles { get; } = new List<InputField>();

        /// <summary>
        /// Mission priorities.
        /// </summary>
        public List<InputField> MissionPriorities { get; } = new List<InputField>();

        /// <summary>
        /// Mission descriptions.
        /// </summary>
        public List<OpsTextArea> MissionDescriptions { get; } = new List<OpsTextArea>();

        /// <summary>
        /// Mission employees ("" leaves the choice to the pipeline).
        /// </summary>
        public List<SelectField<string>> MissionEmployees { get; } = new List<SelectField<string>>();

        /// <summary>
        /// Mission modes ("" is Implementation).
        /// </summary>
        public List<SelectField<string>> MissionModes { get; } = new List<SelectField<string>>();

        /// <summary>
        /// Captain target for every mission that names none (Default routing sends none).
        /// </summary>
        public CaptainTargetSelector Target { get; }

        /// <summary>
        /// True while creating.
        /// </summary>
        public bool Submitting { get; private set; } = false;

        /// <inheritdoc />
        public override bool CanFocus { get; set; } = true;

        /// <inheritdoc />
        public override IReadOnlyList<KeyValuePair<string, string>> TypingHints
        {
            get
            {
                return new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("Ctrl+S", "Create Voyage"),
                    new KeyValuePair<string, string>("Ctrl+N", "Add Mission"),
                    new KeyValuePair<string, string>("Ctrl+D", "Remove"),
                    new KeyValuePair<string, string>("Ctrl+E", "Editor"),
                    new KeyValuePair<string, string>("Alt+P", "Preview overlaps")
                };
            }
        }

        /// <inheritdoc />
        public override IReadOnlyList<KeyValuePair<string, string>> Hints
        {
            get
            {
                return new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("Ctrl+S", "Create Voyage"),
                    new KeyValuePair<string, string>("Ctrl+N", "Add Mission"),
                    new KeyValuePair<string, string>("Ctrl+D", "Remove"),
                    new KeyValuePair<string, string>("Ctrl+E", "Editor"),
                    new KeyValuePair<string, string>("Alt+P", "Preview overlaps"),
                    new KeyValuePair<string, string>("Esc", "Cancel"),
                };
            }
        }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public VoyageCreateScreen(RouteMatch route, TuiContext context)
            : base(route, context, "VoyageCreateScreen", "Create Voyage")
        {
            VoyageTitle.Placeholder = "Name for this batch of missions";
            VoyageDescription.Placeholder = "Optional description for the voyage...";
            VoyageDescription.ExternalEditor = (text, done) => EditExternally(text, done);
            Vessel = NewSelect("Vessel", new List<SelectOption<string>>(), "Select a vessel...");
            Pipeline = NewSelect("Pipeline", new List<SelectOption<string>> { new SelectOption<string>("", Tr("Inherit (vessel, then fleet, then WorkerOnly)")) });
            Pipeline.SetValue("");
            LandingMode = NewSelect("Landing Mode", LandingModeInfo.Voyage.Select(m => new SelectOption<string>(m.Value, Tr(m.Label), Tr(m.Description))).ToList());
            LandingMode.SetValue("");
            LandingMode.ValueChanged += (s, e) =>
            {
                FormRow? row = Form.Rows.FirstOrDefault(r => ReferenceEquals(r.Field, LandingMode));
                if (row != null) row.Hint = LandingModeInfo.ForVoyage(LandingMode.Value).Description;
            };
            Playbooks.ModalHost = context.Modals;
            Playbooks.PickerTitle = "Playbooks";
            Playbooks.Placeholder = "None";
            DeliveryMode = NewSelect("Delivery mode", new List<SelectOption<string>>
            {
                new SelectOption<string>("InlineFullContent", Tr("Inline Full Content"), Tr("Inject the complete markdown into the mission instructions.")),
                new SelectOption<string>("InstructionWithReference", Tr("Instruction With Reference"), Tr("Tell the model to read the materialized playbook path outside the worktree.")),
                new SelectOption<string>("AttachIntoWorktree", Tr("Attach Into Worktree"), Tr("Materialize the playbook in `.armada/playbooks/` and instruct the model to read it there.")),
            });
            DeliveryMode.SetValue("InstructionWithReference");
            Target = new CaptainTargetSelector(context, () => IsLive);
            Target.VesselId = () => Vessel.Value;
            Target.Employee = () => MissionEmployees.Count > 0 && !String.IsNullOrWhiteSpace(MissionEmployees[0].Value) ? MissionEmployees[0].Value : null;
            Track(Target);
            Target.LoadLogins();
            Vessel.ValueChanged += (s, e) => Target.SchedulePreview();
            Reference.Changed += (s, name) => ApplyReference(name);
            Reference.Ensure("vessels", "pipelines", "playbooks", "employees", "captains");
            AddMissionFields();
            Rebuild();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Add a mission row.
        /// </summary>
        public void AddMission()
        {
            AddMissionFields();
            Rebuild();
            Form.Scope.Focus(MissionTitles[MissionTitles.Count - 1]);
        }

        /// <summary>
        /// Remove a mission row (the dashboard keeps at least one).
        /// </summary>
        /// <param name="index">Index.</param>
        public void RemoveMission(int index)
        {
            if (MissionTitles.Count <= 1 || index < 0 || index >= MissionTitles.Count) return;
            MissionTitles.RemoveAt(index);
            MissionPriorities.RemoveAt(index);
            MissionDescriptions.RemoveAt(index);
            MissionEmployees.RemoveAt(index);
            MissionModes.RemoveAt(index);
            Rebuild();
        }

        /// <summary>
        /// Validate and create the voyage.
        /// </summary>
        public void Submit()
        {
            if (Submitting) return;
            if (VoyageTitle.Value.Trim().Length == 0)
            {
                ShowMessage(Tr("Voyage title is required."));
                return;
            }

            if (String.IsNullOrEmpty(Vessel.Value))
            {
                ShowMessage(Tr("Please select a vessel."));
                return;
            }

            List<DispatchRequest> missions = new List<DispatchRequest>();
            for (int i = 0; i < MissionTitles.Count; i++)
            {
                string t = MissionTitles[i].Value.Trim();
                if (t.Length == 0) continue;
                DispatchRequest m = new DispatchRequest();
                m.Title = t;
                string d = MissionDescriptions[i].Text.Trim();
                m.Description = d.Length > 0 ? d : t;
                m.VesselId = Vessel.Value;
                m.Priority = Int32.TryParse(MissionPriorities[i].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int p) && p != 0 ? p : 100;
                if (!String.IsNullOrWhiteSpace(MissionEmployees[i].Value)) m.Employee = MissionEmployees[i].Value!.Trim();
                if (Enum.TryParse<MissionModeEnum>(MissionModes[i].Value ?? "", out MissionModeEnum missionMode) && missionMode != MissionModeEnum.Implementation) m.Mode = missionMode;
                missions.Add(m);
            }

            if (missions.Count == 0)
            {
                ShowMessage(Tr("At least one mission with a title is required."));
                return;
            }

            string? targetError = Target.Validate();
            if (targetError != null)
            {
                ShowMessage(Tr(targetError));
                return;
            }

            VoyageCreateRequest req = new VoyageCreateRequest();
            req.Title = VoyageTitle.Value.Trim();
            req.CaptainTarget = Target.Build();
            string desc = VoyageDescription.Text.Trim();
            req.Description = desc.Length > 0 ? desc : null;
            req.VesselId = Vessel.Value;
            if (!String.IsNullOrEmpty(Pipeline.Value)) req.Pipeline = Pipeline.Value;
            if (Enum.TryParse<LandingModeEnum>(LandingMode.Value ?? "", out LandingModeEnum landingMode)) req.LandingMode = landingMode;
            req.Missions = missions;
            PlaybookDeliveryModeEnum mode = Enum.TryParse(DeliveryMode.Value, out PlaybookDeliveryModeEnum dm) ? dm : PlaybookDeliveryModeEnum.InstructionWithReference;
            if (Playbooks.Values.Count > 0)
            {
                req.SelectedPlaybooks = Playbooks.Values.Select(id => new SelectedPlaybook { PlaybookId = id, DeliveryMode = mode }).ToList();
            }

            string title = req.Title;
            Submitting = true;
            Call((c, t) => c.Voyages.CreateAsync(req, t), v =>
            {
                Submitting = false;
                Toast(NotificationSeverityEnum.Success, Tr("Voyage \"{{title}}\" created.", LocalizationArgs.Of("title", title)));
                if (v != null) BlackBoxDispatchPreview.ShowWarnings(this, v.OverlapWarnings, v.BriefLintWarnings, v.RoutingAdvice);
                if (v != null && !String.IsNullOrEmpty(v.Id)) Context.Navigate("/voyages/" + Uri.EscapeDataString(v.Id));
            }, null, ex =>
            {
                Submitting = false;
                ShowMessage(String.IsNullOrEmpty(ex.Message) ? Tr("Failed to create voyage.") : ex.Message);
            });
        }

        /// <inheritdoc />
        public override IEnumerable<ArmadaCommand> Commands()
        {
            List<ArmadaCommand> list = new List<ArmadaCommand>();
            ArmadaCommand create = new ArmadaCommand(ScreenKey + ".create", "Create Voyage", CommandMenuEnum.Actions, Submit, "ctrl+s");
            create.Dispatch = false;
            list.Add(create);
            ArmadaCommand add = new ArmadaCommand(ScreenKey + ".add-mission", "Add Mission", CommandMenuEnum.Actions, AddMission, "ctrl+n");
            add.Dispatch = false;
            list.Add(add);
            ArmadaCommand preview = new ArmadaCommand(ScreenKey + ".preview", "Preview overlaps and brief lint", CommandMenuEnum.Actions, Preview, "alt+p");
            preview.Dispatch = false;
            list.Add(preview);
            ArmadaCommand cancel = new ArmadaCommand(ScreenKey + ".cancel", "Cancel", CommandMenuEnum.Actions, () => Context.Navigate("/missions?tab=voyages"));
            cancel.Dispatch = false;
            list.Add(cancel);
            return list;
        }

        /// <inheritdoc />
        public override bool HandleKey(KeyEvent key)
        {
            bool ctrl = (key.Modifiers & KeyModifiers.Ctrl) != 0;
            if (ctrl && key.Code == KeyCode.Character)
            {
                char c = Char.ToLowerInvariant((char)key.Rune);
                if (c == 'n')
                {
                    AddMission();
                    return true;
                }

                if (c == 'd')
                {
                    int idx = FocusedMission();
                    if (idx >= 0) RemoveMission(idx);
                    return true;
                }
            }

            if (key.Code == KeyCode.Character && key.Modifiers == KeyModifiers.Alt && Char.ToLowerInvariant((char)key.Rune) == 'p')
            {
                Preview();
                return true;
            }

            return Scope.HandleKey(key);
        }

        /// <summary>
        /// The black box dispatch preview of every mission with a title or description (overlaps on the chosen vessel
        /// and the brief lint); nothing is created.
        /// </summary>
        public void Preview()
        {
            List<KeyValuePair<string, string>> missions = new List<KeyValuePair<string, string>>();
            for (int i = 0; i < MissionTitles.Count; i++) missions.Add(new KeyValuePair<string, string>(MissionTitles[i].Value, MissionDescriptions[i].Text));
            BlackBoxDispatchPreview.Run(this, Vessel.Value, missions, Pipeline.Value);
        }

        /// <inheritdoc />
        public override void Render(ISurface surface)
        {
            int width = surface.Size.Width;
            int height = surface.Size.Height;
            SurfaceText.FillRect(surface, new Rect(0, 0, width, height), Theme.Text);
            if (width < 10 || height < 4) return;
            SurfaceText.Draw(surface, 0, 0, Tr("Voyages") + " / " + Tr("Create Voyage"), Theme.Muted, width);
            SurfaceText.Draw(surface, 0, 1, Tr("Create Voyage"), Theme.Accent.WithAttribute(CellAttributes.Bold, true), width);
            string hint = Submitting ? Tr("Creating...") : "Ctrl+N " + Tr("Add Mission") + "   Ctrl+D " + Tr("Remove");
            SurfaceText.Draw(surface, Math.Max(0, width - TextCells.Width(hint)), 1, hint, Theme.Muted, width);
            Scope.RenderChild(surface, Form, new Rect(0, 3, width, Math.Max(1, height - 3)));
        }

        #endregion

        #region Private-Methods

        private void ApplyReference(string name)
        {
            if (name == "vessels")
            {
                string? v = Vessel.Value;
                Vessel.Options = Reference.Vessels.Select(x => new SelectOption<string>(x.Id, x.Name + " (" + x.Id + ")")).ToList();
                if (v != null) Vessel.SetValue(v);
            }
            else if (name == "pipelines")
            {
                string? p = Pipeline.Value;
                List<SelectOption<string>> options = new List<SelectOption<string>> { new SelectOption<string>("", Tr("Inherit (vessel, then fleet, then WorkerOnly)")) };
                options.AddRange(Reference.Pipelines.Select(x => new SelectOption<string>(x.Name, x.Name + " (" + String.Join(" -> ", (x.Stages ?? new List<PipelineStage>()).Select(s => s.EmployeeName)) + ")")));
                Pipeline.Options = options;
                Pipeline.SetValue(p ?? "");
            }
            else if (name == "employees")
            {
                foreach (SelectField<string> employee in MissionEmployees) ApplyEmployeeOptions(employee);
            }
            else if (name == "captains")
            {
                Target.SetCaptains(Reference.Captains);
            }
            else if (name == "playbooks")
            {
                Playbooks.Options = Reference.Playbooks.Where(p => p.Active).Select(p => new SelectOption<string>(p.Id, p.FileName, p.Description ?? "")).ToList();
            }
        }

        private void AddMissionFields()
        {
            InputField title = new InputField();
            title.Placeholder = "What needs to be done?";
            InputField priority = new InputField();
            priority.Value = "100";
            priority.Validator = v => Int32.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int p) && p >= 0 && p <= 1000 ? null : "Enter a number from 0 to 1000.";
            OpsTextArea description = new OpsTextArea();
            description.Placeholder = "Detailed instructions for the AI captain...";
            description.ExternalEditor = (text, done) => EditExternally(text, done);
            MissionTitles.Add(title);
            MissionPriorities.Add(priority);
            MissionDescriptions.Add(description);
            SelectField<string> employee = NewSelect("Employee", new List<SelectOption<string>>());
            ApplyEmployeeOptions(employee);
            MissionEmployees.Add(employee);
            SelectField<string> mode = NewSelect("Mode", new List<SelectOption<string>>
            {
                new SelectOption<string>("", Tr("Implementation (changes code)")),
                new SelectOption<string>("Audit", Tr("Audit (read-only report)"), Tr("The captain writes a report; an empty diff counts as success.")),
                new SelectOption<string>("Research", Tr("Research (read-only report)"), Tr("The captain writes a report; an empty diff counts as success.")),
            });
            mode.SetValue("");
            MissionModes.Add(mode);
        }

        private void ApplyEmployeeOptions(SelectField<string> field)
        {
            string? current = field.Value;
            List<SelectOption<string>> options = Reference.EmployeeOptions("From the pipeline");
            field.Options = options.GroupBy(o => o.Value).Select(g => g.First()).ToList();
            field.SetValue(current ?? "");
        }

        private int FocusedMission()
        {
            IWidget? focused = Form.Scope.Focused;
            for (int i = 0; i < MissionTitles.Count; i++)
            {
                if (ReferenceEquals(focused, MissionTitles[i]) || ReferenceEquals(focused, MissionPriorities[i]) || ReferenceEquals(focused, MissionDescriptions[i])
                    || ReferenceEquals(focused, MissionEmployees[i]) || ReferenceEquals(focused, MissionModes[i])) return i;
            }

            return -1;
        }

        private void Rebuild()
        {
            IWidget? previous = Form.Scope.Focused;
            if (Scope.Children.Contains(Form)) Scope.Remove(Form);
            FormView form = new FormView();
            form.SaveButton.Label = "Create Voyage";
            form.SaveButton.Hint = "Ctrl+S";
            form.DiscardButton.Label = "Cancel";
            form.SaveRequested += (s, e) => Submit();
            form.DiscardRequested += (s, e) => Context.Navigate("/missions?tab=voyages");
            form.AddSection("Voyage Details");
            form.AddField("Title", VoyageTitle);
            form.AddField("Description", VoyageDescription, null, 3);
            form.AddField("Vessel", Vessel);
            form.AddField("Pipeline", Pipeline);
            form.AddField("Landing Mode", LandingMode, LandingModeInfo.ForVoyage(LandingMode.Value).Description);
            Target.AddTo(form, "Captain Target", "Who runs each mission that does not name its own captain. Default routing keeps employee and pipeline routing.");
            form.AddSection("Playbooks");
            form.AddField("Playbooks", Playbooks, Reference.Loaded.Contains("playbooks") && Playbooks.Options.Count == 0 ? "No active playbooks found." : null);
            form.AddField("Delivery mode", DeliveryMode);
            form.AddSection(Tr("Missions") + " (" + MissionTitles.Count + ")");
            for (int i = 0; i < MissionTitles.Count; i++)
            {
                string n = Tr("Mission {{index}}", LocalizationArgs.Of("index", i + 1));
                form.AddField(n + " " + Tr("Title"), MissionTitles[i]);
                form.AddField(n + " " + Tr("Priority"), MissionPriorities[i]);
                form.AddField(n + " " + Tr("Description"), MissionDescriptions[i], null, 2);
                form.AddField(n + " " + Tr("Employee"), MissionEmployees[i], i == 0 ? Tr("When every mission names an employee and no pipeline is chosen, each runs as one step with its employee. A multi-step pipeline picks its own employees.") : null);
                form.AddField(n + " " + Tr("Mode"), MissionModes[i]);
            }

            Form = AddChild(form);
            Scope.Focus(Form);
            if (previous != null) Form.Scope.Focus(previous);
        }

        #endregion
    }
}
