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
    /// REST routes for messages and their threads. A person sends to employees here; an employee sends with send_message. <see cref="AgentMessageService"/> decides who may send and read.
    /// </summary>
    public class AgentMessageRoutes
    {
        #region Private-Members

        private const string _Tag = "Messages";
        private readonly AgentMessageService _Messages;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="service">Service.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public AgentMessageRoutes(AgentMessageService service, JsonSerializerOptions jsonOptions)
        {
            _Messages = service ?? throw new ArgumentNullException(nameof(service));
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

            app.Post("/api/v1/messages", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                AgentMessage sent = await _Messages.SendAsync(ctx, ReadBody<MessageSendRequest>(req) ?? new MessageSendRequest(), req.Http.Token).ConfigureAwait(false);
                req.Http.Response.StatusCode = 201;
                return sent;
            }), api => Errors(api.WithTag(_Tag).WithSummary("Send a message")
                .WithDescription("Sends a message to employees, or answers a thread. A person may message every employee they can see. It is filed in the inbox of each recipient, whose next turn reads it; Urgent wakes the recipient. Leave To out in an answer to reach everybody else in the thread. Refused with 409 and Data.Code Frozen while a freeze holds a recipient, ThreadClosed on a closed thread, and GuardTripped when the thread is full, which closes it. A run of an employee also needs a line to each recipient (NoLine) and is bounded by the hop limit and the send rate.")
                .WithRequestBody(OpenApiJson.BodyFor<MessageSendRequest>("The message", true)))
                .WithResponse(201, OpenApiJson.For<AgentMessage>("The message, with its thread and recipients"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("Refused. Data.Code names why (HoldErrorDetail)")));

            app.Post("/api/v1/messages/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                AgentMessageEnumerateRequest query = ReadBody<AgentMessageEnumerateRequest>(req) ?? new AgentMessageEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Messages.EnumerateAsync(ctx, query, query.ToCriteria(), req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Enumerate messages")
                .WithDescription("One page of messages with their recipients, newest first. An administrator sees those of the tenant; anyone else sees those they sent or got and those of work that answers to them. Filters: MessageThreadId, EmployeeId (sent or got), Urgency, LineageId and the created-time range. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<AgentMessageEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<AgentMessage>>("One page of messages")));

            app.Post("/api/v1/message-threads/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                MessageThreadEnumerateRequest query = ReadBody<MessageThreadEnumerateRequest>(req) ?? new MessageThreadEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Messages.EnumerateThreadsAsync(ctx, query, query.ToCriteria(), req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Enumerate message threads")
                .WithDescription("One page of threads, newest first. Filters: Status (Open or Closed), EmployeeId (takes part), LineageId and the created-time range. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<MessageThreadEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<MessageThread>>("One page of threads")));

            app.Get("/api/v1/message-threads/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Messages.ReadThreadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Get a message thread")
                .WithDescription("Returns a thread with its messages, oldest first, the latest 200 when there are more.")))
                .WithResponse(200, OpenApiJson.For<MessageThreadDetail>("Thread with its messages")));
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
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Thread ID (mth_ prefix)"));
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
