namespace Armada.Server.Routes
{
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.OpenApi;
    using SyslogLogging;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST API routes for runtime-specific helper operations.
    /// </summary>
    public class RuntimeRoutes
    {
        #region Private-Members

        private readonly LoggingModule _Logging;
        private readonly MuxHostResolver _MuxHosts;
        private readonly Armada.Core.Harbor.HarborRuntimeDetector _Detector;
        private static readonly JsonSerializerOptions _BodyJsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };
        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="logging">Logging.</param>
        /// <param name="muxHosts">Decides where mux runs (the caller's Harbor, or the Admiral host in standalone mode).</param>
        /// <param name="detector">Detects the runtimes installed on the Admiral host with a Harbor's rules, or null for the default detector.</param>
        /// <exception cref="ArgumentNullException">Thrown when logging or muxHosts is null.</exception>
        public RuntimeRoutes(LoggingModule logging, MuxHostResolver muxHosts, Armada.Core.Harbor.HarborRuntimeDetector? detector = null)
        {
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
            _MuxHosts = muxHosts ?? throw new ArgumentNullException(nameof(muxHosts));
            _Detector = detector ?? new Armada.Core.Harbor.HarborRuntimeDetector();
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register routes with the application.
        /// </summary>
        public void Register(
            Webserver app,
            Func<WatsonWebserver.Core.HttpContextBase, Task<AuthContext>> authenticate,
            IAuthorizationService authz)
        {
            app.Get("/api/v1/runtimes/installed", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                if (!authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery))
                {
                    req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
                    return (object)new ApiErrorResponse
                    {
                        Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                        Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
                    };
                }

                // Detection runs CLI lookups (and pi --help), so it runs off the request thread.
                List<HarborCapability> runtimes = await Task.Run(() => _Detector.Detect()).ConfigureAwait(false);
                return new AdmiralRuntimeInventory { Runtimes = runtimes, CheckedUtc = DateTime.UtcNow };
            },
            api => api
                .WithTag("Runtimes")
                .WithSummary("List the runtimes installed on the Admiral host")
                .WithDescription("Which runtimes the Admiral host can run, in the same shape a Harbor advertises them in Harbor.Capabilities: one entry per AgentRuntimeEnum name with Available and a Detail (the resolved CLI path, or why it is missing). Every CLI harness is checked with the Harbor's rules: Claude Code (claude), Codex (codex), Gemini (gemini), Cursor (cursor-agent), Mux (mux), OpenCode (opencode), Pi (pi, which must identify itself as pi) and Antigravity (agy). ApiEndpoint has no CLI and is always available. Read-only; any authenticated caller.")
                .WithResponse(200, OpenApiJson.For<AdmiralRuntimeInventory>("Runtimes installed on the Admiral host"))
                .WithSecurity("ApiKey"));

            app.Get("/api/v1/runtimes/mux/endpoints", async (ApiRequest req) =>
            {
                EnumerationQuery query = new EnumerationQuery();
                query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                return await EnumerateMuxEndpointsAsync(req, authenticate, authz, query).ConfigureAwait(false);
            },
            api => api
                .WithTag("Runtimes")
                .WithSummary("Enumerate saved Mux endpoints")
                .WithDescription("One page of the endpoints configured in the selected Mux config directory, ordered by name, with secret values redacted. mux reads its whole configuration file, so the Admiral pages its answer: Objects is one page and TotalRecords counts every saved endpoint. Mux runs on the caller's connected Harbor (or another Harbor the tenant may use); only a standalone Admiral with no eligible Harbor runs it locally.")
                .WithPaging()
                .WithParameter(OpenApiParameterMetadata.Query("configDirectory", "Optional Mux config directory override (a path on the machine that runs mux)", false))
                .WithParameter(OpenApiParameterMetadata.Query("harborId", "Optional Harbor whose mux to ask; by default the caller's own connected Harbor", false))
                .WithResponse(200, OpenApiJson.For<MuxEndpointPage>("One page of Mux endpoints"))
                .WithResponse(400, OpenApiJson.ForEither<ApiErrorResponse, MuxEndpointPage>("The request is wrong, or mux failed (ErrorCode)"))
                .WithResponse(503, OpenApiJson.For<ApiStatusErrorResponse>("No host can run mux (Error ServiceUnavailable)"))
                .WithSecurity("ApiKey"));

            app.Post("/api/v1/runtimes/mux/endpoints/enumerate", async (ApiRequest req) =>
            {
                EnumerationQuery query;
                try
                {
                    query = EnumerationRequestReader.Read(req, _BodyJsonOptions);
                }
                catch (JsonException ex)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = "Invalid enumeration query: " + ex.Message };
                }

