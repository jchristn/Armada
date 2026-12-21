namespace Armada.Tui.Routing
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Links to destinations that became hub tabs in the v1.2.0 navigation consolidation, mirroring the dashboard's
    /// <c>components/LegacyNavRedirects.tsx</c>: Jobs is an Activity tab, the Black Box a Missions tab, and Storage and
    /// CLI Tool Permissions are Settings tabs. The old paths (<c>/jobs</c>, <c>/blackbox</c>, <c>/storage</c>,
    /// <c>/cli-permissions</c>) still redirect here; <c>/planning</c> opens the executives and <c>/planning/:id</c> the
    /// conversation the session became (<see cref="RetiredAddresses"/>). Thread-safe (stateless).
    /// </summary>
    public static class TabLinks
    {
        #region Public-Members

        /// <summary>
        /// Settings, Vault, Who uses them.
        /// </summary>
        public const string SecretGrantsPath = "/server?tab=security&part=vault&section=grants";

        /// <summary>
        /// Delivery, Registries.
        /// </summary>
        public const string RegistriesPath = "/delivery?tab=registries";

        /// <summary>
        /// The artifacts.
        /// </summary>
        public const string ArtifactsPath = "/artifacts";

        /// <summary>
        /// The tool servers.
        /// </summary>
        public const string ToolServersPath = "/configuration?tab=tool-servers";

        /// <summary>
        /// The scratch workspaces, beside the vessels of the Workspace tab.
        /// </summary>
        public const string ScratchWorkspacesPath = "/vessels?tab=workspace&section=scratch";

        /// <summary>
        /// The standing orders.
        /// </summary>
        public const string StandingOrdersPath = "/organization?tab=orders";

        /// <summary>
        /// The wakes.
        /// </summary>
        public const string WakesPath = "/organization?tab=orders&view=wakes";

        /// <summary>
        /// The triggers.
        /// </summary>
        public const string TriggersPath = "/organization?tab=orders&view=triggers";

        /// <summary>
        /// The reports and briefs.
        /// </summary>
        public const string ReportsPath = "/organization?tab=reports";

        /// <summary>
        /// What reaches a person, and the addresses Armada posts to.
        /// </summary>
        public const string NotificationsPath = "/server?tab=integrations&part=notifications";

        /// <summary>
        /// The peers of the organization.
        /// </summary>
        public const string PeersPath = "/organization?tab=peers";

        /// <summary>
        /// The tasks employees were given.
        /// </summary>
        public const string AgentTasksPath = "/activity?source=tasks";

        /// <summary>
        /// The secrets the Admiral keeps.
        /// </summary>
        public const string VaultPath = "/server?tab=security&part=vault";

        /// <summary>
        /// The Employees tab of Organization.
        /// </summary>
        public const string EmployeesPath = "/organization?tab=employees";

        /// <summary>
        /// Executives: the conversations with the executive opened last.
        /// </summary>
        public const string ExecutivesPath = "/executives";

        /// <summary>
        /// The address of a conversation, without its id.
        /// </summary>
        public const string ExecutiveConversationPath = "/conversations/";

        /// <summary>
        /// Needs You, filtered to the items that need a decision.
        /// </summary>
        public const string DecisionsPath = "/inbox?tier=decision";

        /// <summary>
        /// Settings, Access tab.
        /// </summary>
        public const string AccessPath = "/server?tab=access";

        /// <summary>
        /// Settings, Freezes tab.
        /// </summary>
        public const string FreezesPath = "/server?tab=security&part=guards";

        /// <summary>
        /// Activity, Lineages tab.
        /// </summary>
        public const string LineagesPath = "/activity?source=lineages";

        /// <summary>
        /// Activity, Jobs tab.
        /// </summary>
        public const string JobsPath = "/activity?source=jobs";

        /// <summary>
        /// Missions, Black Box tab.
        /// </summary>
        public const string BlackBoxPath = "/missions?tab=blackbox";

        /// <summary>
        /// Query parameter of the dashboard Black Box tab's own sections (the Missions hub owns <c>tab</c>).
        /// </summary>
        public const string BlackBoxSectionParam = "bbtab";

        /// <summary>
        /// Settings, Storage tab.
        /// </summary>
        public const string StoragePath = "/server?tab=diagnostics&part=storage";

        /// <summary>
        /// Settings, CLI Tool Permissions tab.
        /// </summary>
        public const string CliPermissionsPath = "/server?tab=security&part=cli-permissions";

        /// <summary>
        /// Query parameter naming the CLI Tool Permissions section (<c>requests</c> or <c>rules</c>).
        /// </summary>
        public const string SectionParam = "section";

        /// <summary>
        /// Query parameter naming the section of a Settings tab (for example <c>vault</c> on Security), as in the dashboard.
        /// </summary>
        public const string PartParam = "part";

        /// <summary>
        /// Settings, Access, Users.
        /// </summary>
        public const string UsersPath = "/server?tab=access&part=users";

        /// <summary>
        /// Settings, Access, Tenants.
        /// </summary>
        public const string TenantsPath = "/server?tab=access&part=tenants";

        /// <summary>
        /// Settings, Security, Auto-approve.
        /// </summary>
        public const string AutoApprovePath = "/server?tab=security&part=auto-approve";

        /// <summary>
        /// Settings, Integrations, Outside Agents.
        /// </summary>
        public const string OutsideAgentsPath = "/server?tab=integrations&part=a2a";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Settings, Chat.
        /// </summary>
        public const string ChatPath = "/server?tab=integrations&part=chat";

        /// <summary>
        /// One chat connection.
        /// </summary>
        /// <param name="id">Connection id.</param>
        /// <returns>Path.</returns>
        public static string ChatConnection(string id)
        {
            return "/chat/connections/" + Uri.EscapeDataString(id ?? "");
        }

        /// <summary>
        /// One registry.
        /// </summary>
        /// <param name="id">Registry id.</param>
        /// <returns>The path.</returns>
        public static string Registry(string id)
        {
            return "/registries/" + Uri.EscapeDataString(id ?? "");
        }

        /// <summary>
        /// One secret in the Vault.
        /// </summary>
        /// <param name="id">Secret id.</param>
        /// <returns>The path.</returns>
        public static string Secret(string id)
        {
            return "/vault?secret=" + Uri.EscapeDataString(id ?? "");
        }

        /// <summary>
        /// Plan review.
        /// </summary>
        /// <param name="missionId">Id of the Plan stage mission.</param>
        /// <returns>Address.</returns>
        public static string Plan(string missionId)
        {
            return "/plans/" + Uri.EscapeDataString(missionId ?? "");
        }

        /// <summary>
        /// One artifact.
        /// </summary>
        /// <param name="id">Artifact id.</param>
        /// <returns>Address.</returns>
        public static string Artifact(string id)
        {
            return ArtifactsPath + "/" + Uri.EscapeDataString(id ?? "");
        }

        /// <summary>
        /// The artifacts of a mission.
        /// </summary>
        /// <param name="missionId">Mission id.</param>
        /// <returns>Address.</returns>
        public static string MissionArtifacts(string missionId)
        {
            return ArtifactsPath + "?mission=" + Uri.EscapeDataString(missionId ?? "");
        }

        /// <summary>
        /// The artifacts of a lineage.
        /// </summary>
        /// <param name="lineageId">Lineage id.</param>
        /// <returns>Address.</returns>
        public static string LineageArtifacts(string lineageId)
        {
            return ArtifactsPath + "?lineage=" + Uri.EscapeDataString(lineageId ?? "");
        }

        /// <summary>
        /// The artifacts of a conversation.
        /// </summary>
        /// <param name="conversationId">Conversation id.</param>
        /// <returns>Address.</returns>
        public static string ConversationArtifacts(string conversationId)
        {
            return ArtifactsPath + "?conversation=" + Uri.EscapeDataString(conversationId ?? "");
        }

        /// <summary>
        /// One tool server.
        /// </summary>
        /// <param name="id">Tool server id.</param>
        /// <returns>Address.</returns>
        public static string ToolServer(string id)
        {
            return "/tool-servers/" + Uri.EscapeDataString(id ?? "");
        }

        /// <summary>
        /// One scratch workspace.
        /// </summary>
        /// <param name="id">Scratch workspace id.</param>
        /// <returns>Address.</returns>
        public static string ScratchWorkspace(string id)
        {
            return "/workspace/scratch/" + Uri.EscapeDataString(id ?? "");
        }

        /// <summary>
        /// One standing order.
        /// </summary>
        /// <param name="id">Order id.</param>
        /// <returns>Address.</returns>
        public static string StandingOrder(string id)
        {
            return "/standing-orders/" + Uri.EscapeDataString(id ?? "");
        }

        /// <summary>
        /// One wake.
        /// </summary>
        /// <param name="id">Wake id.</param>
        /// <returns>Address.</returns>
        public static string Wake(string id)
        {
            return "/wakes/" + Uri.EscapeDataString(id ?? "");
        }

        /// <summary>
        /// The wakes of one order.
        /// </summary>
        /// <param name="orderId">Order id.</param>
        /// <returns>Address.</returns>
        public static string Wakes(string orderId)
        {
            return WakesPath + "&order=" + Uri.EscapeDataString(orderId ?? "");
        }

        /// <summary>
        /// One trigger.
        /// </summary>
        /// <param name="id">Trigger id.</param>
        /// <returns>Address.</returns>
        public static string Trigger(string id)
        {
            return "/triggers/" + Uri.EscapeDataString(id ?? "");
        }

        /// <summary>
        /// One report or brief.
        /// </summary>
        /// <param name="id">Report id.</param>
        /// <returns>Address.</returns>
        public static string Report(string id)
        {
            return "/reports/" + Uri.EscapeDataString(id ?? "");
        }

        /// <summary>
        /// Link to a conversation.
        /// </summary>
        /// <param name="conversationId">Conversation id, or null for the executive opened last.</param>
        /// <returns>Path.</returns>
        public static string Conversation(string? conversationId)
        {
            return String.IsNullOrEmpty(conversationId) ? ExecutivesPath : ExecutiveConversationPath + Uri.EscapeDataString(conversationId);
        }

        /// <summary>
        /// Link to the Agent Acts tab of Activity, optionally for one employee or one lineage.
        /// </summary>
        /// <param name="employeeId">Employee, or null.</param>
        /// <param name="lineageId">Lineage, or null.</param>
        /// <returns>Path and query.</returns>
        public static string AgentActs(string? employeeId = null, string? lineageId = null)
        {
            Dictionary<string, string> query = new Dictionary<string, string>(StringComparer.Ordinal) { ["source"] = "agent-acts" };
            if (!String.IsNullOrEmpty(employeeId)) query["employee"] = employeeId;
            if (!String.IsNullOrEmpty(lineageId)) query["lineage"] = lineageId;
            return "/activity" + RouteMatch.BuildQuery(query);
        }

        /// <summary>
        /// Link to the CLI Tool Permissions tab, optionally on one section or highlighting one request.
        /// </summary>
        /// <param name="requestId">Request id to highlight, or null.</param>
        /// <param name="section">Section (<c>requests</c> or <c>rules</c>), or null for the default.</param>
        /// <returns>Path and query.</returns>
        public static string CliPermissions(string? requestId = null, string? section = null)
        {
            Dictionary<string, string> query = new Dictionary<string, string>(StringComparer.Ordinal) { ["tab"] = "security", [PartParam] = "cli-permissions" };
            if (!String.IsNullOrEmpty(section)) query[SectionParam] = section!;
            if (!String.IsNullOrEmpty(requestId)) query["request"] = requestId!;
            return "/server" + RouteMatch.BuildQuery(query);
        }

        /// <summary>
        /// Link to the Black Box tab of the Missions hub, optionally filtered to one failure fingerprint.
        /// </summary>
        /// <param name="fingerprint">Fingerprint, or null for every entry.</param>
        /// <returns>Path and query.</returns>
        public static string BlackBox(string? fingerprint = null)
        {
            Dictionary<string, string> query = new Dictionary<string, string>(StringComparer.Ordinal) { ["tab"] = "blackbox" };
            if (!String.IsNullOrEmpty(fingerprint)) query["fingerprint"] = fingerprint!;
            return "/missions" + RouteMatch.BuildQuery(query);
        }

        #endregion
    }
}
