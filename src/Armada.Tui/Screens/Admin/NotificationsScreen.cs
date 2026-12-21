namespace Armada.Tui.Screens.Admin
{
    using System;
    using Armada.Tui.Routing;

    /// <summary>
    /// Settings, Notifications (<c>/server?tab=integrations&amp;part=notifications</c>): what reaches the person (<c>section=mine</c>, the
    /// default), and for administrators the addresses Armada posts to (<c>section=endpoints</c>) and what it posted
    /// (<c>section=deliveries</c>). Not thread-safe.
    /// </summary>
    public class NotificationsScreen : HubScreen
    {
        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route of the Settings hub.</param>
        /// <param name="context">Context.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public NotificationsScreen(RouteMatch route, TuiContext context)
            : base(route, context ?? throw new ArgumentNullException(nameof(context)), RouteTable.NotificationSections, (m, section) => Section(m, section, context))
        {
        }

        #endregion

        #region Private-Methods

        private static ScreenBase Section(RouteMatch route, HubTab section, TuiContext context)
        {
            switch (section.Key)
            {
                case "endpoints": return new NotificationEndpointsScreen(route, context);
                case "deliveries": return new NotificationDeliveriesScreen(route, context);
                default: return new DeliveryPreferencesScreen(route, context);
            }
        }

        #endregion
    }
}
