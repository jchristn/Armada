namespace Armada.Tui.Routing
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Addresses 2.0.0 retired, with their successors, so an old link or a remembered last screen still opens. The only TUI
    /// file that holds the old names. Thread-safe (immutable).
    /// </summary>
    public static class RetiredAddresses
    {
        /// <summary>
        /// Retired paths, with the route that took their place.
        /// </summary>
        public static IReadOnlyDictionary<string, string> Paths { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["/personas"] = TabLinks.EmployeesPath,
            ["/personas/:name"] = "/employees/:name",
            ["/ask"] = TabLinks.ExecutivesPath,
            ["/ask/:conversationId"] = TabLinks.ExecutiveConversationPath + ":conversationId",
            ["/approvals"] = TabLinks.DecisionsPath,
            ["/planning"] = TabLinks.ExecutivesPath,
            ["/planning/:sessionId"] = TabLinks.ExecutiveConversationPath + ":sessionId",
            ["/signals"] = "/activity?source=events",
            ["/signals/:id"] = "/activity?source=events"
        };

        /// <summary>
        /// Retired hub tabs by path and tab, with the route that took their place.
        /// </summary>
        public static IReadOnlyDictionary<string, string> Tabs { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["/configuration?tab=personas"] = TabLinks.EmployeesPath,
            ["/server?tab=credentials"] = TabLinks.AccessPath,
            // The tabs Settings had before 2.0 are sections of five tabs (docs/DASHBOARD_NAVIGATION.md, "Settings moved").
            ["/server?tab=users"] = TabLinks.UsersPath,
            ["/server?tab=tenants"] = TabLinks.TenantsPath,
            ["/server?tab=vault"] = TabLinks.VaultPath,
            ["/server?tab=cli-permissions"] = TabLinks.CliPermissionsPath,
            ["/server?tab=auto-approve"] = TabLinks.AutoApprovePath,
            ["/server?tab=guards"] = TabLinks.FreezesPath,
            ["/server?tab=budgets"] = FeedbackLinks.BudgetsPath,
            ["/server?tab=chat"] = TabLinks.ChatPath,
            ["/server?tab=notifications"] = TabLinks.NotificationsPath,
            ["/server?tab=a2a"] = TabLinks.OutsideAgentsPath,
            ["/server?tab=storage"] = TabLinks.StoragePath,
            ["/dispatch?tab=planning"] = TabLinks.ExecutivesPath,
            ["/activity?source=signals"] = "/activity?source=events"
        };

        /// <summary>
        /// Retired hub tabs that opened one record named by a query parameter, with the path prefix the record now opens
        /// under. A link without the parameter falls back to <see cref="Tabs"/>.
        /// </summary>
        public static IReadOnlyDictionary<string, RetiredTabRecord> TabRecords { get; } = new Dictionary<string, RetiredTabRecord>(StringComparer.Ordinal)
        {
            ["/dispatch?tab=planning"] = new RetiredTabRecord("session", TabLinks.ExecutiveConversationPath)
        };
    }
}
