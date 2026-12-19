namespace Armada.Core.Services.Chat
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// One thing an employee said or did, as a team feed shows it (AG-16.7).
    /// </summary>
    internal sealed class ChatFeedItem
    {
        internal string TenantId { get; init; } = String.Empty;

        /// <summary>
        /// What it is, with its id and state, so that each is shown once.
        /// </summary>
        internal string Key { get; init; } = String.Empty;

        internal string? LineageId { get; init; } = null;

        /// <summary>
        /// The employee that speaks, or null for a person or for Armada.
        /// </summary>
        internal string? EmployeeId { get; init; } = null;

        /// <summary>
        /// Who speaks when that is no employee.
        /// </summary>
        internal string? PersonName { get; init; } = null;

        /// <summary>
        /// Everybody it concerns, the speaker among them.
        /// </summary>
        internal List<string?> Concerns { get; init; } = new List<string?>();

        /// <summary>
        /// Names the piece of work when this is its first item.
        /// </summary>
        internal string Subject { get; init; } = String.Empty;

        internal string Text { get; init; } = String.Empty;

        internal string? MessageThreadId { get; init; } = null;

        internal DateTime CreatedUtc { get; init; } = DateTime.UtcNow;
    }
}
