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
    /// REST routes for the guards: their limits, which apply to an employee or a lineage, and their trips (AG-7.10).
    /// <see cref="GuardService"/> decides who may change a limit.
    /// </summary>
    public class GuardRoutes
    {
        private const string _Tag = "Guards";
        private readonly GuardService _Guards;
        private readonly JsonSerializerOptions _JsonOptions;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="guards">Guard service.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public GuardRoutes(GuardService guards, JsonSerializerOptions jsonOptions)
        {
            _Guards = guards ?? throw new ArgumentNullException(nameof(guards));
            _JsonOptions = jsonOptions ?? throw new ArgumentNullException(nameof(jsonOptions));
        }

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

            app.Get("/api/v1/guards", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Guards.ReadAsync(ctx, req.Http.Token).ConfigureAwait(false)),
                api => Errors(api.WithTag(_Tag).WithSummary("Get the guards")
                .WithDescription("Every guard with what it counts, what it does when it trips, and the server's limits (Server), and the limits that people set over them for the tenant, for the team of an executive or for one lineage (Set). StricterOnly is true on a hosted server, where a tenant may be stricter than the server and never looser."))
                .WithResponse(200, OpenApiJson.For<GuardTable>("The guards")));

            app.Put("/api/v1/guards", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                GuardSetRequest body = ReadBody<GuardSetRequest>(req) ?? throw new ArgumentException("A JSON body with Setting and Enabled or Limit is required.");
                return await _Guards.SetAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Set a guard's limit")
                .WithDescription("Sets one limit by its name (the Setting of GET /api/v1/guards), or switches its guard on or off. Without EmployeeId it is for the tenant and takes a tenant admin. With EmployeeId it is for that executive's whole team, takes its owner, a member of its office who may approve or a tenant admin, and may only be stricter than what applies above it. Only a signed-in person changes a guard: every token and run is refused with PersonOnly.")
                .WithRequestBody(OpenApiJson.BodyFor<GuardSetRequest>("The limit", true)))
                .WithResponse(200, OpenApiJson.For<GuardLimit>("The limit as stored")));

            app.Delete("/api/v1/guards/{setting}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Guards.ClearAsync(ctx, RouteParameters.Get(req, "setting"), QueryValueReader.Read(req.Query, "employeeId"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(api.WithTag(_Tag).WithSummary("Remove a guard's limit")
                .WithDescription("Removes a limit that a person set for the tenant, or with employeeId for an executive's team, so that the one above it applies again. Returns the limit in force now. The same people may remove it as may set it.")
                .WithParameter(OpenApiParameterMetadata.Path("setting", "Name of the limit, for example lineageWork"))
                .WithParameter(OpenApiParameterMetadata.Query("employeeId", "The executive whose team it was set for (none for the tenant)", false)))
                .WithResponse(200, OpenApiJson.For<GuardLimitInForce>("The limit in force now")));

            app.Get("/api/v1/guards/effective", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Guards.ExplainAsync(ctx, QueryValueReader.Read(req.Query, "guard"), QueryValueReader.Read(req.Query, "employeeId"), QueryValueReader.Read(req.Query, "lineageId"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(api.WithTag(_Tag).WithSummary("Explain the guards in force")
                .WithDescription("The limits that apply to an employee, a lineage or both, where each comes from (Server, Tenant, Subtree or Lineage, with the id), and how much of it is used. Used is null for a guard that counts one act or one minute. Without employeeId and lineageId it answers for the tenant, and for a run about itself.")
                .WithParameter(OpenApiParameterMetadata.Query("guard", "One guard by its name, or by the name of one of its limits", false))
                .WithParameter(OpenApiParameterMetadata.Query("employeeId", "Employee ID (emp_ prefix) or name", false))
                .WithParameter(OpenApiParameterMetadata.Query("lineageId", "Lineage ID (lin_ prefix)", false)))
                .WithResponse(200, OpenApiJson.For<GuardsInForce>("The guards in force")));

            app.Post("/api/v1/guards/events/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                GuardEventEnumerateRequest query = ReadBody<GuardEventEnumerateRequest>(req) ?? new GuardEventEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Guards.EnumerateEventsAsync(ctx, query, query.ToCriteria(), req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Enumerate guard trips")
                .WithDescription("One page of the trips the caller may see, newest first, each with the limit, how much was used, what the guard did and the chain of acts that led to it. Filters: Guard, EmployeeId, LineageId, RootLineageId, FreezeId and the created-time range. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<GuardEventEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<GuardEvent>>("One page of trips")));
        }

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

        private static OpenApiRouteMetadata Errors(OpenApiRouteMetadata api)
        {
            return api
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed. Data.Code is PersonOnly when no token may do it (HoldErrorDetail)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound());
        }
    }
}
