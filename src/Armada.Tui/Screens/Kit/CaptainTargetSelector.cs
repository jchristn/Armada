namespace Armada.Tui.Screens.Kit
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The captain target selector shared by the dispatch forms and the pipeline stage editor (the dashboard's
    /// CaptainTargetPicker): Default routing (nothing is sent, as in 1.5.0), This captain, Any on login, Any of runtime
    /// (with an optional model) and Lowest usage of runtime, an optional strategy override for the login and runtime
    /// modes, and a Strict toggle that turns on whenever the mode becomes a login or runtime mode, so "any Claude Code"
    /// never silently runs elsewhere. With a preview, a one-row "Will run on" line (always one row, so the form does not
    /// shift) is refreshed through <c>POST /api/v1/captain-selection/preview</c> shortly after the last change. Results
    /// arriving after the owner closed are dropped. Not thread-safe; use on the UI loop.
    /// </summary>
    public sealed class CaptainTargetSelector : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// Target mode.
        /// </summary>
        public SelectField<CaptainTargetModeEnum> Mode { get; } = new SelectField<CaptainTargetModeEnum>();

        /// <summary>
        /// Captain (This captain).
        /// </summary>
        public SelectField<string> Captain { get; } = new SelectField<string>();

        /// <summary>
        /// Runtime login (Any on login).
        /// </summary>
        public SelectField<string> Login { get; } = new SelectField<string>();

        /// <summary>
        /// Runtime (Any of runtime, Lowest usage of runtime).
        /// </summary>
        public SelectField<string> Runtime { get; } = new SelectField<string>();

        /// <summary>
        /// Optional exact model for the runtime modes.
        /// </summary>
        public InputField Model { get; } = new InputField();

        /// <summary>
        /// Strategy override for the login and runtime modes ("" keeps the employee or server setting).
        /// </summary>
        public SelectField<string> Strategy { get; } = new SelectField<string>();

        /// <summary>
        /// Wait for a matching captain instead of falling back.
        /// </summary>
        public CheckField Strict { get; } = new CheckField("Strict: wait for a match instead of running elsewhere");

        /// <summary>
        /// The one-row preview line (hidden in Default mode or without a preview).
        /// </summary>
        public TextBlock PreviewLine { get; } = new TextBlock();

        /// <summary>
        /// The latest preview, or null.
        /// </summary>
        public CaptainSelectionPreview? LastPreview { get; private set; } = null;

        /// <summary>
        /// Rows the Target hint may wrap onto: whole at 80 columns, two rows at 120.
        /// </summary>
        public const int HintRows = 3;

        /// <summary>
        /// Completed preview requests (successful or failed).
        /// </summary>
        public int PreviewCount { get; private set; } = 0;

        /// <summary>
        /// Employee the preview evaluates (null for the server default), read when the preview runs.
        /// </summary>
        public Func<string?>? Employee { get; set; } = null;

        /// <summary>
        /// Vessel the preview evaluates, read when the preview runs.
        /// </summary>
        public Func<string?>? VesselId { get; set; } = null;

        /// <summary>
        /// Delay after the last change before the preview runs, in milliseconds (0 to 5000, default 400).
        /// </summary>
        public int PreviewDelayMilliseconds
        {
            get { return _PreviewDelay; }
            set { _PreviewDelay = Math.Clamp(value, 0, 5000); }
        }

        /// <summary>
        /// Captains offered by This captain.
        /// </summary>
        public IReadOnlyList<Captain> Captains
        {
            get { return _Captains; }
        }

        /// <summary>
        /// Logins offered by Any on login.
        /// </summary>
        public IReadOnlyList<RuntimeLogin> Logins
        {
            get { return _Logins; }
        }

        /// <summary>
        /// Raised on the UI loop after any field of the selector changes.
        /// </summary>
        public event EventHandler? Changed;

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;
        private readonly Func<bool> _Live;
        private readonly bool _Preview;
        private readonly CancellationTokenSource _Cts = new CancellationTokenSource();
        private List<Captain> _Captains = new List<Captain>();
        private List<RuntimeLogin> _Logins = new List<RuntimeLogin>();
        private Timer? _Timer = null;
        private int _Generation = 0;
        private int _PreviewDelay = 400;
        private bool _Syncing = false;
        private bool _Disposed = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate in Default mode.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <param name="live">True while results should still be applied (null for always).</param>
        /// <param name="preview">Show and refresh the "Will run on" line.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public CaptainTargetSelector(TuiContext context, Func<bool>? live = null, bool preview = true)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Live = live ?? (() => true);
            _Preview = preview;
            foreach (SelectField<string> select in new[] { Captain, Login, Runtime, Strategy }) select.ModalHost = context.Modals;
            Mode.ModalHost = context.Modals;
            Mode.PickerTitle = "Target";
            Mode.Options = new List<SelectOption<CaptainTargetModeEnum>>
            {
                new SelectOption<CaptainTargetModeEnum>(CaptainTargetModeEnum.Default, T("Default routing"), T("Employee priorities, then any idle captain (as before 1.6.0).")),
                new SelectOption<CaptainTargetModeEnum>(CaptainTargetModeEnum.Captain, T("This captain"), T("Run on one captain.")),
                new SelectOption<CaptainTargetModeEnum>(CaptainTargetModeEnum.Login, T("Any on login"), T("Any captain bound to one runtime login.")),
                new SelectOption<CaptainTargetModeEnum>(CaptainTargetModeEnum.Runtime, T("Any of runtime"), T("Any captain of one runtime, optionally one model.")),
                new SelectOption<CaptainTargetModeEnum>(CaptainTargetModeEnum.LowestUsage, T("Lowest usage of runtime"), T("The captain whose login has the most allowance left."))
            };
            Mode.SetValue(CaptainTargetModeEnum.Default);
            Captain.PickerTitle = "Captain";
            Captain.Placeholder = "Select a captain...";
            Login.PickerTitle = "Login";
            Login.Placeholder = "Select a login...";
            Runtime.PickerTitle = "Runtime";
            Runtime.Options = Enum.GetNames<AgentRuntimeEnum>().Where(n => n != nameof(AgentRuntimeEnum.Custom)).Select(n => new SelectOption<string>(n, T(Armada.Tui.Screens.Build.CaptainForm.RuntimeLabel(Enum.Parse<AgentRuntimeEnum>(n))))).ToList();
            Runtime.SetValue(nameof(AgentRuntimeEnum.ClaudeCode));
            Model.Placeholder = "Any model";
            Strategy.PickerTitle = "Strategy";
            Strategy.Options = new List<SelectOption<string>>
            {
                new SelectOption<string>("", T("Employee or server setting")),
                new SelectOption<string>(nameof(CaptainSelectionStrategyEnum.FirstAvailable), T(CaptainTargetText.Strategy(CaptainSelectionStrategyEnum.FirstAvailable))),
                new SelectOption<string>(nameof(CaptainSelectionStrategyEnum.MostRemainingAllowance), T(CaptainTargetText.Strategy(CaptainSelectionStrategyEnum.MostRemainingAllowance))),
                new SelectOption<string>(nameof(CaptainSelectionStrategyEnum.MostUsedAllowance), T(CaptainTargetText.Strategy(CaptainSelectionStrategyEnum.MostUsedAllowance))),
                new SelectOption<string>(nameof(CaptainSelectionStrategyEnum.Fastest), T(CaptainTargetText.Strategy(CaptainSelectionStrategyEnum.Fastest)))
            };
            Strategy.SetValue("");
            PreviewLine.Translate = false;
            PreviewLine.Style = theme => theme.Muted;

            Mode.ValueChanged += (s, e) =>
            {
                CaptainTargetModeEnum mode = Mode.Value;
                Strict.SetValue(mode == CaptainTargetModeEnum.Login || mode == CaptainTargetModeEnum.Runtime || mode == CaptainTargetModeEnum.LowestUsage, false);
                OnChanged();
            };
            Captain.ValueChanged += (s, e) => OnChanged();
            Login.ValueChanged += (s, e) => OnChanged();
            Runtime.ValueChanged += (s, e) => OnChanged();
            Strategy.ValueChanged += (s, e) => OnChanged();
            Strict.ValueChanged += (s, e) => OnChanged();
            Model.ValueChanged += (s, e) => OnChanged();
            SyncVisibility();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Add the selector's rows to a form, optionally under a section heading.
        /// </summary>
        /// <param name="form">Form.</param>
        /// <param name="section">English section title, or null for none.</param>
        /// <param name="hint">English hint under the Target row, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="form"/> is null.</exception>
        public void AddTo(FormView form, string? section = null, string? hint = null)
        {
            if (form == null) throw new ArgumentNullException(nameof(form));
            if (section != null) form.AddSection(section);
            // The preview sits under the mode, three lines tall, so it stays on screen at 80x24 while the fields below
            // change and the whole sentence (captain, login, percent left, counts) is never cut.
            form.AddField("Target", Mode, hint);
            // The hint wraps instead of ending in an ellipsis at 80 columns (UX2-T22).
            form.Rows[form.Rows.Count - 1].HintRows = HintRows;
            form.AddField("Preview", PreviewLine, null, 3);
            form.AddField("Captain", Captain);
            form.AddField("Login", Login);
            form.AddField("Runtime", Runtime);
            form.AddField("Model", Model);
            form.AddField("Strategy", Strategy);
            form.AddField("", Strict);
        }

        /// <summary>
        /// Choose a mode as the user would (Strict follows the mode, the preview is scheduled).
        /// </summary>
        /// <param name="mode">Mode.</param>
        public void SelectMode(CaptainTargetModeEnum mode)
        {
            Mode.Choose(Mode.Options.FirstOrDefault(o => o.Value == mode));
        }

        /// <summary>
        /// Set the captains offered by This captain (keeps the choice when it is still offered).
        /// </summary>
        /// <param name="captains">Captains.</param>
        public void SetCaptains(IEnumerable<Captain>? captains)
        {
            _Captains = (captains ?? Enumerable.Empty<Captain>()).OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToList();
            string? keep = Captain.Value;
            _Syncing = true;
            Captain.Options = _Captains.Select(c => new SelectOption<string>(c.Id, c.Name + " (" + T(Armada.Tui.Screens.Build.CaptainForm.RuntimeLabel(c.Runtime)) + ")", c.Login != null ? (c.Login.AccountEmail ?? c.Login.Name) : T("Host default login"))).ToList();
            if (keep != null) Captain.SetValue(keep);
            _Syncing = false;
        }

        /// <summary>
        /// Set the logins offered by Any on login (keeps the choice when it is still offered).
        /// </summary>
        /// <param name="logins">Logins.</param>
        public void SetLogins(IEnumerable<RuntimeLogin>? logins)
        {
            _Logins = (logins ?? Enumerable.Empty<RuntimeLogin>()).OrderBy(l => l.Runtime.ToString(), StringComparer.Ordinal).ThenBy(l => l.Name, StringComparer.OrdinalIgnoreCase).ToList();
            string? keep = Login.Value;
            _Syncing = true;
            Login.Options = _Logins.Select(l => new SelectOption<string>(l.Id, LoginLabel(l), Armada.Tui.Screens.Build.CaptainForm.RuntimeLabel(l.Runtime) + ", " + T(Armada.Tui.Screens.Build.RuntimeLoginText.StatusWords(l.Status)) + (l.Active ? "" : ", " + T("Inactive")))).ToList();
            if (keep != null) Login.SetValue(keep);
            _Syncing = false;
        }

        /// <summary>
        /// Load the captains in the caller's scope (failures leave the list as it is).
        /// </summary>
        public void LoadCaptains()
        {
            ArmadaClient client = _Context.Client;
            CancellationToken token = _Cts.Token;
            _ = Task.Run(async () =>
            {
                List<Captain>? captains = null;
                try
                {
                    EnumerationResult<Captain>? page = await ArmadaPaging.ReadWholeAsync(new ArmadaPageQuery(), client.Captains.ListAsync, token).ConfigureAwait(false);
                    captains = page?.Objects;
                }
                catch (Exception)
                {
                    captains = null;
                }

                if (captains == null) return;
                _Context.Dispatcher.Post(() =>
                {
                    if (_Disposed || !_Live()) return;
                    SetCaptains(captains);
                });
            });
        }

        /// <summary>
        /// Load the logins in the caller's scope (failures leave the list empty; the dispatch still works).
        /// </summary>
        public void LoadLogins()
        {
            ArmadaClient client = _Context.Client;
            CancellationToken token = _Cts.Token;
            _ = Task.Run(async () =>
            {
                List<RuntimeLogin> logins;
                try
                {
                    RuntimeLoginQuery query = new RuntimeLoginQuery();
                    query.MaxResults = 1000;
                    EnumerationResult<RuntimeLogin>? page = await ArmadaPaging.ReadWholeAsync(query, client.RuntimeLogins.ListAsync, token).ConfigureAwait(false);
                    logins = page?.Objects ?? new List<RuntimeLogin>();
                }
                catch (Exception)
                {
                    logins = new List<RuntimeLogin>();
                }

                _Context.Dispatcher.Post(() =>
                {
                    if (_Disposed || !_Live()) return;
                    SetLogins(logins);
                });
            });
        }

        /// <summary>
        /// Set the selector from a target (null selects Default routing). A runtime target with
        /// <c>MostRemainingAllowance</c> shows as Lowest usage of runtime.
        /// </summary>
        /// <param name="target">Target, or null.</param>
        public void SetTarget(CaptainTarget? target)
        {
            _Syncing = true;
            if (target == null)
            {
                Mode.SetValue(CaptainTargetModeEnum.Default);
                Strict.SetValue(false, false);
            }
            else
            {
                CaptainTargetModeEnum mode = target.Kind == CaptainTargetKindEnum.Captain ? CaptainTargetModeEnum.Captain
                    : target.Kind == CaptainTargetKindEnum.Login ? CaptainTargetModeEnum.Login
                    : target.Strategy == CaptainSelectionStrategyEnum.MostRemainingAllowance ? CaptainTargetModeEnum.LowestUsage : CaptainTargetModeEnum.Runtime;
                Mode.SetValue(mode);
                if (target.CaptainId != null)
                {
                    if (!Captain.Options.Any(o => o.Value == target.CaptainId)) Captain.Options = Captain.Options.Concat(new[] { new SelectOption<string>(target.CaptainId, target.CaptainId) }).ToList();
                    Captain.SetValue(target.CaptainId);
                }

                if (target.LoginId != null)
                {
                    if (!Login.Options.Any(o => o.Value == target.LoginId)) Login.Options = Login.Options.Concat(new[] { new SelectOption<string>(target.LoginId, target.LoginId) }).ToList();
                    Login.SetValue(target.LoginId);
                }

                if (target.Runtime.HasValue) Runtime.SetValue(target.Runtime.Value.ToString());
                Model.Value = target.Model ?? "";
                Strategy.SetValue(mode == CaptainTargetModeEnum.LowestUsage || target.Strategy == null ? "" : target.Strategy.Value.ToString());
                Strict.SetValue(target.Strict, false);
            }

            _Syncing = false;
            SyncVisibility();
            SchedulePreview();
        }

        /// <summary>
        /// The target the fields describe, or null for Default routing and for an incomplete choice (no captain or
        /// login picked yet).
        /// </summary>
        /// <returns>Target, or null.</returns>
        public CaptainTarget? Build()
        {
            CaptainTargetModeEnum mode = Mode.Value;
            CaptainTarget target = new CaptainTarget();
            target.Strict = Strict.Value;
            CaptainSelectionStrategyEnum? strategy = Enum.TryParse(Strategy.Value, out CaptainSelectionStrategyEnum parsed) ? parsed : null;
            switch (mode)
            {
                case CaptainTargetModeEnum.Captain:
                    if (String.IsNullOrEmpty(Captain.Value)) return null;
                    target.Kind = CaptainTargetKindEnum.Captain;
                    target.CaptainId = Captain.Value;
                    return target;
                case CaptainTargetModeEnum.Login:
                    if (String.IsNullOrEmpty(Login.Value)) return null;
                    target.Kind = CaptainTargetKindEnum.Login;
                    target.LoginId = Login.Value;
                    target.Strategy = strategy;
                    return target;
                case CaptainTargetModeEnum.Runtime:
                case CaptainTargetModeEnum.LowestUsage:
                    if (!Enum.TryParse(Runtime.Value, out AgentRuntimeEnum runtime)) return null;
                    target.Kind = CaptainTargetKindEnum.Runtime;
                    target.Runtime = runtime;
                    target.Model = String.IsNullOrWhiteSpace(Model.Value) ? null : Model.Value.Trim();
                    target.Strategy = mode == CaptainTargetModeEnum.LowestUsage ? CaptainSelectionStrategyEnum.MostRemainingAllowance : strategy;
                    return target;
                default:
                    return null;
            }
        }

        /// <summary>
        /// An English error when a mode is chosen but its captain or login is not, otherwise null.
        /// </summary>
        /// <returns>Error, or null.</returns>
        public string? Validate()
        {
            if (Mode.Value == CaptainTargetModeEnum.Captain && String.IsNullOrEmpty(Captain.Value)) return "Select a captain for the target, or choose Default routing.";
            if (Mode.Value == CaptainTargetModeEnum.Login && String.IsNullOrEmpty(Login.Value)) return "Select a login for the target, or choose Default routing.";
            return null;
        }

        /// <summary>
        /// Refresh the preview after <see cref="PreviewDelayMilliseconds"/>, replacing any pending refresh.
        /// </summary>
        public void SchedulePreview()
        {
            if (!_Preview || _Disposed) return;
            int generation = ++_Generation;
            CaptainTarget? target = Build();
            if (Mode.Value == CaptainTargetModeEnum.Default)
            {
                _Timer?.Dispose();
                _Timer = null;
                LastPreview = null;
                PreviewLine.Text = "";
                return;
            }

            if (target == null)
            {
                _Timer?.Dispose();
                _Timer = null;
                LastPreview = null;
                PreviewLine.Text = T(Mode.Value == CaptainTargetModeEnum.Login ? "Choose a login to see who would run the work." : "Choose a captain to see who would run the work.");
                return;
            }

            PreviewLine.Text = T("Checking who would run this...");
            _Timer?.Dispose();
            _Timer = new Timer(_ => _Context.Dispatcher.Post(() => RunPreview(generation)), null, _PreviewDelay, Timeout.Infinite);
        }

        /// <summary>
        /// The preview line for a preview result (translated).
        /// </summary>
        /// <param name="preview">Preview.</param>
        /// <returns>Text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="preview"/> is null.</exception>
        public string Describe(CaptainSelectionPreview preview)
        {
            if (preview == null) throw new ArgumentNullException(nameof(preview));
            string? chosen = preview.ActualCaptainId ?? preview.HypotheticalCaptainId;
            string counts = CaptainTargetText.Counts(_Context.Loc, preview.CandidateCount, preview.EligibleCount);
            if (chosen == null)
            {
                string wait = T("Would wait: ") + CaptainTargetText.Reason(_Context.Loc, preview.ReasonCode);
                return counts.Length > 0 ? wait + ". " + counts : wait;
            }

            string text = T("Will run on: ") + CaptainName(preview, chosen);
            string? login = LoginText(preview.SelectedLoginId, chosen);
            if (login != null) text += ", " + login;
            if (preview.SelectedAvailablePercent.HasValue) text += " (" + CaptainTargetText.Left(_Context.Loc, preview.SelectedAvailablePercent.Value) + ")";
            if (preview.RunnerUpCaptainId != null && preview.RunnerUpCaptainId != chosen) text += ". " + T("Runner-up: ") + CaptainName(preview, preview.RunnerUpCaptainId);
            if (counts.Length > 0) text += ". " + counts;
            return text;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_Disposed) return;
            _Disposed = true;
            _Timer?.Dispose();
            _Timer = null;
            try { _Cts.Cancel(); } catch (ObjectDisposedException) { }
            _Cts.Dispose();
        }

        #endregion

        #region Private-Methods

        private string T(string text)
        {
            return _Context.Loc.T(text);
        }

        private void OnChanged()
        {
            if (_Syncing) return;
            SyncVisibility();
            SchedulePreview();
            Changed?.Invoke(this, EventArgs.Empty);
        }

        private void SyncVisibility()
        {
            CaptainTargetModeEnum mode = Mode.Value;
            Captain.Visible = mode == CaptainTargetModeEnum.Captain;
            Login.Visible = mode == CaptainTargetModeEnum.Login;
            Runtime.Visible = mode == CaptainTargetModeEnum.Runtime || mode == CaptainTargetModeEnum.LowestUsage;
            Model.Visible = Runtime.Visible;
            Strategy.Visible = mode == CaptainTargetModeEnum.Login || mode == CaptainTargetModeEnum.Runtime;
            Strict.Visible = mode != CaptainTargetModeEnum.Default;
            PreviewLine.Visible = _Preview && mode != CaptainTargetModeEnum.Default;
        }

        private void RunPreview(int generation)
        {
            if (_Disposed || !_Live() || generation != _Generation) return;
            CaptainTarget? target = Build();
            if (target == null) return;
            CaptainTargetPreviewRequest request = new CaptainTargetPreviewRequest();
            request.Target = target;
            request.Employee = Employee?.Invoke();
            string? vessel = VesselId?.Invoke();
            request.VesselId = String.IsNullOrEmpty(vessel) ? null : vessel;
            request.MaxResults = 5;
            ArmadaClient client = _Context.Client;
            CancellationToken token = _Cts.Token;
            _ = Task.Run(async () =>
            {
                CaptainSelectionPreview? preview = null;
                string? error = null;
                try
                {
                    preview = await client.CaptainSelection.PreviewAsync(request, token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (token.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    error = ex is ArmadaApiException api && !String.IsNullOrEmpty(api.Message) ? api.Message : ex.Message;
                }

                _Context.Dispatcher.Post(() =>
                {
                    if (_Disposed || !_Live() || generation != _Generation) return;
                    PreviewCount++;
                    LastPreview = preview;
                    PreviewLine.Text = preview != null ? Describe(preview)
                        : T("Preview unavailable: ") + (error ?? T("no response"));
                });
            });
        }

        private string CaptainName(CaptainSelectionPreview preview, string id)
        {
            CaptainSelectionCandidateView? row = preview.Candidates?.Objects?.FirstOrDefault(c => c.CaptainId == id);
            if (row != null && !String.IsNullOrEmpty(row.CaptainName)) return row.CaptainName;
            Captain? captain = _Captains.FirstOrDefault(c => c.Id == id);
            return captain?.Name ?? id;
        }

        private string? LoginText(string? loginId, string captainId)
        {
            if (loginId != null)
            {
                RuntimeLogin? login = _Logins.FirstOrDefault(l => l.Id == loginId);
                if (login != null) return LoginLabel(login);
            }

            Captain? captain = _Captains.FirstOrDefault(c => c.Id == captainId);
            if (captain?.Login != null) return captain.Login.AccountEmail ?? captain.Login.Name;
            return loginId;
        }

        private static string LoginLabel(RuntimeLogin login)
        {
            if (String.IsNullOrEmpty(login.AccountEmail) || String.IsNullOrEmpty(Armada.Tui.Screens.Build.RuntimeLoginText.SecondaryName(login))) return Armada.Tui.Screens.Build.RuntimeLoginText.Identity(login);
            return login.Name + " - " + login.AccountEmail;
        }

        #endregion
    }
}
