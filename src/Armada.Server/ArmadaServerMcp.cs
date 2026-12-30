namespace Armada.Server
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Runtime.CompilerServices;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Hosting;
    using Armada.Core.Services.Interfaces;
    using Armada.Core.Settings;
    using Armada.Core.Storage;
    using Armada.Runtimes;
    using Armada.Server.Hosting;
    using Armada.Server.Mcp;
    using Armada.Server.Mcp.Tools;
    using Armada.Server.Routes;
    using Armada.Server.WebSocket;
    using ArmadaConstants = Armada.Core.Constants;
    using SyslogLogging;
    using Voltaic;
    using Voltaic.Core;
    using Voltaic.Mcp;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// The Admiral's MCP surface: tool registration and authorization, the MCP listener and its authentication.
    /// Split from ArmadaServer (R17-3.2).
    /// Thread safety: tool calls run concurrently; the registered tool lists are guarded by the server's lock.
    /// </summary>
    internal sealed class ArmadaServerMcp
    {
        #region Private-Members

        private readonly string _Header = "[ArmadaServerMcp] ";
        private readonly ArmadaServer _Server;
        private readonly ArmadaServerComponents _Components;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="admiral">The Admiral service whose state and collaborators this class shares.</param>
        /// <exception cref="ArgumentNullException">Thrown when admiral is null.</exception>
        internal ArmadaServerMcp(ArmadaServer admiral)
        {
            _Server = admiral ?? throw new ArgumentNullException(nameof(admiral));
            _Components = admiral.Components;
        }

        #endregion

        #region Internal-Methods

        internal void StartMcpListener()
        {
            // McpHttpServer.StartAsync binds its HttpListener synchronously and then loops accepting requests, so the
            // returned task is already faulted (or completed) when the bind failed, for example because the port is in
            // use. Running it unobserved on a background task used to swallow that failure: the Admiral logged "MCP
            // server started" and ran without MCP. Fail startup instead, the same way a REST bind failure does.
            Task listen;
            try
            {
                listen = _Components.McpServer.StartAsync(_Components.TokenSource.Token);
            }
            catch (Exception ex) when (ex is System.Net.HttpListenerException || ex is System.Net.Sockets.SocketException || ex is InvalidOperationException)
            {
                throw new ListenerBindException("MCP", _Components.Settings.Rest.Hostname, _Components.Settings.McpPort, "MCP server could not listen on " + _Components.Settings.Rest.Hostname + ":" + _Components.Settings.McpPort + ": " + ex.Message, ex);
            }

            if (listen.IsCompleted)
            {
                Exception? cause = listen.Exception?.GetBaseException();
                throw new ListenerBindException("MCP", _Components.Settings.Rest.Hostname, _Components.Settings.McpPort, "MCP server could not listen on " + _Components.Settings.Rest.Hostname + ":" + _Components.Settings.McpPort + ": "
                    + (cause != null ? cause.Message : "the listener stopped immediately"), cause);
            }

            if (!Armada.Server.Mcp.VoltaicHostGuard.Install(_Components.McpServer, _Components.Settings.Rest.Hostname))
                _Components.Logging.Warn(_Header + "the Host of MCP requests is not checked by Armada; the listener of the MCP library could not be read");

            foreach (string failed in Armada.Server.Mcp.VoltaicLoopbackHosts.AddMissing(_Components.McpServer, _Components.Settings.Rest.Hostname, _Components.Settings.McpPort))
            {
                // .NET takes no prefix with an IPv6 literal on some systems, and no client that Armada configures uses one.
                string message = _Header + "MCP clients of this machine must use " + Armada.Core.Services.ArmadaMcpConfigBuilder.GetMcpUrl(_Components.Settings.McpPort, Armada.Core.Services.ArmadaMcpConfigBuilder.ClientHostFor(_Components.Settings.Rest.Hostname)) + ": the MCP listener does not answer to " + failed;
                if (failed.StartsWith("[::1]", StringComparison.Ordinal)) _Components.Logging.Debug(message);
                else _Components.Logging.Warn(message);
            }

            _Components.McpListenTask = listen.ContinueWith(t =>
            {
                if (t.IsFaulted && !_Components.TokenSource.IsCancellationRequested)
                {
                    _Components.Logging.Warn(_Header + "MCP listener on port " + _Components.Settings.McpPort + " stopped: " + t.Exception?.GetBaseException().ToString());
                }
            }, TaskScheduler.Default);
        }

        internal async Task<AuthenticationResult> AuthenticateMcpRequestAsync(System.Net.HttpListenerRequest request)
        {
            // MCP is authenticated by default (Decision D2). A presented credential must be valid; its tenant, user, and
            // role claims flow into the tool handlers through Voltaic's ambient RpcCallContext so MCP tools are scoped
            // per caller, matching the REST API. A personal token, a harness token and the token of a captain's run are
            // accepted. A person's session is not: an agent acts here, and a session would count as its person. A request
            // with no credential is refused wherever it comes from.
            string? authHeader = request.Headers["Authorization"];
            string? tokenHeader = request.Headers["X-Token"];
            bool presented = !String.IsNullOrEmpty(authHeader) || !String.IsNullOrEmpty(tokenHeader);

            if (presented)
            {
                string? address = request.RemoteEndPoint?.Address?.ToString();
                bool guessable = !String.IsNullOrEmpty(authHeader);
                if (guessable)
                {
                    TimeSpan? retryAfter = _Components.LoginRateLimiter?.CheckAddress(address);
                    if (retryAfter != null)
                    {
                        string seconds = LoginRateLimiter.ToRetryAfterSeconds(retryAfter.Value);
                        AuthenticationResult limited = new AuthenticationResult
                        {
                            IsAuthenticated = false,
                            StatusCode = 429,
                            ErrorMessage = "Too many failed attempts; try again in " + seconds + " seconds"
                        };
                        limited.Headers["Retry-After"] = seconds;
                        return limited;
                    }
                }

                AuthContext? ctx = null;
                try
                {
                    ctx = await _Components.AuthenticationService.AuthenticateAsync(authHeader, tokenHeader).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    _Components.Logging.Warn(_Header + "MCP caller authentication error: " + ex.Message);
                }

                if (ctx == null || !ctx.IsAuthenticated || String.IsNullOrEmpty(ctx.UserId))
                {
                    // A run token that is over names itself, so the run learns why. It was minted here: it is no guess.
                    if (ctx?.RefusalCode != null)
                    {
                        string refusal = ctx.RefusalCode + ": " + ctx.RefusalMessage;
                        return AuthenticationResult.BearerChallenge(null, "invalid_token", refusal, refusal);
                    }

                    if (guessable) _Components.LoginRateLimiter?.RecordAddressFailure(address);
                    return AuthenticationResult.BearerChallenge(null, "invalid_token", "Invalid or expired credential", "Invalid or expired credential.");
                }

                if (!CredentialSurface.AllowsMcp(ctx))
                    return AuthenticationResult.BearerChallenge(null, "invalid_token", "Credential not accepted here", "MCP takes a personal or a harness token (armada token create), not a " + ctx.CredentialKind + " credential.");

                // Hosted mode (2.0.0): a user's MCP calls share the tenant's per-minute budget with its REST calls, and those of
                // employees' runs have a budget of their own.
                TimeSpan? tenantRetry = _Server.Routes.TenantRetryAfter(ctx);
                if (tenantRetry != null)
                {
                    string seconds = LoginRateLimiter.ToRetryAfterSeconds(tenantRetry.Value);
                    AuthenticationResult throttled = new AuthenticationResult
                    {
                        IsAuthenticated = false,
                        StatusCode = 429,
                        ErrorMessage = "This account sent too many requests; try again in " + seconds + " seconds"
                    };
                    throttled.Headers["Retry-After"] = seconds;
                    return throttled;
                }

                AuthenticationResult result = new AuthenticationResult { IsAuthenticated = true, Principal = ctx.UserId };

                // The claims say which run or credential is calling. A turn of a conversation also carries the conversation, which
                // the tool gate uses to turn every change it asks for into a proposal.
                result.Claims = McpCallerClaims.From(ctx);
                return result;
            }

            return AuthenticationResult.BearerChallenge(null, null, null, "Authentication required: present Authorization: Bearer <token> with a personal or harness token (armada token create).");
        }

        /// <summary>
        /// Adapts Armada's JsonElement-based tool handler to Voltaic's RpcParameters-based
        /// RegisterTool signature, so the tool handlers themselves do not need to change.
        /// </summary>
        internal void RegisterAdaptedTool(string name, string description, object inputSchema, Func<System.Text.Json.JsonElement?, Task<object>> handler)
        {
            // Every tool goes through the Ask Armada gate: calls made by a conversation turn become proposals unless
            // read-only or auto-approved; all other calls run unchanged. The original handler is kept for in-process
            // execution of approved proposals and quick actions.
            handler = AuthorizeMcpTool(name, handler);
            handler = _Components.AskActions.WrapTool(name, handler);
            handler = FollowWork(name, handler);
            // The record is outermost, so a call that a freeze refuses is recorded as refused.
            handler = _Components.McpRecords.Wrap(name, Mcp.McpToolTrace.Wrap(_Components.Database, name, GateRuns(name, handler)));
            inputSchema = Records.McpCallRecords.SchemaOf(name, inputSchema);
            lock (_Components.RegisteredMcpToolsLock)
            {
                _Components.RegisteredMcpTools.Add(name);
                _Components.RegisteredMcpToolDescriptors.Add(new CaptainToolSummary
                {
                    Name = name,
                    Description = description,
                    InputSchemaJson = System.Text.Json.JsonSerializer.Serialize(inputSchema),
                    RegistrationSource = "Armada MCP"
                });
            }
            _Components.McpArguments.Declare(name, inputSchema);
            bool strict = McpToolAuthorizationRegistry.GetOrDefault(name).ActionClass == ToolActionClassEnum.Act;
            _Components.McpServer.RegisterTool(name, description, inputSchema, async (RpcParameters? parameters, CancellationToken callToken) =>
            {
                System.Text.Json.JsonElement? args = null;
                if (parameters != null && parameters.HasValue && !string.IsNullOrEmpty(parameters.RawJson))
                {
                    using System.Text.Json.JsonDocument doc = System.Text.Json.JsonDocument.Parse(parameters.RawJson);
                    args = doc.RootElement.Clone();
                }

                // The call's token (cancelled when the client cancels or drops the call) flows to handlers that wait,
                // such as cli_permission_prompt. Set inside this async lambda, so it never leaks to the caller's flow.
                McpToolHelpers.SetCallToken(callToken);
                // An argument no tool declares is refused (UnknownArgument), for a run that acts also one only another tool declares, and a typed tool error is sent with isError
                // true; see McpToolCallAdapter.
                McpToolError? unknown = _Components.McpArguments.RejectUnknownArguments(name, args, strict && CallerKinds.IsRun(McpToolHelpers.ResolveCallerContext()), out string? ignored);
                if (unknown != null) return Armada.Server.Mcp.McpToolCallAdapter.ToTransportResult(unknown);
                if (ignored != null) _Components.Logging.Warn(_Header + "MCP tool " + name + " was called with argument " + ignored + ", which it does not declare");
                try
                {
                    object answer = await handler(args).ConfigureAwait(false);
                    ToolServerTelemetry.RecordCall(ToolServerTelemetry.ArmadaSource, answer is not McpToolError);
                    return Armada.Server.Mcp.McpToolCallAdapter.ToTransportResult(answer);
                }
                catch (CollectionLimitExceededException limit)
                {
                    ToolServerTelemetry.RecordCall(ToolServerTelemetry.ArmadaSource, false);
                    // A collection over its limit is a typed InvalidArgument (Code CollectionLimitExceeded), never a
                    // generic tool failure.
                    return Armada.Server.Mcp.McpToolCallAdapter.ToTransportResult(McpToolError.FromException(limit));
                }
                catch (PagingException paging)
                {
                    // A refused paging style or continuation token is a typed InvalidArgument with its own Code.
                    return Armada.Server.Mcp.McpToolCallAdapter.ToTransportResult(McpToolError.FromException(paging));
                }
            });
        }

        /// <summary>
        /// Wrap a tool handler with the check of <see cref="McpAuthorityGate"/>: its declared requirement, the person-only
        /// acts and the authority of employees, judged
        /// against the caller of each call (the MCP request's credential, the loopback default context, or the Ask
        /// Armada caller an approved proposal runs as). Undeclared tools fail closed to AdminOnly. A refused call returns
        /// <see cref="McpToolError"/> with <see cref="McpToolErrorCodeEnum.Forbidden"/>.
        /// </summary>
        internal Func<System.Text.Json.JsonElement?, Task<object>> AuthorizeMcpTool(string name, Func<System.Text.Json.JsonElement?, Task<object>> handler)
        {
            if (!McpToolAuthorizationRegistry.TryGet(name, out AuthorizationRequirement? _))
                _Components.Logging.Warn(_Header + "MCP tool " + name + " has no declared authorization requirement; treating it as AdminOnly");
            return new McpAuthorityGate(_Components.Database, _Components.Authority) { Heartbeat = _Components.RunHeartbeat, Arguments = _Components.McpArguments }.Wrap(name, handler);
        }

        /// <summary>
        /// Follow what an employee's run started outside a conversation. The tools of a conversation link their own work.
        /// </summary>
        private Func<System.Text.Json.JsonElement?, Task<object>> FollowWork(string name, Func<System.Text.Json.JsonElement?, Task<object>> handler)
        {
            return async (System.Text.Json.JsonElement? args) =>
            {
                object result = await handler(args).ConfigureAwait(false);
                AuthContext caller = McpToolHelpers.ResolveCallerContext();
                if (result is McpToolError || String.IsNullOrEmpty(caller.EmployeeId) || !String.IsNullOrEmpty(caller.ConversationId)) return result;
                try
                {
                    await _Components.AskTracker.FollowAsync(caller, name, args?.GetRawText(), result as string ?? System.Text.Json.JsonSerializer.Serialize(result)).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    // The work exists and is seen on its own page; only its notice is missing.
                    _Components.Logging.Warn(_Header + "could not follow the work that " + name + " started: " + ex.Message);
                }

                return result;
            };
        }

        /// <summary>
        /// The outermost check: what the run behind a run token may call at all, and what a freeze leaves open. It comes
        /// before the Ask Armada gate, so a held turn cannot even propose.
        /// </summary>
        private Func<System.Text.Json.JsonElement?, Task<object>> GateRuns(string name, Func<System.Text.Json.JsonElement?, Task<object>> handler)
        {
            return async (System.Text.Json.JsonElement? args) =>
            {
                McpToolError? refused = await McpRunScope.FindRefusalAsync(_Components.FreezeGate, McpToolHelpers.ResolveCallerContext(), name, default, _Components.Database).ConfigureAwait(false);
                return refused ?? await handler(args).ConfigureAwait(false);
            };
        }

        private static void AddClaim(Dictionary<string, string> claims, string name, string? value)
        {
            if (!String.IsNullOrEmpty(value)) claims[name] = value;
        }

        internal void RegisterMcpTools()
        {
            McpToolRegistrar.RegisterAll(
                RegisterAdaptedTool,
                _Components.Database,
                _Components.Admiral,
                _Components.Settings,
                _Components.Git,
                _Components.MergeQueue,
                _Components.Docks,
                _Components.LandingService,
                _Components.CheckRunService,
                _Components.ObjectiveService,
                _Components.ReleaseService,
                _Components.DeploymentService,
                _Components.RunbookService,
                () => _Server.Stop(),
                async (captainId) =>
                {
                    Captain? captain = await _Components.Database.Captains.ReadAsync(captainId).ConfigureAwait(false);
                    if (captain != null)
                        await _Components.AgentLifecycle.HandleStopAgentAsync(captain).ConfigureAwait(false);
                },
                _Components.AgentLifecycle,
                _Components.PromptTemplateService,
                _Components.Logging,
                _Components.CaptainTools,
                _Components.ModelEndpointService,
                _Components.HarborService,
                _Components.VesselService,
                _Components.VesselImportService,
                _Components.FleetActionService,
                _Components.VesselHealthService,
                _Components.FleetCategorizationService,
                _Components.CliPermissions,
                _Components.Conversations,
                _Components.AskTurns,
                _Components.AskActions,
                _Components.MissionService,
                _Components.HarborJobControl,
                _Components.StageOutcomeAccess,
                _Components.ModelProbeAccess,
                _Components.BatteryAccess,
                _Components.BlackBox?.Service,
                _Components.BlackBox?.Capture,
                _Components.BlackBox?.Hooks,
                _Components.BlackBox?.Insights.Service,
                _Components.ModelProfileAccess,
                _Components.ModelAlertAccess,
                _Components.UsageAccess,
                _Components.UsageSelectionConfiguration,
                _Server.Events.EmitEventAsync,
                _Components.WebSocketHub,
                _Components.RuntimeLoginAccess,
                _Components.Employees,
                _Components.Freezes,
                _Components.Lineages,
                _Components.AgentAudit,
                _Components.AuthorityGrants,
                _Components.AgentTasks,
                _Components.OrganizationManifests,
                _Components.OrganizationAdvice,
                _Components.TreeOperations,
                _Components.Retunes,
                _Components.Trials,
                _Components.Consults,
                _Components.AgentMessages,
                _Components.Escalations,
                _Components.Disputes,
                _Components.Budgets,
                _Components.Peers,
                _Components.RemoteEmployees,
                new Armada.Core.Services.Routing.AssignmentExplainer(_Components.Database),
                _Components.Artifacts,
                _Components.ScratchWorkspaces,
                _Components.ToolServers == null ? null : new ToolServers.ToolServerAccess(_Components.ToolServers, _Components.Employees, _Components.Settings),
                _Components.VesselScaffolds,
                _Components.SecretGrants,
                _Components.SecretFetch,
                _Components.Publishing?.Access,
                _Components.Releases,
                _Components.EmployeeInbox,
                _Components.Reports,
                _Components.NotificationEndpoints,
                _Components.Notifications,
                _Components.StandingOrders,
                _Components.WakeOutcomes,
                _Components.Triggers,
                () => _Components.Chat?.Voice,
                _Components.Insights);
        }

        /// <summary>
        /// Resolve a model-endpoint id to a usable inference endpoint (enabled, Inference-kind), or null.
        /// Shared by the runtime factory (in-process captains) and the lifecycle handler (Harbor-delegated
        /// captains, whose endpoint is shipped in the launch).
        /// </summary>
        /// <param name="endpointId">Model-endpoint identifier.</param>
        /// <returns>The endpoint, or null when missing, disabled, or not an Inference endpoint.</returns>
        internal Armada.Core.Models.ModelEndpoint? ResolveInferenceEndpoint(string endpointId)
        {
            if (String.IsNullOrEmpty(endpointId)) return null;
            try
            {
                Armada.Core.Models.ModelEndpoint? endpoint = _Components.Database.ModelEndpoints.ReadAsync(endpointId).GetAwaiter().GetResult();
                if (endpoint == null || !endpoint.Enabled || endpoint.Kind != Armada.Core.Enums.ModelEndpointKindEnum.Inference) return null;
                return endpoint;
            }
            catch
            {
                return null;
            }
        }

        #endregion
    }
}
