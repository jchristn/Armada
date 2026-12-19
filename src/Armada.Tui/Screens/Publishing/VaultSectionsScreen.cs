namespace Armada.Tui.Screens.Publishing
{
    using System;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Admin;

    /// <summary>
    /// Settings, Vault: the secrets, who may use them, and which run received one.
    /// </summary>
    public class VaultSectionsScreen : HubScreen
    {
        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route match.</param>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public VaultSectionsScreen(RouteMatch route, TuiContext context)
            : base(route, context ?? throw new ArgumentNullException(nameof(context)), RouteTable.VaultSections, (m, section) => Section(m, section, context))
        {
        }

        #endregion

        #region Private-Methods

        private static ScreenBase Section(RouteMatch route, HubTab section, TuiContext context)
        {
            if (section.Key == "grants") return new SecretGrantsScreen(route, context);
            if (section.Key == "uses") return new SecretUsesScreen(route, context);
            return new VaultScreen(route, context);
        }

        #endregion
    }
}
