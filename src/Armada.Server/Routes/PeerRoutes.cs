namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Services.Peers;
    using Armada.Core.Services.Remote;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes for peers, remote employees and employees offered as MCP tools (AG-4.12 to AG-4.15, AG-4.22).
    /// </summary>
    public class PeerRoutes
    {
        #region Private-Members

        private const string _PeerTag = "Peers";
        private const string _RemoteTag = "Remote Employees";
        private const string _ToolTag = "Employee Tools";
        private readonly PeerService _Peers;
        private readonly RemoteEmployeeService _Remotes;
        private readonly EmployeeToolService _Tools;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="peers">Peer service.</param>
        /// <param name="remotes">Remote employee service.</param>
        /// <param name="tools">Employee tool service.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public PeerRoutes(PeerService peers, RemoteEmployeeService remotes, EmployeeToolService tools, JsonSerializerOptions jsonOptions)
        {
            _Peers = peers ?? throw new ArgumentNullException(nameof(peers));
            _Remotes = remotes ?? throw new ArgumentNullException(nameof(remotes));
            _Tools = tools ?? throw new ArgumentNullException(nameof(tools));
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

            app.Post("/api/v1/a2a/peers", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                A2APeerRequest body = ReadBody<A2APeerRequest>(req) ?? throw new ArgumentException("A JSON body with Name is required.");
                A2APeerRegistration created = await _Peers.RegisterAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return created;
            }), api => Errors(api.WithTag(_PeerTag).WithSummary("Register a peer")
                .WithDescription("Registers another agent system (a peer) that may send tasks to this Admiral's exposed employees over A2A. Its scope is a list of employees (IDs or names) and duties; its rates default to "
                    + "60 tasks an hour, 5 at once and 500 a day. The answer carries its credential (armada_peer_ prefix) once; Armada keeps only its hash. A person's act: a run or an employee's credential is refused.")
                .WithRequestBody(OpenApiJson.BodyFor<A2APeerRequest>("Name, scope and rates", true)))
                .WithResponse(201, OpenApiJson.For<A2APeerRegistration>("The peer and its credential"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("A peer has the name, or the tenant's MaxPeers is reached")));

            app.Post("/api/v1/a2a/peers/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                A2APeerEnumerateRequest query = ReadBody<A2APeerEnumerateRequest>(req) ?? new A2APeerEnumerateRequest();
                query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Peers.EnumerateAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_PeerTag).WithSummary("Enumerate peers")
                .WithDescription("One page of the peers of the caller's tenant, newest first. State keeps one state (Active, Suspended, Removed). Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<A2APeerEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<A2APeer>>("One page of peers")));

            app.Get("/api/v1/a2a/peers/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Peers.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(PeerId(api.WithTag(_PeerTag).WithSummary("Get a peer")))
                .WithResponse(200, OpenApiJson.For<A2APeer>("Peer")));

            app.Put("/api/v1/a2a/peers/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                A2APeerRequest body = ReadBody<A2APeerRequest>(req) ?? new A2APeerRequest();
                return await _Peers.UpdateAsync(ctx, RouteParameters.Get(req, "id"), body, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(PeerId(api.WithTag(_PeerTag).WithSummary("Change a peer")
                .WithDescription("Changes a peer's name, description, scope, rates or state (Active or Suspended); a field left out keeps its value. Widening a peer is a person's act, so this route is one.")
                .WithRequestBody(OpenApiJson.BodyFor<A2APeerRequest>("What changes", true))))
                .WithResponse(200, OpenApiJson.For<A2APeer>("Peer after the change"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The peer was removed")));

            app.Delete("/api/v1/a2a/peers/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Peers.RemoveAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(PeerId(api.WithTag(_PeerTag).WithSummary("Remove a peer")
                .WithDescription("Removes a peer: its credential stops working at once. The row stays, in state Removed, for the audit trail of the tasks it sent.")))
                .WithResponse(200, OpenApiJson.For<A2APeer>("The removed peer")));

            app.Post("/api/v1/remote-employees", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                RemoteEmployeeRequest body = ReadBody<RemoteEmployeeRequest>(req) ?? throw new ArgumentException("A JSON body with Protocol and Endpoint is required.");
                RemoteEmployee created = await _Remotes.AddAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return created;
            }), api => Errors(api.WithTag(_RemoteTag).WithSummary("Add a remote employee")
                .WithDescription("Hires an agent outside Armada as an employee with runtime kind Remote. For A2A, its Agent Card is fetched from the endpoint under the outbound address policy and its signature checked when it has one; "
                    + "a signature that does not verify is refused. For MCP, McpTool names the tool that takes the work. CredentialSecretId names the secret in the vault that Armada sends to that agent, and no other secret ever reaches it. "
                    + "A remote employee takes only duties that need no repository and manages no one.")
                .WithRequestBody(OpenApiJson.BodyFor<RemoteEmployeeRequest>("Endpoint, protocol, credential and duties", true)))
                .WithResponse(201, OpenApiJson.For<RemoteEmployee>("The remote employee"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("An employee has the name, or the Span or TreeDepth guard refuses the manager")));

            app.Get("/api/v1/remote-employees/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Remotes.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(EmployeeId(api.WithTag(_RemoteTag).WithSummary("Get a remote employee")
                .WithDescription("The employee, its agent (protocol, endpoint, state, the card Armada uses) and, when a refreshed card waits to be accepted, its changes as a list.")))
                .WithResponse(200, OpenApiJson.For<RemoteEmployee>("Remote employee")));

            app.Post("/api/v1/remote-employees/{id}/refresh", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Remotes.RefreshAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(EmployeeId(api.WithTag(_RemoteTag).WithSummary("Refresh a remote employee's Agent Card")
                .WithDescription("Fetches the card now. An unchanged card only moves the next refresh; a changed one is kept aside, the employee is CardChanged and takes no work, and a person accepts the change.")))
                .WithResponse(200, OpenApiJson.For<RemoteEmployee>("Remote employee, with CardChanges when the card changed")));

            app.Post("/api/v1/remote-employees/{id}/accept-card", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Remotes.AcceptCardAsync(ctx, RouteParameters.Get(req, "id"), ReadBody<RemoteCardAcceptRequest>(req)?.PendingCardHash, req.Http.Token).ConfigureAwait(false)),
                api => Errors(EmployeeId(api.WithTag(_RemoteTag).WithSummary("Accept a changed Agent Card")
                .WithDescription("Makes the changed card the one Armada uses, and the employee takes work again. Send PendingCardHash as it was read with the changes: a card that changed again since is not accepted. A person's act.")
                .WithRequestBody(OpenApiJson.BodyFor<RemoteCardAcceptRequest>("The card that was read", true))))
                .WithResponse(200, OpenApiJson.For<RemoteEmployee>("Remote employee"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("No changed card waits, or it changed again after it was read")));

            app.Post("/api/v1/remote-employees/{id}/hire", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                RemoteHireRequest body = ReadBody<RemoteHireRequest>(req) ?? new RemoteHireRequest();
                return await _Remotes.HireAsync(ctx, RouteParameters.Get(req, "id"), body, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(EmployeeId(api.WithTag(_RemoteTag).WithSummary("Accept an announced remote employee")
                .WithDescription("Accepts a draft employee that a peer announced into a tree, under ParentEmployeeId, with the duties given. A person who owns the manager or an admin does it; so does an executive with Hire.")
                .WithRequestBody(OpenApiJson.BodyFor<RemoteHireRequest>("Manager, duties and reason", false))))
                .WithResponse(200, OpenApiJson.For<RemoteEmployee>("Remote employee"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("It was accepted already, or the Span or TreeDepth guard refuses the manager")));

            app.Post("/api/v1/remote-employees/announcements", async req =>
            {
                string? bearer = Bearer(req.Http);
                A2APeer? peer = await _Peers.AuthenticateAsync(bearer, req.Http.Token).ConfigureAwait(false);
                if (peer == null)
                {
                    req.Http.Response.StatusCode = 401;
                    return (object)new ApiErrorResponse { Error = ApiResultEnum.NotAuthorized, Message = "A peer credential (armada_peer_) is required as the bearer token." };
                }

                try
                {
                    RemoteAnnouncement body = ReadBody<RemoteAnnouncement>(req) ?? throw new ArgumentException("A JSON body with CardUrl is required.");
                    return await _Remotes.AnnounceAsync(peer, body, req.Http.Token).ConfigureAwait(false);
                }
                catch (Exception ex) when (RouteErrorMapper.IsMapped(ex))
                {
                    return RouteErrorMapper.ToResponse(req, ex, 409);
                }
            }, api => api.WithTag(_RemoteTag).WithSummary("Announce an agent")
                .WithDescription("Called by a peer, with its credential as the bearer token: announces the Agent Card URL of one of its agents and a lifetime in seconds (60 to 604800, default 3600). "
                    + "The first announcement makes a draft employee that a person, or an executive with Hire, accepts into a tree; announcing again renews it. An announcement that is not renewed expires, and the employee is then Unavailable.")
                .WithRequestBody(OpenApiJson.BodyFor<RemoteAnnouncement>("Card URL, lifetime and duties", true))
                .WithResponse(200, OpenApiJson.For<RemoteAnnouncementResult>("The employee and when the announcement expires"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("No valid peer credential")));

            app.Get("/api/v1/employees/{id}/mcp-tool", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Tools.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)
                    ?? throw new KeyNotFoundException("The employee is not offered as an MCP tool.")),
                api => Errors(EmployeeId(api.WithTag(_ToolTag).WithSummary("Get the MCP tool an employee is offered as")
                .WithDescription("The tool name and description under which the employee is offered on the Admiral's MCP server. An employee that is not offered has an empty ToolName.")))
                .WithResponse(200, OpenApiJson.For<EmployeeTool>("Tool"))
                .WithResponse(404, OpenApiJson.For<ApiErrorResponse>("The employee is not offered as a tool")));

            app.Put("/api/v1/employees/{id}/mcp-tool", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                EmployeeToolRequest body = ReadBody<EmployeeToolRequest>(req) ?? new EmployeeToolRequest();
                return await _Tools.OfferAsync(ctx, RouteParameters.Get(req, "id"), body, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(EmployeeId(api.WithTag(_ToolTag).WithSummary("Offer an employee as an MCP tool")
                .WithDescription("Offers the employee on the Admiral's MCP server, to its owner's and admins' own sessions, as a tool that asks it a question. The name defaults to employee_ and its handle, and never begins armada_. "
                    + "A caller sees at most " + EmployeeToolService.MaxPerCaller + " such tools. Calling one creates the same task as any other question.")
                .WithRequestBody(OpenApiJson.BodyFor<EmployeeToolRequest>("Tool name and description", false))))
                .WithResponse(200, OpenApiJson.For<EmployeeTool>("Tool"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Another employee has the tool name")));

            app.Delete("/api/v1/employees/{id}/mcp-tool", req => HandleAsync(req, authenticate, authz, async ctx =>
                new EmployeeToolWithdrawal { Withdrawn = await _Tools.WithdrawAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false) }),
                api => Errors(EmployeeId(api.WithTag(_ToolTag).WithSummary("Stop offering an employee as an MCP tool")))
                .WithResponse(200, OpenApiJson.For<EmployeeToolWithdrawal>("Whether it was offered")));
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

        private static string? Bearer(HttpContextBase http)
        {
            string? header = http.Request.Headers.Get("Authorization");
            if (String.IsNullOrWhiteSpace(header)) return null;
            return header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase) ? header.Substring(7).Trim() : null;
        }

        private T? ReadBody<T>(ApiRequest req) where T : class
        {
            string? text = req.Http.Request.DataAsString;
            return String.IsNullOrWhiteSpace(text) ? null : JsonSerializer.Deserialize<T>(text, _JsonOptions);
        }

        private static OpenApiRouteMetadata PeerId(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Peer ID (apr_ prefix)"));
        }

        private static OpenApiRouteMetadata EmployeeId(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Employee ID (emp_ prefix) or name"));
        }

        private static OpenApiRouteMetadata Errors(OpenApiRouteMetadata api)
        {
            return api
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound());
        }

        #endregion
    }
}
