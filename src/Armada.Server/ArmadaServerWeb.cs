namespace Armada.Server
{
    using System;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.Routes;
    using ArmadaConstants = Armada.Core.Constants;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// Builds the Admiral's web server: listener settings, the OpenAPI description, and what runs before and after every
    /// request (WebSocket upgrade authentication, route authorization, CORS, request history). Routes are registered by
    /// <see cref="ArmadaServerRoutes"/>. Split from ArmadaServer (AG-1.18).
    /// </summary>
    internal sealed class ArmadaServerWeb
    {
        #region Private-Members

        // The server's own header: the request log lines keep the text they have always had.
        private readonly string _Header = "[ArmadaServer] ";
        private readonly ArmadaServer _Server;
        private readonly ArmadaServerComponents _Components;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="server">The server whose components this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when server is null.</exception>
        internal ArmadaServerWeb(ArmadaServer server)
        {
            _Server = server ?? throw new ArgumentNullException(nameof(server));
            _Components = server.Components;
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Create what is recorded around every REST request and MCP call.
        /// </summary>
        internal void CreateRecords()
        {
            IdempotencyService idempotency = new IdempotencyService(_Components.Database);
            AttentionService attention = new AttentionService(_Components.Database, _Components.Logging);
            attention.OnCommitted = answered => _Components.AttentionCommitted?.Invoke(answered);
            _Components.AgentAudit = new AgentAuditService(_Components.Database, _Components.Logging);
            _Components.McpRecords = new Records.McpCallRecords(_Components.AgentAudit, attention, idempotency);
            _Components.RequestRecords = new Records.RequestRecords(
                idempotency,
                attention,
                ctx => _Components.RequestAuthContexts.TryGetValue(ctx, out AuthContext? caller) ? caller : null,
                _Server.Routes.ResolveRegisteredRouteTemplate,
                answer => _Components.App.Serializer.SerializeJson(answer, false),
                _Components.Logging);
        }

        /// <summary>
        /// Build the web server from the settings. It is not started, and has no routes yet.
        /// </summary>
        /// <returns>The web server.</returns>
        internal Webserver BuildWebserver()
        {
            WebserverSettings wsSettings = new WebserverSettings();
            wsSettings.Hostname = _Components.Settings.Rest.Hostname;
            wsSettings.Port = _Components.Settings.AdmiralPort;
            wsSettings.Ssl.Enable = _Components.Settings.Rest.Ssl;
            wsSettings.WebSockets.Enable = _Components.Settings.WebSocketEnabled;

            Webserver app = new Webserver(wsSettings, _Server.Routes.DashboardDefaultRouteAsync);
            app.Events.Logger = (string message) => _Components.Logging.Debug(_Header + message);
            // Request bodies that do not bind name the field and the accepted values instead of .NET types.
            app.Serializer = new FriendlyJsonSerializationHelper(app.Serializer);
            // A duplicate name/email/key (or a provider unique-constraint violation) escaping any API route is a typed
            // 409 Conflict, never a 500 carrying provider text.
            app.Middleware.Add(RouteErrorMapper.DuplicateEntityMiddlewareAsync);
            app.Middleware.Add(_Components.SocketCommandOrigin.ReplyFormatMiddlewareAsync);
            // A repeat answered from its idempotency key runs nothing, so it is neither attributed nor counted as an act.
            app.Middleware.Add(_Components.RequestRecords.RunOnceAsync);
            app.Middleware.Add(_Components.RequestRecords.AttributeAsync);
            app.Middleware.Add(_Components.RequestRecords.AttendAsync);

            _Components.OpenApi = OpenApi.OpenApiEndpoint.Register(app, openApi =>
            {
                openApi.Info.Title = ArmadaConstants.ProductName + " API";
                openApi.Info.Version = ArmadaConstants.ProductVersion;
                openApi.Info.Description = "Multi-agent orchestration API for scaling human developers with AI captains across git worktrees.";

                // Tags for route grouping
                openApi.Tags.Add(new OpenApiTag { Name = "Status", Description = "Health check and system status" });
                openApi.Tags.Add(new OpenApiTag { Name = "Fleets", Description = "Fleet (repository collection) management" });
                openApi.Tags.Add(new OpenApiTag { Name = "Vessels", Description = "Vessel (git repository) management" });
                openApi.Tags.Add(new OpenApiTag { Name = "Workspace", Description = "Workspace browsing, editing, search, and dispatch handoff" });
                openApi.Tags.Add(new OpenApiTag { Name = "Objectives", Description = "Cross-repository objectives and intake-style scope records" });
                openApi.Tags.Add(new OpenApiTag { Name = "WorkflowProfiles", Description = "Project-specific build, test, release, deploy, and verification command profiles" });
                openApi.Tags.Add(new OpenApiTag { Name = "Environments", Description = "First-class deployment environment metadata for vessels" });
                openApi.Tags.Add(new OpenApiTag { Name = "CheckRuns", Description = "Structured build, test, deploy, and verification executions with durable results" });
                openApi.Tags.Add(new OpenApiTag { Name = "Releases", Description = "First-class release records linking work, checks, notes, versions, and artifacts" });
                openApi.Tags.Add(new OpenApiTag { Name = "Deployments", Description = "First-class deployment records with approval, verification, and rollback state" });
                openApi.Tags.Add(new OpenApiTag { Name = "Incidents", Description = "Incident, rollback, and hotfix records tied to current delivery state" });
                openApi.Tags.Add(new OpenApiTag { Name = "Runbooks", Description = "Executable operational runbooks backed by playbooks and execution records" });
                openApi.Tags.Add(new OpenApiTag { Name = "RequestHistory", Description = "Captured REST request history, summaries, and replay metadata" });
                openApi.Tags.Add(new OpenApiTag { Name = "History", Description = "Cross-entity operational timeline and historical memory" });
                openApi.Tags.Add(new OpenApiTag { Name = "Voyages", Description = "Voyage (mission batch) management" });
                openApi.Tags.Add(new OpenApiTag { Name = "Missions", Description = "Mission (atomic work unit) management" });
                openApi.Tags.Add(new OpenApiTag { Name = "Playbooks", Description = "Markdown playbook management" });
                openApi.Tags.Add(new OpenApiTag { Name = "Captains", Description = "Captain (AI agent) management" });
                openApi.Tags.Add(new OpenApiTag { Name = "Signals", Description = "Signal (inter-agent messaging) management" });
                openApi.Tags.Add(new OpenApiTag { Name = "Events", Description = "System event log" });
                openApi.Tags.Add(new OpenApiTag { Name = "Runtimes", Description = "Runtime-specific integration helpers and discovery" });
                openApi.Tags.Add(new OpenApiTag { Name = "MergeQueue", Description = "Bors-style merge queue with batch testing" });
                openApi.Tags.Add(new OpenApiTag { Name = "FleetActions", Description = "Fleet actions: shell commands or AI prompts applied across many vessels, with persisted runs" });
                openApi.Tags.Add(new OpenApiTag { Name = "Authentication", Description = "Authentication and identity" });
                openApi.Tags.Add(new OpenApiTag { Name = "Tenants", Description = "Multi-tenant management" });
                openApi.Tags.Add(new OpenApiTag { Name = "Users", Description = "User management" });
                openApi.Tags.Add(new OpenApiTag { Name = "Credentials", Description = "Credential (API token) management" });
                openApi.Tags.Add(new OpenApiTag { Name = Armada.Core.ApiSurface.ExperimentalSurface.Tag, Description = "Experimental routes: excluded from the 1.0 compatibility promise (see docs/COMPATIBILITY.md) and may change or be removed in a minor release" });

                // Security schemes; each route takes any one of them (OpenApiDocumentComposer.SecuritySchemes).
                openApi.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
                {
                    Type = "http",
                    Scheme = "bearer",
                    Description = "A bearer token, sent as Authorization: Bearer <token>."
                };
                openApi.SecuritySchemes["Session"] = new OpenApiSecurityScheme
                {
                    Type = "apiKey",
                    Name = "X-Token",
                    In = "header",
                    Description = "The token of a session, from POST /api/v1/authenticate."
                };
            });

            // Set timestamp on request start, and authenticate /ws upgrades before the handshake: Watson completes the
            // WebSocket handshake before invoking the route handler, so an unauthenticated upgrade must be refused here
            // with 401 (the Harbor link path is separate and keeps its own authentication).
            app.Routes.PreRouting = async (HttpContextBase ctx) =>
            {
                ctx.Timestamp.Start = DateTime.UtcNow;

                // Watson may reuse context objects across requests: never let a previous request's identity carry over.
                _Components.RequestAuthContexts.Remove(ctx);
                bool relayed = _Components.RelayedTraffic.Admit(ctx);
                ctx.Response.ContentType = "application/json";
                ctx.Response.Headers[ArmadaConstants.ContractHeader] = ArmadaConstants.ContractVersion;
                _Components.SocketCommandOrigin.Accept(ctx);

                // A2A (AG-4.4) speaks its own protocol and versions, authenticates its own callers, and never reaches
                // the REST route table.
                if (_Components.A2A != null && await _Components.A2A.TryHandleAsync(ctx).ConfigureAwait(false)) return;

                // A client on another contract major is refused before anything else reads its request, the WebSocket
                // handshake included.
                if (await _Server.Routes.RefuseOtherContractAsync(ctx).ConfigureAwait(false)) return;

                if (ArmadaServerRoutes.IsDashboardWebSocketUpgrade(ctx) && _Components.WebSocketHub != null)
                {
                    AuthContext wsAuth = await _Components.WebSocketHub.AuthorizeUpgradeAsync(ctx).ConfigureAwait(false);
                    if (!wsAuth.IsAuthenticated)
                    {
                        ctx.Response.StatusCode = 401;
                        ctx.Response.ContentType = "application/json";
                        await ctx.Response.Send(app.Serializer.SerializeJson(new ApiErrorResponse { Error = ApiResultEnum.NotAuthorized, Message = "Authentication required: pass a token as ?token= or in Sec-WebSocket-Protocol, or the REST credential headers" }, false)).ConfigureAwait(false);
                    }
                    return;
                }

                if (relayed && await _Server.Routes.RefuseRelayedRouteAsync(ctx).ConfigureAwait(false)) return;

                // Central authorization: every registered REST route has an explicit requirement in
                // RouteAuthorizationRegistry, checked here before the route handler runs.
                await _Server.Routes.AuthorizeRegisteredRouteAsync(ctx).ConfigureAwait(false);
            };

            // Log every API call and apply CORS on every response
            app.Routes.PostRouting = async (HttpContextBase ctx) =>
            {
                ctx.Timestamp.End = DateTime.UtcNow;
                _Components.Logging.Debug(
                    _Header +
                    ctx.Request.Method + " " +
                    ctx.Request.Url.RawWithoutQuery + " " +
                    ctx.Response.StatusCode + " " +
                    "(" + (ctx.Timestamp.TotalMs.HasValue ? ctx.Timestamp.TotalMs.Value.ToString("F2") : "?") + "ms)");

                ArmadaServerRoutes.ApplyCorsHeaders(ctx);
                await _Server.RequestHistory.CaptureRequestHistoryAsync(ctx).ConfigureAwait(false);
                _Components.RequestAuthContexts.Remove(ctx);
                await Task.CompletedTask.ConfigureAwait(false);
            };

            // CORS preflight handler. Browsers send an OPTIONS before cross-origin requests;
            // we must answer 204 with the allow headers before the real call can proceed.
            app.Routes.Preflight = async (HttpContextBase ctx) =>
            {
                ArmadaServerRoutes.ApplyCorsHeaders(ctx);
                ctx.Response.StatusCode = 200;
                await ctx.Response.Send().ConfigureAwait(false);
            };

            return app;
        }

        #endregion
    }
}
