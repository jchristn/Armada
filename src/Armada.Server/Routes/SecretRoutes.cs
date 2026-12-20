namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Security;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Secrets;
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

        private const string _RecordName = "Armada gives this name to the key of a model endpoint or the token of a vessel. Set it there, or use another name";
        private const string _Tag = "Secrets";
        private readonly ISecretStore _Store;
        private readonly SecretRevealService _Reveals;
        private readonly RevealScopeService _Scopes;
        private readonly MasterKeyChangeService _KeyChange;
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
        /// <param name="keyChange">Changes the master key.</param>
        /// <param name="settings">Settings.</param>
        /// <param name="json">Serializer options.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public SecretRoutes(Armada.Core.Database.DatabaseDriver database, ISecretStore store, SecretRevealService reveals, RevealScopeService scopes, MasterKeyChangeService keyChange, ArmadaSettings settings, JsonSerializerOptions json)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Store = store ?? throw new ArgumentNullException(nameof(store));
            _Reveals = reveals ?? throw new ArgumentNullException(nameof(reveals));
            _Scopes = scopes ?? throw new ArgumentNullException(nameof(scopes));
            _KeyChange = keyChange ?? throw new ArgumentNullException(nameof(keyChange));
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
                    if (body == null) return Error(req, 400, ApiResultEnum.BadRequest, "A JSON body with Name is required");
                    if (SecretRules.IsRecordName(body.Name)) return Error(req, 400, ApiResultEnum.BadRequest, _RecordName);
                    Secret secret = new Secret
                    {
                        TenantId = caller.TenantId!, Name = body.Name ?? "", Kind = body.Kind ?? SecretKindEnum.Token, Description = body.Description, Provider = body.Provider ?? SecretProviderEnum.Stored,
                        HarborId = String.IsNullOrWhiteSpace(body.HarborId) ? null : body.HarborId.Trim(), ReferenceKey = body.ReferenceKey, ReferenceField = body.ReferenceField, Lease = body.Lease, ExpiresUtc = body.ExpiresUtc?.ToUniversalTime()
                    };
                    ApiErrorResponse? held = await RefuseCommandsAsync(req, caller, null, secret).ConfigureAwait(false);
                    if (held != null) return held;
                    string? refusal = SecretPlacementPolicy.Refuse(secret, _Settings.HostedMode, caller.IsAdmin);
                    if (refusal != null) return Error(req, 403, ApiResultEnum.Forbidden, refusal);
                    if (secret.HarborId != null && await _Database.Harbors.ReadAsync(secret.TenantId, secret.HarborId, req.Http.Token).ConfigureAwait(false) == null)
                        return Error(req, 400, ApiResultEnum.BadRequest, "HarborId names no Harbor of this tenant");
                    return await WriteAsync(req, async () =>
                    {
                        await TenantEntitlementGuard.EnsureCanCreateAsync(_Database, secret.TenantId, TenantLimitKindEnum.Secrets, req.Http.Token).ConfigureAwait(false);
                        if (body.Value != null && secret.Location == Secret.LocationAdmiral) SecretRules.CheckWrittenValue(body.Value);
                        Secret created = await _Store.CreateAsync(secret, body.Value, caller.UserId, req.Http.Token).ConfigureAwait(false);
                        req.Http.Response.StatusCode = 201;
                        return created;
                    }).ConfigureAwait(false);
                }),
                api => api.WithTag(_Tag).WithSummary("Create a secret").WithDescription("Tenant admins, from an elevated session: no token writes a secret. The value is encrypted under the master key and never returned by this route, a list or a read. Name: letters, digits, dot, dash and underscore, unique in the tenant. HarborId makes it a secret that only that Harbor holds: send no Value, and enter it on that computer. Provider and ReferenceKey point to a value that is somewhere else: a variable or file of the host, an outside secret manager, or a credential minted for each run. A hosted Admiral keeps no registry key, file or key pair itself. Refused through the remote-access Proxy. The program of a LeaseCommand secret and the revoke command of a lease are stored commands, run on the host that holds the secret." + HostCommandRule.StoreNote).WithRequestBody(OpenApiJson.BodyFor<SecretWriteRequest>("Name, kind, description and value", true)).WithResponse(201, OpenApiJson.For<Secret>("The secret, without its value")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly, ElevationRequired, AccountHeld or AdmiralHostAdminOnly")).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("A secret of that name exists")));

            app.Get("/api/v1/secrets/{id}", req => authorized(req, async caller =>
                {
                    Secret? secret = await FindAsync(caller, RouteParameters.Get(req, "id")).ConfigureAwait(false);
                    if (secret == null) return NotFound(req);
                    if (caller.IsAdmin || caller.IsTenantAdmin)
                    {
                        secret.RevealScopes = (await _Database.SecretRevealScopes.EnumerateBySecretAsync(secret.Id, req.Http.Token).ConfigureAwait(false)).Take(CollectionLimits.MaxRequestItems).ToList();
                        foreach (SecretRevealScope scope in secret.RevealScopes) scope.Suspended = !await _Scopes.SetterHoldsRoleAsync(scope, req.Http.Token).ConfigureAwait(false);
                    }

                    secret.ValueChanges = await _Database.VaultSecrets.ReadChangesAsync(secret.Id, CollectionLimits.MaxRequestItems, req.Http.Token).ConfigureAwait(false);
                    return secret;
                }),
                api => api.WithTag(_Tag).WithSummary("Get a secret").WithDescription("A secret by id (sec_) or name, without its value. Location says where the value is. ValueChanges is who wrote it and when, newest first, at most 100. An admin also gets RevealScopes, the personal tokens that may reveal it.").WithParameter(OpenApiParameterMetadata.Path("id", "Secret ID (sec_ prefix) or name")).WithResponse(200, OpenApiJson.For<Secret>("The secret, without its value")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Put("/api/v1/secrets/{id}", req => authorized(req, async caller =>
                {
                    SecretWriteRequest? body = Read<SecretWriteRequest>(req);
                    if (body == null) return Error(req, 400, ApiResultEnum.BadRequest, "A JSON body is required");
                    Secret? secret = await FindAsync(caller, RouteParameters.Get(req, "id")).ConfigureAwait(false);
                    if (secret == null) return NotFound(req);
                    if (body.Kind.HasValue && body.Kind.Value != secret.Kind) return Error(req, 400, ApiResultEnum.BadRequest, "The kind of a secret does not change. Create another secret");
                    if ((body.Provider.HasValue && body.Provider.Value != secret.Provider) || (!String.IsNullOrWhiteSpace(body.HarborId) && body.HarborId.Trim() != secret.HarborId))
                        return Error(req, 400, ApiResultEnum.BadRequest, "Where a secret lives does not change. Create another secret");
                    Secret changed = new Secret { Provider = secret.Provider, HarborId = secret.HarborId, ReferenceKey = body.ReferenceKey ?? secret.ReferenceKey, Lease = body.Lease ?? secret.Lease };
                    ApiErrorResponse? held = await RefuseCommandsAsync(req, caller, secret, changed).ConfigureAwait(false);
                    if (held != null) return held;
                    if ((body.ReferenceKey != null || body.Lease != null) && SecretPlacementPolicy.Refuse(secret, _Settings.HostedMode, caller.IsAdmin) is string refusal) return Error(req, 403, ApiResultEnum.Forbidden, refusal);
                    string? owner = await _Store.FindOwnerAsync(secret, req.Http.Token).ConfigureAwait(false);
                    if (body.Name != null && body.Name.Trim() != secret.Name && SecretRules.IsRecordName(body.Name)) return Error(req, 400, ApiResultEnum.BadRequest, _RecordName);
                    if (owner != null && body.Name != null && body.Name.Trim() != secret.Name) return Error(req, 409, ApiResultEnum.Conflict, "This secret is the " + owner + ", so its name stays");
                    SecretChange change = new SecretChange { Name = body.Name, Description = body.Description, Value = body.Value, ExpiresUtc = body.ExpiresUtc?.ToUniversalTime(), RemoveExpiry = body.RemoveExpiry, ReferenceKey = body.ReferenceKey, ReferenceField = body.ReferenceField, Lease = body.Lease };
                    return await WriteAsync(req, () =>
                    {
                        if (body.Value != null && secret.Location == Secret.LocationAdmiral) SecretRules.CheckWrittenValue(body.Value);
                        return _Store.UpdateAsync(secret, change, caller.UserId, req.Http.Token);
                    }).ConfigureAwait(false);
                }),
                api => api.WithTag(_Tag).WithSummary("Change a secret").WithDescription("Renames a secret, describes it, changes its reference or expiry, or replaces its value; a field left out is kept. Kind, Provider and HarborId do not change. Replacing the value forgets the old expiry and keeps who did it and when, never the old value. The value of a secret that a Harbor holds is replaced on that computer. Tenant admins, from an elevated session. Refused through the remote-access Proxy. The program of a LeaseCommand secret and the revoke command of a lease are stored commands, run on the host that holds the secret." + HostCommandRule.StoreNote).WithParameter(OpenApiParameterMetadata.Path("id", "Secret ID (sec_ prefix) or name")).WithRequestBody(OpenApiJson.BodyFor<SecretWriteRequest>("What changes", true)).WithResponse(200, OpenApiJson.For<Secret>("The secret, without its value")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly, ElevationRequired, AccountHeld or AdmiralHostAdminOnly")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Delete("/api/v1/secrets/{id}", req => authorized(req, async caller =>
                {
                    Secret? secret = await FindAsync(caller, RouteParameters.Get(req, "id")).ConfigureAwait(false);
                    if (secret == null) return NotFound(req);
                    string? owner = await _Store.FindOwnerAsync(secret, req.Http.Token).ConfigureAwait(false);
                    if (owner != null) return Error(req, 409, ApiResultEnum.Conflict, "This secret is the " + owner + ". Remove it there");
                    await _Store.DeleteAsync(secret.TenantId, secret.Id, req.Http.Token).ConfigureAwait(false);
                    return new SuccessResult { Success = true };
                }),
                api => api.WithTag(_Tag).WithSummary("Delete a secret").WithDescription("Tenant admins. Deletes the secret, its value and every reveal scope that names it. The record of its reveals stays. The key of a model endpoint and the GitHub token of a vessel are removed there (409). The value a Harbor holds is deleted on that computer when it is next connected. Refused through the remote-access Proxy.").WithParameter(OpenApiParameterMetadata.Path("id", "Secret ID (sec_ prefix) or name")).WithResponse(200, OpenApiJson.For<SuccessResult>("Deleted")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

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

            app.Post("/api/v1/vault/rotate-key", req => authorized(req, async caller =>
                {
                    try
                    {
                        return await _KeyChange.ChangeAsync(req.Http.Token).ConfigureAwait(false);
                    }
                    catch (MasterKeyUnavailableException ex)
                    {
                        return Error(req, 409, ApiResultEnum.Conflict, ex.Message);
                    }
                    catch (InvalidOperationException ex)
                    {
                        return Error(req, 409, ApiResultEnum.Conflict, ex.Message);
                    }
                }),
                api => api.WithTag(_Tag).WithSummary("Change the master key").WithDescription("Makes a new master key, encrypts every stored secret and token again under it, and then discards the old key. The Admiral keeps working meanwhile, and an interrupted change is finished at the next start. A global admin's act from an elevated session. A database backup taken before needs the old key: back up again afterwards. Answers 409 when the key is mounted read-only. Refused through the remote-access Proxy.").WithResponse(200, OpenApiJson.For<MasterKeyChange>("What was encrypted again")).WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly or ElevationRequired")).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The key cannot be changed here")));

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
            return Error(req, 404, ApiResultEnum.NotFound, "Secret not found. Check the id: a record you may not see gives the same answer.");
        }

        private static void NoStore(ApiRequest req)
        {
            req.Http.Response.Headers["Cache-Control"] = "no-store";
        }

        private T? Read<T>(ApiRequest req) where T : class
        {
            string body = req.Http.Request.DataAsString;
            // A value of the wrong type is answered by the server's own error, which names the field.
            return String.IsNullOrWhiteSpace(body) ? null : JsonSerializer.Deserialize<T>(body, _Json);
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

        // The programs a leased secret runs on its host are stored commands (O-26): one the Admiral host runs, while it holds more
        // than one tenant, is a server admin's.
        private async Task<ApiErrorResponse?> RefuseCommandsAsync(ApiRequest req, AuthContext caller, Secret? before, Secret after)
        {
            try
            {
                StoredCommands? was = before == null ? null : StoredCommands.Of(before);
                await HostCommandRule.RequireStoreAsync(_Database, caller, was, StoredCommands.Of(after), !_Settings.HostedMode && after.HarborId == null, req.Http.Token).ConfigureAwait(false);
                return null;
            }
            catch (PersonOnlyException ex)
            {
                return ActRefusalResponse.For(req.Http, new ActRefusal(ex.Code, ex.Message));
            }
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
            catch (TenantLimitExceededException ex)
            {
                return RouteErrorMapper.ToResponse(req, ex);
            }
            catch (MasterKeyUnavailableException ex)
            {
                return Error(req, 500, ApiResultEnum.InternalError, ex.Message);
            }
        }

        #endregion
    }
}
