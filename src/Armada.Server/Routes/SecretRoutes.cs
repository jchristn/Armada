namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Server.OpenApi;
    using Armada.Server.Responses;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes of the vault (AG-4.1, AG-4.2): secrets without their values, writing one (a person's act from an elevated
    /// session), the reveal, and the reveal scope of a personal token.
    /// </summary>
    public sealed class SecretRoutes
    {
        #region Private-Members

        private const string _Tag = "Secrets";
        private readonly ISecretStore _Store;
        private readonly SecretRevealService _Reveals;
        private readonly RevealScopeService _Scopes;
        private readonly Armada.Core.Database.DatabaseDriver _Database;
        private readonly ArmadaSettings _Settings;
        private readonly JsonSerializerOptions _Json;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="store">Secret store.</param>
        /// <param name="reveals">Reveals secrets.</param>
        /// <param name="scopes">Reveal scopes of tokens.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="json">Serializer options.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public SecretRoutes(Armada.Core.Database.DatabaseDriver database, ISecretStore store, SecretRevealService reveals, RevealScopeService scopes, ArmadaSettings settings, JsonSerializerOptions json)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Store = store ?? throw new ArgumentNullException(nameof(store));
            _Reveals = reveals ?? throw new ArgumentNullException(nameof(reveals));
            _Scopes = scopes ?? throw new ArgumentNullException(nameof(scopes));
            _Settings = settings ?? throw new ArgumentNullException(nameof(settings));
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
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            ArgumentNullException.ThrowIfNull(app);
            ArgumentNullException.ThrowIfNull(authenticate);
            ArgumentNullException.ThrowIfNull(authz);

            Func<ApiRequest, Func<AuthContext, Task<object>>, Task<object>> authorized = async (req, handler) =>
            {
                AuthContext caller = await authenticate(req.Http).ConfigureAwait(false);
                if (authz.IsAuthorized(caller, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery)) return await handler(caller).ConfigureAwait(false);
                return caller.IsAuthenticated
                    ? Error(req, 403, ApiResultEnum.Forbidden, "You do not have permission to perform this action")
                    : Error(req, 401, ApiResultEnum.NotAuthorized, "Authentication required");
            };

            app.Get("/api/v1/secrets", req => authorized(req, caller =>
                {
                    EnumerationQuery query = new EnumerationQuery();
                    query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                    return ListAsync(caller, query);
                }),
                api => api.WithTag(_Tag).WithSummary("List secrets").WithDescription("One page of the tenant's secrets by name and kind, never with a value: HasValue and ValuePreview say what is stored.").WithPaging().WithResponse(200, OpenApiJson.For<EnumerationResult<Secret>>("One page")));

            app.Post("/api/v1/secrets/enumerate", req => authorized(req, caller => ListAsync(caller, EnumerationRequestReader.Read(req, _Json))),
                api => api.WithTag(_Tag).WithSummary("Enumerate secrets").WithDescription("One page of secrets without their values. A global admin of an Admiral its owner runs sees every tenant's, anyone else their own tenant's. Paging comes from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken).").WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false)).WithResponse(200, OpenApiJson.For<EnumerationResult<Secret>>("One page")));

            app.Post("/api/v1/secrets", req => authorized(req, async caller =>
                {
                    SecretWriteRequest? body = Read<SecretWriteRequest>(req);
                    if (body == null) return Error(req, 400, ApiResultEnum.BadRequest, "A JSON body with Name and Value is required");
                    return await WriteAsync(req, async () =>
                    {
                        Secret created = await _Store.CreateAsync(caller.TenantId!, body.Name ?? "", body.Kind ?? SecretKindEnum.Token, body.Value ?? "", body.Description, caller.UserId, req.Http.Token).ConfigureAwait(false);
                        req.Http.Response.StatusCode = 201;
                        return created;
                    }).ConfigureAwait(false);
                }),
                api => api.WithTag(_Tag).WithSummary("Create a secret").WithDescription("Tenant admins, from an elevated session: no token writes a secret. The value is encrypted under the master key and never returned by this route, a list or a read. Name: letters, digits, dot, dash and underscore, unique in the tenant. Refused through the remote-access Proxy.").WithRequestBody(OpenApiJson.BodyFor<SecretWriteRequest>("Name, kind, description and value", true)).WithResponse(201, OpenApiJson.For<Secret>("The secret, without its value")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly or ElevationRequired")).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("A secret of that name exists")));

            app.Get("/api/v1/secrets/{id}", req => authorized(req, async caller =>
                {
                    Secret? secret = await FindAsync(caller, RouteParameters.Get(req, "id")).ConfigureAwait(false);
                    if (secret == null) return NotFound(req);
                    if (caller.IsAdmin || caller.IsTenantAdmin)
                    {
                        secret.RevealScopes = (await _Database.SecretRevealScopes.EnumerateBySecretAsync(secret.Id, req.Http.Token).ConfigureAwait(false)).Take(CollectionLimits.MaxRequestItems).ToList();
                        foreach (SecretRevealScope scope in secret.RevealScopes) scope.Suspended = !await _Scopes.SetterHoldsRoleAsync(scope, req.Http.Token).ConfigureAwait(false);
                    }

                    return secret;
                }),
                api => api.WithTag(_Tag).WithSummary("Get a secret").WithDescription("A secret by id (sec_) or name, without its value. An admin also gets RevealScopes, the personal tokens that may reveal it.").WithParameter(OpenApiParameterMetadata.Path("id", "Secret ID (sec_ prefix) or name")).WithResponse(200, OpenApiJson.For<Secret>("The secret, without its value")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Put("/api/v1/secrets/{id}", req => authorized(req, async caller =>
                {
                    SecretWriteRequest? body = Read<SecretWriteRequest>(req);
                    if (body == null) return Error(req, 400, ApiResultEnum.BadRequest, "A JSON body is required");
                    Secret? secret = await FindAsync(caller, RouteParameters.Get(req, "id")).ConfigureAwait(false);
                    if (secret == null) return NotFound(req);
                    if (body.Kind.HasValue && body.Kind.Value != secret.Kind) return Error(req, 400, ApiResultEnum.BadRequest, "The kind of a secret does not change. Create another secret");
                    return await WriteAsync(req, () => _Store.UpdateAsync(secret, body.Name, body.Description, body.Value, caller.UserId, req.Http.Token)).ConfigureAwait(false);
                }),
                api => api.WithTag(_Tag).WithSummary("Change a secret").WithDescription("Renames a secret, describes it, or replaces its value; a field left out is kept. Tenant admins, from an elevated session. The old value is not kept. Refused through the remote-access Proxy.").WithParameter(OpenApiParameterMetadata.Path("id", "Secret ID (sec_ prefix) or name")).WithRequestBody(OpenApiJson.BodyFor<SecretWriteRequest>("What changes", true)).WithResponse(200, OpenApiJson.For<Secret>("The secret, without its value")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly or ElevationRequired")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Delete("/api/v1/secrets/{id}", req => authorized(req, async caller =>
                {
                    Secret? secret = await FindAsync(caller, RouteParameters.Get(req, "id")).ConfigureAwait(false);
                    if (secret == null) return NotFound(req);
                    await _Store.DeleteAsync(secret.TenantId, secret.Id, req.Http.Token).ConfigureAwait(false);
                    return new SuccessResult { Success = true };
                }),
                api => api.WithTag(_Tag).WithSummary("Delete a secret").WithDescription("Tenant admins. Deletes the secret, its value and every reveal scope that names it. The record of its reveals stays. Refused through the remote-access Proxy.").WithParameter(OpenApiParameterMetadata.Path("id", "Secret ID (sec_ prefix) or name")).WithResponse(200, OpenApiJson.For<SuccessResult>("Deleted")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/secrets/{id}/reveal", req => authorized(req, async caller =>
                {
                    NoStore(req);
                    RevealRequest? body = Read<RevealRequest>(req);
                    SecretRevealResult result = await _Reveals.RevealAsync(caller, RouteParameters.Get(req, "id"), body?.Reason, AuthRoutes.ClientAddress(req.Http), req.Http.Token).ConfigureAwait(false);
                    if (result.Value != null) return result.Value;
                    if (result.Refusal != null) return ActRefusalResponse.For(req.Http, result.Refusal, result.StatusCode);
                    ApiResultEnum error = result.StatusCode == 404 ? ApiResultEnum.NotFound : result.StatusCode == 400 ? ApiResultEnum.BadRequest : ApiResultEnum.InternalError;
                    return Error(req, result.StatusCode, error, result.Message ?? "Not revealed");
                }),
                api => api.WithTag(_Tag).WithSummary("Reveal a secret").WithDescription("Returns the value of a secret the Admiral stores. A tenant admin's elevated session gives a reason (at most 1,000 characters). A personal token reveals only the secrets its reveal scope names and gives no reason (OutsideRevealScope; RevealScopeSuspended when the admin who scoped it lost the role). Every other credential is refused (PersonOnly), and so is the remote-access Proxy. A value the Admiral cannot read answers NotRevealable and says where it lives. The reveal is recorded with the token and the admin who scoped it, and secret.revealed tells the tenant's admins. The answer is never cached or logged.").WithParameter(OpenApiParameterMetadata.Path("id", "Secret ID (sec_ prefix) or name")).WithRequestBody(OpenApiJson.BodyFor<RevealRequest>("Why the value is needed; a token may leave it out", false)).WithResponse(200, OpenApiJson.For<RevealedSecret>("The value")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly, ElevationRequired, AccountHeld, OutsideRevealScope or RevealScopeSuspended")).WithResponse(404, OpenApiResponseMetadata.NotFound()).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("NotRevealable")));

            app.Get("/api/v1/credentials/{id}/reveal-scope", req => authorized(req, async caller =>
                {
                    RevealScope? scope = await _Scopes.ReadAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false);
                    return scope == null ? NotFound(req) : scope;
                }),
                api => api.WithTag(_Tag).WithSummary("Get the reveal scope of a token").WithDescription("The secrets a personal token may reveal, who set each and when it last revealed it. Suspended is true while the admin who set it is no longer an admin of the tenant. For the token's owner and the tenant's admins.").WithParameter(OpenApiParameterMetadata.Path("id", "Credential ID (crd_ prefix)")).WithResponse(200, OpenApiJson.For<RevealScope>("The scope")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Put("/api/v1/credentials/{id}/reveal-scope", req => authorized(req, async caller =>
                {
                    RevealScopeRequest? body = Read<RevealScopeRequest>(req);
                    if (body == null) return Error(req, 400, ApiResultEnum.BadRequest, "A JSON body with Secrets is required");
                    RevealScopeChange change = await _Scopes.SetAsync(caller, RouteParameters.Get(req, "id"), body.Secrets ?? new List<string>(), req.Http.Token).ConfigureAwait(false);
                    if (change.Scope != null) return change.Scope;
                    if (change.Refusal != null) return ActRefusalResponse.For(req.Http, change.Refusal, change.StatusCode);
                    ApiResultEnum error = change.StatusCode == 404 ? ApiResultEnum.NotFound : change.StatusCode == 403 ? ApiResultEnum.Forbidden : ApiResultEnum.BadRequest;
                    return Error(req, change.StatusCode, error, change.Message ?? "Not changed");
                }),
                api => api.WithTag(_Tag).WithSummary("Set the reveal scope of a token").WithDescription("Names the secrets a personal token may reveal, by id or name; an empty list takes the right away. A tenant admin's act from an elevated session: no token sets a scope, its own or another's. Setting it again confirms a suspended scope. Refused through the remote-access Proxy.").WithParameter(OpenApiParameterMetadata.Path("id", "Credential ID (crd_ prefix)")).WithRequestBody(OpenApiJson.BodyFor<RevealScopeRequest>("The secrets", true)).WithResponse(200, OpenApiJson.For<RevealScope>("The scope")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly, ElevationRequired or AccountHeld")).WithResponse(404, OpenApiResponseMetadata.NotFound()));
        }

        #endregion

        #region Private-Methods

        private static ApiErrorResponse Error(ApiRequest req, int status, ApiResultEnum error, string message)
        {
            req.Http.Response.StatusCode = status;
            return new ApiErrorResponse { Error = error, Message = message };
        }

        private static ApiErrorResponse NotFound(ApiRequest req)
        {
            return Error(req, 404, ApiResultEnum.NotFound, "Not found");
        }

        private static void NoStore(ApiRequest req)
        {
            req.Http.Response.Headers["Cache-Control"] = "no-store";
        }

        private T? Read<T>(ApiRequest req) where T : class
        {
            string body = req.Http.Request.DataAsString;
            if (String.IsNullOrWhiteSpace(body)) return null;
            try
            {
                return JsonSerializer.Deserialize<T>(body, _Json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private async Task<object> ListAsync(AuthContext caller, EnumerationQuery query)
        {
            string? tenant = caller.IsAdmin && !_Settings.HostedMode ? null : caller.TenantId;
            return await _Store.EnumerateAsync(tenant, query).ConfigureAwait(false);
        }

        private async Task<Secret?> FindAsync(AuthContext caller, string idOrName)
        {
            if (String.IsNullOrWhiteSpace(idOrName)) return null;
            if (caller.IsAdmin && !_Settings.HostedMode && idOrName.StartsWith(Armada.Core.Constants.SecretIdPrefix, StringComparison.Ordinal))
                return await _Database.VaultSecrets.ReadByIdAsync(idOrName.Trim()).ConfigureAwait(false);
            return String.IsNullOrEmpty(caller.TenantId) ? null : await _Store.ReadAsync(caller.TenantId, idOrName).ConfigureAwait(false);
        }

        private static async Task<object> WriteAsync(ApiRequest req, Func<Task<Secret>> write)
        {
            try
            {
                return await write().ConfigureAwait(false);
            }
            catch (DuplicateEntityException ex)
            {
                return Error(req, 409, ApiResultEnum.Conflict, ex.Message);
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

        #endregion
    }
}
