namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// An objective and the conversations it links once its planning and refinement sessions are one list (migration 221).
    /// </summary>
    internal sealed class ObjectiveLists
    {
        /// <summary>
        /// Objective identifier.
        /// </summary>
        internal string Id { get; }

        /// <summary>
        /// The conversations, in the order they were first linked.
        /// </summary>
        internal List<string> Ids { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="id">Objective identifier.</param>
        /// <param name="ids">Conversation identifiers.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        internal ObjectiveLists(string id, List<string> ids)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Ids = ids ?? throw new ArgumentNullException(nameof(ids));
        }
    }
}
