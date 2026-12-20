namespace Armada.Tui.Approvals
{
    using System;
    using System.Collections.Generic;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The suggested actions of a model alert: one that cannot be done is listed with its reason. Use on the UI loop thread.
    /// </summary>
    public static class ModelAlertActions
    {
        #region Public-Methods

        /// <summary>
        /// The rows of the menu. Building it applies nothing.
        /// </summary>
        /// <param name="loc">Localizer, or null for English.</param>
        /// <param name="alert">Alert.</param>
        /// <param name="apply">Called with the action a person chose.</param>
        /// <returns>Rows, in the server's order.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="alert"/> or <paramref name="apply"/> is null.</exception>
        public static List<ActionMenuItem> MenuItems(ITextLocalizer? loc, ModelAlert alert, Action<ModelAlertSuggestedAction> apply)
        {
            ArgumentNullException.ThrowIfNull(alert);
            ArgumentNullException.ThrowIfNull(apply);
            ITextLocalizer words = loc ?? new LocalizationService();
            List<ActionMenuItem> items = new List<ActionMenuItem>();
            foreach (ModelAlertSuggestedAction suggested in alert.SuggestedActions ?? new List<ModelAlertSuggestedAction>())
            {
                ModelAlertSuggestedAction chosen = suggested;
                string label = chosen.Label;
                if (chosen.Recommended) label += " (" + words.T("Recommended") + ")";
                if (!chosen.Available) label += " - " + (String.IsNullOrEmpty(chosen.UnavailableReason) ? words.T("unavailable") : chosen.UnavailableReason);
                ActionMenuItem row = new ActionMenuItem(label, () => apply(chosen));
                row.Key = chosen.Action.ToString();
                row.Enabled = chosen.Available;
                items.Add(row);
            }

            return items;
        }

        /// <summary>
        /// Show the menu and apply the chosen action.
        /// </summary>
        /// <param name="context">Services.</param>
        /// <param name="alert">Alert, or null.</param>
        /// <returns>True when the menu opened.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public static bool Show(TuiContext context, ModelAlert? alert)
        {
            ArgumentNullException.ThrowIfNull(context);
            if (alert == null) return false;
            ActionMenu.Show(context.Modals, "Suggested actions", MenuItems(context.Loc, alert, a => Apply(context, alert.Id, a)), context.Loc, context.Theme.Current);
            return true;
        }

        #endregion

        #region Private-Methods

        private static void Apply(TuiContext context, string alertId, ModelAlertSuggestedAction action)
        {
            if (!action.Available) return;
            ScreenOps.Run(context, () => action.Action == ModelAlertActionEnum.Ignore
                ? context.Client.ModelAlerts.IgnoreAsync(alertId, null)
                : context.Client.ModelAlerts.ApplyActionAsync(alertId, new ModelAlertApplyRequest { Action = action.Action }), result =>
            {
                string text = result?.Record?.Result ?? "";
                if (text.Length > 0) context.Notifications.Toast(NotificationSeverityEnum.Success, text);
                context.Status.RefreshInbox();
            }, "The action could not be applied");
        }

        #endregion
    }
}
