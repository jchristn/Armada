namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Scaffolding;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// New repositories (AG-6.16): scaffold a vessel, and preview it.
    /// </summary>
    public class VesselScaffoldRoutes
    {
        #region Private-Members

        private const string _Tag = "Vessels";
        private readonly VesselScaffoldService _Scaffolds;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="scaffolds">Scaffold service.</param>
        /// <param name="jsonOptions">JSON options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public VesselScaffoldRoutes(VesselScaffoldService scaffolds, JsonSerializerOptions jsonOptions)
        {
            _Scaffolds = scaffolds ?? throw new ArgumentNullException(nameof(scaffolds));
            _JsonOptions = jsonOptions ?? throw new ArgumentNullException(nameof(jsonOptions));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the routes.
        /// </summary>
        /// <param name="app">Webserver.</param>
        /// <param name="authenticate">Authentication callback.</param>
        /// <param name="authz">Authorization service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            ArgumentNullException.ThrowIfNull(app);
            ArgumentNullException.ThrowIfNull(authenticate);
            ArgumentNullException.ThrowIfNull(authz);

            app.Post("/api/v1/vessels/scaffold", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                VesselScaffoldRequest body = ReadBody(req);
                VesselScaffoldResult result = await _Scaffolds.ScaffoldAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = result.Outcome == VesselScaffoldOutcomeEnum.Registered ? 201 : result.Outcome == VesselScaffoldOutcomeEnum.Refused ? 400 : 202;
                if (result.Outcome != VesselScaffoldOutcomeEnum.Refused) return result;
                return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = result.Message, Data = result };
            }), api => Errors(api.WithTag(_Tag).WithSummary("Scaffold a vessel")
                .WithDescription("Starts a new project: the Admiral writes the first version of a repository from a template directory it offers (Template) or from nothing, creates the repository under Account with Visibility using its own credential (GitHub, or bare repositories under Scaffolding.LocalRepositoryRoot), pushes the first commit and registers it as a vessel in FleetId. With Instructions a mission writes the repository first, and it is created when the mission completes. A tenant admin may call it. 201 with the vessel, 202 when a mission writes it first, 400 with the problems when it cannot be done.")
                .WithRequestBody(OpenApiJson.BodyFor<VesselScaffoldRequest>("The repository", true)))
                .WithResponse(201, OpenApiJson.For<VesselScaffoldResult>("Created, pushed and registered"))
                .WithResponse(202, OpenApiJson.For<VesselScaffoldResult>("A mission writes it first, or (for an employee) a proposal was filed")));

            app.Post("/api/v1/vessels/scaffold/preview", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Scaffolds.PreviewAsync(ctx, ReadBody(req), req.Http.Token).ConfigureAwait(false)),
                api => Errors(api.WithTag(_Tag).WithSummary("Preview a vessel scaffold")
                .WithDescription("What scaffolding would do, without doing it: the request with its defaults, the host and the remote the repository would have, and the outcome (Registered, Scaffolding, Proposed or Refused) with the problems that refuse it.")
                .WithRequestBody(OpenApiJson.BodyFor<VesselScaffoldRequest>("The repository", true)))
                .WithResponse(200, OpenApiJson.For<VesselScaffoldPreview>("What scaffolding would do")));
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

        private VesselScaffoldRequest ReadBody(ApiRequest req)
        {
            string? text = req.Http.Request.DataAsString;
            if (String.IsNullOrWhiteSpace(text)) throw new ArgumentException("A JSON body with Name, Account and FleetId is required.");
            return JsonSerializer.Deserialize<VesselScaffoldRequest>(text, _JsonOptions) ?? throw new ArgumentException("A JSON body with Name, Account and FleetId is required.");
        }

        private static OpenApiRouteMetadata Errors(OpenApiRouteMetadata api)
        {
            return api
                .WithResponse(400, OpenApiJson.For<ApiErrorResponse>("The request is invalid, or it cannot be done; Data holds the result with its problems"))
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("A tenant admin may scaffold a vessel"));
        }

        #endregion
    }
}
