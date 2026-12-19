namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Text;
    using Armada.Tui.Widgets;
    using TUIKit;
    using TUIKit.Input;

    /// <summary>
    /// The organization as an indented tree. <c>Right</c> opens a manager's reports, <c>Left</c> closes them or moves to the
    /// manager, <c>Space</c> does either, and <c>Enter</c> raises <see cref="Activated"/>. Everything is open until it is
    /// closed, and what is closed stays closed when the tree is read again. Not thread-safe.
    /// </summary>
    public class OrgTreeView : ArmadaWidget
    {
        #region Public-Members

        /// <summary>
        /// Trees shown, or null before they load.
        /// </summary>
        public IReadOnlyList<OrganizationTreeNode>? Roots { get; private set; } = null;

        /// <summary>
        /// Ids of the employees the server says have had no work for thirty days; their rows say so.
        /// </summary>
        public HashSet<string> Idle { get; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// Ids of the managers whose reports are hidden.
        /// </summary>
        public HashSet<string> Collapsed { get; } = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>
        /// English text shown instead of the tree.
        /// </summary>
        public string EmptyText { get; set; } = "Loading...";

        /// <summary>
        /// Cursor line.
        /// </summary>
        public int Cursor { get; private set; } = 0;

        /// <summary>
        /// The employee under the cursor with its reports, or null.
        /// </summary>
        public OrganizationTreeNode? Current
        {
            get
            {
                List<OrgTreeRow> rows = Rows();
                return rows.Count == 0 ? null : rows[Math.Clamp(Cursor, 0, rows.Count - 1)].Node;
            }
        }

        /// <summary>
        /// Enter or a click on the selected line.
        /// </summary>
        public event EventHandler<Employee>? Activated;

        #endregion

        #region Private-Members

        private int _Scroll = 0;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Show trees, keeping the cursor on its employee.
        /// </summary>
        /// <param name="roots">Trees.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="roots"/> is null.</exception>
        public void SetRoots(IReadOnlyList<OrganizationTreeNode> roots)
        {
            if (roots == null) throw new ArgumentNullException(nameof(roots));
            string? id = Current?.Employee.Id;
            Roots = roots;
            MoveTo(id);
        }

        /// <summary>
        /// The lines shown now.
        /// </summary>
        /// <returns>Lines, top first.</returns>
        public List<OrgTreeRow> Rows()
        {
            List<OrgTreeRow> rows = new List<OrgTreeRow>();
            if (Roots != null) Add(rows, Roots, 0);
            return rows;
        }

        /// <summary>
        /// Show everyone.
        /// </summary>
        public void ExpandAll()
        {
            string? id = Current?.Employee.Id;
            Collapsed.Clear();
            MoveTo(id);
        }

        /// <summary>
        /// Show only the roots.
        /// </summary>
        public void CollapseAll()
        {
            List<OrgTreeRow> rows = Rows();
            int root = Math.Clamp(Cursor, 0, Math.Max(0, rows.Count - 1));
            while (root > 0 && rows[root].Depth > 0) root--;
            string? id = rows.Count == 0 ? null : rows[root].Node.Employee.Id;
            if (Roots != null) CollapseBelow(Roots);
            MoveTo(id);
        }

        /// <summary>
        /// Show or hide the reports of the employee under the cursor.
        /// </summary>
        /// <returns>False when it has none.</returns>
        public bool Toggle()
        {
            OrganizationTreeNode? current = Current;
            if (current == null || current.Reports.Count == 0) return false;
            if (!Collapsed.Remove(current.Employee.Id)) Collapsed.Add(current.Employee.Id);
            return true;
        }

        /// <inheritdoc />
        public override bool HandleKey(KeyEvent key)
        {
            List<OrgTreeRow> rows = Rows();
            if (rows.Count == 0) return false;
            Cursor = Math.Clamp(Cursor, 0, rows.Count - 1);
            OrganizationTreeNode current = rows[Cursor].Node;
            bool open = current.Reports.Count > 0 && !Collapsed.Contains(current.Employee.Id);
            switch (key.Code)
            {
                case KeyCode.Up:
                    if (Cursor == 0) return false;
                    Cursor--;
                    return true;
                case KeyCode.Down:
                    if (Cursor >= rows.Count - 1) return false;
                    Cursor++;
                    return true;
                case KeyCode.PageUp:
                    Cursor = Math.Max(0, Cursor - 10);
                    return true;
                case KeyCode.PageDown:
                    Cursor = Math.Min(rows.Count - 1, Cursor + 10);
                    return true;
                case KeyCode.Home:
                    Cursor = 0;
                    return true;
                case KeyCode.End:
                    Cursor = rows.Count - 1;
                    return true;
                case KeyCode.Enter:
                    Activated?.Invoke(this, current.Employee);
                    return true;
                case KeyCode.Right:
                    if (open) Cursor++;
                    else Collapsed.Remove(current.Employee.Id);
                    return true;
                case KeyCode.Left:
                    if (open)
                    {
                        Collapsed.Add(current.Employee.Id);
                        return true;
                    }

                    int depth = rows[Cursor].Depth;
                    int manager = rows.FindLastIndex(Cursor, r => r.Depth < depth);
                    if (manager >= 0) Cursor = manager;
                    return true;
                case KeyCode.Character:
                    return key.Rune == ' ' && key.Modifiers == KeyModifiers.None && Toggle();
                default:
                    return false;
            }
        }

        /// <inheritdoc />
        public override bool HandleMouse(MouseEvent mouse)
        {
            if (mouse.Kind != MouseEventKind.Press) return false;
            List<OrgTreeRow> rows = Rows();
            int index = _Scroll + mouse.Y;
            if (index < 0 || index >= rows.Count) return false;
            int marker = rows[index].Depth * 2;
            bool selected = index == Cursor;
            Cursor = index;
            if (mouse.X >= marker && mouse.X < marker + 2) Toggle();
            else if (selected) Activated?.Invoke(this, rows[index].Node.Employee);
            return true;
        }

        /// <inheritdoc />
        public override void Render(ISurface surface)
        {
            int width = surface.Size.Width;
            int height = surface.Size.Height;
            SurfaceText.FillRect(surface, new Rect(0, 0, width, height), Theme.Text);
            List<OrgTreeRow> rows = Rows();
            if (rows.Count == 0)
            {
                SurfaceText.Draw(surface, 0, 0, T(EmptyText), Theme.Muted, width);
                return;
            }

            Cursor = Math.Clamp(Cursor, 0, rows.Count - 1);
            if (Cursor < _Scroll) _Scroll = Cursor;
            if (Cursor >= _Scroll + height) _Scroll = Cursor - height + 1;
            _Scroll = Math.Clamp(_Scroll, 0, Math.Max(0, rows.Count - height));
            for (int line = 0; line < height && _Scroll + line < rows.Count; line++)
            {
                int index = _Scroll + line;
                OrgTreeRow row = rows[index];
                Employee employee = row.Node.Employee;
                CellStyle name = employee.Status == EmployeeStatusEnum.Retired ? Theme.Muted : employee.Status == EmployeeStatusEnum.Frozen ? Theme.Warning : Theme.Text;
                CellStyle rest = Theme.Muted;
                if (index == Cursor)
                {
                    CellStyle cursor = IsFocused ? Theme.GridCursor : Theme.SelectionInactive;
                    SurfaceText.FillRow(surface, 0, line, width, cursor);
                    name = cursor;
                    rest = cursor;
                }

                string marker = row.Node.Reports.Count == 0 ? "  " : Collapsed.Contains(employee.Id) ? "> " : "v ";
                string lead = new string(' ', row.Depth * 2) + marker + employee.Name + (String.IsNullOrEmpty(employee.Title) ? "" : ", " + employee.Title);
                // A long title gives way to the status, the duties and the team, which are what the row is read for.
                string health = Health(row.Node.Health);
                string note = Note(employee);
                string detail = Detail(row.Node);
                int facts = TextCells.Width(health) + TextCells.Width(note) + TextCells.Width(detail);
                int x = SurfaceText.Draw(surface, 0, line, lead, name, Math.Max(width / 2, width - facts));
                if (x < width && health.Length > 0) x += SurfaceText.Draw(surface, x, line, health, index == Cursor ? rest : StatusBadge.Style(ReportText.Status(row.Node.Health), Theme), width - x);
                if (x < width && note.Length > 0) x += SurfaceText.Draw(surface, x, line, note, index == Cursor ? rest : Theme.Warning, width - x);
                if (x < width) SurfaceText.Draw(surface, x, line, detail, rest, width - x);
            }
        }

        #endregion

        #region Private-Methods

        // Only what is wrong is said in the row, so that it stands out; the line under the tree gives the reasons.
        private string Health(ReportHealthEnum health)
        {
            if (health == ReportHealthEnum.Unhealthy) return "  x " + T(ReportText.Health(health));
            return health == ReportHealthEnum.AtRisk ? "  ! " + T(ReportText.Health(health)) : "";
        }

        private string Note(Employee employee)
        {
            string text = employee.Status == EmployeeStatusEnum.Active ? "" : "  [" + T(employee.Status.ToString()) + "]";
            if (Idle.Contains(employee.Id)) text += "  [" + T("Idle") + "]";
            return text;
        }

        private string Detail(OrganizationTreeNode node)
        {
            string text = node.Employee.Duties.Count == 0 ? "" : "  (" + DutyText.Names(node.Employee.Duties, T) + ")";
            if (node.Reports.Count > 0) text += "  " + T("Direct reports") + ": " + node.Reports.Count.ToString(CultureInfo.CurrentCulture);
            return text;
        }

        private void MoveTo(string? employeeId)
        {
            List<OrgTreeRow> rows = Rows();
            int found = employeeId == null ? -1 : rows.FindIndex(r => r.Node.Employee.Id == employeeId);
            Cursor = found >= 0 ? found : Math.Clamp(Cursor, 0, Math.Max(0, rows.Count - 1));
        }

        private void Add(List<OrgTreeRow> rows, IReadOnlyList<OrganizationTreeNode> nodes, int depth)
        {
            foreach (OrganizationTreeNode node in nodes)
            {
                rows.Add(new OrgTreeRow(node, depth));
                if (!Collapsed.Contains(node.Employee.Id)) Add(rows, node.Reports, depth + 1);
            }
        }

        private void CollapseBelow(IReadOnlyList<OrganizationTreeNode> nodes)
        {
            foreach (OrganizationTreeNode node in nodes)
            {
                if (node.Reports.Count == 0) continue;
                Collapsed.Add(node.Employee.Id);
                CollapseBelow(node.Reports);
            }
        }

        #endregion
    }
}
