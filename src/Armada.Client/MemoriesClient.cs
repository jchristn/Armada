namespace Armada.Client
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Memories API calls (dashboard <c>api/client.ts</c> parity): tenant memories (<c>/api/v1/memories</c>) and an
    /// employee's notes (<c>/api/v1/employees/{id}/memory</c>).
    /// </summary>
    public sealed class MemoriesClient
    {
        #region Private-Members

        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal MemoriesClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Dashboard <c>listMemories</c>: GET `/api/v1/memories${buildQuery(params)}`.
        /// </summary>
        /// <param name="query">query.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listMemories")]
        public Task<EnumerationResult<Memory>?> ListAsync(ArmadaPageQuery? query = null, CancellationToken token = default)
        {
            return _Transport.GetAsync<EnumerationResult<Memory>>($"/api/v1/memories{ArmadaQueryString.FromPage(query)}", null, token);
        }

        /// <summary>
        /// Dashboard <c>enumerateMemories</c>: POST '/api/v1/memories/enumerate'. Filtering, sorting, and paging run on
        /// the server. A null query uses the relevance order (salience, then newest first); otherwise set
        /// <see cref="MemoryEnumerateRequest.SortBy"/> and <see cref="EnumerationQuery.Order"/> (the direction).
        /// </summary>
        /// <param name="query">Filters, sort, and paging.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateMemories")]
        public Task<EnumerationResult<Memory>?> EnumerateAsync(MemoryEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<Memory>>("/api/v1/memories/enumerate", query ?? new MemoryEnumerateRequest { SortBy = MemorySortEnum.Salience }, null, token);
        }

        /// <summary>
        /// Dashboard <c>getMemory</c>: GET `/api/v1/memories/${encodeURIComponent(id)}`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getMemory")]
        public Task<Memory?> GetAsync(string id, CancellationToken token = default)
        {
            return _Transport.GetAsync<Memory>($"/api/v1/memories/{ArmadaQueryString.Escape(id)}", null, token);
        }

        /// <summary>
        /// Dashboard <c>createMemory</c>: POST '/api/v1/memories'.
        /// </summary>
        /// <param name="data">data.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createMemory")]
        public Task<Memory?> CreateAsync(Memory data, CancellationToken token = default)
        {
            return _Transport.PostAsync<Memory>("/api/v1/memories", data, null, token);
        }

        /// <summary>
        /// Dashboard <c>updateMemory</c>: PUT `/api/v1/memories/${encodeURIComponent(id)}`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="data">data.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The response.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateMemory")]
        public Task<Memory?> UpdateAsync(string id, Memory data, CancellationToken token = default)
        {
            return _Transport.PutAsync<Memory>($"/api/v1/memories/{ArmadaQueryString.Escape(id)}", data, null, token);
        }

        /// <summary>
        /// Dashboard <c>deleteMemory</c>: DEL `/api/v1/memories/${encodeURIComponent(id)}`.
        /// </summary>
        /// <param name="id">id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteMemory")]
        public Task DeleteAsync(string id, CancellationToken token = default)
        {
            return _Transport.SendNoResultAsync(HttpMethod.Delete, $"/api/v1/memories/{ArmadaQueryString.Escape(id)}", null, null, token);
        }

        /// <summary>
        /// GET /api/v1/employees/{id}/memory: one page of an employee's notes; with <see cref="EmployeeMemoryEnumerateRequest.Reads"/>,
        /// also the notes it reads. Ordered by salience, then newest.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_ prefix).</param>
        /// <param name="query">Filters and paging, or null for the first page.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="employeeId"/> is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("listEmployeeMemory")]
        public Task<EnumerationResult<Memory>?> ListEmployeeAsync(string employeeId, EmployeeMemoryEnumerateRequest? query = null, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            return _Transport.GetAsync<EnumerationResult<Memory>>(EmployeeRoot(employeeId) + ArmadaQueryString.FromObject(query), null, token);
        }

        /// <summary>
        /// POST /api/v1/employees/{id}/memory: write a note. A note with a key the employee already has in that scope replaces it.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_ prefix).</param>
        /// <param name="note">The note.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The note.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="employeeId"/> is null or empty.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="note"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("createEmployeeNote")]
        public Task<Memory?> CreateEmployeeNoteAsync(string employeeId, MemoryNoteRequest note, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            ArgumentNullException.ThrowIfNull(note);
            return _Transport.PostAsync<Memory>(EmployeeRoot(employeeId), note, null, token);
        }

        /// <summary>
        /// GET /api/v1/employees/{id}/memory/{memoryId}: one note of an employee.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_ prefix).</param>
        /// <param name="memoryId">Note id (mem_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The note.</returns>
        /// <exception cref="ArgumentException">Thrown when an id is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getEmployeeNote")]
        public Task<Memory?> GetEmployeeNoteAsync(string employeeId, string memoryId, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            ArgumentException.ThrowIfNullOrEmpty(memoryId);
            return _Transport.GetAsync<Memory>(EmployeeRoot(employeeId) + "/" + ArmadaQueryString.Escape(memoryId), null, token);
        }

        /// <summary>
        /// PUT /api/v1/employees/{id}/memory/{memoryId}: change a note. <see cref="MemoryNoteRequest.ExpectedVersion"/> is
        /// required; a note that moved on is refused with MemoryVersionConflict.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_ prefix).</param>
        /// <param name="memoryId">Note id (mem_ prefix).</param>
        /// <param name="changes">The changes and the expected version.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The note.</returns>
        /// <exception cref="ArgumentException">Thrown when an id is null or empty.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="changes"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("updateEmployeeNote")]
        public Task<Memory?> UpdateEmployeeNoteAsync(string employeeId, string memoryId, MemoryNoteRequest changes, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            ArgumentException.ThrowIfNullOrEmpty(memoryId);
            ArgumentNullException.ThrowIfNull(changes);
            return _Transport.PutAsync<Memory>(EmployeeRoot(employeeId) + "/" + ArmadaQueryString.Escape(memoryId), changes, null, token);
        }

        /// <summary>
        /// DELETE /api/v1/employees/{id}/memory/{memoryId}: delete a note.
        /// </summary>
        /// <param name="employeeId">Employee id (emp_ prefix).</param>
        /// <param name="memoryId">Note id (mem_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <exception cref="ArgumentException">Thrown when an id is null or empty.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("deleteEmployeeNote")]
        public Task DeleteEmployeeNoteAsync(string employeeId, string memoryId, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(employeeId);
            ArgumentException.ThrowIfNullOrEmpty(memoryId);
            return _Transport.SendNoResultAsync(HttpMethod.Delete, EmployeeRoot(employeeId) + "/" + ArmadaQueryString.Escape(memoryId), null, null, token);
        }

        #endregion

        #region Private-Methods

        private static string EmployeeRoot(string employeeId)
        {
            return "/api/v1/employees/" + ArmadaQueryString.Escape(employeeId) + "/memory";
        }

        #endregion
    }
}
