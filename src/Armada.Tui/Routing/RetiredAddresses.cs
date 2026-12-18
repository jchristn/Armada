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
            ["/approvals"] = TabLinks.DecisionsPath
        };

        /// <summary>
        /// Retired hub tabs by path and tab, with the route that took their place.
        /// </summary>
        public static IReadOnlyDictionary<string, string> Tabs { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["/configuration?tab=personas"] = TabLinks.EmployeesPath,
            ["/server?tab=credentials"] = TabLinks.AccessPath
        };
    }
}
