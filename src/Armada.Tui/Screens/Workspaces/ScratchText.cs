namespace Armada.Tui.Screens.Workspaces
{
    using System;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The words for scratch workspaces: whose one is, where it stands, and why it has no files. English catalog keys unless
    /// services are passed.
    /// </summary>
    public static class ScratchText
    {
        #region Public-Methods

        /// <summary>
        /// What a workspace is for.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>English text.</returns>
        public static string Kind(ScratchWorkspaceKindEnum kind)
        {
            switch (kind)
            {
                case ScratchWorkspaceKindEnum.Persistent: return "An employee's own";
                case ScratchWorkspaceKindEnum.Ephemeral: return "Removed when its mission ends";
                default: return "One mission's";
            }
        }

        /// <summary>
        /// Where a workspace stands.
        /// </summary>
        /// <param name="status">Status.</param>
        /// <returns>English text.</returns>
        public static string Status(ScratchWorkspaceStatusEnum status)
        {
            switch (status)
            {
                case ScratchWorkspaceStatusEnum.Pending: return "Not made yet";
                case ScratchWorkspaceStatusEnum.Cleaned: return "Cleaned up";
                default: return status.ToString();
            }
        }

        /// <summary>
        /// How serious a status is.
        /// </summary>
        /// <param name="status">Status.</param>
        /// <returns>Severity.</returns>
        public static StatusSeverityEnum Severity(ScratchWorkspaceStatusEnum status)
        {
            if (status == ScratchWorkspaceStatusEnum.Failed) return StatusSeverityEnum.Error;
            return status == ScratchWorkspaceStatusEnum.Ready ? StatusSeverityEnum.Success : StatusSeverityEnum.Info;
        }

        /// <summary>
        /// Why a workspace has no files to show, or null when it has a directory.
        /// </summary>
        /// <param name="status">Status.</param>
        /// <returns>English sentence.</returns>
        public static string? NoFiles(ScratchWorkspaceStatusEnum status)
        {
            switch (status)
            {
                case ScratchWorkspaceStatusEnum.Pending: return "The directory is made when its mission starts.";
                case ScratchWorkspaceStatusEnum.Cleaned: return "The directory was cleaned up. Its artifacts stay.";
                case ScratchWorkspaceStatusEnum.Failed: return "The directory could not be made. See Details.";
                default: return null;
            }
        }

        /// <summary>
        /// Whose a workspace is: the employee that keeps it, or the one that works in it.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <param name="workspace">Workspace.</param>
        /// <returns>Name or id.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Whose(TuiContext context, ScratchWorkspace workspace)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(workspace);
            return context.Names.Employee(workspace.EmployeeId) ?? workspace.EmployeeId ?? workspace.MissionId ?? "-";
        }

        /// <summary>
        /// Space used of the space allowed.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <param name="workspace">Workspace.</param>
        /// <returns>Translated text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Used(TuiContext context, ScratchWorkspace workspace)
        {
            ArgumentNullException.ThrowIfNull(context);
            ArgumentNullException.ThrowIfNull(workspace);
            return context.Loc.T("{{used}} of {{max}}", LocalizationArgs.Of("used", EntityUi.Bytes(workspace.BytesUsed), "max", EntityUi.Bytes(workspace.MaxBytes)));
        }

        #endregion
    }
}
