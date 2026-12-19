namespace Armada.Tui.Screens.Workspaces
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Build;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// One scratch workspace (<c>/workspace/scratch/{id}</c>): its files to read, search and change, and whose it is, how large
    /// and when it is cleaned. Not thread-safe; use on the UI loop thread.
    /// </summary>
    public class ScratchWorkspaceScreen : EntityDetailScreen<ScratchWorkspace>
    {
        #region Public-Members

        /// <inheritdoc />
        public override string EntityLabel
        {
            get { return "Scratch workspace"; }
        }

        /// <summary>
        /// The files.
        /// </summary>
        public WorkspaceTreeView Tree { get; } = new WorkspaceTreeView();

        /// <summary>
        /// Whose it is and where it stands.
        /// </summary>
        public LinkDetailView Details { get; } = new LinkDetailView();

        #endregion

        #region Private-Members

        private readonly ScratchDialogs _Dialogs;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        public ScratchWorkspaceScreen(RouteMatch route, TuiContext context)
            : base(route, context)
        {
            _Dialogs = new ScratchDialogs(context);
        }

        #endregion

        #region Protected-Methods

        /// <inheritdoc />
        protected override Task<ScratchWorkspace?> FetchAsync(CancellationToken token)
        {
            return Context.Client.ScratchWorkspaces.GetAsync(EntityId, token);
        }

        /// <inheritdoc />
        protected override void BuildActions()
        {
            AddAction("edit", "Edit File", () => _Dialogs.Edit(EntityId, Tree.Current!.RelativePath, Reload), () => ActivePanel == "files" && CanChange() && Tree.Current != null && !Tree.Current.IsDirectory, "e");
            AddAction("search", "Search", () => _Dialogs.Search(EntityId), () => ActivePanel == "files" && Entity?.Status == ScratchWorkspaceStatusEnum.Ready, "/");
            AddAction("mission", "Open Mission", () => Context.Navigate("/missions/" + Uri.EscapeDataString(Entity!.MissionId!)), () => !String.IsNullOrEmpty(Entity?.MissionId), "m");
            AddAction("artifacts", "Artifacts", () => Context.Navigate(TabLinks.MissionArtifacts(Entity!.MissionId!)), () => !String.IsNullOrEmpty(Entity?.MissionId), "a");
            AddAction("clean", "Clean Up", () => _Dialogs.Clean(Entity!, Reload), CanChange, "delete");
            AddJsonAction();
        }

        /// <inheritdoc />
        protected override void BuildPanels()
        {
            Tree.OpenFile = path => _Dialogs.Show(EntityId, path);
            Tree.ToggleDirectory = Toggle;
            Details.CopyRequested += (s, v) => Context.Clipboard.Copy(v, "Value");
            AddPanel("files", "Files", Tree);
            AddPanel("details", "Details", Details);
        }

        /// <inheritdoc />
        protected override string HeaderTitle(ScratchWorkspace entity)
        {
            return ScratchText.Whose(Context, entity);
        }

        /// <inheritdoc />
        protected override IEnumerable<string> HeaderStatuses(ScratchWorkspace entity)
        {
            return new[] { ScratchText.Status(entity.Status) };
        }

        /// <inheritdoc />
        protected override void Populate(ScratchWorkspace workspace)
        {
            Details.Reset();
            Details.Row("What for", T(ScratchText.Kind(workspace.Kind)));
            StatusSeverityEnum severity = ScratchText.Severity(workspace.Status);
            Details.Row("Status", T(ScratchText.Status(workspace.Status)), t => StatusBadge.Style(severity, t));
            if (!String.IsNullOrEmpty(workspace.Note)) Details.Row("Note", workspace.Note, t => workspace.Status == ScratchWorkspaceStatusEnum.Failed ? t.Error : t.Text);
            if (!String.IsNullOrEmpty(workspace.EmployeeId)) Details.Link("Employee", Context.Names.Employee(workspace.EmployeeId) ?? workspace.EmployeeId, () => Context.Navigate("/employees/" + Uri.EscapeDataString(workspace.EmployeeId)));
            if (!String.IsNullOrEmpty(workspace.MissionId)) Details.Link("Mission", workspace.MissionId, () => Context.Navigate("/missions/" + Uri.EscapeDataString(workspace.MissionId)));
            Details.Row("Space used", ScratchText.Used(Context, workspace));
            if (!String.IsNullOrEmpty(workspace.Template)) Details.Row("Started from", workspace.Template);
            Details.Row("Where it is", String.IsNullOrEmpty(workspace.HarborId) ? T("The Admiral") : workspace.HarborId);
            Details.Row("Created", EntityUi.Date(Context, workspace.CreatedUtc));
            if (workspace.CleanedUtc.HasValue) Details.Row("Cleaned", EntityUi.Date(Context, workspace.CleanedUtc));
            else Details.Row("Cleaned on", workspace.ExpiresUtc.HasValue ? EntityUi.Date(Context, workspace.ExpiresUtc) : T(workspace.Kind == ScratchWorkspaceKindEnum.Persistent ? "Kept until somebody cleans it" : "After its work is closed"));
            Details.Row("ID", workspace.Id, t => t.Code);
            LoadFiles(workspace);
        }

        #endregion

        #region Private-Methods

        private bool CanChange()
        {
            return Entity != null && _Dialogs.CanChange(Entity);
        }

        private void LoadFiles(ScratchWorkspace workspace)
        {
            string? none = ScratchText.NoFiles(workspace.Status);
            if (none != null)
            {
                Tree.Entries.Clear();
                Tree.EmptyText = none;
                return;
            }

            foreach (string path in new List<string>(Tree.Expanded)) Load(path);
        }

        private void Toggle(string path)
        {
            if (Tree.Expanded.Remove(path)) return;
            Tree.Expanded.Add(path);
            Load(path);
        }

        private void Load(string path)
        {
            if (!Tree.Entries.ContainsKey(path)) Tree.Loading.Add(path);
            string? directory = path.Length == 0 ? null : path;
            Task.Run(async () =>
            {
                List<WorkspaceTreeEntry>? entries = null;
                string? error = null;
                try
                {
                    entries = await Context.Client.ScratchWorkspaces.ListDirectoryAsync(EntityId, directory).ConfigureAwait(false);
                }
                catch (ArmadaApiException ex)
                {
                    error = ex.Message;
                }

                Context.Dispatcher.Post(() =>
                {
                    Tree.Loading.Remove(path);
                    if (entries != null)
                    {
                        Tree.Entries[path] = entries;
                        if (path.Length == 0) Tree.EmptyText = "No file here yet.";
                        return;
                    }

                    if (path.Length == 0) Tree.EmptyText = error ?? "The files could not be read.";
                    else
                    {
                        Tree.Expanded.Remove(path);
                        ScreenOps.Toast(Context, NotificationSeverityEnum.Warning, error ?? "The files could not be read.");
                    }
                });
            });
        }

        #endregion
    }
}
