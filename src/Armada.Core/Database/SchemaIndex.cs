namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// One index of a shared schema definition (R17-7.1). Immutable and thread safe.
    /// </summary>
    internal sealed class SchemaIndex
    {
        #region Public-Members

        /// <summary>
        /// Index name, unique in the database.
        /// </summary>
        internal string Name { get; }

        /// <summary>
        /// Table the index is on.
        /// </summary>
        internal string Table { get; }

        /// <summary>
        /// Indexed columns, in key order.
        /// </summary>
        internal IReadOnlyList<string> Columns { get; }

        /// <summary>
        /// Whether the index is unique.
        /// </summary>
        internal bool Unique { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Define an index.
        /// </summary>
        /// <param name="name">Index name.</param>
        /// <param name="table">Table name.</param>
        /// <param name="unique">Whether the index is unique.</param>
        /// <param name="columns">Indexed columns in key order.</param>
        /// <exception cref="ArgumentNullException">The name, table or columns are missing.</exception>
        /// <exception cref="ArgumentException">No column is given.</exception>
        internal SchemaIndex(string name, string table, bool unique, params string[] columns)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            if (string.IsNullOrEmpty(table)) throw new ArgumentNullException(nameof(table));
            ArgumentNullException.ThrowIfNull(columns);
            if (columns.Length == 0) throw new ArgumentException("Index '" + name + "' needs at least one column.", nameof(columns));
            Name = name;
            Table = table;
            Unique = unique;
            Columns = columns;
        }

        #endregion
    }
}
