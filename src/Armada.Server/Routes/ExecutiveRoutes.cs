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
    /// REST routes for executives, the employees with an office, and for the people in their offices.
    /// <see cref="EmployeeService"/> changes the employee and <see cref="OfficeService"/> decides who is in an office.
    /// </summary>
    public class ExecutiveRoutes
    {
        private const string _Tag = "Executives";
        private readonly EmployeeService _Employees;
        private readonly OfficeService _Offices;
        private readonly ExecutiveCreationService _Creation;
        private readonly TurnReadinessReader _Readiness;
        private readonly JsonSerializerOptions _JsonOptions;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="employees">Employee service.</param>
        /// <param name="offices">Office service.</param>
        /// <param name="creation">Creates and previews executives.</param>
        /// <param name="readiness">Says whether an employee can answer the caller now.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ExecutiveRoutes(EmployeeService employees, OfficeService offices, ExecutiveCreationService creation, TurnReadinessReader readiness, JsonSerializerOptions jsonOptions)
        {
            _Employees = employees ?? throw new ArgumentNullException(nameof(employees));
            _Offices = offices ?? throw new ArgumentNullException(nameof(offices));
            _Creation = creation ?? throw new ArgumentNullException(nameof(creation));
            _Readiness = readiness ?? throw new ArgumentNullException(nameof(readiness));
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

            app.Post("/api/v1/executives/enumerate", req => EmployeeRoutes.HandleAsync(req, authenticate, authz, async ctx =>
            {
                string text = req.Http.Request.DataAsString;
                EmployeeEnumerateRequest query = String.IsNullOrWhiteSpace(text) ? new EmployeeEnumerateRequest() : JsonSerializer.Deserialize<EmployeeEnumerateRequest>(text, _JsonOptions) ?? new EmployeeEnumerateRequest();
                query.ApplyEmployeeQuerystring(key => QueryValueReader.Read(req.Query, key));
                query.HasOffice = true;
                EmployeeCriteria criteria = query.ToCriteria();
                // A member sees the executives it may talk to, as GET /executives/{id} does, and not every one of the tenant.
                if (!ctx.IsAdmin && !ctx.IsTenantAdmin) criteria.ConversableByUserId = ctx.UserId ?? "";
                return await _Employees.EnumerateAsync(ctx, query, criteria, req.Http.Token).ConfigureAwait(false);
            }), api => EmployeeRoutes.Errors(api.WithTag(_Tag).WithSummary("Enumerate executives")
                .WithDescription("One page of the executives the caller may see, newest first. An executive is an employee with an office, where people talk to it. The filters are those of POST /api/v1/employees/enumerate.")
                .WithRequestBody(OpenApiJson.BodyFor<EmployeeEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Employee>>("One page of executives")));

            // Before the route under {id}.
            app.Get("/api/v1/executives/templates", req => EmployeeRoutes.HandleAsync(req, authenticate, authz, _ => Task.FromResult<object>(new ExecutiveTemplateList { Templates = ExecutiveTemplateCatalog.All() })),
                api => EmployeeRoutes.Errors(api.WithTag(_Tag).WithSummary("List executive templates")
                .WithDescription("What an executive can be started from: a title, a description, instructions and a draft standing order, so that it also works when nobody talks to it. A template carries no authority. Send its Id as Template when you create an executive, or leave Template out to start blank."))
                .WithResponse(200, OpenApiJson.For<ExecutiveTemplateList>("Templates")));

            app.Post("/api/v1/executives/preview", req => EmployeeRoutes.HandleAsync(req, authenticate, authz, async ctx =>
                AuthorityRoutes.Answer(req, await _Creation.PreviewAsync(ctx, ReadCreate(req) ?? new ExecutiveCreateRequest(), req.Http.Token).ConfigureAwait(false), 200)),
                api => EmployeeRoutes.Errors(api.WithTag(_Tag).WithSummary("Preview an executive")
                .WithDescription("Says in plain words what the executive of this request could do without asking and what it would ask for, before it exists. Authority holds the starting point written out item by item. NotCovered and Containment say what Armada's authority does not reach. Captains says whether a captain it may use supports approval gating, which every executive needs. Writes nothing. Once it exists, preview it with POST /api/v1/employees/{id}/authority/preview.")
                .WithRequestBody(OpenApiJson.BodyFor<ExecutiveCreateRequest>("The executive, without a name if it has none yet", false)))
                .WithResponse(200, OpenApiJson.For<ExecutivePreview>("Preview")));

            app.Post("/api/v1/executives", req => EmployeeRoutes.HandleAsync(req, authenticate, authz, async ctx =>
            {
                ExecutiveCreateRequest body = ReadCreate(req) ?? throw new ArgumentException("A JSON body with Name is required.");
                return EmployeeRoutes.Written(req, await _Creation.CreateAsync(ctx, body, req.Http.Token).ConfigureAwait(false), 201);
            }), api => EmployeeRoutes.Errors(api.WithTag(_Tag).WithSummary("Create an executive")
                .WithDescription("Creates an executive with its authority, all or nothing. Only a signed-in person may, and one that gets authority takes a fresh elevation from every client. With no StartingPoint and no Authority it may do nothing without asking. StartingPoint is AskFirst (no authority), Dispatch (start work and choose pipelines and captains, inside Reach), RunATeam (adds Hire, Retune and Retire inside HeadcountLimit) or Ship (adds OpenPullRequest, or Land when ShipBy says so). A template brings a standing order: it is kept as a draft, or started with StartStandingOrder, and StandingOrder changes its fields. OwnerUserId is the caller unless an admin names somebody else. 409 with Data.Code TenantLimitExceeded when the plan allows no more executives or employees.")
                .WithRequestBody(OpenApiJson.BodyFor<ExecutiveCreateRequest>("The executive", true)))
                .WithResponse(201, OpenApiJson.For<Employee>("Created executive"))
                .WithResponse(409, EmployeeRoutes.Conflict()));

            app.Get("/api/v1/executives/{id}", req => EmployeeRoutes.HandleAsync(req, authenticate, authz, async ctx =>
                await ReadAsync(req, ctx).ConfigureAwait(false)),
                api => EmployeeRoutes.Errors(Id(api.WithTag(_Tag).WithSummary("Get an executive")
                .WithDescription("Returns one executive the caller may talk to, or any of the tenant for an admin. OwnerUserId is the person it answers to. The built-in executive has none until an admin names one: until then everyone in the tenant may talk to it, and its notices go to the tenant admins.")))
                .WithResponse(200, OpenApiJson.For<Employee>("Executive")));

            app.Get("/api/v1/executives/{id}/readiness", req => EmployeeRoutes.HandleAsync(req, authenticate, authz, async ctx =>
            {
                Employee employee = await _Offices.ReadConversableAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Employee not found.");
                TurnReadiness readiness = await _Readiness.ReadAsync(ctx, employee, QueryValueReader.Read(req.Query, "captainId"), req.Http.Token).ConfigureAwait(false);
                if (Boolean.TryParse(QueryValueReader.Read(req.Query, "includeCaptains"), out bool captains) && captains)
                    readiness.Captains = await _Readiness.ReadCaptainsAsync(ctx, employee, req.Http.Token).ConfigureAwait(false);
                return readiness;
            }), api => EmployeeRoutes.Errors(Id(api.WithTag(_Tag).WithSummary("Read whether an employee can answer now")
                .WithDescription("Says before a message is sent whether a captain can answer the caller. State is Ready, Busy (every captain that may answer is at its limit; a message is answered when one is free), Paused (held until UntilUtc), SignedOut (the login of its captains is signed out or turned off) or NoCaptain (no captain may answer this person). For the last two a message waits until somebody acts: CanChange says that the caller can, People names the administrators who can. Works for every employee the caller may talk to. With includeCaptains=true, Captains lists the captains the caller may choose for a conversation (active, visible to the caller, and able to hold approvals), each Ready, Busy, Paused or SignedOut, the soonest answer first.")
                .WithParameter(OpenApiParameterMetadata.Query("captainId", "The captain a conversation names; any captain the employee may use otherwise", false))
                .WithParameter(OpenApiParameterMetadata.Query("includeCaptains", "true lists the captains the caller may choose and whether each can answer now", false))))
                .WithResponse(200, OpenApiJson.For<TurnReadiness>("The readiness")));

            app.Put("/api/v1/executives/{id}", req => EmployeeRoutes.HandleAsync(req, authenticate, authz, async ctx =>
            {
                Employee executive = await ReadAsync(req, ctx).ConfigureAwait(false);
                EmployeeUpdateRequest body = EmployeeUpdateFieldPresence.Read(req.Http.Request.DataAsString, _JsonOptions);
                return EmployeeRoutes.Written(req, await _Employees.UpdateAsync(ctx, executive.Id, body, body, req.Http.Token).ConfigureAwait(false), 200);
            }), api => EmployeeRoutes.Errors(Id(api.WithTag(_Tag).WithSummary("Update an executive")
                .WithDescription("Changes the fields the body carries, by the rules of PUT /api/v1/employees/{id}. Only a signed-in person may change OwnerUserId or ParentEmployeeId. OwnerUserId names the person it answers to; once it has one, only that person, the members of its office and the tenant admins may talk to it.")
                .WithRequestBody(OpenApiJson.BodyFor<EmployeeUpdateRequest>("Fields to change", true))))
                .WithResponse(200, OpenApiJson.For<Employee>("Updated executive"))
                .WithResponse(409, EmployeeRoutes.Conflict()));

            app.Delete("/api/v1/executives/{id}", req => EmployeeRoutes.HandleAsync(req, authenticate, authz, async ctx =>
            {
                Employee executive = await ReadAsync(req, ctx).ConfigureAwait(false);
                return EmployeeRoutes.Written(req, await _Employees.RetireAsync(ctx, executive.Id, QueryValueReader.Read(req.Query, "successorId"), req.Http.Token).ConfigureAwait(false), 200);
            }), api => EmployeeRoutes.Errors(Id(api.WithTag(_Tag).WithSummary("Retire an executive")
                .WithDescription("Retires the executive. Its record and its conversations stay, and take no more messages. Its direct reports move to the successor. The built-in executive cannot be retired.")
                .WithParameter(OpenApiParameterMetadata.Query("successorId", "Employee that takes over the direct reports", false))))
                .WithResponse(200, OpenApiJson.For<Employee>("Retired executive"))
                .WithResponse(409, EmployeeRoutes.Conflict()));

            app.Post("/api/v1/executives/{id}/members/enumerate", req => EmployeeRoutes.HandleAsync(req, authenticate, authz, async ctx =>
                await _Offices.EnumerateMembersAsync(ctx, RouteParameters.Get(req, "id"), EnumerationRequestReader.Read(req, _JsonOptions), req.Http.Token).ConfigureAwait(false)),
                api => EmployeeRoutes.Errors(Id(api.WithTag(_Tag).WithSummary("Enumerate the members of an office")
                .WithDescription("One page of the people who may talk to the executive beside its owner and the tenant admins, oldest first, each with whether that person may approve.")
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false))))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<OfficeMember>>("One page of members")));

            app.Put("/api/v1/executives/{id}/members/{userId}", req => EmployeeRoutes.HandleAsync(req, authenticate, authz, async ctx =>
            {
                string text = req.Http.Request.DataAsString;
                OfficeMemberRequest body = String.IsNullOrWhiteSpace(text) ? new OfficeMemberRequest() : JsonSerializer.Deserialize<OfficeMemberRequest>(text, _JsonOptions) ?? new OfficeMemberRequest();
                return await _Offices.SetMemberAsync(ctx, RouteParameters.Get(req, "id"), RouteParameters.Get(req, "userId"), body.CanApprove, req.Http.Token).ConfigureAwait(false);
            }), api => EmployeeRoutes.Errors(Id(User(api.WithTag(_Tag).WithSummary("Add or change a member of an office")
                .WithDescription("Lets a person of the tenant talk to the executive and read the conversations shared in its office, or changes whether the person may approve. The executive's owner or a tenant admin.")
                .WithRequestBody(OpenApiJson.BodyFor<OfficeMemberRequest>("Whether the person may approve", false)))))
                .WithResponse(200, OpenApiJson.For<OfficeMember>("Member")));

            app.Delete("/api/v1/executives/{id}/members/{userId}", req => EmployeeRoutes.HandleAsync(req, authenticate, authz, async ctx =>
            {
                string userId = RouteParameters.Get(req, "userId");
                if (!await _Offices.RemoveMemberAsync(ctx, RouteParameters.Get(req, "id"), userId, req.Http.Token).ConfigureAwait(false))
                    throw new KeyNotFoundException("User " + userId + " is not a member of this office.");
                req.Http.Response.StatusCode = 204;
                return null!;
            }), api => EmployeeRoutes.Errors(Id(User(api.WithTag(_Tag).WithSummary("Remove a member from an office")
                .WithDescription("Takes the person out of the office. The person keeps the conversations they started, which take no more messages while the executive has an owner. The executive's owner or a tenant admin."))))
                .WithResponse(204, OpenApiResponseMetadata.NoContent()));
        }

        private ExecutiveCreateRequest? ReadCreate(ApiRequest req)
        {
            string text = req.Http.Request.DataAsString;
            return String.IsNullOrWhiteSpace(text) ? null : JsonSerializer.Deserialize<ExecutiveCreateRequest>(text, _JsonOptions);
        }

        private async Task<Employee> ReadAsync(ApiRequest req, AuthContext ctx)
        {
            string id = RouteParameters.Get(req, "id");
            return await _Offices.ReadAsync(ctx, id, req.Http.Token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Executive not found: " + id + ". List the executives to see their ids.");
        }

        private static OpenApiRouteMetadata Id(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Executive ID (emp_ prefix)"));
        }

        private static OpenApiRouteMetadata User(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("userId", "User ID (usr_ prefix)"));
        }
    }
}
