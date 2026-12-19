namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Client.Socket;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Freezes;
    using Armada.Tui.Input;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Text;
    using Armada.Tui.Widgets;
    using TUIKit;
    using TUIKit.Input;

    /// <summary>
    /// Organization, Org Chart tab (<c>/organization?tab=chart</c>): who reports to whom. Enter opens an employee, Left and
    /// Right close and open its reports, <c>+</c> and <c>-</c> do it for everyone, and <c>x</c> shows retired employees.
    /// <c>n</c> hires under the selected employee, <c>m</c> moves it, <c>f</c> freezes it and Delete retires it; each
    /// previews what it would do and asks first (<see cref="OrgTreeDialogs"/>). The tree is read again when an employee
    /// changes. Not thread-safe.
    /// </summary>
    public class OrgTreeScreen : OpsScreen
    {
        #region Public-Members

        /// <summary>
        /// The tree.
        /// </summary>
        public OrgTreeView Tree { get; } = new OrgTreeView();

        /// <summary>
        /// Whether retired employees are shown.
        /// </summary>
        public bool IncludeRetired { get; private set; } = false;

        /// <summary>
        /// Why the tree could not be read, or null.
        /// </summary>
        public string? LoadError { get; private set; } = null;

        /// <summary>
        /// What the server advises about the employees of the tree; empty until it answers.
        /// </summary>
        public IReadOnlyList<OrganizationAdvice> Advice { get; private set; } = new List<OrganizationAdvice>();

        /// <summary>
        /// Screen actions in menu order.
        /// </summary>
        public List<OpsScreenAction> Actions { get; } = new List<OpsScreenAction>();

        /// <inheritdoc />
        public override bool CanFocus { get; set; } = true;

        /// <inheritdoc />
        public override IReadOnlyList<KeyValuePair<string, string>> Hints
        {
            get
            {
                List<KeyValuePair<string, string>> hints = new List<KeyValuePair<string, string>>();
                if (Tree.Current != null)
                {
                    hints.Add(new KeyValuePair<string, string>("Enter", "Open|verb"));
                    hints.Add(new KeyValuePair<string, string>("Left/Right", "Collapse or expand"));
                    hints.Add(new KeyValuePair<string, string>("+ -", "Expand or collapse all"));
                    if (Active()) hints.Add(new KeyValuePair<string, string>("n m f Del", "Hire, move, freeze, retire"));
                    else if (CanRestore()) hints.Add(new KeyValuePair<string, string>("u", "Bring back"));
                }

                hints.Add(new KeyValuePair<string, string>(".", "Actions"));
                hints.Add(new KeyValuePair<string, string>("x", IncludeRetired ? "Hide retired" : "Show retired"));
                return hints;
            }
        }

        #endregion

        #region Private-Members

        // The words about duties need three lines at 80 columns; a shorter screen keeps them for the tree.
        private const int _ExplanationHeight = 14;
        private int _Generation = 0;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public OrgTreeScreen(RouteMatch route, TuiContext context)
            : base(route, context, "OrgTreeScreen", "Org Chart")
        {
            Func<bool> any = () => Tree.Current != null;
            Func<bool> signedIn = () => Context.Session.IsSignedIn;
            Actions.Add(new OpsScreenAction("open", "Open|verb", () => { if (Tree.Current != null) Open(Tree.Current.Employee); }, "enter", any));
            Actions.Add(new OpsScreenAction("hire", "Hire", Hire, "n", () => signedIn() && (Tree.Current == null || Active())));
            Actions.Add(new OpsScreenAction("move", "Move To", Move, "m", () => signedIn() && Active()));
            Actions.Add(new OpsScreenAction("freeze", "Freeze", Freeze, "f", () => signedIn() && Active()));
            Actions.Add(new OpsScreenAction("retire", "Retire", Retire, "delete", () => signedIn() && Active() && !Tree.Current!.Employee.IsBuiltIn));
            Actions.Add(new OpsScreenAction("restore", "Bring back", Restore, "u", CanRestore));
            Actions.Add(new OpsScreenAction("expand-all", "Expand all", Tree.ExpandAll, "+", any));
            Actions.Add(new OpsScreenAction("collapse-all", "Collapse all", Tree.CollapseAll, "-", any));
            Actions.Add(new OpsScreenAction("show-retired", "Show retired", ToggleRetired, "x", () => !IncludeRetired));
            Actions.Add(new OpsScreenAction("hide-retired", "Hide retired", ToggleRetired, "x", () => IncludeRetired));
            Actions.Add(new OpsScreenAction("json", "View JSON", () => { if (Tree.Current != null) ShowJson(Tree.Current.Employee.Name, Tree.Current); }, "j", any));
            Actions.Add(new OpsScreenAction("copy-id", "Copy ID", () => Copy(Tree.Current?.Employee.Id, "ID"), "y", any));
            Tree.Activated += (s, employee) => Open(employee);
            AddChild(Tree);
            Scope.Focus(Tree);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read the tree.
        /// </summary>
        public void Load()
        {
            int generation = ++_Generation;
            bool retired = IncludeRetired;
            Call((client, token) => ArmadaPaging.ReadAllAsync(new PagedQuery { MaxResults = 100 }, (page, ct) => client.Organization.GetTreeAsync(page, retired, ct), token: token), roots =>
            {
                if (generation != _Generation) return;
                LoadError = null;
                Tree.EmptyText = "No employees found.";
                Tree.SetRoots(roots);
                LoadAdvice(generation);
            }, null, ex =>
            {
                if (generation != _Generation) return;
                LoadError = ex.Message;
                Tree.EmptyText = "";
            });
        }

        /// <summary>
        /// Run an action by id when it is available.
        /// </summary>
        /// <param name="id">Action id.</param>
        /// <returns>True when it ran.</returns>
        public bool RunAction(string id)
        {
            OpsScreenAction? action = Actions.FirstOrDefault(a => a.Id == id);
            if (action == null || !action.Available) return false;
            action.Run();
            return true;
        }

        /// <inheritdoc />
        public override IEnumerable<ArmadaCommand> Commands()
        {
            List<ArmadaCommand> list = new List<ArmadaCommand>();
            foreach (OpsScreenAction action in Actions)
            {
                ArmadaCommand command = new ArmadaCommand(ScreenKey + "." + action.Id, action.Label, CommandMenuEnum.Actions, () => { if (action.Available) action.Run(); }, action.Key!);
                command.Group = Title;
                command.Dispatch = false;
                command.IsVisible = () => action.Available;
                list.Add(command);
            }

            return list;
        }

        /// <inheritdoc />
        public override Action? RefreshAction()
        {
            return Load;
        }

        /// <inheritdoc />
        public override void OnActivated()
        {
            base.OnActivated();
            SubscribeCoalesced(ArmadaEventTypes.EmployeeChanged, Load);
            Load();
        }

        /// <inheritdoc />
        public override bool HandleKey(KeyEvent key)
        {
            if (Scope.HandleKey(key)) return true;
            if (KeyStroke.Parse(".").Matches(key))
            {
                ShowMenu(Tree.Current?.Employee.Name ?? Tr(Title), Actions.Where(a => a.Available).Select(a => new ActionMenuItem(a.Label, a.Run, KeyStroke.Parse(a.Key!).ToLabel())));
                return true;
            }

            OpsScreenAction? action = Actions.FirstOrDefault(a => a.Available && KeyStroke.Parse(a.Key!).Matches(key));
            if (action == null) return false;
            action.Run();
            return true;
        }

        /// <inheritdoc />
        public override void Render(ISurface surface)
        {
            int width = surface.Size.Width;
            int height = surface.Size.Height;
            SurfaceText.FillRect(surface, new Rect(0, 0, width, height), Theme.Text);
            if (width < 10 || height < 4) return;
            RegionStack stack = new RegionStack(width, height);
            int y = stack.Content(1);
            if (LoadError != null) SurfaceText.Draw(surface, 0, y, "! " + LoadError + "  (F5 " + Tr("Retry") + ")", Theme.Error, width);
            else SurfaceText.Draw(surface, 0, y, Tr(IncludeRetired ? "Who reports to whom, with retired employees" : "Who reports to whom"), Theme.Muted, width);
            if (height >= _ExplanationHeight)
            {
                List<string> lines = TextCells.Wrap(Tr(DutyText.Explanation), width);
                y = stack.Content(lines.Count);
                for (int i = 0; i < lines.Count; i++) SurfaceText.Draw(surface, 0, y + i, lines[i], Theme.Muted, width);
            }

            // Where the selected employee came from and what the server advises about it, under the tree.
            // On a short screen only an employee that is not well gets the lines.
            bool unwell = Tree.Current?.Health == ReportHealthEnum.AtRisk || Tree.Current?.Health == ReportHealthEnum.Unhealthy;
            List<string> about = (height >= _ExplanationHeight || unwell) && Tree.Current != null ? TextCells.Wrap(About(Tree.Current), width).Take(height >= _ExplanationHeight ? 3 : 2).ToList() : new List<string>();
            Rect area = about.Count == 0 ? stack.Fill(Tree) : stack.Place(Tree, height - stack.Y - about.Count - 2);
            if (about.Count > 0) y = stack.Content(about.Count);
            for (int i = 0; i < about.Count; i++) SurfaceText.Draw(surface, 0, y + i, about[i], Theme.Muted, width);
            if (!area.IsEmpty) Scope.RenderChild(surface, Tree, area);
        }

        #endregion

        #region Private-Methods

        private void LoadAdvice(int generation)
        {
            ScreenOps.Quiet(Context, () => ArmadaPaging.ReadAllAsync(new OrganizationAdviceQuery { MaxResults = 100 }, (query, ct) => Context.Client.Organization.GetAdviceAsync(query, ct)), advice =>
            {
                if (generation != _Generation) return;
                Advice = advice;
                Tree.Idle.Clear();
                Tree.Idle.UnionWith(advice.Where(a => a.Kind == OrganizationAdviceKindEnum.Idle).Select(a => a.EmployeeId));
            });
        }

        private string About(OrganizationTreeNode node)
        {
            Employee employee = node.Employee;
            string health = Tr("Health") + ": " + Tr(ReportText.Health(node.Health)) + (node.HealthReasons.Count == 0 ? "" : ". " + String.Join(" ", node.HealthReasons.Select(r => ReportText.HealthReason(Context.Loc, r))).TrimEnd('.'));
            IEnumerable<string> advice = Advice.Where(a => a.EmployeeId == employee.Id).Select(a => Tr(AdviceText(a.Kind)));
            string wakes = node.NextWake == null || employee.Status == EmployeeStatusEnum.Retired ? "" : " " + OneTimeWakeText.Next(Context, node.NextWake);
            return employee.Name + ":" + wakes + (wakes.Length == 0 || wakes.EndsWith('.') ? " " : ". ") + String.Join(". ", (node.Health == ReportHealthEnum.Unknown && node.HealthReasons.Count == 0 ? new[] { Provenance.Text(Context, employee) } : new[] { health, Provenance.Text(Context, employee) }).Concat(advice));
        }

        private static string AdviceText(OrganizationAdviceKindEnum kind)
        {
            switch (kind)
            {
                case OrganizationAdviceKindEnum.Idle: return "No work in thirty days";
                case OrganizationAdviceKindEnum.AtSpanLimit: return "At its limit of direct reports";
                case OrganizationAdviceKindEnum.DuplicateDefinition: return "Same definition as another employee";
                case OrganizationAdviceKindEnum.NoCaptain: return "No captain can serve it";
                default: return "Its Agent Card needs work";
            }
        }

        private void Open(Employee employee)
        {
            Context.Navigate("/employees/" + Uri.EscapeDataString(employee.Id));
        }

        private bool Active()
        {
            return Tree.Current != null && Tree.Current.Employee.Status != EmployeeStatusEnum.Retired;
        }

        private List<Employee> Everyone()
        {
            return Tree.Roots == null ? new List<Employee>() : OrgTreeDialogs.Flatten(Tree.Roots);
        }

        private void Hire()
        {
            new OrgTreeDialogs(Context).Hire(Everyone(), Active() ? Tree.Current!.Employee.Id : null, _ => Load());
        }

        private void Move()
        {
            OrganizationTreeNode? node = Tree.Current;
            if (node != null) new OrgTreeDialogs(Context).Move(node, Everyone(), Load);
        }

        private void Retire()
        {
            OrganizationTreeNode? node = Tree.Current;
            if (node != null && !node.Employee.IsBuiltIn) new OrgTreeDialogs(Context).Retire(node, Everyone(), Load);
        }

        private bool CanRestore()
        {
            return Tree.Current != null && OrgTreeDialogs.CanRestore(Context.Session, Tree.Current.Employee);
        }

        private void Restore()
        {
            if (Tree.Current != null) new OrgTreeDialogs(Context).Restore(Tree.Current.Employee, Load);
        }

        private void Freeze()
        {
            OrganizationTreeNode? node = Tree.Current;
            if (node != null) new FreezeDialogs(Context).Ask(FreezeDialogs.ForEmployee(node.Employee.Id, node.Employee.Name));
        }

        private void ToggleRetired()
        {
            IncludeRetired = !IncludeRetired;
            Load();
        }

        #endregion
    }
}
