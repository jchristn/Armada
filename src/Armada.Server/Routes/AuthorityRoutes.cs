namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes for the authority of employees and for the approvals lent to a token. The gate in front of every route
    /// keeps the writes that only a person may do.
    /// </summary>
    public class AuthorityRoutes
    {
        #region Private-Members

        private const string _Tag = "Employee authority";
        private readonly AuthorityGrantService _Grants;
        private readonly ApprovalLendingService _Lending;
        private readonly StandingApprovalService _Standing;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="grants">Authority grants.</param>
        /// <param name="lending">Lent approvals.</param>
        /// <param name="standing">Standing approvals of commands on hosts.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public AuthorityRoutes(AuthorityGrantService grants, ApprovalLendingService lending, StandingApprovalService standing, JsonSerializerOptions jsonOptions)
        {
            _Grants = grants ?? throw new ArgumentNullException(nameof(grants));
            _Lending = lending ?? throw new ArgumentNullException(nameof(lending));
            _Standing = standing ?? throw new ArgumentNullException(nameof(standing));
            _JsonOptions = jsonOptions ?? throw new ArgumentNullException(nameof(jsonOptions));
        }

        #endregion

        #region Public-Members

        /// <summary>
        /// Holds back accounts changed from outside their tenant, or null when nothing does.
        /// </summary>
        public AccountChangeService? AccountChanges { get; set; } = null;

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

            app.Post("/api/v1/employees/{id}/authority/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                string id = RouteParameters.Get(req, "id");
                EnumerationQuery query = EnumerationRequestReader.Read(req, _JsonOptions);
                return (object?)await _Grants.EnumerateAsync(ctx, id, query, req.Http.Token).ConfigureAwait(false) ?? Refuse(req, 404, "Employee not found: " + id + ". List the employees to see their names and ids.");
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Enumerate an employee's authority")
                .WithDescription("One page of the employee's authority items, newest first, revoked and expired ones included. State says whether an item applies now. Stopped means that the person who granted it can no longer do the act, or that the item it was passed down from no longer applies.")
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging, order and created-time range", false))))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<AuthorityItem>>("One page of authority items")));

            app.Post("/api/v1/employees/{id}/authority/preview", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                AuthorityPreviewRequest? body = ReadBody<AuthorityPreviewRequest>(req);
                return Answer(req, await _Grants.PreviewAsync(ctx, RouteParameters.Get(req, "id"), body, req.Http.Token).ConfigureAwait(false), 200);
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Preview an employee's authority")
                .WithDescription("Says in plain words, for each authority kind, whether the employee may do it without asking. Drafts are judged as if they were granted. Tool, with Arguments as JSON text, judges one call and answers Allowed, NeedsApproval with the approvers, or Refused. Changes nothing.")
                .WithRequestBody(OpenApiJson.BodyFor<AuthorityPreviewRequest>("Drafts and a tool to judge", false))))
                .WithResponse(200, OpenApiJson.For<AuthorityPreview>("Preview")));

            app.Post("/api/v1/employees/{id}/authority", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                AuthorityGrantRequest body = ReadBody<AuthorityGrantRequest>(req) ?? throw new ArgumentException("A JSON body with Kind is required.");
                return Answer(req, await _Grants.GrantAsync(ctx, RouteParameters.Get(req, "id"), body, req.Http.Token).ConfigureAwait(false), 201);
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Grant an authority")
                .WithDescription("Lets the employee do one kind of act without asking, where the scopes reach. Only a signed-in person who could do the act may grant it, and every token is refused with PersonOnly. The item stops applying when that person loses the right, and the owner of the employee's organization is told. A kind that needs a place takes the value * for any.")
                .WithRequestBody(OpenApiJson.BodyFor<AuthorityGrantRequest>("What to grant", true))))
                .WithResponse(201, OpenApiJson.For<AuthorityItem>("Granted item")));

            app.Delete("/api/v1/employees/{id}/authority/{itemId}", req => HandleAsync(req, authenticate, authz, async ctx =>
                Answer(req, await _Grants.RevokeAsync(ctx, RouteParameters.Get(req, "id"), RouteParameters.Get(req, "itemId"), req.Http.Token).ConfigureAwait(false), 200)),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Revoke an authority")
                .WithDescription("Takes the item away at once, and stops what was passed down from it. The item stays in the list as a record.")
                .WithParameter(OpenApiParameterMetadata.Path("itemId", "Authority item ID (aui_ prefix)"))))
                .WithResponse(200, OpenApiJson.For<AuthorityItem>("Revoked item")));

            app.Get("/api/v1/credentials/{id}/approvals", req => HandleAsync(req, authenticate, authz, async ctx =>
                Answer(req, await _Lending.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false), 200)),
                api => Errors(Credential(api.WithTag("Credentials").WithSummary("Get the approvals lent to a token")
                .WithDescription("Lists the kinds of approval the token may give for its owner over MCP, with the vessel, the expiry and the last use of each. A token starts with none.")))
                .WithResponse(200, OpenApiJson.For<LentApprovals>("Lent approvals")));

            app.Put("/api/v1/credentials/{id}/approvals", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                LentApprovals body = ReadBody<LentApprovals>(req) ?? throw new ArgumentException("A JSON body with Approvals is required.");

                // Taking every kind back is always possible.
                ActRefusal? held = AccountChanges == null || body.Approvals.Count == 0 ? null : await AccountChanges.CheckAsync(ctx, req.Http.Token).ConfigureAwait(false);
                if (held != null) return ActRefusalResponse.For(req.Http, held);
                return Answer(req, await _Lending.ReplaceAsync(ctx, RouteParameters.Get(req, "id"), body, req.Http.Token).ConfigureAwait(false), 200);
            }), api => Errors(Credential(api.WithTag("Credentials").WithSummary("Lend approvals to a token")
                .WithDescription("Replaces the kinds of approval the token may give for its owner: Proposal, Deployment, MissionReview and CommandRequest, each for any vessel or for the one it names, until its expiry. Only the owner of the token may, in a signed-in session, and not while the account waits because somebody outside its tenant changed it (AccountHeld). An empty list takes every kind back. A lent approval never covers a version, a standing rule, a whole conversation or a new authority.")
                .WithRequestBody(OpenApiJson.BodyFor<LentApprovals>("The kinds to lend", true))))
                .WithResponse(200, OpenApiJson.For<LentApprovals>("Lent approvals")));

            app.Post("/api/v1/standing-approvals/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                EnumerationQuery query = EnumerationRequestReader.Read(req, _JsonOptions);
                return await _Standing.EnumerateAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Enumerate the standing approvals")
                .WithDescription("One page of the tenant's standing approvals of commands on hosts, newest first, revoked ones included, with who turned each on, when it was last used and how often. A standing approval that is on approves at once, in the name of the person who turned it on, an employee's proposal to store a command (StoreCommand), to run a check with a command of its own (CheckCommand) or to run a fleet action that runs a command (FleetActionCommand). The proposals it approved name it in StandingApprovalId.")
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<StandingApproval>>("One page of standing approvals")));

            app.Post("/api/v1/standing-approvals", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                StandingApprovalRequest body = ReadBody<StandingApprovalRequest>(req) ?? throw new ArgumentException("A JSON body with Scope and Acts is required.");
                return Answer(req, await _Standing.CreateAsync(ctx, body, req.Http.Token).ConfigureAwait(false), 201);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Turn on a standing approval")
                .WithDescription("From now on, approves at once the proposals of employees in the scope (Tenant, Team with EmployeeId, or Employee with EmployeeId) for the kinds of act in Acts, in the caller's name. Off by default. The act of a tenant admin signed in with a fresh elevation, at the Admiral and not through the remote-access Proxy, whose account nobody outside the tenant just changed: a token is refused (403 PersonOnly, ElevationRequired or AccountHeld). It answers nothing while a freeze holds the employee, its team, its lineage, the tenant or the server, while the person's account is held, for a proposal raised through the Proxy, or once the person is no longer an admin of the tenant; and on the Admiral's own host of more than one tenant only if the person is a server admin. Every proposal it approves names it and the person, with an approval.standing.used event.")
                .WithRequestBody(OpenApiJson.BodyFor<StandingApprovalRequest>("Scope, employee, kinds of act and why", true)))
                .WithResponse(201, OpenApiJson.For<StandingApproval>("The standing approval")));

            app.Delete("/api/v1/standing-approvals/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                Answer(req, await _Standing.RevokeAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false), 200)),
                api => Errors(api.WithTag(_Tag).WithSummary("Revoke a standing approval")
                .WithDescription("Stops the standing approval at once. A tenant admin, or the person who turned it on, may, without an elevation. It stays in the list as a record.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Standing approval ID (sap_ prefix)")))
                .WithResponse(200, OpenApiJson.For<StandingApproval>("The revoked standing approval")));
        }

        #endregion

        #region Private-Methods

        private static async Task<object> HandleAsync(ApiRequest req, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz, Func<AuthContext, Task<object>> body)
        {
            AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
            if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                return Refuse(req, ctx.IsAuthenticated ? 403 : 401, ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required");
            try
            {
                return await body(ctx).ConfigureAwait(false);
            }
            catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
            {
                return RouteErrorMapper.ToResponse(req, ex, 409);
            }
        }

        internal static object Answer<T>(ApiRequest req, AuthorityResult<T> result, int success) where T : class
        {
            switch (result.Status)
            {
                case EmployeeWriteStatusEnum.Ok:
                    req.Http.Response.StatusCode = success;
                    return result.Value!;
                case EmployeeWriteStatusEnum.NotFound: return Refuse(req, 404, result.Message);
                case EmployeeWriteStatusEnum.Forbidden: return Refuse(req, 403, result.Message);
                default: return Refuse(req, 400, result.Message);
            }
        }

        private static ApiErrorResponse Refuse(ApiRequest req, int status, string message)
        {
            req.Http.Response.StatusCode = status;
            return new ApiErrorResponse { Error = status == 401 ? ApiResultEnum.NotAuthorized : RouteErrorMapper.ResultFor(status), Message = message };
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

        private static OpenApiRouteMetadata Credential(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Credential ID (crd_ prefix)"));
        }

        private static OpenApiRouteMetadata Errors(OpenApiRouteMetadata api)
        {
            return api
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed (Data: AuthorityErrorDetail when only a person may, or an elevation is needed)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound());
        }

        #endregion
    }
}
