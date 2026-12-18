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
    /// REST routes for organization manifests (export, preview, apply, revert), organization advice and the preview of who
    /// does each stage of a pipeline.
    /// </summary>
    public class OrganizationManifestRoutes
    {
        #region Private-Members

        private const string _Tag = "Organization";
        private const string _AdviceText = "Advice about the employees the caller may see: no work in 30 days (Idle), managers at their span limit (AtSpanLimit), two employees with the same definition (DuplicateDefinition), employees no captain may serve (NoCaptain) and Agent Cards that fail the lint (CardLint), each with a suggestion. Ordered by kind, then employee name. Changes nothing. A run of an employee sees its own subtree.";
        private readonly OrganizationManifestService _Manifests;
        private readonly OrganizationAdviceService _Advice;
        private readonly StageResolutionPreviewService _Stages;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="manifests">Organization manifest service.</param>
        /// <param name="advice">Organization advice service.</param>
        /// <param name="stages">Stage resolution preview service.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public OrganizationManifestRoutes(OrganizationManifestService manifests, OrganizationAdviceService advice, StageResolutionPreviewService stages, JsonSerializerOptions jsonOptions)
        {
            _Manifests = manifests ?? throw new ArgumentNullException(nameof(manifests));
            _Advice = advice ?? throw new ArgumentNullException(nameof(advice));
            _Stages = stages ?? throw new ArgumentNullException(nameof(stages));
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

            app.Get("/api/v1/organization/manifest", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                ManifestExportRequest request = new ManifestExportRequest { RootEmployeeId = QueryValueReader.Read(req.Query, "employeeId"), Name = QueryValueReader.Read(req.Query, "name") };
                return await _Manifests.ExportAsync(ctx, request, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Export the organization as a manifest")
                .WithDescription("Writes the employees the caller may see, or the subtree below one, as an organization manifest (YAML in Text): executives, employees, managers, duties, instructions, routing by captain and login name, and authority as requests. Built-in employees are named only as managers. Never writes secrets, secret grants, people or ids. See docs/ORG_MANIFESTS.md.")
                .WithParameter(OpenApiParameterMetadata.Query("employeeId", "Employee id or name at the top; omit for everyone", false))
                .WithParameter(OpenApiParameterMetadata.Query("name", "Name written in the manifest", false)))
                .WithResponse(200, OpenApiJson.For<ManifestExport>("The manifest")));

            app.Post("/api/v1/organization/manifest/apply/preview", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Manifests.PreviewAsync(ctx, ReadBody<ManifestApplyRequest>(req) ?? new ManifestApplyRequest(), req.Http.Token).ConfigureAwait(false)),
                api => Errors(api.WithTag(_Tag).WithSummary("Preview a manifest apply")
                .WithDescription("Says what applying the manifest would do: each create, change, move, retire, template and grant with its line, and the setup checklist. A manifest that does not validate comes back with Valid false and each error with its line. Writes nothing.")
                .WithRequestBody(OpenApiJson.BodyFor<ManifestApplyRequest>("The manifest and how to apply it", true)))
                .WithResponse(200, OpenApiJson.For<ManifestPlan>("The plan")));

            app.Post("/api/v1/organization/manifest/apply", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                ManifestApplyRequest body = ReadBody<ManifestApplyRequest>(req) ?? throw new ArgumentException("A JSON body with Manifest is required.");
                ManifestApply apply = await _Manifests.ApplyAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return apply;
            }), api => Errors(api.WithTag(_Tag).WithSummary("Apply a manifest")
                .WithDescription("Hires, changes, moves and retires employees as the manifest says, with revisions of origin Manifest, and records the apply so that a revert undoes it. Employees left out of the file are untouched. Ends with a setup checklist in the order to do it. GrantAuthority grants the authority the manifest asks for and takes a signed-in person with an elevation (PersonOnly). A run of an employee applies what its own authority covers and files the rest as one request in Needs You (ProposalId). A manifest that does not validate is refused with 400 and Data.Code ManifestInvalid, with each error and its line in Data.Errors.")
                .WithRequestBody(OpenApiJson.BodyFor<ManifestApplyRequest>("The manifest and how to apply it", true)))
                .WithResponse(201, OpenApiJson.For<ManifestApply>("The record of the apply, with the setup checklist")));

            app.Post("/api/v1/organization/manifest/applies/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                EnumerationQuery query = ReadBody<EnumerationQuery>(req) ?? new EnumerationQuery();
                query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                return await _Manifests.EnumerateAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithPaging().WithTag(_Tag).WithSummary("Enumerate manifest applies")
                .WithDescription("One page of the manifest applies of the caller's tenant, newest first, reverted ones included. The body is the shared EnumerationQuery; querystring values override it.")
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging and created-time filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<ManifestApply>>("One page of applies")));

            app.Get("/api/v1/organization/manifest/applies/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Manifests.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)
                    ?? throw new System.Collections.Generic.KeyNotFoundException("Manifest apply not found: " + RouteParameters.Get(req, "id") + ".")),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Get a manifest apply")
                .WithDescription("Returns a manifest apply with each step, what became of it and how a revert undoes it, and the setup checklist.")))
                .WithResponse(200, OpenApiJson.For<ManifestApply>("Manifest apply")));

            app.Post("/api/v1/organization/manifest/applies/{id}/revert", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Manifests.RevertAsync(ctx, RouteParameters.Get(req, "id"), ReadBody<ManifestRevertRequest>(req), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Revert a manifest apply")
                .WithDescription("Undoes the steps of the apply that ran, last first: retires the employees it hired, rolls back the definitions it changed, moves employees back, revokes what it granted and restores template text. A step whose employee or template changed again since is left as it is, with the reason (NotReverted). A signed-in person only (PersonOnly). Reverting twice is a 409.")
                .WithRequestBody(OpenApiJson.BodyFor<ManifestRevertRequest>("Why", false))))
                .WithResponse(200, OpenApiJson.For<ManifestApply>("The apply, with what the revert did to each step"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Reverted already")));

            app.Get("/api/v1/organization/advice", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                OrganizationAdviceQuery query = new OrganizationAdviceQuery();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Advice.ReadAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithPaging(100).WithTag(_Tag).WithSummary("List organization advice")
                .WithDescription(_AdviceText)
                .WithParameter(OpenApiParameterMetadata.Query("kind", "Idle, AtSpanLimit, DuplicateDefinition, NoCaptain or CardLint", false))
                .WithParameter(OpenApiParameterMetadata.Query("employeeId", "Only the subtree below this employee", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<OrganizationAdvice>>("One page of advice")));

            app.Post("/api/v1/organization/advice/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                OrganizationAdviceQuery query = ReadBody<OrganizationAdviceQuery>(req) ?? new OrganizationAdviceQuery();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Advice.ReadAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithPaging(100).WithTag(_Tag).WithSummary("Enumerate organization advice")
                .WithDescription("The POST form of the advice list. " + _AdviceText + " Querystring values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<OrganizationAdviceQuery>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<OrganizationAdvice>>("One page of advice")));

            app.Post("/api/v1/pipelines/{name}/resolution/preview", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Stages.PreviewAsync(ctx, RouteParameters.Get(req, "name"), ReadBody<StageResolutionPreviewRequest>(req), req.Http.Token).ConfigureAwait(false)),
                api => Errors(api.WithTag("Pipelines").WithSummary("Preview who does each stage of a pipeline")
                .WithDescription("Says who would do each stage if the pipeline were dispatched now, and why: the employee assigned, the one the stage names, the nearest employee with the duty below the employee that dispatches (by levels, then track record, then open work), a shared employee with the duty, or the built-in one. Writes nothing.")
                .WithParameter(OpenApiParameterMetadata.Path("name", "Pipeline name or id"))
                .WithRequestBody(OpenApiJson.BodyFor<StageResolutionPreviewRequest>("Whose dispatch, and what it assigns", false)))
                .WithResponse(200, OpenApiJson.For<StageResolutionPreview>("Who does each stage")));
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
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Manifest apply ID (mfa_ prefix)"));
        }

        private static OpenApiRouteMetadata Errors(OpenApiRouteMetadata api)
        {
            return api
                .WithResponse(400, OpenApiJson.For<ApiErrorResponse>("Bad request. Data.Code is ManifestInvalid, with Data.Errors, when the manifest does not validate"))
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed. Data.Code is PersonOnly when no token may do it (HoldErrorDetail)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound());
        }

        #endregion
    }
}
