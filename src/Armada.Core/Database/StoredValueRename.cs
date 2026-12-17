namespace Armada.Core.Database
{
    /// <summary>
    /// A stored value that 2.0 renames: the table, the column and both values. Immutable.
    /// </summary>
    internal sealed class StoredValueRename
    {
        /// <summary>Table name.</summary>
        internal string Table { get; }

        /// <summary>Column name.</summary>
        internal string Column { get; }

        /// <summary>Value of 1.x.</summary>
        internal string Before { get; }

        /// <summary>Value of 2.0.</summary>
        internal string After { get; }

        /// <summary>Whether the value is a part of the column's text (a list or JSON) and not all of it.</summary>
        internal bool Within { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="table">Table name.</param>
        /// <param name="column">Column name.</param>
        /// <param name="before">Value of 1.x.</param>
        /// <param name="after">Value of 2.0.</param>
        /// <param name="within">Whether the value is a part of the column's text.</param>
        internal StoredValueRename(string table, string column, string before, string after, bool within = false)
        {
            Table = table;
            Column = column;
            Before = before;
            After = after;
            Within = within;
        }
    }
}
