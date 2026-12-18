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
    /// REST routes that change the organization: moves, retirements and restorations (AG-3.3), retunes and locks (AG-3.6),
    /// trials, shadow runs and evaluation sets (AG-3.7). Each act has a preview that changes nothing. A refusal answers 409
    /// with its code in Data.Code (Locked, EvidenceRequired, TrialRequired, ShadowUnsupported, Cycle, TooManyReports and
    /// others), and a guard that refuses answers GuardTripped.
    /// </summary>
    public class OrganizationChangeRoutes
    {
        #region Private-Members

        private const string _Tag = "Employees";
        private const string _TrialTag = "Trials";
        private readonly TreeOperationService _Tree;
        private readonly RetuneService _Retunes;
        private readonly TrialService _Trials;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="tree">Moves, retirements and restorations.</param>
        /// <param name="retunes">Retunes and locks.</param>
        /// <param name="trials">Trials, shadow runs and evaluation sets.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public OrganizationChangeRoutes(TreeOperationService tree, RetuneService retunes, TrialService trials, JsonSerializerOptions jsonOptions)
        {
            _Tree = tree ?? throw new ArgumentNullException(nameof(tree));
            _Retunes = retunes ?? throw new ArgumentNullException(nameof(retunes));
            _Trials = trials ?? throw new ArgumentNullException(nameof(trials));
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

            app.Post("/api/v1/employees/{id}/move/preview", req => Handle(req, authenticate, authz, async ctx =>
                await _Tree.PreviewMoveAsync(ctx, Id(req), Body<MoveRequest>(req), req.Http.Token).ConfigureAwait(false)),
                api => Refused(Id(api.WithTag(_Tag).WithSummary("Preview a move")
                .WithDescription("What moving the employee would do, without doing it: where it goes, how many move with it, the authority they would lose and why it would be refused.")
                .WithRequestBody(OpenApiJson.BodyFor<MoveRequest>("Where it goes", true))))
                .WithResponse(200, OpenApiJson.For<MovePreview>("What the move would do")));

            app.Post("/api/v1/employees/{id}/move", req => Handle(req, authenticate, authz, async ctx =>
                await _Tree.MoveAsync(ctx, Id(req), Body<MoveRequest>(req), req.Http.Token).ConfigureAwait(false)),
                api => Refused(Id(api.WithTag(_Tag).WithSummary("Move an employee")
                .WithDescription("Moves the employee, with everyone below it, under another manager, or makes it a root (a person's act). A person may move any employee; an agent only within its own subtree. Authority is recomputed against the new chain of managers: an item passed down by a manager that no longer stands above its holder is revoked. Moving an executive is a person's act. Refused: Cycle, TooDeep, TooManyReports, ManagerRetired.")
                .WithRequestBody(OpenApiJson.BodyFor<MoveRequest>("Where it goes", true))))
                .WithResponse(200, OpenApiJson.For<TreeOperationResult>("What the move did")));

            app.Post("/api/v1/employees/{id}/retire/preview", req => Handle(req, authenticate, authz, async ctx =>
                await _Tree.PreviewRetireAsync(ctx, Id(req), Optional<RetireRequest>(req), req.Http.Token).ConfigureAwait(false)),
                api => Refused(Id(api.WithTag(_Tag).WithSummary("Preview a retirement")
                .WithDescription("What retiring the employee would do, without doing it: who takes its direct reports, the missions and inbox items it still holds, and the authority that stops with it.")
                .WithRequestBody(OpenApiJson.BodyFor<RetireRequest>("Successor and reason", false))))
                .WithResponse(200, OpenApiJson.For<RetirePreview>("What the retirement would do")));

            app.Post("/api/v1/employees/{id}/retire", req => Handle(req, authenticate, authz, async ctx =>
                await _Tree.RetireAsync(ctx, Id(req), Optional<RetireRequest>(req), req.Http.Token).ConfigureAwait(false)),
                api => Refused(Id(api.WithTag(_Tag).WithSummary("Retire an employee")
                .WithDescription("Retires the employee: it takes no new work, its open inbox items are closed as Cancelled, its Agent Card is withdrawn, its direct reports move to the successor (by default its manager) and its authority is revoked. The record, its revisions and its history stay.")
                .WithRequestBody(OpenApiJson.BodyFor<RetireRequest>("Successor and reason", false))))
                .WithResponse(200, OpenApiJson.For<TreeOperationResult>("What the retirement did")));

            app.Post("/api/v1/employees/{id}/restore", req => Handle(req, authenticate, authz, async ctx =>
                await _Tree.RestoreAsync(ctx, Id(req), Optional<RestoreRequest>(req), req.Http.Token).ConfigureAwait(false)),
                api => Refused(Id(api.WithTag(_Tag).WithSummary("Restore a retired employee")
                .WithDescription("Brings a retired employee back under its old manager, another one, or as a root. A signed-in person's act (PersonOnly). Counts against the tenant's MaxEmployees like a hire (TenantLimitExceeded). NotRetired for an active employee.")
                .WithRequestBody(OpenApiJson.BodyFor<RestoreRequest>("Where it returns", false))))
                .WithResponse(200, OpenApiJson.For<TreeOperationResult>("What the restoration did")));

            app.Post("/api/v1/employees/{id}/retune/preview", req => Handle(req, authenticate, authz, async ctx =>
                await _Retunes.PreviewAsync(ctx, Id(req), Body<RetuneRequest>(req), req.Http.Token).ConfigureAwait(false)),
                api => Refused(Id(api.WithTag(_Tag).WithSummary("Preview a retune")
                .WithDescription("What a retune would do, without doing it: its classes, the diff, the origin the server derives, the evidence found, locked fields, an earlier revision it would bring back, its effect and the refusals.")
                .WithRequestBody(OpenApiJson.BodyFor<RetuneRequest>("The change", true))))
                .WithResponse(200, OpenApiJson.For<RetunePreview>("What the retune would do")));

            app.Post("/api/v1/employees/{id}/retune", req => Handle(req, authenticate, authz, async ctx =>
                await _Retunes.RetuneAsync(ctx, Id(req), Body<RetuneRequest>(req), req.Http.Token).ConfigureAwait(false)),
                api => Refused(Id(api.WithTag(_Tag).WithSummary("Retune an employee")
                .WithDescription("Changes the definition of an employee in the classes Instructions, Skills, Duties and Routing. The server derives the origin: Person, PersonDirected (an agent citing the message in which a person accepted the diff) or SelfInitiated (an agent that must cite evidence and passes the retune guards). An agent never retunes itself, anyone above it or outside its subtree. With Trial it starts a trial or shadow run; with VesselId or FleetId it writes a project profile override. Refused: Locked, EvidenceRequired, TrialRequired, ShadowUnsupported, RetuneLimitReached, GuardTripped (RetuneInterval, RetuneOscillation).")
                .WithRequestBody(OpenApiJson.BodyFor<RetuneRequest>("The change", true))))
                .WithResponse(200, OpenApiJson.For<RetuneResult>("What the retune did")));

            app.Get("/api/v1/employees/{id}/locks", req => Handle(req, authenticate, authz, async ctx =>
                await _Retunes.ReadLocksAsync(ctx, Id(req), req.Http.Token).ConfigureAwait(false)),
                api => Refused(Id(api.WithTag(_Tag).WithSummary("Get the locks of an employee")
                .WithDescription("The fields of the employee's definition a person locked against retuning, and the fields a lock may name.")))
                .WithResponse(200, OpenApiJson.For<EmployeeLocks>("Locks")));

            app.Put("/api/v1/employees/{id}/locks", req => Handle(req, authenticate, authz, async ctx =>
                await _Retunes.LockAsync(ctx, Id(req), Optional<EmployeeLockRequest>(req) ?? new EmployeeLockRequest(), req.Http.Token).ConfigureAwait(false)),
                api => Refused(Id(api.WithTag(_Tag).WithSummary("Lock an employee against retuning")
                .WithDescription("Locks the whole definition, or the fields named, against retuning. A retune that touches a locked field is refused with Locked. A signed-in person's act (PersonOnly).")
                .WithRequestBody(OpenApiJson.BodyFor<EmployeeLockRequest>("Fields and reason", false))))
                .WithResponse(200, OpenApiJson.For<EmployeeLocks>("Locks after the change")));

            app.Delete("/api/v1/employees/{id}/locks", req => Handle(req, authenticate, authz, async ctx =>
            {
                string? fields = QueryValueReader.Read(req.Query, "fields");
                List<string>? named = String.IsNullOrWhiteSpace(fields) ? null : new List<string>(fields.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
                return await _Retunes.UnlockAsync(ctx, Id(req), named, req.Http.Token).ConfigureAwait(false);
            }), api => Refused(Id(api.WithTag(_Tag).WithSummary("Unlock an employee")
                .WithDescription("Removes the locks named in the fields query value (comma separated), or every lock. A signed-in person's act (PersonOnly).")
                .WithParameter(OpenApiParameterMetadata.Query("fields", "Fields to unlock, comma separated; all when absent", false))))
                .WithResponse(200, OpenApiJson.For<EmployeeLocks>("Locks after the change")));

            app.Post("/api/v1/employees/{id}/trials", req => Handle(req, authenticate, authz, async ctx =>
            {
                req.Http.Response.StatusCode = 201;
                return await _Trials.StartAsync(ctx, Id(req), Body<TrialStartRequest>(req), req.Http.Token).ConfigureAwait(false);
            }), api => Refused(Id(api.WithTag(_TrialTag).WithSummary("Start a trial")
                .WithDescription("Tries a draft revision of the employee: a trial on a share of its real missions (20% by default; a person may set up to 100) for a window of missions and a time limit, or a shadow run that replays its finished missions read only. Refused: TrialRunning, ShadowUnsupported, GuardTripped (ShadowReplays), TenantLimitExceeded (MaxShadowReplaysPerDay).")
                .WithRequestBody(OpenApiJson.BodyFor<TrialStartRequest>("Revision and options", true))))
                .WithResponse(201, OpenApiJson.For<RetuneTrial>("Trial")));

            app.Post("/api/v1/trials/enumerate", req => Handle(req, authenticate, authz, async ctx =>
            {
                TrialEnumerateRequest query = Optional<TrialEnumerateRequest>(req) ?? new TrialEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Trials.EnumerateAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => Refused(api.WithTag(_TrialTag).WithSummary("Enumerate trials")
                .WithDescription("One page of the trials and shadow runs of the employees the caller may see, newest first. Filters: Status (Running, Finished or Stopped), EmployeeId, Kind and the created-time range. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<TrialEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<RetuneTrial>>("One page of trials")));

            app.Get("/api/v1/trials/{id}", req => Handle(req, authenticate, authz, async ctx =>
                await _Trials.ReadAsync(ctx, Id(req), req.Http.Token).ConfigureAwait(false)),
                api => Refused(Id(api.WithTag(_TrialTag).WithSummary("Get a trial")
                .WithDescription("A trial or shadow run with its counts and, once it ended, its outcome and summary.")))
                .WithResponse(200, OpenApiJson.For<RetuneTrial>("Trial")));

            app.Post("/api/v1/trials/{id}/stop", req => Handle(req, authenticate, authz, async ctx =>
                await _Trials.StopAsync(ctx, Id(req), Optional<TrialStopRequest>(req), req.Http.Token).ConfigureAwait(false)),
                api => Refused(Id(api.WithTag(_TrialTag).WithSummary("Stop a trial")
                .WithDescription("Stops a running trial or shadow run early: its revision is rolled back and the revision in use stays. A person, or a manager above the employee.")
                .WithRequestBody(OpenApiJson.BodyFor<TrialStopRequest>("Why", false))))
                .WithResponse(200, OpenApiJson.For<RetuneTrial>("Stopped trial")));

            app.Get("/api/v1/evaluation-sets", req => Handle(req, authenticate, authz, async ctx =>
                await _Trials.ListEvaluationSetsAsync(ctx, req.Http.Token).ConfigureAwait(false)),
                api => Refused(api.WithTag(_TrialTag).WithSummary("List evaluation sets")
                .WithDescription("The battery packs a person approved to judge retunes in the caller's tenant, newest first."))
                .WithResponse(200, OpenApiJson.For<List<EvaluationSetApproval>>("Approved evaluation sets")));

            app.Put("/api/v1/evaluation-sets/{packId}", req => Handle(req, authenticate, authz, async ctx =>
                await _Trials.ApproveEvaluationSetAsync(ctx, RouteParameters.Get(req, "packId"), Optional<EvaluationSetApprovalRequest>(req), req.Http.Token).ConfigureAwait(false)),
                api => Refused(Pack(api.WithTag(_TrialTag).WithSummary("Approve an evaluation set")
                .WithDescription("Approves a battery pack to judge retunes. Name the employee that wrote it, if one did: it is never evaluated on it. A signed-in person's act (PersonOnly).")
                .WithRequestBody(OpenApiJson.BodyFor<EvaluationSetApprovalRequest>("Author and reason", false))))
                .WithResponse(200, OpenApiJson.For<EvaluationSetApproval>("Approval")));

            app.Delete("/api/v1/evaluation-sets/{packId}", req => Handle(req, authenticate, authz, async ctx =>
            {
                await _Trials.WithdrawEvaluationSetAsync(ctx, RouteParameters.Get(req, "packId"), req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 204;
                return null!;
            }), api => Refused(Pack(api.WithTag(_TrialTag).WithSummary("Withdraw an evaluation set")
                .WithDescription("Withdraws the approval of a battery pack. A signed-in person's act (PersonOnly).")))
                .WithResponse(204, OpenApiResponseMetadata.NoContent()));
        }

        #endregion

        #region Private-Methods

        private static Task<object> Handle(ApiRequest req, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz, Func<AuthContext, Task<object>> body)
        {
            return EmployeeRoutes.HandleAsync(req, authenticate, authz, body);
        }

        private T Body<T>(ApiRequest req) where T : class
        {
            return Optional<T>(req) ?? throw new ArgumentException("A JSON body is required.");
        }

        private T? Optional<T>(ApiRequest req) where T : class
        {
            string? text = req.Http.Request.DataAsString;
            return String.IsNullOrWhiteSpace(text) ? null : JsonSerializer.Deserialize<T>(text, _JsonOptions);
        }

        private static string Id(ApiRequest req)
        {
            return RouteParameters.Get(req, "id");
        }

        private static OpenApiRouteMetadata Id(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Employee id (emp_) or trial id (trl_), as the path says"));
        }

        private static OpenApiRouteMetadata Pack(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("packId", "Battery pack id"));
        }

        private static OpenApiRouteMetadata Refused(OpenApiRouteMetadata api)
        {
            return EmployeeRoutes.Errors(api).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Refused; Data.Code names why (Locked, EvidenceRequired, TrialRequired, ShadowUnsupported, Cycle, TooManyReports, GuardTripped and others)"));
        }

        #endregion
    }
}
