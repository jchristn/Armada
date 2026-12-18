namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The record that somebody outside a tenant changed the account of one of its administrators. Until
    /// <see cref="HeldUntilUtc"/> the account can neither reveal a token nor lend an approval.
    /// </summary>
    public class AccountNotice
    {
        /// <summary>
        /// Event raised when such a change was made.
        /// </summary>
        public const string EventType = "account.changed_from_outside";

        /// <summary>
        /// Unique identifier (prefix: acn_).
        /// </summary>
        public string Id { get; set; } = Constants.IdGenerator.GenerateKSortable(Constants.AccountNoticeIdPrefix, 24);

        /// <summary>
        /// Tenant of the account.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// The account that was changed.
        /// </summary>
        public string UserId { get; set; } = "";

        /// <summary>
        /// Address of the account. When the address itself changed, the one before.
        /// </summary>
        public string Email { get; set; } = "";

        /// <summary>
        /// What was done.
        /// </summary>
        public AccountChangeEnum Change { get; set; } = AccountChangeEnum.Created;

        /// <summary>
        /// The user whose credential made the change.
        /// </summary>
        public string? ChangedByUserId { get; set; } = null;

        /// <summary>
        /// Whether the sign-up service made the change, as it does for a password reset by email and an accepted invitation.
        /// </summary>
        public bool BySignUpService { get; set; } = false;

        /// <summary>
        /// Who is told by email: the account's address and the tenant's other administrators, as they were before the change.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<string> Recipients { get; set; } = new List<string>();

        /// <summary>
        /// Until when the account is held back, or null when it is not.
        /// </summary>
        public DateTime? HeldUntilUtc { get; set; } = null;

        /// <summary>
        /// When the emails were sent, or null when they were not.
        /// </summary>
        public DateTime? SentUtc { get; set; } = null;

        /// <summary>
        /// When the change was made, in UTC.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
