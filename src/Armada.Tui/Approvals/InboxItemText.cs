namespace Armada.Tui.Approvals
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Models;
    using Armada.Tui.Services;

    /// <summary>
    /// The words of an item in Needs You. Thread-safe (stateless).
    /// </summary>
    public static class InboxItemText
    {
        #region Public-Methods

        /// <summary>
        /// Title for an item: the server's, except deployment approvals, which are composed from typed fields so the environment
        /// comes before the deployment title in the user's locale.
        /// </summary>
        /// <param name="loc">Localizer, or null for English.</param>
        /// <param name="item">Item.</param>
        /// <returns>Title.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="item"/> is null.</exception>
        public static string Title(ITextLocalizer? loc, InboxItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            return item.Kind == InboxItemKinds.DeploymentApproval ? DeploymentApprovalText.ForInbox(loc, item) : ServerWords.Title(loc, item);
        }

        /// <summary>
        /// Detail for an item: the server's, with the latest applied action for a model alert.
        /// </summary>
        /// <param name="loc">Localizer, or null for English.</param>
        /// <param name="item">Item.</param>
        /// <returns>Detail.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="item"/> is null.</exception>
        public static string Detail(ITextLocalizer? loc, InboxItem item)
        {
            ArgumentNullException.ThrowIfNull(item);
            ModelAlertActionRecord? last = item.Kind == InboxItemKinds.ModelAlert ? item.ModelAlert?.Actions?.LastOrDefault() : null;
            string detail = ServerWords.Detail(loc, item);
            if (last == null || String.IsNullOrEmpty(last.Result)) return detail;
            Dictionary<string, object?> args = LocalizationArgs.Of("result", last.Result);
            string text = (loc ?? new LocalizationService()).T("Last action: {{result}}", args);
            return String.IsNullOrEmpty(detail) ? text : detail + " | " + text;
        }

        #endregion
    }
}
