namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes for an employee's desk and inbox (AG-5.3, AG-5.4). <see cref="DeskAccess"/> decides who may read them.
    /// </summary>
    public class DeskRoutes
    {
        #region Private-Members

        private const string _Tag = "Desks and inboxes";
        private readonly DatabaseDriver _Database;
        private readonly DeskService _Desks;
        private readonly EmployeeInboxService _Inbox;
        private readonly DeskAccess _Access;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="desks">Desk service.</param>
        /// <param name="inbox">Inbox service.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public DeskRoutes(DatabaseDriver database, DeskService desks, EmployeeInboxService inbox, JsonSerializerOptions jsonOptions)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Desks = desks ?? throw new ArgumentNullException(nameof(desks));
            _Inbox = inbox ?? throw new ArgumentNullException(nameof(inbox));
            _JsonOptions = jsonOptions ?? throw new ArgumentNullException(nameof(jsonOptions));
            _Access = new DeskAccess(database);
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

            app.Get("/api/v1/employees/{id}/desk", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
            {
                Employee employee = await ReadAsync(ctx, RouteParameters.Get(req, "id"), req).ConfigureAwait(false);
                return await _Desks.ReadAsync(employee, req.Http.Token).ConfigureAwait(false);
            }), api => RouteCalls.Errors(Id(api.WithTag(_Tag).WithSummary("Get an employee's desk")
                .WithDescription("The desk an executive or a manager keeps, built from the records and never from a model's recollection: its objectives, its team with what each member is doing and how much waits in their inboxes, the work its lineages have under way with who asked for it, the proposals and escalations that wait, what is frozen, its last wakes, the newest reports from below and its last brief, and its health with the reasons. Each list holds at most 25 entries; Truncated names the lists that had more. Stored, and rebuilt when a record it reads changed or after five minutes. Tenant admins, people who may talk to the organization's executive, and the runs of the employee and the managers above it may read it.")))
                .WithResponse(200, OpenApiJson.For<Desk>("The desk")));

            app.Post("/api/v1/employees/{id}/inbox/enumerate", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
            {
                Employee employee = await ReadAsync(ctx, RouteParameters.Get(req, "id"), req).ConfigureAwait(false);
                EmployeeInboxEnumerateRequest query = RouteCalls.ReadBody<EmployeeInboxEnumerateRequest>(req, _JsonOptions) ?? new EmployeeInboxEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Inbox.ReadIncomingAsync(employee.Id, query.ToCriteria(), query, req.Http.Token).ConfigureAwait(false);
            }), api => RouteCalls.Errors(Id(api.WithTag(_Tag).WithSummary("Enumerate an employee's inbox")
                .WithDescription("One page of what was filed for an employee: notes, assignments, consult tickets, finding notices, escalations and their answers, completion notices, and the place of each message a person sent it (the message itself stays in its conversation). Open items (Pending and Delivered) by default, urgent first and then oldest first; State lists the items in one state instead, newest first. Kind and Urgency filter. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<EmployeeInboxEnumerateRequest>("Paging and filters", false))))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<EmployeeInboxItem>>("One page of items")));
        }

        #endregion

        #region Private-Methods

        private async Task<Employee> ReadAsync(AuthContext caller, string? id, ApiRequest req)
        {
            return await _Access.FindAsync(caller, id, req.Http.Token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Employee not found.");
        }

        private static OpenApiRouteMetadata Id(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Employee ID (emp_ prefix) or name"));
        }

        #endregion
    }
}
