namespace Armada.Client
{
    using System;
    using System.Globalization;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Models;

    /// <summary>
    /// Employee API calls (<c>/api/v1/employees</c>): the employees of a tenant, their duties and their revisions. An
    /// employee the caller may not see answers 404. The tree they form is read with <see cref="OrganizationClient"/>.
    /// </summary>
    public sealed class EmployeesClient
    {
        #region Private-Members

        private const string Root = "/api/v1/employees";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal EmployeesClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/employees/enumerate: one page of employees, newest first.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page of 10.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateEmployees")]
        public Task<EnumerationResult<Employee>?> EnumerateAsync(EmployeeEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Employee>>(Root + "/enumerate", query ?? new EmployeeEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/employees/{id}.
        /// </summary>
        /// <param name="id">Employee id (emp_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (404 when not visible), timeout, or transport failure.</exception>
        [DashboardExport("getEmployee")]
        public Task<Employee?> GetAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<Employee>(Item(id), null, token);
        }

        /// <summary>
        /// GET /api/v1/employees/by-name/{name}.
        /// </summary>
        /// <param name="name">Employee name.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="name"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (404 when not visible), timeout, or transport failure.</exception>
        [DashboardExport("getEmployeeByName")]
        public Task<Employee?> GetByNameAsync(string name, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(name);
            return _Transport.GetAsync<Employee>($"{Root}/by-name/{ArmadaQueryString.Escape(name)}", null, token);
        }

        /// <summary>
        /// POST /api/v1/employees: create an employee in the caller's tenant, with revision 1.
        /// </summary>
        /// <param name="request">The employee; Name is required.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The created employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (400 invalid, 409 when the name is taken or the tree does not allow it), timeout, or transport failure.</exception>
        [DashboardExport("createEmployee")]
        public Task<Employee?> CreateAsync(EmployeeCreateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<Employee>(Root, request, null, token);
        }

        /// <summary>
        /// PUT /api/v1/employees/{id}: change an employee. A null member keeps the stored value, unless its Present flag is set:
        /// then null is sent and clears it.
        /// </summary>
        /// <param name="id">Employee id (emp_ prefix).</param>
        /// <param name="request">Changes, with the reason for them.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The updated employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (400 invalid, 403, 409), timeout, or transport failure.</exception>
        [DashboardExport("updateEmployee")]
        public Task<Employee?> UpdateAsync(string id, EmployeeUpdateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PutAsync<Employee>(Item(id), BodyOf(request), null, token);
        }

        /// <summary>
        /// DELETE /api/v1/employees/{id}: retire an employee. The record stays, and its direct reports move to the successor,
        /// or to the employee's manager.
        /// </summary>
        /// <param name="id">Employee id (emp_ prefix).</param>
        /// <param name="successorId">Employee that takes over the direct reports, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The retired employee.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 SuccessorRequired for a root with reports), timeout, or transport failure.</exception>
        [DashboardExport("retireEmployee")]
        public Task<Employee?> RetireAsync(string id, string? successorId = null, CancellationToken token = default)
        {
            string query = String.IsNullOrEmpty(successorId) ? "" : "?successorId=" + ArmadaQueryString.Escape(successorId);
            return _Transport.DeleteAsync<Employee>($"{Item(id)}{query}", null, token);
        }

        /// <summary>
        /// GET /api/v1/employees/{id}/duties: each duty with what Armada expects of a stage that carries it.
        /// </summary>
        /// <param name="id">Employee id (emp_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The duties.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (404 when not visible), timeout, or transport failure.</exception>
        [DashboardExport("getEmployeeDuties")]
        public Task<EmployeeDuties?> GetDutiesAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<EmployeeDuties>($"{Item(id)}/duties", null, token);
        }

        /// <summary>
        /// GET /api/v1/employees/{id}/track-record: its work, the findings it raised, and how well it catches seeded defects.
        /// </summary>
        /// <param name="id">Employee id (emp_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The track record.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (404 when not visible), timeout, or transport failure.</exception>
        [DashboardExport("getEmployeeTrackRecord")]
        public Task<EmployeeTrackRecordReport?> GetTrackRecordAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<EmployeeTrackRecordReport>($"{Item(id)}/track-record", null, token);
        }

        /// <summary>
        /// POST /api/v1/employees/{id}/revisions/enumerate: one page of revisions, newest first.
        /// </summary>
        /// <param name="id">Employee id (emp_ prefix).</param>
        /// <param name="query">Paging, order and created-time range, or null for the first page of 10.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (404 when not visible), timeout, or transport failure.</exception>
        [DashboardExport("enumerateEmployeeRevisions")]
        public Task<EnumerationResult<EmployeeRevision>?> EnumerateRevisionsAsync(string id, EnumerationQuery? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<EmployeeRevision>>($"{Item(id)}/revisions/enumerate", query ?? new EnumerationQuery(), null, token);
        }

        /// <summary>
        /// GET /api/v1/employees/{id}/revisions/{number}.
        /// </summary>
        /// <param name="id">Employee id (emp_ prefix).</param>
        /// <param name="number">Revision number.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The revision.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (404 when there is none), timeout, or transport failure.</exception>
        [DashboardExport("getEmployeeRevision")]
        public Task<EmployeeRevision?> GetRevisionAsync(string id, int number, CancellationToken token = default)
        {
            return _Transport.GetAsync<EmployeeRevision>(Revision(id, number), null, token);
        }

