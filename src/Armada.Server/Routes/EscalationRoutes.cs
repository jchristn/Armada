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
    /// REST routes for escalations and disputes. <see cref="ManagerEscalationService"/> and <see cref="DisputeService"/> decide who
    /// may see and answer one.
    /// </summary>
    public class EscalationRoutes
    {
        #region Private-Members

        private const string _Escalations = "Escalations";
        private const string _Disputes = "Disputes";
        private readonly ManagerEscalationService _EscalationService;
        private readonly DisputeService _DisputeService;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="escalations">Escalation service.</param>
        /// <param name="disputes">Dispute service.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public EscalationRoutes(ManagerEscalationService escalations, DisputeService disputes, JsonSerializerOptions jsonOptions)
        {
            _EscalationService = escalations ?? throw new ArgumentNullException(nameof(escalations));
            _DisputeService = disputes ?? throw new ArgumentNullException(nameof(disputes));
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

            app.Post("/api/v1/escalations/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                EscalationEnumerateRequest query = ReadBody<EscalationEnumerateRequest>(req) ?? new EscalationEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _EscalationService.EnumerateAsync(ctx, query, query.ToCriteria(), req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Escalations).WithSummary("Enumerate escalations")
                .WithDescription("One page of questions employees could not settle, newest first. One goes to the manager above its employee, which answers it or passes it up, until a person has it (Level Person). Status is Open, Answered or Cancelled. An administrator sees those of the tenant; anyone else sees the ones their work raised and those of the executives they own or belong to. Filters: Status, Level, EmployeeId (raised, holds or answered), LineageId, VoyageId, MissionId and the created-time range. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<EscalationEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Escalation>>("One page of escalations")));

            app.Get("/api/v1/escalations/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _EscalationService.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(_Escalations).WithSummary("Get an escalation")
                .WithDescription("Returns an escalation with its history, oldest step first, at most 100 steps: raised, passed up, timed out, answered.")))
                .WithResponse(200, OpenApiJson.For<EscalationDetail>("Escalation with its history")));

            app.Post("/api/v1/escalations/{id}/answer", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _EscalationService.AnswerAsync(ctx, RouteParameters.Get(req, "id"), ReadBody<EscalationAnswerRequest>(req) ?? new EscalationAnswerRequest(), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(_Escalations).WithSummary("Answer an escalation")
                .WithDescription("Answers with one of its options (Option, its number), with words (Answer) or with both. A signed-in person may answer one that a manager still holds; no token answers for a person. A mission that waits for it (AwaitingAnswer) starts again with the answer. 409 when it no longer waits."))
                .WithRequestBody(OpenApiJson.BodyFor<EscalationAnswerRequest>("The answer", true)))
                .WithResponse(200, OpenApiJson.For<Escalation>("The answered escalation"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("It no longer waits")));

            app.Post("/api/v1/escalations/{id}/pass-up", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _EscalationService.PassUpAsync(ctx, RouteParameters.Get(req, "id"), ReadBody<EscalationPassUpRequest>(req) ?? new EscalationPassUpRequest(), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(_Escalations).WithSummary("Pass an escalation up")
                .WithDescription("Sends an escalation that a manager holds one level up, with a Reason, and optionally with the question, the options and the recommendation rewritten. Above the root stands a person, and one that a person holds goes no further: 409."))
                .WithRequestBody(OpenApiJson.BodyFor<EscalationPassUpRequest>("Why, and what changes", true)))
                .WithResponse(200, OpenApiJson.For<Escalation>("The escalation at its next level"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("It no longer waits, or a person holds it")));

            app.Post("/api/v1/disputes/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                DisputeEnumerateRequest query = ReadBody<DisputeEnumerateRequest>(req) ?? new DisputeEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _DisputeService.EnumerateAsync(ctx, query, query.ToCriteria(), req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Disputes).WithSummary("Enumerate disputes")
                .WithDescription("One page of disputes, newest first. A dispute opens when a rejected finding is reopened, and goes to the lowest common manager of the two employees, then up to a person. Status is Open, Decided or Cancelled. Filters: Status, Level, EmployeeId (either side, the holder or the decider), LineageId, VoyageId, MissionId and the created-time range. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<DisputeEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Dispute>>("One page of disputes")));

            app.Get("/api/v1/disputes/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _DisputeService.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Finding(api.WithTag(_Disputes).WithSummary("Get a dispute")
                .WithDescription("Returns a dispute with both positions and their evidence, and its decision when it has one.")))
                .WithResponse(200, OpenApiJson.For<Dispute>("The dispute")));

            app.Post("/api/v1/disputes/{id}/decide", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _DisputeService.DecideAsync(ctx, RouteParameters.Get(req, "id"), ReadBody<DisputeDecisionRequest>(req) ?? new DisputeDecisionRequest(), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Finding(api.WithTag(_Disputes).WithSummary("Decide a dispute")
                .WithDescription("Decides a dispute once, with a Reason: Uphold (the finding stands), Overrule (it does not), AmendPlan or AmendSpecification. The decision binds both employees, and the same finding raised again is refused with DisputeDecided. Escalate passes it up from a manager; a person cannot."))
                .WithRequestBody(OpenApiJson.BodyFor<DisputeDecisionRequest>("The decision", true)))
                .WithResponse(200, OpenApiJson.For<Dispute>("The dispute"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("It no longer waits here. Data.Code is DisputeDecided when it was decided (HoldErrorDetail)")));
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
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Escalation ID (esc_ prefix)"));
        }

        private static OpenApiRouteMetadata Finding(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "ID of the disputed finding (fnd_ prefix)"));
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
