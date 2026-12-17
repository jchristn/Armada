namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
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
    using Armada.Server.Responses;

    /// <summary>
    /// REST API routes for tenant management.
    /// </summary>
    public class TenantRoutes
    {
        private readonly DatabaseDriver _database;
        private readonly JsonSerializerOptions _jsonOptions;

        /// <summary>
        /// Black box lifecycle hooks (retention cascades and expiry recomputes after deletes and updates), or null.
        /// </summary>
        public Armada.Core.BlackBox.IBlackBoxLifecycleHooks? BlackBoxHooks { get; set; } = null;

        /// <summary>
        /// Server settings (2.0.0): UniqueEmailAcrossTenants. Null behaves as the defaults.
        /// </summary>
        public Armada.Core.Settings.ArmadaSettings? Settings { get; set; } = null;

        /// <summary>
        /// Provisioning service for tenant creation with an owner (2.0.0).
        /// </summary>
        public TenantProvisioningService? Provisioning { get; set; } = null;

        /// <summary>
        /// Purge service for DELETE ?purge=true (2.0.0) and the entity cascade.
        /// </summary>
        public TenantPurgeService? Purge { get; set; } = null;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="jsonOptions">JSON serializer options.</param>
        public TenantRoutes(DatabaseDriver database, JsonSerializerOptions jsonOptions)
        {
            _database = database;
            _jsonOptions = jsonOptions;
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
            // Tenant CRUD
            app.Get("/api/v1/tenants", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                EnumerationQuery query = new EnumerationQuery();
                query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                EnumerationResult<TenantMetadata> result = await _database.Tenants.EnumerateAsync(query).ConfigureAwait(false);
                // ten_system is excluded at the SQL level (WHERE id != 'ten_system') in all backends
                return (object)result;
            },
            api => api.WithTag("Tenants").WithSummary("List tenants (admin only)").WithResponse(200, OpenApiJson.For<EnumerationResult<TenantMetadata>>("One page")));

            app.Post("/api/v1/tenants/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                EnumerationQuery query = EnumerationRequestReader.Read(req, _jsonOptions);
                EnumerationResult<TenantMetadata> result = await _database.Tenants.EnumerateAsync(query).ConfigureAwait(false);
                // ten_system is excluded at the SQL level (WHERE id != 'ten_system') in all backends
                return (object)result;
            },
            api => api.WithTag("Tenants").WithSummary("Enumerate tenants (admin only)").WithDescription("One page of tenants (the system tenant excluded). Paging comes from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken).").WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false)).WithResponse(200, OpenApiJson.For<EnumerationResult<TenantMetadata>>("One page")));

            app.Post("/api/v1/tenants", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string body = req.Http.Request.DataAsString;
                TenantMetadata? tenant = JsonSerializer.Deserialize<TenantMetadata>(body, _jsonOptions);
                if (tenant == null) { req.Http.Response.StatusCode = 400; return (object)new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Invalid request body" }; }

                // The seeded tenant admin never gets the well-known default password: the creator supplies one, or the
                // server generates a random one and returns it once in this response.
                TenantCreateRequest? createRequest = JsonSerializer.Deserialize<TenantCreateRequest>(body, _jsonOptions);
                if (createRequest?.Owner != null)
                    return await CreateWithOwnerAsync(req, tenant, createRequest, body).ConfigureAwait(false);
                string? suppliedPassword = createRequest?.AdminPassword;
                if (!String.IsNullOrEmpty(suppliedPassword)
                    && (suppliedPassword.Length < PasswordChangeRequest.MinimumLength || String.Equals(suppliedPassword, ArmadaConstants.DefaultUserPassword, StringComparison.Ordinal)))
                {
                    req.Http.Response.StatusCode = 400;
                    return (object)new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "AdminPassword must be at least " + PasswordChangeRequest.MinimumLength + " characters and must not be the default password" };
                }

                bool generated = String.IsNullOrEmpty(suppliedPassword);
                string adminPassword = generated ? GenerateTenantAdminPassword() : suppliedPassword!;

                tenant.IsProtected = false;
                tenant = await _database.Tenants.CreateAsync(tenant).ConfigureAwait(false);
                if (Provisioning != null) await Provisioning.SeedEmployeesAsync(tenant.Id).ConfigureAwait(false);
                bool seeded = await SeedDefaultTenantAdminAsync(tenant, adminPassword).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                TenantCreateResult result = TenantCreateResult.From(tenant);
                if (seeded)
                {
                    result.AdminEmail = ArmadaConstants.DefaultUserEmail;
                    result.AdminPassword = generated ? adminPassword : null;
                }
                return (object)result;
            },
            api => api
                .WithTag("Tenants")
                .WithSummary("Create tenant (admin only)")
                .WithDescription("Creates a tenant and seeds its tenant admin admin@armada. Pass AdminPassword to set that account's password; otherwise a random password is generated and returned once as AdminPassword in the response. With Owner (2.0.0: Email, FirstName, LastName, Password) the owner is created as tenant admin instead of admin@armada, with CreateCredential also the owner's first credential (bearer token returned once in Credential); tenant, owner and credential are created as one unit. An Idempotency-Key header (1 to 128 characters) makes a repeat within 24 hours return the first 201 response and create nothing; the same key with a different body is 409. 409 when the owner's email is taken.")
                .WithRequestBody(OpenApiJson.BodyFor<TenantCreateRequest>("Tenant data, with how to make its first administrator", true))
                .WithParameter(OpenApiParameterMetadata.Header("Idempotency-Key", "Optional idempotency key, 1 to 128 characters", false))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Owner email taken, or Idempotency-Key reused with a different request"))
                .WithResponse(201, OpenApiJson.For<TenantCreateResult>("Created tenant with the seeded admin's sign-in"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest()));

            app.Get("/api/v1/tenants/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                if (!ctx.IsAdmin && ctx.TenantId != id) { req.Http.Response.StatusCode = 404; return (object)new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Not found" }; }
                TenantMetadata? tenant = await _database.Tenants.ReadAsync(id).ConfigureAwait(false);
                if (tenant == null) { req.Http.Response.StatusCode = 404; return (object)new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Not found" }; }
                return (object)tenant;
            },
            api => api.WithResponse(200, OpenApiJson.For<TenantMetadata>("The tenant")).WithParameter(OpenApiParameterMetadata.Path("id", "Tenant ID (ten_ prefix)")).WithTag("Tenants").WithSummary("Get tenant by ID").WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Put("/api/v1/tenants/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string body = req.Http.Request.DataAsString;
                TenantMetadata? tenant = JsonSerializer.Deserialize<TenantMetadata>(body, _jsonOptions);
                if (tenant == null) { req.Http.Response.StatusCode = 400; return (object)new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Invalid request body" }; }
                TenantMetadata? existing = await _database.Tenants.ReadAsync(req.Parameters["id"]).ConfigureAwait(false);
                if (existing == null) { req.Http.Response.StatusCode = 404; return (object)new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Not found" }; }
                tenant.Id = req.Parameters["id"];
                tenant.CreatedUtc = existing.CreatedUtc;
                tenant.IsProtected = existing.IsProtected;
                tenant = await _database.Tenants.UpdateAsync(tenant).ConfigureAwait(false);
                return (object)tenant;
            },
            api => api.WithResponse(200, OpenApiJson.For<TenantMetadata>("The tenant after the change")).WithRequestBody(OpenApiJson.BodyFor<TenantMetadata>("Tenant data", true)).WithParameter(OpenApiParameterMetadata.Path("id", "Tenant ID (ten_ prefix)")).WithTag("Tenants").WithSummary("Update tenant (admin only)").WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Delete("/api/v1/tenants/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                TenantMetadata? tenant = await _database.Tenants.ReadAsync(id).ConfigureAwait(false);
                if (tenant == null) { req.Http.Response.StatusCode = 404; return (object)new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Not found" }; }
                if (tenant.IsProtected) { req.Http.Response.StatusCode = 403; return (object)new ApiErrorResponse { Error = ApiResultEnum.Forbidden, Message = "Protected resources cannot be deleted directly" }; }
                if (String.Equals(QueryValueReader.Read(req.Query, "purge"), "true", StringComparison.OrdinalIgnoreCase))
                {
                    TenantPurgeReceipt? receipt = await PurgeService().PurgeAsync(id).ConfigureAwait(false);
                    if (receipt == null) { req.Http.Response.StatusCode = 404; return (object)new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Not found" }; }
                    return (object)receipt;
                }
                await PurgeService().DeleteCascadeAsync(id).ConfigureAwait(false);
                return (object)new SuccessResult { Success = true };
            },
            api => api.WithParameter(OpenApiParameterMetadata.Path("id", "Tenant ID (ten_ prefix)")).WithTag("Tenants").WithSummary("Delete tenant (admin only)").WithDescription("Deletes the tenant and its entities. With purge=true (2.0.0) also removes every remaining row with the tenant's id from every table, its exports and its mission and captain log files, and returns a TenantPurgeReceipt of counts.").WithParameter(OpenApiParameterMetadata.Query("purge", "true to purge every row and file of the tenant", false)).WithResponse(200, OpenApiJson.ForEither<SuccessResult, TenantPurgeReceipt>("The tenant was deleted; with purge=true the receipt of the purge")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            // User CRUD
            app.Get("/api/v1/users", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                EnumerationQuery query = new EnumerationQuery();
                query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                EnumerationResult<UserMaster> result;
                if (ctx.IsAdmin)
                {
                    result = await _database.Users.EnumerateAsync(query).ConfigureAwait(false);
                }
                else if (ctx.IsTenantAdmin)
                {
                    result = await _database.Users.EnumerateAsync(ctx.TenantId!, query).ConfigureAwait(false);
                }
                else
                {
                    UserMaster? self = await _database.Users.ReadAsync(ctx.TenantId!, ctx.UserId!).ConfigureAwait(false);
                    result = EnumerationResult<UserMaster>.Create(query, self != null ? new List<UserMaster> { self } : new List<UserMaster>(), self != null ? 1 : 0);
                }
                result.Objects = result.Objects.Select(u => UserMaster.Redact(u)).ToList();
                return (object)result;
            },
            api => api.WithTag("Users").WithSummary("List users").WithResponse(200, OpenApiJson.For<EnumerationResult<UserMaster>>("One page")));

            app.Post("/api/v1/users/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                EnumerationQuery query = EnumerationRequestReader.Read(req, _jsonOptions);
                EnumerationResult<UserMaster> result;
                if (ctx.IsAdmin)
                {
                    result = await _database.Users.EnumerateAsync(query).ConfigureAwait(false);
                }
                else if (ctx.IsTenantAdmin)
                {
                    result = await _database.Users.EnumerateAsync(ctx.TenantId!, query).ConfigureAwait(false);
                }
                else
                {
                    UserMaster? self = await _database.Users.ReadAsync(ctx.TenantId!, ctx.UserId!).ConfigureAwait(false);
                    result = EnumerationResult<UserMaster>.Create(query, self != null ? new List<UserMaster> { self } : new List<UserMaster>(), self != null ? 1 : 0);
                }
                result.Objects = result.Objects.Select(u => UserMaster.Redact(u)).ToList();
                return (object)result;
            },
            api => api.WithTag("Users").WithSummary("Enumerate users").WithDescription("One page of users, redacted: a global admin sees every tenant, a tenant admin their tenant, and other users only themselves. Paging comes from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken).").WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false)).WithResponse(200, OpenApiJson.For<EnumerationResult<UserMaster>>("One page")));

            app.Post("/api/v1/users", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string body = req.Http.Request.DataAsString;
                UserUpsertRequest? userRequest = JsonSerializer.Deserialize<UserUpsertRequest>(body, _jsonOptions);
                if (userRequest == null || string.IsNullOrWhiteSpace(userRequest.Email))
                {
                    req.Http.Response.StatusCode = 400;
                    return (object)new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Invalid request body" };
                }
                string? passwordHash = ResolvePasswordHash(userRequest, null, true);
                if (passwordHash == null)
                {
                    req.Http.Response.StatusCode = 400;
                    return (object)new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Password is required" };
                }
                UserMaster user = new UserMaster
                {
                    Email = userRequest.Email,
                    FirstName = userRequest.FirstName,
                    LastName = userRequest.LastName,
                    IsAdmin = userRequest.IsAdmin,
                    IsTenantAdmin = userRequest.IsTenantAdmin,
                    TenantId = string.IsNullOrWhiteSpace(userRequest.TenantId) ? ArmadaConstants.DefaultTenantId : userRequest.TenantId,
                    Active = userRequest.Active,
                    PasswordSha256 = passwordHash
                };
                user.IsProtected = false;
                if (!ctx.IsAdmin)
                {
                    user.TenantId = ctx.TenantId!;
                    user.IsAdmin = false;
                }
                if (!ctx.IsAdmin && !ctx.IsTenantAdmin)
                {
                    req.Http.Response.StatusCode = 403;
                    return (object)new ApiErrorResponse { Error = ApiResultEnum.Forbidden, Message = "Forbidden" };
                }
                await DuplicateEntityGuard.EnsureUserEmailAvailableAsync(_database, user, Settings?.UniqueEmailAcrossTenants ?? false).ConfigureAwait(false);
                await TenantEntitlementGuard.EnsureCanCreateAsync(_database, user.TenantId, Armada.Core.Enums.TenantLimitKindEnum.Users).ConfigureAwait(false);
                user = await _database.Users.CreateAsync(user).ConfigureAwait(false);
                Credential credential = new Credential(user.TenantId, user.Id)
                {
                    Name = $"Credential for {user.Email}",
                    IsProtected = false,
                };
                await _database.Credentials.CreateAsync(credential).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return (object)UserMaster.Redact(user);
            },
            api => api.WithTag("Users").WithSummary("Create user (admin only)").WithRequestBody(OpenApiJson.BodyFor<UserUpsertRequest>("User data", true)).WithResponse(201, OpenApiJson.For<UserMaster>("Created user (password hash redacted)")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("A user with that email already exists in the tenant (Data: DuplicateEntityErrorDetail)")));

            app.Get("/api/v1/users/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                bool canReadAnyInTenant = ctx.IsAdmin || ctx.IsTenantAdmin;
                if (!canReadAnyInTenant && ctx.UserId != id) { req.Http.Response.StatusCode = 404; return (object)new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Not found" }; }
                UserMaster? user = ctx.IsAdmin
                    ? await _database.Users.ReadByIdAsync(id).ConfigureAwait(false)
                    : await _database.Users.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false);
                if (user == null) { req.Http.Response.StatusCode = 404; return (object)new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Not found" }; }
                return (object)UserMaster.Redact(user);
            },
            api => api.WithResponse(200, OpenApiJson.For<UserMaster>("The user (password hash redacted)")).WithParameter(OpenApiParameterMetadata.Path("id", "User ID (usr_ prefix)")).WithTag("Users").WithSummary("Get user by ID").WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Put("/api/v1/users/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string body = req.Http.Request.DataAsString;
                UserUpsertRequest? userRequest = JsonSerializer.Deserialize<UserUpsertRequest>(body, _jsonOptions);
                if (userRequest == null || string.IsNullOrWhiteSpace(userRequest.Email))
                {
                    req.Http.Response.StatusCode = 400;
                    return (object)new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Invalid request body" };
                }
                UserMaster? existing = await _database.Users.ReadByIdAsync(req.Parameters["id"]).ConfigureAwait(false);
                if (existing == null) { req.Http.Response.StatusCode = 404; return (object)new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Not found" }; }
                if (!ctx.IsAdmin && existing.TenantId != ctx.TenantId) { req.Http.Response.StatusCode = 404; return (object)new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Not found" }; }
                if (!ctx.IsAdmin && !ctx.IsTenantAdmin && existing.Id != ctx.UserId) { req.Http.Response.StatusCode = 404; return (object)new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Not found" }; }
                // A tenant admin may not change a global admin's account (password, email, activation): that would let
                // a tenant admin take over a global admin that shares its tenant.
                if (!ctx.IsAdmin && existing.IsAdmin && existing.Id != ctx.UserId) { req.Http.Response.StatusCode = 403; return (object)new ApiErrorResponse { Error = ApiResultEnum.Forbidden, Message = "Only a global admin may modify a global admin account" }; }
                UserMaster user = new UserMaster
                {
                    Id = req.Parameters["id"],
                    Email = userRequest.Email,
                    FirstName = userRequest.FirstName,
                    LastName = userRequest.LastName,
                    IsAdmin = userRequest.IsAdmin,
                    IsTenantAdmin = userRequest.IsTenantAdmin,
                    TenantId = existing.TenantId,
                    Active = userRequest.Active,
                    PasswordSha256 = ResolvePasswordHash(userRequest, existing.PasswordSha256, false) ?? existing.PasswordSha256
                };
                user.TenantId = existing.TenantId;
                user.CreatedUtc = existing.CreatedUtc;
                user.IsProtected = existing.IsProtected;

                // Self-service password change must prove knowledge of the current password (as PUT
                // /api/v1/account/password does), so a stolen session or bearer token cannot take over the account.
                bool changesOwnPassword = String.Equals(existing.Id, ctx.UserId, StringComparison.Ordinal)
                    && !String.Equals(user.PasswordSha256, existing.PasswordSha256, StringComparison.Ordinal);
                if (changesOwnPassword)
                {
                    if (String.IsNullOrEmpty(userRequest.CurrentPassword))
                    {
                        req.Http.Response.StatusCode = 400;
                        return (object)new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "CurrentPassword is required to change your own password" };
                    }

                    if (!existing.VerifyPassword(userRequest.CurrentPassword))
                    {
                        req.Http.Response.StatusCode = 403;
                        return (object)new ApiErrorResponse { Error = ApiResultEnum.Forbidden, Message = "CurrentPassword is incorrect" };
                    }
                }
                if (!ctx.IsAdmin)
                {
                    user.IsAdmin = existing.IsAdmin;
                }
                if (!ctx.IsAdmin && !ctx.IsTenantAdmin)
                {
                    user.IsTenantAdmin = existing.IsTenantAdmin;
                    user.Active = existing.Active;
                }
                await DuplicateEntityGuard.EnsureUserEmailAvailableAsync(_database, user, Settings?.UniqueEmailAcrossTenants ?? false).ConfigureAwait(false);
                user = await _database.Users.UpdateAsync(user).ConfigureAwait(false);
                return (object)UserMaster.Redact(user);
            },
            api => api.WithResponse(200, OpenApiJson.For<UserMaster>("The user after the change (password hash redacted)")).WithRequestBody(OpenApiJson.BodyFor<UserUpsertRequest>("User data", true)).WithParameter(OpenApiParameterMetadata.Path("id", "User ID (usr_ prefix)")).WithTag("Users").WithSummary("Update user (admin only)").WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(404, OpenApiResponseMetadata.NotFound()).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("A user with that email already exists in the tenant (Data: DuplicateEntityErrorDetail)")));

            app.Delete("/api/v1/users/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                UserMaster? user = await _database.Users.ReadByIdAsync(id).ConfigureAwait(false);
                if (user == null) { req.Http.Response.StatusCode = 404; return (object)new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Not found" }; }
                // Another tenant's user is reported as not found (no cross-tenant existence leak); a same-tenant caller
                // without tenant admin is forbidden.
                if (!ctx.IsAdmin && user.TenantId != ctx.TenantId) { req.Http.Response.StatusCode = 404; return (object)new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Not found" }; }
                if (!ctx.IsAdmin && !ctx.IsTenantAdmin) { req.Http.Response.StatusCode = 403; return (object)new ApiErrorResponse { Error = ApiResultEnum.Forbidden, Message = "Forbidden" }; }
                if (!ctx.IsAdmin && user.IsAdmin) { req.Http.Response.StatusCode = 403; return (object)new ApiErrorResponse { Error = ApiResultEnum.Forbidden, Message = "Only a global admin may delete a global admin account" }; }
                if (user.IsProtected) { req.Http.Response.StatusCode = 403; return (object)new ApiErrorResponse { Error = ApiResultEnum.Forbidden, Message = "Protected resources cannot be deleted directly" }; }
                await DeleteUserCascadeAsync(user.TenantId, id).ConfigureAwait(false);
                return (object)new SuccessResult { Success = true };
            },
            api => api.WithResponse(200, OpenApiJson.For<SuccessResult>("The user was deleted")).WithParameter(OpenApiParameterMetadata.Path("id", "User ID (usr_ prefix)")).WithTag("Users").WithSummary("Delete user (admin only)").WithResponse(404, OpenApiResponseMetadata.NotFound()));

            // Credential CRUD
            app.Get("/api/v1/credentials", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                EnumerationQuery query = new EnumerationQuery();
                query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                // Bearer tokens are shown once, in the create response; reads return them redacted.
                EnumerationResult<Credential> result;
                if (ctx.IsAdmin)
                    result = await _database.Credentials.EnumerateAsync(query).ConfigureAwait(false);
                else if (ctx.IsTenantAdmin)
                    result = await _database.Credentials.EnumerateAsync(ctx.TenantId!, query).ConfigureAwait(false);
                else
                    result = await _database.Credentials.EnumerateByUserAsync(ctx.TenantId!, ctx.UserId!, query).ConfigureAwait(false);
                result.Objects = result.Objects.Select(c => Credential.Redact(c)).ToList();
                return (object)result;
            },
            api => api.WithTag("Credentials").WithSummary("List credentials").WithResponse(200, OpenApiJson.For<EnumerationResult<Credential>>("One page")));

            app.Post("/api/v1/credentials/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                EnumerationQuery query = EnumerationRequestReader.Read(req, _jsonOptions);
                // Bearer tokens are shown once, in the create response; reads return them redacted.
                EnumerationResult<Credential> result;
                if (ctx.IsAdmin)
                    result = await _database.Credentials.EnumerateAsync(query).ConfigureAwait(false);
                else if (ctx.IsTenantAdmin)
                    result = await _database.Credentials.EnumerateAsync(ctx.TenantId!, query).ConfigureAwait(false);
                else
                    result = await _database.Credentials.EnumerateByUserAsync(ctx.TenantId!, ctx.UserId!, query).ConfigureAwait(false);
                result.Objects = result.Objects.Select(c => Credential.Redact(c)).ToList();
                return (object)result;
            },
            api => api.WithTag("Credentials").WithSummary("Enumerate credentials").WithDescription("One page of credentials with bearer tokens redacted: a global admin sees every tenant, a tenant admin their tenant, and other users their own. Paging comes from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken).").WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false)).WithResponse(200, OpenApiJson.For<EnumerationResult<Credential>>("One page")));

            app.Post("/api/v1/credentials", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string body = req.Http.Request.DataAsString;
                Credential? requested = JsonSerializer.Deserialize<Credential>(body, _jsonOptions);
                if (requested == null) { req.Http.Response.StatusCode = 400; return (object)new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Invalid request body" }; }

                // The server always generates the id and the bearer token; client-supplied values are ignored so a
                // caller cannot choose a guessable or colliding token.
                Credential cred = new Credential(requested.TenantId, requested.UserId);
                cred.Name = requested.Name;
                cred.Active = requested.Active;
                cred.IsProtected = false;
                if (!ctx.IsAdmin)
                {
                    cred.TenantId = ctx.TenantId!;
                    if (!ctx.IsTenantAdmin) cred.UserId = ctx.UserId!;
                }
                if (!ctx.IsAdmin && ctx.IsTenantAdmin)
                {
                    UserMaster? owner = await _database.Users.ReadAsync(ctx.TenantId!, cred.UserId).ConfigureAwait(false);
                    if (owner == null) { req.Http.Response.StatusCode = 400; return (object)new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "User not found in tenant" }; }
                    if (owner.IsAdmin && owner.Id != ctx.UserId) { req.Http.Response.StatusCode = 403; return (object)new ApiErrorResponse { Error = ApiResultEnum.Forbidden, Message = "Only a global admin may create a credential for a global admin account" }; }
                }
                cred = await _database.Credentials.CreateAsync(cred).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return (object)cred;
            },
            api => api.WithTag("Credentials").WithSummary("Create credential").WithRequestBody(OpenApiJson.BodyFor<Credential>("Credential data", true)).WithResponse(201, OpenApiJson.For<Credential>("Created credential")).WithResponse(400, OpenApiResponseMetadata.BadRequest()));

            app.Get("/api/v1/credentials/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Credential? cred = ctx.IsAdmin ? await _database.Credentials.ReadByIdAsync(id).ConfigureAwait(false) : await _database.Credentials.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false);
                if (cred == null || (!ctx.IsAdmin && !ctx.IsTenantAdmin && cred.UserId != ctx.UserId)) { req.Http.Response.StatusCode = 404; return (object)new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Not found" }; }
                return (object)Credential.Redact(cred);
            },
            api => api.WithResponse(200, OpenApiJson.For<Credential>("The credential (bearer token redacted)")).WithParameter(OpenApiParameterMetadata.Path("id", "Credential ID (crd_ prefix)")).WithTag("Credentials").WithSummary("Get credential by ID").WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Put("/api/v1/credentials/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string body = req.Http.Request.DataAsString;
                Credential? cred = JsonSerializer.Deserialize<Credential>(body, _jsonOptions);
                if (cred == null) { req.Http.Response.StatusCode = 400; return (object)new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Invalid request body" }; }
                Credential? existing = await _database.Credentials.ReadByIdAsync(req.Parameters["id"]).ConfigureAwait(false);
                if (existing == null) { req.Http.Response.StatusCode = 404; return (object)new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Not found" }; }
                if (!ctx.IsAdmin && existing.TenantId != ctx.TenantId) { req.Http.Response.StatusCode = 404; return (object)new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Not found" }; }
                if (!ctx.IsAdmin && !ctx.IsTenantAdmin && existing.UserId != ctx.UserId) { req.Http.Response.StatusCode = 404; return (object)new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Not found" }; }
                if (!ctx.IsAdmin && existing.UserId != ctx.UserId)
                {
                    UserMaster? owner = await _database.Users.ReadByIdAsync(existing.UserId).ConfigureAwait(false);
                    if (owner != null && owner.IsAdmin) { req.Http.Response.StatusCode = 403; return (object)new ApiErrorResponse { Error = ApiResultEnum.Forbidden, Message = "Only a global admin may modify a global admin's credential" }; }
                }
                cred.Id = req.Parameters["id"];
                cred.TenantId = existing.TenantId;
                cred.UserId = existing.UserId;
                cred.CreatedUtc = existing.CreatedUtc;
                cred.IsProtected = existing.IsProtected;
                // The token is never changed through update (it is redacted on reads); rotate by creating a new credential.
                cred.BearerToken = existing.BearerToken;
                cred = await _database.Credentials.UpdateAsync(cred).ConfigureAwait(false);
                return (object)Credential.Redact(cred);
            },
            api => api.WithResponse(200, OpenApiJson.For<Credential>("The credential after the change (bearer token redacted)")).WithRequestBody(OpenApiJson.BodyFor<Credential>("Credential data", true)).WithParameter(OpenApiParameterMetadata.Path("id", "Credential ID (crd_ prefix)")).WithTag("Credentials").WithSummary("Update credential (admin only)").WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Delete("/api/v1/credentials/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }
                string id = req.Parameters["id"];
                Credential? cred = ctx.IsAdmin ? await _database.Credentials.ReadByIdAsync(id).ConfigureAwait(false) : await _database.Credentials.ReadAsync(ctx.TenantId!, id).ConfigureAwait(false);
                if (cred == null || (!ctx.IsAdmin && !ctx.IsTenantAdmin && cred.UserId != ctx.UserId)) { req.Http.Response.StatusCode = 404; return (object)new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Not found" }; }
                if (cred.IsProtected) { req.Http.Response.StatusCode = 403; return (object)new ApiErrorResponse { Error = ApiResultEnum.Forbidden, Message = "Protected resources cannot be deleted directly" }; }
                await _database.Credentials.DeleteAsync(cred.TenantId, id).ConfigureAwait(false);
                return (object)new SuccessResult { Success = true };
            },
            api => api.WithResponse(200, OpenApiJson.For<SuccessResult>("The credential was deleted")).WithParameter(OpenApiParameterMetadata.Path("id", "Credential ID (crd_ prefix)")).WithTag("Credentials").WithSummary("Delete credential").WithResponse(404, OpenApiResponseMetadata.NotFound()));
        }

        private static string GenerateTenantAdminPassword()
        {
            byte[] bytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(18);
            return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        }

        private async Task<bool> SeedDefaultTenantAdminAsync(TenantMetadata tenant, string password)
        {
            UserMaster? existing = await _database.Users.ReadByEmailAsync(tenant.Id, ArmadaConstants.DefaultUserEmail).ConfigureAwait(false);
            if (existing != null) return false;

            UserMaster user = new UserMaster(tenant.Id, ArmadaConstants.DefaultUserEmail, password)
            {
                IsAdmin = false,
                IsTenantAdmin = true,
                IsProtected = true
            };

            await _database.Users.CreateAsync(user).ConfigureAwait(false);

            Credential credential = new Credential(tenant.Id, user.Id)
            {
                Name = "Default Admin Credential",
                IsProtected = true
            };

            await _database.Credentials.CreateAsync(credential).ConfigureAwait(false);
            return true;
        }

        private static string? ResolvePasswordHash(UserUpsertRequest request, string? existingHash, bool requirePassword)
        {
            if (!string.IsNullOrWhiteSpace(request.Password))
            {
                return UserMaster.ComputePasswordHash(request.Password);
            }

            if (!string.IsNullOrWhiteSpace(request.PasswordSha256) && request.PasswordSha256 != "********")
            {
                return request.PasswordSha256;
            }

            if (!string.IsNullOrWhiteSpace(existingHash))
            {
                return existingHash;
            }

            return requirePassword ? null : existingHash;
        }

        private TenantPurgeService PurgeService()
        {
            return Purge ?? new TenantPurgeService(_database) { BlackBoxHooks = BlackBoxHooks };
        }

        private async Task<object> CreateWithOwnerAsync(ApiRequest req, TenantMetadata tenant, TenantCreateRequest createRequest, string body)
        {
            TenantProvisioningService provisioning = Provisioning ?? throw new InvalidOperationException("Tenant provisioning is not configured.");
            string? key = req.Http.Request.Headers.Get("Idempotency-Key");
            if (key != null && (key.Length < 1 || key.Length > 128))
            {
                req.Http.Response.StatusCode = 400;
                return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Idempotency-Key must be 1 to 128 characters" };
            }
            string requestHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(body))).ToLowerInvariant();
            if (!String.IsNullOrEmpty(key))
            {
                TenantCreateRecord? existing = await _database.Tenants.ReadCreateRecordAsync(key).ConfigureAwait(false);
                if (existing != null) return Replay(req, existing, requestHash);
                bool claimed = await _database.Tenants.TryClaimCreateRecordAsync(new TenantCreateRecord { IdempotencyKey = key, RequestHash = requestHash }).ConfigureAwait(false);
                if (!claimed)
                {
                    existing = await _database.Tenants.ReadCreateRecordAsync(key).ConfigureAwait(false);
                    if (existing != null) return Replay(req, existing, requestHash);
                }
            }

            TenantCreateResult result;
            try
            {
                result = await provisioning.CreateWithOwnerAsync(tenant, createRequest.Owner!, createRequest.CreateCredential, createRequest.CredentialName).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                if (!String.IsNullOrEmpty(key)) await _database.Tenants.ReleaseCreateRecordAsync(key).ConfigureAwait(false);
                if (ex is DuplicateEntityException duplicate) return RouteErrorMapper.Conflict(req, duplicate);
                if (ex is ArgumentException argument)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = argument.Message };
                }
                throw;
            }

            if (!String.IsNullOrEmpty(key))
                await _database.Tenants.CompleteCreateRecordAsync(key, result.Id, JsonSerializer.Serialize(result, _jsonOptions)).ConfigureAwait(false);
            req.Http.Response.StatusCode = 201;
            return result;
        }

        private object Replay(ApiRequest req, TenantCreateRecord existing, string requestHash)
        {
            if (!String.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
            {
                req.Http.Response.StatusCode = 409;
                return new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = "Idempotency-Key was already used with a different request" };
            }
            if (String.IsNullOrEmpty(existing.ResponseJson))
            {
                req.Http.Response.StatusCode = 409;
                req.Http.Response.Headers.Add("Retry-After", "2");
                return new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = "A request with this Idempotency-Key is still in progress; retry shortly" };
            }
            TenantCreateResult? replay = JsonSerializer.Deserialize<TenantCreateResult>(existing.ResponseJson, _jsonOptions);
            req.Http.Response.StatusCode = 201;
            return (object?)replay ?? new ApiErrorResponse { Error = ApiResultEnum.InternalError, Message = "Stored response could not be read" };
        }

        private async Task DeleteUserCascadeAsync(string tenantId, string userId)
        {
            foreach (Signal signal in (await _database.Signals.EnumerateAsync(tenantId).ConfigureAwait(false)).Where(x => x.UserId == userId))
                await _database.Signals.DeleteAsync(tenantId, signal.Id).ConfigureAwait(false);
            foreach (ArmadaEvent evt in (await _database.Events.EnumerateAsync(tenantId).ConfigureAwait(false)).Where(x => x.UserId == userId))
                await _database.Events.DeleteAsync(tenantId, evt.Id).ConfigureAwait(false);
            foreach (MergeEntry entry in (await _database.MergeEntries.EnumerateAsync(tenantId).ConfigureAwait(false)).Where(x => x.UserId == userId))
                await _database.MergeEntries.DeleteAsync(tenantId, entry.Id).ConfigureAwait(false);
            foreach (Mission mission in (await _database.Missions.EnumerateAsync(tenantId).ConfigureAwait(false)).Where(x => x.UserId == userId))
                await _database.Missions.DeleteAsync(tenantId, mission.Id).ConfigureAwait(false);
            foreach (Dock dock in (await _database.Docks.EnumerateAsync(tenantId).ConfigureAwait(false)).Where(x => x.UserId == userId))
                await _database.Docks.DeleteAsync(tenantId, dock.Id).ConfigureAwait(false);
            foreach (Voyage voyage in (await _database.Voyages.EnumerateAsync(tenantId).ConfigureAwait(false)).Where(x => x.UserId == userId))
                await _database.Voyages.DeleteAsync(voyage.Id).ConfigureAwait(false);
            foreach (Vessel vessel in (await _database.Vessels.EnumerateAsync(tenantId).ConfigureAwait(false)).Where(x => x.UserId == userId))
                await _database.Vessels.DeleteAsync(tenantId, vessel.Id).ConfigureAwait(false);
            foreach (Captain captain in (await _database.Captains.EnumerateAsync(tenantId).ConfigureAwait(false)).Where(x => x.UserId == userId))
                await _database.Captains.DeleteAsync(tenantId, captain.Id).ConfigureAwait(false);
            foreach (Fleet fleet in (await _database.Fleets.EnumerateAsync(tenantId).ConfigureAwait(false)).Where(x => x.UserId == userId))
                await _database.Fleets.DeleteAsync(tenantId, fleet.Id).ConfigureAwait(false);
            foreach (Credential cred in await _database.Credentials.EnumerateByUserAsync(tenantId, userId).ConfigureAwait(false))
                await _database.Credentials.DeleteAsync(tenantId, cred.Id).ConfigureAwait(false);
            await _database.PushDevices.DeleteByUserAsync(tenantId, userId).ConfigureAwait(false);
            await _database.Users.DeleteAsync(tenantId, userId).ConfigureAwait(false);
        }
    }
}
