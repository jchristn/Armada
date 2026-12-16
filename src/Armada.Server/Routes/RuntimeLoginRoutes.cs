namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes for runtime logins (ML-6.1) and the mission-less captain selection preview (ML-5.9). Reads need captain
    /// read permission (any authenticated caller), writes and host operations need captain write permission (tenant
    /// admin). Every route is tenant scoped through <see cref="RuntimeLoginAccessService"/>; a login of another tenant is
    /// 404. No response carries an API key, and request history never records the API key body.
    /// </summary>
    public class RuntimeLoginRoutes
    {
        #region Public-Members

        /// <summary>
        /// Data.Code of the 409 answered when the login's host cannot carry out the operation (for example it cannot open
        /// a sign-in terminal, or its Harbor lacks the runtime login capability).
        /// </summary>
        public const string UnsupportedOnHostCode = "RuntimeLoginUnsupportedOnHost";

        #endregion

        #region Private-Members

        private const string Tag = "Runtime Logins";
        private readonly RuntimeLoginAccessService _Logins;
        private readonly HarborConnectionManager? _Connections;
        private readonly CaptainSelectionAccessService? _Selections;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logins">Caller-scoped login access.</param>
        /// <param name="selections">Captain selection access for the preview route, or null (the preview answers 503).</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when a required argument is null.</exception>
        /// <param name="connections">Authenticated Harbor links.</param>
        public RuntimeLoginRoutes(RuntimeLoginAccessService logins, CaptainSelectionAccessService? selections, JsonSerializerOptions jsonOptions, HarborConnectionManager? connections = null)
        {
            _Connections = connections;
            _Logins = logins ?? throw new ArgumentNullException(nameof(logins));
            _Selections = selections;
            _JsonOptions = jsonOptions ?? throw new ArgumentNullException(nameof(jsonOptions));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the routes.
        /// </summary>
        /// <param name="app">Web server.</param>
        /// <param name="authenticate">Authentication delegate.</param>
        /// <param name="authz">Authorization service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            ArgumentNullException.ThrowIfNull(app);
            ArgumentNullException.ThrowIfNull(authenticate);
            ArgumentNullException.ThrowIfNull(authz);

            app.Get("/api/v1/codex/models", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                string? loginId = QueryValueReader.Read(req.Query, "loginId");
                RuntimeLogin? login = String.IsNullOrWhiteSpace(loginId) ? null :
                    await _Logins.ReadAsync(ctx, loginId, req.Http.Token).ConfigureAwait(false);
                string? requested = QueryValueReader.Read(req.Query, "harborId");
                string? host = String.IsNullOrWhiteSpace(requested) ? null : requested.Trim();
                await _Logins.EnsureHarborVisibleAsync(ctx, host, req.Http.Token).ConfigureAwait(false);
                try
                {
                    return new { models = await CodexModelCatalog.ReadAsync(login, host, _Connections, req.Http.Token).ConfigureAwait(false) };
                }
                catch (Exception ex) when (ex is not ArgumentException)
                {
                    req.Http.Response.StatusCode = 503;
                    return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.ServiceUnavailable, "Codex model discovery failed. Check the execution host, Harbor version and Codex login.");
                }
            }), api => api.WithTag(Tag).WithSummary("Visible models and reasoning efforts for a Codex login")
                .WithParameter(OpenApiParameterMetadata.Query("harborId", "Execution host, omitted for local", false))
                .WithParameter(OpenApiParameterMetadata.Query("loginId", "Optional Codex runtime login", false))
                .WithSecurity("ApiKey"));

            app.Get("/api/v1/runtime-logins", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                RuntimeLoginEnumerateRequest query = new RuntimeLoginEnumerateRequest();
                query.ApplyLoginQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Logins.EnumerateAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => Paging(api.WithTag(Tag).WithSummary("List runtime logins")
                .WithDescription("One page of the vendor accounts Armada can run captains as, in the caller's tenant (a global administrator sees every tenant). Filters: runtime, harborId, admiralHostOnly, status (login status), name (contains), accountEmail (equals), active, sortBy (CreatedUtc, Name, LastVerifiedUtc, LoginExpiresUtc with unknown expiry last, or Usage: binding window percent used with unknown usage last) and order (the direction). includeUsage=true adds Usage to each row: FiveHourUsedPercent, FiveHourResetsUtc, WeeklyUsedPercent, WeeklyResetsUtc, RemainingPercent, Band, ObservedUtc, Stale, Status and SnapshotCount. Account emails follow RuntimeLogins.IdentityDisplay; API keys are never returned, only HasApiKey and ApiKeyPreview. Each row carries HostName (the Harbor name, or Admiral).")
                .WithParameter(OpenApiParameterMetadata.Query("runtime", "Only logins for this runtime", false))
                .WithParameter(OpenApiParameterMetadata.Query("harborId", "Only logins on this Harbor", false))
                .WithParameter(OpenApiParameterMetadata.Query("admiralHostOnly", "Only logins on the Admiral host (true or false)", false))
                .WithParameter(OpenApiParameterMetadata.Query("status", "Login status: Unverified, SignedIn, SignedOut, Expired, Unreachable, Error", false))
                .WithParameter(OpenApiParameterMetadata.Query("name", "Name contains, without regard to case", false))
                .WithParameter(OpenApiParameterMetadata.Query("accountEmail", "Account email equals, without regard to case", false))
                .WithParameter(OpenApiParameterMetadata.Query("active", "Only active (true) or inactive (false) logins", false))
                .WithParameter(OpenApiParameterMetadata.Query("sortBy", "CreatedUtc (default), Name, LastVerifiedUtc, LoginExpiresUtc or Usage; order sets the direction and unknown expiry or usage sorts last", false))
                .WithParameter(OpenApiParameterMetadata.Query("includeUsage", "true adds each login's compact usage summary (Usage)", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<RuntimeLogin>>("One page of logins"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithSecurity("ApiKey"));

            app.Post("/api/v1/runtime-logins/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                RuntimeLoginEnumerateRequest query = ReadBody<RuntimeLoginEnumerateRequest>(req) ?? new RuntimeLoginEnumerateRequest();
                query.ApplyLoginQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Logins.EnumerateAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => Paging(api.WithTag(Tag).WithSummary("Enumerate runtime logins")
                .WithDescription("Paginated, filtered enumeration of runtime logins. The body is the shared EnumerationQuery (PageNumber, PageSize 1 to 1000 default 10, Order, CreatedAfter, CreatedBefore, Status) plus Runtime, HarborId, AdmiralHostOnly, Name, AccountEmail, Active, SortBy (CreatedUtc, Name, LastVerifiedUtc, LoginExpiresUtc or Usage) and IncludeUsage (adds each row's compact usage summary, Usage). Querystring values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<RuntimeLoginEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<RuntimeLogin>>("One page of logins"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithSecurity("ApiKey"));

            app.Get("/api/v1/runtime-logins/summary", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                RuntimeLoginEnumerateRequest query = new RuntimeLoginEnumerateRequest();
                query.ApplyLoginQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Logins.SummaryAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => api.WithTag(Tag).WithSummary("Summarize runtime logins")
                .WithDescription("One small read for an at-a-glance view of every login in the caller's tenant (a global administrator sees every tenant) that matches the filters, instead of reading every row: Total, Active, SignedIn; ByStatus (count per login status), ByRuntime (count and SignedIn per harness) and ByHost (count and SignedIn per host, with HostName); AttentionCount and Attention (at most 25 logins that need an operator, most urgent first: SignedOut, Expired, Unreachable, Error, RenewalFailing, then Expiring within RuntimeLogins.ExpiryWarningDays, each with its Login summary and LoginExpiresUtc); and ClosestWeekly and ClosestFiveHour (the active login with the least allowance left in that window, with LeftPercent and ResetsUtc, or null when no active login reports the window). Filters are the list's (runtime, harborId, admiralHostOnly, status, name, accountEmail, active); paging and sort parameters are ignored. Account emails follow RuntimeLogins.IdentityDisplay; never a credential. More matching logins than the usage sort limit (default 10,000) is 400.")
                .WithParameter(OpenApiParameterMetadata.Query("runtime", "Only logins for this runtime", false))
                .WithParameter(OpenApiParameterMetadata.Query("harborId", "Only logins on this Harbor", false))
                .WithParameter(OpenApiParameterMetadata.Query("admiralHostOnly", "Only logins on the Admiral host (true or false)", false))
                .WithParameter(OpenApiParameterMetadata.Query("status", "Login status: Unverified, SignedIn, SignedOut, Expired, Unreachable, Error", false))
                .WithParameter(OpenApiParameterMetadata.Query("name", "Name contains, without regard to case", false))
                .WithParameter(OpenApiParameterMetadata.Query("accountEmail", "Account email equals, without regard to case", false))
                .WithParameter(OpenApiParameterMetadata.Query("active", "Only active (true) or inactive (false) logins", false))
                .WithResponse(200, OpenApiJson.For<RuntimeLoginOverview>("Summary"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithSecurity("ApiKey"));

            app.Post("/api/v1/runtime-logins", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                RuntimeLoginRequest body = ReadBody<RuntimeLoginRequest>(req) ?? throw new ArgumentException("A JSON body with at least Name is required.");
                RuntimeLogin created = await _Logins.CreateAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return created;
            }), api => Errors(api.WithTag(Tag).WithSummary("Create a runtime login")
                .WithDescription("Create a login for one harness on one host (the Admiral, or a Harbor in the caller's tenant). Mode HostDefault uses the CLI's default location, ConfigDirectory a directory of its own (a managed one under RuntimeLogins.ManagedRoot when ConfigDirectory is omitted), ApiKey a key sent once in the write-only apiKey field. The login starts Unverified; verify it after signing in. Names are unique per tenant, host and runtime (409).")
                .WithRequestBody(OpenApiJson.BodyFor<RuntimeLoginRequest>("Login configuration", true)))
                .WithResponse(201, OpenApiJson.For<RuntimeLogin>("Created login")));

            app.Get("/api/v1/runtime-logins/discover", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Logins.DiscoverAsync(ctx, QueryValueReader.Read(req.Query, "harborId"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(api.WithTag(Tag).WithSummary("Discover runtime logins on a host")
                .WithDescription("List login locations on the Admiral host (or the Harbor named by harborId) that Armada does not track yet, ready to adopt. Read-only: nothing is created or moved. 503 when this Admiral has no host-side login operations.")
                .WithParameter(OpenApiParameterMetadata.Query("harborId", "Harbor to inspect; omit for the Admiral host", false)))
                .WithResponse(200, OpenApiJson.For<RuntimeLoginDiscoveryResult>("Candidates")));

            app.Post("/api/v1/runtime-logins/adopt", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                RuntimeLoginAdoptRequest body = ReadBody<RuntimeLoginAdoptRequest>(req) ?? throw new ArgumentException("A JSON body with Name, Runtime, Mode and ConfigDirectory is required.");
                RuntimeLogin adopted = await _Logins.AdoptAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return adopted;
            }), api => Errors(api.WithTag(Tag).WithSummary("Adopt a discovered runtime login")
                .WithDescription("Track a login found by discover and verify it. The source directory is used in place, never moved.")
                .WithRequestBody(OpenApiJson.BodyFor<RuntimeLoginAdoptRequest>("Candidate to adopt", true)))
                .WithResponse(201, OpenApiJson.For<RuntimeLogin>("Adopted login")));

            app.Get("/api/v1/runtime-logins/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Logins.ReadAsync(ctx, req.Parameters["id"], req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(Tag).WithSummary("Get a runtime login")
                .WithDescription("One login: host, mode, directory, observed account (email per RuntimeLogins.IdentityDisplay, organization, plan), status, expiry and renewal state. Never a credential.")))
                .WithResponse(200, OpenApiJson.For<RuntimeLogin>("Login")));

            app.Put("/api/v1/runtime-logins/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                RuntimeLoginRequest body = ReadBody<RuntimeLoginRequest>(req) ?? throw new ArgumentException("A JSON body is required.");
                return await _Logins.UpdateAsync(ctx, req.Parameters["id"], body, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(Id(api.WithTag(Tag).WithSummary("Update a runtime login")
                .WithDescription("Change a login's name, host, runtime, mode, directory, concurrency cap, notes or active flag. Omitted fields keep their values; an empty string clears ConfigDirectory, HarborId and Notes, and MaxConcurrentMissions 0 clears the cap. Changing the mode or directory resets the status to Unverified. Changing the runtime or host while captains are bound is 400 (RuntimeLoginMismatch); changes that need the login idle are 409 (RuntimeLoginBusy) while missions run.")
                .WithRequestBody(OpenApiJson.BodyFor<RuntimeLoginRequest>("Changes", true))))
                .WithResponse(200, OpenApiJson.For<RuntimeLogin>("Updated login")));

            app.Delete("/api/v1/runtime-logins/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                RuntimeLoginDeleteOptions options = ReadBody<RuntimeLoginDeleteOptions>(req) ?? new RuntimeLoginDeleteOptions();
                string? replacement = QueryValueReader.Read(req.Query, "replacementLoginId");
                if (!String.IsNullOrWhiteSpace(replacement)) options.ReplacementLoginId = replacement;
                string? unbind = QueryValueReader.Read(req.Query, "unbind");
                if (!String.IsNullOrWhiteSpace(unbind)) options.Unbind = Boolean.TryParse(unbind, out bool parsed) ? parsed : throw new ArgumentException("unbind must be true or false.");
                return await _Logins.DeleteAsync(ctx, req.Parameters["id"], options, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(Id(api.WithTag(Tag).WithSummary("Delete a runtime login")
                .WithDescription("Delete a login. When captains are bound, pass replacementLoginId (same runtime and host) to move them, or unbind=true to return them to the host default login; with neither the delete is 409 (RuntimeLoginInUse, Data.CaptainIds). Options come from the querystring or a JSON body.")
                .WithParameter(OpenApiParameterMetadata.Query("replacementLoginId", "Login that takes over the bound captains", false))
                .WithParameter(OpenApiParameterMetadata.Query("unbind", "true to unbind the bound captains", false))
                .WithRequestBody(OpenApiJson.BodyFor<RuntimeLoginDeleteOptions>("Replacement or unbind", false))))
                .WithResponse(200, OpenApiJson.For<RuntimeLoginDeleteResult>("Delete outcome")));

            app.Post("/api/v1/runtime-logins/{id}/verify", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Logins.VerifyAsync(ctx, req.Parameters["id"], req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(Tag).WithSummary("Verify a runtime login")
                .WithDescription("Probe the login on its host now and record the observed status, account and expiry. 503 when this Admiral has no host-side login operations.")))
                .WithResponse(200, OpenApiJson.For<RuntimeLogin>("Login with its observed status")));

            app.Get("/api/v1/runtime-logins/{id}/sign-in", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Logins.GetSignInAsync(ctx, req.Parameters["id"], req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(Tag).WithSummary("Get sign-in commands for a runtime login")
                .WithDescription("The exact command to sign this login in on its host, per shell (POSIX and PowerShell), with notes. Armada never runs it; the operator does, then verifies. 503 when this Admiral has no host-side login operations.")))
                .WithResponse(200, OpenApiJson.For<RuntimeLoginSignIn>("Sign-in guidance")));

            app.Post("/api/v1/runtime-logins/{id}/open-terminal", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Logins.OpenTerminalAsync(ctx, req.Parameters["id"], req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(Tag).WithSummary("Open a sign-in terminal for a runtime login")
                .WithDescription("Open a terminal on the login's host desktop that runs its sign-in command (creating the login's directory owner-only when missing); the operator finishes the sign-in there, then verifies. Only when the sign-in guidance reports CanOpenTerminal: the login's Harbor advertises the runtime-login-terminal capability, or, for an Admiral-host login, RuntimeLogins.AdmiralOpensSignInTerminal is true and the Admiral runs in a desktop session. 200 with Opened false and Message when the host tried and no terminal started (Command is the command to run by hand); 409 (Data.Code RuntimeLoginUnsupportedOnHost) when the host cannot open terminals; 400 for an API-key login, which needs no sign-in; 409 when its Harbor is not connected; 503 when this Admiral has no host-side login operations.")))
                .WithResponse(200, OpenApiJson.For<RuntimeLoginTerminalResult>("Terminal outcome")));

            app.Get("/api/v1/runtime-logins/{id}/usage", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Logins.UsageAsync(ctx, req.Parameters["id"], req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(Tag).WithSummary("Get usage for a runtime login")
                .WithDescription("Latest usage snapshot for each account the login's bound captains report (five-hour, weekly and model windows, band, freshness). Empty when nothing was captured yet.")))
                .WithResponse(200, OpenApiJson.For<RuntimeLoginUsage>("Usage")));

            app.Get("/api/v1/runtime-logins/{id}/captains", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Logins.CaptainsAsync(ctx, req.Parameters["id"], Number(req, "pageNumber", 1), Number(req, "pageSize", 25), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Paging(Id(api.WithTag(Tag).WithSummary("List captains bound to a runtime login")
                .WithDescription("One page of the captains that run as this login, ordered by name (pageSize 1 to 1000, default 25). Regular users see only their own captains."))))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Captain>>("One page of captains")));

            app.Post("/api/v1/runtime-logins/{id}/captains/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                EnumerationQuery query = ReadBody<EnumerationQuery>(req) ?? new EnumerationQuery { PageSize = 25 };
                query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                return await _Logins.CaptainsAsync(ctx, req.Parameters["id"], query.PageNumber, query.PageSize, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(Paging(Id(api.WithTag(Tag).WithSummary("Enumerate captains bound to a runtime login")
                .WithDescription("The POST form of the captains route: one page of the captains that run as this login, ordered by name. The body is the shared EnumerationQuery (PageNumber, PageSize 1 to 1000); querystring values override it.")
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false)))))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Captain>>("One page of captains")));

            app.Post("/api/v1/runtime-logins/{id}/import", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                RuntimeLoginImportRequest body = ReadBody<RuntimeLoginImportRequest>(req) ?? new RuntimeLoginImportRequest();
                return await _Logins.ImportAsync(ctx, req.Parameters["id"], body, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(Id(api.WithTag(Tag).WithSummary("Import a credential into a runtime login")
                .WithDescription("Copy the host's current login (Source CurrentLogin) or a credential file on the host (Source CredentialFile with Path) into this login's directory, never moving or editing the source, then verify. 409 (RuntimeLoginBusy) while missions run on the login.")
                .WithRequestBody(OpenApiJson.BodyFor<RuntimeLoginImportRequest>("Import source", false))))
                .WithResponse(200, OpenApiJson.For<RuntimeLogin>("Login with its observed status")));

            app.Put("/api/v1/runtime-logins/{id}/api-key", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                RuntimeLoginApiKeyRequest body = ReadBody<RuntimeLoginApiKeyRequest>(req) ?? throw new ArgumentException("A JSON body with apiKey is required.");
                return await _Logins.SetApiKeyAsync(ctx, req.Parameters["id"], body.ApiKey, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(Id(api.WithTag(Tag).WithSummary("Set a runtime login's API key")
                .WithDescription("Write-only. Send the key once in apiKey; it is written on the login's host with owner-only access and never stored by the Admiral, returned, logged or kept in request history. The response carries only HasApiKey and the four-character preview. The login's mode must be ApiKey; 409 (RuntimeLoginBusy) while missions run on it; 503 when no host can store the key.")
                .WithRequestBody(OpenApiJson.BodyFor<RuntimeLoginApiKeyRequest>("The new key", true))))
                .WithResponse(200, OpenApiJson.For<RuntimeLoginApiKeyResult>("Preview of the stored key")));

            app.Post("/api/v1/runtime-logins/{id}/drain", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Logins.DrainAsync(ctx, req.Parameters["id"], req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(Tag).WithSummary("Drain a runtime login")
                .WithDescription("Stop new missions on this login (it becomes inactive; admission holds new missions whose captains are all on it with the blocker LoginInactive) and report the missions still running: RunningMissionIds (at most 1000), RunningMissionCount (the full count), Idle, Changed (false when it was already inactive), HoldReasonCode and CheckedUtc. Idempotent: poll it until Idle is true, then sign-in, import, key rotation and delete can proceed. Reactivate with PUT and Active true, which wakes dispatch.")))
                .WithResponse(200, OpenApiJson.For<RuntimeLoginDrainResult>("Drain state")));

            app.Post("/api/v1/captain-selection/preview", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                if (_Selections == null) throw new RuntimeLoginOperationsUnavailableException("captain selection preview");
                CaptainTargetPreviewRequest body = ReadBody<CaptainTargetPreviewRequest>(req) ?? new CaptainTargetPreviewRequest();
                return await _Selections.PreviewTargetAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag("Captain selection").WithSummary("Preview captain selection for a target")
                .WithDescription("Who would run work for a captain target (a captain, any captain on a login, or any captain of a runtime with an optional model and strategy) and an optional persona, vessel and tier, right now, and the runner-up, without a mission. Same routing, eligibility and usage ranking as admission; never writes, reserves or launches. Tenant and user come from the caller (a global administrator may name TenantId). An invalid target is 400.")
                .WithRequestBody(OpenApiJson.BodyFor<CaptainTargetPreviewRequest>("Target, persona and scope", false)))
                .WithResponse(200, OpenApiJson.For<CaptainSelectionPreview>("Preview")));

            app.Post("/api/v1/captain-selection/persona-priorities/preview", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                if (_Selections == null) throw new RuntimeLoginOperationsUnavailableException("persona priority preview");
                PersonaPriorityPreviewRequest body = ReadBody<PersonaPriorityPreviewRequest>(req) ?? new PersonaPriorityPreviewRequest();
                return await _Selections.PreviewPersonaPrioritiesAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag("Captain selection").WithSummary("Preview persona captain priorities")
                .WithDescription("\"Matches now\" for a persona's captain priorities (1.6.0): for each row of the persona's saved CaptainPriorities, or of an unsaved CaptainPriorities list sent while editing (with optional PriorityAvailability and PriorityExhaustion), MatchCount (captains in the caller's scope whose fields all match), EligibleCount (those passing the router's eligibility rules now: active, not quarantined, login signed in and active, envelope, tier and persona fences, priority policy) and FreeCount (eligible with a free slot within runtime, endpoint and login capacity), with Considered, ReasonCode and the SelectedIndex dispatch would draw from. Same rules as admission; never writes, reserves or launches. Tenant and user come from the caller (a global administrator may name TenantId). Invalid matchers are 400.")
                .WithRequestBody(OpenApiJson.BodyFor<PersonaPriorityPreviewRequest>("Persona, optional unsaved priorities and scope", false)))
                .WithResponse(200, OpenApiJson.For<PersonaPriorityPreview>("Per-row match counts")));
        }

        #endregion

        #region Private-Methods

        private async Task<object> HandleAsync(ApiRequest req, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz, Func<AuthContext, Task<object>> body)
        {
            AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
            if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
            {
                req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                return new ApiErrorResponse
                {
                    Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                    Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
                };
            }

            try
            {
                return await body(ctx).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                object? mapped = MapError(req, ex);
                if (mapped == null) throw;
                return mapped;
            }
        }

        /// <summary>
        /// Translate a runtime login exception to its status and body, or null for an unexpected exception.
        /// </summary>
        internal static object? MapError(ApiRequest req, Exception ex)
        {
            switch (ex)
            {
                case JsonException json:
                    JsonValueError described = JsonValueErrorTranslator.Describe(json);
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = described.Field != null ? described.Message : "Request body must be valid JSON.", Data = described };
                case RuntimeLoginOperationsUnavailableException unavailable:
                    req.Http.Response.StatusCode = 503;
                    return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.ServiceUnavailable, unavailable.Message) { Data = new RuntimeLoginErrorDetail { Code = RuntimeLoginOperationsUnavailableException.ErrorCode } };
                case RuntimeLoginUnavailableException hostDown:
                    req.Http.Response.StatusCode = 503;
                    return new ApiStatusErrorResponse(ApiStatusErrorCodeEnum.ServiceUnavailable, hostDown.Message) { Data = new RuntimeLoginErrorDetail { Code = "RuntimeLoginUnavailable", LoginId = hostDown.LoginId } };
                case DuplicateEntityException duplicate:
                    return RouteErrorMapper.Conflict(req, duplicate);
                case RuntimeLoginInUseException inUse:
                    req.Http.Response.StatusCode = 409;
                    return new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = inUse.Message, Data = new RuntimeLoginErrorDetail { Code = RuntimeLoginInUseException.ErrorCode, LoginId = inUse.LoginId, CaptainIds = inUse.CaptainIds.Take(CollectionLimits.MaxLinkedIds).ToList() } };
                case RuntimeLoginBusyException busy:
                    req.Http.Response.StatusCode = 409;
                    return new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = busy.Message, Data = new RuntimeLoginErrorDetail { Code = "RuntimeLoginBusy", LoginId = busy.LoginId, RunningMissionIds = busy.RunningMissionIds.Take(CollectionLimits.MaxLinkedIds).ToList() } };
                case RuntimeLoginMismatchException mismatch:
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = mismatch.Message, Data = mismatch.ToErrorDetail() };
                case RuntimeLoginConflictException conflict:
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = conflict.Message, Data = new RuntimeLoginErrorDetail { Code = "RuntimeLoginConflict" } };
                case CollectionLimitExceededException limit:
                    return RouteErrorMapper.LimitExceeded(req, limit);
                case NotSupportedException unsupported:
                    req.Http.Response.StatusCode = 409;
                    return new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = unsupported.Message, Data = new RuntimeLoginErrorDetail { Code = UnsupportedOnHostCode } };
                case KeyNotFoundException:
                case ArgumentException:
                case UnauthorizedAccessException:
                case InvalidOperationException:
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                default:
                    return null;
            }
        }

        private T? ReadBody<T>(ApiRequest req) where T : class
        {
            string? text = req.Http.Request.DataAsString;
            if (String.IsNullOrWhiteSpace(text)) return null;
            return JsonSerializer.Deserialize<T>(text, _JsonOptions);
        }

        private static int Number(ApiRequest req, string name, int fallback)
        {
            string? text = QueryValueReader.Read(req.Query, name);
            if (String.IsNullOrEmpty(text)) return fallback;
            return Int32.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int value) ? value : throw new ArgumentException("Invalid " + name + ".");
        }

        private static OpenApiRouteMetadata Id(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Runtime login ID (rlg_ prefix)"));
        }

        private static OpenApiRouteMetadata Paging(OpenApiRouteMetadata api)
        {
            return api
                .WithParameter(OpenApiParameterMetadata.Query("pageNumber", "One-based page number (default 1)", false))
                .WithParameter(OpenApiParameterMetadata.Query("pageSize", "Page size 1 to 1000", false));
        }

        private static OpenApiRouteMetadata Errors(OpenApiRouteMetadata api)
        {
            return api
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithResponse(403, OpenApiResponseMetadata.Forbidden())
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Conflicts with the current state"))
                .WithResponse(503, OpenApiJson.For<ApiStatusErrorResponse>("Host-side login operations unavailable"))
                .WithSecurity("ApiKey");
        }

        #endregion
    }
}
