namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Organization;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes for the company structure: preview and apply the reorganization of the built-in employees.
    /// </summary>
    public class CompanyStructureRoutes
    {
        private const string _Tag = "Organization";
        private readonly CompanyReorganizationService _Company;
        private readonly JsonSerializerOptions _JsonOptions;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="company">Company reorganization service.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public CompanyStructureRoutes(CompanyReorganizationService company, JsonSerializerOptions jsonOptions)
        {
            _Company = company ?? throw new ArgumentNullException(nameof(company));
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

            app.Get("/api/v1/organization/company-structure", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Company.PreviewAsync(ctx, req.Http.Token).ConfigureAwait(false)),
                api => Errors(api.WithTag(_Tag).WithSummary("Preview the company structure")
                .WithDescription("Says what reorganizing the built-in employees into the company structure (a CEO, VP Engineering with an Engineering Manager, VP Product) would change: each rename, new manager or employee, and move, and the Needs You item that asked about it (ProposalId, ProposalStatus; Declined when a person denied it). No steps (InPlace) means the tenant has it already. Writes nothing. See docs/ORGANIZATIONS.md."))
                .WithResponse(200, OpenApiJson.For<CompanyReorganizationPlan>("The plan")));

            app.Post("/api/v1/organization/company-structure/adopt", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Company.AdoptAsync(ctx, ReadBody<CompanyReorganizationRequest>(req), req.Http.Token).ConfigureAwait(false)),
                api => Errors(api.WithTag(_Tag).WithSummary("Reorganize into the company structure")
                .WithDescription("Moves the built-in employees into the company structure in place: they keep their ids, prompts, captain priorities, ladders, limits and history and take their new names (one a person renamed keeps its name), the managers are added, and everyone moves under its manager. Old names keep finding the employees. A tenant administrator who is a signed-in person (PersonOnly); a freeze on the tenant or the server refuses it with 409, and an employee under its own freeze keeps its name and place. DryRun says what would change. An open Needs You item about it is closed.")
                .WithRequestBody(OpenApiJson.BodyFor<CompanyReorganizationRequest>("DryRun and Reason", false)))
                .WithResponse(200, OpenApiJson.For<CompanyReorganizationPlan>("The plan, with what became of each step"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("A freeze holds the tenant or the server")));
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
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed. Data.Code is PersonOnly when no token may do it (HoldErrorDetail)"));
        }
    }
}
