namespace Armada.Core.Services.Publishing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// Which vessel depends on which (AG-8.16). Finds the vessels that depend on each other in a circle, and puts the
    /// dependents of a vessel in an order in which each comes after the ones it depends on. Pure; not changed once made.
    /// </summary>
    public sealed class FleetDependencyGraph
    {
        private readonly Dictionary<string, SortedSet<string>> _Uses = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        private readonly Dictionary<string, SortedSet<string>> _UsedBy = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _Circle = new Dictionary<string, int>(StringComparer.Ordinal);

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="dependencies">Uses of packages, each with the vessel that publishes it. Rows without one are passed over.</param>
        /// <exception cref="ArgumentNullException">dependencies is null.</exception>
        public FleetDependencyGraph(IEnumerable<FleetDependency> dependencies)
        {
            ArgumentNullException.ThrowIfNull(dependencies);
            foreach (FleetDependency dependency in dependencies)
            {
                if (String.IsNullOrEmpty(dependency.PublisherVesselId) || dependency.PublisherVesselId == dependency.VesselId) continue;
                Edges(_Uses, dependency.VesselId).Add(dependency.PublisherVesselId);
                Edges(_UsedBy, dependency.PublisherVesselId).Add(dependency.VesselId);
            }

            FindCircles();
        }

        /// <summary>
        /// Whether a vessel is in a circle: it depends on itself through others.
        /// </summary>
        /// <param name="vesselId">Vessel.</param>
        /// <returns>True when it is.</returns>
        public bool InCycle(string vesselId)
        {
            return _Circle.ContainsKey(vesselId ?? "");
        }

        /// <summary>
        /// Whether two vessels are in the same circle.
        /// </summary>
        /// <param name="first">One vessel.</param>
        /// <param name="second">The other.</param>
        /// <returns>True when they are.</returns>
        public bool SameCycle(string first, string second)
        {
            return _Circle.TryGetValue(first ?? "", out int a) && _Circle.TryGetValue(second ?? "", out int b) && a == b;
        }

        /// <summary>
        /// The other vessels of a vessel's circle, in order of id.
        /// </summary>
        /// <param name="vesselId">Vessel.</param>
        /// <returns>The others, or an empty list.</returns>
        public List<string> CycleOf(string vesselId)
        {
            return _Circle.TryGetValue(vesselId ?? "", out int circle) ? _Circle.Where(c => c.Value == circle && c.Key != vesselId).Select(c => c.Key).OrderBy(v => v, StringComparer.Ordinal).ToList() : new List<string>();
        }

        /// <summary>
        /// How far into the order each of some vessels is: 0 for one that depends on none of the others, directly or through
        /// vessels outside the set, and otherwise one more than the furthest it depends on. Vessels of one circle share a level.
        /// </summary>
        /// <param name="vesselIds">The vessels to order.</param>
        /// <returns>The level of each.</returns>
        /// <exception cref="ArgumentNullException">vesselIds is null.</exception>
        public Dictionary<string, int> LevelsOf(IReadOnlyCollection<string> vesselIds)
        {
            ArgumentNullException.ThrowIfNull(vesselIds);
            HashSet<string> wanted = new HashSet<string>(vesselIds, StringComparer.Ordinal);
            Dictionary<string, HashSet<string>> before = wanted.ToDictionary(v => v, v => Below(v).Where(b => wanted.Contains(b) && !SameCycle(v, b)).ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal);
            Dictionary<string, int> levels = new Dictionary<string, int>(StringComparer.Ordinal);

            // What comes before a vessel always has fewer vessels before it, because circles are left out and the rest is ordered.
            foreach (string vessel in wanted.OrderBy(v => before[v].Count).ThenBy(v => v, StringComparer.Ordinal))
                levels[vessel] = before[vessel].Count == 0 ? 0 : before[vessel].Max(b => levels.TryGetValue(b, out int level) ? level : 0) + 1;
            return levels;
        }

        /// <summary>
        /// The vessels that use a vessel directly.
        /// </summary>
        /// <param name="vesselId">Vessel.</param>
        /// <returns>Their ids, in order.</returns>
        public List<string> DependentsOf(string vesselId)
        {
            return _UsedBy.TryGetValue(vesselId ?? "", out SortedSet<string>? found) ? found.ToList() : new List<string>();
        }

        private HashSet<string> Below(string vesselId)
        {
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            Stack<string> next = new Stack<string>(new[] { vesselId });
            while (next.Count > 0)
            {
                if (!_Uses.TryGetValue(next.Pop(), out SortedSet<string>? uses)) continue;
                foreach (string used in uses) if (seen.Add(used)) next.Push(used);
            }

            return seen;
        }

        private void FindCircles()
        {
            int circle = 0;
            foreach (string vessel in _Uses.Keys.OrderBy(v => v, StringComparer.Ordinal))
            {
                if (_Circle.ContainsKey(vessel)) continue;
                HashSet<string> below = Below(vessel);
                if (!below.Contains(vessel)) continue;

                // A circle is what can be reached from the vessel and reaches it back.
                foreach (string member in below.Where(b => Below(b).Contains(vessel))) _Circle[member] = circle;
                circle++;
            }
        }

        private static SortedSet<string> Edges(Dictionary<string, SortedSet<string>> edges, string vesselId)
        {
            if (!edges.TryGetValue(vesselId, out SortedSet<string>? found)) edges[vesselId] = found = new SortedSet<string>(StringComparer.Ordinal);
            return found;
        }
    }
}
