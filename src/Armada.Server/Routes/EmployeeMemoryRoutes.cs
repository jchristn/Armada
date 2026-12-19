namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes for an employee's memory (AG-5.1, AG-5.18): its own notes, the team notes it writes as a manager and the
    /// organization notes it writes as the root. <see cref="EmployeeMemoryService"/> decides who reads and writes what.
    /// </summary>
    public class EmployeeMemoryRoutes
    {
        #region Private-Members

        private const string _Tag = "Employee memory";
        private readonly EmployeeMemoryService _Memory;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="memory">Employee memory service.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public EmployeeMemoryRoutes(EmployeeMemoryService memory, JsonSerializerOptions jsonOptions)
        {
            _Memory = memory ?? throw new ArgumentNullException(nameof(memory));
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

            app.Get("/api/v1/employees/{id}/memory", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                EmployeeMemoryEnumerateRequest query = new EmployeeMemoryEnumerateRequest();
                query.ApplyEmployeeMemoryQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Memory.EnumerateAsync(ctx, RouteParameters.Get(req, "id"), query, query.Reads == true, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("List an employee's notes")
                .WithDescription("One page of the notes that belong to the employee: its own (memoryScope Employee), the team notes it wrote as a manager (Team) and the organization notes it wrote as the root (Organization). With reads=true also what its runs read: the notes of everyone below it, its managers' team notes and its organization's notes. Ordered by salience, then newest. Filters: memoryScope, pinned, key, lineageId, search, type, topic, topicContains, summaryContains, minSalience, vesselId and the created-time range.")
                .WithPaging()
                .WithParameter(OpenApiParameterMetadata.Query("reads", "true to add what the employee's runs read", false, OpenApiSchemaMetadata.Boolean()))
                .WithParameter(OpenApiParameterMetadata.Query("memoryScope", "Employee, Team or Organization", false))
                .WithParameter(OpenApiParameterMetadata.Query("pinned", "true for pinned notes only, false for unpinned only", false, OpenApiSchemaMetadata.Boolean()))
                .WithParameter(OpenApiParameterMetadata.Query("key", "Exact stable key, for example lesson/build/vsl_x/rework", false))
                .WithParameter(OpenApiParameterMetadata.Query("lineageId", "Only notes written in this lineage", false))
                .WithParameter(OpenApiParameterMetadata.Query("search", "Case-insensitive text matched against content, topic, and tags", false))
                .WithParameter(OpenApiParameterMetadata.Query("type", "Memory type (Episodic, Semantic, Procedural)", false))
                .WithParameter(OpenApiParameterMetadata.Query("topic", "Exact topic (case-insensitive)", false))
                .WithParameter(OpenApiParameterMetadata.Query("vesselId", "Filter by vessel or source vessel ID", false))))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Memory>>("One page of notes")));

            app.Post("/api/v1/employees/{id}/memory/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                EmployeeMemoryEnumerateRequest query = ReadBody<EmployeeMemoryEnumerateRequest>(req) ?? new EmployeeMemoryEnumerateRequest();
                query.ApplyEmployeeMemoryQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Memory.EnumerateAsync(ctx, RouteParameters.Get(req, "id"), query, query.Reads == true, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Enumerate an employee's notes")
                .WithDescription("The same page as GET /api/v1/employees/{id}/memory, with its filters in the body.")
                .WithRequestBody(OpenApiJson.BodyFor<EmployeeMemoryEnumerateRequest>("Filters and paging", false))))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Memory>>("One page of notes")));

            app.Post("/api/v1/employees/{id}/memory", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                MemoryNoteRequest body = ReadBody<MemoryNoteRequest>(req) ?? throw new ArgumentException("A note is required.");
                Memory note = await _Memory.CreateAsync(ctx, RouteParameters.Get(req, "id"), body, req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = note.Version == 1 ? 201 : 200;
                return note;
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Write a note")
                .WithDescription("Writes a note into the employee's memory. memoryScope is Employee (default), Team (the employee must have direct reports) or Organization (the employee must be a root). A note with a key the employee already has in that scope replaces it; give expectedVersion to replace only the version you read. pinned puts it in the pinned set every prompt of the employees that read it carries, refused with MemoryPinLimit when the set is full. A run writes only its own notes, never from a private conversation (MemoryPrivateConversation), and never pins a note from untrusted content (MemoryNotAllowed).")
                .WithRequestBody(OpenApiJson.BodyFor<MemoryNoteRequest>("The note", true))))
                .WithResponse(201, OpenApiJson.For<Memory>("The note"))
                .WithResponse(200, OpenApiJson.For<Memory>("The note it replaced, with its new version"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Data.Code MemoryVersionConflict or MemoryPinLimit (MemoryRefusalDetail)")));

            app.Get("/api/v1/employees/{id}/memory/{memoryId}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await ReadOwnAsync(ctx, req).ConfigureAwait(false)),
                api => Errors(MemoryId(Id(api.WithTag(_Tag).WithSummary("Get a note")
                .WithDescription("Returns one note of the employee, with who wrote it, in which lineage, for which member and whether it came from untrusted content."))))
                .WithResponse(200, OpenApiJson.For<Memory>("The note")));

            app.Put("/api/v1/employees/{id}/memory/{memoryId}", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                MemoryNoteRequest body = ReadBody<MemoryNoteRequest>(req) ?? throw new ArgumentException("The changes are required.");
                Memory current = await ReadOwnAsync(ctx, req).ConfigureAwait(false);
                return await _Memory.UpdateAsync(ctx, current.Id, body, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(MemoryId(Id(api.WithTag(_Tag).WithSummary("Change a note")
                .WithDescription("Changes the fields given and leaves the others. expectedVersion is required: a note that changed after you read it is refused with MemoryVersionConflict and Data.CurrentVersion. Pinning follows the rules of writing a note; a manager above the owner may pin any of its notes.")
                .WithRequestBody(OpenApiJson.BodyFor<MemoryNoteRequest>("The changes and expectedVersion", true)))))
                .WithResponse(200, OpenApiJson.For<Memory>("The note"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Data.Code MemoryVersionConflict or MemoryPinLimit (MemoryRefusalDetail)")));

            app.Delete("/api/v1/employees/{id}/memory/{memoryId}", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                Memory current = await ReadOwnAsync(ctx, req).ConfigureAwait(false);
                await _Memory.DeleteAsync(ctx, current.Id, req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 204;
                return null;
            }), api => Errors(MemoryId(Id(api.WithTag(_Tag).WithSummary("Delete a note")
                .WithDescription("Deletes one note of the employee."))))
                .WithResponse(204, OpenApiResponseMetadata.NoContent()));
        }

        #endregion

        #region Private-Methods

        private async Task<Memory> ReadOwnAsync(AuthContext ctx, ApiRequest req)
        {
            string employeeId = RouteParameters.Get(req, "id");
            string memoryId = RouteParameters.Get(req, "memoryId");
            Memory? note = await _Memory.ReadAsync(ctx, memoryId, req.Http.Token).ConfigureAwait(false);
            if (note == null || note.MemoryScope == MemoryScopeEnum.Tenant || !String.Equals(note.EmployeeId, employeeId, StringComparison.Ordinal))
                throw new KeyNotFoundException("Note not found: " + memoryId);
            return note;
        }

        private static async Task<object?> HandleAsync(ApiRequest req, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz, Func<AuthContext, Task<object?>> body)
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
            catch (MemoryRefusedException ex)
            {
                req.Http.Response.StatusCode = ex.StatusCode;
                return new ApiErrorResponse
                {
                    Error = RouteErrorMapper.ResultFor(ex.StatusCode),
                    Message = ex.Message,
                    Data = new MemoryRefusalDetail { Code = ex.Code, CurrentVersion = ex.CurrentVersion }
                };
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
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Employee ID (emp_ prefix)"));
        }

        private static OpenApiRouteMetadata MemoryId(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("memoryId", "Note ID (mem_ prefix)"));
        }

        private static OpenApiRouteMetadata Errors(OpenApiRouteMetadata api)
        {
            return api
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed. Data.Code is MemoryNotAllowed or MemoryPrivateConversation (MemoryRefusalDetail)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound());
        }

        #endregion
    }
}
