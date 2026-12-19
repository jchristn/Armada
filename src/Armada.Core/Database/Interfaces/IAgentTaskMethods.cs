namespace Armada.Core.Database.Interfaces
{
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Models;

    /// <summary>
    /// Database operations for agent tasks, their history and the threads of management turns.
    /// </summary>
    public interface IAgentTaskMethods
    {
        /// <summary>
        /// Store a task with the first step of its history.
        /// </summary>
        /// <param name="task">Task.</param>
        /// <param name="text">What the first step says.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The task.</returns>
        Task<AgentTask> CreateAsync(AgentTask task, string? text, CancellationToken token = default);

        /// <summary>
        /// Read a task.
        /// </summary>
        /// <param name="id">Task id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The task, or null.</returns>
        Task<AgentTask?> ReadAsync(string id, CancellationToken token = default);

        /// <summary>
        /// One page of tasks, newest first unless the query orders them otherwise.
        /// </summary>
        /// <param name="query">Paging.</param>
        /// <param name="filter">Who may see which rows. A viewer sees the tasks asked by them or run for them.</param>
        /// <param name="criteria">Filters, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        Task<EnumerationResult<AgentTask>> EnumeratePageAsync(EnumerationQuery query, ScopedEnumerationFilter filter, AgentTaskCriteria? criteria = null, CancellationToken token = default);

        /// <summary>
        /// Tasks that have not ended, oldest first.
        /// </summary>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tasks.</returns>
        Task<List<AgentTask>> EnumerateUnfinishedAsync(int limit, CancellationToken token = default);

        /// <summary>
        /// Tasks that have not ended and stand for a voyage or a mission.
        /// </summary>
        /// <param name="voyageId">Voyage id, or null.</param>
        /// <param name="missionId">Mission id, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tasks.</returns>
        Task<List<AgentTask>> EnumerateUnfinishedForWorkAsync(string? voyageId, string? missionId, CancellationToken token = default);

        /// <summary>
        /// Tasks filed as any of these inbox items.
        /// </summary>
        /// <param name="inboxItemIds">Inbox item ids.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tasks.</returns>
        Task<List<AgentTask>> EnumerateByInboxItemsAsync(List<string> inboxItemIds, CancellationToken token = default);

        /// <summary>
        /// The unfinished tasks that run in a conversation, oldest first.
        /// </summary>
        /// <param name="conversationId">Conversation id; null or empty finds none.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>At most 100 tasks.</returns>
        Task<List<AgentTask>> EnumerateUnfinishedInConversationAsync(string? conversationId, CancellationToken token = default);

        /// <summary>
        /// The newest unfinished task given to an employee in a lineage: the task its run works on.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="lineageId">Lineage id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The task, or null.</returns>
        Task<AgentTask?> FindWorkingOnAsync(string employeeId, string lineageId, CancellationToken token = default);

        /// <summary>
        /// Store the links of a task: the work, conversation, inbox item and turn it has now.
        /// </summary>
        /// <param name="task">Task.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task UpdateLinksAsync(AgentTask task, CancellationToken token = default);

        /// <summary>
        /// Move a task that has not ended to a new state and add the step to its history, in one write.
        /// </summary>
        /// <param name="task">Task with the new state, result, error, turn and end time.</param>
        /// <param name="text">What the step says.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>False when the task had already ended.</returns>
        Task<bool> TransitionAsync(AgentTask task, string? text, CancellationToken token = default);

        /// <summary>
        /// The branches of a fan-out, oldest first.
        /// </summary>
        /// <param name="fanOutId">Fan-out id (tfo_).</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The tasks.</returns>
        Task<List<AgentTask>> EnumerateByFanOutAsync(string fanOutId, CancellationToken token = default);

        /// <summary>
        /// The history of a task, oldest first.
        /// </summary>
        /// <param name="taskId">Task id.</param>
        /// <param name="limit">Most to return.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The steps.</returns>
        Task<List<AgentTaskEvent>> EnumerateEventsAsync(string taskId, int limit, CancellationToken token = default);

        /// <summary>
        /// The conversation in which an employee runs its management turns.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Conversation id, or null.</returns>
        Task<string?> ReadThreadAsync(string employeeId, CancellationToken token = default);

        /// <summary>
        /// Name the conversation in which an employee runs its management turns.
        /// </summary>
        /// <param name="employeeId">Employee id.</param>
        /// <param name="tenantId">Tenant id.</param>
        /// <param name="conversationId">Conversation id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Task.</returns>
        Task SetThreadAsync(string employeeId, string? tenantId, string conversationId, CancellationToken token = default);
    }
}
