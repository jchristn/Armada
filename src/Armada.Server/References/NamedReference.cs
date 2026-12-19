namespace Armada.Server.References
{
    using System;

    /// <summary>
    /// A record that a request names: the field, the kind of record the field takes, and the id that was sent.
    /// </summary>
    internal sealed class NamedReference
    {
        /// <summary>
        /// Path of the field, without places in lists.
        /// </summary>
        internal string Field { get; }

        /// <summary>
        /// Kind of record.
        /// </summary>
        internal ReferenceKindEnum Kind { get; }

        /// <summary>
        /// Id as sent.
        /// </summary>
        internal string Id { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="field">Path of the field.</param>
        /// <param name="kind">Kind of record.</param>
        /// <param name="id">Id as sent.</param>
        /// <exception cref="ArgumentNullException">The field or the id is missing.</exception>
        internal NamedReference(string field, ReferenceKindEnum kind, string id)
        {
            Field = field ?? throw new ArgumentNullException(nameof(field));
            Kind = kind;
            Id = id ?? throw new ArgumentNullException(nameof(id));
        }
    }
}
