namespace Armada.Core.Database
{
    using System;

    /// <summary>
    /// One declared removal from the schema (AG-1.4): what goes, which item of the plan takes it away and why, and how its
    /// rows were verified first. Immutable and thread safe.
    /// </summary>
    internal sealed class SchemaRemoval
    {
        #region Public-Members

        /// <summary>
        /// What is removed.
        /// </summary>
        internal SchemaRemovalKindEnum Kind { get; }

        /// <summary>
        /// The removed table, or the table of the removed column or index.
        /// </summary>
        internal string Table { get; }

        /// <summary>
        /// The removed column or index; null for a table.
        /// </summary>
        internal string? Name { get; }

        /// <summary>
        /// Plan item or release that removes it.
        /// </summary>
        internal string Item { get; }

        /// <summary>
        /// Why it is removed.
        /// </summary>
        internal string Reason { get; }

        /// <summary>
        /// How its rows were verified, or why there was nothing to keep.
        /// </summary>
        internal string Verified { get; }

        /// <summary>
        /// Verification the closing phase runs before it drops this entry. Null when <see cref="Verified"/> says that
        /// there was nothing to keep.
        /// </summary>
        internal ISchemaVerification? Verification { get; }

        /// <summary>
        /// The step that removes it.
        /// </summary>
        internal SchemaOperation Operation { get; }

        /// <summary>
        /// What is removed, as text: <c>table employees</c>, <c>column captains.preferred_employee</c> or <c>index idx_name</c>.
        /// </summary>
        internal string Label
        {
            get
            {
                if (Kind == SchemaRemovalKindEnum.Table) return "table " + Table;
                return Kind == SchemaRemovalKindEnum.Column ? "column " + Table + "." + Name : "index " + Name;
            }
        }

        #endregion

        #region Constructors-and-Factories

        private SchemaRemoval(SchemaRemovalKindEnum kind, SchemaOperation operation, string item, string reason, string verified, ISchemaVerification? verification)
        {
            if (string.IsNullOrWhiteSpace(item)) throw new ArgumentNullException(nameof(item));
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentNullException(nameof(reason));
            if (string.IsNullOrWhiteSpace(verified)) throw new ArgumentNullException(nameof(verified));
            Kind = kind;
            Operation = operation;
            Table = operation.Table;
            Name = operation.Name;
            Item = item;
            Reason = reason;
            Verified = verified;
            Verification = verification;
        }

        /// <summary>
        /// Declare the removal of a table.
        /// </summary>
        /// <param name="table">Table name.</param>
        /// <param name="item">Plan item or release that removes it.</param>
        /// <param name="reason">Why it is removed.</param>
        /// <param name="verified">How its rows were verified, or why there was nothing to keep.</param>
        /// <param name="verification">Verification to run before the drop, or null.</param>
        /// <returns>The entry.</returns>
        /// <exception cref="ArgumentNullException">A text is missing.</exception>
        /// <exception cref="ArgumentException">The name is not a lower snake case identifier.</exception>
        internal static SchemaRemoval OfTable(string table, string item, string reason, string verified, ISchemaVerification? verification = null)
        {
            return new SchemaRemoval(SchemaRemovalKindEnum.Table, SchemaOperation.DropTable(table), item, reason, verified, verification);
        }

        /// <summary>
        /// Declare the removal of a column, with the indexes and table constraints that use it.
        /// </summary>
        /// <param name="table">Table name.</param>
        /// <param name="column">Column name.</param>
        /// <param name="item">Plan item or release that removes it.</param>
        /// <param name="reason">Why it is removed.</param>
        /// <param name="verified">How its values were verified, or why there was nothing to keep.</param>
        /// <param name="verification">Verification to run before the drop, or null.</param>
        /// <returns>The entry.</returns>
        /// <exception cref="ArgumentNullException">A text is missing.</exception>
        /// <exception cref="ArgumentException">A name is not a lower snake case identifier.</exception>
        internal static SchemaRemoval OfColumn(string table, string column, string item, string reason, string verified, ISchemaVerification? verification = null)
        {
            return new SchemaRemoval(SchemaRemovalKindEnum.Column, SchemaOperation.DropColumn(table, column), item, reason, verified, verification);
        }

        /// <summary>
        /// Declare the removal of an index.
        /// </summary>
        /// <param name="table">Table the index is on.</param>
        /// <param name="index">Index name.</param>
        /// <param name="item">Plan item or release that removes it.</param>
        /// <param name="reason">Why it is removed.</param>
        /// <returns>The entry.</returns>
        /// <exception cref="ArgumentNullException">A text is missing.</exception>
        /// <exception cref="ArgumentException">A name is not a lower snake case identifier.</exception>
        internal static SchemaRemoval OfIndex(string table, string index, string item, string reason)
        {
            return new SchemaRemoval(SchemaRemovalKindEnum.Index, SchemaOperation.DropIndex(table, index), item, reason, "An index holds no rows of its own.", null);
        }

        #endregion
    }
}
