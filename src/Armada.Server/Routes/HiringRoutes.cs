namespace Armada.Server.Routes
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;
    using Armada.Core.Services.Hiring;
    using Armada.Core.Services.Interfaces;
    using Armada.Server.Ask;
    using Armada.Server.OpenApi;
    using WatsonWebserver;
    using WatsonWebserver.Core;
    using WatsonWebserver.Core.OpenApi;

    /// <summary>
    /// Hiring routes (AG-3.1): hire, preview a hire, and the hire requests a person decides on.
    /// </summary>
    public class HiringRoutes
    {
        #region Private-Members

        private const string _Tag = "Hiring";
        private readonly HiringService _Hiring;
        private readonly Func<AskActionService?> _Actions;
        private readonly JsonSerializerOptions _JsonOptions;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="hiring">Hiring service.</param>
        /// <param name="actions">The Ask actions, whose proposal decisions approve and deny a hire request.</param>
        /// <param name="jsonOptions">JSON options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public HiringRoutes(HiringService hiring, Func<AskActionService?> actions, JsonSerializerOptions jsonOptions)
        {
            _Hiring = hiring ?? throw new ArgumentNullException(nameof(hiring));
            _Actions = actions ?? throw new ArgumentNullException(nameof(actions));
            _JsonOptions = jsonOptions ?? throw new ArgumentNullException(nameof(jsonOptions));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Register the routes.
        /// </summary>
        /// <param name="app">Webserver.</param>
        /// <param name="authenticate">Authentication callback.</param>
        /// <param name="authz">Authorization service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public void Register(Webserver app, Func<HttpContextBase, Task<AuthContext>> authenticate, IAuthorizationService authz)
        {
            ArgumentNullException.ThrowIfNull(app);
            ArgumentNullException.ThrowIfNull(authenticate);
            ArgumentNullException.ThrowIfNull(authz);

            app.Post("/api/v1/employees/hire", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                HireRequest body = ReadBody<HireRequest>(req) ?? throw new ArgumentException("A JSON body with Name is required.");
                AuthorityResult<HireResult> result = await _Hiring.HireAsync(ctx, body, req.Http.Token).ConfigureAwait(false);
                return Answer(req, result, result.Value?.Outcome == HireOutcomeEnum.Requested ? 202 : 201);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Hire an employee")
                .WithDescription("Creates an employee from a template or a definition written out, with the authority asked for. A person hires as with create employee and grants authority as with a grant (fresh proof of presence when it gives authority). TemplateId fills the title, description, duties, instructions and suggested routing the request leaves out; Instructions are stored as the employee's own prompt template after the first duty's. Writes revision 1 and the employee.hired event. 201 with the employee and its authority.")
                .WithRequestBody(OpenApiJson.BodyFor<HireRequest>("The hire", true)))
                .WithResponse(201, OpenApiJson.For<HireResult>("The hire"))
                .WithResponse(202, OpenApiJson.For<HireResult>("The hire became a hire request (an employee past the headcount or hire rate guard)"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The name is taken, the tree refused the place, or a guard refused the hire (GuardTripped)")));

            app.Post("/api/v1/employees/hire/preview", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                HireRequest body = ReadBody<HireRequest>(req) ?? throw new ArgumentException("A JSON body with Name is required.");
                return Answer(req, await _Hiring.PreviewAsync(ctx, body, req.Http.Token).ConfigureAwait(false), 200);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Preview a hire")
                .WithDescription("Everything a hire would do, without doing it: the employee, each authority item asked and what it is cut down to, the four hire guards with their limits and counts (for a hire by an employee), and the outcome: Hired, Requested or Refused.")
                .WithRequestBody(OpenApiJson.BodyFor<HireRequest>("The hire", true)))
                .WithResponse(200, OpenApiJson.For<HirePreview>("What the hire would do")));

            app.Post("/api/v1/hire-requests/enumerate", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                HireRequestEnumerateRequest query = ReadBody<HireRequestEnumerateRequest>(req) ?? new HireRequestEnumerateRequest();
                query.ApplyFilterQuerystring(key => QueryValueReader.Read(req.Query, key));
                return await _Hiring.EnumerateRequestsAsync(ctx, query, req.Http.Token).ConfigureAwait(false);
            }), api => Errors(api.WithTag(_Tag).WithSummary("Enumerate hire requests")
                .WithDescription("One page of the hire requests the caller may decide on (all of them for a tenant admin), newest first. A hire request is a proposal of tool hire_employee: an employee's hire past the headcount or hire rate guard, or a hire asked for without Hire authority. Filters: EmployeeId (who asked) and Status. Query string values override the body.")
                .WithRequestBody(OpenApiJson.BodyFor<HireRequestEnumerateRequest>("Paging and filters", false)))
                .WithResponse(200, OpenApiJson.For<EnumerationResult<HireRequestRecord>>("One page of hire requests")));

            app.Get("/api/v1/hire-requests/{id}", req => HandleAsync(req, authenticate, authz, async ctx =>
                await _Hiring.ReadRequestAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)
                    ?? throw new System.Collections.Generic.KeyNotFoundException("Hire request not found: " + RouteParameters.Get(req, "id") + ".")),
                api => Errors(Id(api.WithTag(_Tag).WithSummary("Get a hire request")
                .WithDescription("One hire request with the hire it asks for.")))
                .WithResponse(200, OpenApiJson.For<HireRequestRecord>("Hire request")));

            app.Post("/api/v1/hire-requests/{id}/approve", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                HireRequestAnswer body = ReadBody<HireRequestAnswer>(req) ?? new HireRequestAnswer();
                AuthorityResult<Proposal> prepared = await _Hiring.PrepareDecisionAsync(ctx, RouteParameters.Get(req, "id"), body.Hire, body.ArgumentsBasis, req.Http.Token).ConfigureAwait(false);
                if (prepared.Value == null) return Answer(req, prepared, 200);
                AskActionService actions = _Actions() ?? throw new InvalidOperationException("Proposals are not available on this server.");
                AskProposalDecision decision = await actions.Decisions.ApproveAsync(ctx, null, prepared.Value.Id, body.Reason, prepared.Value.ArgumentsBasis, req.Http.Token).ConfigureAwait(false);
                return await DecidedAsync(req, ctx, decision).ConfigureAwait(false);
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Approve a hire request")
                .WithDescription("Runs the hire as the approving person, who must be one of the request's approvers and may hire themselves. Hire, when sent, replaces the hire that was asked for (approve with edits). ArgumentsBasis, when sent, is the request's ArgumentsBasis as it was read: when the request asks for another hire by now, the answer is 409 with the code ProposalChanged and nothing is stored or run. Returns the request (Executed or Failed).")
                .WithRequestBody(OpenApiJson.BodyFor<HireRequestAnswer>("Optional changes and reason", false))))
                .WithResponse(200, OpenApiJson.For<HireRequestRecord>("The decided request"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The request was answered already, is stale, or changed after it was read (ProposalChanged)")));

            app.Post("/api/v1/hire-requests/{id}/deny", req => HandleAsync(req, authenticate, authz, async ctx =>
            {
                HireRequestAnswer body = ReadBody<HireRequestAnswer>(req) ?? new HireRequestAnswer();
                AuthorityResult<Proposal> prepared = await _Hiring.PrepareDecisionAsync(ctx, RouteParameters.Get(req, "id"), null, null, req.Http.Token).ConfigureAwait(false);
                if (prepared.Value == null) return Answer(req, prepared, 200);
                AskActionService actions = _Actions() ?? throw new InvalidOperationException("Proposals are not available on this server.");
                AskProposalDecision decision = await actions.Decisions.DenyAsync(ctx, null, prepared.Value.Id, body.Reason, req.Http.Token).ConfigureAwait(false);
                return await DecidedAsync(req, ctx, decision).ConfigureAwait(false);
            }), api => Errors(Id(api.WithTag(_Tag).WithSummary("Deny a hire request")
                .WithDescription("Denies the hire; it never runs. Reason goes back to the employee that asked.")
                .WithRequestBody(OpenApiJson.BodyFor<HireRequestAnswer>("Optional reason", false))))
                .WithResponse(200, OpenApiJson.For<HireRequestRecord>("The decided request"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The request was answered already")));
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

        private static object Answer<T>(ApiRequest req, AuthorityResult<T> result, int success) where T : class
        {
            int status;
            switch (result.Status)
            {
                case EmployeeWriteStatusEnum.Ok:
                    req.Http.Response.StatusCode = success;
                    return result.Value!;
                case EmployeeWriteStatusEnum.NotFound: status = 404; break;
                case EmployeeWriteStatusEnum.Forbidden: status = 403; break;
                case EmployeeWriteStatusEnum.Conflict:
                case EmployeeWriteStatusEnum.TreeRefused: status = 409; break;
                default: status = 400; break;
            }

            if (result.Code != null) return ActRefusalResponse.For(req.Http, new ActRefusal(result.Code, result.Message), status);
            req.Http.Response.StatusCode = status;
            return new ApiErrorResponse { Error = RouteErrorMapper.ResultFor(status), Message = result.Message };
        }

        private async Task<object> DecidedAsync(ApiRequest req, AuthContext ctx, AskProposalDecision decision)
        {
            if (decision.StatusCode == 200 && decision.Proposal != null)
                return await _Hiring.ReadRequestAsync(ctx, decision.Proposal.Id, req.Http.Token).ConfigureAwait(false) ?? HiringRecord(decision.Proposal);
            string message = decision.Message ?? "Request failed";
            if (decision.Code != null) return ActRefusalResponse.For(req.Http, new ActRefusal(decision.Code, message), decision.StatusCode);
            req.Http.Response.StatusCode = decision.StatusCode;
            return new ApiErrorResponse { Error = RouteErrorMapper.ResultFor(decision.StatusCode), Message = message };
        }

        private static HireRequestRecord HiringRecord(Proposal proposal)
        {
            return new HireRequestRecord
            {
                Id = proposal.Id, TenantId = proposal.TenantId, Status = proposal.Status, EmployeeId = proposal.EmployeeId,
                ConversationId = String.IsNullOrEmpty(proposal.ConversationId) ? null : proposal.ConversationId, LineageId = proposal.LineageId,
                Hire = HiringService.ReadRequest(proposal) ?? new HireRequest(), Summary = proposal.SummaryText, ArgumentsBasis = proposal.ArgumentsBasis, ReasonText = proposal.ReasonText, MissingKind = proposal.MissingKind,
                DecidedByUserId = proposal.DecidedByUserId, DecidedUtc = proposal.DecidedUtc, DecisionReason = proposal.DecisionReason,
                ResultText = proposal.ResultText ?? proposal.ErrorText, CreatedUtc = proposal.CreatedUtc
            };
        }

        private T? ReadBody<T>(ApiRequest req) where T : class
        {
            string? text = req.Http.Request.DataAsString;
            return String.IsNullOrWhiteSpace(text) ? null : JsonSerializer.Deserialize<T>(text, _JsonOptions);
        }

        private static OpenApiRouteMetadata Id(OpenApiRouteMetadata api)
        {
            return api.WithParameter(OpenApiParameterMetadata.Path("id", "Hire request ID, a proposal ID (aap_ prefix)"));
        }

        private static OpenApiRouteMetadata Errors(OpenApiRouteMetadata api)
        {
            return api
                .WithResponse(400, OpenApiResponseMetadata.BadRequest())
                .WithResponse(401, OpenApiJson.For<ApiErrorResponse>("Authentication required"))
                .WithResponse(403, OpenApiJson.For<ApiErrorResponse>("Not allowed. Data.Code says why when a code applies"))
                .WithResponse(404, OpenApiResponseMetadata.NotFound());
        }

        #endregion
    }
}
