namespace Armada.Helm.Infrastructure
{
    using System;

    /// <summary>
    /// One item as <c>armada inbox</c> last listed it on this machine, so that <c>armada inbox answer</c> can tell whether it
    /// changed since.
    /// </summary>
    public sealed class InboxListedItem
    {
        /// <summary>
        /// The ID the list showed, the one <c>armada inbox answer</c> takes.
        /// </summary>
        public string Id { get; set; } = String.Empty;

        /// <summary>
        /// Kind of the item.
        /// </summary>
        public string Kind { get; set; } = String.Empty;

        /// <summary>
        /// When the question that was listed was asked (UTC), or null.
        /// </summary>
        public DateTime? WaitingSinceUtc { get; set; } = null;

        /// <summary>
        /// A hash of what the list showed of the item.
        /// </summary>
        public string Fingerprint { get; set; } = String.Empty;

        /// <summary>
        /// When it was listed (UTC).
        /// </summary>
        public DateTime ListedUtc { get; set; } = DateTime.UtcNow;
    }
}
