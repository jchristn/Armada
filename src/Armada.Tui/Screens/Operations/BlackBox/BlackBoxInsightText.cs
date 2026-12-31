namespace Armada.Tui.Screens.Operations
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Services;

    /// <summary>
    /// Plain text for the black box prevention and forensics views (plan section 13): dispatch overlap warnings and
    /// brief lint findings, the overlap preview, an attempt diff, recovery statistics and the voyage cascade tree.
    /// Pure functions, so the screens and the tests share them.
    /// </summary>
    public static class BlackBoxInsightText
    {
        #region Public-Methods

        /// <summary>
        /// The dispatch warnings of a create response (overlaps first, then brief lint), or null when there are none.
        /// </summary>
        /// <param name="overlaps">Overlap warnings, or null.</param>
        /// <param name="lint">Brief lint findings, or null.</param>
        /// <param name="loc">Localizer.</param>
        /// <param name="routing">Routing advice, or null.</param>
        /// <returns>Text, or null.</returns>
        public static string? DispatchWarnings(IReadOnlyList<MissionOverlapWarning>? overlaps, IReadOnlyList<BriefLintFinding>? lint, ITextLocalizer loc, IReadOnlyList<RoutingAdvice>? routing = null)
        {
            int o = overlaps?.Count ?? 0;
            int l = lint?.Count ?? 0;
            int r = routing?.Count ?? 0;
            if (o == 0 && l == 0 && r == 0) return null;
            List<string> lines = new List<string>();
            foreach (RoutingAdvice a in routing ?? Array.Empty<RoutingAdvice>()) lines.Add(Routing(a, loc));
            if (o == 0 && l == 0) return String.Join("\n", lines);
            if (r > 0) lines.Add("");
            lines.Add(loc.T("The dispatch went ahead. Black box prevention found:"));
            if (o > 0)
            {
                lines.Add("");
                lines.Add(loc.T("Overlap warnings ({{count}})", LocalizationArgs.Of("count", o)));
                foreach (MissionOverlapWarning w in overlaps!) lines.Add(Overlap(w, loc));
            }

            if (l > 0)
            {
                lines.Add("");
                lines.Add(loc.T("Brief lint ({{count}})", LocalizationArgs.Of("count", l)));
                foreach (BriefLintFinding f in lint!) lines.AddRange(Lint(f));
            }

            return String.Join("\n", lines);
        }

        /// <summary>
        /// Where a mission was rerouted to, or who suits it better, as a line.
        /// </summary>
        /// <param name="advice">Advice.</param>
        /// <param name="loc">Localizer.</param>
        /// <returns>Line.</returns>
        public static string Routing(RoutingAdvice advice, ITextLocalizer loc)
        {
            return loc.T(advice.Action == RoutingAdviceActionEnum.Rerouted ? "Rerouted" : "Better elsewhere") + ": " + advice.Message;
        }

        /// <summary>
        /// One overlap warning as a line.
        /// </summary>
        /// <param name="w">Warning.</param>
        /// <param name="loc">Localizer.</param>
        /// <returns>Line.</returns>
        public static string Overlap(MissionOverlapWarning w, ITextLocalizer loc)
        {
            if (w == null) return "";
            List<string> parts = new List<string>();
            parts.Add("- [" + w.Kind + "]");
            if (!String.IsNullOrEmpty(w.OverlappingMissionId))
                parts.Add(w.OverlappingMissionId + (String.IsNullOrEmpty(w.OverlappingMissionTitle) ? "" : " \"" + w.OverlappingMissionTitle + "\"") + (String.IsNullOrEmpty(w.OverlappingMissionStatus) ? "" : " (" + w.OverlappingMissionStatus + ")"));
            if (!String.IsNullOrEmpty(w.Directory)) parts.Add(loc.T("folder {{path}}", LocalizationArgs.Of("path", w.Directory)));
            if (w.FileCount > 0) parts.Add(loc.T("{count, plural, one {# file} other {# files}}", LocalizationArgs.Of("count", w.FileCount)));
            if (w.HotspotEntryCount > 0) parts.Add(loc.T("{count, plural, one {# past failure} other {# past failures}}", LocalizationArgs.Of("count", w.HotspotEntryCount)));
            if (w.Serialized) parts.Add(loc.T("chained after it"));
            string head = String.Join(" ", parts);
            return String.IsNullOrEmpty(w.Message) ? head : head + ": " + w.Message;
        }

        /// <summary>
        /// One brief lint finding as lines (the finding, then its suggestion).
        /// </summary>
        /// <param name="f">Finding.</param>
        /// <returns>Lines.</returns>
        public static List<string> Lint(BriefLintFinding f)
        {
            List<string> lines = new List<string>();
            if (f == null) return lines;
            string where = !String.IsNullOrEmpty(f.Path) ? " " + f.Path : !String.IsNullOrEmpty(f.Excerpt) ? " \"" + f.Excerpt + "\"" : "";
            lines.Add("- [" + f.Severity + "] " + f.RuleId + where + ": " + f.Message);
            if (!String.IsNullOrEmpty(f.Suggestion)) lines.Add("    " + f.Suggestion);
            return lines;
        }

        /// <summary>
        /// The overlap preview (and its brief lint) before a dispatch, or a lint result alone when no vessel is chosen.
        /// </summary>
        /// <param name="preview">Overlap preview, or null.</param>
        /// <param name="lint">Brief lint (used when the preview carries none), or null.</param>
        /// <param name="loc">Localizer.</param>
        /// <returns>Text.</returns>
        public static string Preview(MissionOverlapPreview? preview, BriefLintResult? lint, ITextLocalizer loc)
        {
            List<string> lines = new List<string>();
            lines.Add(loc.T("Preview only: nothing was dispatched."));
            if (preview?.RoutingAdvice != null)
            {
                lines.Add("");
                lines.Add(Routing(preview.RoutingAdvice, loc));
            }

            if (preview != null)
            {
                lines.Add("");
                lines.Add(loc.T("Overlaps on {{vessel}}", LocalizationArgs.Of("vessel", preview.VesselId)) + ": " + String.Join(", ",
                    loc.T("{count, plural, one {# warning} other {# warnings}}", LocalizationArgs.Of("count", preview.WarningCount)),
                    loc.T("{count, plural, one {# likely file} other {# likely files}}", LocalizationArgs.Of("count", preview.LikelyFileCount)),
                    loc.T("{count, plural, one {# active mission compared} other {# active missions compared}}", LocalizationArgs.Of("count", preview.ActiveMissionsCompared)))
                    + (preview.ActiveMissionsTruncated ? " (" + loc.T("truncated") + ")" : ""));
                if (preview.Warnings.Count == 0) lines.Add(loc.T("No overlaps with active missions, hotspots or reservations."));
                foreach (MissionOverlapWarning w in preview.Warnings) lines.Add(Overlap(w, loc));
                if (!String.IsNullOrEmpty(preview.SuggestedDependsOnMissionId))
                {
                    lines.Add(preview.SerializeOverlappingMissions
                        ? loc.T("The vessel serializes overlapping missions: dispatch would chain this mission after {{mission}}.", LocalizationArgs.Of("mission", preview.SuggestedDependsOnMissionId))
                        : loc.T("Consider depending on {{mission}} (or turn on Serialize Overlapping Missions for the vessel).", LocalizationArgs.Of("mission", preview.SuggestedDependsOnMissionId)));
                }

                if (preview.LikelyFiles.Count > 0) lines.Add(loc.T("Likely files") + ": " + String.Join(", ", preview.LikelyFiles.Take(12)) + (preview.LikelyFiles.Count > 12 ? ", ..." : ""));
            }

            BriefLintResult? l = preview?.BriefLint ?? lint;
            if (l != null)
            {
                lines.Add("");
                lines.Add(l.Clean ? loc.T("Brief lint: clean.") : loc.T("{count, plural, one {Brief lint: # finding} other {Brief lint: # findings}}", LocalizationArgs.Of("count", l.FindingCount)) + (l.PathsChecked ? "" : " (" + loc.T("paths not checked") + ")"));
                foreach (BriefLintFinding f in l.Findings) lines.AddRange(Lint(f));
            }

            return String.Join("\n", lines);
        }

        /// <summary>
        /// An attempt diff as lines.
        /// </summary>
        /// <param name="d">Diff.</param>
        /// <param name="loc">Localizer.</param>
        /// <returns>Lines.</returns>
        public static List<string> Diff(BlackBoxAttemptDiff d, ITextLocalizer loc)
        {
            List<string> lines = new List<string>();
            if (d == null) return lines;
            lines.Add(loc.T("{{entry}} (attempt {{attempt}})", LocalizationArgs.Of("entry", d.EntryId, "attempt", d.Attempt)) + " / "
                + loc.T("{{entry}} (attempt {{attempt}})", LocalizationArgs.Of("entry", d.OtherEntryId, "attempt", d.OtherAttempt)));
            lines.Add(String.Join(", ", loc.T(d.SameMission ? "Same mission" : "Different missions"), loc.T(d.SameFingerprint ? "same fingerprint" : "different fingerprint"),
                loc.T("{count, plural, one {# difference} other {# differences}}", LocalizationArgs.Of("count", d.DifferenceCount))));
            return lines;
        }

        /// <summary>
        /// One recovery statistic as a line.
        /// </summary>
        /// <param name="s">Statistic.</param>
        /// <param name="loc">Localizer.</param>
        /// <returns>Line.</returns>
        public static string RecoveryStat(BlackBoxRecoveryStat s, ITextLocalizer loc)
        {
            if (s == null) return "";
            string rate = s.SuccessRate.HasValue ? (s.SuccessRate.Value * 100).ToString("0", CultureInfo.InvariantCulture) + "%" : "-";
            return (s.RuleId ?? "-") + "  " + s.PathId + "  " + rate + "  " + String.Join("  ",
                loc.T("runs {{count}}", LocalizationArgs.Of("count", s.Runs)),
                loc.T("succeeded {{count}}", LocalizationArgs.Of("count", s.Succeeded)),
                loc.T("failed {{count}}", LocalizationArgs.Of("count", s.Failed)),
                loc.T("pending {{count}}", LocalizationArgs.Of("count", s.Pending)),
                loc.T("expired {{count}}", LocalizationArgs.Of("count", s.Expired)));
        }

        /// <summary>
        /// The cascade graph's nodes in tree order: each root (no incoming edge from a node in the graph, the cascade
        /// root first) followed by the nodes it took down, indented by depth. Every node appears once; a cycle stops at
        /// the first repeat.
        /// </summary>
        /// <param name="graph">Graph.</param>
        /// <returns>Rows (depth and node).</returns>
        public static List<BlackBoxCascadeRow> CascadeRows(BlackBoxCascadeGraph graph)
        {
            List<BlackBoxCascadeRow> rows = new List<BlackBoxCascadeRow>();
            if (graph == null) return rows;
            Dictionary<string, BlackBoxCascadeNode> nodes = new Dictionary<string, BlackBoxCascadeNode>(StringComparer.Ordinal);
            foreach (BlackBoxCascadeNode n in graph.Nodes)
            {
                if (!nodes.ContainsKey(n.MissionId)) nodes[n.MissionId] = n;
            }

            List<BlackBoxCascadeEdge> edges = graph.Edges.Where(e => e.Kind != BlackBoxCascadeEdgeKindEnum.Sibling && nodes.ContainsKey(e.FromMissionId) && nodes.ContainsKey(e.ToMissionId) && e.FromMissionId != e.ToMissionId).ToList();
            HashSet<string> hasParent = new HashSet<string>(edges.Select(e => e.ToMissionId), StringComparer.Ordinal);
            List<BlackBoxCascadeNode> roots = graph.Nodes.Where(n => !hasParent.Contains(n.MissionId)).OrderByDescending(n => n.IsRoot || n.MissionId == graph.RootMissionId).ToList();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (BlackBoxCascadeNode r in roots) Walk(r, null, 0, nodes, edges, seen, rows);
            foreach (BlackBoxCascadeNode n in graph.Nodes) Walk(n, null, 0, nodes, edges, seen, rows);
            return rows;
        }

        /// <summary>
        /// The TUI route of an entity id by its prefix (mission, voyage, black box entry, dock, merge entry, captain,
        /// vessel, event), or null when the TUI has no screen for it.
        /// </summary>
        /// <param name="id">Id, or null.</param>
        /// <returns>Route, or null.</returns>
        public static string? EntityRoute(string? id)
        {
            if (String.IsNullOrEmpty(id)) return null;
            string[][] map = new string[][]
            {
                new[] { "msn_", "/missions/" }, new[] { "vyg_", "/voyages/" }, new[] { "bbx_", "/blackbox/" }, new[] { "dck_", "/docks/" },
                new[] { "mrg_", "/merge-queue/" }, new[] { "cpt_", "/captains/" }, new[] { "vsl_", "/vessels/" }, new[] { "evt_", "/events/" }
            };
            foreach (string[] m in map)
            {
                if (id.StartsWith(m[0], StringComparison.Ordinal)) return m[1] + Uri.EscapeDataString(id);
            }

            return null;
        }

        #endregion

        #region Private-Methods

        private static void Walk(BlackBoxCascadeNode node, BlackBoxCascadeEdge? via, int depth, Dictionary<string, BlackBoxCascadeNode> nodes, List<BlackBoxCascadeEdge> edges, HashSet<string> seen, List<BlackBoxCascadeRow> rows)
        {
            if (!seen.Add(node.MissionId)) return;
            rows.Add(new BlackBoxCascadeRow(depth, node, via));
            foreach (BlackBoxCascadeEdge e in edges.Where(e => e.FromMissionId == node.MissionId))
            {
                Walk(nodes[e.ToMissionId], e, depth + 1, nodes, edges, seen, rows);
            }
        }

        #endregion
    }
}
