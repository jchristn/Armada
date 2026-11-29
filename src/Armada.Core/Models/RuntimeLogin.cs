namespace Armada.Core.Models
{
    using System;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;

    /// <summary>
    /// One vendor account on one host for one harness runtime: where its credentials live on that host (the Admiral host
    /// when <see cref="HarborId"/> is null, otherwise that Harbor) and what Armada last observed about it. Armada never
    /// stores OAuth tokens or API keys here; an API key lives on the login's host and only a preview is kept.
    /// Not thread safe.
    /// </summary>
    public class RuntimeLogin
    {
        #region Public-Members

        /// <summary>
        /// Most characters allowed in <see cref="Name"/> (64).
        /// </summary>
        public const int MaxNameLength = 64;

        /// <summary>
        /// Unique identifier (rlg_ prefix).
        /// </summary>
        public string Id
        {
            get => _Id;
            set
            {
                if (String.IsNullOrEmpty(value)) throw new ArgumentNullException(nameof(Id));
                _Id = value;
            }
        }

        /// <summary>
        /// Tenant identifier.
        /// </summary>
        public string? TenantId { get; set; } = null;

        /// <summary>
        /// Owning user identifier.
        /// </summary>
        public string? UserId { get; set; } = null;

        /// <summary>
        /// Display name, 1 to 64 characters, unique per tenant, host and runtime. An email-shaped name is used as a
        /// browser hint at sign-in.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null or empty.</exception>
        /// <exception cref="ArgumentOutOfRangeException">The value is longer than <see cref="MaxNameLength"/>.</exception>
        public string Name
        {
            get => _Name;
            set
            {
                if (String.IsNullOrWhiteSpace(value)) throw new ArgumentNullException(nameof(Name));
                string trimmed = value.Trim();
                if (trimmed.Length > MaxNameLength)
                    throw new ArgumentOutOfRangeException(nameof(Name), "Name must be at most " + MaxNameLength + " characters.");
                _Name = trimmed;
            }
        }

        /// <summary>
        /// Harness runtime this login authenticates. Default <see cref="AgentRuntimeEnum.ClaudeCode"/>.
        /// </summary>
        public AgentRuntimeEnum Runtime { get; set; } = AgentRuntimeEnum.ClaudeCode;

        /// <summary>
        /// Harbor that hosts the login (hbr_ prefix), or null for the Admiral host.
        /// </summary>
        public string? HarborId
        {
            get => _HarborId;
            set => _HarborId = String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Host label for display: the Harbor's name, or "Admiral" for the Admiral host (the Harbor id when the Harbor no
        /// longer exists). Set on every list, enumerate and read response; never persisted, and ignored on input.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? HostName { get; set; } = null;

        /// <summary>
        /// Operating system of the login's host, as last reported by that host.
        /// </summary>
        public HostPlatformEnum HostPlatform { get; set; } = HostPlatformEnum.Unknown;

        /// <summary>
        /// How the login authenticates. Default <see cref="RuntimeLoginModeEnum.ConfigDirectory"/>.
        /// </summary>
        public RuntimeLoginModeEnum Mode { get; set; } = RuntimeLoginModeEnum.ConfigDirectory;

        /// <summary>
        /// Config directory on the login's host, written in that host's form and resolved only there. Required for
        /// <see cref="RuntimeLoginModeEnum.ConfigDirectory"/> and <see cref="RuntimeLoginModeEnum.ApiKey"/> once the host
        /// has created it; null for <see cref="RuntimeLoginModeEnum.HostDefault"/>.
        /// </summary>
        public string? ConfigDirectory
        {
            get => _ConfigDirectory;
            set => _ConfigDirectory = String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        /// <summary>
        /// Whether an API key is stored on the login's host. Never the key itself.
        /// </summary>
        public bool HasApiKey { get; set; } = false;

        /// <summary>
        /// Last four characters of the API key, for recognition only. Null when there is no key.
        /// </summary>
        public string? ApiKeyPreview
        {
            get => _ApiKeyPreview;
            set => _ApiKeyPreview = String.IsNullOrEmpty(value) ? null : (value.Length > 4 ? value.Substring(value.Length - 4) : value);
        }

        /// <summary>
        /// When the API key was last set, or null.
        /// </summary>
        public DateTime? ApiKeyUpdatedUtc { get; set; } = null;

        /// <summary>
        /// Write-only API key input accepted on create and update. Never serialized in responses (the property is left
        /// out of every REST, MCP, WebSocket and SDK body, not written as null) and never persisted by the Admiral; the
        /// server forwards it to the login's host and keeps only <see cref="ApiKeyPreview"/>.
        /// </summary>
        [JsonPropertyName("apiKey")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ApiKeyInput
        {
            get => null;
            set => _ApiKeyInput = String.IsNullOrEmpty(value) ? null : value;
        }

        /// <summary>
        /// Account email reported by the harness, or null when unknown.
        /// </summary>
        public string? AccountEmail { get; set; } = null;

        /// <summary>
        /// Account organization reported by the harness, or null.
        /// </summary>
        public string? AccountOrganization { get; set; } = null;

        /// <summary>
        /// Plan reported by the harness (for example a subscription tier), or null.
        /// </summary>
        public string? AccountPlan { get; set; } = null;

        /// <summary>
        /// Last observed status. Default <see cref="RuntimeLoginStatusEnum.Unverified"/>.
        /// </summary>
        public RuntimeLoginStatusEnum Status { get; set; } = RuntimeLoginStatusEnum.Unverified;

        /// <summary>
        /// Operator-facing detail for <see cref="Status"/>, or null.
        /// </summary>
        public string? StatusDetail { get; set; } = null;

        /// <summary>
        /// When the sign-in expires, if the harness reports it.
        /// </summary>
        public DateTime? LoginExpiresUtc { get; set; } = null;

        /// <summary>
        /// When a check of the login last completed (it found the login signed in, signed out or expired), or null. A
        /// probe that could not reach the host or failed does not change it.
        /// </summary>
        public DateTime? LastVerifiedUtc { get; set; } = null;

        /// <summary>
        /// When a sign-in was last renewed by Armada, or null.
        /// </summary>
        public DateTime? LastRenewedUtc { get; set; } = null;

        /// <summary>
        /// When the login's host last attempted to renew the sign-in (successfully or not), or null.
        /// </summary>
        public DateTime? LastRenewalAttemptUtc { get; set; } = null;

        /// <summary>
        /// Result of the last renewal attempt, or null when none was attempted.
        /// </summary>
        public RuntimeLoginRenewalOutcomeEnum? LastRenewalOutcome { get; set; } = null;

        /// <summary>
        /// Consecutive failed renewal attempts (Failed or Rejected), reset to zero by a successful renewal. Never negative.
        /// </summary>
        public int RenewalFailureStreak
        {
            get => _RenewalFailureStreak;
            set => _RenewalFailureStreak = value < 0 ? 0 : value;
        }

        /// <summary>
        /// Most missions running at once across every captain bound to this login. Null is unlimited; otherwise 1 to 64.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside 1 to 64.</exception>
        public int? MaxConcurrentMissions
        {
            get => _MaxConcurrentMissions;
            set
            {
                if (value != null && (value < 1 || value > 64))
                    throw new ArgumentOutOfRangeException(nameof(MaxConcurrentMissions), "MaxConcurrentMissions must be null or 1 to 64.");
                _MaxConcurrentMissions = value;
            }
        }

        /// <summary>
        /// Free-form operator notes, or null.
        /// </summary>
        public string? Notes { get; set; } = null;

        /// <summary>
        /// Whether the login can be used. Default true.
        /// </summary>
        public bool Active { get; set; } = true;

        /// <summary>
        /// Creation timestamp (UTC).
        /// </summary>
        public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Last update timestamp (UTC).
        /// </summary>
        public DateTime LastUpdateUtc { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Compact usage of the login (five-hour and weekly percent used, reset times, band and freshness), set only on
        /// list and enumerate responses that ask for it with <c>IncludeUsage</c>; omitted otherwise. Never persisted.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public RuntimeLoginUsageSummary? Usage { get; set; } = null;

        #endregion

        #region Private-Members

        private string _Id = Constants.IdGenerator.GenerateKSortable(Constants.RuntimeLoginIdPrefix, 24);
        private string _Name = "Login";
        private string? _HarborId = null;
        private string? _ConfigDirectory = null;
        private string? _ApiKeyPreview = null;
        private string? _ApiKeyInput = null;
        private int? _MaxConcurrentMissions = null;
        private int _RenewalFailureStreak = 0;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Take the write-only API key supplied on the request, clearing it from this instance. Returns null when none was
        /// supplied. Callers forward the key to the login's host and never persist it.
        /// </summary>
        public string? TakeApiKeyInput()
        {
            string? key = _ApiKeyInput;
            _ApiKeyInput = null;
            return key;
        }

        #endregion
    }
}
