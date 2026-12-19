namespace Armada.Tui.Screens.Tools
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The tool servers an employee has. Not thread-safe; use on the UI loop thread.
    /// </summary>
    public class ToolGrantsPanel
    {
        #region Public-Members

        /// <summary>
        /// The servers.
        /// </summary>
        public ArmadaGrid<EmployeeToolGrant> Grid { get; } = new ArmadaGrid<EmployeeToolGrant>(g => g.ToolServerId);

        #endregion

        #region Private-Members

        private readonly TuiContext _Context;
        private readonly ToolServerDialogs _Dialogs;
        private Employee? _Employee = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public ToolGrantsPanel(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Dialogs = new ToolServerDialogs(context);
            Grid.Dispatcher = context.Dispatcher;
            Grid.ModalHost = context.Modals;
            Grid.MultiSelect = false;
            Grid.ShowPagingBar = false;
            Grid.EmptyText = "It has no tool server: only the tools of Armada and of its agent program.";
            Grid.AddColumn(new GridColumn<EmployeeToolGrant>("server", "Tool server", g => g.ToolServerName ?? g.ToolServerId) { Weight = 3, MinWidth = 14, Primary = true, Style = (g, t) => t.Link });
            Grid.AddColumn(new GridColumn<EmployeeToolGrant>("effect", "Its tools", g => g.EffectClass.HasValue ? _Context.Loc.T(ToolServerText.Effect(g.EffectClass.Value)) : "-") { Width = 16, Style = (g, t) => Writes(g) ? t.Warning : t.Text });
            Grid.AddColumn(new GridColumn<EmployeeToolGrant>("shadow", "In shadow runs", g => _Context.Loc.T(Writes(g) ? "Refused" : "Yes")) { Width = 14 });
            Grid.AddColumn(new GridColumn<EmployeeToolGrant>("by", "Given by", g => _Context.Names.Person(g.GrantedByUserId) ?? "-") { Weight = 2, MinWidth = 10 });
            Grid.Activated += (s, g) => Open();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Show an employee, or read it again.
        /// </summary>
        /// <param name="employee">Employee.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="employee"/> is null.</exception>
        public void Show(Employee employee)
        {
            _Employee = employee ?? throw new ArgumentNullException(nameof(employee));
            string id = employee.Id;
            Grid.Loader = async (query, token) =>
            {
                List<EmployeeToolGrant> grants = (await _Context.Client.ToolServers.ListGrantsAsync(id, token).ConfigureAwait(false))?.Grants ?? new List<EmployeeToolGrant>();
                return new GridPage<EmployeeToolGrant>(grants, grants.Count);
            };
            Grid.Reload();
        }

        /// <summary>
        /// Whether the person may give a server to the employee shown: an administrator, for one that Armada runs.
        /// </summary>
        /// <returns>True when the server would allow it.</returns>
        public bool CanChange()
        {
            return _Employee != null && _Employee.Status != EmployeeStatusEnum.Retired && _Employee.RuntimeKind != EmployeeRuntimeKindEnum.Remote && ToolServerDialogs.CanManage(_Context);
        }

        /// <summary>
        /// Give the employee a server.
        /// </summary>
        public void Give()
        {
            Employee? employee = _Employee;
            if (employee != null && CanChange()) _Dialogs.Choose(employee.Id, employee.Name, Grid.Rows.Select(g => g.ToolServerId).ToList(), () => Grid.Reload());
        }

        /// <summary>
        /// Take the selected server back.
        /// </summary>
        public void TakeBack()
        {
            if (_Employee != null && Grid.Current != null && CanChange()) _Dialogs.TakeBack(_Employee.Name, Grid.Current, () => Grid.Reload());
        }

        /// <summary>
        /// Open the selected server.
        /// </summary>
        public void Open()
        {
            if (Grid.Current != null) _Context.Navigate(TabLinks.ToolServer(Grid.Current.ToolServerId));
        }

        #endregion

        #region Private-Methods

        private static bool Writes(EmployeeToolGrant grant)
        {
            return grant.EffectClass.HasValue && grant.EffectClass.Value != ToolServerEffectClassEnum.ReadOnly;
        }

        #endregion
    }
}
