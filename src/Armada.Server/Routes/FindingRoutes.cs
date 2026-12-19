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
    /// REST routes for findings. <see cref="FindingService"/> decides which ones a caller may see, answer and check. Findings are
    /// raised by employees, in a review or with the tool file_finding.
    /// </summary>
    public class FindingRoutes
    {
        #region Private-Members

        private const string _Tag = "Findings";
        private readonly FindingService _Findings;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="findings">Finding service.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public FindingRoutes(FindingService findings, JsonSerializerOptions jsonOptions)
        {
            _Findings = findings ?? throw new ArgumentNullException(nameof(findings));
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

            app.Post("/api/v1/findings/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                FindingEnumerateRequest query = ReadBody<FindingEnumerateRequest>(req) ?? new FindingEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Findings.EnumerateAsync(ctx, query, query.ToCriteria(), req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Enumerate findings")
                .WithDescription("One page of findings, newest first. A finding says what is wrong with a change, a plan, a specification, an employee's instructions, a report or a release, and is addressed to whoever made it. Its states: Open and Reopened (the addressee must answer), Answered (the author must check the answer), Disputed (a manager decides) and Closed. An administrator sees those of the tenant; anyone else sees those of the work that runs for them. Filters: Status (the state), SubjectKind, Severity, Disposition, EmployeeId (author or addressee), LineageId, VoyageId, MissionId, VesselId, UnsettledOnly (leaves out closed ones) and the created-time range. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<FindingEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Finding>>("One page of findings")));

            app.Get("/api/v1/findings/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Findings.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Get a finding")
                .WithDescription("Returns a finding with its history, oldest step first, at most 200 steps.")))
                .WithResponse(200, OpenApiJson.For<FindingDetail>("Finding with its history")));

            app.Post("/api/v1/findings/{id}/dispose", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Findings.DisposeAsync(ctx, RouteParameters.Get(req, "id"), ReadBody<FindingDisposeRequest>(req) ?? new FindingDisposeRequest(), req.Http.Token).ConfigureAwait(false)),
                api => Conflicts(Errors(Id(api.WithTag(_Tag).WithSummary("Answer a finding")
                .WithDescription("Answers an Open or Reopened finding: Fixed (with CommitHash, for a change), Rejected (with Reason), Deferred (with Reason; the backlog objective in ObjectiveId, or a new one) or Duplicate (with Reason and DuplicateOfFindingId). A non-blocking finding that is deferred or a duplicate closes at once. Every other answer waits for the author.")
                .WithRequestBody(OpenApiJson.BodyFor<FindingDisposeRequest>("The answer", true)))))
                .WithResponse(200, OpenApiJson.For<Finding>("The answered finding")));

            app.Post("/api/v1/findings/{id}/verify", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Findings.VerifyAsync(ctx, RouteParameters.Get(req, "id"), ReadBody<FindingVerifyRequest>(req) ?? new FindingVerifyRequest(), req.Http.Token).ConfigureAwait(false)),
                api => Conflicts(Errors(Id(api.WithTag(_Tag).WithSummary("Agree with the answer to a finding")
                .WithDescription("Closes an Answered finding. Evidence says what was checked.")
                .WithRequestBody(OpenApiJson.BodyFor<FindingVerifyRequest>("What was checked", false)))))
                .WithResponse(200, OpenApiJson.For<Finding>("The closed finding")));

            app.Post("/api/v1/findings/{id}/reopen", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Findings.ReopenAsync(ctx, RouteParameters.Get(req, "id"), ReadBody<FindingVerifyRequest>(req) ?? new FindingVerifyRequest(), req.Http.Token).ConfigureAwait(false)),
                api => Conflicts(Errors(Id(api.WithTag(_Tag).WithSummary("Object to the answer to a finding")
                .WithDescription("Needs Evidence: what is still wrong. A fixed or duplicate finding goes back to its addressee (Reopened). A rejected one, or a blocking one that was deferred, becomes a dispute (Disputed).")
                .WithRequestBody(OpenApiJson.BodyFor<FindingVerifyRequest>("What is still wrong", true)))))
                .WithResponse(200, OpenApiJson.For<Finding>("The reopened or disputed finding")));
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
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Finding ID (fnd_ prefix)"));
        }

        private static OpenApiRouteMetadata Conflicts(OpenApiRouteMetadata api)
        {
            return api.WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The finding is not in a state that allows it, or changed meanwhile"));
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
