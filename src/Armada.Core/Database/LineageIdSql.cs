namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using Armada.Core.Database.BlackBox;

    /// <summary>
    /// The parameters of a list of lineages in a query.
    /// </summary>
    internal static class LineageIdSql
    {
        internal const int MaxIds = 500;

        internal static string Names(IReadOnlyList<string> ids)
        {
            return String.Join(", ", Enumerable.Range(0, ids.Count).Select(i => "@lineage" + i));
        }

        internal static void Bind(BlackBoxSqlDialect sql, DbCommand cmd, IReadOnlyList<string> ids)
        {
            for (int i = 0; i < ids.Count; i++) sql.Add(cmd, "@lineage" + i, ids[i]);
        }
    }
}
