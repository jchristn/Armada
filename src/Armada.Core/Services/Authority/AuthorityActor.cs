namespace Armada.Core.Services.Authority
{
    using System.Collections.Generic;
    using Armada.Core.Models;

    /// <summary>
    /// The employee a run belongs to, with what it holds.
    /// </summary>
    internal sealed class AuthorityActor
    {
        internal string TenantId { get; set; } = "";

        internal Employee? Employee { get; set; } = null;

        internal Mission? Mission { get; set; } = null;

        internal string? MissionId { get; set; } = null;

        internal string? ConversationId { get; set; } = null;

        internal string? LineageId { get; set; } = null;

        internal List<AuthorityItem> Items { get; set; } = new List<AuthorityItem>();

        // Whether it directs others, holds an authority, or runs a turn or a conversation.
        internal bool Directs { get; set; } = false;
    }
}
