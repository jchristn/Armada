namespace Armada.Core.Services.Authority
{
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The fields of one mission of a dispatch that ask for an authority.
    /// </summary>
    internal sealed class AuthorityToolMission
    {
        public string? RequestedCaptainId { get; set; } = null;

        public CaptainTarget? CaptainTarget { get; set; } = null;

        public CaptainTierEnum? Tier { get; set; } = null;

        public WorkspaceKindEnum? WorkspaceKind { get; set; } = null;
    }
}
