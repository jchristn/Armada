namespace Armada.Onboarding.Services
{
    using System;
    using System.Net.Http;
    using Armada.Onboarding.Jobs;

    /// <summary>
    /// Every onboarding service, built once over a shared <see cref="OnboardingContext"/>.
    /// </summary>
    public class OnboardingServices : IDisposable
    {
        #region Public-Members

        /// <summary>Shared context.</summary>
        public OnboardingContext Context { get; }

        /// <summary>Sessions.</summary>
        public SessionService Sessions { get; }

        /// <summary>Sign-in.</summary>
        public SignInService SignIn { get; }

        /// <summary>Plans.</summary>
        public PlanService Plans { get; }

        /// <summary>Sign-up codes.</summary>
        public SignupCodeService Codes { get; }

        /// <summary>Provisioning.</summary>
        public ProvisioningService Provisioning { get; }

        /// <summary>Sign-up.</summary>
        public SignupService Signup { get; }

        /// <summary>Profile, password and email.</summary>
        public AccountService Accounts { get; }

        /// <summary>Account state changes.</summary>
        public AccountStateService States { get; }

        /// <summary>Users and invitations.</summary>
        public TenantUserService Users { get; }

        /// <summary>Bearer tokens.</summary>
        public CredentialService Credentials { get; }

        /// <summary>Executives.</summary>
        public ExecutiveService Executives { get; }

        /// <summary>Billing.</summary>
        public BillingService Billing { get; }

        /// <summary>Exports and deletion.</summary>
        public DataService Data { get; }

        /// <summary>Support.</summary>
        public SupportService Support { get; }

        /// <summary>Staff back office.</summary>
        public StaffService Staff { get; }

        /// <summary>Harbor downloads.</summary>
        public HarborDownloadService Harbor { get; }

        /// <summary>Background jobs.</summary>
        public JobRunner Jobs { get; }

        #endregion

        #region Private-Members

        private bool _Disposed = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Build every service.
        /// </summary>
        /// <param name="context">Shared context.</param>
        /// <param name="githubHandler">HTTP handler for GitHub (tests pass a fake), or null.</param>
        /// <exception cref="ArgumentNullException">The context is null.</exception>
        public OnboardingServices(OnboardingContext context, HttpMessageHandler? githubHandler = null)
        {
            Context = context ?? throw new ArgumentNullException(nameof(context));
            Sessions = new SessionService(context);
            SignIn = new SignInService(context, Sessions);
            Plans = new PlanService(context);
            Codes = new SignupCodeService(context, Plans);
            Provisioning = new ProvisioningService(context, Plans, Codes);
            Signup = new SignupService(context, Codes, Plans, Provisioning, Sessions);
            Accounts = new AccountService(context, Sessions);
            States = new AccountStateService(context);
            Users = new TenantUserService(context, Sessions);
            Credentials = new CredentialService(context, Sessions);
            Executives = new ExecutiveService(context, Sessions);
            Billing = new BillingService(context, Plans, States);
            Data = new DataService(context, Sessions, Accounts, States);
            Support = new SupportService(context, Sessions);
            Staff = new StaffService(context, Billing, States);
            Harbor = new HarborDownloadService(context.Settings, context.Time, context.Logging, githubHandler);
            Jobs = new JobRunner(context, Provisioning, Data, Billing, new AccountNoticeService(context));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Stop the jobs and release HTTP clients.
        /// </summary>
        public void Dispose()
        {
            if (_Disposed) return;
            _Disposed = true;
            Jobs.Dispose();
            Harbor.Dispose();
            GC.SuppressFinalize(this);
        }

        #endregion
    }
}
