namespace Armada.Onboarding.Admiral
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// An administrator's account that somebody outside its tenant changed (2.0.0). The portal sends the emails.
    /// </summary>
    public class AccountNotice
    {
        /// <summary>
        /// Notice id.
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Tenant id.
        /// </summary>
        public string TenantId { get; set; } = "";

        /// <summary>
        /// Address of the account, before the change.
        /// </summary>
        public string Email { get; set; } = "";

        /// <summary>
        /// What was done.
        /// </summary>
        public AccountChangeEnum Change { get; set; } = AccountChangeEnum.Created;

        /// <summary>
        /// Whether the change came through the portal.
        /// </summary>
        public bool BySignUpService { get; set; } = false;

        /// <summary>
        /// Who is told.
        /// </summary>
        public List<string> Recipients { get; set; } = new List<string>();

        /// <summary>
        /// Until when the account can neither reveal nor lend, or null.
        /// </summary>
        public DateTime? HeldUntilUtc { get; set; } = null;

        /// <summary>
        /// When the change was made.
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    }
}
