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
    /// REST read of a voyage's journey: every logical mission with every stage, run, rework and rescue in one answer, which
    /// the dashboard draws as a flowchart.
    /// </summary>
    public class VoyageFlowRoutes
    {
        #region Private-Members

        private readonly VoyageFlowService _Service;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="service">Reads journeys within the caller's scope.</param>
        /// <exception cref="ArgumentNullException">Thrown when service is null.</exception>
        public VoyageFlowRoutes(VoyageFlowService service)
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
            app.Get("/api/v1/voyages/{id}/flow", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return new ApiErrorResponse { Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized, Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required" };
                }

                VoyageFlow? flow = await _Service.ReadAsync(ctx, req.Parameters["id"], req.CancellationToken).ConfigureAwait(false);
                if (flow != null) return (object)flow;
                req.Http.Response.StatusCode = 404;
                return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Voyage not found" };
            },
            api => api
                .WithTag("Voyages")
                .WithSummary("Get a voyage's journey")
                .WithDescription("Every logical mission of the voyage, oldest first, in one answer: who asked for the voyage, and per mission its parent, branch strategy and stages, each stage as in GET /api/v1/missions/{id}/flow with its employee, status, runs, tokens, cost, reworks and verdict. A rescue stands with the mission it rescues. At most 300 stages, in whole missions (Truncated says when stages were left out, MissionCount counts every mission), and 50 runs per stage. Summaries only: briefs, instructions, diffs, logs and submissions have routes of their own. What was not recorded is null. Cost is null unless Weathertop pricing is on or the runtime reported one. A global admin sees every tenant, a tenant admin the tenant, a user their own voyages, as in GET /api/v1/voyages/{id}; missions the caller may not read are left out.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Voyage ID (vyg_ prefix)"))
                .WithResponse(200, OpenApiJson.For<VoyageFlow>("The journey"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));
        }

        #endregion
    }
}
