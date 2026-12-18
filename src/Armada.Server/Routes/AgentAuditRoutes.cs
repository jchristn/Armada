namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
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
    /// REST routes of the agent audit: what employees and peers did, for whom and with what result.
    /// </summary>
    public class AgentAuditRoutes
    {
        #region Private-Members

        private const string _Tag = "Audit";
        private readonly AgentAuditService _Audit;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="audit">Agent audit.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public AgentAuditRoutes(AgentAuditService audit, JsonSerializerOptions jsonOptions)
        {
            _Audit = audit ?? throw new ArgumentNullException(nameof(audit));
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
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            ArgumentNullException.ThrowIfNull(app);
            ArgumentNullException.ThrowIfNull(authenticate);
            ArgumentNullException.ThrowIfNull(authz);

            app.Post("/api/v1/audit/agents/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Audit.EnumerateAsync(ctx, ReadQuery(req, true), req.Http.Token).ConfigureAwait(false)),
                api => Errors(api.WithTag(_Tag).WithSummary("Enumerate agent acts")
                .WithDescription("One page of the calls employees and peers made, newest first. Calls that only read are left out unless IncludeReads is true. An administrator of the tenant sees the tenant, another person the acts done for them, and an employee its own and those of its reports. Filters: EmployeeId, UserId, TurnId, MissionId, LineageId, Tool, Decision (Allowed, NeedsApproval, Refused), Result (Started, Succeeded, Failed, NotPerformed), CreatedAfter and CreatedBefore. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<AgentActQuery>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<AgentAct>>("One page of acts")));

            // Before the route under {id}.
            app.Get("/api/v1/audit/agents/export", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                List<AgentAct> acts = await _Audit.ExportAsync(ctx, ReadQuery(req, false), req.Http.Token).ConfigureAwait(false);
                req.Http.Response.ContentType = "text/csv; charset=utf-8";
                req.Http.Response.Headers.Add("Content-Disposition", "attachment; filename=\"agent-acts.csv\"");
                await req.Http.Response.Send(AgentActCsv.Write(acts), req.Http.Token).ConfigureAwait(false);
                return null!;
            }), api => Errors(api.WithTag(_Tag).WithSummary("Export agent acts")
                .WithDescription("The acts the same filters select, as CSV with a header row, oldest first. At most " + AgentAuditService.MaxExportActs + " acts fit in one export: a filter that selects more answers 400, so narrow the time range and export in parts.")
                .WithParameter(OpenApiParameterMetadata.Query("employeeId", "Acts of this employee", false))
                .WithParameter(OpenApiParameterMetadata.Query("userId", "Acts done for this person", false))
                .WithParameter(OpenApiParameterMetadata.Query("turnId", "Acts of this turn", false))
                .WithParameter(OpenApiParameterMetadata.Query("missionId", "Acts of this mission's runs", false))
                .WithParameter(OpenApiParameterMetadata.Query("lineageId", "Acts of this lineage", false))
                .WithParameter(OpenApiParameterMetadata.Query("tool", "Calls of this tool", false))
                .WithParameter(OpenApiParameterMetadata.Query("decision", "Allowed, NeedsApproval or Refused", false))
                .WithParameter(OpenApiParameterMetadata.Query("result", "Started, Succeeded, Failed or NotPerformed", false))
                .WithParameter(OpenApiParameterMetadata.Query("includeReads", "Whether calls that only read are included (default false)", false))
                .WithParameter(OpenApiParameterMetadata.Query("createdAfter", "Calls after this time (UTC)", false))
                .WithParameter(OpenApiParameterMetadata.Query("createdBefore", "Calls before this time (UTC)", false)))
                .WithResponse(200, OpenApiResponses.Content("The acts as CSV", "text/csv")));

            app.Get("/api/v1/audit/agents/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                string id = RouteParameters.Get(req, "id");
                return await _Audit.ReadAsync(ctx, id, req.Http.Token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Agent act not found: " + id + ".");
            }), api => Errors(api.WithTag(_Tag).WithSummary("Get an agent act")
                .WithDescription("Returns one call of an employee or a peer.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Agent act ID (aga_ prefix)")))
                .WithResponse(200, OpenApiJson.For<AgentAct>("The act")));
        }

        #endregion

        #region Private-Methods

        private AgentActQuery ReadQuery(ApiRequest req, bool body)
        {
            string? text = body ? req.Http.Request.DataAsString : null;
            AgentActQuery query = String.IsNullOrWhiteSpace(text) ? new AgentActQuery() : JsonSerializer.Deserialize<AgentActQuery>(text, _JsonOptions) ?? new AgentActQuery();
            query.ApplyQuerystring(key => QueryValueReader.Read(req.Query, key));
            return query;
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

        private static OpenApiRouteMetadata Errors(OpenApiRouteMetadata api)
        {
            return api
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithResponse(403, OpenApiResponseMetadata.Forbidden())
                .WithResponse(404, OpenApiResponseMetadata.NotFound());
        }

        #endregion
    }
}
