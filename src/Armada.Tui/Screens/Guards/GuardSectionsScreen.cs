namespace Armada.Tui.Screens.Guards
{
    using System;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Admin;

    /// <summary>
    /// Settings, Guards: the limits in force, what they stopped, what is frozen, and the budgets. UI-thread only.
    /// </summary>
    public class GuardSectionsScreen : HubScreen
    {
        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Matched route.</param>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public GuardSectionsScreen(RouteMatch route, TuiContext context)
            : base(route, context ?? throw new ArgumentNullException(nameof(context)), RouteTable.GuardSections, (m, section) => Section(m, section.Key, context))
        {
        }

        #endregion

        #region Private-Methods

        private static ScreenBase Section(RouteMatch route, string key, TuiContext context)
        {
            switch (key)
            {
                case "trips": return new GuardTripsScreen(route, context);
                case "freezes": return new FreezesScreen(route, context);
                case "budgets": return new BudgetsScreen(route, context);
                default: return new GuardsScreen(route, context);
            }
        }

        #endregion
    }
}
