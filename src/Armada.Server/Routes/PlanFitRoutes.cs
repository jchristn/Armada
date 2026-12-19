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
    /// REST routes for employee envelopes (AG-6.1), the fit preview of a draft plan (AG-6.3) and the target of a slice
    /// before its plan is dispatched (AG-6.2).
    /// </summary>
    public class PlanFitRoutes
    {
        private const string _EmployeeTag = "Employees";
        private const string _PlanTag = "Plans";
        private readonly PlanFitService _Plans;
        private readonly JsonSerializerOptions _JsonOptions;

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="plans">Fit check, with the envelope service it reads.</param>
        /// <param name="jsonOptions">Request body serializer options.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public PlanFitRoutes(PlanFitService plans, JsonSerializerOptions jsonOptions)
        {
            _Plans = plans ?? throw new ArgumentNullException(nameof(plans));
            _JsonOptions = jsonOptions ?? throw new ArgumentNullException(nameof(jsonOptions));
        }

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

            app.Get("/api/v1/employees/{id}/envelopes", req => EmployeeRoutes.HandleAsync(req, authenticate, authz, async ctx =>
                await _Plans.Envelopes.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => EmployeeRoutes.Errors(api.WithTag(_EmployeeTag).WithSummary("Get the envelopes of an employee")
                .WithDescription("The largest task the employee does reliably, per duty and tier or per captain target: files changed, steps, context tokens and capabilities. Beside each configured envelope is the measured one, taken from the employee's own finished slices (the largest size band it passed first time in at least eight of its last ten attempts) with its sample count. A measured envelope is advice until someone accepts it.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Employee id, name or handle")))
                .WithResponse(200, OpenApiJson.For<EmployeeEnvelopeView>("Configured and measured envelopes")));

            app.Put("/api/v1/employees/{id}/envelopes", req => EmployeeRoutes.HandleAsync(req, authenticate, authz, async ctx =>
                await _Plans.Envelopes.SetAsync(ctx, RouteParameters.Get(req, "id"), Body<EmployeeEnvelopeRequest>(req), req.Http.Token).ConfigureAwait(false)),
                api => EmployeeRoutes.Errors(api.WithTag(_EmployeeTag).WithSummary("Set an envelope of an employee")
                .WithDescription("Sets the envelope for one scope: Duty and Tier (leave either out for every one), or a CaptainTarget. Another call with the same scope replaces it, and one without any limit clears it. AcceptMeasured takes the measured limits for the duty and tier instead of the ones in the body. The limit of a slice is the smallest of this, the vessel's WorkerEnvelope and the mission's own.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Employee id, name or handle"))
                .WithRequestBody(OpenApiJson.BodyFor<EmployeeEnvelopeRequest>("Scope and limits", true)))
                .WithResponse(200, OpenApiJson.For<EmployeeEnvelopeView>("Envelopes after the change")));

            app.Post("/api/v1/plans/fit/preview", req => EmployeeRoutes.HandleAsync(req, authenticate, authz, async ctx =>
                await _Plans.PreviewAsync(ctx, Body<PlanFitPreviewRequest>(req), req.Http.Token).ConfigureAwait(false)),
                api => EmployeeRoutes.Errors(api.WithTag(_PlanTag).WithSummary("Check whether a draft plan fits")
                .WithDescription("Runs the plan validator and the fit check on a draft plan (contract v5) and changes nothing. Each slice answers Fits, TooLarge, NoCandidate or Unknown (no estimate, or nothing to compare it with, which is allowed), with its effective limit and the captains that could run it. Findings name the slice and the field. Fits is false when a slice is TooLarge or NoCandidate, or anything does not validate.")
                .WithRequestBody(OpenApiJson.BodyFor<PlanFitPreviewRequest>("The draft plan, the vessel and the executive that would dispatch it", true)))
                .WithResponse(200, OpenApiJson.For<PlanFitReport>("Fit of each slice")));

            app.Get("/api/v1/plans/{id}/fit", req => EmployeeRoutes.HandleAsync(req, authenticate, authz, async ctx =>
                await _Plans.ReadAsync(ctx, RouteParameters.Get(req, "id"), req.Http.Token).ConfigureAwait(false)),
                api => EmployeeRoutes.Errors(api.WithTag(_PlanTag).WithSummary("Get a plan's slices with their fit")
                .WithDescription("Each slice of a Plan stage's plan: who does it, on what captain and tier, its estimate, its verifier and its fit, checked now, with the choices people and executives made for its slices. It changes nothing. The plan is named by its Plan stage mission. 409 when that stage has no plan yet.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Plan: its Plan stage mission id (msn_ prefix)")))
                .WithResponse(200, OpenApiJson.For<PlanFitReport>("Fit of each slice"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The Plan stage has no plan yet")));

            app.Put("/api/v1/plans/{id}/slices/{n}/target", req => EmployeeRoutes.HandleAsync(req, authenticate, authz, async ctx =>
                await _Plans.SetSliceTargetAsync(ctx, RouteParameters.Get(req, "id"), SliceNumber(req), Body<SliceTargetRequest>(req), req.Http.Token).ConfigureAwait(false)),
                api => EmployeeRoutes.Errors(api.WithTag(_PlanTag).WithSummary("Change who does a slice")
                .WithDescription("Changes the employee, captain target or tier of one slice of a plan that waits to be dispatched, for example one held for review, and answers the plan's fit with the change. The plan is named by its Plan stage mission. The choice wins over the plan's when the plan is dispatched. 409 once the plan is dispatched, failed or has no plan yet. An executive's run uses set_slice_target, which needs ChooseCaptain.")
                .WithParameter(OpenApiParameterMetadata.Path("id", "Plan: its Plan stage mission id (msn_ prefix)"))
                .WithParameter(OpenApiParameterMetadata.Path("n", "Slice number, from 1"))
                .WithRequestBody(OpenApiJson.BodyFor<SliceTargetRequest>("What to change", true)))
                .WithResponse(200, OpenApiJson.For<PlanFitReport>("Fit of the plan after the change"))
                .WithResponse(409, OpenApiJson.For<ApiErrorResponse>("The plan is dispatched or failed, or has no plan yet")));
        }

        private static int SliceNumber(ApiRequest req)
        {
            return Int32.TryParse(RouteParameters.Get(req, "n"), out int number) ? number : throw new ArgumentException("The slice number must be a whole number, from 1.");
        }

        private T Body<T>(ApiRequest req) where T : class
        {
            string? text = req.Http.Request.DataAsString;
            T? body = String.IsNullOrWhiteSpace(text) ? null : JsonSerializer.Deserialize<T>(text, _JsonOptions);
            return body ?? throw new ArgumentException("A JSON body is required.");
        }
    }
}
