namespace Armada.Tui.Screens.Workspaces
{
    using System;
    using System.IO;
    using Armada.Client.Localization;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Modals;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Saves an artifact to a file and deletes one. Use on the UI loop thread.
    /// </summary>
    public class ArtifactDialogs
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
        public ArtifactDialogs(TuiContext context)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether the person may delete an artifact: whoever it belongs to, or an administrator.
        /// </summary>
        /// <param name="artifact">Artifact.</param>
        /// <returns>True when the server would allow it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="artifact"/> is null.</exception>
        public bool CanDelete(Artifact artifact)
        {
            ArgumentNullException.ThrowIfNull(artifact);
            return _Context.Session.IsTenantAdmin || _Context.Session.IsGlobalAdmin
                || (!String.IsNullOrEmpty(artifact.UserId) && String.Equals(artifact.UserId, ScopeRules.UserId(_Context.Session), StringComparison.Ordinal));
        }

        /// <summary>
        /// Ask where to save an artifact, and save it there.
        /// </summary>
        /// <param name="artifact">Artifact.</param>
        /// <returns>The question.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="artifact"/> is null.</exception>
        public FormModal Save(Artifact artifact)
        {
            ArgumentNullException.ThrowIfNull(artifact);
            return PathPrompt.AskSave(_Context, "Save the artifact", ArtifactWords.FileName(artifact.Name), path => ScreenOps.Run(_Context, async () =>
            {
                byte[] content = await _Context.Client.Artifacts.DownloadAsync(artifact.Id).ConfigureAwait(false);
                try
                {
                    return _Context.External.SaveFile(path, content);
                }
                catch (Exception ex) when (ex is UnauthorizedAccessException || ex is DirectoryNotFoundException)
                {
                    throw new IOException(ex.Message, ex);
                }
            }, saved => ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "Saved {{path}}", LocalizationArgs.Of("path", saved)), "The artifact could not be saved."));
        }

        /// <summary>
        /// Delete an artifact after a confirmation.
        /// </summary>
        /// <param name="artifact">Artifact.</param>
        /// <param name="deleted">Called after it is gone.</param>
        /// <returns>The confirmation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="artifact"/> is null.</exception>
        public ConfirmDialog Delete(Artifact artifact, Action deleted)
        {
            ArgumentNullException.ThrowIfNull(artifact);
            ConfirmDialog confirm = _Context.Confirm("Delete this artifact?", _Context.Loc.T("{{name}} is deleted for everyone, and work that was given it can no longer read it. This cannot be undone.", LocalizationArgs.Of("name", artifact.Name)), () =>
                ScreenOps.RunVoid(_Context, () => _Context.Client.Artifacts.DeleteAsync(artifact.Id), () =>
                {
                    ScreenOps.Toast(_Context, NotificationSeverityEnum.Success, "The artifact is deleted.");
                    deleted?.Invoke();
                }, "The artifact could not be deleted."), "Delete");
            confirm.Destructive = true;
            return confirm;
        }

        #endregion
    }
}
