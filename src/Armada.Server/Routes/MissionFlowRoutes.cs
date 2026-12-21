namespace Armada.Server.Routes
{
    using System;
    using System.Threading.Tasks;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.OpenApi;

    /// <summary>
    /// REST read of a mission's journey: every stage, run, rework and rescue of its logical mission in one answer, which
    /// the dashboard draws as a flowchart.
    /// </summary>
    public class MissionFlowRoutes
    {
        #region Private-Members

        private readonly MissionFlowService _Service;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="service">Reads journeys within the caller's scope.</param>
        /// <exception cref="ArgumentNullException">Thrown when service is null.</exception>
        public MissionFlowRoutes(MissionFlowService service)
        {
            _Service = service ?? throw new ArgumentNullException(nameof(service));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register routes with the application.
        /// </summary>
        /// <param name="app">Web server.</param>
        /// <param name="authenticate">Authenticator.</param>
        /// <param name="authz">Route authorization.</param>
        public void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            app.Get("/api/v1/missions/{id}/flow", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }

                MissionFlow? flow = await _Service.ReadAsync(ctx, req.Parameters["id"], req.CancellationToken).ConfigureAwait(false);
                if (flow != null) return (object)flow;
                req.Http.Response.StatusCode = 404;
                return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Mission not found" };
            },
            api => api
                .WithTag("Missions")
                .WithSummary("Get a mission's journey")
                .WithDescription("The journey of the logical mission, the same for every one of its stages: who asked for it, each stage (a mission of its own) with its employee, status, commit, size of the change, verdict and submission summary, each run of a stage with its captain, model, times, tokens and cost, the reworks and rescues, and the parent missions, child missions and other slices of its plan. At most 100 stages (Truncated says when there are more), 50 runs per stage and 50 links. Summaries only: briefs, instructions, diffs, logs and submissions have routes of their own. What was not recorded is null. Cost is null unless Weathertop pricing is on or the runtime reported one. A global admin sees every tenant, a tenant admin the tenant, a user their own missions, as in GET /api/v1/missions/{id}; missions the caller may not read are left out.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Mission ID (msn_ prefix), any stage of the journey"))
                .WithResponse(200, OpenApiJson.For<MissionFlow>("The journey"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));
        }

        #endregion
    }
}
