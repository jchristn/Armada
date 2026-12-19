namespace Armada.Tui.Screens.Publishing
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The columns of a list of grants, in the Vault and on the page of an employee.
    /// </summary>
    internal static class SecretGrantColumns
    {
        #region Internal-Methods

        internal static void AddTo(ArmadaGrid<SecretGrant> grid, TuiContext context, PublishingNames names, bool withGrantee)
        {
            grid.AddColumn(new GridColumn<SecretGrant>("secret", "Secret", g => g.SecretName ?? g.SecretId) { Weight = 2, MinWidth = 14, Primary = true, Style = (g, t) => t.Link });
            if (withGrantee) grid.AddColumn(new GridColumn<SecretGrant>("grantee", "Who receives it", g => SecretText.Grantee(context.Loc, g)) { Weight = 2, MinWidth = 14 });
            grid.AddColumn(new GridColumn<SecretGrant>("where", "Where", g => SecretText.Scopes(context.Loc, g.Scopes, names.Vessels, names.Registries)) { Weight = 3, MinWidth = 14 });
            grid.AddColumn(new GridColumn<SecretGrant>("how", "How a run gets it", g => context.Loc.T(SecretText.Delivery(g.DeliveryMode))) { Weight = 2, MinWidth = 12, DefaultVisible = false });
            grid.AddColumn(new GridColumn<SecretGrant>("state", "State", g => context.Loc.T(SecretText.State(g.State))) { Width = 14, Style = (g, t) => g.State == SecretGrantStateEnum.Active ? t.Success : t.Muted });
            grid.AddColumn(new GridColumn<SecretGrant>("ends", "Expires", g => g.State != SecretGrantStateEnum.Active || !g.ExpiresUtc.HasValue ? "-" : SecretText.Until(context.Loc, g.ExpiresUtc.Value, context.Clock.UtcNow)) { Width = 11 });
            grid.AddColumn(new GridColumn<SecretGrant>("used", "Last used", g => g.LastUsedUtc.HasValue ? ScreenOps.Relative(context, g.LastUsedUtc) : context.Loc.T("Never")) { Width = 10, Style = (g, t) => t.Muted });
        }

        #endregion
    }
}
