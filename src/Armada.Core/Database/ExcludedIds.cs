namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Writes the condition that leaves named rows out of a query, so that the count of the page stays exact.
    /// </summary>
    internal static class ExcludedIds
    {
        /// <summary>
        /// Build the condition.
        /// </summary>
        /// <param name="column">Column that holds the id.</param>
        /// <param name="ids">Ids to leave out.</param>
        /// <param name="add">Adds a parameter: its name and its value.</param>
        /// <returns>The condition, or null when there is nothing to leave out.</returns>
        internal static string? Condition(string column, IReadOnlyCollection<string>? ids, Action<string, string> add)
        {
            if (ids == null || ids.Count == 0) return null;
            List<string> names = new List<string>();
            foreach (string id in ids)
            {
                string name = "@excluded" + names.Count;
                names.Add(name);
                add(name, id);
            }

            return column + " NOT IN (" + String.Join(", ", names) + ")";
        }
    }
}
