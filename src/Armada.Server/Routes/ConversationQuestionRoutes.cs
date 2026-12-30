namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Models;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.Ask;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// REST routes for a person's answer to the questions an employee asked in a conversation. The questions themselves are read
    /// with the messages of the conversation. <see cref="QuestionAnswerService"/> decides who may answer.
    /// </summary>
    public class ConversationQuestionRoutes
    {
        #region Private-Members

        private readonly QuestionAnswerService _Answers;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="answers">Answer service.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public ConversationQuestionRoutes(QuestionAnswerService answers, JsonSerializerOptions jsonOptions)
        {
            _Answers = answers ?? throw new ArgumentNullException(nameof(answers));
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

            app.Post("/api/v1/conversations/{id}/questions/{questionSetId}/answer", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Answers.AnswerAsync(ctx, RouteParameters.Get(req, "id"), RouteParameters.Get(req, "questionSetId"), ReadBody(req), req.Http.Token).ConfigureAwait(false)),
                api => Describe(api.WithSummary("Answer the questions of a conversation")
                .WithDescription("Answers an open question set (QuestionSet of a Question message): one entry in Answers for each question, which names it by number (Question, from 1) and has Choices (option numbers from 1; for YesNo 1 is yes and 2 is no), Text, or both. Only MultiChoice takes several choices. The answer becomes the person's message in the conversation, with the labels instead of the numbers, and starts the next turn, or waits for the one under way. Only a signed-in person who may write in the conversation answers. The first answer wins: 409 with Data.Code QuestionClosed when the set was answered, dismissed or superseded.")
                .WithRequestBody(OpenApiJson.BodyFor<ConversationQuestionAnswerRequest>("One answer for each question", true)))
                .WithResponse(200, OpenApiJson.For<ConversationQuestionAnswerResponse>("The answered set, its message, and the turn or the place in the queue")));

            app.Post("/api/v1/conversations/{id}/questions/{questionSetId}/dismiss", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Answers.DismissAsync(ctx, RouteParameters.Get(req, "id"), RouteParameters.Get(req, "questionSetId"), req.Http.Token).ConfigureAwait(false)),
                api => Describe(api.WithSummary("Dismiss the questions of a conversation")
                .WithDescription("Closes an open question set without an answer. No turn starts, and the employee may ask again later. Only a signed-in person who may write in the conversation dismisses it. 409 with Data.Code QuestionClosed when it no longer waits."))
                .WithResponse(200, OpenApiJson.For<ConversationQuestionSet>("The dismissed set")));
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

        private ConversationQuestionAnswerRequest? ReadBody(ApiRequest req)
        {
            string? text = req.Http.Request.DataAsString;
            return String.IsNullOrWhiteSpace(text) ? null : JsonSerializer.Deserialize<ConversationQuestionAnswerRequest>(text, _JsonOptions);
        }

        private static OpenApiRouteMetadata Describe(OpenApiRouteMetadata api)
        {
            return api
                .WithTag("Conversations")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Conversation ID (ath_ prefix)"))
                .WithParameter(OpenApiParameterMetadata.Path("questionSetId", "Question set ID (cqs_ prefix)"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed. Data.Code is PersonOnly for a caller that is not a signed-in person (HoldErrorDetail)"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound())
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("It no longer waits (Data.Code QuestionClosed), or the executive is retired or its captain is off"));
        }

        #endregion
    }
}
