namespace Armada.Onboarding
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using Armada.Onboarding.Routes;
    using Armada.Onboarding.Services;
    using WatsonWebserver;
    using WatsonWebserver.Core;

    /// <summary>
    /// The onboarding HTTP server: the API under <c>/api/v1</c> and the portal at <c>/</c>.
    /// </summary>
    public class OnboardingServer : IDisposable
    {
        #region Public-Members

        /// <summary>
        /// Services behind the routes.
        /// </summary>
        public OnboardingServices Services { get; }

        #endregion

        #region Private-Members

        private readonly string _Header = "[OnboardingServer] ";
        private readonly Webserver _Server;
        private bool _Disposed = false;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Build the server (not started).
        /// </summary>
        /// <param name="services">Services.</param>
        /// <exception cref="ArgumentNullException">The services are null.</exception>
        public OnboardingServer(OnboardingServices services)
        {
            Services = services ?? throw new ArgumentNullException(nameof(services));
            Settings.OnboardingSettings settings = services.Context.Settings;
            WebserverSettings webserverSettings = new WebserverSettings(settings.Hostname, settings.Port, false);
            webserverSettings.IO.EnableKeepAlive = true;
            webserverSettings.IO.ReadTimeoutMs = 30000;
            // No default CORS or echo headers: the portal is served from the same origin as the API.
            webserverSettings.Headers.DefaultHeaders = new Dictionary<string, string>();
            webserverSettings.IO.MaxRequestBodySize = Math.Max(1024 * 1024, settings.AttachmentMaxBytes * 2);
            PortalStaticHandler portal = new PortalStaticHandler(settings.PortalDirectory, settings.IsHttps);
            _Server = new Webserver(webserverSettings, portal.HandleAsync);
            _Server.Serializer = new OnboardingSerializer();
            _Server.Events.Logger = message => services.Context.Logging.Debug(_Header + message);

            RouteRegistrar routes = new RouteRegistrar(_Server, services);
            PublicRoutes.Register(routes);
            SessionRoutes.Register(routes);
            AccountRoutes.Register(routes);
            BillingRoutes.Register(routes);
            DataRoutes.Register(routes);
            SupportRoutes.Register(routes);
            StaffRoutes.Register(routes);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Start listening.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        public void Start(CancellationToken token = default)
        {
            _Server.Start(token);
            Services.Context.Logging.Info(_Header + "listening on " + _Server.Settings.Prefix);
        }

        /// <summary>
        /// Stop and release.
        /// </summary>
        public void Dispose()
        {
            if (_Disposed) return;
            _Disposed = true;
            try
            {
                _Server.Stop();
            }
            catch (InvalidOperationException)
            {
            }

            _Server.Dispose();
            GC.SuppressFinalize(this);
        }

        #endregion
    }
}