        /// <summary>
        /// GET /api/v1/employees/{id}/revisions/{number}/effect: the employee's work under a revision against its work under the
        /// one before, or under another one. A difference is named only when the two intervals do not overlap.
        /// </summary>
        /// <param name="id">Employee id (emp_ prefix).</param>
        /// <param name="number">Revision number.</param>
        /// <param name="against">Revision to compare with, or null for the last one before it that did work.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The comparison.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getEmployeeRevisionEffect")]
        public Task<RevisionEffect?> GetRevisionEffectAsync(string id, int number, int? against = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<RevisionEffect>($"{Revision(id, number)}/effect" + (against.HasValue ? "?against=" + against.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : String.Empty), null, token);
        }

        /// <summary>
        /// POST /api/v1/employees/{id}/revisions/{number}/rollback: make the definition of an earlier revision the active one
        /// again, as a new revision.
        /// </summary>
        /// <param name="id">Employee id (emp_ prefix).</param>
        /// <param name="number">Revision to restore.</param>
        /// <param name="note">Why, and the records that support it, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The employee with the restored definition.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (400 when that definition is in use already), timeout, or transport failure.</exception>
        [DashboardExport("rollbackEmployee")]
        public Task<Employee?> RollbackAsync(string id, int number, EmployeeChangeNote? note = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<Employee>($"{Revision(id, number)}/rollback", note ?? new EmployeeChangeNote(), null, token);
        }

        /// <summary>
        /// POST /api/v1/employees/{id}/move/preview: what moving the employee would do, without doing it.
        /// </summary>
        /// <param name="id">Employee id (emp_ prefix).</param>
        /// <param name="request">Where it goes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What the move would do.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 with Data.Code for a refusal), timeout, or transport failure.</exception>
        [DashboardExport("previewMove")]
        public Task<MovePreview?> PreviewMoveAsync(string id, MoveRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<MovePreview>(Item(id) + "/move/preview", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/employees/{id}/move: move the employee, with everyone below it, under another manager or to a root.
        /// </summary>
        /// <param name="id">Employee id (emp_ prefix).</param>
        /// <param name="request">Where it goes.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What the move did.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 with Data.Code for a refusal), timeout, or transport failure.</exception>
        [DashboardExport("moveEmployee")]
        public Task<TreeOperationResult?> MoveAsync(string id, MoveRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<TreeOperationResult>(Item(id) + "/move", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/employees/{id}/retire/preview: what retiring the employee would do, without doing it.
        /// </summary>
        /// <param name="id">Employee id (emp_ prefix).</param>
        /// <param name="request">Successor and reason, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What the retirement would do.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 with Data.Code for a refusal), timeout, or transport failure.</exception>
        [DashboardExport("previewRetire")]
        public Task<RetirePreview?> PreviewRetireTreeAsync(string id, RetireRequest? request = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<RetirePreview>(Item(id) + "/retire/preview", request ?? new RetireRequest(), null, token);
        }

        /// <summary>
        /// POST /api/v1/employees/{id}/retire: retire the employee, close its inbox and revoke its authority.
        /// </summary>
        /// <param name="id">Employee id (emp_ prefix).</param>
        /// <param name="request">Successor and reason, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What the retirement did.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 with Data.Code for a refusal), timeout, or transport failure.</exception>
        [DashboardExport("retireEmployeeWithReason")]
        public Task<TreeOperationResult?> RetireWithReasonAsync(string id, RetireRequest? request = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<TreeOperationResult>(Item(id) + "/retire", request ?? new RetireRequest(), null, token);
        }

        /// <summary>
        /// POST /api/v1/employees/{id}/restore: bring a retired employee back. A signed-in person's act.
        /// </summary>
        /// <param name="id">Employee id (emp_ prefix).</param>
        /// <param name="request">Where it returns, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What the restoration did.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 with Data.Code for a refusal), timeout, or transport failure.</exception>
        [DashboardExport("restoreEmployee")]
        public Task<TreeOperationResult?> RestoreAsync(string id, RestoreRequest? request = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<TreeOperationResult>(Item(id) + "/restore", request ?? new RestoreRequest(), null, token);
        }

        #endregion

        #region Private-Methods

        private static string Item(string id)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return $"{Root}/{ArmadaQueryString.Escape(id)}";
        }

        private static string Revision(string id, int number)
        {
            return $"{Item(id)}/revisions/{number.ToString(CultureInfo.InvariantCulture)}";
        }

        internal static JsonObject BodyOf(EmployeeUpdateRequest request)
        {
            // The shared options leave nulls out, and here a null the caller chose has to reach the server.
            JsonObject body = JsonSerializer.SerializeToNode(request, ArmadaJson.Options)!.AsObject();
            if (request.ParentEmployeeIdPresent && request.ParentEmployeeId == null) body[nameof(request.ParentEmployeeId)] = null;
            if (request.DefaultCaptainIdPresent && request.DefaultCaptainId == null) body[nameof(request.DefaultCaptainId)] = null;
            if (request.SelectionStrategyPresent && request.SelectionStrategy == null) body[nameof(request.SelectionStrategy)] = null;
            if (request.FirstResponseTimeoutMsPresent && request.FirstResponseTimeoutMs == null) body[nameof(request.FirstResponseTimeoutMs)] = null;
            if (request.StageBudgetMinutesPresent && request.StageBudgetMinutes == null) body[nameof(request.StageBudgetMinutes)] = null;
            if (request.OverrunActionPresent && request.OverrunAction == null) body[nameof(request.OverrunAction)] = null;
            if (request.TurnSettingsPresent && request.TurnSettings == null) body[nameof(request.TurnSettings)] = null;
            return body;
        }

        #endregion
    }
}
