namespace Armada.Tui.Screens.Feedback
{
    using System;
    using Armada.Tui.Routing;
    using Armada.Tui.Screens.Admin;

    /// <summary>
    /// Missions, Feedback: findings, disputes, escalations, consults and messages, one section each. UI-thread only.
    /// </summary>
    public class FeedbackScreen : HubScreen
    {
        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Matched route.</param>
        /// <param name="context">TUI context.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public FeedbackScreen(RouteMatch route, TuiContext context)
            : base(route, context ?? throw new ArgumentNullException(nameof(context)), RouteTable.FeedbackSections, (m, section) => Section(m, section.Key, context))
        {
        }

        #endregion

        #region Private-Methods

        private static ScreenBase Section(RouteMatch route, string key, TuiContext context)
        {
            switch (key)
            {
                case "disputes": return new DisputesScreen(route, context);
                case "escalations": return new EscalationsScreen(route, context);
                case "consults": return new ConsultsScreen(route, context);
                case "messages": return new MessageThreadsScreen(route, context);
                default: return new FindingsScreen(route, context);
            }
        }

        #endregion
    }
}
