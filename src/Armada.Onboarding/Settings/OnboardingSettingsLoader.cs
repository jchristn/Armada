namespace Armada.Onboarding.Settings
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Text.Json;
    using Armada.Onboarding.Enums;

    /// <summary>
    /// Loads <c>onboarding.json</c>, writes a default file (without secrets) on first run, and applies the
    /// environment variable overrides.
    /// </summary>
    public static class OnboardingSettingsLoader
    {
        #region Public-Members

        /// <summary>Settings file path.</summary>
        public const string SettingsVariable = "ARMADA_ONBOARDING_SETTINGS";
        /// <summary>Default Admiral base URL.</summary>
        public const string AdmiralUrlVariable = "ARMADA_ONBOARDING_ADMIRAL_URL";
        /// <summary>Default Admiral sysadmin bearer token.</summary>
        public const string AdmiralTokenVariable = "ARMADA_ONBOARDING_ADMIRAL_TOKEN";
        /// <summary>Database type (Sqlite or Postgresql).</summary>
        public const string DbTypeVariable = "ARMADA_ONBOARDING_DB_TYPE";
        /// <summary>Database connection string.</summary>
        public const string DbConnectionVariable = "ARMADA_ONBOARDING_DB_CONNECTION";
        /// <summary>Public URL.</summary>
        public const string PublicUrlVariable = "ARMADA_ONBOARDING_PUBLIC_URL";
        /// <summary>SMTP host.</summary>
        public const string SmtpHostVariable = "ARMADA_ONBOARDING_SMTP_HOST";
        /// <summary>SMTP port.</summary>
        public const string SmtpPortVariable = "ARMADA_ONBOARDING_SMTP_PORT";
        /// <summary>SMTP user name.</summary>
        public const string SmtpUsernameVariable = "ARMADA_ONBOARDING_SMTP_USERNAME";
        /// <summary>SMTP password.</summary>
        public const string SmtpPasswordVariable = "ARMADA_ONBOARDING_SMTP_PASSWORD";
        /// <summary>SMTP from address.</summary>
        public const string SmtpFromVariable = "ARMADA_ONBOARDING_SMTP_FROM";
        /// <summary>Payment provider secret key.</summary>
        public const string PaymentSecretKeyVariable = "ARMADA_ONBOARDING_PAYMENT_SECRET_KEY";
        /// <summary>Payment provider publishable key.</summary>
        public const string PaymentPublishableKeyVariable = "ARMADA_ONBOARDING_PAYMENT_PUBLISHABLE_KEY";
        /// <summary>Payment webhook signing secret.</summary>
        public const string PaymentWebhookSecretVariable = "ARMADA_ONBOARDING_PAYMENT_WEBHOOK_SECRET";
        /// <summary>First staff account email (seeded on an empty database).</summary>
        public const string StaffEmailVariable = "ARMADA_ONBOARDING_STAFF_EMAIL";
        /// <summary>First staff account password (seeded on an empty database).</summary>
        public const string StaffPasswordVariable = "ARMADA_ONBOARDING_STAFF_PASSWORD";
        /// <summary>At-rest encryption key (base64, 32 bytes).</summary>
        public const string EncryptionKeyVariable = "ARMADA_ONBOARDING_ENCRYPTION_KEY";
        /// <summary>Listener host name.</summary>
        public const string HostnameVariable = "ARMADA_ONBOARDING_HOSTNAME";
        /// <summary>Listener port.</summary>
        public const string PortVariable = "ARMADA_ONBOARDING_PORT";
        /// <summary>Admiral URL shown to people (app and Harbor), when it differs from the internal URL.</summary>
        public const string AdmiralPublicUrlVariable = "ARMADA_ONBOARDING_ADMIRAL_PUBLIC_URL";
        /// <summary>Sign-up mode (Closed, CodeRequired, Open).</summary>
        public const string SignupModeVariable = "ARMADA_ONBOARDING_SIGNUP_MODE";
        /// <summary>Default plan name.</summary>
        public const string DefaultPlanVariable = "ARMADA_ONBOARDING_DEFAULT_PLAN";
        /// <summary>Free plan definition (JSON object, as FreePlan in the file).</summary>
        public const string FreePlanVariable = "ARMADA_ONBOARDING_FREE_PLAN";
        /// <summary>Paid plans (JSON array, as Payments.PaidPlans in the file).</summary>
        public const string PaidPlansVariable = "ARMADA_ONBOARDING_PAID_PLANS";
        /// <summary>Support email.</summary>
        public const string SupportEmailVariable = "ARMADA_ONBOARDING_SUPPORT_EMAIL";
        /// <summary>App Store link.</summary>
        public const string AppStoreUrlVariable = "ARMADA_ONBOARDING_APP_STORE_URL";
        /// <summary>Google Play link.</summary>
        public const string PlayStoreUrlVariable = "ARMADA_ONBOARDING_PLAY_STORE_URL";
        /// <summary>GitHub repository for Harbor releases.</summary>
        public const string GitHubRepositoryVariable = "ARMADA_ONBOARDING_GITHUB_REPOSITORY";
        /// <summary>Deletion grace days.</summary>
        public const string DeletionGraceDaysVariable = "ARMADA_ONBOARDING_DELETION_GRACE_DAYS";
        /// <summary>Past-due grace days.</summary>
        public const string PastDueGraceDaysVariable = "ARMADA_ONBOARDING_PAST_DUE_GRACE_DAYS";
        /// <summary>Session lifetime hours.</summary>
        public const string SessionHoursVariable = "ARMADA_ONBOARDING_SESSION_HOURS";
        /// <summary>Whether this replica runs the background jobs (true or false).</summary>
        public const string RunJobsVariable = "ARMADA_ONBOARDING_RUN_JOBS";
        /// <summary>Debug logging (true or false).</summary>
        public const string DebugVariable = "ARMADA_ONBOARDING_DEBUG";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Resolve the settings file path: the explicit path, else <see cref="SettingsVariable"/>, else
        /// <c>data/onboarding.json</c> next to the binary (<c>/app/data/onboarding.json</c> in the container).
        /// </summary>
        /// <param name="explicitPath">Path from the command line, or null.</param>
        /// <returns>Absolute path.</returns>
        public static string ResolvePath(string? explicitPath)
        {
            if (!String.IsNullOrWhiteSpace(explicitPath)) return Path.GetFullPath(explicitPath);
            string? fromEnv = Environment.GetEnvironmentVariable(SettingsVariable);
            if (!String.IsNullOrWhiteSpace(fromEnv)) return Path.GetFullPath(fromEnv);
            return Path.Combine(AppContext.BaseDirectory, "data", "onboarding.json");
        }

        /// <summary>
        /// Load settings: write the defaults to the file if it is missing, read it, set the data directory, and apply
        /// the process environment overrides.
        /// </summary>
        /// <param name="explicitPath">Path from the command line, or null.</param>
        /// <returns>Settings.</returns>
        /// <exception cref="InvalidDataException">The file is not valid settings JSON.</exception>
        public static OnboardingSettings Load(string? explicitPath)
        {
            string path = ResolvePath(explicitPath);
            string directory = Path.GetDirectoryName(path) ?? AppContext.BaseDirectory;
            Directory.CreateDirectory(directory);
            if (!File.Exists(path))
            {
                File.WriteAllText(path, JsonSerializer.Serialize(new OnboardingSettings(), OnboardingJson.Indented));
            }

            OnboardingSettings? settings;
            try
            {
                settings = JsonSerializer.Deserialize<OnboardingSettings>(File.ReadAllText(path), OnboardingJson.Options);
            }
            catch (JsonException e)
            {
                throw new InvalidDataException("Settings file " + path + " is not valid: " + e.Message, e);
            }
            catch (ArgumentException e)
            {
                throw new InvalidDataException("Settings file " + path + " has an invalid value: " + e.Message, e);
            }

            if (settings == null) throw new InvalidDataException("Settings file " + path + " is empty.");
            settings.DataDirectory = directory;
            ApplyEnvironment(settings, Environment.GetEnvironmentVariable);
            ResolvePaths(settings);
            return settings;
        }

        /// <summary>
        /// Apply environment overrides.
        /// </summary>
        /// <param name="settings">Settings to change.</param>
        /// <param name="read">Reads a variable (null when unset).</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="InvalidDataException">A variable has an invalid value.</exception>
        public static void ApplyEnvironment(OnboardingSettings settings, Func<string, string?> read)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(read);
            try
            {
                AdmiralEntry admiral = settings.DefaultAdmiral;
                string? value;
                if (Has(read, AdmiralUrlVariable, out value)) admiral.BaseUrl = value!;
                if (Has(read, AdmiralTokenVariable, out value)) admiral.SysadminToken = value;
                if (Has(read, DbTypeVariable, out value))
                {
                    if (!Enum.TryParse<DatabaseTypeEnum>(value, true, out DatabaseTypeEnum dbType)) throw new InvalidDataException(DbTypeVariable + " must be Sqlite or Postgresql.");
                    settings.Database.Type = dbType;
                }
                if (Has(read, DbConnectionVariable, out value)) settings.Database.ConnectionString = value!;
                if (Has(read, PublicUrlVariable, out value)) settings.PublicUrl = value!;
                if (Has(read, SmtpHostVariable, out value)) settings.Email.SmtpHost = value;
                if (Has(read, SmtpPortVariable, out value)) settings.Email.SmtpPort = Number(value, SmtpPortVariable);
                if (Has(read, SmtpUsernameVariable, out value)) settings.Email.SmtpUsername = value;
                if (Has(read, SmtpPasswordVariable, out value)) settings.Email.SmtpPassword = value;
                if (Has(read, SmtpFromVariable, out value)) settings.Email.From = value!;
                if (Has(read, PaymentSecretKeyVariable, out value)) settings.Payments.SecretKey = value;
                if (Has(read, PaymentPublishableKeyVariable, out value)) settings.Payments.PublishableKey = value;
                if (Has(read, PaymentWebhookSecretVariable, out value)) settings.Payments.WebhookSecret = value;
                if (Has(read, EncryptionKeyVariable, out value)) settings.EncryptionKey = value;
                if (Has(read, HostnameVariable, out value)) settings.Hostname = value!;
                if (Has(read, PortVariable, out value)) settings.Port = Number(value, PortVariable);
                if (Has(read, AdmiralPublicUrlVariable, out value)) admiral.PublicUrl = value;
                if (Has(read, SignupModeVariable, out value))
                {
                    if (!Enum.TryParse<SignupModeEnum>(value, true, out SignupModeEnum mode)) throw new InvalidDataException(SignupModeVariable + " must be Closed, CodeRequired or Open.");
                    settings.SignupMode = mode;
                }
                if (Has(read, DefaultPlanVariable, out value)) settings.DefaultPlan = value!;
                if (Has(read, FreePlanVariable, out value)) settings.FreePlan = Json<PlanDefinition>(value!, FreePlanVariable);
                if (Has(read, PaidPlansVariable, out value)) settings.Payments.PaidPlans = Json<List<PlanDefinition>>(value!, PaidPlansVariable);
                if (Has(read, SupportEmailVariable, out value)) settings.SupportEmail = value;
                if (Has(read, AppStoreUrlVariable, out value)) settings.AppStoreUrl = value;
                if (Has(read, PlayStoreUrlVariable, out value)) settings.PlayStoreUrl = value;
                if (Has(read, GitHubRepositoryVariable, out value)) settings.GitHubRepository = value!;
                if (Has(read, DeletionGraceDaysVariable, out value)) settings.DeletionGraceDays = Number(value, DeletionGraceDaysVariable);
                if (Has(read, PastDueGraceDaysVariable, out value)) settings.PastDueGraceDays = Number(value, PastDueGraceDaysVariable);
                if (Has(read, SessionHoursVariable, out value)) settings.SessionLifetimeHours = Number(value, SessionHoursVariable);
                if (Has(read, RunJobsVariable, out value)) settings.RunJobs = Flag(value, RunJobsVariable);
                if (Has(read, DebugVariable, out value)) settings.DebugLogging = Flag(value, DebugVariable);
            }
            catch (ArgumentException e)
            {
                throw new InvalidDataException("Invalid environment override: " + e.Message, e);
            }
        }

        /// <summary>
        /// Resolve relative paths (SQLite file, outbox, logs) against the data directory.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <exception cref="ArgumentNullException">The settings are null.</exception>
        public static void ResolvePaths(OnboardingSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);
            if (settings.Database.Type == DatabaseTypeEnum.Sqlite)
            {
                Microsoft.Data.Sqlite.SqliteConnectionStringBuilder builder = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(settings.Database.ConnectionString);
                if (!String.IsNullOrEmpty(builder.DataSource) && builder.DataSource != ":memory:" && !Path.IsPathRooted(builder.DataSource))
                {
                    builder.DataSource = Path.Combine(settings.DataDirectory, builder.DataSource);
                    settings.Database.ConnectionString = builder.ToString();
                }
            }

            if (!Path.IsPathRooted(settings.Email.OutboxDirectory)) settings.Email.OutboxDirectory = Path.Combine(settings.DataDirectory, settings.Email.OutboxDirectory);
            if (!Path.IsPathRooted(settings.LogDirectory)) settings.LogDirectory = Path.Combine(settings.DataDirectory, settings.LogDirectory);
            if (!Path.IsPathRooted(settings.PortalDirectory)) settings.PortalDirectory = Path.Combine(AppContext.BaseDirectory, settings.PortalDirectory);
        }

        #endregion

        #region Private-Methods

        private static int Number(string? value, string name)
        {
            if (!Int32.TryParse(value, out int number)) throw new InvalidDataException(name + " must be a number.");
            return number;
        }

        private static bool Flag(string? value, string name)
        {
            if (!Boolean.TryParse(value, out bool flag)) throw new InvalidDataException(name + " must be true or false.");
            return flag;
        }

        private static T Json<T>(string value, string name)
        {
            try
            {
                T? parsed = JsonSerializer.Deserialize<T>(value, OnboardingJson.Options);
                if (parsed == null) throw new InvalidDataException(name + " is empty.");
                return parsed;
            }
            catch (JsonException e)
            {
                throw new InvalidDataException(name + " is not valid JSON: " + e.Message, e);
            }
        }

        private static bool Has(Func<string, string?> read, string name, out string? value)
        {
            value = read(name);
            if (String.IsNullOrWhiteSpace(value)) return false;
            value = value.Trim();
            return true;
        }

        #endregion
    }
}
