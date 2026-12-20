namespace Armada.Tui.Screens.Admin
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Modals;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Text;
    using Armada.Tui.Widgets;
    using TUIKit;
    using TUIKit.Input;

    /// <summary>
    /// The setup wizard (dashboard <c>components/SetupWizard.tsx</c>, TUI route <c>/setup</c>): Start, Fleet, Vessel,
    /// Captain, and First Answer. Each of the Fleet, Vessel, and Captain steps reuses an existing record or creates one.
    /// The last step asks the built-in executive about the vessel and shows its answer. An organization without a repository
    /// chooses No Repository Yet on the Vessel step: nothing is registered, and the executive is asked without one. Every step can be left: Skip
    /// Setup and Finish set the "setup completed" preference and open the Dashboard. <c>Ctrl+S</c> in a step form runs
    /// the step's primary action. Not thread-safe.
    /// </summary>
    public class SetupWizardScreen : ScreenBase
    {
        #region Public-Members

        /// <summary>
        /// Step titles (English).
        /// </summary>
        public static IReadOnlyList<string> StepTitles { get; } = new List<string> { "Start", "Fleet", "Vessel", "Captain", "First Answer" };

        /// <summary>
        /// Step summaries (English).
        /// </summary>
        public static IReadOnlyList<string> StepSummaries { get; } = new List<string>
        {
            "See what you will set up.",
            "Name a group for your repositories.",
            "Add a git repository.",
            "Choose an AI agent.",
            "Ask about your repository.",
        };

        /// <summary>
        /// Current step (0-4).
        /// </summary>
        public int Current { get; private set; } = 0;

        /// <summary>
        /// True while existing resources load.
        /// </summary>
        public bool Loading { get; private set; } = true;

        /// <summary>
        /// True while a step action runs.
        /// </summary>
        public bool Busy { get; private set; } = false;

        /// <summary>
        /// Result message of the last action (already translated), or null.
        /// </summary>
        public string? ResultMessage { get; private set; } = null;

        /// <summary>
        /// Kind of <see cref="ResultMessage"/>.
        /// </summary>
        public SetupWizardResultKindEnum ResultKind { get; private set; } = SetupWizardResultKindEnum.Info;

        /// <summary>
        /// Fleets.
        /// </summary>
        public List<Fleet> Fleets { get; private set; } = new List<Fleet>();

        /// <summary>
        /// Vessels.
        /// </summary>
        public List<Vessel> Vessels { get; private set; } = new List<Vessel>();

        /// <summary>
        /// Captains.
        /// </summary>
        public List<Captain> Captains { get; private set; } = new List<Captain>();

        /// <summary>
        /// Fleet step mode.
        /// </summary>
        public SetupWizardModeEnum FleetMode { get; private set; } = SetupWizardModeEnum.New;

        /// <summary>
        /// Vessel step mode.
        /// </summary>
        public SetupWizardModeEnum VesselMode { get; private set; } = SetupWizardModeEnum.New;

        /// <summary>
        /// Captain step mode.
        /// </summary>
        public SetupWizardModeEnum CaptainMode { get; private set; } = SetupWizardModeEnum.New;

        /// <summary>
        /// Existing fleet picker.
        /// </summary>
        public SelectField<string> FleetSelect { get; } = new SelectField<string>();

        /// <summary>
        /// New fleet name.
        /// </summary>
        public InputField FleetName { get; } = new InputField();

        /// <summary>
        /// New fleet description.
        /// </summary>
        public InputField FleetDescription { get; } = new InputField();

        /// <summary>
        /// Existing vessel picker.
        /// </summary>
        public SelectField<string> VesselSelect { get; } = new SelectField<string>();

        /// <summary>
        /// New vessel name.
        /// </summary>
        public InputField VesselName { get; } = new InputField();

        /// <summary>
        /// Default branch.
        /// </summary>
        public InputField DefaultBranch { get; } = new InputField();

        /// <summary>
        /// Repository URL.
        /// </summary>
        public InputField RepoUrl { get; } = new InputField();

        /// <summary>
        /// Working directory.
        /// </summary>
        public InputField WorkingDirectory { get; } = new InputField();

        /// <summary>
        /// Landing mode ("" for the Admiral default).
        /// </summary>
        public SelectField<string> LandingMode { get; } = new SelectField<string>();

        /// <summary>
        /// Enable model context accumulation.
        /// </summary>
        public ToggleField EnableModelContext { get; } = new ToggleField(true, "Enable model context accumulation");

        /// <summary>
        /// Allow concurrent missions.
        /// </summary>
        public InputField MaxParallelVoyages { get; } = new InputField { Value = "1" };

        /// <summary>
        /// How many missions should run at once: a CLI runtime gets that many single-slot captains, an API endpoint or
        /// Mux runtime one captain with that many slots (1 to 16).
        /// </summary>
        public InputField Parallelism { get; } = new InputField { Value = "1" };

        /// <summary>Maximum running agents per voyage; zero is unlimited.</summary>
        public InputField MaxParallelMissionsPerVoyage { get; } = new InputField { Value = "4" };

        /// <summary>
        /// Project context.
        /// </summary>
        public MultilineField ProjectContext { get; } = new MultilineField();

        /// <summary>
        /// Style guide.
        /// </summary>
        public MultilineField StyleGuide { get; } = new MultilineField();

        /// <summary>
        /// Existing idle captain picker.
        /// </summary>
        public SelectField<string> CaptainSelect { get; } = new SelectField<string>();

        /// <summary>
        /// New captain name.
        /// </summary>
        public InputField CaptainName { get; } = new InputField();

        /// <summary>
        /// Runtime ("" when not chosen).
        /// </summary>
        public SelectField<AgentRuntimeEnum?> Runtime { get; } = new SelectField<AgentRuntimeEnum?>();

        /// <summary>
        /// Model override.
        /// </summary>
        public InputField Model { get; } = new InputField();

        /// <summary>
        /// Capability tier ("" for not set).
        /// </summary>
        public SelectField<string> Tier { get; } = new SelectField<string>();

        /// <summary>
        /// System instructions.
        /// </summary>
        public MultilineField SystemInstructions { get; } = new MultilineField();

        /// <summary>
        /// Inference endpoint of an API endpoint captain.
        /// </summary>
        public SelectField<string> InferenceEndpoint { get; } = new SelectField<string>();

        /// <summary>
        /// Mux endpoint name.
        /// </summary>
        public InputField MuxEndpoint { get; } = new InputField();

        /// <summary>
        /// Show the advanced Mux overrides.
        /// </summary>
        public ToggleField MuxAdvanced { get; } = new ToggleField(false, "Advanced Mux Overrides");

        /// <summary>
        /// Mux base URL override.
        /// </summary>
        public InputField MuxBaseUrl { get; } = new InputField();

        /// <summary>
        /// Mux adapter type override.
        /// </summary>
        public InputField MuxAdapterType { get; } = new InputField();

        /// <summary>
        /// Mux temperature override.
        /// </summary>
        public InputField MuxTemperature { get; } = new InputField();

        /// <summary>
        /// Mux max tokens override.
        /// </summary>
        public InputField MuxMaxTokens { get; } = new InputField();

        /// <summary>
        /// Mux system prompt path override.
        /// </summary>
        public InputField MuxSystemPromptPath { get; } = new InputField();

        /// <summary>
        /// Mux approval policy override ("" for default).
        /// </summary>
        public SelectField<string> MuxApprovalPolicy { get; } = new SelectField<string>();

        /// <summary>
        /// Saved Mux endpoints for the config directory.
        /// </summary>
        public List<MuxEndpointInfo> MuxEndpoints { get; private set; } = new List<MuxEndpointInfo>();

        /// <summary>
        /// The question for the executive.
        /// </summary>
        public MultilineField Question { get; } = new MultilineField() { WordWrap = true };

        /// <summary>
        /// The first question and its answer.
        /// </summary>
        public SetupFirstAnswer Answer { get; }

        /// <summary>
        /// Fleet in use, or empty.
        /// </summary>
        public string ActiveFleetId { get; private set; } = "";

        /// <summary>
        /// Vessel in use, or empty.
        /// </summary>
        public string ActiveVesselId { get; private set; } = "";

        /// <summary>
        /// Captain in use, or empty.
        /// </summary>
        public string ActiveCaptainId { get; private set; } = "";

        /// <summary>
        /// True when the person chose No Repository Yet: setup goes on without a vessel, and the executive is asked
        /// without one.
        /// </summary>
        public bool NoRepository { get; private set; } = false;

        /// <summary>
        /// Panels by step.
        /// </summary>
        public IReadOnlyList<SetupWizardPanel> Panels
        {
            get { return _Panels; }
        }

        /// <summary>
        /// Navigation buttons (Skip Setup, Back, Next).
        /// </summary>
        public SetupWizardActionBar Navigation { get; } = new SetupWizardActionBar();

        /// <summary>
        /// Sidebar destinations related to the current step (the dashboard highlights these).
        /// </summary>
        public IReadOnlyList<string> Highlights
        {
            get { return HighlightsFor(Current); }
        }

        /// <inheritdoc />
        public override bool CanFocus { get; set; } = true;

        /// <inheritdoc />
        public override IReadOnlyList<KeyValuePair<string, string>> TypingHints
        {
            get
            {
                return new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("Ctrl+S", "Run step")
                };
            }
        }

        /// <inheritdoc />
        public override IReadOnlyList<KeyValuePair<string, string>> Hints
        {
            get
            {
                List<KeyValuePair<string, string>> hints = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("Tab", "Next field") };
                // The first step has nothing to run.
                if (Current > 0) hints.Add(new KeyValuePair<string, string>("Ctrl+S", "Run step"));
                hints.Add(new KeyValuePair<string, string>("Enter", "Press"));
                return hints;
            }
        }

        #endregion

        #region Private-Members

        private static readonly Dictionary<string, string> _LandingModeHints = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [""] = "Uses the Admiral-wide landing settings.",
            ["None"] = "Finished work stays on a branch for you to review. Choose Local Merge to land it automatically.",
            ["LocalMerge"] = "Finished work is merged into the working directory. Nothing is pushed.",
            ["MergeAndPush"] = "Finished work is integrated and verified in its dock, then pushed to the target branch. Your checkout is left untouched if it has changes.",
            ["PullRequest"] = "Finished work is pushed and opened as a pull request (needs the GitHub CLI).",
            ["MergeQueue"] = "Finished work is queued; processing the merge queue tests and merges it.",
        };

        private const int _RoomyRows = 24;
        private readonly List<SetupWizardPanel> _Panels = new List<SetupWizardPanel>();
        private readonly MarkdownView _AnswerText = new MarkdownView();
        private readonly FormView _QuestionForm = new FormView();
        private const string _NoRepositoryKey = "-";
        private string _QuestionVesselId = "";
        private readonly Button _Skip;
        private readonly Button _Back;
        private readonly Button _Next;
        private Button? _FleetPrimary = null;
        private Button? _VesselPrimary = null;
        private Button? _CaptainPrimary = null;
        private SetupWizardActionBar _FleetModes = new SetupWizardActionBar();
        private SetupWizardActionBar _VesselModes = new SetupWizardActionBar();
        private SetupWizardActionBar _CaptainModes = new SetupWizardActionBar();
        private FormView? _VesselForm = null;
        private FormView? _CaptainForm = null;
        private bool _MuxLoading = false;
        private string _MuxError = "";
        private string _InferenceHint = "";

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate and start loading existing fleets, vessels, and captains.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Context.</param>
        public SetupWizardScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
            Answer = new SetupFirstAnswer(context, RebuildAnswer);
            InitializeFields();
            _Skip = Navigation.Add("Skip Setup", Finish);
            _Back = Navigation.Add("Back", () => GoTo(Current - 1));
            _Next = Navigation.Add("Start Setup", () => { if (CanAdvance()) GoTo(Current + 1); });
            BuildPanels();
            ShowStep();
            LoadResources();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Sidebar destinations the dashboard highlights for a step.
        /// </summary>
        /// <param name="step">Step index.</param>
        /// <returns>Routes.</returns>
        public static IReadOnlyList<string> HighlightsFor(int step)
        {
            switch (step)
            {
                case 1:
                case 2:
                    return new List<string> { "/vessels" };
                case 3:
                    return new List<string> { "/captains" };
                case 4:
                    return new List<string> { TabLinks.ExecutivesPath };
                default:
                    return new List<string>();
            }
        }

        /// <summary>
        /// The Mux runtime options JSON the dashboard builds (<c>lib/mux.ts</c>), or null for other runtimes.
        /// </summary>
        /// <param name="runtime">Runtime.</param>
        /// <param name="endpoint">Endpoint.</param>
        /// <param name="baseUrl">Base URL.</param>
        /// <param name="adapterType">Adapter type.</param>
        /// <param name="temperature">Temperature text.</param>
        /// <param name="maxTokens">Max tokens text.</param>
        /// <param name="systemPromptPath">System prompt path.</param>
        /// <param name="approvalPolicy">Approval policy.</param>
        /// <returns>JSON or null.</returns>
        public static string? BuildMuxRuntimeOptionsJson(AgentRuntimeEnum? runtime, string endpoint, string baseUrl, string adapterType, string temperature, string maxTokens, string systemPromptPath, string approvalPolicy)
        {
            if (runtime != AgentRuntimeEnum.Mux) return null;
            MuxCaptainOptions options = new MuxCaptainOptions();
            options.SchemaVersion = 1;
            options.Endpoint = Normalize(endpoint);
            options.BaseUrl = Normalize(baseUrl);
            options.AdapterType = Normalize(adapterType);
            options.Temperature = Double.TryParse((temperature ?? "").Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double t) && !Double.IsNaN(t) && !Double.IsInfinity(t) ? t : (double?)null;
            options.MaxTokens = ParseLeadingInt(maxTokens);
            options.SystemPromptPath = Normalize(systemPromptPath);
            options.ApprovalPolicy = Normalize(approvalPolicy);
            JsonSerializerOptions json = new JsonSerializerOptions();
            json.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            json.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
            return JsonSerializer.Serialize(options, json);
        }

        /// <summary>
        /// True when the Next button is enabled (the step's record is chosen).
        /// </summary>
        /// <returns>True when Next is allowed.</returns>
        public bool CanAdvance()
        {
            switch (Current)
            {
                case 0: return !Loading;
                case 1: return ActiveFleet() != null;
                case 2: return ActiveVessel() != null || NoRepository;
                case 3: return ActiveCaptain() != null;
                default: return false;
            }
        }

        /// <summary>
        /// Go to a step (clears the result message).
        /// </summary>
        /// <param name="index">Step index.</param>
        public void GoTo(int index)
        {
            if (index < 0 || index >= StepTitles.Count) return;
            Current = index;
            ResultMessage = null;
            ShowStep();
            if (Current == StepTitles.Count - 1) EnterFirstAnswer();
        }

        /// <summary>
        /// Switch the fleet step between existing and new.
        /// </summary>
        /// <param name="mode">Mode.</param>
        public void SetFleetMode(SetupWizardModeEnum mode)
        {
            if (mode == SetupWizardModeEnum.Existing && Fleets.Count == 0) return;
            FleetMode = mode;
            RebuildFleetBody();
        }

        /// <summary>
        /// Switch the vessel step between existing and new.
        /// </summary>
        /// <param name="mode">Mode.</param>
        public void SetVesselMode(SetupWizardModeEnum mode)
        {
            if (mode == SetupWizardModeEnum.Existing && Vessels.Count == 0) return;
            VesselMode = mode;
            RebuildVesselBody();
        }

        /// <summary>
        /// Switch the captain step between an existing idle captain and a new one.
        /// </summary>
        /// <param name="mode">Mode.</param>
        public void SetCaptainMode(SetupWizardModeEnum mode)
        {
            if (mode == SetupWizardModeEnum.Existing && IdleCaptains().Count == 0) return;
            CaptainMode = mode;
            RebuildCaptainBody();
        }

        /// <summary>
        /// Idle captains that are switched on (the only ones offered for reuse), those that can answer a question first.
        /// </summary>
        /// <returns>Captains.</returns>
        public List<Captain> IdleCaptains()
        {
            return Captains.Where(c => c.State == CaptainStateEnum.Idle && c.Active).OrderBy(c => SetupFirstAnswer.CanHost(c) ? 0 : 1).ToList();
        }

        /// <summary>
        /// Fleet step: use the chosen fleet or create one.
        /// </summary>
        public void SubmitFleet()
        {
            if (Busy || Loading) return;
            ResultMessage = null;
            if (FleetMode == SetupWizardModeEnum.Existing)
            {
                Fleet? selected = Fleets.FirstOrDefault(f => f.Id == FleetSelect.Value);
                if (selected == null)
                {
                    SetResult(SetupWizardResultKindEnum.Error, L("Choose a fleet before continuing."));
                    return;
                }

                ActiveFleetId = selected.Id;
                SetResult(SetupWizardResultKindEnum.Success, Context.Loc.T("Using {{entity}} \"{{name}}\".", LocalizationArgs.Of("entity", L("Fleet").ToLowerInvariant(), "name", selected.Name)));
                Advance(2);
                return;
            }

            if (FleetName.Value.Trim().Length == 0)
            {
                SetResult(SetupWizardResultKindEnum.Error, L("Fleet name is required."));
                ShowField(FleetName);
                return;
            }

            Fleet payload = new Fleet(FleetName.Value.Trim());
            string description = FleetDescription.Value.Trim();
            payload.Description = description.Length > 0 ? description : null;
            RunStep(() => Context.Client.Fleets.CreateAsync(payload), fleet =>
            {
                if (fleet == null) return;
                Fleets = Upsert(Fleets, fleet, f => f.Id);
                RefreshFleetOptions();
                FleetSelect.SetValue(fleet.Id);
                ActiveFleetId = fleet.Id;
                FleetMode = SetupWizardModeEnum.Existing;
                RebuildFleetBody();
                SetResult(SetupWizardResultKindEnum.Success, Context.Loc.T("Created {{entity}} \"{{name}}\".", LocalizationArgs.Of("entity", L("Fleet").ToLowerInvariant(), "name", fleet.Name)));
                Advance(2);
            }, message => Context.Loc.T("{{entity}} creation failed: {{message}}", LocalizationArgs.Of("entity", L("Fleet"), "message", message)));
        }

        /// <summary>
        /// Vessel step: use the chosen vessel or register one.
        /// </summary>
        public void SubmitVessel()
        {
            if (Busy || Loading) return;
            ResultMessage = null;
            if (VesselMode == SetupWizardModeEnum.Existing)
            {
                Vessel? selected = Vessels.FirstOrDefault(v => v.Id == VesselSelect.Value);
                if (selected == null)
                {
                    SetResult(SetupWizardResultKindEnum.Error, L("Choose a vessel before continuing."));
                    return;
                }

                ActiveVesselId = selected.Id;
                NoRepository = false;
                if (!String.IsNullOrEmpty(selected.FleetId)) ActiveFleetId = selected.FleetId!;
                SetResult(SetupWizardResultKindEnum.Success, Context.Loc.T("Using {{entity}} \"{{name}}\".", LocalizationArgs.Of("entity", L("Vessel").ToLowerInvariant(), "name", selected.Name)));
                Advance(3);
                return;
            }

            if (VesselName.Value.Trim().Length == 0)
            {
                SetResult(SetupWizardResultKindEnum.Error, L("Vessel name is required."));
                ShowField(VesselName);
                return;
            }

            if (RepoUrl.Value.Trim().Length == 0)
            {
                SetResult(SetupWizardResultKindEnum.Error, L("Repository URL is required."));
                ShowField(RepoUrl);
                return;
            }

            string landing = LandingMode.Value ?? "";
            if (landing == "LocalMerge" && WorkingDirectory.Value.Trim().Length == 0)
            {
                SetResult(SetupWizardResultKindEnum.Error, L("Local Merge needs a working directory to merge into."));
                ShowField(WorkingDirectory);
                return;
            }

            Vessel payload = new Vessel(VesselName.Value.Trim(), RepoUrl.Value.Trim());
            payload.DefaultBranch = DefaultBranch.Value.Trim().Length > 0 ? DefaultBranch.Value.Trim() : "main";
            payload.EnableModelContext = EnableModelContext.Value;
            payload.MaxParallelVoyages = Int32.TryParse(MaxParallelVoyages.Value, out int pv) ? pv : 1;
            payload.MaxParallelMissionsPerVoyage = Int32.TryParse(MaxParallelMissionsPerVoyage.Value, out int pm) ? pm : 4;
            if (ActiveFleetId.Length > 0) payload.FleetId = ActiveFleetId;
            if (WorkingDirectory.Value.Trim().Length > 0) payload.WorkingDirectory = WorkingDirectory.Value.Trim();
            if (ProjectContext.Value.Trim().Length > 0) payload.ProjectContext = ProjectContext.Value.Trim();
            if (StyleGuide.Value.Trim().Length > 0) payload.StyleGuide = StyleGuide.Value.Trim();
            if (landing.Length > 0 && Enum.TryParse<LandingModeEnum>(landing, out LandingModeEnum mode)) payload.LandingMode = mode;
            RunStep(() => Context.Client.Vessels.CreateAsync(payload), vessel =>
            {
                if (vessel == null) return;
                Vessels = Upsert(Vessels, vessel, v => v.Id);
                RefreshVesselOptions();
                VesselSelect.SetValue(vessel.Id);
                ActiveVesselId = vessel.Id;
                NoRepository = false;
                VesselMode = SetupWizardModeEnum.Existing;
                RebuildVesselBody();
                SetResult(SetupWizardResultKindEnum.Success, Context.Loc.T("Registered vessel \"{{name}}\".", LocalizationArgs.Of("name", vessel.Name)));
                Advance(3);
            }, message => Context.Loc.T("Vessel registration failed: {{message}}", LocalizationArgs.Of("message", message)));
        }

        /// <summary>
        /// Vessel step: go on without a repository. Nothing is registered; the captain step follows, and the first question
        /// is one the executive can answer without a repository. A repository can be added later under Vessels.
        /// </summary>
        public void SkipRepository()
        {
            if (Busy || Loading) return;
            NoRepository = true;
            ActiveVesselId = "";
            SetResult(SetupWizardResultKindEnum.Info, L("No repository for now. You can add one later under Vessels."));
            Advance(3);
        }

        /// <summary>
        /// Captain step: use the chosen idle captain or create one.
        /// </summary>
        public void SubmitCaptain()
        {
            if (Busy || Loading) return;
            ResultMessage = null;
            if (CaptainMode == SetupWizardModeEnum.Existing)
            {
                Captain? selected = IdleCaptains().FirstOrDefault(c => c.Id == CaptainSelect.Value);
                if (selected == null)
                {
                    SetResult(SetupWizardResultKindEnum.Error, L("Choose a captain before continuing."));
                    return;
                }

                if (!SetupFirstAnswer.CanHost(selected))
                {
                    SetResult(SetupWizardResultKindEnum.Error, CannotHostText(selected));
                    return;
                }

                ActiveCaptainId = selected.Id;
                SetResult(SetupWizardResultKindEnum.Success, Context.Loc.T("Using {{entity}} \"{{name}}\".", LocalizationArgs.Of("entity", L("Captain").ToLowerInvariant(), "name", selected.Name)));
                Advance(4);
                return;
            }

            if (CaptainName.Value.Trim().Length == 0)
            {
                SetResult(SetupWizardResultKindEnum.Error, L("Captain name is required."));
                ShowField(CaptainName);
                return;
            }

            AgentRuntimeEnum? runtime = Runtime.Value;
            if (runtime == null)
            {
                SetResult(SetupWizardResultKindEnum.Error, L("Choose a captain runtime."));
                return;
            }

            AgentRuntimeEnum runtimeEnum = runtime.Value;
            if (runtimeEnum == AgentRuntimeEnum.Mux && MuxEndpoint.Value.Trim().Length == 0)
            {
                SetResult(SetupWizardResultKindEnum.Error, L("Mux captains require a named Mux endpoint."));
                return;
            }

            if (runtimeEnum == AgentRuntimeEnum.ApiEndpoint && String.IsNullOrEmpty(InferenceEndpoint.Value))
            {
                SetResult(SetupWizardResultKindEnum.Error, L("API-endpoint captains require an inference endpoint. Select one, or add it under Configuration > Endpoints."));
                return;
            }

            Captain payload = new Captain(CaptainName.Value.Trim(), runtimeEnum);
            payload.Model = Model.Value.Trim().Length > 0 ? Model.Value.Trim() : null;
            string tier = Tier.Value ?? "";
            payload.Tier = tier.Length > 0 && Enum.TryParse<CaptainTierEnum>(tier, out CaptainTierEnum tierEnum) ? tierEnum : (CaptainTierEnum?)null;
            payload.SystemInstructions = SystemInstructions.Value.Trim().Length > 0 ? SystemInstructions.Value.Trim() : null;
            payload.RuntimeOptionsJson = BuildMuxRuntimeOptionsJson(runtime, MuxEndpoint.Value, MuxBaseUrl.Value, MuxAdapterType.Value, MuxTemperature.Value, MuxMaxTokens.Value, MuxSystemPromptPath.Value, MuxApprovalPolicy.Value ?? "");
            payload.ModelEndpointId = runtimeEnum == AgentRuntimeEnum.ApiEndpoint ? InferenceEndpoint.Value : null;
            int count = PlannedCaptainCount(runtimeEnum);
            bool multiSlot = runtimeEnum == AgentRuntimeEnum.ApiEndpoint || runtimeEnum == AgentRuntimeEnum.Mux;
            if (multiSlot) payload.MaxConcurrency = count;
            else payload.MaxConcurrency = 1;
            List<Captain> created = new List<Captain>();
            RunStep(async () =>
            {
                // A CLI runtime runs one mission per captain, so "N at once" is N captains: name, name 2, name 3, ...
                for (int i = 0; i < (multiSlot ? 1 : count); i++)
                {
                    Captain next = new Captain(i == 0 ? payload.Name : payload.Name + " " + (i + 1), runtimeEnum)
                    {
                        Model = payload.Model, Tier = payload.Tier, SystemInstructions = payload.SystemInstructions,
                        RuntimeOptionsJson = payload.RuntimeOptionsJson, MaxConcurrency = payload.MaxConcurrency,
                        ModelEndpointId = payload.ModelEndpointId
                    };
                    Captain? made = await Context.Client.Captains.CreateAsync(next).ConfigureAwait(false);
                    if (made != null) created.Add(made);
                }
                return created.FirstOrDefault();
            }, captain =>
            {
                if (captain == null) return;
                foreach (Captain c in created) Captains = Upsert(Captains, c, x => x.Id);
                RefreshCaptainOptions();
                CaptainSelect.SetValue(captain.Id);
                ActiveCaptainId = captain.Id;
                CaptainMode = SetupWizardModeEnum.Existing;
                RebuildCaptainBody();
                SetResult(SetupWizardResultKindEnum.Success, created.Count > 1
                    ? Context.Loc.T("Created {{count}} captains, \"{{first}}\" to \"{{last}}\".", LocalizationArgs.Of("count", created.Count, "first", created[0].Name, "last", created[created.Count - 1].Name))
                    : Context.Loc.T("Created {{entity}} \"{{name}}\".", LocalizationArgs.Of("entity", L("Captain").ToLowerInvariant(), "name", captain.Name)));
                Advance(4);
            }, message => Context.Loc.T("{{entity}} creation failed: {{message}}", LocalizationArgs.Of("entity", L("Captain"), "message", message)));
        }

        /// <summary>
        /// Last step: ask the executive the question. Asks again after a failure.
        /// </summary>
        public void SubmitQuestion()
        {
            if (Answer.State == SetupFirstAnswerStateEnum.Asking || Answer.State == SetupFirstAnswerStateEnum.Waiting) return;
            ResultMessage = null;
            Vessel? vessel = ActiveVessel();
            Captain? captain = ActiveCaptain();
            if ((vessel == null && !NoRepository) || captain == null)
            {
                SetResult(SetupWizardResultKindEnum.Error, L("Choose a vessel and a captain first."));
                return;
            }

            if (Question.Value.Trim().Length == 0)
            {
                SetResult(SetupWizardResultKindEnum.Error, L("Write a question first."));
                return;
            }

            Answer.Ask(vessel?.Id, captain.Id, Question.Value.Trim());
        }

        /// <summary>
        /// Mark setup complete and open the Dashboard (Skip Setup, Finish).
        /// </summary>
        public void Finish()
        {
            FinishAndNavigate("/");
        }

        /// <summary>
        /// Mark setup complete and navigate.
        /// </summary>
        /// <param name="route">Route.</param>
        public void FinishAndNavigate(string route)
        {
            Context.Prefs.Current.SetupCompleted = true;
            Context.Prefs.Save();
            Answer.Dispose();
            Context.Navigate(route);
        }

        /// <summary>
        /// Reload the saved Mux endpoints.
        /// </summary>
        public void LoadMuxEndpoints()
        {
            if (Runtime.Value != AgentRuntimeEnum.Mux) return;
            _MuxLoading = true;
            Task.Run(async () =>
            {
                List<MuxEndpointInfo> endpoints = new List<MuxEndpointInfo>();
                string error = "";
                try
                {
                    MuxEndpointPage? result = await Context.Client.MuxEndpoints.ListAsync().ConfigureAwait(false);
                    if (result == null || !result.Success)
                    {
                        error = result != null && !String.IsNullOrEmpty(result.ErrorMessage) ? result.ErrorMessage : result != null && !String.IsNullOrEmpty(result.ErrorCode) ? result.ErrorCode : L("Mux endpoint discovery failed.");
                    }
                    else
                    {
                        endpoints = result.Objects ?? new List<MuxEndpointInfo>();
                    }
                }
                catch (ArmadaApiException ex)
                {
                    error = ex.Message;
                }

                Context.Dispatcher.Post(() =>
                {
                    _MuxLoading = false;
                    MuxEndpoints = endpoints;
                    _MuxError = error;
                    UpdateMuxHint();
                });
            });
        }

        /// <summary>
        /// Load the inference endpoints an API endpoint captain can use. The only one there is gets chosen.
        /// </summary>
        public void LoadInferenceEndpoints()
        {
            if (Runtime.Value != AgentRuntimeEnum.ApiEndpoint) return;
            Task.Run(async () =>
            {
                List<ModelEndpoint> endpoints = new List<ModelEndpoint>();
                string hint = "";
                try
                {
                    List<ModelEndpoint>? all = await Context.Client.ModelEndpoints.ListAsync().ConfigureAwait(false);
                    endpoints = (all ?? new List<ModelEndpoint>()).Where(e => e.Kind == ModelEndpointKindEnum.Inference).ToList();
                    if (endpoints.Count == 0) hint = L("No inference endpoints configured. Add one under Configuration > Endpoints first.");
                }
                catch (ArmadaApiException ex)
                {
                    hint = ex.Message;
                }

                Context.Dispatcher.Post(() =>
                {
                    string chosen = InferenceEndpoint.Value ?? "";
                    InferenceEndpoint.Options = endpoints.Select(e => new SelectOption<string>(e.Id, e.Name + " (" + e.Provider + (String.IsNullOrEmpty(e.Model) ? "" : " / " + e.Model) + ")")).ToList();
                    if (chosen.Length == 0 && endpoints.Count == 1) chosen = endpoints[0].Id;
                    InferenceEndpoint.SetValue(endpoints.Any(e => e.Id == chosen) ? chosen : "");
                    _InferenceHint = hint;
                    FormRow? row = _CaptainForm?.Rows.FirstOrDefault(r => ReferenceEquals(r.Field, InferenceEndpoint));
                    if (row != null) row.Hint = hint;
                });
            });
        }

        /// <summary>
        /// Text the Mux endpoint hint shows (dashboard <c>MuxRuntimeFields</c>).
        /// </summary>
        /// <returns>Translated hint, or empty for other runtimes.</returns>
        public string MuxEndpointHint()
        {
            if (Runtime.Value != AgentRuntimeEnum.Mux) return "";
            if (_MuxLoading) return L("Loading saved Mux endpoints...");
            if (_MuxError.Length > 0) return _MuxError;
            if (MuxEndpoints.Count == 0) return L("No saved Mux endpoints were found for this login.");
            return Context.Loc.T("{{count}} saved Mux endpoint(s) available.", LocalizationArgs.Of("count", MuxEndpoints.Count));
        }

        /// <inheritdoc />
        public override IEnumerable<ArmadaCommand> Commands()
        {
            ArmadaCommand next = new ArmadaCommand("setup.next", "Next", CommandMenuEnum.Actions, () => { if (CanAdvance() && Current < StepTitles.Count - 1) GoTo(Current + 1); });
            next.IsEnabled = () => CanAdvance() && Current < StepTitles.Count - 1;
            ArmadaCommand back = new ArmadaCommand("setup.back", "Back", CommandMenuEnum.Actions, () => GoTo(Current - 1));
            back.IsEnabled = () => Current > 0;
            ArmadaCommand skip = new ArmadaCommand("setup.skip", "Skip Setup", CommandMenuEnum.Actions, Finish);
            return new List<ArmadaCommand> { next, back, skip };
        }

        /// <inheritdoc />
        public override bool HandleKey(KeyEvent key)
        {
            if (Current == 0 && key.Code == KeyCode.Character && (key.Modifiers & KeyModifiers.Ctrl) != 0 && Char.ToLowerInvariant((char)key.Rune) == 's')
            {
                GoTo(1);
                return true;
            }

            return Scope.HandleKey(key);
        }

        /// <inheritdoc />
        public override void OnDeactivated()
        {
            Answer.Dispose();
        }

        /// <inheritdoc />
        public override void Render(ISurface surface)
        {
            int width = surface.Size.Width;
            int height = surface.Size.Height;
            SurfaceText.FillRect(surface, new Rect(0, 0, width, height), Theme.Text);
            if (width < 10 || height < 6) return;
            UpdateButtons();
            string stepCount = Context.Loc.T("Step {{current}} of {{total}}", LocalizationArgs.Of("current", Current + 1, "total", StepTitles.Count));
            int x = SurfaceText.Draw(surface, 0, 0, T("Setup Wizard") + "  ", Theme.Muted, width);
            SurfaceText.Draw(surface, x, 0, T("Set Up Armada"), Theme.Accent.WithAttribute(CellAttributes.Bold, true), Math.Max(0, width - x - TextCells.Width(stepCount) - 1));
            SurfaceText.Draw(surface, Math.Max(0, width - TextCells.Width(stepCount)), 0, stepCount, Theme.Muted, width);

            int px = 0;
            for (int i = 0; i < StepTitles.Count && px < width; i++)
            {
                string marker = i < Current ? "[x]" : i == Current ? "[" + (i + 1) + "]" : " " + (i + 1) + " ";
                string chip = marker + " " + T(StepTitles[i]);
                CellStyle style = i == Current ? Theme.TabActive : i < Current ? Theme.Success : Theme.Muted;
                px += SurfaceText.Draw(surface, px, 1, chip, style, width - px) + 2;
            }

            // A short window keeps its rows for the form: what the step is for is in its heading.
            bool roomy = height >= _RoomyRows;
            if (roomy) SurfaceText.Draw(surface, 0, 2, T(StepSummaries[Current]), Theme.Muted, width);
            IReadOnlyList<string> highlights = Highlights;
            if (roomy && highlights.Count > 0)
            {
                string related = T("Related") + ": " + String.Join(", ", highlights.Select(h => T(NavLabel(h))));
                SurfaceText.Draw(surface, 0, 3, related, Theme.Info, width);
            }

            int y = roomy ? 5 : 2;
            int navHeight = Math.Max(1, Navigation.HeightFor(width));
            bool loadingLine = Loading && Current == 0;
            int resultLines = (ResultMessage != null ? 1 : 0) + (loadingLine ? 1 : 0);
            // The panel and the navigation bar are focus regions; the rows between them are box lines (see
            // RegionFrames): one shared line, or one line on either side of the result lines.
            int panelHeight = Math.Max(3, height - y - navHeight - 1 - (resultLines > 0 ? resultLines + 1 : 0));
            Scope.RenderChild(surface, _Panels[Current], new Rect(0, y, width, panelHeight));
            int ry = y + panelHeight + 1;
            if (loadingLine && ry < height)
            {
                SurfaceText.Draw(surface, 0, ry++, T("Loading existing Armada resources..."), Theme.Info, width);
            }

            if (ResultMessage != null && ry < height)
            {
                CellStyle rs = ResultKind == SetupWizardResultKindEnum.Error ? Theme.Error : ResultKind == SetupWizardResultKindEnum.Success ? Theme.Success : Theme.Info;
                string prefix = ResultKind == SetupWizardResultKindEnum.Error ? "! " : ResultKind == SetupWizardResultKindEnum.Success ? "ok " : "i ";
                SurfaceText.Draw(surface, 0, ry++, prefix + ResultMessage, rs, width);
            }

            int navY = height - navHeight;
            Scope.RenderChild(surface, Navigation, new Rect(0, navY, width, navHeight));
        }

        #endregion

        #region Private-Methods

        private static string NavLabel(string route)
        {
            switch (route)
            {
                case "/vessels": return "Vessels";
                case "/captains": return "Captains";
                case TabLinks.ExecutivesPath: return "Executives";
                default: return route;
            }
        }

        private static string? Normalize(string? value)
        {
            string trimmed = (value ?? "").Trim();
            return trimmed.Length > 0 ? trimmed : null;
        }

        private static int? ParseLeadingInt(string? text)
        {
            string trimmed = (text ?? "").Trim();
            int end = 0;
            if (end < trimmed.Length && (trimmed[end] == '-' || trimmed[end] == '+')) end++;
            int digitsStart = end;
            while (end < trimmed.Length && Char.IsDigit(trimmed[end])) end++;
            if (end == digitsStart) return null;
            return Int32.TryParse(trimmed.Substring(0, end), System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out int value) ? value : (int?)null;
        }

        private static List<T> Upsert<T>(List<T> items, T item, Func<T, string> id)
        {
            List<T> result = new List<T>();
            bool found = false;
            foreach (T existing in items)
            {
                if (id(existing) == id(item))
                {
                    result.Add(item);
                    found = true;
                }
                else
                {
                    result.Add(existing);
                }
            }

            if (!found) result.Insert(0, item);
            return result;
        }

        private string L(string text)
        {
            return Context.Loc.T(text);
        }

        private Fleet? ActiveFleet()
        {
            return Fleets.FirstOrDefault(f => f.Id == ActiveFleetId);
        }

        private Vessel? ActiveVessel()
        {
            return Vessels.FirstOrDefault(v => v.Id == ActiveVesselId);
        }

        private Captain? ActiveCaptain()
        {
            return Captains.FirstOrDefault(c => c.Id == ActiveCaptainId);
        }

        // The message is about this field: show it and put the cursor in it.
        private void ShowField(TUIKit.Widgets.IWidget field)
        {
            Scope.Focus(_Panels[Current]);
            if (_Panels[Current].Body is FormView form && _Panels[Current].Scope.Focus(form)) form.FocusField(field);
        }

        private void SetResult(SetupWizardResultKindEnum kind, string message)
        {
            ResultKind = kind;
            ResultMessage = message;
        }

        private void Advance(int step)
        {
            SetupWizardResultKindEnum kind = ResultKind;
            string? message = ResultMessage;
            GoTo(step);
            ResultKind = kind;
            ResultMessage = message;
        }

        private void RunStep<TResult>(Func<Task<TResult>> work, Action<TResult> onSuccess, Func<string, string> errorMessage)
        {
            Busy = true;
            Task.Run(async () =>
            {
                try
                {
                    TResult result = await work().ConfigureAwait(false);
                    Context.Dispatcher.Post(() =>
                    {
                        Busy = false;
                        onSuccess(result);
                    });
                }
                catch (Exception ex)
                {
                    string message = String.IsNullOrEmpty(ex.Message) ? L("Request failed.") : ex.Message;
                    Context.Dispatcher.Post(() =>
                    {
                        Busy = false;
                        SetResult(SetupWizardResultKindEnum.Error, errorMessage(message));
                    });
                }
            });
        }

        private void InitializeFields()
        {
            IModalHost modals = Context.Modals;
            foreach (SelectField<string> select in new SelectField<string>[] { FleetSelect, VesselSelect, LandingMode, CaptainSelect, Tier, MuxApprovalPolicy, InferenceEndpoint }) select.ModalHost = modals;
            Runtime.ModalHost = modals;
            FleetSelect.PickerTitle = "Fleet";
            VesselSelect.PickerTitle = "Vessel";
            CaptainSelect.PickerTitle = "Captain";
            LandingMode.PickerTitle = "Landing Mode";
            Runtime.PickerTitle = "Runtime";
            InferenceEndpoint.PickerTitle = "Inference Endpoint";
            InferenceEndpoint.Placeholder = "Select an inference endpoint...";
            Tier.PickerTitle = "Capability Tier";
            MuxApprovalPolicy.PickerTitle = "Mux Approval Policy";
            FleetSelect.Placeholder = "No fleets found";
            VesselSelect.Placeholder = "No vessels found";
            CaptainSelect.Placeholder = "No idle captains found";

            FleetName.Value = L("Armada Starter Fleet");
            FleetDescription.Value = L("Created from the setup wizard.");
            VesselName.Placeholder = "e.g., Armada";
            DefaultBranch.Value = "main";
            DefaultBranch.Placeholder = "main";
            RepoUrl.Placeholder = "https://github.com/org/repo.git or /path/to/repo";
            WorkingDirectory.Placeholder = "Optional local checkout path";
            LandingMode.Options = new List<SelectOption<string>>
            {
                new SelectOption<string>("", L("Default")),
                new SelectOption<string>("None", L("None (safest for setup)")),
                new SelectOption<string>("LocalMerge", L("Local Merge")),
                new SelectOption<string>("MergeAndPush", L("Merge and Push")),
                new SelectOption<string>("PullRequest", L("Pull Request")),
                new SelectOption<string>("MergeQueue", L("Merge Queue")),
            };
            LandingMode.SetValue("None");
            LandingMode.ValueChanged += (s, e) => UpdateLandingHint();
            ProjectContext.Placeholder = "Optional architecture, build, or repository notes for captains.";
            StyleGuide.Placeholder = "Optional conventions captains should follow.";
            ProjectContext.ExternalEditor = text => Context.External.EditTextAsync(text, ".md");
            ProjectContext.Dispatcher = Context.Dispatcher;
            StyleGuide.ExternalEditor = text => Context.External.EditTextAsync(text, ".md");
            StyleGuide.Dispatcher = Context.Dispatcher;

            CaptainName.Value = L("Setup Captain");
            Runtime.Options = new List<SelectOption<AgentRuntimeEnum?>>
            {
                new SelectOption<AgentRuntimeEnum?>(null, L("Select runtime...")),
                new SelectOption<AgentRuntimeEnum?>(AgentRuntimeEnum.ClaudeCode, "Claude Code"),
                new SelectOption<AgentRuntimeEnum?>(AgentRuntimeEnum.Codex, "Codex"),
                new SelectOption<AgentRuntimeEnum?>(AgentRuntimeEnum.Gemini, "Gemini"),
                new SelectOption<AgentRuntimeEnum?>(AgentRuntimeEnum.Cursor, "Cursor"),
                new SelectOption<AgentRuntimeEnum?>(AgentRuntimeEnum.Mux, "Mux"),
                new SelectOption<AgentRuntimeEnum?>(AgentRuntimeEnum.ApiEndpoint, L("API Endpoint")),
            };
            Runtime.SetValue(AgentRuntimeEnum.ClaudeCode);
            Runtime.ValueChanged += (s, e) =>
            {
                RebuildCaptainBody();
                LoadMuxEndpoints();
                LoadInferenceEndpoints();
            };
            Model.Placeholder = "Optional runtime-specific model override";
            Tier.Options = new List<SelectOption<string>>
            {
                new SelectOption<string>("", L("Not set")),
                new SelectOption<string>("Economy", L("Economy")),
                new SelectOption<string>("Standard", L("Standard")),
                new SelectOption<string>("Premium", L("Premium")),
            };
            Tier.SetValue("Standard");
            SystemInstructions.ExternalEditor = text => Context.External.EditTextAsync(text, ".md");
            SystemInstructions.Dispatcher = Context.Dispatcher;
            MuxEndpoint.Placeholder = "Required endpoint name";
            MuxAdvanced.ValueChanged += (s, e) => RebuildCaptainBody();
            MuxBaseUrl.Placeholder = "Optional override";
            MuxAdapterType.Placeholder = "Optional override";
            MuxTemperature.Placeholder = "Optional number";
            MuxMaxTokens.Placeholder = "Optional integer";
            MuxSystemPromptPath.Placeholder = "Optional path";
            MuxApprovalPolicy.Options = new List<SelectOption<string>>
            {
                new SelectOption<string>("", L("Default (auto)")),
                new SelectOption<string>("auto", "auto"),
                new SelectOption<string>("autoapprove", "autoapprove"),
                new SelectOption<string>("deny", "deny"),
                new SelectOption<string>("ask", "ask"),
            };
            MuxApprovalPolicy.SetValue("");

            Question.ExternalEditor = text => Context.External.EditTextAsync(text, ".md");
            Question.Dispatcher = Context.Dispatcher;
            CaptainSelect.ValueChanged += (s, e) =>
            {
                Captain? chosen = Captains.FirstOrDefault(c => c.Id == CaptainSelect.Value);
                if (chosen != null && !SetupFirstAnswer.CanHost(chosen)) SetResult(SetupWizardResultKindEnum.Info, CannotHostText(chosen));
                else if (Current == 3) ResultMessage = null;
            };
        }

        private void BuildPanels()
        {
            SetupWizardPanel welcome = new SetupWizardPanel("From zero to your first answer");
            SetupWizardTextView welcomeText = new SetupWizardTextView();
            welcomeText.SetLines(new List<SetupWizardLine>
            {
                new SetupWizardLine(L("What you will do"), t => t.Accent),
                new SetupWizardLine(""),
                new SetupWizardLine(L("Name a group"), t => t.Text.WithAttribute(CellAttributes.Bold, true), 2),
                new SetupWizardLine(L("A fleet is a named group of repositories. One is enough to start."), t => t.Muted, 4),
                new SetupWizardLine(L("Add a repository"), t => t.Text.WithAttribute(CellAttributes.Bold, true), 2),
                new SetupWizardLine(L("Armada calls a git repository a vessel. It works in its own copy, not in your files."), t => t.Muted, 4),
                new SetupWizardLine(L("No repository yet? Choose No Repository Yet there, and add one later."), t => t.Muted, 4),
                new SetupWizardLine(L("Choose an AI agent"), t => t.Text.WithAttribute(CellAttributes.Bold, true), 2),
                new SetupWizardLine(L("A captain is an AI coding agent, such as Claude Code or Codex. It must be installed and signed in on the computer that runs it."), t => t.Muted, 4),
                new SetupWizardLine(L("Ask your first question"), t => t.Text.WithAttribute(CellAttributes.Bold, true), 2),
                new SetupWizardLine(L("Your executive is the agent you talk to. Ask it about the repository and read its answer."), t => t.Muted, 4),
                new SetupWizardLine(""),
                new SetupWizardLine(L("Each step saves as you go. You can leave at any time and come back later: what you created stays.")),
            });
            welcome.SetBody(welcomeText);
            AddPanel(welcome);

            SetupWizardPanel fleet = new SetupWizardPanel("Choose the fleet for this setup");
            fleet.Intro.Add(new SetupWizardLine(L("Fleets group related repositories. Use an existing fleet if Armada is already configured, or create a starter fleet now.")));
            _FleetModes = ModeBar(() => SetFleetMode(SetupWizardModeEnum.Existing), () => SetFleetMode(SetupWizardModeEnum.New), "Use Existing");
            fleet.SetModeBar(_FleetModes);
            _FleetPrimary = fleet.Actions.Add("Create Fleet", SubmitFleet);
            AddPanel(fleet);

            SetupWizardPanel vessel = new SetupWizardPanel("Add your repository");
            vessel.Intro.Add(new SetupWizardLine(L("A vessel is a git repository. Your first question will be about the one you choose here.")));
            vessel.ContextLabel = "Fleet";
            _VesselModes = ModeBar(() => SetVesselMode(SetupWizardModeEnum.Existing), () => SetVesselMode(SetupWizardModeEnum.New), "Use Existing");
            vessel.SetModeBar(_VesselModes);
            vessel.Intro.Add(new SetupWizardLine(L("No repository yet? Choose No Repository Yet: setup goes on, and you can add one later under Vessels.")));
            _VesselPrimary = vessel.Actions.Add("Register Vessel", SubmitVessel);
            vessel.Actions.Add("No Repository Yet", SkipRepository);
            AddPanel(vessel);

            SetupWizardPanel captain = new SetupWizardPanel("Choose who answers you");
            captain.Intro.Add(new SetupWizardLine(L("A captain is an AI coding agent. The one you choose here answers your first question. It must be installed and signed in on the computer that runs it.")));
            captain.ContextLabel = "Vessel";
            _CaptainModes = ModeBar(() => SetCaptainMode(SetupWizardModeEnum.Existing), () => SetCaptainMode(SetupWizardModeEnum.New), "Use Existing Idle");
            captain.SetModeBar(_CaptainModes);
            _CaptainPrimary = captain.Actions.Add("Create Captain", SubmitCaptain);
            AddPanel(captain);

            SetupWizardPanel answer = new SetupWizardPanel("Ask your first question");
            _QuestionForm.ShowButtons = false;
            _QuestionForm.AddField("Your question", Question, null, 5);
            _QuestionForm.SaveRequested += (s, e) => SubmitQuestion();
            AddPanel(answer);

            RebuildFleetBody();
            RebuildVesselBody();
            RebuildCaptainBody();
            RebuildAnswer();
        }

        private void AddPanel(SetupWizardPanel panel)
        {
            panel.Localizer = Localizer;
            panel.ApplyTheme(Theme);
            _Panels.Add(panel);
        }

        private SetupWizardActionBar ModeBar(Action existing, Action created, string existingLabel)
        {
            SetupWizardActionBar bar = new SetupWizardActionBar();
            bar.Add(existingLabel, existing);
            bar.Add("Create New", created);
            return bar;
        }

        private void ShowStep()
        {
            bool active = Scope.IsActive;
            if (active) Scope.SetActive(false);
            Scope.Clear();
            AddChild(_Panels[Current]);
            AddChild(Navigation);
            _Panels[Current].FocusBody();
            UpdateButtons();
            // The first step has nothing to fill in, so Enter starts the setup.
            if (Current == 0 && Navigation.Scope.Focus(_Next)) Scope.Focus(Navigation);
            else Scope.Focus(_Panels[Current]);
            if (active) Scope.SetActive(true);
        }

        private void UpdateButtons()
        {
            _Back.Visible = Current > 0;
            _Next.Visible = Current < StepTitles.Count - 1;
            _Next.Label = Current == 0 ? "Start Setup" : "Next";
            _Next.Enabled = CanAdvance();
            MarkMode(_FleetModes, FleetMode, Fleets.Count > 0);
            MarkMode(_VesselModes, VesselMode, Vessels.Count > 0);
            MarkMode(_CaptainModes, CaptainMode, IdleCaptains().Count > 0);
            if (_FleetPrimary != null)
            {
                _FleetPrimary.Label = Busy ? "Saving..." : FleetMode == SetupWizardModeEnum.Existing ? "Use Fleet" : "Create Fleet";
                _FleetPrimary.Enabled = !Busy && !Loading;
            }

            if (_VesselPrimary != null)
            {
                _VesselPrimary.Label = Busy ? "Saving..." : VesselMode == SetupWizardModeEnum.Existing ? "Use Vessel" : "Register Vessel";
                _VesselPrimary.Enabled = !Busy && !Loading;
            }

            if (_CaptainPrimary != null)
            {
                _CaptainPrimary.Label = Busy ? "Saving..." : CaptainMode == SetupWizardModeEnum.Existing ? "Use Captain" : "Create Captain";
                _CaptainPrimary.Enabled = !Busy && !Loading;
            }

            _Panels[2].ContextValue = ActiveFleet()?.Name ?? L("No fleet selected");
            _Panels[3].ContextValue = ActiveVessel()?.Name ?? L(NoRepository ? "No repository yet" : "No vessel selected");
        }

        private static void MarkMode(SetupWizardActionBar bar, SetupWizardModeEnum mode, bool hasExisting)
        {
            if (bar.Buttons.Count < 2) return;
            bar.Buttons[0].Enabled = hasExisting;
            bar.Buttons[0].Hint = mode == SetupWizardModeEnum.Existing ? "*" : null;
            bar.Buttons[1].Hint = mode == SetupWizardModeEnum.New ? "*" : null;
        }

        private void RebuildFleetBody()
        {
            FormView form = new FormView();
            form.ShowButtons = false;
            if (FleetMode == SetupWizardModeEnum.Existing)
            {
                form.AddField("Fleet", FleetSelect);
            }
            else
            {
                form.AddField("Fleet Name", FleetName);
                form.AddField("Description", FleetDescription);
            }

            form.SaveRequested += (s, e) => SubmitFleet();
            _Panels[1].SetBody(form);
        }

        private void RebuildVesselBody()
        {
            FormView form = new FormView();
            form.ShowButtons = false;
            if (VesselMode == SetupWizardModeEnum.Existing)
            {
                form.AddField("Vessel", VesselSelect);
            }
            else
            {
                form.AddField("Vessel Name", VesselName);
                form.AddField("Default Branch", DefaultBranch);
                form.AddField("Repository URL", RepoUrl);
                form.AddField("Working Directory", WorkingDirectory);
                form.AddField("Landing Mode", LandingMode, LandingHint());
                form.AddField("Model Context", EnableModelContext);
                form.AddField("Parallel Voyages", MaxParallelVoyages, "0 = unlimited; default 1.");
                form.AddField("Parallel Missions Per Voyage", MaxParallelMissionsPerVoyage, "0 = unlimited; default 4.");
                form.AddField("Project Context", ProjectContext, null, 4);
                form.AddField("Style Guide", StyleGuide, null, 4);
            }

            form.SaveRequested += (s, e) => SubmitVessel();
            _VesselForm = form;
            _Panels[2].SetBody(form);
        }

        private int PlannedCaptainCount(AgentRuntimeEnum runtime)
        {
            int value = Int32.TryParse(Parallelism.Value.Trim(), out int parsed) ? parsed : 1;
            return Math.Clamp(value, 1, 16);
        }

        // Rebuilt with the form (on a runtime change), so it states the rule rather than a count that could go stale.
        private string ParallelismHint()
        {
            AgentRuntimeEnum runtime = Runtime.Value ?? AgentRuntimeEnum.ClaudeCode;
            string hint = runtime == AgentRuntimeEnum.ApiEndpoint || runtime == AgentRuntimeEnum.Mux
                ? L("1 to 16. One captain is created that runs that many missions at once.")
                : L("1 to 16. CLI runtimes run one mission each, so that many captains are created.");
            Vessel? vessel = ActiveVessel();
            if (vessel != null && vessel.MaxParallelMissionsPerVoyage > 0)
                hint += " " + Context.Loc.T("The vessel runs at most {{limit}} missions of a voyage at once.", LocalizationArgs.Of("limit", vessel.MaxParallelMissionsPerVoyage));
            return hint;
        }

        private void RebuildCaptainBody()
        {
            FormView form = new FormView();
            form.ShowButtons = false;
            bool mux = Runtime.Value == AgentRuntimeEnum.Mux;
            if (CaptainMode == SetupWizardModeEnum.Existing)
            {
                form.AddField("Captain", CaptainSelect);
            }
            else
            {
                form.AddField("Captain Name", CaptainName);
                form.AddField("Runtime", Runtime);
                if (Runtime.Value == AgentRuntimeEnum.ApiEndpoint) form.AddField("Inference Endpoint", InferenceEndpoint, _InferenceHint);
                form.AddField("Model", Model);
                form.AddField("Capability Tier", Tier);
                form.AddField("Missions At Once", Parallelism, ParallelismHint());
                form.AddField("System Instructions", SystemInstructions, null, 4);
                if (mux)
                {
                    form.AddField("Mux Endpoint", MuxEndpoint, MuxEndpointHint());
                    form.AddField("Advanced", MuxAdvanced);
                    if (MuxAdvanced.Value)
                    {
                        form.AddField("Mux Base URL", MuxBaseUrl);
                        form.AddField("Mux Adapter Type", MuxAdapterType);
                        form.AddField("Mux Temperature", MuxTemperature);
                        form.AddField("Mux Max Tokens", MuxMaxTokens);
                        form.AddField("Mux System Prompt Path", MuxSystemPromptPath);
                        form.AddField("Mux Approval Policy", MuxApprovalPolicy);
                    }
                }
            }

            form.SaveRequested += (s, e) => SubmitCaptain();
            _CaptainForm = form;
            if (_Panels.Count < 4) return;
            SetupWizardPanel panel = _Panels[3];
            panel.Actions.Clear();
            _CaptainPrimary = panel.Actions.Add("Create Captain", SubmitCaptain);
            if (mux && CaptainMode == SetupWizardModeEnum.New)
            {
                panel.Actions.Add("Refresh Mux Endpoints", LoadMuxEndpoints);
                panel.Actions.Add("Choose Mux Endpoint", ChooseMuxEndpoint);
            }

            if (Runtime.Value == AgentRuntimeEnum.ApiEndpoint && CaptainMode == SetupWizardModeEnum.New)
                panel.Actions.Add("Open inference endpoints", () => Context.Navigate("/configuration?tab=endpoints"));

            panel.SetBody(form);
        }

        private void ChooseMuxEndpoint()
        {
            if (MuxEndpoints.Count == 0)
            {
                SetResult(SetupWizardResultKindEnum.Info, MuxEndpointHint());
                return;
            }

            List<SelectOption<string>> options = MuxEndpoints.Select(e => new SelectOption<string>(e.Name, e.Name, e.AdapterType + (String.IsNullOrEmpty(e.Model) ? "" : " (" + e.Model + ")"))).ToList();
            PickerModal<string> picker = new PickerModal<string>("Mux Endpoint", options, Context.Loc, Context.Theme.Current);
            Context.Modals.Show(picker, result =>
            {
                if (result is SelectOption<string> chosen) MuxEndpoint.Value = chosen.Value;
            });
        }

        private string LandingHint()
        {
            string key = LandingMode.Value ?? "";
            return _LandingModeHints.TryGetValue(key, out string? hint) ? hint : _LandingModeHints[""];
        }

        private void UpdateLandingHint()
        {
            if (_VesselForm == null) return;
            FormRow? row = _VesselForm.Rows.FirstOrDefault(r => ReferenceEquals(r.Field, LandingMode));
            if (row != null) row.Hint = LandingHint();
        }

        private void UpdateMuxHint()
        {
            if (_CaptainForm == null) return;
            FormRow? row = _CaptainForm.Rows.FirstOrDefault(r => ReferenceEquals(r.Field, MuxEndpoint));
            if (row != null) row.Hint = MuxEndpointHint();
        }

        private void RefreshFleetOptions()
        {
            string? current = FleetSelect.Value;
            FleetSelect.Options = Fleets.Select(f => new SelectOption<string>(f.Id, f.Name)).ToList();
            FleetSelect.SetValue(current);
        }

        private void RefreshVesselOptions()
        {
            string? current = VesselSelect.Value;
            VesselSelect.Options = Vessels.Select(v => new SelectOption<string>(v.Id, v.Name + " (" + (String.IsNullOrEmpty(v.DefaultBranch) ? "main" : v.DefaultBranch) + ")")).ToList();
            VesselSelect.SetValue(current);
        }

        private void RefreshCaptainOptions()
        {
            string? current = CaptainSelect.Value;
            CaptainSelect.Options = IdleCaptains().Select(c => new SelectOption<string>(c.Id, c.Name + " (" + c.Runtime + ", " + L(c.State.ToString()) + ")" + (SetupFirstAnswer.CanHost(c) ? "" : " - " + L("Missions only")))).ToList();
            CaptainSelect.SetValue(current);
        }

        private void LoadResources()
        {
            Loading = true;
            Task.Run(async () =>
            {
                try
                {
                    EnumerationResult<Fleet>? fleets = await ArmadaPaging.ReadWholeAsync(new ArmadaPageQuery(), Context.Client.Fleets.ListAsync).ConfigureAwait(false);
                    EnumerationResult<Vessel>? vessels = await ArmadaPaging.ReadWholeAsync(new ArmadaPageQuery(), Context.Client.Vessels.ListAsync).ConfigureAwait(false);
                    EnumerationResult<Captain>? captains = await ArmadaPaging.ReadWholeAsync(new ArmadaPageQuery(), Context.Client.Captains.ListAsync).ConfigureAwait(false);
                    Context.Dispatcher.Post(() =>
                    {
                        Fleets = fleets?.Objects ?? new List<Fleet>();
                        Vessels = vessels?.Objects ?? new List<Vessel>();
                        Captains = captains?.Objects ?? new List<Captain>();
                        RefreshFleetOptions();
                        RefreshVesselOptions();
                        RefreshCaptainOptions();
                        if (Fleets.Count > 0)
                        {
                            FleetMode = SetupWizardModeEnum.Existing;
                            if (String.IsNullOrEmpty(FleetSelect.Value)) FleetSelect.SetValue(Fleets[0].Id);
                        }

                        if (Vessels.Count > 0)
                        {
                            VesselMode = SetupWizardModeEnum.Existing;
                            if (String.IsNullOrEmpty(VesselSelect.Value)) VesselSelect.SetValue(Vessels[0].Id);
                        }

                        List<Captain> idle = IdleCaptains();
                        if (idle.Count > 0)
                        {
                            if (SetupFirstAnswer.CanHost(idle[0])) CaptainMode = SetupWizardModeEnum.Existing;
                            if (String.IsNullOrEmpty(CaptainSelect.Value)) CaptainSelect.SetValue(idle[0].Id);
                        }

                        RebuildFleetBody();
                        RebuildVesselBody();
                        RebuildCaptainBody();
                        Loading = false;
                    });
                }
                catch (Exception ex)
                {
                    Context.Dispatcher.Post(() =>
                    {
                        SetResult(SetupWizardResultKindEnum.Error, Context.Loc.T("Unable to load existing Armada resources: {{message}}", LocalizationArgs.Of("message", ex.Message)));
                        Loading = false;
                    });
                }
            });
        }

        private string CannotHostText(Captain captain)
        {
            return Context.Loc.T("{{captain}} runs on {{runtime}}, which can work on missions but cannot answer your questions here: Armada has no way to make it ask you before it acts. Choose another captain, or create a new one.", LocalizationArgs.Of("captain", captain.Name, "runtime", captain.Runtime.ToString()));
        }

        // A new vessel gets a new suggestion; a question somebody wrote for this vessel stays.
        private void EnterFirstAnswer()
        {
            Vessel? vessel = ActiveVessel();
            if (vessel != null && vessel.Id != _QuestionVesselId)
            {
                _QuestionVesselId = vessel.Id;
                Answer.Reset();
                Question.Value = SetupFirstAnswer.Question(Context, vessel);
            }
            else if (vessel == null && NoRepository && _QuestionVesselId != _NoRepositoryKey)
            {
                _QuestionVesselId = _NoRepositoryKey;
                Answer.Reset();
                Question.Value = L("I have no repository in Armada yet. What can you do for me, and what should I set up first? Answer in a few short sentences and do not change anything.");
            }

            RebuildAnswer();
        }

        private void RebuildAnswer()
        {
            if (_Panels.Count < StepTitles.Count) return;
            SetupWizardPanel panel = _Panels[StepTitles.Count - 1];
            SetupFirstAnswerStateEnum state = Answer.State;
            panel.Intro.Clear();
            bool withoutRepository = NoRepository && ActiveVessel() == null;
            panel.Intro.Add(new SetupWizardLine(withoutRepository
                ? Context.Loc.T("{{executive}} is your executive: the agent you talk to. It answers your questions, and it asks you before it changes anything.", LocalizationArgs.Of("executive", Answer.Executive))
                : Context.Loc.T("{{executive}} is your executive: the agent you talk to. It reads the repository and answers. It asks you before it changes anything.", LocalizationArgs.Of("executive", Answer.Executive))));
            panel.Intro.Add(new SetupWizardLine(L("Vessel") + ": " + (ActiveVessel()?.Name ?? (withoutRepository ? L("No repository yet") : "-")) + "    " + L("Captain") + ": " + (ActiveCaptain()?.Name ?? "-"), t => t.Text));

            _AnswerText.Markdown = AnswerMarkdown(state);
            ArmadaWidget body = state == SetupFirstAnswerStateEnum.Idle ? _QuestionForm : _AnswerText;
            if (!ReferenceEquals(panel.Body, body)) panel.SetBody(body);

            bool hadFocus = panel.Scope.Focused == panel.Actions || state == SetupFirstAnswerStateEnum.Answered;
            panel.Actions.Clear();
            if (state == SetupFirstAnswerStateEnum.Idle) panel.Actions.Add("Ask", SubmitQuestion);
            if (state == SetupFirstAnswerStateEnum.Failed)
            {
                panel.Actions.Add("Try Again", SubmitQuestion);
                panel.Actions.Add("Choose Another Captain", () => GoTo(3));
            }

            string conversationId = Answer.ConversationId;
            if (conversationId.Length > 0)
                panel.Actions.Add(state == SetupFirstAnswerStateEnum.Answered ? "Keep Talking" : "Open Conversation", () => FinishAndNavigate(TabLinks.Conversation(conversationId)));
            if (state == SetupFirstAnswerStateEnum.Answered)
            {
                if (!withoutRepository) panel.Actions.Add("Prepare Repository", () => FinishAndNavigate("/vessels/" + ActiveVesselId + "/onboarding"));
                panel.Actions.Add("Finish", Finish);
            }

            if (hadFocus && panel.Actions.Buttons.Count > 0)
            {
                panel.Scope.Focus(panel.Actions);
                panel.Actions.Scope.Focus(panel.Actions.Buttons[0]);
            }
        }

        private string AnswerMarkdown(SetupFirstAnswerStateEnum state)
        {
            List<string> parts = new List<string>();
            if (state == SetupFirstAnswerStateEnum.Failed)
            {
                parts.Add("**" + L("No answer this time.") + "** " + Answer.Error);
                parts.Add(L("Try again, or choose another captain. If the agent is not signed in, sign in to it first on the computer that runs it."));
            }
            else if (state != SetupFirstAnswerStateEnum.Answered)
            {
                parts.Add(Answer.NeedsPermission
                    ? L("The agent waits for your permission. Open the conversation to allow or refuse what it wants to do.")
                    : Answer.WaitDetail.Length > 0 ? Answer.WaitDetail
                    : Answer.Slow
                        ? L("This takes longer than usual. You do not have to wait: close the wizard, and the answer will be in the conversation.")
                        : Context.Loc.T(NoRepository && ActiveVessel() == null ? "{{executive}} is thinking about your question. The first answer can take a minute or two." : "{{executive}} is reading the repository. The first answer can take a minute or two.", LocalizationArgs.Of("executive", Answer.Executive)));
            }

            if (Answer.Text.Length > 0)
            {
                parts.Add("### " + Answer.Executive);
                parts.Add(Answer.Text);
            }

            if (state == SetupFirstAnswerStateEnum.Answered)
                parts.Add(L(NoRepository && ActiveVessel() == null ? "Setup is done. You can keep talking, and add a repository under Vessels when you have one." : "Setup is done. You can keep talking, or look at your repository."));
            return String.Join("\n\n", parts);
        }

        #endregion
    }
}
