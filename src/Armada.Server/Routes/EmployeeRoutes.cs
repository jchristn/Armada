namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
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
    /// REST routes for employees, their revisions and duties, and the organization tree. <see cref="EmployeeService"/>
    /// decides what a caller may see and change. An employee the caller may not see answers 404, as one that does not exist.
    /// </summary>
    public class EmployeeRoutes
    {
        #region Private-Members

        private const string _Tag = "Employees";
        private const string _OrganizationTag = "Organization";
        private readonly EmployeeService _Employees;
        private readonly CaptainSelectionAccessService _Selections;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Public-Members

        /// <summary>
        /// Retirements that also close the employee's inbox and revoke its authority (AG-3.3). Null retires through the
        /// employee service alone.
        /// </summary>
        public TreeOperationService? Tree { get; set; } = null;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="employees">Employee service.</param>
        /// <param name="selections">Captain selection access, for the priority preview.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public EmployeeRoutes(EmployeeService employees, CaptainSelectionAccessService selections, JsonSerializerOptions jsonOptions)
        {
            _Employees = employees ?? throw new ArgumentNullException(nameof(employees));
            _Selections = selections ?? throw new ArgumentNullException(nameof(selections));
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

            app.Post("/api/v1/employees", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                EmployeeCreateRequest body = ReadBody<EmployeeCreateRequest>(req) ?? throw new ArgumentException("A JSON body with Name is required.");
                EmployeeWriteResult result = await _Employees.CreateAsync(ctx, body.ToEmployee(), body, req.Http.Token).ConfigureAwait(false);
                return Written(req, result, 201);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Create an employee")
                .WithDescription("Creates an employee in the caller's tenant, with revision 1. Name is required. ParentEmployeeId is its manager; without one it is a root that answers to OwnerUserId, by default the caller. With no Duties it gets General, and with no PromptTemplateName the template of its first duty. A caller who is no admin creates a user-specific employee. Reason and Evidence are kept on the revision.")
                .WithRequestBody(OpenApiJson.BodyFor<EmployeeCreateRequest>("The employee", true)))
                .WithResponse(201, OpenApiJson.For<Employee>("Created employee"))
                .WithResponse(409, Conflict()));

            app.Post("/api/v1/employees/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                EmployeeEnumerateRequest query = ReadBody<EmployeeEnumerateRequest>(req) ?? new EmployeeEnumerateRequest();
                query.ApplyEmployeeQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Employees.EnumerateAsync(ctx, query, query.ToCriteria(), req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Enumerate employees")
                .WithDescription("One page of the employees the caller may see, newest first. Filters: Status (Active, Frozen or Retired), ExcludeRetired, Duty, ParentEmployeeId (direct reports), Shared, HasOffice, IsBuiltIn and the created-time range. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<EmployeeEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Employee>>("One page of employees")));

            // Before the routes under {id}: an employee may be named like one of them.
            app.Get("/api/v1/employees/by-name/{name}", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                string name = RouteParameters.Get(req, "name");
                return await _Employees.ReadByNameAsync(ctx, name, req.Http.Token).ConfigureAwait(false) ?? throw Missing(name);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Get an employee by name")
                .WithDescription("Returns the employee of the caller's tenant with this name, retired ones included, because a name stays taken.")
                .WithParameter(OpenApiParameterMetadata.Path("name", "Employee name")))
                .WithResponse(200, OpenApiJson.For<Employee>("Employee")));

            app.Get("/api/v1/employees/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await ReadAsync(req, ctx).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Get an employee")
                .WithDescription("Returns one employee.")))
                .WithResponse(200, OpenApiJson.For<Employee>("Employee")));

            app.Put("/api/v1/employees/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                EmployeeUpdateRequest body = EmployeeUpdateFieldPresence.Read(req.Http.Request.DataAsString, _JsonOptions);
                EmployeeWriteResult result = await _Employees.UpdateAsync(ctx, RouteParameters.Get(req, "id"), body, body, req.Http.Token).ConfigureAwait(false);
                return Written(req, result, 200);
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Update an employee")
                .WithDescription("Changes the fields the body carries and keeps the rest. Null or an empty string clears ParentEmployeeId (the employee becomes a root) and DefaultCaptainId; null clears SelectionStrategy, FirstResponseTimeoutMs, StageBudgetMinutes, OverrunAction and TurnSettings; an empty string clears Title and Description; an empty list clears CaptainPriorities and Ladder. A change to the definition writes a revision, with Reason and Evidence. A change to the name, title, scope or place in the tree does not. Only a signed-in person may send OwnerUserId, or move an executive.")
                .WithRequestBody(OpenApiJson.BodyFor<EmployeeUpdateRequest>("Fields to change", true))))
                .WithResponse(200, OpenApiJson.For<Employee>("Updated employee"))
                .WithResponse(409, Conflict()));

            app.Delete("/api/v1/employees/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                if (Tree != null)
                {
                    RetireRequest retire = new RetireRequest { SuccessorId = QueryValueReader.Read(req.Query, "successorId") };
                    return (await Tree.RetireAsync(ctx, RouteParameters.Get(req, "id"), retire, req.Http.Token).ConfigureAwait(false)).Employee!;
                }

                EmployeeWriteResult result = await _Employees.RetireAsync(ctx, RouteParameters.Get(req, "id"), QueryValueReader.Read(req.Query, "successorId"), req.Http.Token).ConfigureAwait(false);
                return Written(req, result, 200);
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Retire an employee")
                .WithDescription("Retires the employee. The record, its revisions and its history stay, and its name stays taken. Its direct reports move to the successor, or to its manager when none is named, its open inbox items close as Cancelled and its authority is revoked. A built-in employee cannot be retired. POST /api/v1/employees/{id}/retire does the same with a reason, and its preview shows what it would do.")
                .WithParameter(OpenApiParameterMetadata.Query("successorId", "Employee that takes over the direct reports", false))))
                .WithResponse(200, OpenApiJson.For<Employee>("Retired employee"))
                .WithResponse(409, Conflict()));

            app.Get("/api/v1/employees/{id}/duties", req => HandleAsync(req, authenticate, authz, async ctx =>
                new EmployeeDuties(await ReadAsync(req, ctx).ConfigureAwait(false))),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Get an employee's duties")
                .WithDescription("Returns each duty with what Armada expects of a stage that carries it: what it submits, the sections of its result, and the Armada tools it may call. Change the duties with PUT on the employee.")))
                .WithResponse(200, OpenApiJson.For<EmployeeDuties>("Duties")));

            app.Get("/api/v1/employees/{id}/track-record", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                string id = RouteParameters.Get(req, "id");
                return await _Employees.ReadTrackRecordAsync(ctx, id, req.Http.Token).ConfigureAwait(false) ?? throw Missing(id);
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Get an employee's track record")
                .WithDescription("Returns the employee's work per duty, captain, model and revision, with exact counts and the same counts weighted by age; the findings it raised on real work and its precision (findings upheld over findings raised); and, for an employee that verifies, how well it catches seeded defects: the detection rate (seeded defects reported over seeded defects present) and the false positive rate (clean changes reported as defective over clean changes reviewed) for each duty, captain, model and revision. Every rate carries its counts and its 95 percent interval. Detection is empty until the battery has measured the employee; see POST /api/v1/battery/reviewer-runs.")))
                .WithResponse(200, OpenApiJson.For<EmployeeTrackRecordReport>("Track record")));

            app.Post("/api/v1/employees/{id}/revisions/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                string id = RouteParameters.Get(req, "id");
                EnumerationQuery query = EnumerationRequestReader.Read(req, _JsonOptions);
                return await _Employees.EnumerateRevisionsAsync(ctx, id, query, req.Http.Token).ConfigureAwait(false) ?? throw Missing(id);
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Enumerate an employee's revisions")
                .WithDescription("One page of the employee's revisions, newest first, each with its author, origin, reason and the whole definition.")
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging, order and created-time range", false))))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<EmployeeRevision>>("One page of revisions")));

            app.Get("/api/v1/employees/{id}/revisions/{number}", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                string id = RouteParameters.Get(req, "id");
                int number = Number(req);
                return await _Employees.ReadRevisionAsync(ctx, id, number, req.Http.Token).ConfigureAwait(false)
                    ?? throw new KeyNotFoundException("Employee " + id + " has no revision " + number + ".");
            }), api => Errors(RevisionNumber(Id(api.WithTag(_Tag).WithSummary("Get a revision")
                .WithDescription("Returns one revision of the employee by its number."))))
                .WithResponse(200, OpenApiJson.For<EmployeeRevision>("Revision")));

            app.Post("/api/v1/employees/{id}/revisions/{number}/rollback", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                EmployeeChangeNote? note = ReadBody<EmployeeChangeNote>(req);
                EmployeeWriteResult result = await _Employees.RollbackAsync(ctx, RouteParameters.Get(req, "id"), Number(req), note, req.Http.Token).ConfigureAwait(false);
                return Written(req, result, 200);
            }), api => Errors(RevisionNumber(Id(api.WithTag(_Tag).WithSummary("Roll an employee back")
                .WithDescription("Makes the definition of an earlier revision the active one again, as a new revision. The name, title, scope and place in the tree stay as they are. 400 when that definition is in use already.")
                .WithRequestBody(OpenApiJson.BodyFor<EmployeeChangeNote>("Why, and the records that support it", false)))))
                .WithResponse(200, OpenApiJson.For<Employee>("Employee with the restored definition"))
                .WithResponse(409, Conflict()));

            app.Get("/api/v1/organization/tree", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                EnumerationQuery query = new EnumerationQuery(OrganizationTreeService.DefaultPageSize);
                query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                EnumerationResult<OrganizationTreeNode> trees = await _Employees.Tree.ReadTreesAsync(ctx, IncludeRetired(req), query, req.Http.Token).ConfigureAwait(false);
                await _Employees.Health.StampAsync(trees.Objects, DateTime.UtcNow, req.Http.Token).ConfigureAwait(false);
                return trees;
            }), api => Errors(Retired(api.WithTag(_OrganizationTag).WithSummary("Get the organization tree")
                .WithDescription("One page of the trees the caller may see, by the name of the root, each with everyone below it. A page counts trees. An employee whose manager the caller may not see stands at the top of a tree of its own. Health combines the latest report of an employee, when it is at most seven days old, with what Armada measured, and HealthReasons says why.")
                .WithPaging(100)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<OrganizationTreeNode>>("One page of trees")));

            app.Get("/api/v1/organization/tree/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                string id = RouteParameters.Get(req, "id");
                OrganizationTreeNode tree = await _Employees.Tree.ReadSubtreeAsync(ctx, id, IncludeRetired(req), req.Http.Token).ConfigureAwait(false) ?? throw Missing(id);
                await _Employees.Health.StampAsync(new List<OrganizationTreeNode> { tree }, DateTime.UtcNow, req.Http.Token).ConfigureAwait(false);
                return tree;
            }), api => Errors(Retired(Id(api.WithTag(_OrganizationTag).WithSummary("Get the tree below an employee")
                .WithDescription("Returns the employee with everyone below it that the caller may see."))))
                .WithResponse(200, OpenApiJson.For<OrganizationTreeNode>("The employee and its team")));

            app.Post("/api/v1/captain-selection/employee-priorities/preview", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                EmployeePriorityPreviewRequest body = ReadBody<EmployeePriorityPreviewRequest>(req) ?? new EmployeePriorityPreviewRequest();
                return await _Selections.PreviewEmployeePrioritiesAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag("Captain selection").WithSummary("Preview employee captain priorities")
                .WithDescription("For each captain priority of the employee (id or name), or of an unsaved CaptainPriorities list: how many captains match, how many of those may do the work now and how many are free, by the rules dispatch uses. SelectedIndex is the row dispatch would draw from. Duty decides which captains may do the work, by default the employee's first duty. Writes nothing.")
                .WithRequestBody(OpenApiJson.BodyFor<EmployeePriorityPreviewRequest>("Employee, optional unsaved priorities and scope", false)))
                .WithResponse(200, OpenApiJson.For<EmployeePriorityPreview>("Counts for each priority")));
        }

        #endregion

        #region Private-Methods

        internal static async Task<object> HandleAsync(ApiRequest req, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz, Func<AuthContext, Task<object>> body)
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

        private async Task<Employee> ReadAsync(ApiRequest req, AuthContext ctx)
        {
            string id = RouteParameters.Get(req, "id");
            return await _Employees.ReadAsync(ctx, id, req.Http.Token).ConfigureAwait(false) ?? throw Missing(id);
        }

        internal static object Written(ApiRequest req, EmployeeWriteResult result, int success)
        {
            if (result.Status == EmployeeWriteStatusEnum.Ok)
            {
                req.Http.Response.StatusCode = success;
                return result.Employee!;
            }

            int status = StatusOf(result);
            req.Http.Response.StatusCode = status;
            return new ApiErrorResponse
            {
                Error = RouteErrorMapper.ResultFor(status),
                Message = result.Message,
                Data = result.TreeRefusal.HasValue ? new OrganizationTreeErrorDetail { Code = result.TreeRefusal.Value.ToString() } : null
            };
        }

        private static int StatusOf(EmployeeWriteResult result)
        {
            switch (result.Status)
            {
                case EmployeeWriteStatusEnum.NotFound: return 404;
                case EmployeeWriteStatusEnum.Forbidden: return 403;
                case EmployeeWriteStatusEnum.Conflict: return 409;

                // A manager that is not there is a wrong value in the request. The other refusals depend on the tree.
                case EmployeeWriteStatusEnum.TreeRefused: return result.TreeRefusal == OrganizationTreeRefusalEnum.ManagerNotFound ? 400 : 409;
                default: return 400;
            }
        }

        private T? ReadBody<T>(ApiRequest req) where T : class
        {
            string? text = req.Http.Request.DataAsString;
            return String.IsNullOrWhiteSpace(text) ? null : JsonSerializer.Deserialize<T>(text, _JsonOptions);
        }

        private static int Number(ApiRequest req)
        {
            return Int32.TryParse(RouteParameters.Get(req, "number"), NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number
                : throw new ArgumentException("The revision number must be a whole number.");
        }

        private static bool IncludeRetired(ApiRequest req)
        {
            string? text = QueryValueReader.Read(req.Query, "includeRetired");
            if (String.IsNullOrEmpty(text)) return false;
            return Boolean.TryParse(text, out bool include) ? include : throw new ArgumentException("includeRetired must be true or false.");
        }

        private static KeyNotFoundException Missing(string employee)
        {
            return new KeyNotFoundException("Employee not found: " + employee + ". List the employees to see their names and ids.");
        }

        private static OpenApiRouteMetadata Id(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Employee ID (emp_ prefix)"));
        }

        private static OpenApiRouteMetadata RevisionNumber(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("number", "Revision number"));
        }

        private static OpenApiRouteMetadata Retired(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Query("includeRetired", "Whether retired employees are shown (default false)", false));
        }

        internal static OpenApiResponseMetadata Conflict()
        {
            return OpenApiJson.For<ApiErrorResponse>("The name is taken (Data: DuplicateEntityErrorDetail), the organization tree does not allow it (Data: OrganizationTreeErrorDetail), or the employee kept changing");
        }

        internal static OpenApiRouteMetadata Errors(OpenApiRouteMetadata api)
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
