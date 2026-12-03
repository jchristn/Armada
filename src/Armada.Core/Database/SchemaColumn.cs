namespace Armada.Core.Database
{
    using System;
    using System.Text.RegularExpressions;

    /// <summary>
    /// One column of a shared schema definition (R17-7.1): name, logical type, nullability, an optional default and
    /// whether it alone is the table's primary key. Immutable and thread safe.
    /// </summary>
    internal sealed class SchemaColumn
    {
        #region Public-Members

        /// <summary>
        /// Column name: lower case letters, digits and underscores, starting with a letter.
        /// </summary>
        internal string Name { get; }

        /// <summary>
        /// Logical type, mapped to each provider's SQL type by <see cref="SchemaSqlGenerator"/>.
        /// </summary>
        internal SchemaColumnTypeEnum Type { get; }

        /// <summary>
        /// Largest expected length of a text column, recorded for documentation and readers. 0 means unbounded. The
        /// generated SQL is TEXT on both providers whatever the length.
        /// </summary>
        internal int Length { get; }

        /// <summary>
        /// Whether the column accepts NULL. Default true.
        /// </summary>
        internal bool Nullable { get; }

        /// <summary>
        /// SQL literal used as the column default, or null for none. Written as given on both providers.
        /// </summary>
        internal string? DefaultSql { get; }

        /// <summary>
        /// Whether this column alone is the table's primary key.
        /// </summary>
        internal bool PrimaryKey { get; }

        #endregion

        #region Private-Members

        private static readonly Regex _NamePattern = new Regex("^[a-z][a-z0-9_]*$", RegexOptions.CultureInvariant);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Define a column.
        /// </summary>
        /// <param name="name">Column name.</param>
        /// <param name="type">Logical type.</param>
        /// <param name="nullable">Whether the column accepts NULL.</param>
        /// <param name="length">Largest expected text length, 0 for unbounded.</param>
        /// <param name="defaultSql">SQL literal default, or null.</param>
        /// <param name="primaryKey">Whether this column alone is the primary key.</param>
        /// <exception cref="ArgumentException">The name is not a lower case SQL identifier.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The length is negative.</exception>
        /// <exception cref="InvalidOperationException">A primary key column is nullable.</exception>
        internal SchemaColumn(string name, SchemaColumnTypeEnum type, bool nullable = true, int length = 0, string? defaultSql = null, bool primaryKey = false)
        {
            if (string.IsNullOrEmpty(name) || !_NamePattern.IsMatch(name))
                throw new ArgumentException("Column name '" + name + "' is not a lower case SQL identifier.", nameof(name));
            if (length < 0) throw new ArgumentOutOfRangeException(nameof(length), length, "Length must be 0 (unbounded) or more.");
            if (primaryKey && nullable) throw new InvalidOperationException("Primary key column '" + name + "' cannot be nullable.");
            Name = name;
            Type = type;
            Nullable = nullable;
            Length = length;
            DefaultSql = defaultSql;
            PrimaryKey = primaryKey;
        }

        #endregion
    }
}
