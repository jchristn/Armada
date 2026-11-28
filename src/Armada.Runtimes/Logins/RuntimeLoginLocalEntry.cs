namespace Armada.Runtimes.Logins
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// One login on this host as the Harbor app's Logins view shows it (ML-10.2): what probing it here observed, joined with
    /// the Admiral's record when the Admiral tracks it. Never carries a credential. Not thread safe.
    /// </summary>
    public class RuntimeLoginLocalEntry
    {
        #region Public-Members

        /// <summary>
        /// Harness.
        /// </summary>
        public AgentRuntimeEnum Runtime { get; set; } = AgentRuntimeEnum.ClaudeCode;

        /// <summary>
        /// Login mode.
        /// </summary>
        public RuntimeLoginModeEnum Mode { get; set; } = RuntimeLoginModeEnum.HostDefault;

        /// <summary>
        /// Directory on this host, or null for a host default login.
        /// </summary>
        public string? ConfigDirectory { get; set; } = null;

        /// <summary>
        /// The Admiral's login id when it tracks this login, else null.
        /// </summary>
        public string? LoginId { get; set; } = null;

        /// <summary>
        /// The Admiral's name for the login, or null when untracked.
        /// </summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// Whether the Admiral lets new missions start on the login (true when untracked).
        /// </summary>
        public bool Active { get; set; } = true;

        /// <summary>
        /// Status the Admiral last recorded, or null when untracked or unknown.
        /// </summary>
        public RuntimeLoginStatusEnum? AdmiralStatus { get; set; } = null;

        /// <summary>
        /// Detail the Admiral last recorded, or null.
        /// </summary>
        public string? AdmiralStatusDetail { get; set; } = null;

        /// <summary>
        /// Status observed by probing on this host, or null when not probed here yet.
        /// </summary>
        public RuntimeLoginStatusEnum? LocalStatus { get; set; } = null;

        /// <summary>
        /// Detail of the local probe, or null.
        /// </summary>
        public string? LocalStatusDetail { get; set; } = null;

        /// <summary>
        /// Account email (this host's probe first, else the Admiral's record).
        /// </summary>
        public string? AccountEmail { get; set; } = null;

        /// <summary>
        /// Account plan (this host's probe first, else the Admiral's record).
        /// </summary>
        public string? AccountPlan { get; set; } = null;

        /// <summary>
        /// When this host last probed the login, or null.
        /// </summary>
        public DateTime? ProbedUtc { get; set; } = null;

        /// <summary>
        /// Whether the Admiral tracks the login.
        /// </summary>
        public bool IsTracked => !String.IsNullOrEmpty(LoginId);

        /// <summary>
        /// The status to show: the local probe's, else the Admiral's, else Unverified.
        /// </summary>
        public RuntimeLoginStatusEnum Status => LocalStatus ?? AdmiralStatus ?? RuntimeLoginStatusEnum.Unverified;

        /// <summary>
        /// The detail that goes with <see cref="Status"/>.
        /// </summary>
        public string? StatusDetail => LocalStatus.HasValue ? LocalStatusDetail : AdmiralStatusDetail;

        /// <summary>
        /// Whether the login must be signed in again (signed out or expired).
        /// </summary>
        public bool NeedsSignIn => Status == RuntimeLoginStatusEnum.SignedOut || Status == RuntimeLoginStatusEnum.Expired;

        /// <summary>
        /// Whether a signed-out state should raise a warning: the login is one Armada uses (tracked, or a directory of its
        /// own), not merely an installed harness whose default location was never signed in.
        /// </summary>
        public bool WarnsWhenSignedOut => IsTracked || Mode != RuntimeLoginModeEnum.HostDefault;

        /// <summary>
        /// Short label: the Admiral's name, else the account email, else the directory's last segment, else "Host default".
        /// </summary>
        public string Label
        {
            get
            {
                if (!String.IsNullOrWhiteSpace(Name)) return Name!;
                if (!String.IsNullOrWhiteSpace(AccountEmail)) return AccountEmail!;
                if (Mode == RuntimeLoginModeEnum.HostDefault || String.IsNullOrWhiteSpace(ConfigDirectory)) return "Host default";
                string trimmed = ConfigDirectory!.TrimEnd('/', '\\');
                int slash = Math.Max(trimmed.LastIndexOf('/'), trimmed.LastIndexOf('\\'));
                return slash >= 0 && slash < trimmed.Length - 1 ? trimmed.Substring(slash + 1) : trimmed;
            }
        }

        #endregion
    }
}
