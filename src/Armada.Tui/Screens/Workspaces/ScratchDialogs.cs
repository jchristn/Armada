namespace Armada.Tui.Screens.Workspaces
{
    using System;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Cleans a scratch workspace, changes one of its files and searches them. Use on the UI loop thread.
    /// </summary>
    public class ScratchDialogs
    {
        #region Private-Members

        private readonly TuiContext _Context;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public ScratchDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether the person may change a workspace: whoever it belongs to, or an administrator.
        /// </summary>
        /// <param name="workspace">Workspace.</param>
        /// <returns>True when the server would allow it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="workspace"/> is null.</exception>
        public bool CanChange(ScratchWorkspace workspace)
        {
            ArgumentNullException.ThrowIfNull(workspace);
            if (workspace.Status == ScratchWorkspaceStatusEnum.Cleaned) return false;
            return _Context.Session.IsTenantAdmin || _Context.Session.IsGlobalAdmin
                || (!String.IsNullOrEmpty(workspace.UserId) && String.Equals(workspace.UserId, ScopeRules.UserId(_Context.Session), StringComparison.Ordinal));
        }

        /// <summary>
        /// Delete the directory of a workspace after a confirmation.
        /// </summary>
        /// <param name="workspace">Workspace.</param>
        /// <param name="cleaned">Called after it is cleaned.</param>
        /// <returns>The confirmation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="workspace"/> is null.</exception>
        public ConfirmDialog Clean(ScratchWorkspace workspace, Action? cleaned = null)
        {
            ArgumentNullException.ThrowIfNull(workspace);
            string text = _Context.Loc.T("Its files are deleted and cannot be brought back. Artifacts stay.");
            if (workspace.Kind == ScratchWorkspaceKindEnum.Persistent) text += "\n" + _Context.Loc.T("{{name}} keeps its work here between missions and starts again with an empty directory.", LocalizationArgs.Of("name", ScratchText.Whose(_Context, workspace)));
            ConfirmDialog confirm = _Context.Confirm("Clean this workspace now?", text, () =>
                ScreenOps.Run(_Context, () => _Context.Client.ScratchWorkspaces.CleanAsync(workspace.Id), _ =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "The workspace is cleaned up.");
                    cleaned?.Invoke();
                }, "The workspace could not be cleaned."), "Clean Up");
            confirm.Destructive = true;
            return confirm;
        }

        /// <summary>
        /// Read a file of a workspace.
        /// </summary>
        /// <param name="workspaceId">Workspace id.</param>
        /// <param name="path">File.</param>
        /// <param name="read">Called with the file.</param>
        public void Read(string workspaceId, string path, Action<WorkspaceFileResponse> read)
        {
            ArgumentNullException.ThrowIfNull(read);
            ScreenOps.Run(_Context, () => _Context.Client.ScratchWorkspaces.GetFileAsync(workspaceId, path), file => { if (file != null) read(file); }, "The file could not be read.");
        }

        /// <summary>
        /// Show a file.
        /// </summary>
        /// <param name="workspaceId">Workspace id.</param>
        /// <param name="path">File.</param>
        public void Show(string workspaceId, string path)
        {
            Read(workspaceId, path, file =>
            {
                if (file.IsBinary)
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Info, "A terminal cannot show {{name}}: it is not a text file.", LocalizationArgs.Of("name", file.Name));
                    return;
                }

                string text = ArtifactWords.Printable(file.Content);
                if (text.Length == 0) text = _Context.Loc.T("This file is empty.");
                string title = file.Path + (file.PreviewTruncated ? " (" + _Context.Loc.T("the beginning only") + ")" : "");
                string ending = System.IO.Path.GetExtension(file.Name).ToLowerInvariant();
                ArmadaWidget viewer = ending == ".md" || ending == ".markdown" ? new MarkdownView(text) : new JsonOrTextViewer(text);
                ScreenOps.ShowViewer(_Context, title, viewer, file.Content, "Content");
            });
        }

        /// <summary>
        /// Change a text file. A change somebody else made meanwhile is never overwritten.
        /// </summary>
        /// <param name="workspaceId">Workspace id.</param>
        /// <param name="path">File.</param>
        /// <param name="saved">Called after the change.</param>
        public void Edit(string workspaceId, string path, Action? saved = null)
        {
            Read(workspaceId, path, file =>
            {
                if (!file.IsEditable || file.IsBinary || file.PreviewTruncated)
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Info, "{{name}} cannot be changed here: it is not text, or it is too large.", LocalizationArgs.Of("name", file.Name));
                    return;
                }

                FormView form = new FormView();
                MultilineField content = form.AddField("Content", new MultilineField(file.Content) { Dispatcher = _Context.Dispatcher }, "Ctrl+E opens your editor.", 12);
                content.ExternalEditor = text => _Context.External.EditTextAsync(text, System.IO.Path.GetExtension(file.Name));
                form.MarkClean();
                form.Scope.FocusFirst();
                FormModal modal = new FormModal(file.Path, form, _Context) { ContentWidth = 120 };
                modal.SubmitAsync = async () =>
                {
                    await _Context.Client.ScratchWorkspaces.SaveFileAsync(workspaceId, new WorkspaceSaveRequest { Path = file.Path, Content = content.Value, ExpectedHash = String.IsNullOrEmpty(file.ContentHash) ? null : file.ContentHash }).ConfigureAwait(false);
                    return null;
                };
                _Context.Modals.Show(modal, result =>
                {
                    if (!(result is bool ok) || !ok) return;
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "Saved {{path}}", LocalizationArgs.Of("path", file.Path));
                    saved?.Invoke();
                });
            });
        }

        /// <summary>
        /// Ask for a text, and list the lines of the files that hold it; Enter opens the file.
        /// </summary>
        /// <param name="workspaceId">Workspace id.</param>
        /// <returns>The question.</returns>
        public FormModal Search(string workspaceId)
        {
            FormView form = new FormView();
            InputField text = form.AddField("Text to find", new InputField());
            FormModal modal = new FormModal("Search the files", form, _Context, "Search") { SubmitOnEnter = true };
            modal.Submit = () => String.IsNullOrWhiteSpace(text.Value) ? "Enter a text." : null;
            _Context.Modals.Show(modal, result =>
            {
                if (!(result is bool ok) || !ok) return;
                ScreenOps.Run(_Context, () => _Context.Client.ScratchWorkspaces.SearchAsync(workspaceId, text.Value.Trim()), found =>
                {
                    if (found == null || found.Matches.Count == 0)
                    {
                        ScreenOps.Toast(_Context, NotificationSeverityEnum.Info, "No file holds that text.");
                        return;
                    }

                    PickerModal<WorkspaceSearchMatch> picker = new PickerModal<WorkspaceSearchMatch>("Matches", found.Matches.Select(m => new SelectOption<WorkspaceSearchMatch>(m, m.Path + ":" + m.LineNumber, ArtifactWords.Printable(m.Preview).Trim())), _Context.Loc, _Context.Theme.Current);
                    _Context.Modals.Show(picker, chosen => { if (chosen is SelectOption<WorkspaceSearchMatch> match) Show(workspaceId, match.Value.Path); });
                }, "The files could not be searched.");
            });
            return modal;
        }

        #endregion
    }
}
