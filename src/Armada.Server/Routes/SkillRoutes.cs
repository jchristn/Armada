namespace Armada.Server.Routes
{
    using System;
    using System.Diagnostics;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.OpenApi;

    /// <summary>
    /// REST API routes for the skills directory.
    /// </summary>
    public class SkillRoutes
    {
        private readonly DatabaseDriver _database;
        private readonly SkillService _skills;
        private readonly EmployeeSkillService _employeeSkills;
        private readonly JsonSerializerOptions _jsonOptions;
        private static readonly JsonSerializerOptions _bodyJsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new JsonStringEnumConverter() }
        };

        /// <summary>
        /// Instantiate.
        /// </summary>
        public SkillRoutes(DatabaseDriver database, JsonSerializerOptions jsonOptions)
        {
            _database = database ?? throw new ArgumentNullException(nameof(database));
            _jsonOptions = jsonOptions ?? throw new ArgumentNullException(nameof(jsonOptions));
            _skills = new SkillService(_database);
            _employeeSkills = new EmployeeSkillService(_database);
        }

        /// <summary>
        /// Register routes with the application.
        /// </summary>
        public void Register(
            Webserver app,
            Func<HttpContextBase, Task<AuthContext>> authenticate,
            IAuthorizationService authz)
        {
            app.Get("/api/v1/skills", async (ApiRequest req) =>
            {
                AuthContext? ctx = await AuthorizeAsync(req, authenticate, authz).ConfigureAwait(false);
                if (ctx == null) return BuildAuthError(req);

                SkillQuery query = new SkillQuery();
                ApplyQuerystringOverrides(req, query);
                ApplyReadScope(ctx, query);

                Stopwatch sw = Stopwatch.StartNew();
                EnumerationResult<Skill> result = await _database.Skills.EnumerateAsync(query).ConfigureAwait(false);
                result.TotalMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2);
                return result;
            },
            api => api
                .WithTag("Skills")
                .WithSummary("List skills")
                .WithDescription("Returns paginated skills scoped to the authenticated tenant.")
                .WithPaging()
                .WithParameter(OpenApiParameterMetadata.Query("category", "Optional category filter", false))
                .WithParameter(OpenApiParameterMetadata.Query("search", "Optional name/description search", false))
                .WithParameter(OpenApiParameterMetadata.Query("active", "Optional active-state filter", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Skill>>("Paginated skills")));

            app.Post("/api/v1/skills/enumerate", async (ApiRequest req) =>
            {
                AuthContext? ctx = await AuthorizeAsync(req, authenticate, authz).ConfigureAwait(false);
                if (ctx == null) return BuildAuthError(req);

                SkillQuery query = JsonSerializer.Deserialize<SkillQuery>(req.Http.Request.DataAsString, _bodyJsonOptions) ?? new SkillQuery();
                ApplyQuerystringOverrides(req, query);
                ApplyReadScope(ctx, query);

                Stopwatch sw = Stopwatch.StartNew();
                EnumerationResult<Skill> result = await _database.Skills.EnumerateAsync(query).ConfigureAwait(false);
                result.TotalMs = Math.Round(sw.Elapsed.TotalMilliseconds, 2);
                return result;
            },
            api => api
                .WithTag("Skills")
                .WithSummary("Enumerate skills")
                .WithRequestBody(OpenApiJson.BodyFor<SkillQuery>("Skill query", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Skill>>("Paginated skills")));

            app.Post("/api/v1/skills", async (ApiRequest req) =>
            {
                AuthContext? ctx = await AuthorizeAsync(req, authenticate, authz).ConfigureAwait(false);
                if (ctx == null) return BuildAuthError(req);

                Skill skill = JsonSerializer.Deserialize<Skill>(req.Http.Request.DataAsString, _bodyJsonOptions)
                    ?? throw new InvalidOperationException("Request body could not be deserialized as Skill.");
                return await MappedAsync(req, async () =>
                {
                    Skill created = await _skills.CreateAsync(ctx, skill, req.Http.Token).ConfigureAwait(false);
                    req.Http.Response.StatusCode = 201;
                    return created;
                }).ConfigureAwait(false);
            },
            api => api
                .WithTag("Skills")
                .WithSummary("Create a skill")
                .WithDescription("Creates a skill. Reach says who has it without attaching it: Tenant (the default, as before), Subtree (ReachEmployeeId and every employee below it) or Employee (ReachEmployeeId alone). Regular users create their own user-specific skills; admins create tenant-wide ones. An employee's run writes skills for employees below it only, with reach Subtree or Employee.")
                .WithRequestBody(OpenApiJson.BodyFor<Skill>("Skill", true))
                .WithResponse(201, OpenApiJson.For<Skill>("Created skill"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed")));

            app.Get("/api/v1/skills/{id}", async (ApiRequest req) =>
            {
                AuthContext? ctx = await AuthorizeAsync(req, authenticate, authz).ConfigureAwait(false);
                if (ctx == null) return BuildAuthError(req);

                Skill? skill = await _database.Skills.ReadAsync(req.Parameters["id"], BuildScopedReadQuery(ctx)).ConfigureAwait(false);
                if (skill == null || !ScopedVisibility.CanView(ctx, skill.Scope, skill.TenantId, skill.UserId))
                {
                    req.Http.Response.StatusCode = 404;
                    return new ApiErrorResponse { Error = ApiResultEnum.NotFound, Message = "Skill not found" };
                }
                return skill;
            },
            api => api
                .WithTag("Skills")
                .WithSummary("Get a skill")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Skill ID (skl_ prefix)"))
                .WithResponse(200, OpenApiJson.For<Skill>("Skill"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Put("/api/v1/skills/{id}", async (ApiRequest req) =>
            {
                AuthContext? ctx = await AuthorizeAsync(req, authenticate, authz).ConfigureAwait(false);
                if (ctx == null) return BuildAuthError(req);

                Skill incoming = JsonSerializer.Deserialize<Skill>(req.Http.Request.DataAsString, _bodyJsonOptions)
                    ?? throw new InvalidOperationException("Request body could not be deserialized as Skill.");
                return await MappedAsync(req, async () => await _skills.UpdateAsync(ctx, req.Parameters["id"], incoming, req.Http.Token).ConfigureAwait(false)).ConfigureAwait(false);
            },
            api => api
                .WithTag("Skills")
                .WithSummary("Update a skill")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Skill ID (skl_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<Skill>("Skill", true))
                .WithResponse(200, OpenApiJson.For<Skill>("Updated skill"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Delete("/api/v1/skills/{id}", async (ApiRequest req) =>
            {
                AuthContext? ctx = await AuthorizeAsync(req, authenticate, authz).ConfigureAwait(false);
                if (ctx == null) return BuildAuthError(req);

                return await MappedAsync(req, async () =>
                {
                    await _skills.DeleteAsync(ctx, req.Parameters["id"], req.Http.Token).ConfigureAwait(false);
                    req.Http.Response.StatusCode = 204;
                    return null;
                }).ConfigureAwait(false);
            },
            api => api
                .WithTag("Skills")
                .WithSummary("Delete a skill")
                .WithDescription("Deletes a skill and takes it off every employee it is attached to.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Skill ID (skl_ prefix)"))
                .WithResponse(204, OpenApiResponseMetadata.NoContent())
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/employees/{id}/skills", async (ApiRequest req) =>
            {
                AuthContext? ctx = await AuthorizeAsync(req, authenticate, authz).ConfigureAwait(false);
                if (ctx == null) return BuildAuthError(req);
                return await MappedAsync(req, async () => await _employeeSkills.ReadAsync(ctx, req.Parameters["id"], req.Http.Token).ConfigureAwait(false)).ConfigureAwait(false);
            },
            api => api
                .WithTag("Skills")
                .WithSummary("Get the skills of an employee")
                .WithDescription("The skills attached to an employee, and the skills whose reach (Subtree or Employee) takes them to it. Both reach its prompt beside the project profile's skills, and its Agent Card.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Employee ID (emp_ prefix)"))
                .WithResponse(200, OpenApiJson.For<EmployeeSkills>("The employee's skills"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Put("/api/v1/employees/{id}/skills", async (ApiRequest req) =>
            {
                AuthContext? ctx = await AuthorizeAsync(req, authenticate, authz).ConfigureAwait(false);
                if (ctx == null) return BuildAuthError(req);
                EmployeeSkillsRequest body = String.IsNullOrWhiteSpace(req.Http.Request.DataAsString)
                    ? throw new ArgumentException("A JSON body with Skills (skill IDs or names) is required.")
                    : JsonSerializer.Deserialize<EmployeeSkillsRequest>(req.Http.Request.DataAsString, _bodyJsonOptions) ?? new EmployeeSkillsRequest();
                return await MappedAsync(req, async () => await _employeeSkills.SetAsync(ctx, req.Parameters["id"], body, req.Http.Token).ConfigureAwait(false)).ConfigureAwait(false);
            },
            api => api
                .WithTag("Skills")
                .WithSummary("Set the skills of an employee")
                .WithDescription("Replaces the skills attached to an employee with the ones named (IDs or names, at most 64). An empty list takes them all off. A person who may edit the employee sets them, and so does the run of an employee above it.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Employee ID (emp_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<EmployeeSkillsRequest>("Skills to attach", true))
                .WithResponse(200, OpenApiJson.For<EmployeeSkills>("The employee's skills"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));
        }

        private static async Task<object?> MappedAsync(ApiRequest req, Func<Task<object?>> body)
        {
            try
            {
                return await body().ConfigureAwait(false);
            }
            catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
            {
                return RouteErrorMapper.ToResponse(req, ex, 409);
            }
        }

        private static ApiErrorResponse BuildAuthError(ApiRequest req)
        {
            return new ApiErrorResponse
            {
                Error = req.Http.Response.StatusCode == 401 ? ApiResultEnum.NotAuthorized : ApiResultEnum.Forbidden,
                Message = req.Http.Response.StatusCode == 401 ? "Authentication required" : "You do not have permission to perform this action"
            };
        }

        private static async Task<AuthContext?> AuthorizeAsync(
            ApiRequest req,
            Func<HttpContextBase, Task<AuthContext>> authenticate,
            IAuthorizationService authz)
        {
            AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
            if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
            {
                req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                return null;
            }
            return ctx;
        }

        private static void ApplyQuerystringOverrides(ApiRequest req, SkillQuery query)
        {
            query.ApplyPagingQuerystring(key => QueryValueReader.Read(req.Query, key));
            query.Category = NormalizeEmpty(QueryValueReader.Read(req.Query, "category")) ?? query.Category;
            query.Search = NormalizeEmpty(QueryValueReader.Read(req.Query, "search")) ?? query.Search;
            if (TryParseNullableBool(QueryValueReader.Read(req.Query, "active"), out bool? active))
                query.Active = active;
        }

        private static void ApplyReadScope(AuthContext ctx, SkillQuery query)
        {
            // Visibility applies in the database before counting, so TotalRecords is exact for the caller.
            if (ctx.IsAdmin) return;
            query.TenantId = ctx.TenantId;
            query.RestrictToViewer = !ctx.IsTenantAdmin;
            query.ViewerUserId = ctx.IsTenantAdmin ? null : ctx.UserId;
            query.UserId = null;
        }

        private static SkillQuery BuildScopedReadQuery(AuthContext ctx)
        {
            SkillQuery query = new SkillQuery();
            ApplyReadScope(ctx, query);
            return query;
        }

        private static bool TryParseNullableBool(string? value, out bool? result)
        {
            result = null;
            if (String.IsNullOrWhiteSpace(value)) return false;
            if (bool.TryParse(value, out bool parsed)) { result = parsed; return true; }
            if (value == "1") { result = true; return true; }
            if (value == "0") { result = false; return true; }
            return false;
        }

        private static string? NormalizeEmpty(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
