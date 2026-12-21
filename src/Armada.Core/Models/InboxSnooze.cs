namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// An inbox item a person put off.
    /// </summary>
    public sealed class InboxSnooze
    {
        /// <summary>
        /// The time of an item that was dismissed for good: it never comes back. Both providers can store it.
        /// </summary>
        public static readonly DateTime Never = new DateTime(9999, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>
        /// Person.
        /// </summary>
        public string UserId { get; set; } = "";

        /// <summary>
        /// Tenant.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Id of the item.
        /// </summary>
        public string EntityId { get; set; } = "";

        /// <summary>
        /// Kind of the item.
        /// </summary>
        public string Kind { get; set; } = "";

        /// <summary>
        /// When it comes back (UTC), or <see cref="Never"/>.
        /// </summary>
        public DateTime UntilUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it was put off (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
