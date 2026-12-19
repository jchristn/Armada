namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Data.Common;
    using System.Linq;
    using Armada.Core.Database.BlackBox;

    /// <summary>
    /// The columns of one row and their values, from which the INSERT and UPDATE statements of both providers are written.
    /// </summary>
    internal sealed class SqlRow
    {
        private readonly List<SqlRowValue> _Values = new List<SqlRowValue>();

        internal SqlRow Value(string column, object? value)
        {
            _Values.Add(new SqlRowValue(column, value, false));
            return this;
        }

        internal SqlRow Flag(string column, bool value)
        {
            return Value(column, value ? 1 : 0);
        }

        internal SqlRow Date(string column, DateTime? value)
        {
            _Values.Add(new SqlRowValue(column, value, true));
            return this;
        }

        internal string Insert(string table)
        {
            return "INSERT INTO " + table + " (" + String.Join(", ", _Values.Select(v => v.Column)) + ") VALUES (" + String.Join(", ", _Values.Select(v => "@" + v.Column)) + ");";
        }

        // The key columns are in the WHERE clause, followed by what else must hold.
        internal string Update(string table, string? condition, params string[] keys)
        {
            return "UPDATE " + table + " SET " + String.Join(", ", _Values.Where(v => !keys.Contains(v.Column)).Select(v => v.Column + " = @" + v.Column))
                + " WHERE " + String.Join(" AND ", keys.Select(k => k + " = @" + k)) + (condition == null ? "" : " AND " + condition) + ";";
        }

        internal void Bind(BlackBoxSqlDialect sql, DbCommand cmd)
        {
            foreach (SqlRowValue value in _Values)
            {
                if (value.IsDate) sql.AddDate(cmd, "@" + value.Column, (DateTime?)value.Value);
                else sql.Add(cmd, "@" + value.Column, value.Value);
            }
        }
    }
}
