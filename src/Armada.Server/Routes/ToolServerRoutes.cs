namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.OpenApi;
    using Armada.Server.Responses;
    using Armada.Server.ToolServers;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes of tool servers (AG-6.10, AG-6.19): registering, changing, removing and probing one, and granting it to an
    /// employee under UseToolServer.
    /// </summary>
    public sealed class ToolServerRoutes
    {
        #region Private-Members

        private const string _Tag = "Tool servers";
        private readonly ToolServerAccess _Access;
        private readonly JsonSerializerOptions _Json;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="access">Tool server acts.</param>
        /// <param name="json">Serializer options.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public ToolServerRoutes(ToolServerAccess access, JsonSerializerOptions json)
        {
            _Access = access ?? throw new ArgumentNullException(nameof(access));
            _Json = json ?? throw new ArgumentNullException(nameof(json));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the routes.
        /// </summary>
        /// <param name="app">Webserver.</param>
        /// <param name="authenticate">Authenticates a request.</param>
        /// <param name="authz">Authorization service.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            ArgumentNullException.ThrowIfNull(app);
            ArgumentNullException.ThrowIfNull(authenticate);
            ArgumentNullException.ThrowIfNull(authz);

            Func<ApiRequest, Func<AuthContext, Task<object>>, Task<object>> authorized = async (req, handler) =>
            {
                AuthContext caller = await authenticate(req.Http).ConfigureAwait(false);
                if (authz.IsAuthorized(caller, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery)) return await handler(caller).ConfigureAwait(false);
                return caller.IsAuthenticated
                    ? Error(req, 403, ApiResultEnum.Forbidden, "You do not have permission to perform this action")
                    : Error(req, 401, ApiResultEnum.NotAuthorized, "Authentication required");
            };

            app.Get("/api/v1/tool-servers", req => authorized(req, async caller =>
                {
                    EnumerationQuery query = new EnumerationQuery();
                    query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                    return await _Access.EnumerateAsync(caller, query, req.Http.Token).ConfigureAwait(false);
                }),
                api => api.WithTag(_Tag).WithSummary("List tool servers").WithDescription("One page of the tenant's tool servers: how each is reached, where it may run, its effect class and its last probe. Environment and Headers name vault secrets, never a value. status filters by health.").WithPaging().WithResponse(200, OpenApiJson.For<EnumerationResult<ToolServer>>("One page")));

            app.Post("/api/v1/tool-servers/enumerate", req => authorized(req, async caller => await _Access.EnumerateAsync(caller, EnumerationRequestReader.Read(req, _Json), req.Http.Token).ConfigureAwait(false)),
                api => api.WithTag(_Tag).WithSummary("Enumerate tool servers").WithDescription("One page of tool servers. A global admin of an Admiral its owner runs sees every tenant's, anyone else their own tenant's. Paging and filters come from the JSON body (EnumerationQuery; status is a health) or the querystring.").WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging", false)).WithResponse(200, OpenApiJson.For<EnumerationResult<ToolServer>>("One page")));

            app.Post("/api/v1/tool-servers", req => authorized(req, async caller => Answer(req, await _Access.CreateAsync(caller, Read<ToolServerRequest>(req), req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("Register a tool server").WithDescription("Tenant admins. Name (letters, digits, '-' and '_', without \"armada\"), Transport Stdio (Command, Arguments, Environment) or Http (Url, checked by the outbound address policy, and Headers), AllowedTools (empty for all), Hosts (admiral and Harbor ids) and the EffectClass a person assigns: ReadOnly, Writes or Outward. Environment and Headers name vault secrets; a server that needs one receives it only when a person grants the secret to it with a secret grant. A hosted Admiral runs no stdio server itself. An employee's call becomes a proposal. The Command, Arguments and Hosts of a stdio server are a stored command." + SecretDestinationRule.Note + HostCommandRule.StoreNote).WithRequestBody(OpenApiJson.BodyFor<ToolServerRequest>("The server", true)).WithResponse(201, OpenApiJson.For<ToolServer>("The server")).WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed, PersonOnly, ElevationRequired, AccountHeld or AdmiralHostAdminOnly")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("A tool server of that name exists")));

            app.Get("/api/v1/tool-servers/{id}", req => authorized(req, async caller => Answer(req, await _Access.GetAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("Get a tool server").WithDescription("A tool server by id (tls_) or name.").WithParameter(OpenApiParameterMetadata.Path("id", "Tool server ID (tls_ prefix) or name")).WithResponse(200, OpenApiJson.For<ToolServer>("The server")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Put("/api/v1/tool-servers/{id}", req => authorized(req, async caller => Answer(req, await _Access.UpdateAsync(caller, RouteParameters.Get(req, "id"), Read<ToolServerRequest>(req), req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("Change a tool server").WithDescription("Tenant admins. A field left out is kept. A change of its command, address or transport sets its health back to Unknown until the next probe. The Command, Arguments and Hosts of a stdio server are a stored command." + SecretDestinationRule.Note + HostCommandRule.StoreNote).WithParameter(OpenApiParameterMetadata.Path("id", "Tool server ID (tls_ prefix) or name")).WithRequestBody(OpenApiJson.BodyFor<ToolServerRequest>("What changes", true)).WithResponse(200, OpenApiJson.For<ToolServer>("The server")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed, PersonOnly, ElevationRequired, AccountHeld or AdmiralHostAdminOnly")).WithResponse(404, OpenApiResponseMetadata.NotFound()).WithResponse(409, OpenApiJson.For<ApiErrorResponse>("A tool server of that name exists")));

            app.Delete("/api/v1/tool-servers/{id}", req => authorized(req, async caller => Answer(req, await _Access.DeleteAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("Remove a tool server").WithDescription("Tenant admins. Removes the server and every grant of it; runs that have it keep it until they end.").WithParameter(OpenApiParameterMetadata.Path("id", "Tool server ID (tls_ prefix) or name")).WithResponse(200, OpenApiJson.For<SuccessResult>("Removed")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/tool-servers/{id}/probe", req => authorized(req, async caller => Answer(req, await _Access.ProbeAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("Probe a tool server").WithDescription("Tenant admins. Asks the server for its tools over MCP (initialize, then tools/list) and records Healthy, Unhealthy or NotProbed (a stdio server that runs only on Harbors) with the tools found. An Http server is reached through the outbound address policy.").WithParameter(OpenApiParameterMetadata.Path("id", "Tool server ID (tls_ prefix) or name")).WithResponse(200, OpenApiJson.For<ToolServerProbeResult>("What the probe found")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Get("/api/v1/employees/{id}/tool-grants", req => authorized(req, async caller => Answer(req, await _Access.ListGrantsAsync(caller, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("List an employee's tool servers").WithDescription("The tool servers granted to an employee under UseToolServer, with each server's name and effect class.").WithParameter(OpenApiParameterMetadata.Path("id", "Employee ID (emp_ prefix) or name")).WithResponse(200, OpenApiJson.For<EmployeeToolGrants>("The grants")).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/employees/{id}/tool-grants", req => authorized(req, async caller => Answer(req, await _Access.GrantAsync(caller, RouteParameters.Get(req, "id"), Read<ToolGrantRequest>(req)?.ToolServerId, req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("Grant a tool server").WithDescription("Tenant admins. Gives a tool server to an employee under UseToolServer; its runs get the server from then on, where the host and harness allow and a shadow run only when it is ReadOnly. Granting it again changes nothing. An employee's call becomes a proposal.").WithParameter(OpenApiParameterMetadata.Path("id", "Employee ID (emp_ prefix) or name")).WithRequestBody(OpenApiJson.BodyFor<ToolGrantRequest>("The server, by id or name", true)).WithResponse(201, OpenApiJson.For<EmployeeToolGrant>("The grant")).WithResponse(400, OpenApiResponseMetadata.BadRequest()).WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Delete("/api/v1/employees/{id}/tool-grants/{serverId}", req => authorized(req, async caller => Answer(req, await _Access.RevokeAsync(caller, RouteParameters.Get(req, "id"), RouteParameters.Get(req, "serverId"), req.Http.Token).ConfigureAwait(false))),
                api => api.WithTag(_Tag).WithSummary("Revoke a tool server grant").WithDescription("Tenant admins. Takes a tool server away from an employee; a run that has it keeps it until it ends.").WithParameter(OpenApiParameterMetadata.Path("id", "Employee ID (emp_ prefix) or name")).WithParameter(OpenApiParameterMetadata.Path("serverId", "Tool server ID (tls_ prefix) or name")).WithResponse(200, OpenApiJson.For<SuccessResult>("Revoked")).WithResponse(404, OpenApiResponseMetadata.NotFound()));
        }

        #endregion

        #region Private-Methods

        private static object Answer(ApiRequest req, ToolServerOutcome outcome)
        {
            if (outcome.Value != null)
            {
                req.Http.Response.StatusCode = outcome.Status;
                return outcome.Value;
            }

            if (outcome.Code != null) return ActRefusalResponse.For(req.Http, new ActRefusal(outcome.Code, outcome.Message ?? "Not done"), outcome.Status);
            ApiResultEnum error = outcome.Status == 404 ? ApiResultEnum.NotFound : outcome.Status == 409 ? ApiResultEnum.Conflict : ApiResultEnum.BadRequest;
            return Error(req, outcome.Status, error, outcome.Message ?? "Not done");
        }

        private static ApiErrorResponse Error(ApiRequest req, int status, ApiResultEnum error, string message)
        {
            req.Http.Response.StatusCode = status;
            return new ApiErrorResponse { Error = error, Message = message };
        }

        private T? Read<T>(ApiRequest req) where T : class
        {
            string body = req.Http.Request.DataAsString;
            if (String.IsNullOrWhiteSpace(body)) return null;
            try
            {
                return JsonSerializer.Deserialize<T>(body, _Json);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        #endregion
    }
}
