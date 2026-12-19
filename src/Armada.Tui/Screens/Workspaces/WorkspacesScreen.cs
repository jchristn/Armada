namespace Armada.Tui.Screens.Workspaces
{
    using System;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Build;

    /// <summary>
    /// Vessels, Workspace tab: the working directories of the vessels, and beside them the scratch workspaces of work that has no
    /// repository (<c>section=scratch</c>). Not thread-safe.
    /// </summary>
    public class WorkspacesScreen : HubScreen
    {
        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public WorkspacesScreen(RouteMatch route, TuiContext context)
            : base(route, context ?? throw new ArgumentNullException(nameof(context)), RouteTable.WorkspaceSections, (m, section) =>
                section.Key == "scratch" ? new ScratchWorkspacesScreen(m, context) : new WorkspacePickerScreen(m, context))
        {
        }

        #endregion
    }
}
