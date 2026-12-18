namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// An inbox item a person put off.
    /// </summary>
    public sealed class InboxSnooze
    {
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
        /// When it comes back (UTC).
        /// </summary>
        public DateTime UntilUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// When it was put off (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
