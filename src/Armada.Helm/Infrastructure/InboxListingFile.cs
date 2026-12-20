namespace Armada.Helm.Infrastructure
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// What <c>armada inbox</c> last listed, per Admiral address.
    /// </summary>
    public sealed class InboxListingFile
    {
        /// <summary>
        /// The listed items, by the base URL of the Admiral that listed them.
        /// </summary>
        public Dictionary<string, List<InboxListedItem>> Servers { get; set; } = new Dictionary<string, List<InboxListedItem>>(StringComparer.Ordinal);
    }
}
