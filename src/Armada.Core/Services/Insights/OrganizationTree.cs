namespace Armada.Core.Services.Insights
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// The tree of one tenant as it stands now, for chains and names.
    /// </summary>
    internal sealed class OrganizationTree
    {
        private const int _MaxDepth = 64;
        private readonly Dictionary<string, OrganizationPlace> _Places;
        private readonly HashSet<string> _Managers;

        internal IEnumerable<OrganizationPlace> Places => _Places.Values;

        internal OrganizationTree(IEnumerable<OrganizationPlace> places)
        {
            _Places = places.ToDictionary(p => p.Id, StringComparer.Ordinal);
            _Managers = _Places.Values.Where(p => p.ManagerId != null && !p.Retired).Select(p => p.ManagerId!).ToHashSet(StringComparer.Ordinal);
        }

        internal OrganizationPlace? Find(string? id)
        {
            return id != null && _Places.TryGetValue(id, out OrganizationPlace? place) ? place : null;
        }

        // Ids from the root to the employee itself. Empty for an employee that is gone.
        internal List<string> ChainOf(string id)
        {
            List<string> chain = new List<string>();
            OrganizationPlace? at = Find(id);
            while (at != null && chain.Count < _MaxDepth && !chain.Contains(at.Id))
            {
                chain.Insert(0, at.Id);
                at = Find(at.ManagerId);
            }

            return chain;
        }

        internal bool IsManager(string id)
        {
            return _Managers.Contains(id);
        }

        internal string KindOf(OrganizationPlace place)
        {
            if (place.Remote) return "Remote";
            if (place.HasOffice) return "Executive";
            return IsManager(place.Id) ? "Manager" : "Contributor";
        }

        internal static string Text(IEnumerable<string> chain)
        {
            return "/" + String.Join("/", chain) + "/";
        }
    }
}
