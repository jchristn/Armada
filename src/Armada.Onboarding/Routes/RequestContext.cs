namespace Armada.Onboarding.Routes
{
    using System;
    using System.Net;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;
    using Armada.Onboarding.Services;
    using WatsonWebserver.Core;

    /// <summary>
    /// One API request: the Watson request, the portal session (if any), the actor for the audit log and helpers to
    /// read the body and parameters.
    /// </summary>
    public class RequestContext
    {
        #region Public-Members

        /// <summary>Watson request.</summary>
        public ApiRequest Request { get; }

        /// <summary>Session, or null when signed out.</summary>
        public PortalSession? Session { get; }

        /// <summary>Client address.</summary>
        public string IpAddress { get; }

        /// <summary>Who is acting.</summary>
        public RequestActor Actor { get; }

        /// <summary>Cancellation token of the request.</summary>
        public CancellationToken Token { get; }

        /// <summary>The session, which the route's access level guarantees.</summary>
        /// <exception cref="OnboardingException">401 when signed out.</exception>
        public PortalSession RequiredSession
        {
            get { return Session ?? throw OnboardingException.NotAuthorized("Sign in first."); }
        }

        /// <summary>Watson response.</summary>
        public HttpResponseBase Response
        {
            get { return Request.Http.Response; }
        }

        #endregion

        #region Private-Members

        private readonly OnboardingServices _Services;
        private Account? _Account = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="request">Watson request.</param>
        /// <param name="session">Session, or null.</param>
        /// <param name="ipAddress">Client address.</param>
        /// <param name="services">Services.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public RequestContext(ApiRequest request, PortalSession? session, string ipAddress, OnboardingServices services, CancellationToken token)
        {
            Request = request ?? throw new ArgumentNullException(nameof(request));
            _Services = services ?? throw new ArgumentNullException(nameof(services));
            Session = session;
            IpAddress = ipAddress ?? "";
            Token = token;
            Actor = new RequestActor
            {
                Type = session == null ? "Anonymous" : session.Kind == SessionKindEnum.Staff ? "Staff" : "User",
                Id = session == null ? null : session.Kind == SessionKindEnum.Staff ? session.StaffUserId : session.UserId,
                Email = session?.Email,
                IpAddress = IpAddress
            };
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// The JSON body as a type.
        /// </summary>
        /// <typeparam name="T">Type.</typeparam>
        /// <returns>Instance.</returns>
        /// <exception cref="OnboardingException">400 when the body is missing or not valid JSON.</exception>
        public T Body<T>() where T : class
        {
            string text = Request.Http.Request.DataAsString ?? "";
            try
            {
                T? value = OnboardingJson.Deserialize<T>(text);
                if (value == null) throw OnboardingException.BadRequest("A JSON body is required.");
                return value;
            }
            catch (System.Text.Json.JsonException)
            {
                throw OnboardingException.BadRequest("The body is not valid JSON.");
            }
        }

        /// <summary>
        /// The raw body.
        /// </summary>
        /// <returns>Text.</returns>
        public string RawBody()
        {
            return Request.Http.Request.DataAsString ?? "";
        }

        /// <summary>
        /// A path parameter.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <returns>Value.</returns>
        /// <exception cref="OnboardingException">400 when missing.</exception>
        public string Parameter(string name)
        {
            string? value = Request.Parameters[name];
            if (String.IsNullOrWhiteSpace(value)) throw OnboardingException.BadRequest(name + " is required.");
            return WebUtility.UrlDecode(value);
        }

        /// <summary>
        /// A query string value, or null.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <returns>Value or null.</returns>
        public string? Query(string name)
        {
            string? value = Request.Query.GetValueOrDefault(name);
            return String.IsNullOrEmpty(value) ? null : WebUtility.UrlDecode(value);
        }

        /// <summary>
        /// A query string number, or a default.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <param name="fallback">Default.</param>
        /// <returns>Value.</returns>
        public int QueryInt(string name, int fallback)
        {
            return Int32.TryParse(Query(name), out int value) ? value : fallback;
        }

        /// <summary>
        /// The account of the session.
        /// </summary>
        /// <returns>Account.</returns>
        /// <exception cref="OnboardingException">404 when the tenant has no hosted account.</exception>
        public async Task<Account> AccountAsync()
        {
            if (_Account != null) return _Account;
            PortalSession session = RequiredSession;
            Account? account = session.AccountId == null ? null : await _Services.Context.Database.Accounts.ReadAsync(session.AccountId, Token).ConfigureAwait(false);
            if (account == null || account.State == AccountStateEnum.Deleted) throw OnboardingException.NotFound("This tenant has no hosted account.");
            _Account = account;
            return account;
        }

        /// <summary>
        /// Set the status code and return nothing (for 202 and 204 answers).
        /// </summary>
        /// <param name="status">Status code.</param>
        /// <returns>Null.</returns>
        public object? Status(int status)
        {
            Response.StatusCode = status;
            return null;
        }

        /// <summary>
        /// Set the status code and return a body.
        /// </summary>
        /// <param name="status">Status code.</param>
        /// <param name="body">Body.</param>
        /// <returns>The body.</returns>
        public object Status(int status, object body)
        {
            Response.StatusCode = status;
            return body;
        }

        /// <summary>
        /// Set the session cookie.
        /// </summary>
        /// <param name="cookie">Set-Cookie value.</param>
        public void SetCookie(string cookie)
        {
            Response.Headers.Add("Set-Cookie", cookie);
        }

        #endregion
    }
}
