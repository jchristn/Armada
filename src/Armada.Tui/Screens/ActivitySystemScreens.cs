namespace Armada.Tui.Screens
{
    using System;
    using Armada.Tui.Screens.Activity;
    using Armada.Tui.Screens.Admin;
    using Armada.Tui.Screens.Feedback;
    using Armada.Tui.Screens.Guards;

    /// <summary>
    /// Registers the ACTIVITY and SYSTEM screens (TUI_APP_PLAN.md workstream W7, plus Jobs) with the screen factory.
    /// </summary>
    public static class ActivitySystemScreens
    {
        #region Public-Methods

        /// <summary>
        /// Register every Activity and System screen builder.
        /// </summary>
        /// <param name="screens">Screen factory.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="screens"/> is null.</exception>
        public static void Register(ScreenFactory screens)
        {
            if (screens == null) throw new ArgumentNullException(nameof(screens));
            screens.Register("ActivityScreen", (m, c) => new ActivityScreen(m, c));
            screens.Register("RequestHistoryScreen", (m, c) => new RequestHistoryScreen(m, c));
            screens.Register("EventsScreen", (m, c) => new EventsScreen(m, c));
            screens.Register("EventScreen", (m, c) => new EventScreen(m, c));
            screens.Register("UsageLimitsScreen", (m, c) => new UsageLimitsScreen(m, c));
            screens.Register("TokenUsageScreen", (m, c) => new TokenUsageScreen(m, c));
            screens.Register("ApiExplorerScreen", (m, c) => new ApiExplorerScreen(m, c));
            screens.Register("ServerSettingsScreen", (m, c) => new ServerSettingsScreen(m, c));
            screens.Register("StorageScreen", (m, c) => new StorageScreen(m, c));
            screens.Register("DiagnosticsScreen", (m, c) => new DiagnosticsScreen(m, c));
            screens.Register("WhatChangedScreen", (m, c) => new WhatChangedScreen(m, c));
            screens.Register("TenantsScreen", (m, c) => new TenantsScreen(m, c));
            screens.Register("UsersScreen", (m, c) => new UsersScreen(m, c));
            screens.Register("AccessScreen", (m, c) => new AccessScreen(m, c));
            screens.Register("FreezesScreen", (m, c) => new FreezesScreen(m, c));
            screens.Register("AgentActsScreen", (m, c) => new AgentActsScreen(m, c));
            screens.Register("LineagesScreen", (m, c) => new LineagesScreen(m, c));
            screens.Register("LineageScreen", (m, c) => new LineageScreen(m, c));
            screens.Register("AgentTasksScreen", (m, c) => new AgentTasksScreen(m, c));
            screens.Register("AgentTaskScreen", (m, c) => new AgentTaskScreen(m, c));
            screens.Register("VaultScreen", (m, c) => new VaultScreen(m, c));
            screens.Register("A2AScreen", (m, c) => new A2AScreen(m, c));
            screens.Register("CliPermissionRequestsScreen", (m, c) => new CliPermissionRequestsScreen(m, c));
            screens.Register("CliPermissionRulesScreen", (m, c) => new CliPermissionRulesScreen(m, c));
            screens.Register("CliPermissionsScreen", (m, c) => new CliPermissionsScreen(m, c));
            screens.Register("NotificationsScreen", (m, c) => new NotificationsScreen(m, c));
            screens.Register("FeedbackScreen", (m, c) => new FeedbackScreen(m, c));
            screens.Register("FindingsScreen", (m, c) => new FindingsScreen(m, c));
            screens.Register("FindingScreen", (m, c) => new FindingScreen(m, c));
            screens.Register("DisputesScreen", (m, c) => new DisputesScreen(m, c));
            screens.Register("EscalationsScreen", (m, c) => new EscalationsScreen(m, c));
            screens.Register("EscalationScreen", (m, c) => new EscalationScreen(m, c));
            screens.Register("ConsultsScreen", (m, c) => new ConsultsScreen(m, c));
            screens.Register("ConsultScreen", (m, c) => new ConsultScreen(m, c));
            screens.Register("MessageThreadsScreen", (m, c) => new MessageThreadsScreen(m, c));
            screens.Register("MessageThreadScreen", (m, c) => new MessageThreadScreen(m, c));
            screens.Register("GuardSectionsScreen", (m, c) => new GuardSectionsScreen(m, c));
            screens.Register("GuardsScreen", (m, c) => new GuardsScreen(m, c));
            screens.Register("GuardTripsScreen", (m, c) => new GuardTripsScreen(m, c));
            screens.Register("BudgetsScreen", (m, c) => new BudgetsScreen(m, c));
            screens.Register("SetupWizard", (m, c) => new SetupWizardScreen(m, c));
        }

        #endregion
    }
}
