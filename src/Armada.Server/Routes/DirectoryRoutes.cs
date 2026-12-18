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
    /// REST routes for the directory, Agent Cards and team connections (AG-3.9 to AG-3.11).
    /// </summary>
    public class DirectoryRoutes
    {
        #region Private-Members

        private const string _DirectoryTag = "Directory";
        private const string _CardTag = "Agent Cards";
        private const string _ConnectionTag = "Team Connections";
        private readonly EmployeeDirectoryService _Directory;
        private readonly AgentCardService _Cards;
        private readonly TeamConnectionService _Connections;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="directory">Directory service.</param>
        /// <param name="cards">Agent Card service.</param>
        /// <param name="connections">Team connection service.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public DirectoryRoutes(EmployeeDirectoryService directory, AgentCardService cards, TeamConnectionService connections, JsonSerializerOptions jsonOptions)
        {
            _Directory = directory ?? throw new ArgumentNullException(nameof(directory));
            _Cards = cards ?? throw new ArgumentNullException(nameof(cards));
            _Connections = connections ?? throw new ArgumentNullException(nameof(connections));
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

            app.Get("/api/v1/directory", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                DirectorySearchRequest query = new DirectorySearchRequest();
                query.ApplyPagingQuerystring(key => QueryValueReader.Read(req.Query, key));
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Directory.SearchAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_DirectoryTag).WithSummary("Search the directory")
                .WithDescription("Finds employees by duty, skill (ID or name), tag (a duty or a skill category, lowercase) and text (every word in the name, handle, title or description), across the whole organization. Each match says how to reach it: Self, Direct (manager, report, team connection or shared employee), ThroughManager (via the common manager) or Unreachable (another organization). An employee's run searches from itself and does not see unreachable employees; a person sees every employee they may, and the reach from one when From names it. Managers, reports, connected and shared employees come in full, with their description.")
                .WithPaging()
                .WithParameter(OpenApiParameterMetadata.Query("duty", "A duty, such as Build or Judge", false))
                .WithParameter(OpenApiParameterMetadata.Query("skill", "A skill ID or name", false))
                .WithParameter(OpenApiParameterMetadata.Query("tag", "A tag: a duty or a skill category", false))
                .WithParameter(OpenApiParameterMetadata.Query("text", "Words to find in the name, handle, title or description", false))
                .WithParameter(OpenApiParameterMetadata.Query("from", "For a person: the employee to measure reach from (emp_ prefix)", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<DirectoryEntry>>("One page of matches, reached directly first")));

            app.Get("/api/v1/employees/{id}/agent-card", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Cards.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(EmployeeId(api.WithTag(_CardTag).WithSummary("Get an employee's Agent Card")
                .WithDescription("The A2A Agent Card generated from the employee as it is now (name, description, version = number of the active revision, a skill per duty and per skill it has), with the overrides written over it and the lint. Exposure says whether the card is published; it is None until a person raises it.")))
                .WithResponse(200, OpenApiJson.For<AgentCardDetail>("Card, overrides and lint")));

            app.Put("/api/v1/employees/{id}/agent-card", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                AgentCardOverrides body = ReadBody<AgentCardOverrides>(req) ?? new AgentCardOverrides();
                return await _Cards.UpdateAsync(ctx, RouteParameters.Get(req, "id"), body, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(EmployeeId(api.WithTag(_CardTag).WithSummary("Override an employee's Agent Card")
                .WithDescription("Replaces what is written over the generated card: description, documentation and icon URLs, provider, input and output modes, and per skill (by its Id, such as duty-build or skill-skl_...) a name, description, tags, examples or Hidden. A skill Id the card does not generate adds a skill. An empty body restores the generated card. A person who may edit the employee writes it, and so does the run of an employee above it.")
                .WithRequestBody(OpenApiJson.BodyFor<AgentCardOverrides>("Overrides", true))))
                .WithResponse(200, OpenApiJson.For<AgentCardDetail>("Card after the change")));

            app.Get("/api/v1/employees/{id}/agent-card/lint", req => HandleAsync(req, authenticate, authz, async ctx =>
                (await _Cards.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)).Lint),
                api => Errors(EmployeeId(api.WithTag(_CardTag).WithSummary("Lint an employee's Agent Card")
                .WithDescription("Checks the card: a missing description, a skill without an example, no skill, and a card over " + AgentCardService.MaxCardBytes + " bytes.")))
                .WithResponse(200, OpenApiJson.For<AgentCardLint>("Findings")));

            app.Post("/api/v1/team-connections", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                TeamConnectionRequest body = ReadBody<TeamConnectionRequest>(req) ?? throw new ArgumentException("A JSON body with FirstEmployeeId and SecondEmployeeId is required.");
                TeamConnection created = await _Connections.CreateAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return created;
            }), api => Errors(api.WithTag(_ConnectionTag).WithSummary("Connect two teams")
                .WithDescription("Joins the subtrees under two employees, so that their employees reach each other directly. The common manager of the two connects teams below it; across organizations, or when no employee is above both, a tenant admin or a person who may edit both does. Two employees in one line of management need no connection.")
                .WithRequestBody(OpenApiJson.BodyFor<TeamConnectionRequest>("The tops of the two teams", true)))
                .WithResponse(201, OpenApiJson.For<TeamConnection>("Connection"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The teams are connected already")));

            app.Post("/api/v1/team-connections/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                TeamConnectionEnumerateRequest query = ReadBody<TeamConnectionEnumerateRequest>(req) ?? new TeamConnectionEnumerateRequest();
                query.ApplyQuerystringOverrides(key => QueryValueReader.Read(req.Query, key));
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Connections.EnumerateAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_ConnectionTag).WithSummary("Enumerate team connections")
                .WithDescription("One page of the team connections of the caller's tenant, newest first. EmployeeId keeps those that reach that employee: ones whose side is it or one of its managers. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<TeamConnectionEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<TeamConnection>>("One page of connections")));

            app.Get("/api/v1/team-connections/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Connections.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(ConnectionId(api.WithTag(_ConnectionTag).WithSummary("Get a team connection")))
                .WithResponse(200, OpenApiJson.For<TeamConnection>("Connection")));

            app.Delete("/api/v1/team-connections/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Connections.DeleteAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(ConnectionId(api.WithTag(_ConnectionTag).WithSummary("Disconnect two teams")
                .WithDescription("Removes a team connection. Whoever may connect the two teams removes it, and so does the employee that made it.")))
                .WithResponse(200, OpenApiJson.For<TeamConnection>("The removed connection")));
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

        private static OpenApiRouteMetadata EmployeeId(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Employee ID (emp_ prefix) or handle"));
        }

        private static OpenApiRouteMetadata ConnectionId(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Team connection ID (tcn_ prefix)"));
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
