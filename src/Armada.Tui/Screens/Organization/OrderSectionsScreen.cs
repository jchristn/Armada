namespace Armada.Tui.Screens.Organization
{
    using System;
    using Armada.Tui.Routing;

    /// <summary>
    /// Organization, Standing Orders tab: the orders, and beside them the wakes (<c>view=wakes</c>) and the triggers
    /// (<c>view=triggers</c>, the address the dashboard uses). Not thread-safe.
    /// </summary>
    public class OrderSectionsScreen : HubScreen
    {
        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="context">Services.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public OrderSectionsScreen(RouteMatch route, TuiContext context)
            : base(route, context ?? throw new ArgumentNullException(nameof(context)), RouteTable.OrderSections, (m, section) => Section(m, section, context))
        {
        }

        #endregion

        #region Private-Methods

        private static ScreenBase Section(RouteMatch route, HubTab section, TuiContext context)
        {
            if (section.Key == "wakes") return new WakesScreen(route, context);
            if (section.Key == "triggers") return new TriggersScreen(route, context);
            return new StandingOrdersScreen(route, context);
        }

        #endregion
    }
}
