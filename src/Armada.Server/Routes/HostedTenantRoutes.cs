namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// Tenant routes for the hosted platform (2.0.0): state, entitlements, usage, exports, and the sysadmin password
    /// check that lets Armada.Onboarding sign in the owner of a suspended tenant. Tenant creation with an owner and the
    /// purge are on the existing tenant routes.
    /// </summary>
    public class HostedTenantRoutes
    {
        #region Private-Members

        private readonly Armada.Core.Database.DatabaseDriver _Database;
        private readonly TenantProvisioningService _Provisioning;
        private readonly TenantExportService _Exports;
        private readonly LoginRateLimiter? _RateLimiter;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="provisioning">Provisioning service.</param>
        /// <param name="exports">Export service.</param>
        /// <param name="rateLimiter">Login rate limiter, also applied to the password check; null disables it.</param>
        /// <param name="jsonOptions">JSON options.</param>
        /// <exception cref="ArgumentNullException">A required argument is null.</exception>
        public HostedTenantRoutes(Armada.Core.Database.DatabaseDriver database, TenantProvisioningService provisioning, TenantExportService exports, LoginRateLimiter? rateLimiter, JsonSerializerOptions jsonOptions)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Provisioning = provisioning ?? throw new ArgumentNullException(nameof(provisioning));
            _Exports = exports ?? throw new ArgumentNullException(nameof(exports));
            _RateLimiter = rateLimiter;
            _JsonOptions = jsonOptions ?? throw new ArgumentNullException(nameof(jsonOptions));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the routes.
        /// </summary>
        /// <param name="app">Webserver.</param>
        /// <param name="authenticate">Authentication middleware.</param>
        /// <param name="authz">Authorization service.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            if (app == null) throw new ArgumentNullException(nameof(app));
            if (authenticate == null) throw new ArgumentNullException(nameof(authenticate));
            if (authz == null) throw new ArgumentNullException(nameof(authz));

            app.Put("/api/v1/tenants/{id}/state", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                TenantStateRequest? body = Deserialize<TenantStateRequest>(req);
                if (body == null) return BadRequest(req, "Invalid request body");
                try
                {
                    TenantMetadata? tenant = await _Provisioning.SetStateAsync(req.Parameters["id"], body).ConfigureAwait(false);
                    if (tenant == null) return NotFound(req);
                    return (object)tenant;
                }
                catch (UnauthorizedAccessException ex)
                {
                    req.Http.Response.StatusCode = 403;
                    return new ApiErrorResponse { Error = ApiResultEnum.Forbidden, Message = ex.Message };
                }
                catch (ArgumentException ex)
                {
                    return BadRequest(req, ex.Message);
                }
            },
            api => api
                .WithTag("Tenants")
                .WithSummary("Set tenant state (admin only)")
                .WithDescription("Sets a tenant's lifecycle state: Active, Suspended (sign-in, tokens, dispatch and Harbor links refused; data kept) or PendingDeletion (as Suspended, purged after DeletionScheduledUtc, which is required and in the future). A protected tenant cannot leave Active. Records a tenant.state_changed event.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Tenant ID (ten_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<TenantStateRequest>("State, reason and deletion time", true))
                .WithResponse(200, OpenApiJson.For<TenantMetadata>("Updated tenant"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Protected tenant"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/tenants/{id}/entitlements", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = DenyUnlessTenantAdminOf(req, ctx, authz, req.Parameters["id"]);
                if (denied != null) return denied;
                string id = req.Parameters["id"];
                if (!await _Database.Tenants.ExistsAsync(id).ConfigureAwait(false)) return NotFound(req);
                TenantEntitlements? entitlements = await _Database.Tenants.ReadEntitlementsAsync(id).ConfigureAwait(false);
                return (object)(entitlements ?? new TenantEntitlements(id));
            },
            api => api
                .WithTag("Tenants")
                .WithSummary("Get tenant entitlements")
                .WithDescription("The tenant's limits. A null limit is unlimited; a tenant with no stored entitlements returns every limit null. Global admins, or tenant admins of the tenant.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Tenant ID (ten_ prefix)"))
                .WithResponse(200, OpenApiJson.For<TenantEntitlements>("Entitlements"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Put("/api/v1/tenants/{id}/entitlements", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                string id = req.Parameters["id"];
                if (!await _Database.Tenants.ExistsAsync(id).ConfigureAwait(false)) return NotFound(req);
                TenantEntitlements? body;
                try
                {
                    body = Deserialize<TenantEntitlements>(req);
                }
                catch (ArgumentException ex)
                {
                    return BadRequest(req, ex.Message);
                }
                if (body == null) return BadRequest(req, "Invalid request body");
                body.TenantId = id;
                TenantEntitlements saved = await _Database.Tenants.UpsertEntitlementsAsync(body).ConfigureAwait(false);
                return (object)saved;
            },
            api => api
                .WithTag("Tenants")
                .WithSummary("Replace tenant entitlements (admin only)")
                .WithDescription("Replaces the tenant's limits; an omitted limit becomes null (unlimited). Creating a user, captain, vessel, employee or executive, or registering a Harbor, over a limit answers 409 with Data.Code TenantLimitExceeded; missions over MaxConcurrentMissions wait in Pending.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Tenant ID (ten_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<TenantEntitlements>("Limits", true))
                .WithResponse(200, OpenApiJson.For<TenantEntitlements>("Saved entitlements"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/tenants/{id}/usage", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                string id = req.Parameters["id"];
                ApiErrorResponse? denied = DenyUnlessTenantAdminOf(req, ctx, authz, id);
                if (denied != null) return denied;
                if (!await _Database.Tenants.ExistsAsync(id).ConfigureAwait(false)) return NotFound(req);
                try
                {
                    DateTime? from = ParseUtc(QueryValueReader.Read(req.Query, "fromUtc"));
                    DateTime? to = ParseUtc(QueryValueReader.Read(req.Query, "toUtc"));
                    return (object)await _Provisioning.GetUsageAsync(id, from, to).ConfigureAwait(false);
                }
                catch (ArgumentException ex)
                {
                    return BadRequest(req, ex.Message);
                }
            },
            api => api
                .WithTag("Tenants")
                .WithSummary("Get tenant usage")
                .WithDescription("What the tenant has now (users, captains, Harbors, vessels, fleets, employees, executives) and used in [fromUtc, toUtc) (missions, voyages, input and output tokens). The range defaults to the last 30 days. Global admins, or tenant admins of the tenant.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Tenant ID (ten_ prefix)"))
                .WithParameter(OpenApiParameterMetadata.Query("fromUtc", "Range start (ISO 8601)", false))
                .WithParameter(OpenApiParameterMetadata.Query("toUtc", "Range end, exclusive (ISO 8601)", false))
                .WithResponse(200, OpenApiJson.For<TenantUsageSummary>("Usage"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/tenants/{id}/exports", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                string id = req.Parameters["id"];
                ApiErrorResponse? denied = DenyUnlessTenantAdminOf(req, ctx, authz, id);
                if (denied != null) return denied;
                if (!await _Database.Tenants.ExistsAsync(id).ConfigureAwait(false)) return NotFound(req);
                TenantExport export = await _Exports.StartAsync(id, ctx.UserId).ConfigureAwait(false);
                req.Http.Response.StatusCode = 202;
                return (object)export;
            },
            api => api
                .WithTag("Tenants")
                .WithSummary("Start a tenant data export")
                .WithDescription("Starts writing the tenant's data to a zip (users without password hashes, credentials without tokens, fleets, vessels, captains, Harbors, voyages, missions, events, employees, pipelines, entitlements, and manifest.json). Returns 202 with the export; one runs per tenant at a time. Kept 7 days after it completes. Global admins, or tenant admins of the tenant.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Tenant ID (ten_ prefix)"))
                .WithResponse(202, OpenApiJson.For<TenantExport>("The export"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/tenants/{id}/exports", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                string id = req.Parameters["id"];
                ApiErrorResponse? denied = DenyUnlessTenantAdminOf(req, ctx, authz, id);
                if (denied != null) return denied;
                EnumerationQuery query = EnumerationRequestReader.Read(req, _JsonOptions);
                List<TenantExport> exports = await _Exports.ListAsync(id).ConfigureAwait(false);
                query.BindTo(id);
                return (object)EnumerationResult<TenantExport>.Page(query, exports);
            },
            api => api
                .WithTag("Tenants")
                .WithSummary("List tenant data exports")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Tenant ID (ten_ prefix)"))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<TenantExport>>("One page of exports, newest first")));

            app.Post("/api/v1/tenants/{id}/exports/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                string id = req.Parameters["id"];
                ApiErrorResponse? denied = DenyUnlessTenantAdminOf(req, ctx, authz, id);
                if (denied != null) return denied;
                EnumerationQuery query = EnumerationRequestReader.Read(req, _JsonOptions);
                List<TenantExport> exports = await _Exports.ListAsync(id).ConfigureAwait(false);
                query.BindTo(id);
                return (object)EnumerationResult<TenantExport>.Page(query, exports);
            },
            api => api
                .WithTag("Tenants")
                .WithSummary("Enumerate tenant data exports")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Tenant ID (ten_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging"))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<TenantExport>>("One page of exports, newest first")));

            app.Get("/api/v1/tenants/{id}/exports/{exportId}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                string id = req.Parameters["id"];
                ApiErrorResponse? denied = DenyUnlessTenantAdminOf(req, ctx, authz, id);
                if (denied != null) return denied;
                TenantExport? export = await _Exports.ReadAsync(id, req.Parameters["exportId"]).ConfigureAwait(false);
                if (export == null) return NotFound(req);
                return (object)export;
            },
            api => api
                .WithTag("Tenants")
                .WithSummary("Get a tenant data export")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Tenant ID (ten_ prefix)"))
                .WithParameter(OpenApiParameterMetadata.Path("exportId", "Export ID (tex_ prefix)"))
                .WithResponse(200, OpenApiJson.For<TenantExport>("The export"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/tenants/{id}/exports/{exportId}/download", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                string id = req.Parameters["id"];
                ApiErrorResponse? denied = DenyUnlessTenantAdminOf(req, ctx, authz, id);
                if (denied != null) return denied;
                string exportId = req.Parameters["exportId"];
                string? path = await _Exports.GetArchivePathAsync(id, exportId).ConfigureAwait(false);
                if (path == null) return NotFound(req);
                FileInfo info = new FileInfo(path);
                req.Http.Response.ContentType = "application/zip";
                req.Http.Response.Headers.Add("Content-Disposition", "attachment; filename=\"armada-export-" + exportId + ".zip\"");
                using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    await req.Http.Response.Send(info.Length, stream).ConfigureAwait(false);
                }
                return null;
            },
            api => api
                .WithTag("Tenants")
                .WithSummary("Download a tenant data export")
                .WithDescription("The zip of a completed export that has not expired.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Tenant ID (ten_ prefix)"))
                .WithParameter(OpenApiParameterMetadata.Path("exportId", "Export ID (tex_ prefix)"))
                .WithResponse(200, OpenApiResponseMetadata.Binary("Zip archive", "application/zip"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/users/verify-password", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                PasswordVerifyRequest? body = Deserialize<PasswordVerifyRequest>(req);
                if (body == null || String.IsNullOrEmpty(body.TenantId) || String.IsNullOrEmpty(body.Email) || String.IsNullOrEmpty(body.Password))
                    return BadRequest(req, "TenantId, Email and Password are required");
                string? address = AuthRoutes.ClientAddress(req.Http);
                if (_RateLimiter != null)
                {
                    TimeSpan? retryAfter = _RateLimiter.CheckPasswordLogin(body.TenantId, body.Email, address);
                    if (retryAfter != null) return (object)AuthRoutes.TooManyAttempts(req.Http, retryAfter.Value);
                }
                PasswordVerifyResult result = await _Provisioning.VerifyPasswordAsync(body).ConfigureAwait(false);
                if (result.Valid) _RateLimiter?.RecordPasswordSuccess(body.TenantId, body.Email);
                else _RateLimiter?.RecordPasswordFailure(body.TenantId, body.Email, address);
                return (object)result;
            },
            api => api
                .WithTag("Users")
                .WithSummary("Check a user's password (admin only)")
                .WithDescription("Checks a password whatever the tenant's state, for Armada.Onboarding to sign in the owner of a suspended tenant. Returns Valid false (200) for an unknown or inactive user or a wrong password. Rate-limited like sign-in.")
                .WithRequestBody(OpenApiJson.BodyFor<PasswordVerifyRequest>("Tenant, email and password", true))
                .WithResponse(200, OpenApiJson.For<PasswordVerifyResult>("Result"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest()));
        }

        #endregion

        #region Private-Methods

        private static ApiErrorResponse? Deny(ApiRequest req, AuthContext ctx, IAuthorizationService authz)
        {
            if (authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery)) return null;
            req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
            return new ApiErrorResponse
            {
                Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
            };
        }

        private static ApiErrorResponse? DenyUnlessTenantAdminOf(ApiRequest req, AuthContext ctx, IAuthorizationService authz, string tenantId)
        {
            ApiErrorResponse? denied = Deny(req, ctx, authz);
            if (denied != null) return denied;
            if (ctx.IsAdmin) return null;
            if (ctx.IsTenantAdmin && String.Equals(ctx.TenantId, tenantId, StringComparison.Ordinal)) return null;
            req.Http.Response.StatusCode = 403;
            return new ApiErrorResponse { Error = ApiResultEnum.Forbidden, Message = "You do not have permission to perform this action" };
        }

        private T? Deserialize<T>(ApiRequest req) where T : class
        {
            string body = req.Http.Request.DataAsString;
            if (String.IsNullOrWhiteSpace(body)) return null;
            return JsonSerializer.Deserialize<T>(body, _JsonOptions);
        }

        private static ApiErrorResponse BadRequest(ApiRequest req, string message)
        {
            req.Http.Response.StatusCode = 400;
            return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = message };
        }

        private static ApiErrorResponse NotFound(ApiRequest req)
        {
            req.Http.Response.StatusCode = 404;
            return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Tenant not found. Check the id: a record you may not see gives the same answer." };
        }

        private static DateTime? ParseUtc(string? value)
        {
            if (String.IsNullOrWhiteSpace(value)) return null;
            if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out DateTime parsed)) return parsed;
            throw new ArgumentException("'" + value + "' is not an ISO 8601 time.");
        }

        #endregion
    }
}
