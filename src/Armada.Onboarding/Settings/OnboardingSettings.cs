namespace Armada.Onboarding.Settings
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json.Serialization;
    using Armada.Onboarding.Enums;

    /// <summary>
    /// Settings of the onboarding service (<c>onboarding.json</c>). Every environment variable listed in
    /// docs/ONBOARDING.md overrides the file; see <see cref="OnboardingSettingsLoader"/>.
    /// </summary>
    public class OnboardingSettings
    {
        #region Public-Members

        /// <summary>
        /// Listener host name. Default <c>*</c> (every interface).
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null or empty.</exception>
        public string Hostname
        {
            get { return _Hostname; }
            set
            {
                if (String.IsNullOrWhiteSpace(value)) throw new ArgumentNullException(nameof(Hostname));
                _Hostname = value.Trim();
            }
        }

        /// <summary>
        /// Listener port. Default 7895, minimum 1, maximum 65535.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside 1 to 65535.</exception>
        public int Port
        {
            get { return _Port; }
            set
            {
                if (value < 1 || value > 65535) throw new ArgumentOutOfRangeException(nameof(Port), "Port must be 1 to 65535.");
                _Port = value;
            }
        }

        /// <summary>
        /// The URL people use to reach the portal; used in email links and to decide whether cookies are
        /// <c>Secure</c> and HSTS is sent (https). Default <c>http://localhost:7895</c>.
        /// </summary>
        /// <exception cref="ArgumentException">The value is not an absolute http or https URL.</exception>
        public string PublicUrl
        {
            get { return _PublicUrl; }
            set
            {
                if (String.IsNullOrWhiteSpace(value) || !Uri.TryCreate(value.Trim(), UriKind.Absolute, out Uri? parsed)
                    || (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps))
                    throw new ArgumentException("PublicUrl must be an absolute http or https URL.", nameof(PublicUrl));
                _PublicUrl = value.Trim().TrimEnd('/');
            }
        }

        /// <summary>
        /// Directory for the SQLite database, the outbox, logs and the generated encryption key. Set by the loader to
        /// the directory of the settings file; not stored in the file.
        /// </summary>
        [JsonIgnore]
        public string DataDirectory { get; set; } = "data";

        /// <summary>
        /// Database settings.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public DatabaseSettings Database
        {
            get { return _Database; }
            set { _Database = value ?? throw new ArgumentNullException(nameof(Database)); }
        }

        /// <summary>
        /// Admirals tenants are provisioned on. The first one accepting sign-ups is the default.
        /// </summary>
        /// <exception cref="ArgumentException">The list is null or empty.</exception>
        public List<AdmiralEntry> Admirals
        {
            get { return _Admirals; }
            set
            {
                if (value == null || value.Count == 0) throw new ArgumentException("At least one Admiral is required.", nameof(Admirals));
                _Admirals = value;
            }
        }

        /// <summary>
        /// Sign-up mode. Default <see cref="SignupModeEnum.CodeRequired"/>.
        /// </summary>
        public SignupModeEnum SignupMode { get; set; } = SignupModeEnum.CodeRequired;

        /// <summary>
        /// Plan given to sign-ups without a code (or with a code that names no plan). Default <c>Free</c>.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null or empty.</exception>
        public string DefaultPlan
        {
            get { return _DefaultPlan; }
            set
            {
                if (String.IsNullOrWhiteSpace(value)) throw new ArgumentNullException(nameof(DefaultPlan));
                _DefaultPlan = value.Trim();
            }
        }

        /// <summary>
        /// The free plan and its limits, always seeded.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public PlanDefinition FreePlan
        {
            get { return _FreePlan; }
            set { _FreePlan = value ?? throw new ArgumentNullException(nameof(FreePlan)); }
        }

        /// <summary>
        /// Email settings.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public EmailSettings Email
        {
            get { return _Email; }
            set { _Email = value ?? throw new ArgumentNullException(nameof(Email)); }
        }

        /// <summary>
        /// Payment provider settings.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public PaymentSettings Payments
        {
            get { return _Payments; }
            set { _Payments = value ?? throw new ArgumentNullException(nameof(Payments)); }
        }

        /// <summary>
        /// GitHub repository (<c>owner/name</c>) whose latest release lists the Harbor installers. Default
        /// <c>jchristn/Armada</c>.
        /// </summary>
        /// <exception cref="ArgumentException">The value is not owner/name.</exception>
        public string GitHubRepository
        {
            get { return _GitHubRepository; }
            set
            {
                if (String.IsNullOrWhiteSpace(value) || value.Trim().Split('/').Length != 2) throw new ArgumentException("GitHubRepository must be owner/name.", nameof(GitHubRepository));
                _GitHubRepository = value.Trim();
            }
        }

        /// <summary>
        /// GitHub API base URL. Default <c>https://api.github.com</c>.
        /// </summary>
        public string GitHubApiUrl { get; set; } = "https://api.github.com";

        /// <summary>
        /// Minutes the Harbor release listing is cached. Default 10, minimum 1, maximum 1440.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside 1 to 1440.</exception>
        public int ReleasesCacheMinutes
        {
            get { return _ReleasesCacheMinutes; }
            set
            {
                if (value < 1 || value > 1440) throw new ArgumentOutOfRangeException(nameof(ReleasesCacheMinutes), "ReleasesCacheMinutes must be 1 to 1440.");
                _ReleasesCacheMinutes = value;
            }
        }

        /// <summary>
        /// App Store link for the mobile app.
        /// </summary>
        public string? AppStoreUrl { get; set; } = null;

        /// <summary>
        /// Google Play link for the mobile app.
        /// </summary>
        public string? PlayStoreUrl { get; set; } = null;

        /// <summary>
        /// Support address: shown in the portal and notified of new support cases.
        /// </summary>
        public string? SupportEmail { get; set; } = null;

        /// <summary>
        /// Portal session lifetime in hours, sliding. Default 12, minimum 1, maximum 720.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside 1 to 720.</exception>
        public int SessionLifetimeHours
        {
            get { return _SessionLifetimeHours; }
            set
            {
                if (value < 1 || value > 720) throw new ArgumentOutOfRangeException(nameof(SessionLifetimeHours), "SessionLifetimeHours must be 1 to 720.");
                _SessionLifetimeHours = value;
            }
        }

        /// <summary>
        /// Rate limits.
        /// </summary>
        /// <exception cref="ArgumentNullException">The value is null.</exception>
        public RateLimitSettings RateLimits
        {
            get { return _RateLimits; }
            set { _RateLimits = value ?? throw new ArgumentNullException(nameof(RateLimits)); }
        }

        /// <summary>
        /// Days between a deletion request and the purge, during which it can be cancelled. Default 14, minimum 0,
        /// maximum 365.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside 0 to 365.</exception>
        public int DeletionGraceDays
        {
            get { return _DeletionGraceDays; }
            set
            {
                if (value < 0 || value > 365) throw new ArgumentOutOfRangeException(nameof(DeletionGraceDays), "DeletionGraceDays must be 0 to 365.");
                _DeletionGraceDays = value;
            }
        }

        /// <summary>
        /// Days a past-due subscription keeps the tenant active before it is suspended. Default 7, minimum 0, maximum
        /// 90.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside 0 to 90.</exception>
        public int PastDueGraceDays
        {
            get { return _PastDueGraceDays; }
            set
            {
                if (value < 0 || value > 90) throw new ArgumentOutOfRangeException(nameof(PastDueGraceDays), "PastDueGraceDays must be 0 to 90.");
                _PastDueGraceDays = value;
            }
        }

        /// <summary>
        /// Largest support attachment in bytes. Default 5 MB, minimum 1 KB, maximum 50 MB.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside 1024 to 52428800.</exception>
        public long AttachmentMaxBytes
        {
            get { return _AttachmentMaxBytes; }
            set
            {
                if (value < 1024 || value > 52428800) throw new ArgumentOutOfRangeException(nameof(AttachmentMaxBytes), "AttachmentMaxBytes must be 1024 to 52428800.");
                _AttachmentMaxBytes = value;
            }
        }

        /// <summary>
        /// Directory holding the built portal (index.html and assets). A relative path is resolved against the
        /// application directory. Default <c>portal</c>.
        /// </summary>
        public string PortalDirectory { get; set; } = "portal";

        /// <summary>
        /// Hours a sign-up verification link stays valid. Default 24, minimum 1, maximum 168.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside 1 to 168.</exception>
        public int VerificationTokenHours
        {
            get { return _VerificationTokenHours; }
            set
            {
                if (value < 1 || value > 168) throw new ArgumentOutOfRangeException(nameof(VerificationTokenHours), "VerificationTokenHours must be 1 to 168.");
                _VerificationTokenHours = value;
            }
        }

        /// <summary>
        /// Minutes a password reset or email change link stays valid. Default 60, minimum 5, maximum 1440.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside 5 to 1440.</exception>
        public int OneTimeTokenMinutes
        {
            get { return _OneTimeTokenMinutes; }
            set
            {
                if (value < 5 || value > 1440) throw new ArgumentOutOfRangeException(nameof(OneTimeTokenMinutes), "OneTimeTokenMinutes must be 5 to 1440.");
                _OneTimeTokenMinutes = value;
            }
        }

        /// <summary>
        /// Days an invitation stays valid. Default 7, minimum 1, maximum 60.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside 1 to 60.</exception>
        public int InvitationDays
        {
            get { return _InvitationDays; }
            set
            {
                if (value < 1 || value > 60) throw new ArgumentOutOfRangeException(nameof(InvitationDays), "InvitationDays must be 1 to 60.");
                _InvitationDays = value;
            }
        }

        /// <summary>
        /// Seconds between background job passes (provisioning retry, dunning, purge). Default 60, minimum 5, maximum
        /// 3600.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside 5 to 3600.</exception>
        public int JobIntervalSeconds
        {
            get { return _JobIntervalSeconds; }
            set
            {
                if (value < 5 || value > 3600) throw new ArgumentOutOfRangeException(nameof(JobIntervalSeconds), "JobIntervalSeconds must be 5 to 3600.");
                _JobIntervalSeconds = value;
            }
        }

        /// <summary>
        /// UTC hour (0 to 23) at which the nightly reconciliation runs. Default 3.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">The value is outside 0 to 23.</exception>
        public int ReconciliationHourUtc
        {
            get { return _ReconciliationHourUtc; }
            set
            {
                if (value < 0 || value > 23) throw new ArgumentOutOfRangeException(nameof(ReconciliationHourUtc), "ReconciliationHourUtc must be 0 to 23.");
                _ReconciliationHourUtc = value;
            }
        }

        /// <summary>
        /// Base64 AES-256 key that encrypts secrets at rest (a pending sign-up's password, Admiral session tokens in
        /// portal sessions). When empty, a key is generated once and kept in the onboarding database, shared by every replica;
        /// set it (or <c>ARMADA_ONBOARDING_ENCRYPTION_KEY</c>) to keep the key out of database backups.
        /// </summary>
        public string? EncryptionKey { get; set; } = null;

        /// <summary>
        /// Log directory, relative to the data directory unless absolute. Default <c>logs</c>.
        /// </summary>
        public string LogDirectory { get; set; } = "logs";

        /// <summary>
        /// Log at debug level. Default false.
        /// </summary>
        public bool DebugLogging { get; set; } = false;

        /// <summary>
        /// Run the background jobs in this process. Default true; turn off for all but one replica if desired (the jobs
        /// are safe to run on several replicas because every claim is a conditional update).
        /// </summary>
        public bool RunJobs { get; set; } = true;

        /// <summary>
        /// The default Admiral: the first that accepts sign-ups, else the first.
        /// </summary>
        [JsonIgnore]
        public AdmiralEntry DefaultAdmiral
        {
            get { return _Admirals.FirstOrDefault(a => a.AcceptingSignups) ?? _Admirals[0]; }
        }

        /// <summary>
        /// Whether the public URL is https.
        /// </summary>
        [JsonIgnore]
        public bool IsHttps
        {
            get { return _PublicUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase); }
        }

        #endregion

        #region Private-Members

        private string _Hostname = "*";
        private int _Port = 7895;
        private string _PublicUrl = "http://localhost:7895";
        private DatabaseSettings _Database = new DatabaseSettings();
        private List<AdmiralEntry> _Admirals = new List<AdmiralEntry> { new AdmiralEntry() };
        private string _DefaultPlan = "Free";
        private PlanDefinition _FreePlan = new PlanDefinition
        {
            Name = "Free",
            DisplayName = "Free",
            Description = "Get started with Armada at no cost.",
            Entitlements = new Models.PlanEntitlements { MaxUsers = 3, MaxCaptains = 4, MaxHarbors = 1, MaxVessels = 10, MaxConcurrentMissions = 2, RetentionDays = 30 }
        };
        private EmailSettings _Email = new EmailSettings();
        private PaymentSettings _Payments = new PaymentSettings();
        private string _GitHubRepository = "jchristn/Armada";
        private int _ReleasesCacheMinutes = 10;
        private int _SessionLifetimeHours = 12;
        private RateLimitSettings _RateLimits = new RateLimitSettings();
        private int _DeletionGraceDays = 14;
        private int _PastDueGraceDays = 7;
        private long _AttachmentMaxBytes = 5L * 1024 * 1024;
        private int _VerificationTokenHours = 24;
        private int _OneTimeTokenMinutes = 60;
        private int _InvitationDays = 7;
        private int _JobIntervalSeconds = 60;
        private int _ReconciliationHourUtc = 3;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Find an Admiral by id.
        /// </summary>
        /// <param name="id">Admiral id.</param>
        /// <returns>The entry, or null.</returns>
        public AdmiralEntry? FindAdmiral(string? id)
        {
            if (String.IsNullOrEmpty(id)) return null;
            return _Admirals.FirstOrDefault(a => String.Equals(a.Id, id, StringComparison.Ordinal));
        }

        #endregion
    }
}
