namespace Armada.Core.Services.Authority
{
    using Armada.Core.Enums;

    /// <summary>
    /// What an authority event carries.
    /// </summary>
    public sealed class AuthorityEventPayload
    {
        /// <summary>
        /// Authority item (aui_), or null.
        /// </summary>
        public string? ItemId { get; set; } = null;

        /// <summary>
        /// Authority kind, or null.
        /// </summary>
        public AuthorityKindEnum? Kind { get; set; } = null;

        /// <summary>
        /// Person the event concerns: the grantor, or the owner in whose name a token approved.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Credential an approval came by (crd_), or null.
        /// </summary>
        public string? CredentialId { get; set; } = null;

        /// <summary>
        /// Kind of approval a lent token gave, or null.
        /// </summary>
        public LendableApprovalEnum? ApprovalKind { get; set; } = null;

        /// <summary>
        /// Tool the approval was given with, or null.
        /// </summary>
        public string? Tool { get; set; } = null;
    }
}
