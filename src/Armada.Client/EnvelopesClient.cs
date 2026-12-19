namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Models;

    /// <summary>
    /// Employee envelopes and the fit check of plans (<c>/api/v1/employees/{id}/envelopes</c>,
    /// <c>/api/v1/plans/fit/preview</c>, <c>/api/v1/plans/{id}/fit</c> and <c>/api/v1/plans/{id}/slices/{n}/target</c>).
    /// </summary>
    public sealed class EnvelopesClient
    {
        private readonly ArmadaTransport _Transport;

        internal EnvelopesClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        /// <summary>
        /// GET /api/v1/employees/{id}/envelopes: the configured envelopes of an employee and the measured ones beside them.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The envelopes.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getEmployeeEnvelopes")]
        public Task<EmployeeEnvelopeView?> ReadAsync(string employeeId, CancellationToken token = default)
        {
            return _Transport.GetAsync<EmployeeEnvelopeView>(Envelopes(employeeId), null, token);
        }

        /// <summary>
        /// PUT /api/v1/employees/{id}/envelopes: set, replace or clear the envelope of one scope.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_ prefix).</param>
        /// <param name="request">Scope and limits.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The envelopes after the change.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("setEmployeeEnvelope")]
        public Task<EmployeeEnvelopeView?> SetAsync(string employeeId, EmployeeEnvelopeRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PutAsync<EmployeeEnvelopeView>(Envelopes(employeeId), request, null, token);
        }

        /// <summary>
        /// POST /api/v1/plans/fit/preview: check a draft plan without dispatching it.
        /// </summary>
        /// <param name="request">The plan, the vessel and the executive.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The fit of each slice.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("previewPlanFit")]
        public Task<PlanFitReport?> PreviewFitAsync(PlanFitPreviewRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<PlanFitReport>("/api/v1/plans/fit/preview", request, null, token);
        }

        /// <summary>
        /// GET /api/v1/plans/{id}/fit: the slices of a Plan stage's plan with their fit, and the choices made for them.
        /// </summary>
        /// <param name="planId">The plan: its Plan stage mission (msn_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The fit of each slice.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 when the stage has no plan yet), timeout, or transport failure.</exception>
        [DashboardExport("getPlanFit")]
        public Task<PlanFitReport?> ReadFitAsync(string planId, CancellationToken token = default)
        {
            return _Transport.GetAsync<PlanFitReport>("/api/v1/plans/" + Uri.EscapeDataString(planId) + "/fit", null, token);
        }

        /// <summary>
        /// PUT /api/v1/plans/{id}/slices/{n}/target: change who does a slice before its plan is dispatched.
        /// </summary>
        /// <param name="planId">The plan: its Plan stage mission (msn_ prefix).</param>
        /// <param name="sliceNumber">Slice number, from 1.</param>
        /// <param name="request">What to change.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The fit of the plan after the change.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 once the plan is dispatched), timeout, or transport failure.</exception>
        [DashboardExport("setSliceTarget")]
        public Task<PlanFitReport?> SetSliceTargetAsync(string planId, int sliceNumber, SliceTargetRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PutAsync<PlanFitReport>("/api/v1/plans/" + Uri.EscapeDataString(planId) + "/slices/" + sliceNumber + "/target", request, null, token);
        }

        private static string Envelopes(string employeeId)
        {
            return "/api/v1/employees/" + Uri.EscapeDataString(employeeId) + "/envelopes";
        }
    }
}
