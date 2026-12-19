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
    /// REST routes for lineages. <see cref="LineageService"/> decides which ones a caller may see.
    /// </summary>
    public class LineageRoutes
    {
        #region Private-Members

        private const string _Tag = "Lineages";
        private readonly LineageService _Lineages;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="lineages">Lineage service.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public LineageRoutes(LineageService lineages, JsonSerializerOptions jsonOptions)
        {
            _Lineages = lineages ?? throw new ArgumentNullException(nameof(lineages));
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

            app.Post("/api/v1/lineages/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                LineageEnumerateRequest query = ReadBody<LineageEnumerateRequest>(req) ?? new LineageEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Lineages.EnumerateAsync(ctx, query, query.ToCriteria(), req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Enumerate lineages")
                .WithDescription("One page of lineages, newest first. A lineage joins everything that one piece of work caused. An administrator sees those of the tenant; anyone else sees the ones that run for them. Filters: Status (Open, Frozen or Closed), RootKind, RootReference, RootEmployeeId, RootLineageId, CausedByLineageId and the created-time range. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<LineageEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Lineage>>("One page of lineages")));

            app.Get("/api/v1/lineages/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Lineages.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Get a lineage")
                .WithDescription("Returns a lineage with its missions, the lineages it opened, the totals of its root, the freeze that holds it and the guards that tripped, at most 100 of each.")))
                .WithResponse(200, OpenApiJson.For<LineageDetail>("Lineage")));

            app.Get("/api/v1/lineages/{id}/retrospective", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Lineages.ReadRetrospectiveAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Get the retrospective of a lineage")
                .WithDescription("What a lineage took: missions, turns, rework rounds, findings and what became of them, guard trips, decisions by people and how long they waited, tokens and elapsed time. Armada stores it when the lineage closes; the one of a root counts every lineage under it. For an open lineage it is counted now, with Final false. Findings.Recorded is false when this server records no findings.")))
                .WithResponse(200, OpenApiJson.For<LineageRetrospective>("Retrospective")));

            app.Post("/api/v1/lineages/{id}/close", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Lineages.CloseAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Close a lineage")
                .WithDescription("Closes a lineage whose work is finished. Armada closes one by itself some minutes after its last work; a lineage that gets more work opens again.")))
                .WithResponse(200, OpenApiJson.For<Lineage>("Closed lineage"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The lineage has unfinished work")));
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

        private static OpenApiRouteMetadata Id(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Lineage ID (lin_ prefix)"));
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
