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
    /// REST routes for budgets. <see cref="BudgetService"/> decides who may set, see and clear one.
    /// </summary>
    public class BudgetRoutes
    {
        #region Private-Members

        private const string _Tag = "Budgets";
        private readonly BudgetService _Budgets;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="budgets">Budget service.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public BudgetRoutes(BudgetService budgets, JsonSerializerOptions jsonOptions)
        {
            _Budgets = budgets ?? throw new ArgumentNullException(nameof(budgets));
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

            app.Post("/api/v1/budgets", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                BudgetRequest body = ReadBody<BudgetRequest>(req) ?? throw new ArgumentException("A JSON body with Scope, Measure, Period, Limit and Action is required.");
                Budget budget = await _Budgets.SetAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
                if (budget.CreatedUtc == budget.LastUpdateUtc) req.Http.Response.StatusCode = 201;
                return budget;
            }), api => Errors(api.WithTag(_Tag).WithSummary("Set a budget")
                .WithDescription("Sets a limit on what an employee, a subtree, a root lineage or the tenant uses in a period. Armada has no budget until a person sets one and suggests no figure. Measure is Tokens, Cost (US dollars, an estimate where the vendor reports no cost) or Allowance (percent of a runtime login's usage window, with LoginId). Period is Day, Week, Month or Total, and for Allowance FiveHours or Week. Action is Warn (one notice in the period) or Freeze (holds the scope until a person releases it; a release allows the same amount again). A budget with the same scope, measure, login, period and action gets the new limit (200); otherwise one is created (201). It takes a signed-in person (PersonOnly) who may release a freeze of that scope.")
                .WithRequestBody(OpenApiJson.BodyFor<BudgetRequest>("The budget", true)))
                .WithResponse(200, OpenApiJson.For<Budget>("The budget that was changed, with how much of it is used"))
                .WithResponse(201, OpenApiJson.For<Budget>("The budget that was created, with how much of it is used")));

            app.Post("/api/v1/budgets/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                BudgetEnumerateRequest query = ReadBody<BudgetEnumerateRequest>(req) ?? new BudgetEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Budgets.EnumerateAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Enumerate budgets")
                .WithDescription("One page of the budgets the caller may see, newest first, each with how much of it is used. Empty until a person sets one. Filters: Scope, ScopeId, Measure and the created-time range. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<BudgetEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Budget>>("One page of budgets")));

            app.Get("/api/v1/budgets/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Budgets.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Get a budget")
                .WithDescription("Returns a budget with how much of it is used in its period, and the freeze it placed when there is one.")))
                .WithResponse(200, OpenApiJson.For<Budget>("Budget")));

            app.Delete("/api/v1/budgets/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Budgets.ClearAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Clear a budget")
                .WithDescription("Removes a budget. A freeze that it placed stays until a person releases it; Status.FreezeId of the answer names it. It takes a signed-in person (PersonOnly) who may release a freeze of that scope.")))
                .WithResponse(200, OpenApiJson.For<Budget>("The budget that was cleared")));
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
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Budget ID (bdg_ prefix)"));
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
