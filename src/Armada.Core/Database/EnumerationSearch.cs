namespace Armada.Core.Database
{
    using System;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// The text search of the lists that take <see cref="EnumerationQuery.Search"/>: which columns each list looks in, and the
    /// SQL condition both providers use. The search is part of the query, so the total and the pages count matches only.
    /// </summary>
    internal static class EnumerationSearch
    {
        /// <summary>Parameter that holds <see cref="Pattern"/>.</summary>
        internal const string Parameter = "@search";

        /// <summary>Columns searched in missions.</summary>
        internal static readonly string[] Missions = { "title", "branch_name", "id" };

        /// <summary>Columns searched in voyages.</summary>
        internal static readonly string[] Voyages = { "title", "id" };

        /// <summary>Columns searched in docks.</summary>
        internal static readonly string[] Docks = { "branch_name", "worktree_path", "id" };

        /// <summary>Columns searched in events.</summary>
        internal static readonly string[] Events = { "message", "event_type", "entity_type", "entity_id", "id" };

        /// <summary>Columns searched in merge queue entries.</summary>
        internal static readonly string[] MergeEntries = { "branch_name", "target_branch", "id" };

        /// <summary>The condition that one of the columns contains the searched text, in either case.</summary>
        internal static string Condition(string[] columns)
        {
            // The database lowers both sides, so that letters it cannot lower (SQLite knows ASCII only) still match themselves.
            return "(" + String.Join(" OR ", columns.Select(column => "LOWER(" + column + ") LIKE LOWER(" + Parameter + ") ESCAPE '!'")) + ")";
        }

        /// <summary>The LIKE pattern of the searched text, which is matched as written: % and _ are plain characters.</summary>
        internal static string Pattern(string search)
        {
            return "%" + search.Trim().Replace("!", "!!").Replace("%", "!%").Replace("_", "!_") + "%";
        }
    }
}
