namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Server.Responses;
    using SyslogLogging;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes of credentials (AG-2.6, AG-2.8): list, create by kind, replace, revoke, reveal, and the enrollment codes
    /// that yield one. Creating, replacing and revealing need an elevated session.
    /// </summary>
    public sealed class CredentialRoutes
    {
        #region Public-Members

        /// <summary>
        /// Holds back accounts changed from outside their tenant, or null when nothing does.
        /// </summary>
        public AccountChangeService? AccountChanges { get; set; } = null;

        /// <summary>
        /// Called after a reveal was recorded, for example to send credential.revealed. Null calls nothing.
        /// </summary>
        public Action<Reveal>? OnRevealed { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly string _Header = "[CredentialRoutes] ";
        private readonly DatabaseDriver _Database;
        private readonly CredentialService _Credentials;
        private readonly IElevationService _Elevation;
        private readonly LoginRateLimiter? _RateLimiter;
        private readonly ArmadaSettings _Settings;
        private readonly LoggingModule _Logging;
        private readonly JsonSerializerOptions _Json;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="credentials">Creates, replaces and reveals credentials.</param>
        /// <param name="elevation">Checks that the caller is a person who is present.</param>
        /// <param name="rateLimiter">Login rate limiter, or null for none.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="logging">Logging.</param>
        /// <param name="json">Serializer options.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        public CredentialRoutes(DatabaseDriver database, CredentialService credentials, IElevationService elevation, LoginRateLimiter? rateLimiter, ArmadaSettings settings, LoggingModule logging, JsonSerializerOptions json)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Credentials = credentials ?? throw new ArgumentNullException(nameof(credentials));
            _Elevation = elevation ?? throw new ArgumentNullException(nameof(elevation));
            _RateLimiter = rateLimiter;
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _Json = json ?? throw new ArgumentNullException(nameof(json));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the routes.
        /// </summary>
        /// <param name="app">Webserver.</param>
        /// <param name="authenticate">Authenticates a request.</param>
        /// <param name="authz">Authorization service.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        public void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            if (app == null) throw new ArgumentNullException(nameof(app));
            if (authenticate == null) throw new ArgumentNullException(nameof(authenticate));
            if (authz == null) throw new ArgumentNullException(nameof(authz));

            Func<ApiRequest, Func<AuthContext, Task<object>>, Task<object>> authorized = async (req, handler) =>
            {
                AuthContext caller = await authenticate(req.Http).ConfigureAwait(false);
                if (authz.IsAuthorized(caller, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery)) return await handler(caller).ConfigureAwait(false);
                return caller.IsAuthenticated
                    ? Error(req, 403, ApiResultEnum.Forbidden, "You do not have permission to perform this action")
                    : Error(req, 401, ApiResultEnum.NotAuthorized, "Authentication required");
            };

            app.Get("/api/v1/credentials", req => authorized(req, caller =>
                {
                    EnumerationQuery query = new EnumerationQuery();
                    query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                    return ListAsync(caller, query);
                }),
                api => api.WithTag("Credentials").WithSummary("List credentials").WithResponse(200, OpenApiJson.For<EnumerationResult<Credential>>("One page")));

            app.Post("/api/v1/credentials/enumerate", req => authorized(req, caller => ListAsync(caller, EnumerationRequestReader.Read(req, _Json))),
                api => api.WithTag("Credentials").WithSummary("Enumerate credentials").WithDescription("One page of credentials, sessions included, without their values: a global admin sees every tenant, a tenant admin their tenant, and other users their own. Paging comes from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken).").WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false)).WithResponse(200, OpenApiJson.For<EnumerationResult<Credential>>("One page")));

            app.Post("/api/v1/credentials", req => authorized(req, async caller =>
                {
                    string? wrongKind = Read<CredentialKindProbe>(req)?.Refusal();
                    if (wrongKind != null) return Error(req, 400, ApiResultEnum.BadRequest, wrongKind);
                    CredentialIssueRequest? request = Read<CredentialIssueRequest>(req);
                    if (request != null) request.HarborId = null;
                    return await IssueAsync(req, caller, request, CredentialKindEnum.Personal).ConfigureAwait(false);
                }),
                api => Issue(api, "Create a personal token", "Creates a personal token for the caller, or for another user when an administrator names one. The kind comes from the route: a Kind in the body other than Personal is refused with the route that creates it. The value is returned once and can be revealed later. Needs an elevated session (ElevationRequired), whatever the client.").WithRequestBody(OpenApiJson.BodyFor<CredentialIssueRequest>("Name, owner and expiry", true)));

            app.Post("/api/v1/credentials/harbor", req => authorized(req, caller => IssueAsync(req, caller, Read<CredentialIssueRequest>(req), CredentialKindEnum.Harbor)),
                api => Issue(api, "Create a Harbor credential", "Creates the credential of one Harbor. It is accepted by the Harbor link for that Harbor, and for the reads of its own status window. Needs an elevated session.").WithRequestBody(OpenApiJson.BodyFor<CredentialIssueRequest>("HarborId, name, owner and expiry", true)));

            app.Post("/api/v1/credentials/harness", req => authorized(req, caller => IssueAsync(req, caller, Read<CredentialIssueRequest>(req), CredentialKindEnum.Harness)),
                api => Issue(api, "Create a harness token", "Creates a token for the Armada tools of an agent harness. It is accepted on the MCP endpoint only. Needs an elevated session.").WithRequestBody(OpenApiJson.BodyFor<CredentialIssueRequest>("Name, owner and expiry", true)));

            app.Post("/api/v1/credentials/provisioning", req => authorized(req, async caller =>
                {
                    if (!_Settings.HostedMode) return Error(req, 403, ApiResultEnum.Forbidden, "Only an Admiral in hosted mode has provisioning credentials");
                    return await IssueAsync(req, caller, Read<CredentialIssueRequest>(req), CredentialKindEnum.Provisioning).ConfigureAwait(false);
                }),
                api => Issue(api, "Create a provisioning credential", "Hosted mode, global administrators only. Creates the credential of the service that signs people up: it makes the calls the account portal makes (docs/HOSTED_PLATFORM_CONTRACT.md lists them) and nothing else. Needs an elevated session.").WithRequestBody(OpenApiJson.BodyFor<CredentialIssueRequest>("Name, owner and expiry", true)));

            app.Post("/api/v1/credentials/enrollment-codes", req => authorized(req, caller => CreateCodeAsync(req, caller, Read<CredentialIssueRequest>(req))),
                api => api.WithTag("Credentials").WithSummary("Create an enrollment code").WithDescription("Creates a code that a machine nobody signs in to by hand exchanges once for a token: a Harbor credential when HarborId is set, otherwise a personal token. The code is returned once. Needs an elevated session.").WithRequestBody(OpenApiJson.BodyFor<CredentialIssueRequest>("What the code yields", true)).WithResponse(201, OpenApiJson.For<OneTimeCode>("The code")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly or ElevationRequired")));

            app.Post("/api/v1/credentials/enroll", EnrollAsync,
                api => api.WithTag("Credentials").WithSummary("Exchange an enrollment code").WithDescription("Unauthenticated and rate-limited. Exchanges a code for its token. A code works once.").WithRequestBody(OpenApiJson.BodyFor<EnrollRequest>("The code", true)).WithResponse(201, OpenApiJson.For<Credential>("The token, shown once")).WithResponse(401, OpenApiJson.For<ApiErrorResponse>("The code is not accepted")));

            app.Post("/api/v1/credentials/rotate-issued-before-upgrade", req => authorized(req, async caller =>
                {
                    ActRefusal? refusal = _Elevation.Check(caller, true);
                    if (refusal != null) return ActRefusalResponse.For(req.Http, refusal);
                    string? tenant = caller.IsAdmin && !_Settings.HostedMode ? null : caller.TenantId;
                    return await _Credentials.RotateIssuedBeforeUpgradeAsync(tenant).ConfigureAwait(false);
                }),
                api => api.WithTag("Credentials").WithSummary("Replace every token issued before 2.0").WithDescription("Tenant admins. Replaces the value of every token a 1.x release issued, because a copy of a 1.x database holds those values in the clear. The old values stop working at once. The answer names the credentials; read the new values with reveal. Needs an elevated session.").WithResponse(200, OpenApiJson.For<CredentialRotation>("What was replaced")).WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly or ElevationRequired")));

            app.Get("/api/v1/credentials/{id}", req => authorized(req, async caller =>
                {
                    Credential? credential = await FindAsync(caller, req.Parameters["id"]).ConfigureAwait(false);
                    return credential == null ? NotFound(req) : Credential.Redact(credential);
                }),
                api => api.WithResponse(200, OpenApiJson.For<Credential>("The credential, without its value")).WithParameter(OpenApiParameterMetadata.Path("id", "Credential ID (crd_ prefix)")).WithTag("Credentials").WithSummary("Get credential by ID").WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Put("/api/v1/credentials/{id}", req => authorized(req, caller => UpdateAsync(req, caller)),
                api => api.WithResponse(200, OpenApiJson.For<Credential>("The credential after the change, without its value")).WithRequestBody(OpenApiJson.BodyFor<Credential>("Name, Active and ExpiresUtc; everything else is kept", true)).WithParameter(OpenApiParameterMetadata.Path("id", "Credential ID (crd_ prefix)")).WithTag("Credentials").WithSummary("Update credential").WithDescription("Changes the name, the expiry and whether the credential works. Enabling it again or letting it last longer needs an elevated session.").WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Delete("/api/v1/credentials/{id}", req => authorized(req, async caller =>
                {
                    Credential? credential = await FindAsync(caller, req.Parameters["id"]).ConfigureAwait(false);
                    if (credential == null) return NotFound(req);
                    if (credential.IsProtected) return Error(req, 403, ApiResultEnum.Forbidden, "Protected resources cannot be deleted directly");
                    await _Database.Credentials.DeleteAsync(credential.TenantId, credential.Id).ConfigureAwait(false);
                    _Elevation.End(credential.Id);
                    return new SuccessResult { Success = true };
                }),
                api => api.WithResponse(200, OpenApiJson.For<SuccessResult>("The credential was deleted")).WithParameter(OpenApiParameterMetadata.Path("id", "Credential ID (crd_ prefix)")).WithTag("Credentials").WithSummary("Delete credential").WithDescription("Revokes a token, or ends a session.").WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/credentials/{id}/rotate", req => authorized(req, async caller =>
                {
                    Credential? credential = await FindAsync(caller, req.Parameters["id"]).ConfigureAwait(false);
                    if (credential == null) return NotFound(req);
                    ApiErrorResponse? denied = await RefuseChangeAsync(req, caller, credential).ConfigureAwait(false);
                    if (denied != null) return denied;
                    if (credential.Kind == CredentialKindEnum.Session) return Error(req, 400, ApiResultEnum.BadRequest, "A session is not replaced. Sign in again.");
                    return await ValueAsync(req, () => _Credentials.RotateAsync(credential)).ConfigureAwait(false);
                }),
                api => Issue(api, "Replace a token", "Replaces the value of a token. The old value stops working at once. Needs an elevated session.").WithParameter(OpenApiParameterMetadata.Path("id", "Credential ID (crd_ prefix)")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/credentials/{id}/reveal", req => authorized(req, caller => RevealAsync(req, caller)),
                api => api.WithTag("Credentials").WithSummary("Reveal a token").WithDescription("Returns the value of a stored token to a tenant administrator in an elevated session, who gives a reason. The reveal is recorded and the owner of the token and the tenant's administrators are told. A session has no stored copy (NotRevealable). A global administrator's token needs a global administrator. An administrator whose account somebody outside the tenant changed waits (AccountHeld). Refused through the remote-access Proxy.").WithParameter(OpenApiParameterMetadata.Path("id", "Credential ID (crd_ prefix)")).WithRequestBody(OpenApiJson.BodyFor<RevealRequest>("Why the value is needed", true)).WithResponse(200, OpenApiJson.For<RevealedCredential>("The value")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly, ElevationRequired or AccountHeld")).WithResponse(404, OpenApiResponseMetadata.NotFound()).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("NotRevealable")));

            app.Get("/api/v1/reveals", req => authorized(req, caller =>
                {
                    EnumerationQuery query = new EnumerationQuery();
                    query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                    return ListRevealsAsync(caller, query);
                }),
                api => api.WithTag("Credentials").WithSummary("List reveals").WithResponse(200, OpenApiJson.For<EnumerationResult<Reveal>>("One page")));

            app.Post("/api/v1/reveals/enumerate", req => authorized(req, caller => ListRevealsAsync(caller, EnumerationRequestReader.Read(req, _Json))),
                api => api.WithTag("Credentials").WithSummary("Enumerate reveals").WithDescription("Who revealed which token, when and why. A tenant administrator sees the tenant's, other users those of their own tokens, a global administrator every tenant's unless the Admiral is hosted.").WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false)).WithResponse(200, OpenApiJson.For<EnumerationResult<Reveal>>("One page")));
        }

        #endregion

        #region Private-Methods

        private static OpenApiRouteMetadata Issue(OpenApiRouteMetadata api, string summary, string description)
        {
            return api.WithTag("Credentials").WithSummary(summary).WithDescription(description)
                .WithResponse(201, OpenApiJson.For<Credential>("The credential, with its value in BearerToken"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly or ElevationRequired"));
        }

        private static ApiErrorResponse Error(ApiRequest req, int status, ApiResultEnum error, string message)
        {
            req.Http.Response.StatusCode = status;
            return new ApiErrorResponse { Error = error, Message = message };
        }

        private static ApiErrorResponse NotFound(ApiRequest req)
        {
            return Error(req, 404, ApiResultEnum.NotFound, "Token not found. Check the id: a record you may not see gives the same answer.");
        }

        private static ApiErrorResponse BadBody(ApiRequest req)
        {
            return Error(req, 400, ApiResultEnum.BadRequest, "Invalid request body");
        }

        private T? Read<T>(ApiRequest req) where T : class
        {
            string body = req.Http.Request.DataAsString;
            return String.IsNullOrWhiteSpace(body) ? null : JsonSerializer.Deserialize<T>(body, _Json);
        }

        private async Task<object> ListAsync(AuthContext caller, EnumerationQuery query)
        {
            EnumerationResult<Credential> result;
            if (caller.IsAdmin) result = await _Database.Credentials.EnumerateAsync(query).ConfigureAwait(false);
            else if (caller.IsTenantAdmin) result = await _Database.Credentials.EnumerateAsync(caller.TenantId!, query).ConfigureAwait(false);
            else result = await _Database.Credentials.EnumerateByUserAsync(caller.TenantId!, caller.UserId!, query).ConfigureAwait(false);
            result.Objects = result.Objects.Select(credential => Credential.Redact(credential)).ToList();
            return result;
        }

        private async Task<object> ListRevealsAsync(AuthContext caller, EnumerationQuery query)
        {
            string? tenant = caller.IsAdmin && !_Settings.HostedMode ? null : caller.TenantId;
            string? owner = caller.IsAdmin || caller.IsTenantAdmin ? null : caller.UserId;
            return await _Database.Reveals.EnumerateAsync(tenant, owner, query).ConfigureAwait(false);
        }

        /// <summary>
        /// The credential, when the caller may know that it exists.
        /// </summary>
        private async Task<Credential?> FindAsync(AuthContext caller, string id)
        {
            Credential? credential = caller.IsAdmin
                ? await _Database.Credentials.ReadByIdAsync(id).ConfigureAwait(false)
                : await _Database.Credentials.ReadAsync(caller.TenantId!, id).ConfigureAwait(false);
            if (credential == null || (!caller.IsAdmin && !caller.IsTenantAdmin && credential.UserId != caller.UserId)) return null;
            return credential;
        }

        /// <summary>
        /// Refuse a change that gives a token power: the caller must be a present person, and a global administrator's token
        /// needs a global administrator.
        /// </summary>
        private async Task<ApiErrorResponse?> RefuseChangeAsync(ApiRequest req, AuthContext caller, Credential credential)
        {
            ApiErrorResponse? owner = await RefuseOwnerAsync(req, caller, credential).ConfigureAwait(false);
            if (owner != null) return owner;
            ActRefusal? refusal = _Elevation.Check(caller, true);
            return refusal == null ? null : ActRefusalResponse.For(req.Http, refusal);
        }

        private async Task<ApiErrorResponse?> RefuseOwnerAsync(ApiRequest req, AuthContext caller, Credential credential)
        {
            if (caller.IsAdmin || credential.UserId == caller.UserId) return null;
            UserMaster? owner = await _Database.Users.ReadByIdAsync(credential.UserId).ConfigureAwait(false);
            return owner != null && owner.IsAdmin ? Error(req, 403, ApiResultEnum.Forbidden, "Only a global admin may do this with a global admin's credential") : null;
        }

        /// <summary>
        /// Find the owner a request names, or refuse it.
        /// </summary>
        private async Task<object> OwnerAsync(ApiRequest req, AuthContext caller, CredentialIssueRequest request)
        {
            string userId = (caller.IsAdmin || caller.IsTenantAdmin) && !String.IsNullOrWhiteSpace(request.UserId) ? request.UserId.Trim() : caller.UserId!;
            UserMaster? owner = await _Database.Users.ReadByIdAsync(userId).ConfigureAwait(false);
            if (owner == null || (!caller.IsAdmin && owner.TenantId != caller.TenantId)) return Error(req, 400, ApiResultEnum.BadRequest, "User not found in tenant");
            if (caller.IsAdmin && !String.IsNullOrWhiteSpace(request.UserId) && !String.IsNullOrWhiteSpace(request.TenantId) && owner.TenantId != request.TenantId.Trim())
                return Error(req, 400, ApiResultEnum.BadRequest, "User not found in tenant");
            if (String.Equals(owner.Id, Constants.SystemUserId, StringComparison.Ordinal)) return Error(req, 400, ApiResultEnum.BadRequest, "The system identity has no tokens");
            if (owner.IsAdmin && !caller.IsAdmin) return Error(req, 403, ApiResultEnum.Forbidden, "Only a global admin may create a credential for a global admin account");
            return owner;
        }

        private async Task<object> IssueAsync(ApiRequest req, AuthContext caller, CredentialIssueRequest? request, CredentialKindEnum kind)
        {
            if (request == null) return BadBody(req);

            // The service that signs people up creates their first tokens, with the credential made for that. Everybody else
            // is a person who is present.
            bool provisioning = caller.CredentialKind == CredentialKindEnum.Provisioning && kind == CredentialKindEnum.Personal;
            if (!provisioning)
            {
                ActRefusal? refusal = _Elevation.Check(caller, true);
                if (refusal != null) return ActRefusalResponse.For(req.Http, refusal);
            }

            object found = await OwnerAsync(req, caller, request).ConfigureAwait(false);
            if (!(found is UserMaster owner)) return found;
            if (provisioning && (owner.IsAdmin || CredentialSurface.IsOperatorTenant(owner.TenantId))) return Error(req, 403, ApiResultEnum.Forbidden, "A provisioning credential creates no token for a global admin or an account of the operator's own tenant");
            ApiErrorResponse? harbor = await RefuseHarborAsync(req, owner, request.HarborId).ConfigureAwait(false);
            if (harbor != null) return harbor;
            return await ValueAsync(req, () => _Credentials.CreateAsync(owner.TenantId, owner.Id, kind, request.Name, request.HarborId, request.ExpiresUtc)).ConfigureAwait(false);
        }

        private async Task<object> CreateCodeAsync(ApiRequest req, AuthContext caller, CredentialIssueRequest? request)
        {
            if (request == null) return BadBody(req);
            ActRefusal? refusal = _Elevation.Check(caller, true);
            if (refusal != null) return ActRefusalResponse.For(req.Http, refusal);
            object found = await OwnerAsync(req, caller, request).ConfigureAwait(false);
            if (!(found is UserMaster owner)) return found;
            ApiErrorResponse? harbor = await RefuseHarborAsync(req, owner, request.HarborId).ConfigureAwait(false);
            if (harbor != null) return harbor;
            CredentialKindEnum kind = String.IsNullOrWhiteSpace(request.HarborId) ? CredentialKindEnum.Personal : CredentialKindEnum.Harbor;
            return await ValueAsync(req, () => _Credentials.CreateEnrollmentCodeAsync(owner.TenantId, owner.Id, caller.UserId, kind, request.HarborId, request.Name, request.ExpiresUtc)).ConfigureAwait(false);
        }

        private async Task<ApiErrorResponse?> RefuseHarborAsync(ApiRequest req, UserMaster owner, string? harborId)
        {
            if (String.IsNullOrWhiteSpace(harborId)) return null;
            Harbor? harbor = await _Database.Harbors.ReadAsync(harborId.Trim()).ConfigureAwait(false);

            // A Harbor may get its credential before it connects for the first time, so an unknown id is accepted.
            if (harbor == null || HarborService.AcceptsCredentialOf(harbor, owner)) return null;
            return String.Equals(harbor.TenantId, owner.TenantId, StringComparison.Ordinal)
                ? Error(req, 400, ApiResultEnum.BadRequest, "That Harbor is registered to another user. Create the credential for that user, or delete the Harbor first")
                : Error(req, 400, ApiResultEnum.BadRequest, "Harbor not found in tenant");
        }

        private async Task<object> EnrollAsync(ApiRequest req)
        {
            string? address = AuthRoutes.ClientAddress(req.Http);
            TimeSpan? wait = _RateLimiter?.CheckAddress(address);
            if (wait != null) return AuthRoutes.TooManyAttempts(req.Http, wait.Value);
            EnrollRequest? request = Read<EnrollRequest>(req);
            if (request == null || String.IsNullOrWhiteSpace(request.Code)) return BadBody(req);
            NoStore(req);
            try
            {
                Credential? credential = await _Credentials.EnrollAsync(request.Code, request.Name).ConfigureAwait(false);
                if (credential != null)
                {
                    _Logging.Info(_Header + "an enrollment code was exchanged for credential " + credential.Id + " of user " + credential.UserId);
                    req.Http.Response.StatusCode = 201;
                    return credential;
                }
            }
            catch (MasterKeyUnavailableException ex)
            {
                return Error(req, 500, ApiResultEnum.InternalError, ex.Message);
            }

            _RateLimiter?.RecordAddressFailure(address);
            return Error(req, 401, ApiResultEnum.NotAuthorized, "The enrollment code is not accepted. It may have been used or have expired");
        }

        private async Task<object> UpdateAsync(ApiRequest req, AuthContext caller)
        {
            Credential? body = Read<Credential>(req);
            if (body == null) return BadBody(req);
            Credential? credential = await FindAsync(caller, req.Parameters["id"]).ConfigureAwait(false);
            if (credential == null) return NotFound(req);
            DateTime? expires = body.ExpiresUtc?.ToUniversalTime();
            if (credential.Kind == CredentialKindEnum.Session && expires != credential.ExpiresUtc) expires = credential.ExpiresUtc;
            bool longer = credential.ExpiresUtc != null && (expires == null || expires > credential.ExpiresUtc);
            ApiErrorResponse? denied = (body.Active && !credential.Active) || longer
                ? await RefuseChangeAsync(req, caller, credential).ConfigureAwait(false)
                : await RefuseOwnerAsync(req, caller, credential).ConfigureAwait(false);
            if (denied != null) return denied;

            // The value, the kind and the owner never change here.
            credential.Name = body.Name;
            credential.Active = body.Active;
            credential.ExpiresUtc = expires;
            credential = await _Database.Credentials.UpdateAsync(credential).ConfigureAwait(false);
            if (!credential.Active) _Elevation.End(credential.Id);
            return Credential.Redact(credential);
        }

        private async Task<object> RevealAsync(ApiRequest req, AuthContext caller)
        {
            NoStore(req);
            string? reason = Read<RevealRequest>(req)?.Reason?.Trim();
            if (String.IsNullOrEmpty(reason) || reason.Length > RevealRequest.MaxReasonLength)
                return Error(req, 400, ApiResultEnum.BadRequest, "Reason is required and has at most " + RevealRequest.MaxReasonLength + " characters");

            // A run token is stored as a hash only and dies with its run. Its id answers the same for every caller.
            if ((req.Parameters["id"] ?? "").StartsWith(Constants.RunTokenIdPrefix, StringComparison.Ordinal))
            {
                DecisionTelemetry.CredentialReveal(caller.CredentialKind, RevealOutcomeEnum.NotRevealable);
                return ActRefusalResponse.For(req.Http, new ActRefusal(ActRefusal.NotRevealable, "A run token has no stored copy. It lives in the captain's process and ends with its run."), 409);
            }

            Credential? credential = await FindAsync(caller, req.Parameters["id"]).ConfigureAwait(false);

            // On a hosted Admiral the operator has no way to read a customer's token.
            if (credential == null || (_Settings.HostedMode && credential.TenantId != caller.TenantId)) return NotFound(req);
            ApiErrorResponse? denied = await RefuseChangeAsync(req, caller, credential).ConfigureAwait(false);
            if (denied != null)
            {
                DecisionTelemetry.CredentialReveal(caller.CredentialKind, RevealOutcomeEnum.Refused);
                return denied;
            }

            ActRefusal? held = AccountChanges == null ? null : await AccountChanges.CheckAsync(caller).ConfigureAwait(false);
            if (held != null)
            {
                DecisionTelemetry.CredentialReveal(caller.CredentialKind, RevealOutcomeEnum.Refused);
                return ActRefusalResponse.For(req.Http, held);
            }

            string? value;
            try
            {
                value = await _Credentials.RevealAsync(credential).ConfigureAwait(false);
            }
            catch (MasterKeyUnavailableException ex)
            {
                DecisionTelemetry.CredentialReveal(caller.CredentialKind, RevealOutcomeEnum.Failed);
                return Error(req, 500, ApiResultEnum.InternalError, ex.Message);
            }

            if (value == null)
            {
                DecisionTelemetry.CredentialReveal(caller.CredentialKind, RevealOutcomeEnum.NotRevealable);
                string why = credential.Kind == CredentialKindEnum.Session
                    ? "A session has no stored copy. It lives in the client that signed in."
                    : "The Admiral holds no copy it can read: the token was encrypted under another master key. Replace it with rotate.";
                return ActRefusalResponse.For(req.Http, new ActRefusal(ActRefusal.NotRevealable, why), 409);
            }

            // Recorded before the value leaves. When that fails, nothing is shown.
            Reveal reveal = await _Database.Reveals.CreateAsync(new Reveal
            {
                TenantId = credential.TenantId,
                RevealedByUserId = caller.UserId!,
                SubjectId = credential.Id,
                OwnerUserId = credential.UserId,
                Reason = reason,
                Client = caller.CredentialClient?.ToString(),
                Address = AuthRoutes.ClientAddress(req.Http)
            }).ConfigureAwait(false);
            DecisionTelemetry.CredentialReveal(caller.CredentialKind, RevealOutcomeEnum.Revealed);
            _Logging.Info(_Header + "user " + caller.UserId + " revealed credential " + credential.Id + " (" + reveal.Id + ")");
            try
            {
                OnRevealed?.Invoke(reveal);
            }
            catch (Exception ex)
            {
                _Logging.Warn(_Header + "could not announce reveal " + reveal.Id + ": " + ex.Message);
            }

            return new RevealedCredential { RevealId = reveal.Id, CredentialId = credential.Id, BearerToken = value };
        }

        private static async Task<object> ValueAsync<T>(ApiRequest req, Func<Task<T>> create) where T : class
        {
            NoStore(req);
            try
            {
                T created = await create().ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return created;
            }
            catch (ArgumentException ex)
            {
                return Error(req, 400, ApiResultEnum.BadRequest, ex.Message);
            }
            catch (MasterKeyUnavailableException ex)
            {
                return Error(req, 500, ApiResultEnum.InternalError, ex.Message);
            }
        }

        private static void NoStore(ApiRequest req)
        {
            req.Http.Response.Headers["Cache-Control"] = "no-store";
        }

        #endregion
    }
}
