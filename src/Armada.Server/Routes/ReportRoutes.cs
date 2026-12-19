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
    /// REST routes for reports and briefs (AG-5.10). Employees file them with file_report; people read them here.
    /// <see cref="ReportService"/> decides who may read which.
    /// </summary>
    public class ReportRoutes
    {
        #region Private-Members

        private const string _Tag = "Reports and briefs";
        private readonly DatabaseDriver _Database;
        private readonly ReportService _Reports;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="reports">Report service.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ReportRoutes(DatabaseDriver database, ReportService reports, JsonSerializerOptions jsonOptions)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Reports = reports ?? throw new ArgumentNullException(nameof(reports));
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

            app.Post("/api/v1/reports/enumerate", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
            {
                ReportEnumerateRequest query = RouteCalls.ReadBody<ReportEnumerateRequest>(req, _JsonOptions) ?? new ReportEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Reports.EnumerateAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => RouteCalls.Errors(api.WithTag(_Tag).WithSummary("Enumerate reports")
                .WithDescription("One page of the reports the caller may read, newest first. A report is filed by an employee's run and never changes: its kind (Status, Incident, Decision, Handoff, Brief), its health (Healthy, AtRisk, Unhealthy, Unknown), its audience (Manager, Chain, Owner), a title, a body, metrics, issues and decisions. A metric whose Counted is true was counted by Armada and links to its source; the others are the employee's own. Tenant admins read every report of the tenant; a person reads the reports of the organizations whose executive they may talk to, and a report for the owner only when it is theirs. Filters: Kind, Health, EmployeeId, BelowEmployeeId (the employee's subtree, without it) and the created-time range. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<ReportEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Report>>("One page of reports")));

            app.Get("/api/v1/reports/{id}", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
            {
                string? id = RouteParameters.Get(req, "id");
                Report? report = String.IsNullOrWhiteSpace(id) ? null : await _Database.Reports.ReadAsync(id.Trim(), req.Http.Token).ConfigureAwait(false);
                if (report == null || !await _Reports.CanReadAsync(ctx, report, req.Http.Token).ConfigureAwait(false)) throw new KeyNotFoundException("Report not found.");
                await _Reports.NameFilersAsync(new[] { report }, req.Http.Token).ConfigureAwait(false);
                return report;
            }), api => RouteCalls.Errors(api.WithTag(_Tag).WithSummary("Get a report")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Report ID (rpt_ prefix)"))
                .WithDescription("A report or a brief, with its metrics, issues and decisions. Not found when the caller may not read it."))
                .WithResponse(200, OpenApiJson.For<Report>("The report")));
        }

        #endregion
    }
}
