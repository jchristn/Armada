namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// What routing needs to know about one runtime login right now: whether it can run work (status and active flag),
    /// how many missions run on it against its limit, whether a provider limit is cooling it down, whether it is an
    /// API-key login, and its token spend over the API-key window. Never carries credentials. Not thread safe.
    /// </summary>
    public class RuntimeLoginRoutingFact
    {
        #region Public-Members

        /// <summary>Runtime login identifier (rlg_ prefix).</summary>
        public string LoginId
        {
            get => _LoginId;
            set
            {
                if (String.IsNullOrWhiteSpace(value)) throw new ArgumentNullException(nameof(LoginId));
                _LoginId = value.Trim();
            }
        }

        /// <summary>Display name of the login, or null when it is not known (for example a login that no longer exists).</summary>
        public string? Name { get; set; } = null;

        /// <summary>
        /// How messages name the login: its name with the id in parentheses, or the id alone when the name is not known.
        /// </summary>
        public string Label => String.IsNullOrWhiteSpace(Name) ? LoginId : Name!.Trim() + " (" + LoginId + ")";

        /// <summary>Last observed status. Default <see cref="RuntimeLoginStatusEnum.SignedIn"/>, which imposes no constraint.</summary>
        public RuntimeLoginStatusEnum Status { get; set; } = RuntimeLoginStatusEnum.SignedIn;

        /// <summary>Whether the login is active. An inactive login runs no new work. Default true.</summary>
        public bool Active { get; set; } = true;

        /// <summary>Missions currently running on any captain bound to this login. Minimum 0. Default 0.</summary>
        public int ActiveMissionCount
        {
            get => _ActiveMissionCount;
            set => _ActiveMissionCount = Math.Max(0, value);
        }

        /// <summary>Maximum concurrent missions across the login's captains, or null for no login-level limit. Minimum 1 when set.</summary>
        public int? MaxConcurrentMissions
        {
            get => _MaxConcurrentMissions;
            set => _MaxConcurrentMissions = value.HasValue ? Math.Max(1, value.Value) : null;
        }

        /// <summary>When set and in the future, a provider limit is cooling the login down and it takes no new work until then.</summary>
        public DateTime? CooldownUntilUtc { get; set; } = null;

        /// <summary>Whether the login authenticates with an API key (it has no plan windows). Default false.</summary>
        public bool IsApiKey { get; set; } = false;

        /// <summary>Tokens spent through the login's API key over the API-key window, or null when unknown or not an API-key login.</summary>
        public long? ApiKeyTokensInWindow { get; set; } = null;

        /// <summary>
        /// Whether the login exists in the routed mission's tenant. A missing or foreign login reports as signed out so its
        /// captains are held rather than run as the host default. Default true.
        /// </summary>
        public bool Exists { get; set; } = true;

        /// <summary>Harbor the login lives on, or null for the Admiral host.</summary>
        public string? HarborId { get; set; } = null;

        /// <summary>
        /// Whether the login's host is a connected Harbor that does not advertise the <c>runtime-logins</c> capability
        /// (a Harbor older than 1.6.0) while the login needs its own directory or key. Such a Harbor cannot launch the
        /// login's captains, so they are held at admission until the Harbor is updated. Default false.
        /// </summary>
        public bool HarborLacksRuntimeLogins { get; set; } = false;

        #endregion

        #region Private-Members

        private string _LoginId = "rlg_unknown";
        private int _ActiveMissionCount = 0;
        private int? _MaxConcurrentMissions = null;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Why the login cannot take new work now, as a stable reason code (LoginSignedOut, LoginInactive,
        /// HarborLacksRuntimeLogins, LoginCooldown, LoginConcurrencyLimit), or null when it can. A missing login is
        /// LoginSignedOut; an inactive (drained) login is LoginInactive.
        /// </summary>
        /// <param name="nowUtc">Current UTC time.</param>
        /// <returns>The reason code, or null.</returns>
        public string? BlockingReason(DateTime nowUtc)
        {
            if (!Exists) return UsageSelectionReasonCodes.LoginSignedOut;
            if (!Active) return UsageSelectionReasonCodes.LoginInactive;
            if (HarborLacksRuntimeLogins) return UsageSelectionReasonCodes.HarborLacksRuntimeLogins;
            if (Status == RuntimeLoginStatusEnum.SignedOut || Status == RuntimeLoginStatusEnum.Expired
                || Status == RuntimeLoginStatusEnum.Unreachable || Status == RuntimeLoginStatusEnum.Error)
                return UsageSelectionReasonCodes.LoginSignedOut;
            if (CooldownUntilUtc.HasValue && CooldownUntilUtc.Value > nowUtc) return UsageSelectionReasonCodes.LoginCooldown;
            if (MaxConcurrentMissions.HasValue && ActiveMissionCount >= MaxConcurrentMissions.Value) return UsageSelectionReasonCodes.LoginConcurrencyLimit;
            return null;
        }

        #endregion
    }
}
