namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Hiring;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// Employee template routes (AG-3.2): the tenant's templates and the library of role templates that ships with Armada.
    /// </summary>
    public class EmployeeTemplateRoutes
    {
        #region Private-Members

        private const string _Tag = "Employee Templates";
        private readonly EmployeeTemplateService _Templates;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="templates">Template service.</param>
        /// <param name="jsonOptions">JSON options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public EmployeeTemplateRoutes(EmployeeTemplateService templates, JsonSerializerOptions jsonOptions)
        {
            _Templates = templates ?? throw new ArgumentNullException(nameof(templates));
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

            app.Post("/api/v1/employee-templates", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                EmployeeTemplateRequest body = ReadBody<EmployeeTemplateRequest>(req) ?? throw new ArgumentException("A JSON body with Name, Title and Duties is required.");
                EmployeeTemplate created = await _Templates.CreateAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return created;
            }), api => Errors(api.WithTag(_Tag).WithSummary("Create an employee template")
                .WithDescription("Stores a job description for the tenant: title, duties, instructions, suggested skills, envelope and routing, and the role it usually reports to. Tenant admin. Name is unique in the tenant, built-in names included.")
                .WithRequestBody(OpenApiJson.BodyFor<EmployeeTemplateRequest>("The template", true)))
                .WithResponse(201, OpenApiJson.For<EmployeeTemplate>("Template"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The name is taken")));

            app.Post("/api/v1/employee-templates/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                EmployeeTemplateEnumerateRequest query = ReadBody<EmployeeTemplateEnumerateRequest>(req) ?? new EmployeeTemplateEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Templates.EnumerateAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Enumerate employee templates")
                .WithDescription("One page of the tenant's templates: the built-in ones (one for each built-in employee, Source BuiltIn) first, then the tenant's own. Filters: Source, Duty and the created-time range. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<EmployeeTemplateEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<EmployeeTemplate>>("One page of templates")));

            app.Post("/api/v1/employee-templates/import", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                EmployeeTemplateImportRequest body = ReadBody<EmployeeTemplateImportRequest>(req) ?? throw new ArgumentException("Send Markdown or LibraryName.");
                EmployeeTemplate created = await _Templates.ImportAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return created;
            }), api => Errors(api.WithTag(_Tag).WithSummary("Import an employee template")
                .WithDescription("Adds a template from a role file (markdown with front matter: role or title, slug or name, category, reports_to, duties, and optionally description, suggested_skills, suggested_envelope and suggested_tier; the body is the instructions), or from the library by LibraryName. A file that cannot be read is refused with the line that is wrong. Tenant admin.")
                .WithRequestBody(OpenApiJson.BodyFor<EmployeeTemplateImportRequest>("The file or the library name", true)))
                .WithResponse(201, OpenApiJson.For<EmployeeTemplate>("Template"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The name is taken")));

            app.Get("/api/v1/employee-templates/library", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                PagedQuery query = new PagedQuery();
                query.ApplyPagingQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Templates.EnumerateLibraryAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("List the template library")
                .WithDescription("The role templates that ship with Armada, in the order a whole company is hired in (each after the role it reports to), with Added set on the ones the tenant has added. Paging by maxResults, skip and continuationToken in the query string.")
                .WithParameter(OpenApiParameterMetadata.Query("maxResults", "Page size", false))
                .WithParameter(OpenApiParameterMetadata.Query("skip", "Rows to skip", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<EmployeeTemplateLibraryEntry>>("One page of the library")));

            app.Post("/api/v1/employee-templates/library/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                PagedQuery query = ReadBody<PagedQuery>(req) ?? new PagedQuery();
                query.ApplyPagingQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Templates.EnumerateLibraryAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Enumerate the template library")
                .WithDescription("The POST form of the library list: one page of the role templates that ship with Armada, in hiring order, with Added set on the ones the tenant has added.")
                .WithRequestBody(OpenApiJson.BodyFor<PagedQuery>("Paging", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<EmployeeTemplateLibraryEntry>>("One page of the library")));

            app.Get("/api/v1/employee-templates/library/{name}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Templates.ReadLibraryAsync(ctx, RouteParameters.Get(req, "name"), req.Http.Token).ConfigureAwait(false)
                    ?? throw new KeyNotFoundException("The library has no role '" + RouteParameters.Get(req, "name") + "'.")),
                api => Errors(api.WithTag(_Tag).WithSummary("Get a library template")
                .WithDescription("One library role with its whole file (Markdown).")
                .WithParameter(OpenApiParameterMetadata.Path("name", "Library name, for example software-engineer")))
                .WithResponse(200, OpenApiJson.For<EmployeeTemplateLibraryEntry>("Library entry")));

            app.Get("/api/v1/employee-templates/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Templates.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false) ?? throw NotFound(req)),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Get an employee template")
                .WithDescription("One template by id or name, built-in ones included.")))
                .WithResponse(200, OpenApiJson.For<EmployeeTemplate>("Template")));

            app.Put("/api/v1/employee-templates/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                EmployeeTemplateRequest body = ReadBody<EmployeeTemplateRequest>(req) ?? throw new ArgumentException("A JSON body is required.");
                return await _Templates.UpdateAsync(ctx, RouteParameters.Get(req, "id"), body, req.Http.Token).ConfigureAwait(false) ?? throw NotFound(req);
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Update an employee template")
                .WithDescription("Changes the fields sent; the others stay. A built-in template cannot change. Employees hired from it keep what they were given. Tenant admin.")
                .WithRequestBody(OpenApiJson.BodyFor<EmployeeTemplateRequest>("The fields to change", true))))
                .WithResponse(200, OpenApiJson.For<EmployeeTemplate>("Template"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The name is taken")));

            app.Delete("/api/v1/employee-templates/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Templates.DeleteAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false) ?? throw NotFound(req)),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Delete an employee template")
                .WithDescription("Removes a template of the tenant. A built-in one cannot be removed. Employees hired from it keep what they were given. Tenant admin.")))
                .WithResponse(200, OpenApiJson.For<EmployeeTemplate>("The removed template")));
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

        private static KeyNotFoundException NotFound(ApiRequest req)
        {
            return new KeyNotFoundException("Employee template not found: " + RouteParameters.Get(req, "id") + ". List the employee templates to see their names.");
        }

        private T? ReadBody<T>(ApiRequest req) where T : class
        {
            string? text = req.Http.Request.DataAsString;
            return String.IsNullOrWhiteSpace(text) ? null : JsonSerializer.Deserialize<T>(text, _JsonOptions);
        }

        private static OpenApiRouteMetadata Id(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Template ID (etp_ prefix) or name"));
        }

        private static OpenApiRouteMetadata Errors(OpenApiRouteMetadata api)
        {
            return api
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed: only a tenant admin changes templates"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound());
        }

        #endregion
    }
}
