namespace Armada.Server.Routes
{
    using System;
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
    /// REST routes for standing orders and their wakes (AG-5.5, AG-5.6). <see cref="StandingOrderService"/> decides who may
    /// see and change an order.
    /// </summary>
    public class StandingOrderRoutes
    {
        #region Private-Members

        private const string _Tag = "Standing orders";
        private const string _WakeTag = "Wakes";
        private readonly StandingOrderService _Orders;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="orders">Standing order service.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public StandingOrderRoutes(StandingOrderService orders, JsonSerializerOptions jsonOptions)
        {
            _Orders = orders ?? throw new ArgumentNullException(nameof(orders));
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

            app.Post("/api/v1/standing-orders", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                StandingOrderRequest body = ReadBody<StandingOrderRequest>(req) ?? throw new ArgumentException("A JSON body with EmployeeId and Objective is required.");
                StandingOrder created = await _Orders.CreateAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return created;
            }), api => Errors(api.WithTag(_Tag).WithSummary("Create a standing order")
                .WithDescription("Sets a standing order on an employee: what it looks after (Objective), what healthy looks like, what it may do without asking, where it escalates, a schedule (Interval with backoff between MinIntervalMinutes and MaxIntervalMinutes, or Cron with a TimeZone), an action (Wake starts the employee's turn; Dispatch runs a Pipeline on VesselId, or one stage for the WorkEmployee or WorkDuty named instead; EmployeeId stays the employee that dispatches), and a catch-up policy for a gap (Skip or RunOnce). An order starts Active unless State is Draft. Intervals default to 15 minutes and 24 hours, inside a floor of 5 minutes and a ceiling of 7 days; a schedule outside them is refused with Data.Code ScheduleOutOfBounds, and a cron expression that never comes due with CronNeverFires. The order records the person on whose request it was made, and its wakes act within that person's permissions. A person sets orders on the employees they can see; an employee on itself (SetStandingOrders) and on those below it (a StandingOrder retune).")
                .WithRequestBody(OpenApiJson.BodyFor<StandingOrderRequest>("The order", true)))
                .WithResponse(201, OpenApiJson.For<StandingOrder>("The order")));

