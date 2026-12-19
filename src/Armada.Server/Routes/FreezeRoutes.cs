namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes for freezes. <see cref="FreezeService"/> decides who may place and release one.
    /// </summary>
    public class FreezeRoutes
    {
        #region Private-Members

        private const string _Tag = "Freezes";
        private readonly FreezeService _Freezes;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="freezes">Freeze service.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public FreezeRoutes(FreezeService freezes, JsonSerializerOptions jsonOptions)
        {
            _Freezes = freezes ?? throw new ArgumentNullException(nameof(freezes));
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

            app.Post("/api/v1/freezes", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                FreezeRequest body = ReadBody<FreezeRequest>(req) ?? throw new ArgumentException("A JSON body with Scope and Reason is required.");
                FreezeDetail placed = await _Freezes.PlaceAsync(ctx, body, From(req), req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return placed;
            }), api => Errors(api.WithTag(_Tag).WithSummary("Place a freeze")
                .WithDescription("Holds an employee, a subtree, a lineage, the caller's tenant or the server until the freeze is released: queued missions wait with the blocker Frozen, and check, fleet action and battery runs are refused with the code Frozen. A running mission finishes its run, and its landing waits. With Cancel the running work stops too: a stopped mission is Cancelled, as when its captain is stopped, and what it did stays on its branch. Failures names work that did not confirm its stop; Armada tries it again. Placing the same freeze twice returns the one that is there. A person who belongs to the office of an executive (its owner or a member) may freeze it and any employee, subtree or lineage under it; a person may freeze the lineage of their own direct dispatch; a tenant admin the tenant and a global admin the server; an employee only below itself.")
                .WithRequestBody(OpenApiJson.BodyFor<FreezeRequest>("What to hold, and why", true)))
                .WithResponse(201, OpenApiJson.For<FreezeDetail>("The freeze with the work it holds"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Conflicts with the current state")));

            app.Post("/api/v1/freezes/preview", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                FreezeRequest body = ReadBody<FreezeRequest>(req) ?? throw new ArgumentException("A JSON body with Scope is required.");
                return await _Freezes.PreviewAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Preview a freeze")
                .WithDescription("The work that the freeze would hold and the work that runs now, which Cancel would stop. Writes nothing.")
                .WithRequestBody(OpenApiJson.BodyFor<FreezeRequest>("What to hold", true)))
                .WithResponse(200, OpenApiJson.For<FreezePreview>("The work it would reach")));

            app.Post("/api/v1/freezes/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                FreezeEnumerateRequest query = ReadBody<FreezeEnumerateRequest>(req) ?? new FreezeEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Freezes.EnumerateAsync(ctx, query, query.ToCriteria(), req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Enumerate freezes")
                .WithDescription("One page of the freezes of the caller's tenant and of the server, newest first, released ones included. HeldCount and RunningCount are set on active ones. Filters: Status (Active or Released), Scope, ScopeId, PlacedBy and the created-time range. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<FreezeEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Freeze>>("One page of freezes")));

            app.Get("/api/v1/freezes/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Freezes.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Get a freeze")
                .WithDescription("Returns a freeze with the work it holds, at most 100 of each kind.")))
                .WithResponse(200, OpenApiJson.For<FreezeDetail>("Freeze")));

            app.Post("/api/v1/freezes/{id}/release", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                FreezeReleaseRequest body = ReadBody<FreezeReleaseRequest>(req) ?? new FreezeReleaseRequest();
                return await _Freezes.SettleAsync(ctx, RouteParameters.Get(req, "id"), body, From(req), req.Http.Token).ConfigureAwait(false);
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Release a freeze")
                .WithDescription("Lets the held work go: queued missions start and held landings run. It takes the approver set of the frozen scope: the owner of its executive, the members of the office who may approve, and the tenant admins; for a lineage with no executive, the people it runs for. A tenant admin releases a freeze of the tenant, and a global admin one of the server. A run never releases one, and a freeze that a guard placed takes a signed-in person (PersonOnly). Releasing a released freeze changes nothing. A lineage that a guard froze takes two more answers: Limit gives this lineage alone a higher limit of that guard, at least what it has used and one more, and Action CloseLineage cancels its running and waiting work and closes it. Without either, a release allows the guard's limit once more.")
                .WithRequestBody(OpenApiJson.BodyFor<FreezeReleaseRequest>("Why, and what becomes of a lineage that a guard froze", false))))
                .WithResponse(200, OpenApiJson.For<Freeze>("Released freeze")));
        }

        #endregion

        #region Private-Methods

        private static async Task<object> HandleAsync(ApiRequest req, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz, Func<AuthContext, Task<object>> body)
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
            catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
            {
                return RouteErrorMapper.ToResponse(req, ex, 409);
            }
        }

        private T? ReadBody<T>(ApiRequest req) where T : class
        {
            string? text = req.Http.Request.DataAsString;
            return String.IsNullOrWhiteSpace(text) ? null : JsonSerializer.Deserialize<T>(text, _JsonOptions);
        }

        // Which client asked, for the record of the freeze.
        private static string From(ApiRequest req)
        {
            string? agent = req.Http.Request.Headers?.Get("User-Agent");
            if (String.IsNullOrWhiteSpace(agent)) return "REST";
            agent = agent.Trim();
            return "REST: " + (agent.Length > 120 ? agent.Substring(0, 120) : agent);
        }

        private static OpenApiRouteMetadata Id(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Freeze ID (frz_ prefix)"));
        }

        private static OpenApiRouteMetadata Errors(OpenApiRouteMetadata api)
        {
            return api
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed. Data.Code is PersonOnly when no token may do it (HoldErrorDetail)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound());
        }

        #endregion
    }
}
