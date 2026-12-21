namespace Armada.Tui.Routing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// The sidebar navigation, mirroring the dashboard's <c>lib/navModel.ts</c> exactly (Dashboard, Executives, Needs You,
    /// then the grouped sections AGENTS, WORK, INSIGHTS and SETUP with the same labels and matchers). Thread-safe (immutable).
    /// </summary>
    public static class NavCatalog
    {
        #region Public-Members

        /// <summary>
        /// The Dashboard item.
        /// </summary>
        public static NavItem Dashboard { get; } = new NavItem("/", "Dashboard", "Overview of captains, missions, and voyages", "#", "h");

        /// <summary>
        /// The Executives item (top level, never nested).
        /// </summary>
        public static NavItem Executives { get; } = new NavItem(TabLinks.ExecutivesPath, "Executives", "Ask about fleet state in plain language and drive work from the conversation", "?", "a");

        /// <summary>
        /// The Needs You item (top level, directly under Executives, with the attention badge).
        /// </summary>
        public static NavItem NeedsYou { get; } = new NavItem("/inbox", "Needs You", "Reviews, failures, and stalls awaiting your attention", "!", "i");

        /// <summary>
        /// The grouped sections. Never null.
        /// </summary>
        public static IReadOnlyList<NavSection> Sections { get; } = BuildSections();

        /// <summary>
        /// Destinations that became hub tabs (Jobs, Black Box, Storage, CLI Tool Permissions), mirroring the dashboard's
        /// <c>navShortcuts</c>: not in the sidebar, but kept as Go commands (with their old g-letter keys) pointing at the
        /// new tab locations. Never null.
        /// </summary>
        public static IReadOnlyList<NavShortcut> Shortcuts { get; } = BuildShortcuts();

        #endregion

        #region Public-Methods

        /// <summary>
        /// Every destination in sidebar order (Dashboard, Executives, Needs You, then section items).
        /// </summary>
        /// <returns>Items.</returns>
        public static IReadOnlyList<NavItem> AllItems()
        {
            List<NavItem> items = new List<NavItem> { Dashboard, Executives, NeedsYou };
            foreach (NavSection section in Sections) items.AddRange(section.Items);
            return items;
        }

        /// <summary>
        /// The item that owns a path: an exact item match first, then the item whose section matches and whose target
        /// prefixes the path, then the section's first item.
        /// </summary>
        /// <param name="path">Path without the query.</param>
        /// <returns>The item, or null.</returns>
        public static NavItem? ItemForPath(string? path)
        {
            if (String.IsNullOrEmpty(path)) return null;
            if (path == "/") return Dashboard;
            if (path!.StartsWith("/executives", StringComparison.OrdinalIgnoreCase) || path.StartsWith("/conversations", StringComparison.OrdinalIgnoreCase)) return Executives;
            if (path.Equals("/inbox", StringComparison.OrdinalIgnoreCase) || path.StartsWith("/inbox/", StringComparison.OrdinalIgnoreCase)) return NeedsYou;
            foreach (NavSection section in Sections)
            {
                NavItem? exact = section.Items.FirstOrDefault(i => path.Equals(i.To, StringComparison.OrdinalIgnoreCase) || path.StartsWith(i.To + "/", StringComparison.OrdinalIgnoreCase));
                if (exact != null) return exact;
            }

            foreach (NavSection section in Sections)
            {
                if (section.Matches(path)) return section.Items.FirstOrDefault(i => SectionOwns(i, path)) ?? section.Items.FirstOrDefault();
            }

            return null;
        }

        #endregion

        #region Private-Methods

        private static bool SectionOwns(NavItem item, string path)
        {
            if (item.To == "/missions") return path.StartsWith("/voyages") || path.StartsWith("/merge-queue") || path.StartsWith("/blackbox") || path.StartsWith("/artifacts") || path.StartsWith("/findings") || path.StartsWith("/disputes") || path.StartsWith("/escalations") || path.StartsWith("/consults") || path.StartsWith("/message-threads");
            if (item.To == "/organization") return path.StartsWith("/employees") || path.StartsWith("/peers") || path.StartsWith("/standing-orders") || path.StartsWith("/wakes") || path.StartsWith("/triggers") || path.StartsWith("/reports");
            if (item.To == "/vessels") return path.StartsWith("/fleets") || path.StartsWith("/workspace");
            if (item.To == "/captains") return path.StartsWith("/docks");
            if (item.To == "/dispatch") return path.StartsWith("/backlog") || path.StartsWith("/objectives") || path.StartsWith("/planning") || path.StartsWith("/plans");
            if (item.To == "/activity") return path.StartsWith("/history") || path.StartsWith("/requests") || path.StartsWith("/events") || path.StartsWith("/jobs") || path.StartsWith("/lineages") || path.StartsWith("/agent-tasks");
            if (item.To == "/delivery") return path.StartsWith("/checks") || path.StartsWith("/environments") || path.StartsWith("/deployments") || path.StartsWith("/releases") || path.StartsWith("/registries") || path.StartsWith("/incidents") || path.StartsWith("/runbooks");
            if (item.To == "/server") return path.StartsWith("/doctor") || path.StartsWith("/settings") || path.StartsWith("/admin") || path.StartsWith("/storage") || path.StartsWith("/vault") || path.StartsWith("/chat") || path.StartsWith("/cli-permissions");
            return false;
        }

        private static IReadOnlyList<NavSection> BuildSections()
        {
            List<NavSection> sections = new List<NavSection>();
            sections.Add(new NavSection("agents", "AGENTS",
                new[]
                {
                    "/organization", "/employees", "/employee-templates", "/peers", "/standing-orders", "/wakes", "/triggers", "/reports",
                    "/captains", "/evaluations", "/docks", "/logins", "/model-profiles", "/battery",
                },
                new[]
                {
                    new NavItem("/organization", "Organization", "Who reports to whom, and the employees that do the work, as tabs", "O", "r"),
                    new NavItem("/captains", "Captains", "AI coding agents that execute missions", "C", "c"),
                }));
            sections.Add(new NavSection("work", "WORK",
                new[]
                {
                    "/dispatch", "/planning", "/backlog", "/objectives", "/plans", "/fleet-actions", "/missions", "/voyages", "/merge-queue", "/blackbox", "/artifacts",
                    "/findings", "/disputes", "/escalations", "/consults", "/message-threads", "/delivery", "/checks", "/environments", "/deployments", "/releases",
                    "/registries", "/incidents", "/runbooks", "/vessels", "/fleets", "/workspace",
                },
                new[]
                {
                    new NavItem("/dispatch", "Dispatch", "Send work to vessels, and capture and order backlog on the Backlog tab", ">"),
                    new NavItem("/missions", "Missions", "Work units, plus Voyages, the full Merge Queue, Feedback, and the Black Box of failures as tabs", "M", "m"),
                    new NavItem("/fleet-actions", "Fleet Actions", "Run a command or mission across many vessels and watch each run", "F", "f"),
                    new NavItem("/delivery", "Delivery", "Deployments, Environments, Releases, Registries, Incidents, Checks, and Runbooks as tabs", "D", "d"),
                    new NavItem("/vessels", "Vessels", "Repositories grouped by fleet, plus the vessel workspace, on one surface", "V", "v"),
                }));
            sections.Add(new NavSection("insights", "INSIGHTS",
                new[] { "/insights", "/activity", "/history", "/requests", "/events", "/jobs", "/lineages", "/agent-tasks" },
                new[]
                {
                    new NavItem("/insights", "Insights", "How your organization does, and what it takes from you.", "%", "n"),
                    new NavItem("/activity", "Activity", "One log across requests, events, history, usage, what employees did on their own, their tasks, and lineages.", "~", "y"),
                }));
            sections.Add(new NavSection("setup", "SETUP",
                new[]
                {
                    "/configuration", "/workflow-profiles", "/project-profiles", "/skills", "/pipelines", "/prompt-templates", "/playbooks", "/tool-servers",
                    "/storage", "/server", "/doctor", "/settings", "/admin", "/api-explorer", "/cli-permissions", "/chat",
                },
                new[]
                {
                    new NavItem("/configuration", "Configuration", "Workflow Profiles, Project Profiles, Skills, Pipelines, Prompts, Playbooks, Endpoints, Harbors, Memory, and Tool Servers as tabs", "=", "o"),
                    new NavItem("/server", "Settings", "Server, Access (tokens, Users, Tenants), Security (Vault, CLI Tool Permissions, Auto-approve, Guards), Integrations (Chat, Notifications, Outside Agents) and Diagnostics (checks, Storage) as tabs", "S", "s"),
                    new NavItem("/api-explorer", "API Explorer", "Browse the live OpenAPI document, execute requests, and inspect responses", "A", "x"),
                }));
            return sections.AsReadOnly();
        }

        private static IReadOnlyList<NavShortcut> BuildShortcuts()
        {
            return new List<NavShortcut>
            {
                new NavShortcut("blackbox", "WORK", new NavItem(TabLinks.BlackBoxPath, "Black Box", "Failure records for missions and voyages: where, how and why each failed, and how to recover", "B", "b")),
                new NavShortcut("storage", "SETUP", new NavItem(TabLinks.StoragePath, "Storage", "Inspect managed files, database allocation, host capacity and record counts", "S")),
                new NavShortcut("clipermissions", "SETUP", new NavItem(TabLinks.CliPermissionsPath, "CLI Tool Permissions", "Approve CLI tool requests from captains and manage allow and deny rules", "K", "k")),
            }.AsReadOnly();
        }

        #endregion
    }
}
