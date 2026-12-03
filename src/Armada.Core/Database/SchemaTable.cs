namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// One table of a shared schema definition (R17-7.1): its columns in order and, when the key spans more than one
    /// column, the composite primary key. A single-column key is marked on the column. Immutable and thread safe.
    /// </summary>
    internal sealed class SchemaTable
    {
        #region Public-Members

        /// <summary>
        /// Table name.
        /// </summary>
        internal string Name { get; }

        /// <summary>
        /// Columns in declaration order.
        /// </summary>
        internal IReadOnlyList<SchemaColumn> Columns { get; }

        /// <summary>
        /// Columns of a composite primary key, in key order; empty when the key is a single column or there is none.
        /// </summary>
        internal IReadOnlyList<string> CompositeKey { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Define a table.
        /// </summary>
        /// <param name="name">Table name.</param>
        /// <param name="columns">Columns in declaration order.</param>
        /// <param name="compositeKey">Columns of a composite primary key, or none.</param>
        /// <exception cref="ArgumentNullException">The name or columns are missing.</exception>
        /// <exception cref="ArgumentException">No column, a duplicate column, a key column that is not defined, a
        /// one-column composite key, or a composite key combined with a column marked as the primary key.</exception>
        internal SchemaTable(string name, IReadOnlyList<SchemaColumn> columns, params string[] compositeKey)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            ArgumentNullException.ThrowIfNull(columns);
            if (columns.Count == 0) throw new ArgumentException("Table '" + name + "' needs at least one column.", nameof(columns));
            if (columns.Select(c => c.Name).Distinct(StringComparer.Ordinal).Count() != columns.Count)
                throw new ArgumentException("Table '" + name + "' defines a column twice.", nameof(columns));
            string[] key = compositeKey ?? Array.Empty<string>();
            if (key.Length == 1)
                throw new ArgumentException("Table '" + name + "': mark a one-column key on the column instead.", nameof(compositeKey));
            if (key.Length > 0 && columns.Any(c => c.PrimaryKey))
                throw new ArgumentException("Table '" + name + "' has both a composite key and a primary key column.", nameof(compositeKey));
            foreach (string column in key)
            {
                SchemaColumn? match = columns.FirstOrDefault(c => c.Name == column);
                if (match == null) throw new ArgumentException("Table '" + name + "' key column '" + column + "' is not defined.", nameof(compositeKey));
                if (match.Nullable) throw new ArgumentException("Table '" + name + "' key column '" + column + "' is nullable.", nameof(compositeKey));
            }

            Name = name;
            Columns = columns;
            CompositeKey = key;
        }

        #endregion
    }
}
