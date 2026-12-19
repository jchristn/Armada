namespace Armada.Tui.Screens.Operations
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client;
    using Armada.Core.Models;
    using Armada.Tui.Routing;

    /// <summary>
    /// Pre-fill handoffs between screens. The dashboard passes these as React Router state; the TUI carries the same
    /// fields in the route query so they survive Back and Forward the same way router state does, and deep links can
    /// use them. <c>from</c> names the source (the dashboard's <c>fromWorkspace</c>,
    /// <c>fromIncident</c>, <c>fromObjective</c>, <c>fromVessel</c> flags); the other keys match the dashboard's
    /// state fields. Dispatch reads <c>/dispatch?from=...&amp;vesselId=&amp;pipelineName=&amp;prompt=&amp;voyageTitle=&amp;
    /// objectiveId=&amp;playbooks=</c> (playbooks as JSON). "Plan this" opens a conversation instead (<see cref="PlanConversation"/>).
    /// </summary>
    public static class OpsHandoff
    {
        #region Public-Members

        /// <summary>
        /// Source: Workspace.
        /// </summary>
        public const string FromWorkspace = "workspace";

        /// <summary>
        /// Source: the pipeline composer.
        /// </summary>
        public const string FromComposer = "composer";

        /// <summary>
        /// Source: Incident.
        /// </summary>
        public const string FromIncident = "incident";

        /// <summary>
        /// Source: Backlog item (objective).
        /// </summary>
        public const string FromObjective = "objective";

        /// <summary>
        /// Source: a vessel (Vessels list or vessel detail); pre-selects the vessel only.
        /// </summary>
        public const string FromVessel = "vessel";

        /// <summary>
        /// Source: a black box entry's proposed Armada change (Draft Armada fix mission).
        /// </summary>
        public const string FromBlackBox = "blackbox";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build a Dispatch pre-fill route.
        /// </summary>
        /// <param name="from">Source.</param>
        /// <param name="vesselId">Vessel id, or null.</param>
        /// <param name="pipelineName">Pipeline name, or null.</param>
        /// <param name="prompt">Description, or null.</param>
        /// <param name="voyageTitle">Voyage title, or null.</param>
        /// <param name="objectiveId">Backlog item id, or null.</param>
        /// <param name="playbooks">Selected playbooks, or null.</param>
        /// <returns>Route path and query.</returns>
        public static string Dispatch(string from, string? vesselId, string? pipelineName, string? prompt, string? voyageTitle, string? objectiveId, List<SelectedPlaybook>? playbooks)
        {
            Dictionary<string, string> q = new Dictionary<string, string>(StringComparer.Ordinal);
            q["from"] = from ?? "";
            Put(q, "vesselId", vesselId);
            Put(q, "pipelineName", pipelineName);
            Put(q, "prompt", prompt);
            Put(q, "voyageTitle", voyageTitle);
            Put(q, "objectiveId", objectiveId);
            if (playbooks != null && playbooks.Count > 0) q["playbooks"] = ArmadaJson.Serialize(playbooks);
            return "/dispatch" + RouteMatch.BuildQuery(q);
        }

        /// <summary>
        /// Build a Dispatch route for a pipeline composed for one piece of work. It is in no list, so it travels along.
        /// </summary>
        /// <param name="pipeline">Stored composed pipeline.</param>
        /// <param name="prompt">Description, or null.</param>
        /// <returns>Route path and query.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="pipeline"/> is null.</exception>
        public static string Composed(Pipeline pipeline, string? prompt)
        {
            ArgumentNullException.ThrowIfNull(pipeline);
            Dictionary<string, string> q = new Dictionary<string, string>(StringComparer.Ordinal) { ["from"] = FromComposer, ["composed"] = ArmadaJson.Serialize(pipeline) };
            Put(q, "pipelineName", pipeline.Name);
            Put(q, "prompt", prompt);
            return "/dispatch" + RouteMatch.BuildQuery(q);
        }

        /// <summary>
        /// The composed pipeline of a Dispatch handoff, or null.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <returns>Pipeline or null.</returns>
        public static Pipeline? ComposedPipeline(RouteMatch route)
        {
            string? json = Get(route, "composed");
            if (json == null) return null;
            try { return ArmadaJson.Deserialize<Pipeline>(json); }
            catch (Exception) { return null; }
        }

        /// <summary>
        /// A query value, or null when absent or empty.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <param name="key">Key.</param>
        /// <returns>Value or null.</returns>
        public static string? Get(RouteMatch route, string key)
        {
            if (route == null) return null;
            return route.Query.TryGetValue(key, out string? v) && !String.IsNullOrEmpty(v) ? v : null;
        }

        /// <summary>
        /// The playbooks of a Dispatch handoff, or an empty list.
        /// </summary>
        /// <param name="route">Route.</param>
        /// <returns>Playbooks.</returns>
        public static List<SelectedPlaybook> Playbooks(RouteMatch route)
        {
            string? json = Get(route, "playbooks");
            if (json == null) return new List<SelectedPlaybook>();
            try { return ArmadaJson.Deserialize<List<SelectedPlaybook>>(json) ?? new List<SelectedPlaybook>(); }
            catch (Exception) { return new List<SelectedPlaybook>(); }
        }

        #endregion

        #region Private-Methods

        private static void Put(Dictionary<string, string> q, string key, string? value)
        {
            if (!String.IsNullOrEmpty(value)) q[key] = value!;
        }

        #endregion
    }
}
