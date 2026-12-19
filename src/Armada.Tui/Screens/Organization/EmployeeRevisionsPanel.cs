namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Configuration;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Insights;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The Revisions panel of an employee: its definitions, newest first, with reading one, comparing it with the definition in
    /// use or with the revision before it, and rolling back to it. Use on the UI loop thread.
    /// </summary>
    public class EmployeeRevisionsPanel
    {
        #region Public-Members

        /// <summary>
        /// The revisions, paged by the server.
        /// </summary>
        public ArmadaGrid<EmployeeRevision> Grid { get; } = new ArmadaGrid<EmployeeRevision>(r => r.Id);

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;
        private readonly Action _RolledBack;
        private Employee? _Employee = null;
        private string? _PromptText = null;
        private Dictionary<string, string> _Captains = new Dictionary<string, string>(StringComparer.Ordinal);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="rolledBack">Runs on the UI loop after a rollback; reads the employee again.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public EmployeeRevisionsPanel(TuiContext context, Action rolledBack)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _RolledBack = rolledBack ?? throw new ArgumentNullException(nameof(rolledBack));
            Grid.Dispatcher = context.Dispatcher;
            Grid.ModalHost = context.Modals;
            Grid.MultiSelect = false;
            Grid.EmptyText = "No revisions found.";
            Grid.AddColumn(new GridColumn<EmployeeRevision>("number", "Number", r => r.Number.ToString(CultureInfo.InvariantCulture) + (InUse(r) ? " *" : "")) { Width = 8 });
            Grid.AddColumn(new GridColumn<EmployeeRevision>("state", "State", r => T(EmployeeRevisionLabels.State(r.State))) { Width = 13, Style = (r, t) => InUse(r) ? t.Success : t.Muted });
            Grid.AddColumn(new GridColumn<EmployeeRevision>("author", "Changed by", r => EmployeeRevisionText.Author(_Context, r)) { Weight = 3, MinWidth = 18 });
            Grid.AddColumn(new GridColumn<EmployeeRevision>("reason", "Reason", r => EntityUi.Dash(r.Reason)) { Weight = 5, MinWidth = 16, Primary = true });
            Grid.AddColumn(new GridColumn<EmployeeRevision>("createdUtc", "Created", r => EntityUi.When(_Context, r.CreatedUtc)) { Width = 12 });
            Grid.Activated += (s, r) => Read();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Show the revisions of an employee, or read them again.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <param name="promptText">Text of its prompt template now, or null.</param>
        /// <param name="captains">Captains, for their names.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employee"/> or <paramref name="captains"/> is null.</exception>
        public void Show(Employee employee, string? promptText, IEnumerable<Captain> captains)
        {
            ArgumentNullException.ThrowIfNull(captains);
            _Employee = employee ?? throw new ArgumentNullException(nameof(employee));
            _PromptText = promptText;
            _Captains = captains.GroupBy(c => c.Id).ToDictionary(g => g.Key, g => g.First().Name, StringComparer.Ordinal);
            string id = employee.Id;
            Grid.Loader = async (query, token) =>
            {
                EnumerationQuery paging = new EnumerationQuery();
                paging.CopyPagingFrom(query.Paging);
                EnumerationResult<EmployeeRevision>? page = await _Context.Client.Employees.EnumerateRevisionsAsync(id, paging, token).ConfigureAwait(false);
                return page == null ? new GridPage<EmployeeRevision>() : new GridPage<EmployeeRevision>(page.Objects, page.TotalRecords);
            };
            Grid.Reload();
        }

        /// <summary>
        /// Whether the selected revision can be rolled back to: it was in use before and is not now.
        /// </summary>
        /// <returns>True when it can.</returns>
        public bool CanRollBack()
        {
            EmployeeRevision? revision = Grid.Current;
            return revision != null && !InUse(revision) && revision.State != EmployeeRevisionStateEnum.Draft;
        }

        /// <summary>
        /// Whether a revision came before the selected one.
        /// </summary>
        /// <returns>True when one did.</returns>
        public bool HasPrevious()
        {
            return Grid.Current != null && Grid.Current.Number > 1;
        }

        /// <summary>
        /// Read the selected revision.
        /// </summary>
        public void Read()
        {
            EmployeeRevision? revision = Grid.Current;
            if (revision == null) return;
            Show(Name(revision.Number), new JsonOrTextViewer(EmployeeRevisionText.Full(_Context, revision, _Captains)), "Text");
        }

        /// <summary>
        /// Compare the selected revision with the definition in use, which a rollback would replace.
        /// </summary>
        public void CompareWithCurrent()
        {
            EmployeeRevision? revision = Grid.Current;
            if (revision == null || _Employee == null) return;
            Compare(Name(revision.Number), revision.Definition, T("In use now"), EmployeeDefinition.From(_Employee, _PromptText));
        }

        /// <summary>
        /// Compare the selected revision with the one before it.
        /// </summary>
        public void CompareWithPrevious()
        {
            EmployeeRevision? revision = Grid.Current;
            if (revision == null || _Employee == null || !HasPrevious()) return;
            string id = _Employee.Id;
            EntityUi.Run<EmployeeRevision?>(_Context, ct => _Context.Client.Employees.GetRevisionAsync(id, revision.Number - 1, ct), previous =>
            {
                if (previous != null) Compare(Name(previous.Number), previous.Definition, Name(revision.Number), revision.Definition, revision);
            }, "Failed to load the revision.");
        }

        /// <summary>
        /// Show the employee's work under the selected revision beside its work under the one before.
        /// </summary>
        public void ShowEffect()
        {
            if (Grid.Current != null && _Employee != null) RevisionEffects.Show(_Context, _Employee.Id, Grid.Current.Number);
        }

        /// <summary>
        /// Ask, then roll back to the selected revision.
        /// </summary>
        public void RollBack()
        {
            EmployeeRevision? revision = Grid.Current;
            Employee? employee = _Employee;
            if (revision == null || employee == null || !CanRollBack()) return;
            string message = EntityUi.T(_Context, "Roll \"{{name}}\" back to revision {{number}}? Its definition is used again, as a new revision. The text of the prompt template stays as it is now.",
                "name", employee.Name, "number", revision.Number);
            _Context.Confirm("Roll Back Employee", message, () =>
            {
                EntityUi.Run<Employee?>(_Context, ct => _Context.Client.Employees.RollbackAsync(employee.Id, revision.Number, null, ct), result =>
                {
                    EntityUi.Toast(_Context, NotificationSeverityEnum.Success,
                        EntityUi.T(_Context, "Employee \"{{name}}\" rolled back to revision {{number}}.", "name", employee.Name, "number", revision.Number));
                    _RolledBack();
                }, "Rollback failed.");
            }, "Roll Back");
        }

        #endregion

        #region Private-Methods

        private bool InUse(EmployeeRevision revision)
        {
            return _Employee != null && String.Equals(revision.Id, _Employee.CurrentRevisionId, StringComparison.Ordinal);
        }

        private string Name(int number)
        {
            return EntityUi.T(_Context, "Revision {{number}}", "number", number);
        }

        private void Compare(string beforeName, EmployeeDefinition before, string afterName, EmployeeDefinition after, EmployeeRevision? changed = null)
        {
            string first = EmployeeRevisionText.Definition(_Context, before, _Captains);
            string second = EmployeeRevisionText.Definition(_Context, after, _Captains);
            string diff = String.Equals(first, second, StringComparison.Ordinal) ? "" : Short(ProfileFormSupport.LineDiff(beforeName, first, afterName, second));
            Show(beforeName + " -> " + afterName, new DiffViewer(Why(changed, diff)), "Diff");
        }

        // Who made the change and why, above what it changed.
        private string Why(EmployeeRevision? changed, string diff)
        {
            if (changed == null || diff.Length == 0) return diff;
            return T("Changed by") + ": " + EmployeeRevisionText.Author(_Context, changed) + "\n"
                + T("Reason") + ": " + EntityUi.Dash(changed.Reason) + "\n\n" + diff;
        }

        // A definition has many lines that did not change; each change keeps the two lines around it.
        private static string Short(string diff)
        {
            string[] lines = diff.Split('\n');
            List<string> kept = new List<string>();
            bool skipping = false;
            for (int i = 0; i < lines.Length; i++)
            {
                bool near = i < 2 || Enumerable.Range(Math.Max(3, i - 2), 5).Any(n => n < lines.Length && (lines[n].StartsWith('+') || lines[n].StartsWith('-')));
                if (near) kept.Add(lines[i]);
                else if (!skipping && i > 2) kept.Add(" ...");
                skipping = !near;
            }

            return String.Join("\n", kept);
        }

        private void Show(string title, ScrollTextView viewer, string copied)
        {
            ViewerModal modal = new ViewerModal(title, viewer, _Context.Loc, _Context.Theme.Current);
            modal.WidthRatio = 0.9;
            modal.HeightRatio = 0.9;
            modal.CopyRequested += (s, e) => _Context.Clipboard.Copy(viewer.PlainText, copied);
            _Context.Modals.Show(modal);
        }

        private string T(string text)
        {
            return _Context.Loc.T(text);
        }

        #endregion
    }
}
