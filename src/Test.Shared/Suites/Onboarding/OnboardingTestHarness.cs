namespace Test.Shared.Suites.Onboarding
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Net;
    using System.Net.Http;
    using System.Text.RegularExpressions;
    using System.Threading.Tasks;
    using Armada.Onboarding;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Database;
    using Armada.Onboarding.Email;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Payments;
    using Armada.Onboarding.Services;
    using Armada.Onboarding.Settings;
    using SyslogLogging;
    using Test.Shared.Infrastructure;

    /// <summary>
    /// A complete onboarding service over a temporary SQLite database, a fake Admiral, an outbox for email, a settable
    /// clock and (optionally) a fake payment provider. Can also host the HTTP server on a free port.
    /// </summary>
    public sealed class OnboardingTestHarness : IAsyncDisposable
    {
        #region Public-Members

        /// <summary>Settings.</summary>
        public OnboardingSettings Settings { get; }

        /// <summary>Fake Admiral.</summary>
        public FakeAdmiralGateway Admiral { get; } = new FakeAdmiralGateway();

        /// <summary>Fake payments, or null when billing is off.</summary>
        public FakePaymentProvider? Payments { get; }

        /// <summary>Email outbox.</summary>
        public OutboxEmailSender Outbox { get; }

        /// <summary>Clock.</summary>
        public SettableTimeProvider Time { get; } = new SettableTimeProvider();

        /// <summary>Database.</summary>
        public OnboardingDatabase Database { get; }

        /// <summary>Services.</summary>
        public OnboardingServices Services { get; private set; } = null!;

        /// <summary>Server, when started.</summary>
        public OnboardingServer? Server { get; private set; } = null;

        /// <summary>Base URL of the server, when started.</summary>
        public string BaseUrl { get; private set; } = "";

        #endregion

        #region Private-Members

        private readonly string _Directory;

        #endregion

        #region Constructors-and-Factories

        private OnboardingTestHarness(bool billing, Action<OnboardingSettings>? configure)
        {
            _Directory = TestTemp.NewDirectory("onboarding");
            Settings = new OnboardingSettings();
            Settings.DataDirectory = _Directory;
            Settings.Hostname = "127.0.0.1";
            Settings.Database.ConnectionString = "Data Source=" + System.IO.Path.Combine(_Directory, "onboarding.db");
            Settings.Email.OutboxDirectory = System.IO.Path.Combine(_Directory, "outbox");
            Settings.PortalDirectory = System.IO.Path.Combine(_Directory, "portal");
            Settings.LogDirectory = System.IO.Path.Combine(_Directory, "logs");
            Settings.SupportEmail = "support@onboarding.test";
            Settings.PublicUrl = "http://portal.example.test";
            Settings.RunJobs = false;
            RateLimitRule generous = new RateLimitRule { MaxRequests = 10000, WindowSeconds = 60 };
            Settings.RateLimits.SignIn = generous;
            Settings.RateLimits.Signup = generous;
            Settings.RateLimits.CodeCheck = generous;
            Settings.RateLimits.PasswordForgot = generous;
            Settings.RateLimits.SupportCase = generous;
            Settings.Payments.PaidPlans = new List<PlanDefinition>
            {
                new PlanDefinition { Name = "Pro", DisplayName = "Pro", MonthlyPriceCents = 2000, ProviderPriceId = "price_pro", Entitlements = new PlanEntitlements { MaxUsers = 25, MaxCaptains = 50 } },
                new PlanDefinition { Name = "Partner", DisplayName = "Partner", MonthlyPriceCents = 0, Public = false, Entitlements = new PlanEntitlements { MaxUsers = 100 } }
            };
            configure?.Invoke(Settings);
            Payments = billing ? new FakePaymentProvider() : null;
            Outbox = new OutboxEmailSender(Settings.Email.OutboxDirectory, Settings.Email.From);
            Database = new OnboardingDatabase(DatabaseTypeEnum.Sqlite, Settings.Database.ConnectionString);
        }

        /// <summary>
        /// Create and initialize a harness.
        /// </summary>
        /// <param name="billing">Use the fake payment provider.</param>
        /// <param name="configure">Settings changes.</param>
        /// <returns>Harness.</returns>
        public static async Task<OnboardingTestHarness> CreateAsync(bool billing = false, Action<OnboardingSettings>? configure = null)
        {
            OnboardingTestHarness harness = new OnboardingTestHarness(billing, configure);
            await harness.Database.InitializeAsync().ConfigureAwait(false);
            SecretProtector protector = await SecretProtector.CreateAsync(null, harness.Database, harness.Time.GetUtcNow().UtcDateTime).ConfigureAwait(false);
            LoggingModule logging = new LoggingModule();
            logging.Settings.EnableConsole = false;
            IPaymentProvider payments = harness.Payments != null ? harness.Payments : new DisabledPaymentProvider();
            AdmiralRegistry registry = new AdmiralRegistry(new List<IAdmiralGateway> { harness.Admiral }, "adm_default");
            OnboardingContext context = new OnboardingContext(harness.Settings, harness.Database, registry, harness.Outbox, payments, protector, harness.Time, logging);
            harness.Services = new OnboardingServices(context);
            await harness.Services.Plans.SeedAsync().ConfigureAwait(false);
            return harness;
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Start the HTTP server on a free port.
        /// </summary>
        /// <returns>Task.</returns>
        public Task StartServerAsync()
        {
            Server = TestPorts.StartOnFreePorts(1, ports =>
            {
                Settings.Port = ports[0];
                OnboardingServer server = new OnboardingServer(Services);
                try
                {
                    server.Start();
                }
                catch
                {
                    server.Dispose();
                    throw;
                }

                return server;
            });
            BaseUrl = "http://127.0.0.1:" + Settings.Port;
            return Task.CompletedTask;
        }

        /// <summary>
        /// A browser-like HTTP client with its own cookie jar.
        /// </summary>
        /// <returns>Client.</returns>
        public HttpClient NewBrowser()
        {
            HttpClientHandler handler = new HttpClientHandler { CookieContainer = new CookieContainer(), UseCookies = true };
            return new HttpClient(handler, true) { BaseAddress = new Uri(BaseUrl) };
        }

        /// <summary>
        /// Create a sign-up code and return its text.
        /// </summary>
        /// <param name="maxUses">Uses, or null for unlimited.</param>
        /// <param name="planName">Plan, or null.</param>
        /// <returns>Code text.</returns>
        public async Task<string> CreateCodeAsync(int? maxUses = 10, string? planName = null)
        {
            SignupCodeCreated created = await Services.Codes.CreateAsync(new CodeCreateRequest { MaxUses = maxUses, PlanName = planName, Label = "test" }, RequestActor.System).ConfigureAwait(false);
            return created.Code;
        }

        /// <summary>
        /// The token in the newest email of a template sent to an address.
        /// </summary>
        /// <param name="to">Recipient.</param>
        /// <param name="template">Template name.</param>
        /// <returns>Token.</returns>
        public string TokenFromEmail(string to, string template)
        {
            EmailMessage? message = Outbox.Sent().LastOrDefault(m => String.Equals(m.To, to, StringComparison.OrdinalIgnoreCase) && m.Template == template);
            if (message == null) throw new InvalidOperationException("No " + template + " email to " + to + ".");
            Match match = Regex.Match(message.Body, @"token=([A-Za-z0-9_\-]+)");
            if (!match.Success) throw new InvalidOperationException("The " + template + " email has no token.");
            return match.Groups[1].Value;
        }

        /// <summary>
        /// Sign up and verify; returns the new session.
        /// </summary>
        /// <param name="email">Email.</param>
        /// <param name="tenantName">Tenant name.</param>
        /// <param name="password">Password.</param>
        /// <returns>Session.</returns>
        public async Task<SessionIssue> SignUpAsync(string email, string tenantName, string password = "correct-horse-1")
        {
            string? code = Settings.SignupMode == SignupModeEnum.Open ? null : await CreateCodeAsync().ConfigureAwait(false);
            await Services.Signup.SignupAsync(new SignupRequest { Email = email, Password = password, TenantName = tenantName, FirstName = "Ada", Code = code }, "10.0.0.1").ConfigureAwait(false);
            string token = TokenFromEmail(email, "signup-verify");
            return await Services.Signup.VerifyAsync(token, "10.0.0.1").ConfigureAwait(false);
        }

        /// <summary>
        /// Stop the server and remove the temporary files.
        /// </summary>
        /// <returns>Task.</returns>
        public ValueTask DisposeAsync()
        {
            Server?.Dispose();
            Services?.Dispose();
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            TestTemp.TryDelete(_Directory);
            return ValueTask.CompletedTask;
        }

        #endregion
    }
}
