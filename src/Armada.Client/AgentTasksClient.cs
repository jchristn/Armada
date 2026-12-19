namespace Armada.Client
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client.Http;
    using Armada.Core.Client;
    using Armada.Core.Models;

    /// <summary>
    /// Agent task API calls (<c>/api/v1/agent-tasks</c>): asking an employee as a person, and reading or cancelling a task,
    /// whoever made it. An employee's run assigns work through the MCP tool assign_work.
    /// </summary>
    public sealed class AgentTasksClient
    {
        #region Private-Members

        private const string Root = "/api/v1/agent-tasks";
        private readonly ArmadaTransport _Transport;

        #endregion

        #region Constructors-and-Factories

        internal AgentTasksClient(ArmadaTransport transport)
        {
            _Transport = transport ?? throw new ArgumentNullException(nameof(transport));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// POST /api/v1/agent-tasks/enumerate: one page of the tasks the caller may see, newest first.
        /// </summary>
        /// <param name="query">Paging and filters, or null for the first page of 10.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("enumerateAgentTasks")]
        public Task<EnumerationResult<AgentTask>?> EnumerateAsync(AgentTaskEnumerateRequest? query = null, CancellationToken token = default)
        {
            return _Transport.PostAsync<EnumerationResult<AgentTask>>(Root + "/enumerate", query ?? new AgentTaskEnumerateRequest(), null, token);
        }

        /// <summary>
        /// POST /api/v1/agent-tasks: ask an employee as a person. It is how a person sends work to a remote employee. The task
        /// comes back at once; read it with <see cref="GetAsync"/> until its state is final.
        /// </summary>
        /// <param name="request">Whom to ask, and what.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The task, Submitted.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="request"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 when a remote employee takes no work now), timeout, or transport failure.</exception>
        [DashboardExport("createAgentTask")]
        public Task<AgentTask?> CreateAsync(AgentTaskCreateRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return _Transport.PostAsync<AgentTask>(Root, request, null, token);
        }

        /// <summary>
        /// GET /api/v1/agent-tasks/{id}: a task with its history.
        /// </summary>
        /// <param name="id">Task id (tsk_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The task with its history.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response, timeout, or transport failure.</exception>
        [DashboardExport("getAgentTask")]
        public Task<AgentTaskDetail?> GetAsync(string id, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.GetAsync<AgentTaskDetail>(Root + "/" + ArmadaQueryString.Escape(id), null, token);
        }

        /// <summary>
        /// POST /api/v1/agent-tasks/{id}/cancel: cancel a task that has not ended, with the voyage it stands for. Whoever asked
        /// for it may cancel it, and so may an administrator.
        /// </summary>
        /// <param name="id">Task id (tsk_ prefix).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The task, Canceled.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="id"/> is null.</exception>
        /// <exception cref="ArmadaApiException">Thrown for a non-success response (409 when the task has ended), timeout, or transport failure.</exception>
        [DashboardExport("cancelAgentTask")]
        public Task<AgentTask?> CancelAsync(string id, CancellationToken token = default)
        {
            ArgumentException.ThrowIfNullOrEmpty(id);
            return _Transport.PostAsync<AgentTask>(Root + "/" + ArmadaQueryString.Escape(id) + "/cancel", new object(), null, token);
        }

        #endregion
    }
}