            app.Post("/api/v1/standing-orders/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                StandingOrderEnumerateRequest query = ReadBody<StandingOrderEnumerateRequest>(req) ?? new StandingOrderEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Orders.EnumerateAsync(ctx, query, query.ToCriteria(), req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Enumerate standing orders")
                .WithDescription("One page of the standing orders of the employees the caller can see, newest first. Filters: Status (Draft, Active, Paused, Frozen), EmployeeId, Action and the created-time range. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<StandingOrderEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<StandingOrder>>("One page of standing orders")));

            app.Get("/api/v1/standing-orders/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Orders.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Get a standing order")
                .WithDescription("Returns an order with its effective interval bounds, the wake that runs now if any, and its ten latest ended wakes, newest first.")))
                .WithResponse(200, OpenApiJson.For<StandingOrderDetail>("The order")));

            app.Put("/api/v1/standing-orders/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                StandingOrderRequest body = ReadBody<StandingOrderRequest>(req) ?? throw new ArgumentException("A JSON body with the fields to change is required.");
                return await _Orders.UpdateAsync(ctx, RouteParameters.Get(req, "id"), body, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Update a standing order")
                .WithDescription("Changes the fields given and keeps the rest; every change is a revision with its origin. A change of schedule starts the interval again at its minimum. The employee and the state do not change here: use pause and resume. The person who requested the order, the owner of its employee or a tenant admin may change it; an employee its own and its team's.")
                .WithRequestBody(OpenApiJson.BodyFor<StandingOrderRequest>("The fields to change", true))))
                .WithResponse(200, OpenApiJson.For<StandingOrder>("The order")));

            app.Post("/api/v1/standing-orders/{id}/pause", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                StandingOrderActRequest body = ReadBody<StandingOrderActRequest>(req) ?? new StandingOrderActRequest();
                return await _Orders.PauseAsync(ctx, RouteParameters.Get(req, "id"), body.Reason, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Pause a standing order")
                .WithDescription("The order stops coming due; a wake that runs finishes. Pausing a paused order changes nothing.")
                .WithRequestBody(OpenApiJson.BodyFor<StandingOrderActRequest>("Why", false))))
                .WithResponse(200, OpenApiJson.For<StandingOrder>("The order")));

            app.Post("/api/v1/standing-orders/{id}/resume", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                StandingOrderActRequest body = ReadBody<StandingOrderActRequest>(req) ?? new StandingOrderActRequest();
                return await _Orders.ResumeAsync(ctx, RouteParameters.Get(req, "id"), body.Reason, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Resume a standing order")
                .WithDescription("Activates a Draft or resumes a Paused order, and answers the hold of an order an Attention or Escalated wake held. Its failure count clears and its interval starts again at the minimum.")
                .WithRequestBody(OpenApiJson.BodyFor<StandingOrderActRequest>("Why", false))))
                .WithResponse(200, OpenApiJson.For<StandingOrder>("The order")));

            app.Post("/api/v1/standing-orders/{id}/wake", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                StandingOrderActRequest body = ReadBody<StandingOrderActRequest>(req) ?? new StandingOrderActRequest();
                Wake wake = await _Orders.WakeAsync(ctx, RouteParameters.Get(req, "id"), body.Reason, req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return wake;
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Wake a standing order now")
                .WithDescription("Writes a manual wake, which starts under the same freeze, guard and concurrency rules as a scheduled one and does not move the schedule. Reason is given to the turn as the person's note. Refused with 409 while a wake of the order runs.")
                .WithRequestBody(OpenApiJson.BodyFor<StandingOrderActRequest>("A note for the turn", false))))
                .WithResponse(201, OpenApiJson.For<Wake>("The wake")));

            app.Post("/api/v1/standing-orders/{id}/revisions/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                EnumerationQuery query = ReadBody<EnumerationQuery>(req) ?? new EnumerationQuery();
                query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                return await _Orders.EnumerateRevisionsAsync(ctx, RouteParameters.Get(req, "id"), query, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Enumerate the revisions of a standing order")
                .WithDescription("Every change of the order, oldest first, with its origin (Person, Employee, Manager or Admiral), who made it, why, and the definition after it.")
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false))))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<StandingOrderRevision>>("One page of revisions")));

            app.Post("/api/v1/wakes/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                WakeEnumerateRequest query = ReadBody<WakeEnumerateRequest>(req) ?? new WakeEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Orders.EnumerateWakesAsync(ctx, query, query.ToCriteria(), req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_WakeTag).WithSummary("Enumerate wakes")
                .WithDescription("One page of the wakes of the employees the caller can see, newest first. A wake is one row per standing order and due instant: Claimed, Running, then Ended with Quiet, Acted, Attention, Escalated, Failed, Skipped or Unreported. A one-time wake has no order, its source is Once, and it is Waiting until it is due. The note and the outcome text of one that was asked for in another person's conversation are left out (IsPrivate). Filters: Status (the state), Outcome, Source, EmployeeId, StandingOrderId, LineageId and the created-time range. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<WakeEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<Wake>>("One page of wakes")));

            app.Get("/api/v1/employees/{id}/next-wake", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Orders.ReadNextWakeAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(api.WithTag(_WakeTag).WithSummary("Get the next wake of an employee")
                .WithDescription("When the employee wakes by itself next and why: the earliest of its standing orders (Source Schedule, with the order and its Title) and its one-time wakes (Source Once, with the wake). Triggers counts the triggers that wake it when something happens. With no DueUtc and no Triggers nothing wakes it, and it works only when somebody asks; Drafts and Paused say whether an order waits to be started. Frozen says that a freeze holds its wakes. The organization tree carries the same for each employee.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Employee ID (emp_ prefix)")))
                .WithResponse(200, OpenApiJson.For<NextWake>("The next wake")));

            app.Post("/api/v1/wakes", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                ScheduleWakeRequest body = ReadBody<ScheduleWakeRequest>(req) ?? throw new ArgumentException("A JSON body with EmployeeId, Note and AtUtc or AfterMinutes is required.");
                Wake wake = await _Orders.Once.ScheduleAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return wake;
            }), api => Errors(api.WithTag(_WakeTag).WithSummary("Ask for a one-time wake")
                .WithDescription("Wakes an employee once, at AtUtc or after AfterMinutes, with a note that says what to look at. The wake waits (state Waiting, source Once) across restarts and runs once; if the Admiral is off at that time, it runs when the Admiral is back, and a freeze holds it until the freeze ends. It needs no standing order. It is due 1 minute to 30 days from now (Data.Code WakeTimeOutOfBounds), and an employee has at most wakes.maxWaitingPerEmployee waiting (409, Data.Code WakeLimitReached). A person asks for the employees they can see; an employee asks for itself with the MCP tool schedule_wake, and then the turn runs in the conversation it asked in.")
                .WithRequestBody(OpenApiJson.BodyFor<ScheduleWakeRequest>("When, and what for", true)))
                .WithResponse(201, OpenApiJson.For<Wake>("The wake")));

            app.Post("/api/v1/wakes/{id}/cancel", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Orders.Once.CancelAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(WakeId(api.WithTag(_WakeTag).WithSummary("Cancel a one-time wake")
                .WithDescription("Ends a one-time wake that still waits, with the outcome Skipped. Cancelling it again changes nothing. 409 once it has started or ended, and for a wake of a standing order: pause the order. The person it was asked for, the owner of the employee or a tenant admin may cancel it.")))
                .WithResponse(200, OpenApiJson.For<Wake>("The wake")));

            app.Get("/api/v1/wakes/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Orders.ReadWakeAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(WakeId(api.WithTag(_WakeTag).WithSummary("Get a wake")
                .WithDescription("Returns a wake: its order, source, due and start instants, the turn or voyage it started, and its outcome and summary once it ended.")))
                .WithResponse(200, OpenApiJson.For<Wake>("The wake")));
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
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Standing order ID (sor_ prefix)"));
        }

        private static OpenApiRouteMetadata WakeId(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Wake ID (wak_ prefix)"));
        }

        private static OpenApiRouteMetadata Errors(OpenApiRouteMetadata api)
        {
            return api
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed. Data.Code is PersonOnly when no token may do it (HoldErrorDetail)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Conflicts with the current state: the order changed meanwhile, a wake of it runs, a wake already has its outcome (Data.Code WakeOutcomeRefused), or too many one-time wakes wait (WakeLimitReached)"));
        }

        #endregion
    }
}
