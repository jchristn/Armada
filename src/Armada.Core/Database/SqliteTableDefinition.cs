namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;

    /// <summary>
    /// A SQLite table as <c>sqlite_master</c> stores it, split into its column and constraint clauses (AG-1.4), so that the
    /// table can be created again without one column and with everything else exactly as it was. Immutable and thread safe.
    /// </summary>
    internal sealed class SqliteTableDefinition
    {
        #region Public-Members

        /// <summary>
        /// Table name.
        /// </summary>
        internal string Name { get; }

        /// <summary>
        /// Whether the table has no rowid.
        /// </summary>
        internal bool WithoutRowId
        {
            get { return SqlIdentifiers.Mentions(_Options, "ROWID"); }
        }

        #endregion

        #region Private-Members

        private static readonly string[] _ConstraintKeywords = new[] { "CONSTRAINT", "PRIMARY", "UNIQUE", "CHECK", "FOREIGN" };
        private readonly List<string> _Columns = new List<string>();
        private readonly List<string> _Constraints = new List<string>();
        private readonly string _Options;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Read a stored definition.
        /// </summary>
        /// <param name="name">Table name.</param>
        /// <param name="createSql">The CREATE TABLE statement from <c>sqlite_master</c>.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        /// <exception cref="InvalidOperationException">The statement has no column list.</exception>
        internal SqliteTableDefinition(string name, string createSql)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            if (string.IsNullOrEmpty(createSql)) throw new ArgumentNullException(nameof(createSql));
            Name = name;
            string sql = SqlIdentifiers.WithoutComments(createSql);
            List<string> clauses = new List<string>();
            int end = ReadList(sql, clauses);
            if (end < 0 || clauses.Count == 0) throw new InvalidOperationException("The definition of table '" + name + "' has no column list.");
            foreach (string clause in clauses)
            {
                bool constraint = IsWordStart(clause) && _ConstraintKeywords.Contains(FirstWord(clause), StringComparer.OrdinalIgnoreCase);
                (constraint ? _Constraints : _Columns).Add(clause);
            }

            _Options = sql.Substring(end).Trim().TrimEnd(';').Trim();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether SQLite can only lose the column by a rebuild of the table: it is unique, in a check or in a foreign key.
        /// </summary>
        /// <param name="column">Column name.</param>
        /// <returns>True when <c>DROP COLUMN</c> would be refused.</returns>
        /// <exception cref="InvalidOperationException">The table has no such column.</exception>
        internal bool NeedsRebuild(string column)
        {
            List<string> words = SqlIdentifiers.Words(ColumnClause(column));
            if (words.Skip(1).Any(word => Is(word, "UNIQUE") || Is(word, "CHECK") || Is(word, "REFERENCES"))) return true;
            return InPrimaryKey(column) || _Constraints.Any(constraint => Uses(constraint, column));
        }

        /// <summary>
        /// CREATE TABLE statement of the same table without one column and without the table constraints that use it.
        /// </summary>
        /// <param name="column">Column to leave out.</param>
        /// <param name="newName">Name of the table to create.</param>
        /// <returns>The statement.</returns>
        /// <exception cref="InvalidOperationException">The table has no such column, the column is in the primary key or the
        /// only one, or another column's definition uses it.</exception>
        internal string CreateWithoutColumn(string column, string newName)
        {
            string removed = ColumnClause(column);
            if (InPrimaryKey(column)) throw new InvalidOperationException("Column '" + Name + "." + column + "' is in the primary key and cannot be dropped.");
            List<string> columns = _Columns.Where(clause => !ReferenceEquals(clause, removed)).ToList();
            if (columns.Count == 0) throw new InvalidOperationException("Column '" + Name + "." + column + "' is the only column and cannot be dropped.");
            string? user = columns.FirstOrDefault(clause => SqlIdentifiers.Words(clause).Skip(1).Any(word => Is(word, column)));
            if (user != null)
                throw new InvalidOperationException("Column '" + Name + "." + column + "' cannot be dropped: the definition of column '" + FirstWord(user) + "' uses it.");
            List<string> clauses = columns.Concat(_Constraints.Where(constraint => !Uses(constraint, column))).ToList();
            return "CREATE TABLE " + SqlIdentifiers.Quote(newName) + " (" + string.Join(", ", clauses) + ")" + (_Options.Length > 0 ? " " + _Options : "") + ";";
        }

        /// <summary>
        /// CREATE TABLE statement of the same table with one column that may be null.
        /// </summary>
        /// <param name="column">Column that loses its NOT NULL.</param>
        /// <param name="newName">Name of the table to create.</param>
        /// <returns>The statement.</returns>
        /// <exception cref="InvalidOperationException">The table has no such column, or the column is in the primary key.</exception>
        internal string CreateWithNullable(string column, string newName)
        {
            string present = ColumnClause(column);
            if (InPrimaryKey(column)) throw new InvalidOperationException("Column '" + Name + "." + column + "' is in the primary key and cannot be null.");
            string nullable = Regex.Replace(present, "\\bNOT\\s+NULL\\b", "", RegexOptions.IgnoreCase).Trim();
            List<string> clauses = _Columns.Select(clause => ReferenceEquals(clause, present) ? nullable : clause).Concat(_Constraints).ToList();
            return "CREATE TABLE " + SqlIdentifiers.Quote(newName) + " (" + string.Join(", ", clauses) + ")" + (_Options.Length > 0 ? " " + _Options : "") + ";";
        }

        #endregion

        #region Private-Methods

        private string ColumnClause(string column)
        {
            return _Columns.FirstOrDefault(clause => Is(FirstWord(clause), column))
                ?? throw new InvalidOperationException("Table '" + Name + "' has no column '" + column + "'.");
        }

        private bool InPrimaryKey(string column)
        {
            List<string> words = SqlIdentifiers.Words(ColumnClause(column));
            for (int i = 1; i + 1 < words.Count; i++)
            {
                if (Is(words[i], "PRIMARY") && Is(words[i + 1], "KEY")) return true;
            }

            return _Constraints.Any(constraint => Is(ConstraintKeyword(constraint), "PRIMARY") && Uses(constraint, column));
        }

        private static bool Uses(string constraint, string column)
        {
            // A foreign key names columns of two tables; only its first list holds columns of this one.
            string scope = constraint;
            if (!Is(ConstraintKeyword(constraint), "CHECK"))
            {
                List<string> names = new List<string>();
                ReadList(constraint, names);
                scope = string.Join(", ", names);
            }

            return SqlIdentifiers.Mentions(scope, column);
        }

        private static string ConstraintKeyword(string constraint)
        {
            List<string> words = SqlIdentifiers.Words(constraint);
            return Is(words[0], "CONSTRAINT") && words.Count > 2 ? words[2] : words[0];
        }

        private static string FirstWord(string clause)
        {
            List<string> words = SqlIdentifiers.Words(clause);
            return words.Count == 0 ? string.Empty : words[0];
        }

        private static bool IsWordStart(string clause)
        {
            return char.IsLetter(clause[0]);
        }

        private static bool Is(string word, string expected)
        {
            return string.Equals(word, expected, StringComparison.OrdinalIgnoreCase);
        }

        // Split the first parenthesized list at its own commas; returns the index after it, or -1 when there is none.
        private static int ReadList(string sql, List<string> items)
        {
            int depth = 0;
            int start = -1;
            int i = 0;
            while (i < sql.Length)
            {
                int next = SqlIdentifiers.SkipQuoted(sql, i);
                if (next > i)
                {
                    i = next;
                    continue;
                }

                char c = sql[i];
                if (c == '(' && ++depth == 1) start = i + 1;
                bool closes = c == ')' && --depth == 0;
                if (closes || (c == ',' && depth == 1))
                {
                    string item = sql.Substring(start, i - start).Trim();
                    if (item.Length > 0) items.Add(item);
                    start = i + 1;
                    if (closes) return i + 1;
                }

                i++;
            }

            return -1;
        }

        #endregion
    }
}
