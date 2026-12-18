namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Models;

    /// <summary>
    /// Retunes, locks, trials, shadow runs and evaluation sets (<c>/api/v1/employees/{id}/retune</c>,
    /// <c>/api/v1/employees/{id}/locks</c>, <c>/api/v1/employees/{id}/trials</c>, <c>/api/v1/trials</c> and
    /// <c>/api/v1/evaluation-sets</c>).
    /// </summary>
    public sealed class RetuneClient
    {
        #region Private-Members

        private const string Employees = "/api/v1/employees";
        private const string Trials = "/api/v1/trials";
        private const string EvaluationSets = "/api/v1/evaluation-sets";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal RetuneClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/employees/{id}/retune/preview: what a retune would do, without doing it.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_ prefix).</param>
        /// <param name="request">The change.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What the retune would do.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 with Data.Code for a refusal), timeout, or transport failure.</exception>
        [DashboardExport("previewRetune")]
        public Task<RetunePreview?> PreviewAsync(string employeeId, RetuneRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<RetunePreview>(Employee(employeeId) + "/retune/preview", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/employees/{id}/retune: change the instructions, skills, duties or routing of an employee.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_ prefix).</param>
        /// <param name="request">The change.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What the retune did.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 with Data.Code for a refusal), timeout, or transport failure.</exception>
        [DashboardExport("retuneEmployee")]
        public Task<RetuneResult?> RetuneAsync(string employeeId, RetuneRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<RetuneResult>(Employee(employeeId) + "/retune", request, null, token);
        }

        /// <summary>
        /// GET /api/v1/employees/{id}/locks: the fields locked against retuning.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The locks.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 with Data.Code for a refusal), timeout, or transport failure.</exception>
        [DashboardExport("getEmployeeLocks")]
        public Task<EmployeeLocks?> GetLocksAsync(string employeeId, CancellationToken token = default)
        {
            return _Transport.GetAsync<EmployeeLocks>(Employee(employeeId) + "/locks", null, token);
        }

        /// <summary>
        /// PUT /api/v1/employees/{id}/locks: lock the definition, or the fields named. A signed-in person's act.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_ prefix).</param>
        /// <param name="request">Fields and reason, or null for the whole definition.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The locks after the change.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 with Data.Code for a refusal), timeout, or transport failure.</exception>
        [DashboardExport("lockEmployee")]
        public Task<EmployeeLocks?> LockAsync(string employeeId, EmployeeLockRequest? request = null, CancellationToken token = default)
        {
            return _Transport.PutAsync<EmployeeLocks>(Employee(employeeId) + "/locks", request ?? new EmployeeLockRequest(), null, token);
        }

        /// <summary>
        /// DELETE /api/v1/employees/{id}/locks: remove the locks named, or all. A signed-in person's act.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_ prefix).</param>
        /// <param name="fields">Fields to unlock, or null for all.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The locks after the change.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 with Data.Code for a refusal), timeout, or transport failure.</exception>
        [DashboardExport("unlockEmployee")]
        public Task<EmployeeLocks?> UnlockAsync(string employeeId, IReadOnlyList<string>? fields = null, CancellationToken token = default)
        {
            string query = fields == null || fields.Count == 0 ? "" : "?fields=" + ArmadaQueryString.Escape(String.Join(",", fields));
            return _Transport.DeleteAsync<EmployeeLocks>(Employee(employeeId) + "/locks" + query, null, token);
        }

        /// <summary>
        /// POST /api/v1/employees/{id}/trials: try a draft revision as a trial or a shadow run.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_ prefix).</param>
        /// <param name="request">Revision and options.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trial.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 with Data.Code for a refusal), timeout, or transport failure.</exception>
        [DashboardExport("startTrial")]
        public Task<RetuneTrial?> StartTrialAsync(string employeeId, TrialStartRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<RetuneTrial>(Employee(employeeId) + "/trials", request, null, token);
        }

        /// <summary>
        /// POST /api/v1/trials/enumerate: one page of trials and shadow runs, newest first.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 with Data.Code for a refusal), timeout, or transport failure.</exception>
        [DashboardExport("enumerateTrials")]
        public Task<EnumerationResult<RetuneTrial>?> EnumerateTrialsAsync(TrialEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<RetuneTrial>>(Trials + "/enumerate", query ?? new TrialEnumerateRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/trials/{id}: a trial with its counts and outcome.
        /// </summary>
        /// <param name="trialId">Trial id (trl_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The trial.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 with Data.Code for a refusal), timeout, or transport failure.</exception>
        [DashboardExport("getTrial")]
        public Task<RetuneTrial?> GetTrialAsync(string trialId, CancellationToken token = default)
        {
            return _Transport.GetAsync<RetuneTrial>(Trial(trialId), null, token);
        }

        /// <summary>
        /// POST /api/v1/trials/{id}/stop: stop a trial early; its revision is rolled back.
        /// </summary>
        /// <param name="trialId">Trial id (trl_ prefix).</param>
        /// <param name="request">Why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The stopped trial.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 with Data.Code for a refusal), timeout, or transport failure.</exception>
        [DashboardExport("stopTrial")]
        public Task<RetuneTrial?> StopTrialAsync(string trialId, TrialStopRequest? request = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<RetuneTrial>(Trial(trialId) + "/stop", request ?? new TrialStopRequest(), null, token);
        }

        /// <summary>
        /// GET /api/v1/evaluation-sets: the battery packs approved to judge retunes.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The approvals.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 with Data.Code for a refusal), timeout, or transport failure.</exception>
        [DashboardExport("listEvaluationSets")]
        public Task<List<EvaluationSetApproval>?> ListEvaluationSetsAsync(CancellationToken token = default)
        {
            return _Transport.GetAsync<List<EvaluationSetApproval>>(EvaluationSets, null, token);
        }

        /// <summary>
        /// PUT /api/v1/evaluation-sets/{packId}: approve a battery pack to judge retunes. A signed-in person's act.
        /// </summary>
        /// <param name="packId">Battery pack id.</param>
        /// <param name="request">Author and reason, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The approval.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 with Data.Code for a refusal), timeout, or transport failure.</exception>
        [DashboardExport("approveEvaluationSet")]
        public Task<EvaluationSetApproval?> ApproveEvaluationSetAsync(string packId, EvaluationSetApprovalRequest? request = null, CancellationToken token = default)
        {
            return _Transport.PutAsync<EvaluationSetApproval>(Pack(packId), request ?? new EvaluationSetApprovalRequest(), null, token);
        }

        /// <summary>
        /// DELETE /api/v1/evaluation-sets/{packId}: withdraw the approval of a battery pack. A signed-in person's act.
        /// </summary>
        /// <param name="packId">Battery pack id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 with Data.Code for a refusal), timeout, or transport failure.</exception>
        [DashboardExport("withdrawEvaluationSet")]
        public Task WithdrawEvaluationSetAsync(string packId, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(System.Net.Http.HttpMethod.Delete, Pack(packId), null, null, token);
        }

        #endregion

        #region Private-Methods

        private static string Employee(string id)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return Employees + "/" + ArmadaQueryString.Escape(id);
        }

        private static string Trial(string id)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return Trials + "/" + ArmadaQueryString.Escape(id);
        }

        private static string Pack(string id)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return EvaluationSets + "/" + ArmadaQueryString.Escape(id);
        }

        #endregion
    }
}
