namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Payload of a <c>login.changed</c> event: which login changed, how, and its status afterwards. It carries no
    /// credential and no API key. Not thread safe.
    /// </summary>
    public class RuntimeLoginChange
    {
        #region Public-Members

        /// <summary>
        /// Event type of runtime login changes.
        /// </summary>
        public const string EventType = "login.changed";

        /// <summary>
        /// Login (rlg_ prefix).
        /// </summary>
        public string LoginId { get; set; } = "";

        /// <summary>
        /// Tenant of the login.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Owner of the login.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Login name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Login runtime.
        /// </summary>
        public AgentRuntimeEnum Runtime { get; set; } = AgentRuntimeEnum.ClaudeCode;

        /// <summary>
        /// Harbor that hosts the login, or null for the Admiral host.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// What happened.
        /// </summary>
        public RuntimeLoginChangeKindEnum Kind { get; set; } = RuntimeLoginChangeKindEnum.Updated;

        /// <summary>
        /// Status after the change.
        /// </summary>
        public RuntimeLoginStatusEnum Status { get; set; } = RuntimeLoginStatusEnum.Unverified;

        /// <summary>
        /// Captain bound or unbound, for <see cref="RuntimeLoginChangeKindEnum.CaptainBound"/> and
        /// <see cref="RuntimeLoginChangeKindEnum.CaptainUnbound"/>; otherwise null.
        /// </summary>
        public string? CaptainId { get; set; } = null;

        /// <summary>
        /// When the change happened (UTC).
        /// </summary>
        public DateTime ChangedUtc { get; set; } = DateTime.UtcNow;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate an empty change.
        /// </summary>
        public RuntimeLoginChange()
        {
        }

        /// <summary>
        /// Instantiate a change describing <paramref name="login"/>.
        /// </summary>
        /// <param name="login">Login that changed.</param>
        /// <param name="kind">What happened.</param>
        /// <param name="captainId">Captain bound or unbound, or null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="login"/> is null.</exception>
        public RuntimeLoginChange(RuntimeLogin login, RuntimeLoginChangeKindEnum kind, string? captainId = null)
        {
            if (login == null) throw new ArgumentNullException(nameof(login));
            LoginId = login.Id;
            TenantId = login.TenantId;
            UserId = login.UserId;
            Name = login.Name;
            Runtime = login.Runtime;
            HarborId = login.HarborId;
            Kind = kind;
            Status = login.Status;
            CaptainId = captainId;
        }

        #endregion
    }
}
