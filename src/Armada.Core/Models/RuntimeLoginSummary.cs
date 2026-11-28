namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Short read-only view of the runtime login a captain runs as, expanded on captain reads (ML-6.2): name, runtime,
    /// host, account email (shown per <c>RuntimeLogins.IdentityDisplay</c>) and status. Never carries a credential. Not
    /// thread safe.
    /// </summary>
    public class RuntimeLoginSummary
    {
        /// <summary>
        /// Login identifier (rlg_ prefix).
        /// </summary>
        public string Id { get; set; } = "";

        /// <summary>
        /// Display name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Harness the login belongs to.
        /// </summary>
        public AgentRuntimeEnum Runtime { get; set; } = AgentRuntimeEnum.ClaudeCode;

        /// <summary>
        /// Harbor the login lives on, or null for the Admiral host.
        /// </summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// Host label: the Harbor's name, or "Admiral" for the Admiral host.
        /// </summary>
        public string HostName { get; set; } = "Admiral";

        /// <summary>
        /// How the login authenticates.
        /// </summary>
        public RuntimeLoginModeEnum Mode { get; set; } = RuntimeLoginModeEnum.ConfigDirectory;

        /// <summary>
        /// Account email as the identity display setting allows (full, or masked such as <c>p***@example.com</c>), or null
        /// when unknown.
        /// </summary>
        public string? AccountEmail { get; set; } = null;

        /// <summary>
        /// Last observed status.
        /// </summary>
        public RuntimeLoginStatusEnum Status { get; set; } = RuntimeLoginStatusEnum.Unverified;

        /// <summary>
        /// Whether the login accepts new missions. False while drained or disabled.
        /// </summary>
        public bool Active { get; set; } = true;

        /// <summary>
        /// Build a summary from a login, applying the identity display rule.
        /// </summary>
        /// <param name="login">Login.</param>
        /// <param name="display">Identity display setting.</param>
        /// <param name="hostName">Host label, or null for the Harbor id or "Admiral".</param>
        /// <returns>The summary.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="login"/> is null.</exception>
        public static RuntimeLoginSummary From(RuntimeLogin login, RuntimeLoginIdentityDisplayEnum display, string? hostName = null)
        {
            ArgumentNullException.ThrowIfNull(login);
            return new RuntimeLoginSummary
            {
                Id = login.Id,
                Name = login.Name,
                Runtime = login.Runtime,
                HarborId = login.HarborId,
                HostName = String.IsNullOrWhiteSpace(hostName) ? (login.HarborId ?? "Admiral") : hostName,
                Mode = login.Mode,
                AccountEmail = Armada.Core.Services.RuntimeLoginIdentityMask.Display(login.AccountEmail, display),
                Status = login.Status,
                Active = login.Active
            };
        }
    }
}
