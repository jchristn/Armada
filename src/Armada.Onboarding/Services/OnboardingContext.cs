namespace Armada.Onboarding.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Database;
    using Armada.Onboarding.Email;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Payments;
    using Armada.Onboarding.Settings;
    using SyslogLogging;

    /// <summary>
    /// What every onboarding service shares: settings, database, Admirals, email, payments, clock, logging and audit.
    /// </summary>
    public class OnboardingContext
    {
        #region Public-Members

        /// <summary>
        /// Settings.
        /// </summary>
        public OnboardingSettings Settings { get; }

        /// <summary>
        /// Database.
        /// </summary>
        public OnboardingDatabase Database { get; }

        /// <summary>
        /// Admirals.
        /// </summary>
        public AdmiralRegistry Admirals { get; }

        /// <summary>
        /// Email sender.
        /// </summary>
        public IEmailSender Email { get; }

        /// <summary>
        /// Email texts.
        /// </summary>
        public EmailTemplates Templates { get; }

        /// <summary>
        /// Payment provider.
        /// </summary>
        public IPaymentProvider Payments { get; }

        /// <summary>
        /// Encrypts secrets at rest.
        /// </summary>
        public SecretProtector Protector { get; }

        /// <summary>
        /// Rate limiter.
        /// </summary>
        public SlidingWindowRateLimiter RateLimiter { get; }

        /// <summary>
        /// Clock.
        /// </summary>
        public TimeProvider Time { get; }

        /// <summary>
        /// Logging.
        /// </summary>
        public LoggingModule Logging { get; }

        /// <summary>
        /// Audit log writer.
        /// </summary>
        public AuditService Audit { get; }

        /// <summary>
        /// Current UTC time from <see cref="Time"/>.
        /// </summary>
        public DateTime Now
        {
            get { return Time.GetUtcNow().UtcDateTime; }
        }

        #endregion

        #region Private-Members

        private readonly string _Header = "[OnboardingContext] ";

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="settings">Settings.</param>
        /// <param name="database">Database.</param>
        /// <param name="admirals">Admirals.</param>
        /// <param name="email">Email sender.</param>
        /// <param name="payments">Payment provider.</param>
        /// <param name="protector">Secret protector.</param>
        /// <param name="time">Clock.</param>
        /// <param name="logging">Logging.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public OnboardingContext(
            OnboardingSettings settings,
            OnboardingDatabase database,
            AdmiralRegistry admirals,
            IEmailSender email,
            IPaymentProvider payments,
            SecretProtector protector,
            TimeProvider time,
            LoggingModule logging)
        {
            Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Database = database ?? throw new ArgumentNullException(nameof(database));
            Admirals = admirals ?? throw new ArgumentNullException(nameof(admirals));
            Email = email ?? throw new ArgumentNullException(nameof(email));
            Payments = payments ?? throw new ArgumentNullException(nameof(payments));
            Protector = protector ?? throw new ArgumentNullException(nameof(protector));
            Time = time ?? throw new ArgumentNullException(nameof(time));
            Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            Templates = new EmailTemplates(settings.PublicUrl);
            RateLimiter = new SlidingWindowRateLimiter(time);
            Audit = new AuditService(database, time, logging);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Send an email; a failure is logged and does not fail the caller.
        /// </summary>
        /// <param name="message">Message.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>True when sent.</returns>
        public async Task<bool> SendEmailAsync(EmailMessage message, CancellationToken token = default)
        {
            if (message == null || String.IsNullOrWhiteSpace(message.To)) return false;
            try
            {
                await Email.SendAsync(message, token).ConfigureAwait(false);
                return true;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                Logging.Warn(_Header + "email " + message.Template + " could not be sent: " + e.Message);
                return false;
            }
        }

        /// <summary>
        /// The gateway of the Admiral an account lives on (the default Admiral when it has no account).
        /// </summary>
        /// <param name="account">Account, or null.</param>
        /// <returns>Gateway.</returns>
        public IAdmiralGateway GatewayFor(Account? account)
        {
            return Admirals.Get(account?.AdmiralId);
        }

        /// <summary>
        /// The gateway for a session's Admiral.
        /// </summary>
        /// <param name="session">Session.</param>
        /// <returns>Gateway.</returns>
        public IAdmiralGateway GatewayFor(PortalSession session)
        {
            ArgumentNullException.ThrowIfNull(session);
            return Admirals.Get(session.AdmiralId);
        }

        /// <summary>
        /// Translate an Admiral failure into a response for the person.
        /// </summary>
        /// <param name="e">Failure.</param>
        /// <returns>Exception to throw.</returns>
        public static OnboardingException Translate(AdmiralGatewayException e)
        {
            ArgumentNullException.ThrowIfNull(e);
            switch (e.StatusCode)
            {
                case 400: return new OnboardingException(400, "BadRequest", e.Message, e);
                case 401: return new OnboardingException(401, "NotAuthorized", "Your session with the Admiral has ended. Sign in again.", e);
                case 403: return new OnboardingException(403, "Forbidden", e.Message, e);
                case 404: return new OnboardingException(404, "NotFound", e.Message, e);
                case 409: return new OnboardingException(409, "Conflict", e.Message, e);
                case 429: return new OnboardingException(429, "SlowDown", e.Message, e) { RetryAfterSeconds = 30 };
                default: return new OnboardingException(502, "BadGateway", "The Admiral is not available right now. Try again in a minute.", e);
            }
        }

        #endregion
    }
}
