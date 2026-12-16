namespace Armada.Onboarding.Routes
{
    using System;
    using System.Threading.Tasks;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Services;
    using SyslogLogging;
    using WatsonWebserver;
    using WatsonWebserver.Core;

    /// <summary>
    /// Registers API routes under <c>/api/v1</c> with one wrapper that resolves the session, checks the access level and
    /// the CSRF token, adds the security headers, and turns failures into JSON errors.
    /// </summary>
    public class RouteRegistrar
    {
        #region Public-Members

        /// <summary>
        /// Base path of the API.
        /// </summary>
        public const string BasePath = "/api/v1";

        /// <summary>
        /// Header carrying the CSRF token.
        /// </summary>
        public const string CsrfHeader = "X-CSRF-Token";

        /// <summary>
        /// Services.
        /// </summary>
        public OnboardingServices Services { get; }

        #endregion

        #region Private-Members

        private readonly string _Header = "[Routes] ";
        private readonly Webserver _Server;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="server">Webserver.</param>
        /// <param name="services">Services.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public RouteRegistrar(Webserver server, OnboardingServices services)
        {
            _Server = server ?? throw new ArgumentNullException(nameof(server));
            Services = services ?? throw new ArgumentNullException(nameof(services));
            _Logging = services.Context.Logging;
        }

        #endregion

        #region Public-Methods

        /// <summary>GET route.</summary>
        /// <param name="path">Path below the base path.</param>
        /// <param name="access">Who may call it.</param>
        /// <param name="handler">Handler.</param>
        public void Get(string path, RouteAccessEnum access, Func<RequestContext, Task<object?>> handler)
        {
            _Server.Get(BasePath + path, Wrap(access, false, handler));
        }

        /// <summary>POST route (CSRF checked unless public).</summary>
        /// <param name="path">Path below the base path.</param>
        /// <param name="access">Who may call it.</param>
        /// <param name="handler">Handler.</param>
        public void Post(string path, RouteAccessEnum access, Func<RequestContext, Task<object?>> handler)
        {
            _Server.Post(BasePath + path, Wrap(access, access != RouteAccessEnum.Public, handler));
        }

        /// <summary>PUT route (CSRF checked unless public).</summary>
        /// <param name="path">Path below the base path.</param>
        /// <param name="access">Who may call it.</param>
        /// <param name="handler">Handler.</param>
        public void Put(string path, RouteAccessEnum access, Func<RequestContext, Task<object?>> handler)
        {
            _Server.Put(BasePath + path, Wrap(access, access != RouteAccessEnum.Public, handler));
        }

        /// <summary>DELETE route (CSRF checked unless public).</summary>
        /// <param name="path">Path below the base path.</param>
        /// <param name="access">Who may call it.</param>
        /// <param name="handler">Handler.</param>
        public void Delete(string path, RouteAccessEnum access, Func<RequestContext, Task<object?>> handler)
        {
            _Server.Delete(BasePath + path, Wrap(access, access != RouteAccessEnum.Public, handler));
        }

        /// <summary>
        /// Write an error answer.
        /// </summary>
        /// <param name="response">Response.</param>
        /// <param name="e">Error.</param>
        /// <param name="https">Whether to add HSTS.</param>
        /// <returns>Task.</returns>
        public static async Task WriteErrorAsync(HttpResponseBase response, OnboardingException e, bool https)
        {
            ArgumentNullException.ThrowIfNull(response);
            ArgumentNullException.ThrowIfNull(e);
            SecurityHeaders.Apply(response, https);
            response.StatusCode = e.StatusCode;
            response.ContentType = "application/json; charset=utf-8";
            if (e.RetryAfterSeconds.HasValue) response.Headers["Retry-After"] = e.RetryAfterSeconds.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            object body = e.Body ?? new ApiErrorBody { Error = e.Error, Message = e.Message };
            await response.Send(OnboardingJson.Serialize(body)).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private Func<ApiRequest, Task<object>> Wrap(RouteAccessEnum access, bool csrf, Func<RequestContext, Task<object?>> handler)
        {
            return async (ApiRequest req) =>
            {
                bool https = Services.Context.Settings.IsHttps;
                try
                {
                    SecurityHeaders.Apply(req.Http.Response, https);
                    req.Http.Response.Headers["Cache-Control"] = "no-store";
                    string? cookie = SessionService.ReadCookie(req.Http.Request.Headers.Get("Cookie"));
                    PortalSession? session = await Services.Sessions.ResolveAsync(cookie, req.CancellationToken).ConfigureAwait(false);
                    string ip = req.Http.Request.Source?.IpAddress ?? "";
                    RequestContext context = new RequestContext(req, session, ip, Services, req.CancellationToken);
                    Authorize(access, session);
                    if (csrf)
                    {
                        string? sent = req.Http.Request.Headers.Get(CsrfHeader);
                        if (session == null || !SecretHasher.FixedEquals(sent, session.CsrfToken)) throw OnboardingException.Forbidden("Missing or wrong CSRF token. Reload the page and try again.");
                    }

                    object? result = await handler(context).ConfigureAwait(false);
                    return result!;
                }
                catch (OnboardingException e)
                {
                    if (e.StatusCode >= 500) _Logging.Warn(_Header + req.Http.Request.Method + " " + req.Http.Request.Url.RawWithoutQuery + ": " + e.Message);
                    await WriteErrorAsync(req.Http.Response, e, https).ConfigureAwait(false);
                    return null!;
                }
                catch (OperationCanceledException) when (req.CancellationToken.IsCancellationRequested)
                {
                    return null!;
                }
                catch (Exception e)
                {
                    _Logging.Warn(_Header + req.Http.Request.Method + " " + req.Http.Request.Url.RawWithoutQuery + " failed: " + e);
                    await WriteErrorAsync(req.Http.Response, new OnboardingException(500, "InternalError", "Something went wrong. Try again, or contact support if it keeps happening."), https).ConfigureAwait(false);
                    return null!;
                }
            };
        }

        private static void Authorize(RouteAccessEnum access, PortalSession? session)
        {
            if (access == RouteAccessEnum.Public) return;
            if (session == null) throw OnboardingException.NotAuthorized("Sign in first.");
            if (access == RouteAccessEnum.Staff)
            {
                if (session.Kind != SessionKindEnum.Staff) throw OnboardingException.Forbidden("This page is for staff.");
                return;
            }

            if (session.Kind != SessionKindEnum.User) throw OnboardingException.Forbidden("Sign in with an Armada account to use this page.");
            bool needsAdmin = access == RouteAccessEnum.TenantAdmin || access == RouteAccessEnum.TenantAdminUnrestricted;
            if (needsAdmin && !session.IsTenantAdmin) throw OnboardingException.Forbidden("Only a tenant admin can do that.");
            bool needsUnrestricted = access == RouteAccessEnum.UserUnrestricted || access == RouteAccessEnum.TenantAdminUnrestricted;
            if (needsUnrestricted && session.Restricted) throw SessionService.RestrictedError(session);
        }

        #endregion
    }
}
