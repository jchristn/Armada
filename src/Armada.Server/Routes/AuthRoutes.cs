namespace Armada.Server.Routes
{
    using System.Text.Json;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;
    using Armada.Server;
    using Armada.Core;
    using ArmadaConstants = Armada.Core.Constants;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Localization;
    using Armada.Core.Settings;
    using Armada.Server.Responses;

    /// <summary>
    /// REST API routes for authentication management.
    /// </summary>
    public class AuthRoutes
    {
        private readonly IAuthenticationService _authenticationService;
        private readonly DatabaseDriver _database;
        private readonly ArmadaSettings _settings;
        private readonly JsonSerializerOptions _jsonOptions;
        private readonly CredentialService _credentials;
        private readonly IElevationService _elevation;
        private readonly FirstCredentialService _first;
        private readonly LoginRateLimiter? _rateLimiter;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="authenticationService">Authentication service.</param>
        /// <param name="database">Database driver.</param>
        /// <param name="settings">Application settings.</param>
        /// <param name="jsonOptions">JSON serializer options.</param>
        /// <param name="credentials">Opens sessions and creates tokens.</param>
        /// <param name="elevation">Holds the elevations of sessions.</param>
        /// <param name="first">First credential service, told when the administrator has signed in.</param>
        /// <param name="rateLimiter">Login rate limiter (null disables rate limiting on these routes).</param>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        public AuthRoutes(
            IAuthenticationService authenticationService,
            DatabaseDriver database,
            ArmadaSettings settings,
            JsonSerializerOptions jsonOptions,
            CredentialService credentials,
            IElevationService elevation,
            FirstCredentialService first,
            LoginRateLimiter? rateLimiter = null)
        {
            _authenticationService = authenticationService ?? throw new ArgumentNullException(nameof(authenticationService));
            _database = database ?? throw new ArgumentNullException(nameof(database));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _jsonOptions = jsonOptions ?? throw new ArgumentNullException(nameof(jsonOptions));
            _credentials = credentials ?? throw new ArgumentNullException(nameof(credentials));
            _elevation = elevation ?? throw new ArgumentNullException(nameof(elevation));
            _first = first ?? throw new ArgumentNullException(nameof(first));
            _rateLimiter = rateLimiter;
        }

        /// <summary>
        /// Register routes with the application.
        /// </summary>
        /// <param name="app">Webserver.</param>
        /// <param name="authenticate">Authentication middleware.</param>
        /// <param name="authz">Authorization service.</param>
        public void Register(
            Webserver app,
            Func<WatsonWebserver.Core.HttpContextBase, Task<AuthContext>> authenticate,
            IAuthorizationService authz)
        {
            // Authentication
            app.Post("/api/v1/authenticate", async (ApiRequest req) =>
            {
                string body = req.Http.Request.DataAsString;
                AuthenticateRequest? authReq = null;
                if (!string.IsNullOrEmpty(body))
                    authReq = JsonSerializer.Deserialize<AuthenticateRequest>(body, _jsonOptions);

                // Login rate limiting: a locked-out address or account gets 429 with Retry-After, even when what it sends
                // is right. X-Token is not counted: its values are long and random.
                string? address = ClientAddress(req.Http);
                bool passwordLogin = authReq != null && !string.IsNullOrEmpty(authReq.TenantId) && !string.IsNullOrEmpty(authReq.Email) && !string.IsNullOrEmpty(authReq.Password);
                bool codeLogin = !passwordLogin && !string.IsNullOrEmpty(authReq?.Code);
                if (_rateLimiter != null)
                {
                    TimeSpan? retryAfter = null;
                    if (passwordLogin) retryAfter = _rateLimiter.CheckPasswordLogin(authReq!.TenantId, authReq.Email, address);
                    else if (codeLogin || PresentsGuessableCredential(req.Http)) retryAfter = _rateLimiter.CheckAddress(address);
                    if (retryAfter != null) return (object)TooManyAttempts(req.Http, retryAfter.Value);
                }

                req.Http.Response.Headers["Cache-Control"] = "no-store";
                if (!string.IsNullOrEmpty(authReq?.ElevationSecret) && authReq.ElevationSecret.Length < CredentialService.MinimumSecretLength)
                {
                    req.Http.Response.StatusCode = 400;
                    return (object)new AuthenticateResult { Success = false };
                }

                if (passwordLogin)
                {
                    AuthContext credCtx = await _authenticationService.AuthenticateWithCredentialsAsync(authReq!.TenantId!, authReq.Email!, authReq.Password!).ConfigureAwait(false);
                    if (credCtx.BlockedTenantState != null)
                    {
                        // The password was right; the account's tenant is suspended or pending deletion (2.0.0).
                        req.Http.Response.StatusCode = 403;
                        return (object)new AuthenticateResult
                        {
                            Success = false,
                            AccountState = credCtx.BlockedTenantState,
                            StateReason = credCtx.BlockedTenantReason,
                            PortalUrl = _settings.PortalUrl
                        };
                    }

                    if (credCtx.IsAuthenticated)
                    {
                        _rateLimiter?.RecordPasswordSuccess(authReq.TenantId, authReq.Email);
                        return (object)await OpenSessionAsync(req, credCtx.TenantId!, credCtx.UserId!, authReq, credCtx.PasswordChangeRequired).ConfigureAwait(false);
                    }

                    _rateLimiter?.RecordPasswordFailure(authReq.TenantId, authReq.Email, address);
                }
                else if (codeLogin)
                {
                    OneTimeCode? code = await _credentials.RedeemAsync(authReq!.Code, Armada.Core.Enums.OneTimeCodeKindEnum.SignIn).ConfigureAwait(false);
                    if (code != null)
                    {
                        UserMaster? user = await _database.Users.ReadByIdAsync(code.UserId).ConfigureAwait(false);
                        return (object)await OpenSessionAsync(req, code.TenantId, code.UserId, authReq, user != null && !user.HasPassword()).ConfigureAwait(false);
                    }

                    _rateLimiter?.RecordAddressFailure(address);
                }
                else
                {
                    // A caller that already has a session or a personal token learns whether it works. It gets no session for
                    // it: a session is a person who signed in, and a token is not one.
                    AuthContext caller = await authenticate(req.Http).ConfigureAwait(false);
                    if (caller.IsAuthenticated && Armada.Core.Authorization.CredentialSurface.AllowsSocket(caller))
                    {
                        return (object)new AuthenticateResult
                        {
                            Success = true,
                            Token = await PresentedTokenAsync(req.Http, caller).ConfigureAwait(false),
                            ExpiresUtc = caller.CredentialExpiresUtc,
                            PasswordChangeRequired = caller.PasswordChangeRequired
                        };
                    }
                }

                req.Http.Response.StatusCode = 401;
                return (object)new AuthenticateResult { Success = false };
            },
            api => api.WithTag("Authentication").WithSummary("Sign in").WithDescription("Opens a session with an email and password, or with a one-time sign-in code, and returns its token. Client says which client signs in, and ElevationSecret (at least 32 characters) registers a secret the client can elevate the session with later. Without a body it checks the credential of the request's headers and returns the same token.").WithRequestBody(OpenApiJson.BodyFor<AuthenticateRequest>("Email, password and tenant, or a code; leave the body out to check the header credential", false)).WithResponse(200, OpenApiJson.For<AuthenticateResult>("Signed in; Token is the session token")).WithResponse(401, OpenApiJson.For<AuthenticateResult>("Not signed in (Success is false)")).WithResponse(403, OpenApiJson.For<AuthenticateResult>("The account's tenant is not active")));

            // Elevation
            app.Post("/api/v1/account/elevate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return (object)new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }

                req.Http.Response.Headers["Cache-Control"] = "no-store";
                if (ctx.CredentialKind != Armada.Core.Enums.CredentialKindEnum.Session || String.IsNullOrEmpty(ctx.CredentialId))
                {
                    DecisionTelemetry.Elevation(ctx.CredentialClient, false);
                    return ActRefusalResponse.For(req.Http, new ActRefusal(ActRefusal.PersonOnly, "Only a session can be elevated. Sign in first."));
                }

                ElevateRequest? elevate = null;
                try { elevate = JsonSerializer.Deserialize<ElevateRequest>(req.Http.Request.DataAsString ?? String.Empty, _jsonOptions); } catch (JsonException) { }
                if (elevate == null || (String.IsNullOrEmpty(elevate.Password) && String.IsNullOrEmpty(elevate.ElevationSecret)))
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Password or ElevationSecret is required" };
                }

                UserMaster? user = await _database.Users.ReadByIdAsync(ctx.UserId!).ConfigureAwait(false);
                Credential? session = await _database.Credentials.ReadByIdAsync(ctx.CredentialId).ConfigureAwait(false);
                if (user == null || session == null)
                {
                    req.Http.Response.StatusCode = 401;
                    return new ApiErrorResponse { Error = ApiResultEnum.NotAuthorized, Message = "Authentication required" };
                }

                // Wrong attempts count on the account like wrong sign-ins do.
                string? address = ClientAddress(req.Http);
                TimeSpan? wait = _rateLimiter?.CheckPasswordLogin(user.TenantId, user.Email, address);
                if (wait != null)
                {
                    DecisionTelemetry.Elevation(ctx.CredentialClient, false);
                    return TooManyAttempts(req.Http, wait.Value);
                }

                bool proved = !String.IsNullOrEmpty(elevate.Password)
                    ? user.VerifyPassword(elevate.Password)
                    : !String.IsNullOrEmpty(session.ElevationSecretHash) && System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                        System.Text.Encoding.ASCII.GetBytes(CredentialTokens.Hash(elevate.ElevationSecret!)), System.Text.Encoding.ASCII.GetBytes(session.ElevationSecretHash));
                DecisionTelemetry.Elevation(ctx.CredentialClient, proved);
                if (!proved)
                {
                    _rateLimiter?.RecordPasswordFailure(user.TenantId, user.Email, address);
                    req.Http.Response.StatusCode = 403;
                    return new ApiErrorResponse { Error = ApiResultEnum.Forbidden, Message = "The password or elevation secret is not right" };
                }

                _rateLimiter?.RecordPasswordSuccess(user.TenantId, user.Email);
                return _elevation.Issue(session.Id);
            },
            api => api.WithTag("Authentication").WithSummary("Elevate the session").WithDescription("Proves that the person of a session is present, with their password or the elevation secret the client registered at sign-in. Send the returned value in the X-Armada-Elevation header of each act that needs it, and keep it in memory only. It ends access.elevationMinutes after its last use, at sign-out, and when the Admiral restarts.").WithRequestBody(OpenApiJson.BodyFor<ElevateRequest>("Password or ElevationSecret", true)).WithResponse(200, OpenApiJson.For<ElevationResult>("Elevated")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Wrong password or secret, or not a session (PersonOnly)")).WithResponse(429, OpenApiJson.For<ApiErrorResponse>("Too many wrong attempts")));

            // Sign out
            app.Delete("/api/v1/account/session", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!ctx.IsAuthenticated)
                {
                    req.Http.Response.StatusCode = 401;
                    return (object)new ApiErrorResponse { Error = ApiResultEnum.NotAuthorized, Message = "Authentication required" };
                }

                if (ctx.CredentialKind != Armada.Core.Enums.CredentialKindEnum.Session || String.IsNullOrEmpty(ctx.CredentialId))
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Only a session signs out. Delete a token with DELETE /api/v1/credentials/{id}." };
                }

                await _database.Credentials.DeleteAsync(ctx.TenantId!, ctx.CredentialId).ConfigureAwait(false);
                _elevation.End(ctx.CredentialId);
                return new SuccessResult { Success = true };
            },
            api => api.WithTag("Authentication").WithSummary("Sign out").WithDescription("Ends the session of the request, and its elevation.").WithResponse(200, OpenApiJson.For<SuccessResult>("Signed out")).WithResponse(400, OpenApiResponseMetadata.BadRequest()));

            // WhoAmI
            app.Get("/api/v1/whoami", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }

                TenantMetadata? tenant = await _database.Tenants.ReadAsync(ctx.TenantId!).ConfigureAwait(false);
                UserMaster? user = await _database.Users.ReadByIdAsync(ctx.UserId!).ConfigureAwait(false);

                WhoAmIResult whoami = new WhoAmIResult
                {
                    Tenant = tenant,
                    User = user != null ? UserMaster.Redact(user) : null,
                    PasswordChangeRequired = user != null && !user.HasPassword()
                };
                return (object)whoami;
            },
            api => api.WithTag("Authentication").WithSummary("Get current identity").WithResponse(200, OpenApiJson.For<WhoAmIResult>("The caller")));

            // Self-service password change (required for the seeded admin before its session can use the API)
            app.Put<PasswordChangeRequest>("/api/v1/account/password", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }

                PasswordChangeRequest? change = null;
                try { change = JsonSerializer.Deserialize<PasswordChangeRequest>(req.Http.Request.DataAsString, _jsonOptions); } catch (JsonException) { }
                UserMaster? user = await _database.Users.ReadByIdAsync(ctx.UserId!).ConfigureAwait(false);
                if (user == null || String.Equals(user.Id, ArmadaConstants.SystemUserId, StringComparison.Ordinal))
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "This identity has no password to change" };
                }

                // An account without a password was opened with a one-time code; that session sets the first one.
                bool first = !user.HasPassword() && ctx.CredentialKind == Armada.Core.Enums.CredentialKindEnum.Session;
                if (change == null || String.IsNullOrEmpty(change.NewPassword) || (!first && String.IsNullOrEmpty(change.CurrentPassword)))
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = first ? "NewPassword is required" : "CurrentPassword and NewPassword are required" };
                }

                if (change.NewPassword!.Length < PasswordChangeRequest.MinimumLength || String.Equals(change.NewPassword, ArmadaConstants.DefaultUserPassword, StringComparison.Ordinal))
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "NewPassword must be at least " + PasswordChangeRequest.MinimumLength + " characters and must not be the default password" };
                }

                if (String.Equals(change.NewPassword, change.CurrentPassword, StringComparison.Ordinal))
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "NewPassword must differ from CurrentPassword" };
                }

                if (!first && !user.VerifyPassword(change.CurrentPassword!))
                {
                    req.Http.Response.StatusCode = 403;
                    return new ApiErrorResponse { Error = ApiResultEnum.Forbidden, Message = "Current password is incorrect." };
                }

                user.PasswordSha256 = UserMaster.ComputePasswordHash(change.NewPassword);
                user.LastUpdateUtc = DateTime.UtcNow;
                await _database.Users.UpdateAsync(user).ConfigureAwait(false);
                await UserSessions.EndAsync(_database, _elevation, user.TenantId, user.Id, ctx.CredentialId).ConfigureAwait(false);

                return (object)new WhoAmIResult
                {
                    Tenant = await _database.Tenants.ReadAsync(user.TenantId).ConfigureAwait(false),
                    User = UserMaster.Redact(user),
                    PasswordChangeRequired = false
                };
            },
            api => api
                .WithTag("Authentication")
                .WithSummary("Change the caller's password")
                .WithDescription("Changes the authenticated user's password after verifying the current one, and ends the person's other sessions. A session that was opened with a one-time code, because the account has no password, sets the first one without CurrentPassword, and can use nothing else until it has.")
                .WithRequestBody(OpenApiJson.BodyFor<PasswordChangeRequest>("Current and new password", true))
                .WithResponse(200, OpenApiJson.For<WhoAmIResult>("Updated identity"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest()));

            // Tenant Lookup
            app.Post("/api/v1/tenants/lookup", async (ApiRequest req) =>
            {
                // Maps an email to its tenants: every request counts against a per-address budget.
                TimeSpan? lookupRetry = _rateLimiter?.CheckAndCountLookup(ClientAddress(req.Http));
                if (lookupRetry != null) return (object)TooManyAttempts(req.Http, lookupRetry.Value);

                string body = req.Http.Request.DataAsString;
                TenantLookupRequest? lookupReq = JsonSerializer.Deserialize<TenantLookupRequest>(body, _jsonOptions);
                if (lookupReq == null || string.IsNullOrEmpty(lookupReq.Email))
                {
                    req.Http.Response.StatusCode = 400;
                    return (object)new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Email is required" };
                }

                lookupReq.ApplyPagingQuerystring(key => QueryValueReader.Read(req.Query, key));

                // Paged and counted in the database: one page of the active tenants where the email exists.
                EnumerationQuery page = new EnumerationQuery();
                page.CopyPagingFrom(lookupReq);
                EnumerationResult<TenantListEntry> tenants = await _database.Users.EnumerateTenantsByEmailAsync(lookupReq.Email.ToLowerInvariant(), page).ConfigureAwait(false);
                if (tenants.TotalRecords == 0)
                {
                    // An address without an account is answered like one of the default tenant. The password step then fails
                    // with the words for a wrong password, so this step does not tell which addresses exist.
                    TenantMetadata? standard = await _database.Tenants.ReadAsync(Constants.DefaultTenantId).ConfigureAwait(false);
                    List<TenantListEntry> one = new List<TenantListEntry>();
                    if (standard != null && page.Offset == 0) one.Add(new TenantListEntry(standard.Id, standard.Name));
                    tenants = EnumerationResult<TenantListEntry>.Create(page, one, standard == null ? 0 : 1);
                }

                TenantLookupResult lookup = new TenantLookupResult();
                lookup.Tenants = lookup.TakePage(tenants);
                return (object)lookup;
            },
            api => api
                .WithTag("Authentication")
                .WithSummary("Look up tenants by email")
                .WithDescription("Unauthenticated and rate-limited. Returns one page of the active tenants in which a user with the email exists, ordered by tenant name then id, with ContinuationToken and TotalRecords. An email without an account is answered with the default tenant, so the answer does not tell whether the email exists. Paging comes from the body (MaxResults 1 to 1000, default 10, Skip or ContinuationToken) or the querystring, which overrides it.")
                .WithRequestBody(OpenApiJson.BodyFor<TenantLookupRequest>("Email and paging", false))
                .WithResponse(200, OpenApiJson.For<TenantLookupResult>("One page of tenants"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest()));

            // Onboarding
            app.Post("/api/v1/onboarding", async (ApiRequest req) =>
            {
                if (!_settings.AllowSelfRegistration)
                {
                    req.Http.Response.StatusCode = 403;
                    return (object)new OnboardingResult { Success = false, ErrorMessage = "Self-registration is disabled" };
                }

                TimeSpan? onboardingRetry = _rateLimiter?.CheckAndCountLookup(ClientAddress(req.Http));
                if (onboardingRetry != null) return (object)TooManyAttempts(req.Http, onboardingRetry.Value);

                string body = req.Http.Request.DataAsString;
                OnboardingRequest? onbReq = JsonSerializer.Deserialize<OnboardingRequest>(body, _jsonOptions);
                if (onbReq == null || string.IsNullOrEmpty(onbReq.TenantId) || string.IsNullOrEmpty(onbReq.Email) || string.IsNullOrEmpty(onbReq.Password))
                {
                    req.Http.Response.StatusCode = 400;
                    return (object)new OnboardingResult { Success = false, ErrorMessage = "TenantId, Email, and Password are required" };
                }

                TenantMetadata? tenant = await _database.Tenants.ReadAsync(onbReq.TenantId).ConfigureAwait(false);
                if (tenant == null || !tenant.AllowsAccess)
                {
                    req.Http.Response.StatusCode = 400;
                    return (object)new OnboardingResult { Success = false, ErrorMessage = "Tenant not found or inactive" };
                }

                UserMaster? existing = await _database.Users.ReadByEmailAsync(onbReq.TenantId, onbReq.Email).ConfigureAwait(false);
                if (existing != null)
                {
                    req.Http.Response.StatusCode = 409;
                    return (object)new OnboardingResult { Success = false, ErrorMessage = "Email already exists in this tenant" };
                }

                UserMaster newUser = new UserMaster(onbReq.TenantId, onbReq.Email, onbReq.Password);
                newUser.FirstName = onbReq.FirstName;
                newUser.LastName = onbReq.LastName;
                newUser.IsAdmin = false;
                newUser.IsTenantAdmin = false;
                newUser.Locale = PersonLocale.FromAcceptLanguage(req.Http.Request.Headers.Get("Accept-Language"));
                try
                {
                    await DuplicateEntityGuard.EnsureUserEmailAvailableAsync(_database, newUser, _settings.UniqueEmailAcrossTenants).ConfigureAwait(false);
                    await TenantEntitlementGuard.EnsureCanCreateAsync(_database, newUser.TenantId, Armada.Core.Enums.TenantLimitKindEnum.Users).ConfigureAwait(false);
                    await _database.Users.CreateAsync(newUser).ConfigureAwait(false);
                }
                catch (TenantLimitExceededException limitEx)
                {
                    req.Http.Response.StatusCode = 409;
                    return (object)new OnboardingResult { Success = false, ErrorMessage = limitEx.Message };
                }
                catch (DuplicateEntityException)
                {
                    // A concurrent registration of the same email won the unique index after the check above.
                    req.Http.Response.StatusCode = 409;
                    return (object)new OnboardingResult { Success = false, ErrorMessage = "Email already exists in this tenant" };
                }

                req.Http.Response.Headers["Cache-Control"] = "no-store";
                Credential newCred = await _credentials.CreateAsync(onbReq.TenantId, newUser.Id, Armada.Core.Enums.CredentialKindEnum.Personal, "First token").ConfigureAwait(false);

                return (object)new OnboardingResult
                {
                    Success = true,
                    Tenant = tenant,
                    User = UserMaster.Redact(newUser),
                    Credential = newCred
                };
            },
            api => api.WithTag("Authentication").WithSummary("Self-register a new user").WithRequestBody(OpenApiJson.BodyFor<OnboardingRequest>("Tenant, email and password", true)).WithResponse(200, OpenApiJson.For<OnboardingResult>("Registered; Credential holds the bearer token")).WithResponse(400, OpenApiJson.For<OnboardingResult>("Not registered; ErrorMessage says why")).WithResponse(403, OpenApiJson.For<OnboardingResult>("Self-registration is disabled")).WithResponse(409, OpenApiJson.For<OnboardingResult>("The email is taken or a tenant limit was reached")));
        }

        private async Task<AuthenticateResult> OpenSessionAsync(ApiRequest req, string tenantId, string userId, AuthenticateRequest request, bool passwordChangeRequired)
        {
            Credential session = await _credentials.OpenSessionAsync(tenantId, userId, request.Client, request.ElevationSecret).ConfigureAwait(false);
            bool first = _first.SignedIn(userId);
            await PersonLocale.RecordFirstClientAsync(_database, userId, request.Locale, req.Http.Request.Headers.Get("Accept-Language")).ConfigureAwait(false);
            return new AuthenticateResult { Success = true, Token = session.BearerToken, ExpiresUtc = session.ExpiresUtc, PasswordChangeRequired = passwordChangeRequired, GeneratedPassword = first && !passwordChangeRequired };
        }

        /// <summary>
        /// The token of the header that identified the caller, when a request carries two.
        /// </summary>
        private async Task<string?> PresentedTokenAsync(HttpContextBase ctx, AuthContext caller)
        {
            string? authorization = ctx.Request.Headers.Get("Authorization");
            string? header = ctx.Request.Headers.Get("X-Token");
            string? bearer = authorization != null && authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? authorization.Substring(7).Trim() : null;
            if (String.IsNullOrEmpty(bearer)) return header?.Trim();
            AuthContext alone = await _authenticationService.AuthenticateAsync(authorization, null).ConfigureAwait(false);
            return String.Equals(alone.CredentialId, caller.CredentialId, StringComparison.Ordinal) ? bearer : header?.Trim();
        }

        /// <summary>
        /// Client address of a request as seen by the listener (X-Forwarded-For is not trusted).
        /// </summary>
        /// <param name="ctx">HTTP context.</param>
        /// <returns>Address, or null.</returns>
        public static string? ClientAddress(HttpContextBase ctx)
        {
            if (ctx == null) return null;
            string? address = ctx.Request.Source?.IpAddress?.ToString();
            return string.IsNullOrEmpty(address) ? null : address;
        }

        /// <summary>
        /// Whether a request presents a guessable credential header (Authorization). X-Token is not
        /// counted, so that a lockout does not end the sessions of people who are signed in.
        /// </summary>
        /// <param name="ctx">HTTP context.</param>
        /// <returns>True when a guessable credential is presented.</returns>
        public static bool PresentsGuessableCredential(HttpContextBase ctx)
        {
            if (ctx == null) return false;
            return !string.IsNullOrEmpty(ctx.Request.Headers.Get("Authorization"));
        }

        /// <summary>
        /// The message of a 401 for a request that carried no credential the Admiral accepts. A 1.x script that still sends
        /// X-Api-Key is told the one change it needs.
        /// </summary>
        /// <param name="ctx">HTTP context.</param>
        /// <returns>The message.</returns>
        public static string UnauthenticatedMessage(HttpContextBase ctx)
        {
            bool apiKey = ctx != null && !string.IsNullOrEmpty(ctx.Request.Headers.Get(RemovedApiKeyHeader)) && !PresentsGuessableCredential(ctx);
            return apiKey
                ? "Authentication required. The " + RemovedApiKeyHeader + " header was removed in 2.0.0: send a token as Authorization: Bearer <token>, from armada token create."
                : UnauthenticatedMessage(ctx?.Request.Headers.Get("Authorization"), ctx?.Request.Headers.Get("X-Token"));
        }

        /// <summary>
        /// The message of a 401: nothing was sent, it was sent in a form that cannot be read, or it is not valid.
        /// </summary>
        /// <param name="authorization">The Authorization header, or null.</param>
        /// <param name="session">The X-Token header, or null.</param>
        /// <returns>The message.</returns>
        public static string UnauthenticatedMessage(string? authorization, string? session)
        {
            if (String.IsNullOrWhiteSpace(authorization) && String.IsNullOrWhiteSpace(session))
                return "Authentication required. No credential was sent: send a token as Authorization: Bearer <token>. Make one with armada token create, or sign in with POST /api/v1/authenticate.";
            if (!String.IsNullOrWhiteSpace(authorization) && !authorization.Trim().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return "Authentication required. The Authorization header must be Bearer <token>.";
            return "Authentication required. The credential is not valid: it is mistyped, expired or revoked. Sign in again, or make a new token with armada token create.";
        }

        /// <summary>
        /// The 1.x header that carried the API key.
        /// </summary>
        public const string RemovedApiKeyHeader = "X-Api-Key";

        /// <summary>
        /// Prepare a 429 response with Retry-After and return its body.
        /// </summary>
        /// <param name="ctx">HTTP context.</param>
        /// <param name="retryAfter">Remaining lockout.</param>
        /// <returns>Error body.</returns>
        public static ApiErrorResponse TooManyAttempts(HttpContextBase ctx, TimeSpan retryAfter)
        {
            string seconds = Armada.Core.Services.LoginRateLimiter.ToRetryAfterSeconds(retryAfter);
            ctx.Response.StatusCode = 429;
            ctx.Response.Headers.Add("Retry-After", seconds);
            return new ApiErrorResponse { Error = ApiResultEnum.SlowDown, Message = "Too many failed attempts; try again in " + seconds + " seconds" };
        }
    }
}
