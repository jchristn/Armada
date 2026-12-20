namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// New executive (dashboard <c>ExecutiveCreate.tsx</c>, route <c>/executives/new</c>): who it is, what it may do without
    /// asking, where, and with which captains. A preview follows each choice under the form; a short terminal shows it with
    /// <c>F3</c> instead. Creating asks for a confirmation that names what it may do. Not thread-safe.
    /// </summary>
    public class ExecutiveCreateScreen : StackScreen
    {
        #region Public-Members

        /// <summary>
        /// Header.
        /// </summary>
        public ScreenHeader Header { get; } = new ScreenHeader("New executive", "An executive is an agent you talk to. It plans, gives work to captains and reports back to you. You decide what it may do without asking.");

        /// <summary>
        /// The form.
        /// </summary>
        public FormView Form { get; } = new FormView();

        /// <summary>
        /// What the choices mean.
        /// </summary>
        public LinkDetailView Preview { get; } = new LinkDetailView();

        /// <summary>
        /// Template it starts from, or empty for a blank one.
        /// </summary>
        public SelectField<string> Template { get; } = new SelectField<string>();

        /// <summary>
        /// Name.
        /// </summary>
        public InputField Name { get; } = new InputField();

        /// <summary>
        /// Starting point, or empty for an own mix of permissions.
        /// </summary>
        public SelectField<string> Point { get; } = new SelectField<string>();

        /// <summary>
        /// The permissions.
        /// </summary>
        public MultiSelectField<string> Permissions { get; } = new MultiSelectField<string>();

        /// <summary>
        /// Everywhere, or only where the person chooses.
        /// </summary>
        public SelectField<string> Place { get; } = new SelectField<string>();

        /// <summary>
        /// Vessels it may work on.
        /// </summary>
        public MultiSelectField<string> Vessels { get; } = new MultiSelectField<string>();

        /// <summary>
        /// Whether the standing order of the template starts at once.
        /// </summary>
        public ToggleField StartOrder { get; } = new ToggleField();

        /// <summary>
        /// True once the choices of the form were loaded.
        /// </summary>
        public bool Ready { get; private set; } = false;

        #endregion

        #region Private-Members

        private const int _PreviewFrom = 36;
        private const string _Chosen = "chosen";
        private const string _Any = "any";
        private readonly InputField _Title = new InputField();
        private readonly InputField _Description = new InputField();
        private readonly SelectField<string> _Owner = new SelectField<string>();
        private readonly SelectField<string> _ShipBy = new SelectField<string>();
        private readonly InputField _Headcount = new InputField();
        private readonly MultiSelectField<string> _Fleets = new MultiSelectField<string>();
        private readonly SelectField<string> _CaptainChoice = new SelectField<string>();
        private readonly MultiSelectField<string> _Captains = new MultiSelectField<string>();
        private readonly Dictionary<string, StandingOrderDefinition> _Orders = new Dictionary<string, StandingOrderDefinition>(StringComparer.Ordinal);
        private ExecutivePreview? _Last = null;
        private int _PreviewCall = 0;
        private bool _Setting = false;
        private bool _Saving = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate and load the choices.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public ExecutiveCreateScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
            Header.AddButton("What this means", ShowPreview, "F3");
            AddFixed(Header, w => Header.HeightFor(w));
            AddFill(Form);
            AddFixed(Preview, w => 14);
            Build();
            Form.SaveButton.Label = "Create executive";
            Form.DiscardButton.Label = "Cancel";
            Form.SaveRequested += (s, e) => Create();
            Form.DiscardRequested += (s, e) => Context.Navigate(TabLinks.EmployeesPath);
            Form.MarkClean();
            Scope.Focus(Form);
            Form.Scope.FocusFirst();
            Changed();
            LoadChoices();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The answers of the form.
        /// </summary>
        /// <returns>Draft.</returns>
        public ExecutiveDraft Draft()
        {
            return new ExecutiveDraft
            {
                Template = Template.Value ?? "",
                Name = Name.Value,
                Title = _Title.Value,
                Description = _Description.Value,
                OwnerUserId = _Owner.Value ?? "",
                StartOrder = StartOrder.Value,
                OrderTimeZone = _Orders.TryGetValue(Template.Value ?? "", out StandingOrderDefinition? order) ? order.TimeZone ?? "" : "",
                Permissions = Permissions.Values.Select(Enum.Parse<AuthorityKindEnum>).ToList(),
                Headcount = _Headcount.Value,
                AnyPlace = Place.Value == _Any,
                FleetIds = _Fleets.Values.ToList(),
                VesselIds = Vessels.Values.ToList(),
                AnyCaptain = _CaptainChoice.Value != _Chosen,
                CaptainIds = _Captains.Values.ToList()
            };
        }

        /// <summary>
        /// Ask for the confirmation, then create it and open its Authority tab.
        /// </summary>
        public void Create()
        {
            ExecutiveDraft draft = Draft();
            string? problem = draft.Problem();
            if (problem != null)
            {
                Banner = Context.Loc.T(problem);
                return;
            }

            if (_Saving) return;
            string message = Context.Loc.T("Without asking you") + ": " + Summary(draft);
            string order = OrderSummary(draft);
            if (order.Length > 0) message += "\n" + order;
            if (draft.Permissions.Count > 0) message += "\n" + Context.Loc.T("You are asked for your password, because it may act without asking.");
            Context.Confirm("Create executive", message, () => Send(draft), "Create executive");
        }

        /// <summary>
        /// Show what the choices mean in a dialog.
        /// </summary>
        public void ShowPreview()
        {
            LinkDetailView view = new LinkDetailView();
            FillPreview(view);
            ScreenOps.ShowViewer(Context, "What this means", view, ArmadaJson.Serialize(_Last), "JSON");
        }

        /// <inheritdoc />
        public override IEnumerable<ArmadaCommand> Commands()
        {
            return new List<ArmadaCommand> { new ArmadaCommand("executive.preview", "What this means", CommandMenuEnum.Actions, ShowPreview, "f3") { Group = "New executive" } };
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override void BeforeRender(int width, int height)
        {
            Preview.Visible = height >= _PreviewFrom;
        }

        #endregion

        #region Private-Methods

        private void Build()
        {
            Form.AddSection("Who is it?");
            Select(Form.AddField("Start from", Template), "Start from", Option("", "Blank"));
            Form.AddField("Name", Name);
            Form.AddField("Job title", _Title);
            Form.AddField("Description", _Description);
            Select(Form.AddField("Who does it answer to?", _Owner, "This person gets its questions and approves what it asks for."), "Who does it answer to?", Option("", "You"));
            Form.AddSection("What may it do without asking?");
            Select(Form.AddField("Start with", Point), "Pick a starting point. You can change it later.",
                Option("AskFirst", "Ask First", "It reads and suggests. Everything else waits for your approval. You can give it more later."),
                Option("Dispatch", "Dispatch", "It starts work on the repositories you choose and picks the steps and captains. It asks before it changes its team or ships."),
                Option("RunATeam", "Run A Team", "It also adds, changes and retires employees below it, up to the number you set."),
                Option("Ship", "Ship", "It also gets finished work out: by pull request, or by merging it."),
                Option("", "Your own choice", "You chose your own mix of permissions below."));
            Select(Form.AddField("How does finished work get out?", _ShipBy), "How does finished work get out?",
                Option("OpenPullRequest", "It opens a pull request, and a person merges it"), Option("Land", "It merges into the main branch itself"));
            Form.AddField("Permissions", Permissions, "Choose each permission yourself");
            Permissions.ModalHost = Context.Modals;
            Permissions.PickerTitle = "What may it do without asking?";
            Permissions.Placeholder = "Nothing";
            Permissions.Options = PermissionText.Given.Select(k => Option(k.ToString(), PermissionText.Name(k), PermissionText.Detail(k))).ToList();
            _Headcount.Value = "5";
            Form.AddField("How many employees may it have?", _Headcount);
            Form.AddSection("Where may it work?");
            Select(Form.AddField("Places", Place), "Where may it work?", Option(_Chosen, "Only where I choose"), Option(_Any, "Everywhere, repositories added later included"));
            Multi(Form.AddField("Vessels (repositories)", Vessels), "Vessels (repositories)");
            Multi(Form.AddField("Fleets (groups of repositories)", _Fleets), "Fleets (groups of repositories)");
            Form.AddSection("Which captains may it use?");
            Select(Form.AddField("Captains", _CaptainChoice, "Captains are the coding agents that run on your computers. The executive runs on them and gives them work."), "Which captains may it use?",
                Option(_Any, "Any captain"), Option(_Chosen, "Only the captains I choose"));
            Multi(Form.AddField("Chosen captains", _Captains), "Captains");
            Form.AddSection("What does it look after by itself?");
            StartOrder.Caption = Context.Loc.T("Start it as soon as the executive is created");
            Form.AddField("Standing order", StartOrder, "A draft wakes nobody. F3 shows the whole order.");
            StartOrder.ValueChanged += (s, e) => Changed();
            Point.ValueChanged += (s, e) => ApplyPoint();
            _ShipBy.ValueChanged += (s, e) => ApplyPoint();
            _Headcount.ValueChanged += (s, e) => Changed();
            foreach (SelectField<string> field in new SelectField<string>[] { Template, Place, _CaptainChoice }) field.ValueChanged += (s, e) => Changed();
            foreach (MultiSelectField<string> field in new MultiSelectField<string>[] { Permissions, Vessels, _Fleets, _Captains }) field.ValueChanged += (s, e) => Changed();
        }

        private SelectOption<string> Option(string value, string label, string? detail = null)
        {
            return new SelectOption<string>(value, Context.Loc.T(label), detail != null ? Context.Loc.T(detail) : "");
        }

        private void Select(SelectField<string> field, string title, params SelectOption<string>[] options)
        {
            field.ModalHost = Context.Modals;
            field.PickerTitle = title;
            field.Options = options.ToList();
            field.SetValue(options[0].Value);
        }

        private void Multi(MultiSelectField<string> field, string title)
        {
            field.ModalHost = Context.Modals;
            field.PickerTitle = title;
            field.Placeholder = "None";
        }

        /// <remarks>Choosing a starting point sets the permissions; choosing permissions names the starting point they make.</remarks>
        private void ApplyPoint()
        {
            if (_Setting || String.IsNullOrEmpty(Point.Value)) return;
            AuthorityKindEnum ship = Enum.Parse<AuthorityKindEnum>(_ShipBy.Value ?? AuthorityKindEnum.OpenPullRequest.ToString());
            Permissions.SetValues(ExecutiveDraft.PermissionsOf(Enum.Parse<ExecutiveStartingPointEnum>(Point.Value), ship).Select(k => k.ToString()));
        }

        private void Changed()
        {
            if (_Setting) return;
            _Setting = true;
            ExecutiveDraft draft = Draft();
            ExecutiveStartingPointEnum? point = draft.StartingPoint();
            Point.SetValue(point?.ToString() ?? "");
            _ShipBy.Visible = point == ExecutiveStartingPointEnum.Ship;
            _Headcount.Visible = draft.Permissions.Contains(AuthorityKindEnum.Hire);
            Place.Visible = draft.NeedsPlace();
            Vessels.Visible = Place.Visible && !draft.AnyPlace;
            _Fleets.Visible = Vessels.Visible;
            _Captains.Visible = !draft.AnyCaptain;
            StartOrder.Visible = _Orders.ContainsKey(draft.Template);
            Banner = "";
            _Setting = false;
            LoadPreview(draft);
        }

        private void LoadPreview(ExecutiveDraft draft)
        {
            int call = ++_PreviewCall;
            _Last = null;
            FillPreview(Preview);
            if (draft.ChoiceProblem() != null) return;
            ExecutiveCreateRequest request = draft.ToRequest();
            ScreenOps.Quiet(Context, async () =>
            {
                // A person who steps through the choices asks for one preview, not for one per key.
                await Task.Delay(300).ConfigureAwait(false);
                return call == _PreviewCall ? await Context.Client.Executives.PreviewAsync(request).ConfigureAwait(false) : null;
            }, preview =>
            {
                if (call != _PreviewCall || preview == null) return;
                _Last = preview;
                FillPreview(Preview);
            });
        }

        private void FillPreview(LinkDetailView view)
        {
            view.Reset();
            string? problem = Draft().ChoiceProblem();
            if (_Last != null) AuthorityPreviewText.Fill(Context, view, _Last);
            else view.Row("", Context.Loc.T(problem ?? "Loading..."), t => t.Muted);
            view.Section("What does it look after by itself?");
            if (!_Orders.TryGetValue(Template.Value ?? "", out StandingOrderDefinition? order))
            {
                view.Row("", Context.Loc.T("Nothing yet. It works only when somebody talks to it. You can add a standing order after you create it."), t => t.Muted);
                return;
            }

            view.Row("Standing order", Context.Loc.T(order.Title));
            view.Row("When it wakes", Schedule(order));
            view.Row("What it watches or does", Context.Loc.T(order.Objective));
            if (!String.IsNullOrEmpty(order.Healthy)) view.Row("What healthy looks like", Context.Loc.T(order.Healthy));
            if (!String.IsNullOrEmpty(order.MayDo)) view.Row("What it may do", Context.Loc.T(order.MayDo));
            if (!String.IsNullOrEmpty(order.EscalateTo)) view.Row("Who it tells", Context.Loc.T(order.EscalateTo));
        }

        private string Schedule(StandingOrderDefinition order)
        {
            return WakeText.Schedule(Context.Loc, order, order.MinIntervalMinutes ?? 0, order.MaxIntervalMinutes ?? 0);
        }

        private string OrderSummary(ExecutiveDraft draft)
        {
            if (!_Orders.TryGetValue(draft.Template, out StandingOrderDefinition? order)) return "";
            return Context.Loc.T("Standing order") + ": " + Context.Loc.T(order.Title) + ", " + Schedule(order) + ". "
                + Context.Loc.T(draft.StartOrder ? "Each wake runs an agent and uses your allowance. You can pause it at any time." : "It is kept as a draft and wakes nobody until you start it.");
        }

        private string Summary(ExecutiveDraft draft)
        {
            if (draft.Permissions.Count == 0) return Context.Loc.T("Nothing. It can read and suggest, and it asks before anything else.");
            string what = String.Join(", ", draft.Permissions.Select(k => Context.Loc.T(PermissionText.Name(k))));
            if (!draft.NeedsPlace()) return what + ".";
            string where = draft.AnyPlace ? Context.Loc.T("Everywhere, repositories added later included")
                : String.Join(", ", Vessels.Options.Where(o => draft.VesselIds.Contains(o.Value)).Concat(_Fleets.Options.Where(o => draft.FleetIds.Contains(o.Value))).Select(o => o.Label));
            return what + ". " + Context.Loc.T("Where may it work?") + " " + where + ".";
        }

        private void Send(ExecutiveDraft draft)
        {
            _Saving = true;
            ScreenOps.Run(Context, () => Context.Client.Executives.CreateAsync(draft.ToRequest()), made =>
            {
                _Saving = false;
                if (made == null) return;
                ScreenOps.Toast(Context, NotificationSeverityEnum.Success, _Orders.ContainsKey(draft.Template) && !draft.StartOrder ? "{{name}} is ready. Its standing order is a draft that you can start." : "{{name}} is ready.", LocalizationArgs.Of("name", made.Name));
                Context.Ask?.Executives.Load();
                Context.Navigate("/employees/" + Uri.EscapeDataString(made.Id) + "?tab=authority");
            }, "The executive was not created. Nothing was changed.", ex => _Saving = false);
        }

        private void LoadChoices()
        {
            bool manager = Context.Session.IsGlobalAdmin || Context.Session.IsTenantAdmin;
            _Owner.Visible = false;
            Quiet(() => Context.Client.Executives.GetTemplatesAsync(), list =>
            {
                foreach (ExecutiveTemplate template in list?.Templates ?? new List<ExecutiveTemplate>())
                {
                    Template.Options.Add(Option(template.Id, template.Title, template.Description));
                    StandingOrderDefinition? order = template.StandingOrder;
                    if (String.IsNullOrEmpty(order?.Objective)) continue;
                    if (order.Schedule == StandingOrderScheduleEnum.Cron && String.IsNullOrEmpty(order.TimeZone)) order.TimeZone = StandingOrderDialogs.LocalZone();
                    _Orders[template.Id] = order;
                }
            });
            Quiet(() => EntityLookups.VesselsAsync(Context.Client), rows => Vessels.Options = rows.Select(v => new SelectOption<string>(v.Id, v.Name)).ToList());
            Quiet(() => EntityLookups.FleetsAsync(Context.Client), rows => _Fleets.Options = rows.Select(f => new SelectOption<string>(f.Id, f.Name)).ToList());
            Quiet(() => EntityLookups.CaptainsAsync(Context.Client), rows =>
            {
                _Captains.Options = rows.Select(c => new SelectOption<string>(c.Id, c.Name)).ToList();
                Ready = true;
            });
            if (!manager) return;
            Quiet(() => ArmadaPaging.ReadWholeAsync(new PagedQuery(), Context.Client.Users.ListAsync), page =>
            {
                UserMaster? me = Context.Session.Identity?.User;
                List<UserMaster> others = (page?.Objects ?? new List<UserMaster>()).Where(u => u.Active && u.Id != me?.Id && u.TenantId == me?.TenantId).ToList();
                _Owner.Options.AddRange(others.Select(u => new SelectOption<string>(u.Id, u.Email)));
                _Owner.Visible = others.Count > 0;
            });
        }

        private void Quiet<T>(Func<Task<T>> work, Action<T> then)
        {
            ScreenOps.Run(Context, work, then, "Failed to load the choices for this form. Close it and try again.");
        }

        #endregion
    }
}
