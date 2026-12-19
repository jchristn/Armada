namespace Armada.Onboarding.Database
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Database.Implementations;
    using Armada.Onboarding.Database.Interfaces;
    using Armada.Onboarding.Enums;

    /// <summary>
    /// The onboarding database: one method object per table, over SQLite or PostgreSQL.
    /// </summary>
    public class OnboardingDatabase
    {
        #region Public-Members

        /// <summary>
        /// Accounts.
        /// </summary>
        public IAccountMethods Accounts { get; }

        /// <summary>
        /// Email to tenant and user map.
        /// </summary>
        public IAccountUserMethods AccountUsers { get; }

        /// <summary>
        /// Admirals.
        /// </summary>
        public IAdmiralMethods Admirals { get; }

        /// <summary>
        /// Pending sign-ups.
        /// </summary>
        public IPendingSignupMethods PendingSignups { get; }

        /// <summary>
        /// Sign-up codes.
        /// </summary>
        public ISignupCodeMethods SignupCodes { get; }

        /// <summary>
        /// Plans.
        /// </summary>
        public IPlanMethods Plans { get; }

        /// <summary>
        /// Subscriptions.
        /// </summary>
        public ISubscriptionMethods Subscriptions { get; }

        /// <summary>
        /// Invoice mirror.
        /// </summary>
        public IInvoiceMethods Invoices { get; }

        /// <summary>
        /// Support cases.
        /// </summary>
        public ISupportCaseMethods SupportCases { get; }

        /// <summary>
        /// Support messages.
        /// </summary>
        public ISupportMessageMethods SupportMessages { get; }

        /// <summary>
        /// Support attachments.
        /// </summary>
        public ISupportAttachmentMethods SupportAttachments { get; }

        /// <summary>
        /// Deletion requests.
        /// </summary>
        public IDeletionRequestMethods DeletionRequests { get; }

        /// <summary>
        /// Audit log.
        /// </summary>
        public IAuditMethods Audit { get; }

        /// <summary>
        /// Staff users.
        /// </summary>
        public IStaffUserMethods StaffUsers { get; }

        /// <summary>
        /// Portal sessions.
        /// </summary>
        public ISessionMethods Sessions { get; }

        /// <summary>
        /// Invitations.
        /// </summary>
        public IInvitationMethods Invitations { get; }

        /// <summary>
        /// One-time tokens.
        /// </summary>
        public IOneTimeTokenMethods OneTimeTokens { get; }

        /// <summary>
        /// Processed payment events.
        /// </summary>
        public IPaymentEventMethods PaymentEvents { get; }

        /// <summary>
        /// Background job leases.
        /// </summary>
        public IJobLeaseMethods JobLeases { get; }

        /// <summary>
        /// Generated service-wide values.
        /// </summary>
        public IServiceKeyMethods ServiceKeys { get; }

        /// <summary>
        /// SQL runner (provider and connection).
        /// </summary>
        public SqlRunner Runner { get; }

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="type">Provider.</param>
        /// <param name="connectionString">Connection string.</param>
        /// <exception cref="ArgumentNullException">The connection string is empty.</exception>
        public OnboardingDatabase(DatabaseTypeEnum type, string connectionString)
        {
            Runner = new SqlRunner(type, connectionString);
            Accounts = new AccountMethods(Runner);
            AccountUsers = new AccountUserMethods(Runner);
            Admirals = new AdmiralMethods(Runner);
            PendingSignups = new PendingSignupMethods(Runner);
            SignupCodes = new SignupCodeMethods(Runner);
            Plans = new PlanMethods(Runner);
            Subscriptions = new SubscriptionMethods(Runner);
            Invoices = new InvoiceMethods(Runner);
            SupportCases = new SupportCaseMethods(Runner);
            SupportMessages = new SupportMessageMethods(Runner);
            SupportAttachments = new SupportAttachmentMethods(Runner);
            DeletionRequests = new DeletionRequestMethods(Runner);
            Audit = new AuditMethods(Runner);
            StaffUsers = new StaffUserMethods(Runner);
            Sessions = new SessionMethods(Runner);
            Invitations = new InvitationMethods(Runner);
            OneTimeTokens = new OneTimeTokenMethods(Runner);
            PaymentEvents = new PaymentEventMethods(Runner);
            JobLeases = new JobLeaseMethods(Runner);
            ServiceKeys = new ServiceKeyMethods(Runner);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Wait until PostgreSQL answers. SQLite needs no wait.
        /// </summary>
        /// <param name="limit">How long to try.</param>
        /// <param name="waiting">Called once, with the reason, when the first attempt fails. Null for none.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="Armada.Core.Database.DatabaseUnreachableException">The database did not answer in time, or refused for good.</exception>
        public Task WaitUntilReachableAsync(TimeSpan limit, Action<string>? waiting = null, CancellationToken token = default)
        {
            return Runner.WaitUntilReachableAsync(limit, waiting, token);
        }

        /// <summary>
        /// Create or upgrade the schema.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        public Task InitializeAsync(CancellationToken token = default)
        {
            return OnboardingSchema.MigrateAsync(Runner, token);
        }

        #endregion
    }
}
