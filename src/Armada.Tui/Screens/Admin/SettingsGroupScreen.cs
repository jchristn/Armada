namespace Armada.Tui.Screens.Admin
{
    using System;
    using Armada.Tui.Routing;

    /// <summary>
    /// A Settings tab that holds sections (Access, Security, Integrations, Diagnostics), as in the dashboard: a section strip
    /// over the screens it holds, chosen by the <c>part</c> query parameter.
    /// </summary>
    public class SettingsGroupScreen : HubScreen
    {
        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="route">Route match.</param>
        /// <param name="context">TUI context.</param>
        /// <param name="sections">The sections of the tab.</param>
        /// <param name="screens">Builds the screen of each section.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/>, <paramref name="sections"/> or <paramref name="screens"/> is null.</exception>
        public SettingsGroupScreen(RouteMatch route, TuiContext context, HubDefinition sections, ScreenFactory screens)
            : base(
                route,
                context ?? throw new ArgumentNullException(nameof(context)),
                sections ?? throw new ArgumentNullException(nameof(sections)),
                Builder(screens ?? throw new ArgumentNullException(nameof(screens)), context))
        {
        }

        private static Func<RouteMatch, HubTab, ScreenBase> Builder(ScreenFactory screens, TuiContext context)
        {
            return (match, section) => screens.CreateTab(match, section, context);
        }
    }
}
