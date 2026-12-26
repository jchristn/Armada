namespace Armada.Server.Routes
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.Ask;

    /// <summary>
    /// REST API route for the operator "needs you" inbox.
    /// </summary>
    public class InboxRoutes
    {
        private readonly InboxService _inbox;
        private readonly InboxAnswers _answers;
        private readonly JsonSerializerOptions _jsonOptions;

        /// <summary>
        /// Instantiate.
        /// </summary>
        public InboxRoutes(InboxService inbox, InboxAnswers answers, JsonSerializerOptions jsonOptions)
        {
            _inbox = inbox ?? throw new ArgumentNullException(nameof(inbox));
            _answers = answers ?? throw new ArgumentNullException(nameof(answers));
            _jsonOptions = jsonOptions ?? throw new ArgumentNullException(nameof(jsonOptions));
        }

        /// <summary>
        /// Register routes with the application.
        /// </summary>
        public void Register(
            Webserver app,
            Func<HttpContextBase, Task<AuthContext>> authenticate,
            IAuthorizationService authz)
        {
            app.Post("/api/v1/inbox/enumerate", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                EnumerationQuery query = EnumerationRequestReader.Read(req, _jsonOptions);
                return await _inbox.EnumerateAsync(ctx, query).ConfigureAwait(false);
            },
            api => api
                .WithTag("Inbox")
                .WithSummary("Enumerate the needs-you inbox")
                .WithDescription("One page of the items awaiting operator attention, paged at each source (missions, merge entries, and deployments are paged and counted in the database). Kinds are listed in a fixed urgency order (" + String.Join(", ", InboxService.KindOrder) + "), newest first within a kind; TotalRecords is the exact count. What the caller snoozed is left out; Status Snoozed returns only that. Paging and filters come from the JSON body (EnumerationQuery) or the querystring (maxResults 1 to 1000, default 10, skip, continuationToken).")
                .WithRequestBody(OpenApiJson.BodyFor<EnumerationQuery>("Paging and filters", false))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<InboxItem>>("One page")));

            app.Post("/api/v1/inbox/dismiss", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                AttentionSignals signals = AttentionSignals.Read(name => Records.RequestRecords.QueryValue(req.Http, name), req.Http.Request.Headers.Get("User-Agent"));
                InboxAnswerResult<InboxDismissResult> result = await _answers.DismissAsync(ctx, _inbox, Body<InboxDismissRequest>(req) ?? new InboxDismissRequest(), signals).ConfigureAwait(false);
                return result.Value ?? (object)Refused(req, result);
            },
            api => api
                .WithTag("Inbox")
                .WithSummary("Dismiss notices and named failures")
                .WithDescription("Dismisses the items named in Ids, or every notice the caller has (Tier Notice) when Ids is empty. A model alert is ignored as its own answer does; any other notice is hidden from the caller for 30 days. A failure (background_job_failed, merge_failed, landing_failed, failed or deployment_failed) goes only when it is named, and is hidden from the caller only: the task, merge entry, mission or deployment and what others see do not change, and when the same item fails again it comes back. A merge that waits for an unreachable remote and a held release tag are live conditions and stay. Every other item is never dismissed and comes back in Kept, as does an ID the caller may not see.")
                .WithRequestBody(OpenApiJson.BodyFor<InboxDismissRequest>("Which items", false))
                .WithResponse(200, OpenApiJson.For<InboxDismissResult>("What was dismissed and what stays"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest()));

            app.Get("/api/v1/inbox/{id}", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                InboxAnswerResult<InboxItemDetail> result = await _answers.ReadAsync(ctx, req.Parameters["id"]).ConfigureAwait(false);
                return result.Value ?? (object)Refused(req, result);
            },
            api => api
                .WithTag("Inbox")
                .WithSummary("Read an inbox item")
                .WithDescription("What a person reads before answering: the options the item takes now, and for a proposal its arguments, diff, reason, approvers and, as StandingAllow, the authority that approve_and_allow would create with how often the same ask was approved and denied.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Item ID: the ID of the thing behind it"))
                .WithResponse(200, OpenApiJson.For<InboxItemDetail>("The item"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/inbox/{id}/answer", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                InboxAnswerRequest answer = Body<InboxAnswerRequest>(req) ?? new InboxAnswerRequest();
                AttentionSignals signals = AttentionSignals.Read(name => Records.RequestRecords.QueryValue(req.Http, name), req.Http.Request.Headers.Get("User-Agent"));
                InboxAnswerResult<InboxAnswer> result = await _answers.AnswerAsync(ctx, req.Parameters["id"], answer, signals).ConfigureAwait(false);
                return result.Value ?? (object)Refused(req, result);
            },
            api => api
                .WithTag("Inbox")
                .WithSummary("Answer an inbox item")
                .WithDescription("Answers an item of any kind with one of its options, through the same service as the kind's own route. review and deployment_approval take approve and deny; proposal takes approve, approve_and_allow and deny; cli_permission takes allow_once, allow_for_conversation, allow_and_remember and deny; landing_failed takes retry_landing; failed takes restart; wake_attention takes resume and pause, which answer the standing order the wake holds; model_alert takes apply (with Choice, the suggested action) and ignore; escalation takes choose (with Choice, the number of one of its options) and answer (with Reason, the answer); dispute takes uphold, overrule, amend_plan and amend_specification with a Reason; guard_freeze and lineage_renewal take release. approve_and_allow also gives the employee the authority StandingAllow states: it needs an elevated session and Confirm true, and takes ExpiresUtc. 400 for an option the kind does not declare, 409 when the item no longer waits. 403 with a code when the act takes more than the session holds: approving a proposal that runs or stores a command on a host answers ElevationRequired without a fresh elevation, and the item keeps waiting until it is answered again with one.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Item ID: the ID of the thing behind it"))
                .WithRequestBody(OpenApiJson.BodyFor<InboxAnswerRequest>("The answer", true))
                .WithResponse(200, OpenApiJson.For<InboxAnswer>("What became of it"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("PersonOnly, ElevationRequired or AccountHeld"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));

            app.Post("/api/v1/inbox/{id}/snooze", async (ApiRequest req) =>
            {
                AuthContext ctx = await authenticate(req.Http).ConfigureAwait(false);
                ApiErrorResponse? denied = Deny(req, ctx, authz);
                if (denied != null) return denied;
                InboxSnoozeRequest snooze = Body<InboxSnoozeRequest>(req) ?? new InboxSnoozeRequest();
                InboxAnswerResult<InboxSnooze> result = await _answers.SnoozeAsync(ctx, req.Parameters["id"], snooze.Minutes).ConfigureAwait(false);
                return result.Value ?? (object)Refused(req, result);
            },
            api => api
                .WithTag("Inbox")
                .WithSummary("Snooze an inbox item")
                .WithDescription("Hides an item from the caller's own inbox for Minutes (1 to 43200, 1440 by default). 0 shows it again. Nobody else's inbox changes, and work that waits keeps waiting.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Item ID: the ID of the thing behind it"))
                .WithRequestBody(OpenApiJson.BodyFor<InboxSnoozeRequest>("How long", false))
                .WithResponse(200, OpenApiJson.For<InboxSnooze>("The snooze"))
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(404, OpenApiResponseMetadata.NotFound()));
        }

        private static ApiErrorResponse? Deny(ApiRequest req, AuthContext ctx, IAuthorizationService authz)
        {
            if (authz.IsAuthorized(ctx, req.Http.Request.Method.ToString(), req.Http.Request.Url.RawWithoutQuery)) return null;
            req.Http.Response.StatusCode = ctx.IsAuthenticated ? 403 : 401;
            return new ApiErrorResponse
            {
                Error = ctx.IsAuthenticated ? ApiResultEnum.Forbidden : ApiResultEnum.NotAuthorized,
                Message = ctx.IsAuthenticated ? "You do not have permission to perform this action" : "Authentication required"
            };
        }

        private static ApiErrorResponse Refused<T>(ApiRequest req, InboxAnswerResult<T> result) where T : class
        {
            string message = result.Message ?? "Request failed";
            if (result.Answered != null)
            {
                req.Http.Response.StatusCode = result.StatusCode;
                return new ApiErrorResponse { Error = ApiResultEnum.Conflict, Message = message, Data = result.Answered };
            }
            if (result.Code != null) return ActRefusalResponse.For(req.Http, new ActRefusal(result.Code, message), result.StatusCode);
            req.Http.Response.StatusCode = result.StatusCode;
            ApiResultEnum error = result.StatusCode == 403 ? ApiResultEnum.Forbidden : result.StatusCode == 404 ? ApiResultEnum.NotFound : result.StatusCode == 409 ? ApiResultEnum.Conflict
                : result.StatusCode >= 500 ? ApiResultEnum.InternalError : ApiResultEnum.BadRequest;
            return new ApiErrorResponse { Error = error, Message = message };
        }

        private T? Body<T>(ApiRequest req) where T : class
        {
            string body = req.Http.Request.DataAsString;
            return String.IsNullOrWhiteSpace(body) ? null : JsonSerializer.Deserialize<T>(body, _jsonOptions);
        }
    }
}
