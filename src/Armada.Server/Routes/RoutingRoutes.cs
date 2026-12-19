namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Routing;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes for choices the server can explain or suggest: why an employee runs a mission on a captain (AG-6.5), and
    /// composing or suggesting a pipeline for one voyage (AG-6.6).
    /// </summary>
    public class RoutingRoutes
    {
        #region Private-Members

        private readonly AssignmentExplainer _Explainer;
        private readonly PipelineComposer _Composer;
        private readonly PipelineSuggester _Suggester;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="explainer">Assignment explainer.</param>
        /// <param name="composer">Pipeline composer.</param>
        /// <param name="suggester">Pipeline suggester.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public RoutingRoutes(AssignmentExplainer explainer, PipelineComposer composer, PipelineSuggester suggester, JsonSerializerOptions jsonOptions)
        {
            _Explainer = explainer ?? throw new ArgumentNullException(nameof(explainer));
            _Composer = composer ?? throw new ArgumentNullException(nameof(composer));
            _Suggester = suggester ?? throw new ArgumentNullException(nameof(suggester));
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
            if (app == null) throw new ArgumentNullException(nameof(app));
            if (authenticate == null) throw new ArgumentNullException(nameof(authenticate));
            if (authz == null) throw new ArgumentNullException(nameof(authz));

            app.Get("/api/v1/missions/{id}/assignment", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Explainer.ExplainAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(api.WithTag("Missions").WithSummary("Explain a mission's assignment")
                .WithDescription("Why this employee runs the mission on this captain: the employee and how it was chosen, the captain, model, login and tier, who chose the captain (Person, Executive, Planner, Default or Ladder), the reason code, the slice's fit result and size band, how many times the ladder moved the work to a stronger captain, the captains passed over with their reasons (at most 25, from the latest selection decision), and the employee's first-pass rate on this captain over the last 90 days.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Mission ID (msn_ prefix)")))
                .WithResponse(200, OpenApiJson.For<MissionAssignmentExplanation>("Why this employee on this captain")));

            app.Post("/api/v1/pipelines/compose", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                PipelineComposeRequest request = ReadBody<PipelineComposeRequest>(req) ?? throw new ArgumentException("A JSON body with Stages is required.");
                bool preview = String.Equals(req.Http.Request.RetrieveQueryValue("preview"), "true", StringComparison.OrdinalIgnoreCase);
                if (preview) return await _Composer.PreviewAsync(ctx, request, req.Http.Token).ConfigureAwait(false);
                PipelineComposition composition = await _Composer.ComposeAsync(ctx, request, req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return composition;
            }),
                api => Errors(api.WithTag("Pipelines").WithSummary("Compose a pipeline for one voyage")
                .WithDescription("Checks a stage list against the composition policy and stores it as a composed pipeline: at most 12 stages, a verifying duty held by an independent employee after the last work stage, no duty twice without a work stage between, and every stage an employee or duty that can be reached. A composed pipeline is not listed in the catalog; dispatch one voyage with its id. The policy runs again when the voyage is created. A person saves it into the catalog by updating it. With preview=true nothing is stored and the objections are returned. An employee's run needs the ChoosePipeline authority for any pipeline.")
                .WithParameter(OpenApiParameterMetadata.Query("preview", "true to check without storing", false))
                .WithRequestBody(OpenApiJson.BodyFor<PipelineComposeRequest>("Stages, in order", true)))
                .WithResponse(200, OpenApiJson.For<PipelineComposition>("The check, with preview=true"))
                .WithResponse(201, OpenApiJson.For<PipelineComposition>("The stored composed pipeline")));

            app.Post("/api/v1/pipelines/suggest", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Suggester.SuggestAsync(ctx, ReadBody<PipelineSuggestRequest>(req) ?? new PipelineSuggestRequest(), req.Http.Token).ConfigureAwait(false)),
                api => Errors(api.WithTag("Pipelines").WithSummary("Suggest pipelines for a piece of work")
                .WithDescription("Ranks the catalog's pipelines for a piece of work by how their voyages of the last 180 days did on similar work (by the words of the titles and descriptions). An employee's run is offered only the pipelines its ChoosePipeline authority names. Changes nothing.")
                .WithRequestBody(OpenApiJson.BodyFor<PipelineSuggestRequest>("The work: a title, a description, or both", true)))
                .WithResponse(200, OpenApiJson.For<PipelineSuggestions>("Pipelines, best first")));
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

        private static OpenApiRouteMetadata Errors(OpenApiRouteMetadata api)
        {
            return api
                .WithResponse(400, OpenApiJson.For<ApiErrorResponse>("Bad request"))
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound());
        }

        #endregion
    }
}
