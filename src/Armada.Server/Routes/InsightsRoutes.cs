namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Insights;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes of Insights (AG-9.4). <see cref="InsightsService"/> holds each caller to what it may see.
    /// </summary>
    public class InsightsRoutes
    {
        #region Private-Members

        private const string _Tag = "Insights";
        private const string _Root = "/api/v1/insights";
        private const string _Numbers = " Every value carries its definition id, numerator, denominator, 95% interval where its kind has one, and the Withheld, Estimated and Unavailable flags; a rate over fewer than five is withheld, and a value with no data is unavailable with a reason, never zero. A tenant administrator sees the tenant, another person the organizations whose executive they may talk to, an employee its own subtree.";
        private readonly InsightsService _Insights;
        private readonly LineageService _Lineages;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="insights">Insights service.</param>
        /// <param name="lineages">Lineage service.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public InsightsRoutes(InsightsService insights, LineageService lineages, JsonSerializerOptions jsonOptions)
        {
            _Insights = insights ?? throw new ArgumentNullException(nameof(insights));
            _Lineages = lineages ?? throw new ArgumentNullException(nameof(lineages));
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

            app.Get(_Root + "/definitions", req => RouteCalls.HandleAsync(req, authenticate, authz, _ => Task.FromResult<object>(InsightsService.Definitions())),
                api => RouteCalls.Errors(api.WithTag(_Tag).WithSummary("List the Insights definitions")
                .WithDescription("What every Insights value means: its name, its text, what its numerator and denominator count, its kind and unit, whether more is better, the tables it is counted from and the filters it takes. docs/INSIGHTS.md has the same words."))
                .WithResponse(200, OpenApiJson.For<List<InsightDefinition>>("Definitions")));

            app.Get(_Root + "/status", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx => await _Insights.ReadStatusAsync(ctx, req.Http.Token).ConfigureAwait(false)),
                api => RouteCalls.Errors(api.WithTag(_Tag).WithSummary("Get the state of the rollups")
                .WithDescription("How far the Insights tables of the caller's tenant are behind, and the time zone in which its days begin. Healthy is false when a table is more than an hour behind or was never written."))
                .WithResponse(200, OpenApiJson.For<InsightsRollupStatus>("State of the rollups")));

            app.Post(_Root + "/rollup", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
                await _Insights.RollUpAsync(ctx, RouteCalls.ReadBody<InsightsRollupRequest>(req, _JsonOptions) ?? throw new ArgumentException("A JSON body with From and To is required."), req.Http.Token).ConfigureAwait(false)),
                api => RouteCalls.Errors(api.WithTag(_Tag).WithSummary("Roll up days again")
                .WithDescription("Counts a range of days of the caller's tenant again. A day is replaced whole and keeps the chain of managers it was first counted with, so the same range can be rolled up any number of times. A day whose rows were already deleted by retention is refused. It takes a tenant administrator.")
                .WithRequestBody(OpenApiJson.BodyFor<InsightsRollupRequest>("The range", true)))
                .WithResponse(200, OpenApiJson.For<InsightsRollupResult>("What was rolled up")));

            app.Put(_Root + "/time-zone", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
                await _Insights.SetTimeZoneAsync(ctx, RouteCalls.ReadBody<InsightsTimeZoneRequest>(req, _JsonOptions) ?? throw new ArgumentException("A JSON body with TimeZone is required."), req.Http.Token).ConfigureAwait(false)),
                api => RouteCalls.Errors(api.WithTag(_Tag).WithSummary("Set the time zone of Insights")
                .WithDescription("Sets the time zone in which the days of the caller's tenant begin, as an IANA name. The next pass of the rollup counts every day whose rows are still there again; older days keep the time zone they were counted in. It takes a tenant administrator.")
                .WithRequestBody(OpenApiJson.BodyFor<InsightsTimeZoneRequest>("The time zone", true)))
                .WithResponse(200, OpenApiJson.For<InsightsRollupStatus>("State of the rollups, with the time zone")));

            app.Get(_Root + "/{view}/export", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
            {
                InsightViewEnum view = ReadView(RouteParameters.Get(req, "view"));
                string format = (QueryValueReader.Read(req.Query, "format") ?? "csv").Trim().ToLowerInvariant();
                if (format != "csv" && format != "json") throw new ArgumentException("format is csv or json.");
                InsightsReport report = await _Insights.ExportAsync(ctx, view, InsightsQuery.FromQuerystring(key => QueryValueReader.Read(req.Query, key)), req.Http.Token).ConfigureAwait(false);
                req.Http.Response.Headers.Add("Content-Disposition", "attachment; filename=\"insights-" + view.ToString().ToLowerInvariant() + "-" + report.Period.From + "-" + report.Period.To + "." + format + "\"");
                if (format == "json") return report;
                req.Http.Response.ContentType = "text/csv; charset=utf-8";
                await req.Http.Response.Send(InsightsCsv.Write(report), req.Http.Token).ConfigureAwait(false);
                return null!;
            }), api => RouteCalls.Errors(Filters(api.WithTag(_Tag).WithSummary("Export a view of Insights")
                .WithDescription("The tables of a view with every row, as CSV with a header row or as the JSON of the view. The CSV has one line per row and measure, with the value, its numerator and denominator, its interval and its flags. Name a table to export only that one.")
                .WithParameter(OpenApiParameterMetadata.Path("view", "View: " + String.Join(", ", Enum.GetNames<InsightViewEnum>().Select(n => n.ToLowerInvariant()))))
                .WithParameter(OpenApiParameterMetadata.Query("format", "csv (default) or json", false))))
                .WithResponse(200, OpenApiResponses.File("The tables as CSV, or the view as JSON", "*/*")));

            View(app, authenticate, authz, "attention", InsightViewEnum.Attention, "What the work took from people",
                "Human attention per shipped change, always with the open backlog and the median handling time, then the acts by kind with how long they waited, by organization and by the employee that caused them, and the hours at which people act (viewerTimeZone). Tables: trend, by_kind_trend, by_kind, by_executive, by_employee, heatmap.");
            View(app, authenticate, authz, "organization", InsightViewEnum.Organization, "How the organizations do",
                "Changes landed, missions, first-pass, failure and autonomy rates, lead time and coordination share, by organization, team and employee, and the retunes of the range. Tables: trend, by_executive, by_subtree, by_employee (Group is the manager), retunes.");
            View(app, authenticate, authz, "people", InsightViewEnum.People, "A scorecard per employee",
                "First-pass rate, rework, findings, wakes, escalations, attention caused, seat time, tokens and cost per employee. Tables: by_employee, trend, by_duty, by_captain, and by_revision when employeeId is given.");
            View(app, authenticate, authz, "feedback", InsightViewEnum.Feedback, "Findings and what became of them",
                "Reviewer precision and catch rate, dispute rate and time to disposition. Tables: by_disposition_trend, by_disposition, by_reviewer, by_author.");
            View(app, authenticate, authz, "escalations", InsightViewEnum.Escalations, "Questions that went up",
                "Escalations per hundred missions, where they ended (Manager, Executive, Person) and how long the answer took. Tables: by_level, by_level_trend, by_employee.");
            View(app, authenticate, authz, "guards", InsightViewEnum.Guards, "Guards that stopped work",
                "Trips per guard, lineages frozen, and freezes released with no change. Tables: by_guard, by_guard_trend, trend, by_employee.");
            View(app, authenticate, authz, "wakes", InsightViewEnum.Wakes, "Wakes of standing orders",
                "Wakes by outcome, their yield and their lag. Tables: trend, by_outcome_trend, by_outcome, by_employee.");
            View(app, authenticate, authz, "a2a", InsightViewEnum.A2a, "Tasks to and from other teams",
                "A2A tasks by direction, peer and state, with their latency, and the consults and messages inside the organization. Tables: by_state_trend, by_state, by_direction, by_peer, by_employee.");
            View(app, authenticate, authz, "publishing", InsightViewEnum.Publishing, "Releases and what followed",
                "Release success, how long a release takes, how long a landed change waits for one, and the dependents that were updated. Tables: releases, trend, by_vessel.");
            View(app, authenticate, authz, "capacity", InsightViewEnum.Capacity, "Seats, allowance and waiting",
                "Seat time and tokens by organization, team, employee, login and captain, what missions waited for, the usage windows of each login with the time they run out at the rate so far, and tier regret. Tables: allowance, allowance_share, trend, by_executive, by_subtree, by_employee, by_login, by_captain, by_gate, tier_regret.");
            View(app, authenticate, authz, "cost", InsightViewEnum.Cost, "Tokens and their API-equivalent cost",
                "What the tokens would cost at published API prices, with the tokens that have no known price listed. Tables: trend, by_employee, by_subtree, by_executive, by_lineage, by_login, unpriced.");

            app.Get("/api/v1/employees/{id}/revisions/{number}/effect", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
            {
                if (!Int32.TryParse(RouteParameters.Get(req, "number"), out int number) || number < 1) throw new ArgumentException("The revision is a number from 1 up.");
                string? other = QueryValueReader.Read(req.Query, "against");
                int against = 0;
                if (!String.IsNullOrWhiteSpace(other) && (!Int32.TryParse(other, out against) || against < 1)) throw new ArgumentException("against is a revision number from 1 up.");
                return await _Insights.ReadEffectAsync(ctx, RouteParameters.Get(req, "id"), number, against == 0 ? null : against, req.Http.Token).ConfigureAwait(false);
            }), api => RouteCalls.Errors(api.WithTag(_Tag).WithSummary("Compare a revision with the one before it")
                .WithDescription("Measures of an employee under a revision of its definition and under the last one before it that did work, each with its interval and its sample size. A difference counts only when the two intervals do not overlap; otherwise the answer is no measurable change yet, with both sample sizes.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Employee ID (emp_ prefix)"))
                .WithParameter(OpenApiParameterMetadata.Path("number", "Revision number"))
                .WithParameter(OpenApiParameterMetadata.Query("against", "Compare with this revision instead", false, OpenApiSchemaMetadata.Integer())))
                .WithResponse(200, OpenApiJson.For<RevisionEffect>("The comparison")));

            app.Get("/api/v1/lineages/{id}/summary", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
            {
                Lineage lineage = await _Lineages.FindAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false);
                return await _Insights.ReadLineageSummaryAsync(ctx, lineage, req.Http.Token).ConfigureAwait(false);
            }), api => RouteCalls.Errors(api.WithTag(_Tag).WithSummary("Get the summary of a lineage")
                .WithDescription("One lineage in numbers: what opened it, its employees, hops, depth, turns, missions, rework rounds, guards, acts of people, tokens, API-equivalent cost and how it ended. Stored when it closes and counted now while it is open. The summary of a root counts everything that was opened under it.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Lineage ID (lin_ prefix)")))
                .WithResponse(200, OpenApiJson.For<LineageSummary>("The summary")));

            app.Get("/api/v1/lineages/{id}/timeline", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
            {
                Lineage lineage = await _Lineages.FindAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false);
                EnumerationQuery query = new EnumerationQuery(100);
                query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                return await _Insights.ReadLineageTimelineAsync(ctx, lineage, query, req.Http.Token).ConfigureAwait(false);
            }), api => RouteCalls.Errors(api.WithTag(_Tag).WithSummary("List the timeline of a lineage")
                .WithDescription("One page of what happened in a lineage, oldest first: turns and missions with their employee, hop and depth, and findings, escalations, guards and acts of people as points in time. It holds no message text.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Lineage ID (lin_ prefix)")))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<LineageTimelineEntry>>("One page of entries")));

            app.Post("/api/v1/lineages/{id}/timeline/enumerate", req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
            {
                Lineage lineage = await _Lineages.FindAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false);
                return await _Insights.ReadLineageTimelineAsync(ctx, lineage, EnumerationRequestReader.Read(req, _JsonOptions), req.Http.Token).ConfigureAwait(false);
            }), api => RouteCalls.Errors(api.WithTag(_Tag).WithSummary("Enumerate the timeline of a lineage")
                .WithDescription("POST form of GET /api/v1/lineages/{id}/timeline: paging comes from the body, and query string values override it.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Lineage ID (lin_ prefix)"))
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<LineageTimelineEntry>>("One page of entries")));
        }

        #endregion

        #region Private-Methods

        private void View(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz, string path, InsightViewEnum view, string summary, string description)
        {
            app.Get(_Root + "/" + path, req => RouteCalls.HandleAsync(req, authenticate, authz, async ctx =>
                await _Insights.ReadAsync(ctx, view, InsightsQuery.FromQuerystring(key => QueryValueReader.Read(req.Query, key)), req.Http.Token).ConfigureAwait(false)),
                api => RouteCalls.Errors(Filters(api.WithTag(_Tag).WithSummary(summary).WithDescription(description + _Numbers)))
                .WithResponse(200, OpenApiJson.For<InsightsReport>("The view")));
        }

        private static InsightViewEnum ReadView(string? text)
        {
            return EnumNames.TryParse((text ?? "").Trim(), true, out InsightViewEnum view) ? view : throw new KeyNotFoundException("No such view of Insights: " + text + ".");
        }

        private static OpenApiRouteMetadata Filters(OpenApiRouteMetadata api)
        {
            return api
                .WithParameter(OpenApiParameterMetadata.Query("range", "Days or weeks up to today, such as 7d, 30d or 12w (default 7d)", false))
                .WithParameter(OpenApiParameterMetadata.Query("from", "First day, yyyy-MM-dd in the tenant time zone; wins over range", false))
                .WithParameter(OpenApiParameterMetadata.Query("to", "Last day, included (default today)", false))
                .WithParameter(OpenApiParameterMetadata.Query("bucket", "How trends are cut: Day, Week or Month (default by the length of the range)", false))
                .WithParameter(OpenApiParameterMetadata.Query("executiveId", "Only the organization of this root executive; direct is the work with no executive", false))
                .WithParameter(OpenApiParameterMetadata.Query("subtreeId", "Only this employee and everyone below it, as the tree stood on each day", false))
                .WithParameter(OpenApiParameterMetadata.Query("employeeId", "Only this employee", false))
                .WithParameter(OpenApiParameterMetadata.Query("duty", "Only this duty", false))
                .WithParameter(OpenApiParameterMetadata.Query("captainId", "Only this captain", false))
                .WithParameter(OpenApiParameterMetadata.Query("loginId", "Only this runtime login", false))
                .WithParameter(OpenApiParameterMetadata.Query("vesselId", "Only this vessel", false))
                .WithParameter(OpenApiParameterMetadata.Query("table", "Only this table of the view", false))
                .WithParameter(OpenApiParameterMetadata.Query("viewerTimeZone", "IANA time zone for the attention heatmap (default the tenant's)", false))
                .WithParameter(OpenApiParameterMetadata.Query("limit", "Rows per table, 1 to 500 (default 50); Dropped says how many more there are", false, OpenApiSchemaMetadata.Integer()));
        }

        #endregion
    }
}