                return await EnumerateMuxEndpointsAsync(req, authenticate, authz, query).ConfigureAwait(false);
            },
            api => api
                .WithTag("Runtimes")
                .WithSummary("Enumerate saved Mux endpoints (body query)")
                .WithDescription("The POST twin of GET /api/v1/runtimes/mux/endpoints: paging comes from the JSON body (EnumerationQuery: MaxResults 1 to 1000, default 10, Skip, ContinuationToken) with querystring values applied on top; configDirectory and harborId are querystring parameters.")
                .WithParameter(OpenApiParameterMetadata.Query("configDirectory", "Optional Mux config directory override (a path on the machine that runs mux)", false))
                .WithParameter(OpenApiParameterMetadata.Query("harborId", "Optional Harbor whose mux to ask; by default the caller's own connected Harbor", false))
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false))
                .WithResponse(200, OpenApiJson.For<MuxEndpointPage>("One page of Mux endpoints"))
                .WithResponse(400, OpenApiJson.ForEither<ApiErrorResponse, MuxEndpointPage>("The request is wrong, or mux failed (ErrorCode)"))
                .WithResponse(503, OpenApiJson.For<ApiStatusErrorResponse>("No host can run mux (Error ServiceUnavailable)"))
                .WithSecurity("ApiKey"));

            app.Get("/api/v1/runtimes/mux/endpoints/{name}", async (ApiRequest req) =>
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
                    string endpointName = RouteParameters.Get(req, "name");
                    string? configDirectory = QueryValueReader.Read(req.Query, "configDirectory");
                    MuxHost host = await _MuxHosts.ResolveAsync(ctx.TenantId, ctx.UserId, QueryValueReader.Read(req.Query, "harborId"), null).ConfigureAwait(false);
                    if (host.Executor == null)
                    {
                        req.Http.Response.StatusCode = 503;
                        return new ApiStatusErrorResponse(Armada.Core.Enums.ApiStatusErrorCodeEnum.ServiceUnavailable, host.Error ?? "No host can run mux.");
                    }

                    MuxEndpointShowResult result = await new MuxCliService(_Logging, host.Executor).ShowEndpointAsync(endpointName, configDirectory).ConfigureAwait(false);
                    result.HarborId = host.HarborId;
                    if (!result.Success)
                    {
                        req.Http.Response.StatusCode = MapMuxErrorStatusCode(result.ErrorCode);
                    }

                    return (object)result;
                }
                catch (CollectionLimitExceededException ex)
                {
                    return RouteErrorMapper.LimitExceeded(req, ex);
                }
                catch (Exception ex)
                {
                    req.Http.Response.StatusCode = 400;
                    return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = ex.Message };
                }
            },
            api => api
                .WithTag("Runtimes")
                .WithSummary("Inspect a saved Mux endpoint")
                .WithDescription("Returns one configured Mux endpoint, including tool capability and redacted header names.")
                .WithParameter(OpenApiParameterMetadata.Path("name", "Mux endpoint name"))
                .WithParameter(OpenApiParameterMetadata.Query("configDirectory", "Optional Mux config directory override (a path on the machine that runs mux)", false))
                .WithParameter(OpenApiParameterMetadata.Query("harborId", "Optional Harbor whose mux to ask; by default the caller's own connected Harbor", false))
                .WithResponse(200, OpenApiJson.For<MuxEndpointShowResult>("Mux endpoint details"))
                .WithResponse(404, OpenApiJson.For<MuxEndpointShowResult>("Mux has no such endpoint (ErrorCode endpoint_not_found)"))
                .WithResponse(503, OpenApiJson.For<ApiStatusErrorResponse>("No host can run mux (Error ServiceUnavailable)"))
                .WithResponse(400, OpenApiJson.ForEither<ApiErrorResponse, MuxEndpointShowResult>("The request is wrong, or mux failed (ErrorCode)"))
                .WithSecurity("ApiKey"));
        }

        #endregion

        #region Private-Methods

        private async Task<object?> EnumerateMuxEndpointsAsync(
            ApiRequest req,
            Func<WatsonWebserver.Core.HttpContextBase, Task<AuthContext>> authenticate,
            IAuthorizationService authz,
            EnumerationQuery query)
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
                string? configDirectory = QueryValueReader.Read(req.Query, "configDirectory");
                MuxHost host = await _MuxHosts.ResolveAsync(ctx.TenantId, ctx.UserId, QueryValueReader.Read(req.Query, "harborId"), null).ConfigureAwait(false);
                if (host.Executor == null)
                {
                    req.Http.Response.StatusCode = 503;
                    return new ApiStatusErrorResponse(Armada.Core.Enums.ApiStatusErrorCodeEnum.ServiceUnavailable, host.Error ?? "No host can run mux.");
                }

                MuxEndpointPage page = await new MuxCliService(_Logging, host.Executor).EnumerateEndpointsAsync(configDirectory, query).ConfigureAwait(false);
                page.HarborId = host.HarborId;
                if (!page.Success) req.Http.Response.StatusCode = MapMuxErrorStatusCode(page.ErrorCode);
                return page;
            }
            catch (CollectionLimitExceededException ex)
            {
                return RouteErrorMapper.LimitExceeded(req, ex);
            }
            catch (Exception ex) when (!(ex is PagingException))
            {
                req.Http.Response.StatusCode = 400;
                return new ApiErrorResponse { Error = ApiResultEnum.BadRequest, Message = ex.Message };
            }
        }

        private static int MapMuxErrorStatusCode(string? errorCode)
        {
            return errorCode?.Trim().ToLowerInvariant() switch
            {
                "endpoint_not_found" => 404,
                _ => 400
            };
        }

        #endregion
    }
}
