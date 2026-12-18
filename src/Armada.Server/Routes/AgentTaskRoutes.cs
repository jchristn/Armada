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
    /// REST routes for agent tasks, which read the tasks that assign_work made. <see cref="AgentTaskService"/> decides which
    /// ones a caller may see.
    /// </summary>
    public class AgentTaskRoutes
    {
        #region Private-Members

        private const string _Tag = "Agent tasks";
        private readonly AgentTaskService _Tasks;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="tasks">Task service.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public AgentTaskRoutes(AgentTaskService tasks, JsonSerializerOptions jsonOptions)
        {
            _Tasks = tasks ?? throw new ArgumentNullException(nameof(tasks));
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

            app.Post("/api/v1/agent-tasks/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                AgentTaskEnumerateRequest query = ReadBody<AgentTaskEnumerateRequest>(req) ?? new AgentTaskEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Tasks.EnumerateAsync(ctx, query, query.ToCriteria(), req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Enumerate agent tasks")
                .WithDescription("One page of tasks, newest first. A task is one request to an employee: a manager's assignment of an objective, a voyage, a mission or a question to a direct report. Its states are A2A's: Submitted, Working, InputRequired, AuthRequired, Completed, Failed, Canceled, Rejected. An administrator sees those of the tenant; anyone else sees the ones they asked for or that run for them. Filters: Status (the state), Kind, EmployeeId (given or gave), LineageId, VoyageId, MissionId, ObjectiveId and the created-time range. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<AgentTaskEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<AgentTask>>("One page of tasks")));

            app.Get("/api/v1/agent-tasks/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Tasks.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Get an agent task")
                .WithDescription("Returns a task with its history, oldest step first, at most 200 steps. A task that stands for a voyage is brought up to date with it first.")))
                .WithResponse(200, OpenApiJson.For<AgentTaskDetail>("Task with its history")));

            app.Post("/api/v1/agent-tasks/{id}/cancel", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Tasks.CancelAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Cancel an agent task")
                .WithDescription("Cancels a task that has not ended: the voyage it stands for is cancelled with it, and a question not yet read is withdrawn. Whoever asked for the task may cancel it, and so may an administrator of the tenant. A task that has ended answers 409. A task an A2A caller made shows Canceled to that caller too.")))
                .WithResponse(200, OpenApiJson.For<AgentTask>("The task, Canceled"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The task has ended")));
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
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Task ID (tsk_ prefix)"));
        }

        private static OpenApiRouteMetadata Errors(OpenApiRouteMetadata api)
        {
            return api
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed. Data.Code is PersonOnly when no token may do it (HoldErrorDetail)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound());
        }

        #endregion
    }
}
