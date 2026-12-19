namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes of the notices of administrators' accounts changed from outside their tenant (AG-2.23): who changed
    /// what, until when the account is held back, and, for the service that has the mailer, which emails are still to send.
    /// </summary>
    public sealed class AccountNoticeRoutes
    {
        #region Private-Members

        private const string _Tag = "Users";
        private readonly DatabaseDriver _Database;
        private readonly JsonSerializerOptions _Json;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="json">Serializer options.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        public AccountNoticeRoutes(DatabaseDriver database, JsonSerializerOptions json)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Json = json ?? throw new ArgumentNullException(nameof(json));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the routes.
        /// </summary>
        /// <param name="app">Webserver.</param>
        /// <param name="authenticate">Authentication.</param>
        /// <param name="authz">Authorization.</param>
        /// <exception cref="ArgumentNullException">An argument is missing.</exception>
        public void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            if (app == null) throw new ArgumentNullException(nameof(app));
            if (authenticate == null) throw new ArgumentNullException(nameof(authenticate));
            if (authz == null) throw new ArgumentNullException(nameof(authz));

            app.Get("/api/v1/account-notices", req => HandleAsync(req, authenticate, authz, caller =>
                {
                    EnumerationQuery query = new EnumerationQuery();
                    query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                    return ListAsync(req, caller, query);
                }),
                api => Unsent(api.WithTag(_Tag).WithSummary("List account notices")
                    .WithDescription("Changes that somebody outside a tenant made to the account of one of its administrators, newest first. HeldUntilUtc says until when the account can neither reveal a token nor lend an approval. A global administrator sees every tenant's, a tenant administrator the tenant's, other users those of their own account."))
                    .WithResponse(200, OpenApiJson.For<EnumerationResult<AccountNotice>>("One page")));

            app.Post("/api/v1/account-notices/enumerate", req => HandleAsync(req, authenticate, authz, caller => ListAsync(req, caller, EnumerationRequestReader.Read(req, _Json))),
                api => Unsent(api.WithTag(_Tag).WithSummary("Enumerate account notices").WithDescription("As GET /api/v1/account-notices, with the paging in the body.")
                    .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false)))
                    .WithResponse(200, OpenApiJson.For<EnumerationResult<AccountNotice>>("One page")));

            app.Post("/api/v1/account-notices/{id}/sent", req => HandleAsync(req, authenticate, authz, async caller =>
                {
                    string id = req.Parameters["id"];
                    await _Database.AccountNotices.MarkSentAsync(id, DateTime.UtcNow).ConfigureAwait(false);
                    AccountNotice? notice = await _Database.AccountNotices.ReadAsync(id).ConfigureAwait(false);
                    return notice == null ? Error(req, 404, ApiResultEnum.NotFound, "Notice not found. Check the id: a record you may not see gives the same answer.") : notice;
                }),
                api => api.WithTag(_Tag).WithSummary("Mark an account notice as sent (admin only)")
                    .WithDescription("Records that everybody in Recipients was sent the email. The account portal calls it after sending. A repeat keeps the first time.")
                    .WithParameter(OpenApiParameterMetadata.Path("id", "Account notice ID (acn_ prefix)"))
                    .WithResponse(200, OpenApiJson.For<AccountNotice>("The notice"))
                    .WithResponse(404, OpenApiResponseMetadata.NotFound()));
        }

        #endregion

        #region Private-Methods

        private async Task<object> ListAsync(ApiRequest req, AuthContext caller, EnumerationQuery query)
        {
            string? tenantId = caller.IsAdmin ? null : caller.TenantId;
            string? userId = caller.IsAdmin || caller.IsTenantAdmin ? null : caller.UserId;
            bool unsentOnly = String.Equals(QueryValueReader.Read(req.Query, "unsent"), "true", StringComparison.OrdinalIgnoreCase);
            return await _Database.AccountNotices.EnumerateAsync(tenantId, userId, unsentOnly, query).ConfigureAwait(false);
        }

        private static OpenApiRouteMetadata Unsent(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Query("unsent", "true for only those whose emails were not sent yet", false));
        }

        private static async Task<object> HandleAsync(ApiRequest req, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz, Func<AuthContext, Task<object>> body)
        {
            AuthContext caller = await authenticate(req.Http).ConfigureAwait(false);
            if (!authz.IsAuthorized(caller, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                return caller.IsAuthenticated
                    ? Error(req, 403, ApiResultEnum.Forbidden, "You do not have permission to perform this action")
                    : Error(req, 401, ApiResultEnum.NotAuthorized, "Authentication required");
            return await body(caller).ConfigureAwait(false);
        }

        private static ApiErrorResponse Error(ApiRequest req, int status, ApiResultEnum error, string message)
        {
            req.Http.Response.StatusCode = status;
            return new ApiErrorResponse { Error = error, Message = message };
        }

        #endregion
    }
}
