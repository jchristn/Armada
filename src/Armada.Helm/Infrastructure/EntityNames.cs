namespace Armada.Helm.Infrastructure
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Names by ID, so that a command can say who and what instead of printing IDs. Not thread-safe.
    /// </summary>
    public class EntityNames
    {
        /// <summary>
        /// Names by ID.
        /// </summary>
        public Dictionary<string, string> ById { get; } = new Dictionary<string, string>(StringComparer.Ordinal);

        /// <summary>
        /// The name of an ID; the ID itself when its name could not be read, null for none.
        /// </summary>
        /// <param name="id">ID.</param>
        /// <returns>The name.</returns>
        public string? Of(string? id)
        {
            if (String.IsNullOrEmpty(id)) return null;
            return ById.TryGetValue(id, out string? name) ? name : id;
        }
    }
}
